using ClosingCircle.Core;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Drives the open panel from a controller. Every move is decided here among the panel's own controls, so the
// selection cannot wander into the game's menus underneath, and the game's event system is told to stop sending
// navigation while it runs, so no press is taken twice.
//
// The selection is shown the way the game's settings show theirs: a thin gold box, around the whole row when the
// row holds nothing else to select (a slider with its caption and number), and the text inside it turns gold.

namespace ClosingCircle.Visual.Menu
{
    public static class PadNavigator
    {
        private const float StickThreshold = 0.5f;
        private const float RepeatDelay = 0.4f;
        private const float RepeatEvery = 0.11f;
        private const float FrameThickness = 1.5f;
        private const float FramePadding = 3f;
        private const float ScrollMargin = 16f;

        private static readonly Color Gold = new Color(0.851f, 0.702f, 0.396f);

        // Leaning sideways costs more than going straight, so a control directly below wins over a nearer one
        // off to the side.
        private const float SidewaysWeight = 2f;

        // Wheel radii per second the marker travels at full stick.
        private const float SteerSpeed = 0.9f;

        private static readonly List<Selectable> Candidates = new List<Selectable>();
        private static readonly Vector3[] Corners = new Vector3[4];

        // Moves a layout cannot express by position, set by whoever builds the page: the color wheel sits beside
        // the channel sliders but is reached by going up from the first of them. Cleared with every page.
        private struct NavLink
        {
            public GameObject From;
            public Vector2 Direction;
            public GameObject To;
        }

        private static readonly List<NavLink> Links = new List<NavLink>();

        // Any control on the move's own line wins over every control off it, so a wide key on the keyboard's
        // bottom row goes to its neighbor rather than up to a nearer letter.
        private const float OffLine = 100000f;

        private const float StickLogEvery = 1f;
        private static float _nextStickLogAt;

        private static readonly List<TextMeshProUGUI> Tinted = new List<TextMeshProUGUI>();
        private static readonly List<Color> TintedFrom = new List<Color>();
        private static RectTransform _boxed;

        private static EventSystem _events;
        private static bool _savedNavigation;
        private static bool _active;

        private static Vector2 _heldDirection;
        private static float _nextRepeatAt;
        private static int _lastIndex;
        private static GameObject _beforeOverlay;
        private static ColorWheel _adjusting;
        private static RectTransform _frame;

        public static void Step(RectTransform window, Transform overlay, ScrollRect scroll)
        {
            if (!GameFacade.UsingGamepad)
            {
                Release();
                return;
            }

            EventSystem events = EventSystem.current;
            if (events == null) return;

            Stand(events);

            bool overlayOpen = overlay != null && overlay.childCount > 0;
            Transform scope = overlayOpen ? overlay : window;

            GameObject selected = events.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(scope))
                selected = Reselect(events, scope, overlayOpen, scroll);

            if (PadKeyboard.IsOpen) PadKeyboard.Step();

            if (GameFacade.PadPressed(PadInput.Cancel))
            {
                Cancel(overlayOpen);
                return;
            }

            if (_adjusting != null)
            {
                if (GameFacade.PadPressed(PadInput.Submit)) Finish();
                else Adjust();

                Frame(window, selected);
                return;
            }

            if (!overlayOpen && GameFacade.PadPressed(PadInput.PreviousTab))
            {
                Switch(events, -1);
                return;
            }

            if (!overlayOpen && GameFacade.PadPressed(PadInput.NextTab))
            {
                Switch(events, 1);
                return;
            }

            if (selected != null && GameFacade.PadPressed(PadInput.Submit))
            {
                Submit(events, selected, overlayOpen);
                return;
            }

            Vector2 direction = Direction();
            if (direction == Vector2.zero) _heldDirection = Vector2.zero;
            else if (Due(direction)) selected = Move(events, selected, scope, direction);

            Remember(window, selected);
            KeepVisible(scroll, selected);
            Frame(window, selected);
        }

        // Hands navigation back to the game and takes the frame away. Called when the panel closes, when the
        // player picks up the mouse, and on reset.
        public static void Release()
        {
            if (_active && _events != null)
            {
                _events.sendNavigationEvents = _savedNavigation;

                GameObject selected = _events.currentSelectedGameObject;
                if (selected != null && _frame != null && selected.transform.IsChildOf(_frame.parent))
                    _events.SetSelectedGameObject(null);
            }

            _active = false;
            _events = null;
            _adjusting = null;
            _heldDirection = Vector2.zero;
            _beforeOverlay = null;

            Untint();
            if (_frame != null) _frame.gameObject.SetActive(false);
        }

