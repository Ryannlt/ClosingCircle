using ClosingCircle.Core;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// An on-screen keyboard for the panel's text fields, for a controller on PC, where a mod has no way to call up a
// system keyboard. A console has its own, which a text field opens by itself, so this is never built there.
//
// It lives on the panel's overlay layer like a dropdown, so the pad navigator moves through its keys and Circle
// closes it without touching the field. Nothing reaches the field until Done.

namespace ClosingCircle.Visual.Menu
{
    public static class PadKeyboard
    {
        // Digits, letters and the punctuation the panel's fields take: coordinates, stage numbers, the settings
        // string (digits, hex and dashes) and a server password.
        private static readonly string[] Rows =
        {
            "1234567890-",
            "qwertyuiop:",
            "asdfghjkl,.",
            "zxcvbnm_|/+"
        };

        private const float KeyWidth = 70f;
        private const float WideKey = 154f;
        private const float Gap = 6f;

        private static readonly StringBuilder Typed = new StringBuilder();
        private static readonly List<TextMeshProUGUI> Letters = new List<TextMeshProUGUI>();

        private static GameObject _root;
        private static TMP_InputField _field;
        private static TextMeshProUGUI _preview;
        private static TextMeshProUGUI _shiftLabel;
        private static bool _shift;

        // A console's own keyboard opens from the field, so this one is only for when there is none.
        public static bool Wanted => !TouchScreenKeyboard.isSupported;

        public static bool IsOpen => _root != null;

        public static void Open(TMP_InputField field, string start)
        {
            Transform overlay = ZonePanel.Overlay;
            if (overlay == null || field == null) return;

            ZonePanel.CloseOverlay();

            _field = field;
            _shift = false;
            Typed.Length = 0;
            Typed.Append(start ?? field.text);

            Build(overlay);
            Show();
        }

        // The shortcuts a console keyboard has: Square deletes, Triangle adds a space, Options is Done.
        public static void Step()
        {
            if (!IsOpen) return;

            if (GameFacade.PadPressed(PadInput.Backspace)) Backspace();
            if (GameFacade.PadPressed(PadInput.Space)) Type(' ');
            if (GameFacade.PadPressed(PadInput.Confirm)) Done();
        }

        private static void Type(char key)
        {
            Typed.Append(_shift ? char.ToUpperInvariant(key) : key);
            Show();
        }

        private static void Backspace()
        {
            if (Typed.Length > 0) Typed.Length--;
            Show();
        }

        private static void Shift()
        {
            _shift = !_shift;

            for (int i = 0; i < Letters.Count; i++)
                if (Letters[i] != null) Letters[i].text = _shift ? Letters[i].text.ToUpperInvariant()
                                                                 : Letters[i].text.ToLowerInvariant();

            if (_shiftLabel != null) _shiftLabel.text = _shift ? "SHIFT ON" : "SHIFT";
        }

        private static void Done()
        {
            TMP_InputField field = _field;
            string text = Typed.ToString();

            Close();
            if (field == null) return;

            // The same path a typed edit takes, so a field that commits on end-edit commits this too.
            field.text = text;
            field.onEndEdit.Invoke(text);
        }

        private static void Close()
        {
            ZonePanel.CloseOverlay();
            _root = null;
            _field = null;
            Letters.Clear();
        }

        private static void Show()
        {
            if (_preview == null) return;

            bool hidden = _field != null && _field.contentType == TMP_InputField.ContentType.Password;
            string shown = hidden ? new string('*', Typed.Length) : Typed.ToString();
            _preview.text = shown + "_";
        }

        private static void Build(Transform overlay)
        {
            Letters.Clear();

            _root = MenuWidgets.Node("Keyboard", overlay);
            MenuWidgets.Panel(_root, MenuWidgets.Rail).raycastTarget = true;

            RectTransform rect = _root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Rows[0].Length * (KeyWidth + Gap) + 40f, 470f);

            MenuWidgets.Column(_root, Gap, new RectOffset(20, 20, 18, 18));

            _preview = MenuWidgets.Text(_root.transform, string.Empty, MenuWidgets.Body, MenuWidgets.Ink);
            MenuWidgets.Size(_preview.gameObject, 0f, 44f);

            for (int r = 0; r < Rows.Length; r++)
            {
                GameObject line = Line();
                string keys = Rows[r];

                for (int k = 0; k < keys.Length; k++)
                {
                    char key = keys[k];
                    Button button = MenuWidgets.Press(line.transform, key.ToString(), () => Type(key), width: KeyWidth);

                    if (!char.IsLetter(key)) continue;

                    // The press builder capitalizes every label, and a keyboard should say which case it types.
                    TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
                    if (label == null) continue;

                    label.text = key.ToString();
                    Letters.Add(label);
                }
            }

            GameObject last = Line();
            Button shift = MenuWidgets.Press(last.transform, "Shift", Shift, width: WideKey);
            _shiftLabel = shift.GetComponentInChildren<TextMeshProUGUI>();
            MenuWidgets.Press(last.transform, "Space", () => Type(' '), width: WideKey);
            MenuWidgets.Press(last.transform, "Delete", Backspace, width: WideKey);
            MenuWidgets.Press(last.transform, "Clear", () =>
            {
                Typed.Length = 0;
                Show();
            }, width: WideKey);
            MenuWidgets.Press(last.transform, "Done", Done, primary: true, width: WideKey);

            GameObject hint = Line();
            TextMeshProUGUI keysHint = MenuWidgets.Text(hint.transform,
                $"{GameFacade.PadLabel(PadInput.Backspace)} deletes, {GameFacade.PadLabel(PadInput.Space)} " +
                $"adds a space, {GameFacade.PadLabel(PadInput.Confirm)} is Done, " +
                $"{GameFacade.PadLabel(PadInput.Cancel)} leaves the field as it was.",
                MenuWidgets.Tiny, MenuWidgets.Faint);
            MenuWidgets.Size(keysHint.gameObject, 0f, 28f);
        }

        private static GameObject Line()
        {
            GameObject line = MenuWidgets.Node("Keys", _root.transform);
            MenuWidgets.Line_(line, Gap, new RectOffset(0, 0, 0, 0));
            MenuWidgets.Size(line, 0f, 44f);
            return line;
        }
    }
}