        public static void Link(GameObject from, Vector2 direction, GameObject to)
        {
            if (from == null || to == null) return;
            Links.Add(new NavLink { From = from, Direction = direction, To = to });
        }

        public static void ClearLinks() => Links.Clear();

        // The panel's objects are rebuilt from scratch after a reset, frame included.
        public static void Forget()
        {
            Links.Clear();
            Release();
            _frame = null;
            _lastIndex = 0;
        }

        private static void Stand(EventSystem events)
        {
            if (_active) return;

            _events = events;
            _savedNavigation = events.sendNavigationEvents;
            events.sendNavigationEvents = false;
            _active = true;
        }

        private static GameObject Reselect(EventSystem events, Transform scope, bool overlayOpen, ScrollRect scroll)
        {
            GameObject next = null;

            if (!overlayOpen && _beforeOverlay != null && _beforeOverlay.activeInHierarchy &&
                _beforeOverlay.transform.IsChildOf(scope))
            {
                next = _beforeOverlay;
            }
            else
            {
                Gather(scope);

                // An open dropdown starts on its first option. A fresh open or a new tab starts on the content
                // rather than the close button or the rail, and a rebuilt page goes back to where it was.
                Transform start = overlayOpen ? scope : scroll != null ? scroll.content : scope;
                if (overlayOpen || _lastIndex <= 0) next = FirstIn(start);
                if (next == null && Candidates.Count > 0)
                    next = Candidates[overlayOpen ? 0 : Mathf.Clamp(_lastIndex, 0, Candidates.Count - 1)].gameObject;
            }

            _beforeOverlay = overlayOpen ? _beforeOverlay : null;
            Select(events, next);
            return next;
        }

        private static GameObject FirstIn(Transform root)
        {
            for (int i = 0; i < Candidates.Count; i++)
                if (Candidates[i].transform.IsChildOf(root)) return Candidates[i].gameObject;

            return null;
        }

        private static void Gather(Transform scope)
        {
            Candidates.Clear();

            Selectable[] all = scope.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < all.Length; i++)
                if (all[i].IsInteractable() && all[i].isActiveAndEnabled) Candidates.Add(all[i]);
        }

        private static void Remember(RectTransform window, GameObject selected)
        {
            if (selected == null) return;

            Gather(window);
            for (int i = 0; i < Candidates.Count; i++)
            {
                if (Candidates[i].gameObject != selected) continue;

                _lastIndex = i;
                return;
            }
        }

        private static void Cancel(bool overlayOpen)
        {
            if (_adjusting != null)
            {
                Finish();
                return;
            }

            if (overlayOpen)
            {
                ZonePanel.CloseOverlay();
                return;
            }

            ZonePanel.Close();
        }

        private static void Switch(EventSystem events, int step)
        {
            ZonePanel.CycleCategory(step);
            _lastIndex = 0;
            events.SetSelectedGameObject(null);
        }

        private static void Submit(EventSystem events, GameObject selected, bool overlayOpen)
        {
            if (!overlayOpen) _beforeOverlay = selected;

            ColorWheel wheel = selected.GetComponent<ColorWheel>();
            if (wheel != null)
            {
                _adjusting = wheel;
                ZonePanel.Sends($"The d-pad moves the color. {GameFacade.PadLabel(PadInput.Submit)} or " +
                                $"{GameFacade.PadLabel(PadInput.Cancel)} when done.");
                return;
            }

            // A text field gets the on-screen keyboard. On a console the field opens the system one itself.
            TMP_InputField field = selected.GetComponent<TMP_InputField>();
            if (field != null && PadKeyboard.Wanted)
            {
                PadKeyboard.Open(field, field.text);
                return;
            }

            ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        private static void Finish()
        {
            _adjusting = null;
            ZonePanel.Sends(null);
        }

        // Either stick or the d-pad, and the marker goes the way it is pushed.
        private static void Adjust()
        {
            Vector2 input = GameFacade.PadStick() + GameFacade.PadRightStick();

            // Logged while the stick reading is still being worked out: element reads gave zero in game, so the
            // movement and camera actions are tried first now, and this shows which of them moves.
            if (Time.unscaledTime >= _nextStickLogAt)
            {
                _nextStickLogAt = Time.unscaledTime + StickLogEvery;
                Logger.Log($"Wheel sticks: {GameFacade.DescribeSticks()}", LogLevel.DEBUG);
            }
            if (GameFacade.PadHeld(PadInput.Left)) input.x = -1f;
            if (GameFacade.PadHeld(PadInput.Right)) input.x = 1f;
            if (GameFacade.PadHeld(PadInput.Up)) input.y = 1f;
            if (GameFacade.PadHeld(PadInput.Down)) input.y = -1f;

            if (input.sqrMagnitude < 0.04f) return;
            if (input.sqrMagnitude > 1f) input.Normalize();

            _adjusting.Steer(input * (SteerSpeed * Time.unscaledDeltaTime));
        }

        // One of the four directions, from the d-pad or the stick, whichever is pushed further.
        private static Vector2 Direction()
        {
            if (GameFacade.PadHeld(PadInput.Up)) return Vector2.up;
            if (GameFacade.PadHeld(PadInput.Down)) return Vector2.down;
            if (GameFacade.PadHeld(PadInput.Left)) return Vector2.left;
            if (GameFacade.PadHeld(PadInput.Right)) return Vector2.right;

            Vector2 stick = GameFacade.PadStick();
            if (Mathf.Max(Mathf.Abs(stick.x), Mathf.Abs(stick.y)) < StickThreshold) return Vector2.zero;

            return Mathf.Abs(stick.x) > Mathf.Abs(stick.y)
                ? new Vector2(Mathf.Sign(stick.x), 0f)
                : new Vector2(0f, Mathf.Sign(stick.y));
        }

        // Once on the push, then again after a pause, then steadily while held.
        private static bool Due(Vector2 direction)
        {
            float now = Time.unscaledTime;

            if (direction != _heldDirection)
            {
                _heldDirection = direction;
                _nextRepeatAt = now + RepeatDelay;
                return true;
            }

            if (now < _nextRepeatAt) return false;

            _nextRepeatAt = now + RepeatEvery;
            return true;
        }

        private static GameObject Move(EventSystem events, GameObject selected, Transform scope, Vector2 direction)
        {
            for (int i = 0; i < Links.Count; i++)
            {
                NavLink link = Links[i];
                if (link.From != selected || link.Direction != direction || link.To == null) continue;
                if (!link.To.activeInHierarchy) break;

                Select(events, link.To);
                return link.To;
            }

            // A slider takes left and right as a change of value, as it does under the game's own menus.
            Slider slider = selected != null ? selected.GetComponent<Slider>() : null;
            if (slider != null && direction.y == 0f &&
                (slider.direction == Slider.Direction.LeftToRight || slider.direction == Slider.Direction.RightToLeft))
            {
                float step = (slider.maxValue - slider.minValue) / 50f;
                if (slider.wholeNumbers) step = Mathf.Max(1f, Mathf.Round(step));
                slider.value += direction.x * step;
                return selected;
            }

            Selectable next = Nearest(selected, scope, direction);
            if (next == null) return selected;

            Select(events, next.gameObject);
            return next.gameObject;
        }

        // A text field still focuses itself when the pad lands on it and commits its unchanged text on leaving,
        // since this TextMeshPro has no switch for that. The Zone tab drops an edit that equals the server's
        // value, so passing over a field stages nothing.
        private static void Select(EventSystem events, GameObject target) => events.SetSelectedGameObject(target);

        private static Selectable Nearest(GameObject selected, Transform scope, Vector2 direction)
        {
            Gather(scope);
            if (Candidates.Count == 0) return null;
            if (selected == null) return Candidates[0];

            Corners2(selected.transform as RectTransform, out Vector2 fromMin, out Vector2 fromMax);
            Selectable best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < Candidates.Count; i++)
            {
                Selectable candidate = Candidates[i];
                if (candidate.gameObject == selected) continue;

                Corners2(candidate.transform as RectTransform, out Vector2 toMin, out Vector2 toMax);
                Vector2 delta = (toMin + toMax) * 0.5f - (fromMin + fromMax) * 0.5f;
                float along = Vector2.Dot(delta, direction);
                if (along <= 1f) continue;

                bool onLine = direction.x != 0f
                    ? toMin.y < fromMax.y && fromMin.y < toMax.y
                    : toMin.x < fromMax.x && fromMin.x < toMax.x;

                float sideways = Mathf.Abs(direction.x * delta.y - direction.y * delta.x);
                float score = along + sideways * SidewaysWeight + (onLine ? 0f : OffLine);
                if (score >= bestScore) continue;

                bestScore = score;
                best = candidate;
            }

            return best;
        }

        // Kept to plain vectors: the game build strips Unity members it never calls, and a missing one throws.
        private static void Corners2(RectTransform rect, out Vector2 min, out Vector2 max)
        {
            min = max = Vector2.zero;
            if (rect == null) return;

            rect.GetWorldCorners(Corners);
            min = Corners[0];
            max = Corners[2];
        }

        // Scrolls the page just far enough to bring the selection into view, keeping a little room around it.
        private static void KeepVisible(ScrollRect scroll, GameObject selected)
        {
            if (scroll == null || selected == null || scroll.content == null || scroll.viewport == null) return;
            if (!selected.transform.IsChildOf(scroll.content)) return;

            var target = selected.transform as RectTransform;
            if (target == null) return;

            RectTransform view = scroll.viewport;
            target.GetWorldCorners(Corners);
            float top = view.InverseTransformPoint(Corners[1]).y;
            float bottom = view.InverseTransformPoint(Corners[0]).y;
            Rect bounds = view.rect;

            Vector2 position = scroll.content.anchoredPosition;

            if (top > bounds.yMax) position.y -= top - bounds.yMax + ScrollMargin;
            else if (bottom < bounds.yMin) position.y += bounds.yMin - bottom + ScrollMargin;
            else return;

            scroll.content.anchoredPosition = position;
        }

        private static void Frame(RectTransform window, GameObject selected)
        {
            RectTransform target = selected != null ? Boxed(selected) : null;
            if (target == null || window == null)
            {
                Untint();
                if (_frame != null) _frame.gameObject.SetActive(false);
                return;
            }

            if (target != _boxed) Tint(target);
            if (_frame == null) BuildFrame(window);

            target.GetWorldCorners(Corners);
            Vector2 min = window.InverseTransformPoint(Corners[0]);
            Vector2 max = window.InverseTransformPoint(Corners[2]);

            _frame.gameObject.SetActive(true);
            _frame.SetAsLastSibling();
            _frame.localPosition = (min + max) * 0.5f;
            _frame.sizeDelta = max - min + Vector2.one * (FramePadding * 2f);
        }

        // The row, when the selection is the only thing in it to select, so the box takes in the caption and the
        // number along with the control. Otherwise the control alone, as with a field and its button side by side.
        private static RectTransform Boxed(GameObject selected)
        {
            Transform parent = selected.transform.parent;
            if (parent != null && parent.GetComponent<HorizontalLayoutGroup>() != null &&
                parent.GetComponentsInChildren<Selectable>(false).Length == 1)
                return parent as RectTransform;

            return selected.transform as RectTransform;
        }

        private static void Tint(RectTransform target)
        {
            Untint();
            _boxed = target;

            TextMeshProUGUI[] texts = target.GetComponentsInChildren<TextMeshProUGUI>(false);
            for (int i = 0; i < texts.Length; i++)
            {
                Tinted.Add(texts[i]);
                TintedFrom.Add(texts[i].color);
                texts[i].color = Gold;
            }
        }

        private static void Untint()
        {
            for (int i = 0; i < Tinted.Count; i++)
                if (Tinted[i] != null) Tinted[i].color = TintedFrom[i];

            Tinted.Clear();
            TintedFrom.Clear();
            _boxed = null;
        }

        private static void BuildFrame(RectTransform window)
        {
            GameObject frame = MenuWidgets.Node("PadFrame", window);
            _frame = frame.GetComponent<RectTransform>();
            _frame.anchorMin = _frame.anchorMax = new Vector2(0.5f, 0.5f);
            _frame.pivot = new Vector2(0.5f, 0.5f);

            Edge(frame.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, FrameThickness));
            Edge(frame.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, FrameThickness));
            Edge(frame.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(FrameThickness, 0f));
            Edge(frame.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(FrameThickness, 0f));
        }

        private static void Edge(Transform frame, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            GameObject edge = MenuWidgets.Node("Edge", frame);
            var rect = edge.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f,
                                     anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            MenuWidgets.Panel(edge, Gold).raycastTarget = false;
        }
    }
}
