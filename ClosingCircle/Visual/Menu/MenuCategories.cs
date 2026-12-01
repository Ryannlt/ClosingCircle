using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Systems;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Display writes the player's own settings and sends nothing.
// The rest emit rc commands through MenuCommands, so the panel has no authority an admin lacks.

namespace ClosingCircle.Visual.Menu
{
    public static class MenuCategories
    {
        private static readonly string[] Shapes =
            { "Circle", "Triangle", "Square", "Pentagon", "Hexagon", "Heptagon", "Octagon" };

        private static readonly string[] Modes = { "Bisector", "Random", "Team", "Players", "Fixed" };

        // Zone settings reach everyone, so they are staged here and sent only on Apply.
        // Static so a push landing mid-edit rebuilds the tab without throwing away what the admin was in the middle of typing.
        private static readonly Dictionary<string, object> Pending = new Dictionary<string, object>();

        private static Button _apply;
        private static Button _revert;
        private static TextMeshProUGUI _pendingNote;

        private static ColorWheel _wheel;
        private static Slider[] _channels;
        private static TextMeshProUGUI[] _channelValues;
        private static Image _swatch;
        private static bool _syncing;

        // Every channel row shares one caption width, so R, G, B and Bright get bars of the same length.
        private const float ChannelCaption = 70f;
        private const float CaptionWidth = 230f;

        // Brightness is shown in percent, beside a readout as wide as the channels' own.
        private const float Percent = 100f;
        private const float ReadoutWidth = 50f;
        private const float ReadoutHeight = 28f;

        private const float ChannelMax = 255f;
        private const float ColorRowHeight = 240f;
        private const float WheelSize = 210f;
        private const float MarkerSize = 16f;
        private const float ChannelsWidth = 510f;
        private const float ChannelsHeight = 230f;
        private const int ChannelSpacing = 8;
        private const int ChannelIndent = 16;
        private const float SwatchSize = 30f;
        private const float SwatchTextWidth = 200f;
        private const float LabelHeight = 30f;
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private const string ReadoutFormat = "0";
        private const float SliderReadoutWidth = 64f;
        private static Slider _bright;
        private static TextMeshProUGUI _brightValue;

        // The value each Zone setting had on the server when the tab was built, so an edit that lands back on it stops counting as a change, and the caption each setting turns red.
        private static readonly Dictionary<string, object> Baseline = new Dictionary<string, object>();
        private static readonly Dictionary<string, TextMeshProUGUI> Captions = new Dictionary<string, TextMeshProUGUI>();

        /* ---------------- Display ---------------- */

        public static void BuildDisplay(Transform parent)
        {
            Head(parent, "Display", ClientDisplay.Forced
                     ? "The server is forcing its own circle"
                     : "Display settings are client side only");

            if (ClientDisplay.Forced)
                Note(parent, "This server draws its own circle for everyone. Your settings are kept and come " +
                             "back on a server that does not force one.");

            DisplaySettings look = ClientDisplay.Effective();

            BuildColor(parent, look.Color);

            Slider opacity = null, height = null, fade = null, blur = null;

            opacity = Row(parent, new SliderRow { Title = "Opacity", Min = DisplayCodec.MinOpacityPercent, Max = Percent, Value = look.OpacityPercent },
                          v => Store(look.Color, opacity, height, fade, blur));

            height = Row(parent, new SliderRow { Title = "Wall height", Min = DisplayCodec.MinHeight, Max = DisplayCodec.MaxHeight, Value = look.Height },
                         v => Store(look.Color, opacity, height, fade, blur));

            fade = Row(parent, new SliderRow { Title = "Fade", Min = 0f, Max = Percent, Value = look.FadePercent },
                       v => Store(look.Color, opacity, height, fade, blur));

            blur = Row(parent, new SliderRow { Title = "Blur", Min = 0f, Max = Percent, Value = look.BlurPercent },
                       v => Store(look.Color, opacity, height, fade, blur));

            Note(parent, "Refracts what is behind the wall. Turn it down if performance is effected.");

            GameObject hudRow = LineRow(parent);
            Caption(hudRow.transform, "Show HUD", CaptionWidth);
            MenuWidgets.Check(hudRow.transform, look.Hud, on =>
            {
                DisplaySettings now = ClientDisplay.Effective();
                now.Hud = on;
                ClientDisplay.Apply(now);
            });

            Note(parent, "Circle size and stage countdown, top center. Hidden for everyone if the server has " +
                         "turned it off in config.");

            GameObject buttons = LineRow(parent);
            MenuWidgets.Press(buttons.transform, "Reset to server", () =>
            {
                ClientDisplay.ResetToServer();
                ZonePanel.Refresh();
            }, width: 260f);

            BuildSettingsString(parent);
        }

        private static void BuildColor(Transform parent, Color color)
        {
            GameObject row = LineRow(parent, ColorRowHeight);
            BuildWheel(row.transform, color);

            GameObject channels = MenuWidgets.Node("Channels", row.transform);
            MenuWidgets.Size(channels, ChannelsWidth, ChannelsHeight);
            MenuWidgets.Column(channels, ChannelSpacing, new RectOffset(ChannelIndent, 0, ChannelSpacing, 0));

            TextMeshProUGUI readout = BuildSwatch(channels.transform, color);
            BuildChannels(channels.transform, color, readout);
            BuildBright(channels.transform, color);

            _wheel.Show(color);
            _wheel.Picked = picked => FromWheel(picked, readout);
        }

        private static void BuildWheel(Transform row, Color color)
        {
            GameObject wheelHost = MenuWidgets.Node("Wheel", row);
            MenuWidgets.Size(wheelHost, WheelSize, WheelSize);

            Image face = MenuWidgets.Panel(wheelHost, Color.white);
            face.sprite = ColorWheel.Sprite();
            face.type = Image.Type.Simple;

            GameObject markerHost = MenuWidgets.Node("Marker", wheelHost.transform);
            RectTransform marker = markerHost.GetComponent<RectTransform>();
            marker.anchorMin = marker.anchorMax = Middle;
            marker.sizeDelta = new Vector2(MarkerSize, MarkerSize);
            Image markerFill = MenuWidgets.Panel(markerHost, color);
            markerFill.raycastTarget = false;

            _wheel = wheelHost.AddComponent<ColorWheel>();
            _wheel.Bind(wheelHost.GetComponent<RectTransform>(), marker, markerFill);
        }

        private static TextMeshProUGUI BuildSwatch(Transform channels, Color color)
        {
            GameObject swatchRow = LineRow(channels);
            GameObject swatchHost = MenuWidgets.Node("Swatch", swatchRow.transform);
            MenuWidgets.Size(swatchHost, SwatchSize, SwatchSize);
            _swatch = MenuWidgets.Panel(swatchHost, color);

            TextMeshProUGUI readout = MenuWidgets.Text(swatchRow.transform, Channels(color),
                                                       MenuWidgets.Small, MenuWidgets.Dim);
            MenuWidgets.Size(readout.gameObject, SwatchTextWidth, LabelHeight);
            return readout;
        }

        private static void BuildChannels(Transform channels, Color color, TextMeshProUGUI readout)
        {
            string[] names = { "R", "G", "B" };
            float[] start = { color.r * ChannelMax, color.g * ChannelMax, color.b * ChannelMax };
            _channels = new Slider[names.Length];
            _channelValues = new TextMeshProUGUI[names.Length];

            for (int i = 0; i < names.Length; i++)
            {
                GameObject line = LineRow(channels);
                Caption(line.transform, names[i], ChannelCaption);

                _channels[i] = MenuWidgets.Bar(line.transform, 0f, ChannelMax, start[i], v => FromChannels(readout));
                _channelValues[i] = MenuWidgets.Text(line.transform, Mathf.RoundToInt(start[i]).ToString(),
                                                     MenuWidgets.Small, MenuWidgets.Dim);
                MenuWidgets.Size(_channelValues[i].gameObject, ReadoutWidth, ReadoutHeight);
            }
        }

        // Brightness is the third axis of the wheel's pick rather than a fourth channel, but it sits with the channels so all four bars line up.
        private static void BuildBright(Transform channels, Color color)
        {
            float bright = Brightness(color);
            GameObject brightRow = LineRow(channels);
            Caption(brightRow.transform, "Bright", ChannelCaption);
            _bright = MenuWidgets.Bar(brightRow.transform, 0f, Percent, bright, v =>
            {
                if (_brightValue != null) _brightValue.text = Mathf.RoundToInt(v).ToString();
                if (!_syncing) _wheel.SetValue(v / Percent);
            });
            _brightValue = MenuWidgets.Text(brightRow.transform, Mathf.RoundToInt(bright).ToString(),
                                            MenuWidgets.Small, MenuWidgets.Dim);
            MenuWidgets.Size(_brightValue.gameObject, ReadoutWidth, ReadoutHeight);
        }

        // One color is the source of truth and both controls write it, with a guard so echoing a change back into the other cannot loop.
        private static void FromWheel(Color color, TextMeshProUGUI readout)
        {
            if (_syncing) return;
            _syncing = true;

            for (int i = 0; i < 3; i++)
            {
                float channel = i == 0 ? color.r : i == 1 ? color.g : color.b;
                _channels[i].SetValueWithoutNotify(channel * ChannelMax);
                _channelValues[i].text = Mathf.RoundToInt(channel * ChannelMax).ToString();
            }

            ShowBright(color);
            Paint(color, readout);
            _syncing = false;
        }

        private static void FromChannels(TextMeshProUGUI readout)
        {
            if (_syncing) return;
            _syncing = true;

            Color color = Color.black;
            for (int i = 0; i < _channels.Length; i++)
            {
                color[i] = _channels[i].value / ChannelMax;
                _channelValues[i].text = Mathf.RoundToInt(_channels[i].value).ToString();
            }

            _wheel.Show(color);
            ShowBright(color);
            Paint(color, readout);
            _syncing = false;
        }

        private static float Brightness(Color color) => Mathf.Max(color.r, Mathf.Max(color.g, color.b)) * Percent;

        private static void ShowBright(Color color)
        {
            if (_bright == null) return;

            float bright = Brightness(color);
            _bright.SetValueWithoutNotify(bright);
            if (_brightValue != null) _brightValue.text = Mathf.RoundToInt(bright).ToString();
        }

        private static void Paint(Color color, TextMeshProUGUI readout)
        {
            if (_swatch != null) _swatch.color = color;
            if (readout != null) readout.text = Channels(color);

            DisplaySettings now = ClientDisplay.Effective();
            now.Color = color;
            ClientDisplay.Apply(now);
        }

        private static void Store(Color color, Slider opacity, Slider height, Slider fade, Slider blur)
        {
            DisplaySettings now = ClientDisplay.Effective();

            if (opacity != null) now.OpacityPercent = opacity.value;
            if (height != null) now.Height = height.value;
            if (fade != null) now.FadePercent = fade.value;
            if (blur != null) now.BlurPercent = blur.value;

            ClientDisplay.Apply(now);
        }

        private static void BuildSettingsString(Transform parent)
        {
            Note(parent, "Settings are saved between rounds and servers. Import or export settings from a friend.");

            TextMeshProUGUI result = null;

            GameObject exportRow = LineRow(parent);
            TMP_InputField export = MenuWidgets.Field(exportRow.transform, ClientDisplay.Export(), 440f, null);

            // systemCopyBuffer rather than a select-and-copy, since the panel eats the keyboard anyway.
            MenuWidgets.Press(exportRow.transform, "Copy", () =>
            {
                GUIUtility.systemCopyBuffer = export.text;

                result.text = "Copied to the clipboard.";
                result.color = MenuWidgets.Ok;
            });

            TMP_InputField import = null;

            GameObject importRow = LineRow(parent);
            import = MenuWidgets.Field(importRow.transform, string.Empty, 440f, null);

            MenuWidgets.Press(importRow.transform, "Paste", () => import.text = GUIUtility.systemCopyBuffer);

            MenuWidgets.Press(importRow.transform, "Import", () =>
            {
                string problem;
                bool worked = ClientDisplay.Import(import.text, out problem);

                result.text = worked ? "Settings applied." : problem;
                result.color = worked ? MenuWidgets.Ok : MenuWidgets.Accent;

                if (worked) ZonePanel.Refresh();
            });

            result = MenuWidgets.Text(parent, string.Empty, MenuWidgets.Tiny, MenuWidgets.Faint);
        }

        /* ---------------- Zone ---------------- */

        public static void BuildZone(Transform parent)
        {
            Head(parent, "Zone", "Sends rc closingCircle set");

            Baseline.Clear();
            Captions.Clear();

            Toggle(parent, "Circle enabled", ZoneService.Enabled, "EnableCircle");
            Toggle(parent, "Solid wall", ZoneService.Solid, "Solid");
            Toggle(parent, "Announce stages", ZoneService.Announce, "Announce");
            Toggle(parent, "Force server look", ZoneService.ForceDisplay, "ForceDisplay");

            GameObject shapeRow = LineRow(parent);
            Captions["Shape"] = Caption(shapeRow.transform, "Shape", CaptionWidth, Dirty("Shape"));
            string shape = Staged("Shape", ZoneShape.Name(ZoneService.Shape.Sides));
            MenuWidgets.Choose(shapeRow.transform, Shapes, IndexOf(Shapes, shape), 200f,
                              value => Stage("Shape", value));

            Admin(parent, "Start radius", ZoneService.Plan.StartRadius, "StartRadius");
            Admin(parent, "Damage", ZoneService.Damage, "Damage");
            Admin(parent, "Spread", ZoneService.Spread, "Spread");
            Admin(parent, "Rotation", ZoneService.Shape.Rotation, "Rotation");

            GameObject bisectorRow = LineRow(parent);
            Captions["Bisector"] = Caption(bisectorRow.transform, "Bisector", CaptionWidth, Dirty("Bisector"));
            MenuWidgets.Field(bisectorRow.transform, Staged("Bisector", Bisector()), 260f,
                              value => Stage("Bisector", value));

            GameObject centerRow = LineRow(parent);
            Captions["StartCenter"] = Caption(centerRow.transform, "Start center", CaptionWidth, Dirty("StartCenter"));
            MenuWidgets.Field(centerRow.transform, Staged("StartCenter", Point(ZoneService.Plan.StartCenter)),
                              260f, value => Stage("StartCenter", value));

            BuildConfirm(parent);
        }

        // Nothing above reaches the server until this does.
        // A slider drag would otherwise send a command per frame, and every one of these settings is seen by everybody on the server.
        private static void BuildConfirm(Transform parent)
        {
            GameObject row = LineRow(parent);

            _apply = MenuWidgets.Press(row.transform, "Apply", Apply, primary: true, width: 170f);
            _revert = MenuWidgets.Press(row.transform, "Revert", Revert, width: 170f);

            _pendingNote = MenuWidgets.Text(row.transform, string.Empty, MenuWidgets.Tiny, MenuWidgets.Dim);
            MenuWidgets.Size(_pendingNote.gameObject, 380f, 30f);

            MarkPending();
        }

        private static void Apply()
        {
            if (Pending.Count == 0) return;

            // One command for the whole batch, so the server answers once and the strip below shows exactly what went out rather than only the last of several lines.
            var pairs = new List<KeyValuePair<string, string>>();

            foreach (KeyValuePair<string, object> change in Pending)
                pairs.Add(new KeyValuePair<string, string>(change.Key, MenuCommands.Value(change.Value)));

            Send(MenuCommands.Set(pairs));

            Pending.Clear();
            ZonePanel.Refresh();
        }

        private static void Revert()
        {
            if (Pending.Count == 0) return;

            Pending.Clear();
            ZonePanel.Refresh();
        }

        // Back on the server's own value, a setting is no longer a change, however it got there.
        private static void Stage(string key, object value)
        {
            if (Baseline.TryGetValue(key, out object baseline) && Same(baseline, value)) Pending.Remove(key);
            else Pending[key] = value;

            if (Captions.TryGetValue(key, out TextMeshProUGUI caption) && caption != null)
                caption.color = Pending.ContainsKey(key) ? MenuWidgets.Accent : MenuWidgets.Ink;

            MarkPending();
        }

        // Compared as the text that would be sent, so 0.8 and 0.80 or a stray space are the same value.
        private static bool Same(object a, object b) =>
            MenuCommands.Value(a).Trim().ToUpperInvariant() == MenuCommands.Value(b).Trim().ToUpperInvariant();

        private static void MarkPending()
        {
            MenuWidgets.Enable(_apply, Pending.Count > 0);
            MenuWidgets.Enable(_revert, Pending.Count > 0);

            if (_pendingNote == null) return;

            _pendingNote.text = Pending.Count == 0
                ? "No unsent changes."
                : Pending.Count == 1 ? "1 change waiting to be sent." : $"{Pending.Count} changes waiting to be sent.";

            _pendingNote.color = Pending.Count == 0 ? MenuWidgets.Dim : MenuWidgets.Accent;
        }

        public static void ClearPending()
        {
            Pending.Clear();
        }

        private static bool Dirty(string key) => Pending.ContainsKey(key);

        // The fallback is always the live value, which makes this the place the baseline is learned.
        private static string Staged(string key, string fallback)
        {
            Baseline[key] = fallback;
            object value;
            return Pending.TryGetValue(key, out value) ? value.ToString() : fallback;
        }

        private static float Staged(string key, float fallback)
        {
            Baseline[key] = fallback;
            object value;
            return Pending.TryGetValue(key, out value) && value is float number ? number : fallback;
        }

        private static bool Staged(string key, bool fallback)
        {
            Baseline[key] = fallback;
            object value;
            return Pending.TryGetValue(key, out value) && value is bool flag ? flag : fallback;
        }

        private static int IndexOf(string[] options, string value)
        {
            for (int i = 0; i < options.Length; i++)
                if (string.Equals(options[i], value, System.StringComparison.OrdinalIgnoreCase)) return i;

            return 0;
        }

        /* ---------------- Stages ---------------- */

        public static void BuildStages(Transform parent)
        {
            Head(parent, "Stages", "Times are seconds remaining, so from is the larger number");

            ZonePlan plan = ZoneService.Plan;

            if (plan.Count == 0) Note(parent, "No stages. The zone holds its start size all round.");

            for (int i = 0; i < plan.Count; i++)
            {
                int index = i;
                Stage stage = plan.Stages[i];

                GameObject row = LineRow(parent);
                Caption(row.transform, $"[{i}]  {stage.FromTime:0}s to {stage.ToTime:0}s", 290f);
                Caption(row.transform, $"{stage.Radius:0}m", 100f);
                Caption(row.transform, stage.Mode.ToString(), 140f);

                MenuWidgets.Press(row.transform, "Remove", () =>
                {
                    Send(MenuCommands.RemoveStage(index));
                    ZonePanel.Refresh();
                });
            }

            Note(parent, "Add a stage");

            GameObject builder = LineRow(parent);
            TMP_InputField from = MenuWidgets.Field(builder.transform, "540", 120f, null);
            TMP_InputField to = MenuWidgets.Field(builder.transform, "480", 120f, null);
            TMP_InputField radius = MenuWidgets.Field(builder.transform, "100", 120f, null);

            // Declared before the dropdown so its callback can close over them, then created after it so they sit to its right in the row.
            TMP_InputField x = null;
            TMP_InputField z = null;

            string mode = Modes[0];
            MenuWidgets.Choose(builder.transform, Modes, 0, 150f, value =>
            {
                mode = value;

                // Only a fixed center takes coordinates.
                // Every other mode picks its own, and a written center replaces the mode rather than sitting beside it.
                bool written = Mode(value) == CenterMode.Fixed;
                if (x != null) x.gameObject.SetActive(written);
                if (z != null) z.gameObject.SetActive(written);
            });

            Vector2 start = plan.StartCenter;
            x = MenuWidgets.Field(builder.transform, start.x.ToString("0.#"), 90f, null);
            z = MenuWidgets.Field(builder.transform, start.y.ToString("0.#"), 90f, null);

            // Hidden until Fixed is picked, and the row's layout closes the gap while they are off.
            x.gameObject.SetActive(Mode(mode) == CenterMode.Fixed);
            z.gameObject.SetActive(Mode(mode) == CenterMode.Fixed);

            TextMeshProUGUI problems = MenuWidgets.Text(parent, string.Empty, MenuWidgets.Tiny,
                                                        MenuWidgets.Accent);
            problems.enableWordWrapping = true;

            MenuWidgets.Press(builder.transform, "Add", () =>
            {
                float f, t, r;
                if (!float.TryParse(from.text, out f) || !float.TryParse(to.text, out t) ||
                    !float.TryParse(radius.text, out r))
                {
                    problems.text = "From, to and radius all have to be numbers.";
                    return;
                }

                bool written = Mode(mode) == CenterMode.Fixed;

                float cx = 0f, cz = 0f;
                if (written && (!float.TryParse(x.text, out cx) || !float.TryParse(z.text, out cz)))
                {
                    problems.text = "A fixed center needs x and z as numbers.";
                    return;
                }

                // The server's own validator, run here first, so an illegal stage is refused before it is sent rather than warned about after.
                string refusal = Refuse(f, t, r, Mode(mode), new Vector2(cx, cz));
                if (refusal != null)
                {
                    problems.text = refusal;
                    return;
                }

                problems.text = string.Empty;
                Send(written
                    ? MenuCommands.AddStage(f, t, r, new Vector2(cx, cz))
                    : MenuCommands.AddStage(f, t, r, Mode(mode)));
                ZonePanel.Refresh();
            }, primary: true);

            GameObject actions = LineRow(parent);

            Button clear = null;
            bool armed = false;

            clear = MenuWidgets.Press(actions.transform, "Clear all", () =>
            {
                // Two presses, because this throws away the whole plan and there is no undo.
                // A press is otherwise a decision in itself, which is why nothing else here asks twice.
                if (!armed)
                {
                    armed = true;
                    Label(clear, "Clear all? press again");
                    return;
                }

                Send(MenuCommands.ClearStages());
                ZonePanel.Refresh();
            }, width: 300f);
        }

        private static void Label(Button button, string text)
        {
            if (button == null) return;

            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = text.ToUpperInvariant();
                label.color = MenuWidgets.Accent;
            }
        }

        // Builds the plan the stage would produce and asks the real validator about it, so the panel and the server can never disagree on what is legal.
        // The trial stage has to carry the mode actually being added.
        // Hard-coding Bisector here made the panel validate a stage nobody was adding, so picking any other mode with no Bisector line configured was refused with a bisector error.
        private static string Refuse(float from, float to, float radius, CenterMode mode, Vector2 center)
        {
            ZonePlan plan = ZoneService.Plan;
            var trial = new ZonePlan { StartRadius = plan.StartRadius, StartCenter = plan.StartCenter };

            for (int i = 0; i < plan.Count; i++) trial.Add(plan.Stages[i]);

            trial.Add(new Stage
            {
                FromTime = from, ToTime = to, Radius = radius, Center = center, Mode = mode
            });

            var context = new ValidationContext
            {
                HasBisector = ZoneService.HasBisector,
                BisectorPoint = ZoneService.BisectorPoint,
                BisectorHeading = ZoneService.BisectorHeading,
                Solid = ZoneService.Solid,
                Damage = ZoneService.Damage,
                RoundSeconds = ZoneService.RoundSeconds
            };

            System.Collections.Generic.List<Finding> findings = PlanValidator.Validate(trial, context);

            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].Level == FindingLevel.Note) continue;

                return findings[i].Message;
            }

            return null;
        }

        /* ---------------- Actions ---------------- */

        private static readonly string[] PreviewModes = { "Off", "Timed", "Permanent" };
        private static readonly float[] PreviewSeconds = { 10f, 30f, 60f };

        public static void BuildActions(Transform parent)
        {
            BuildPreview(parent);
            BuildNextCircle(parent);
            BuildRound(parent);
        }

        private static void BuildPreview(Transform parent)
        {
            Head(parent, "Preview", "Only drawn on your screen");

            BuildModeChoice(parent);
            Note(parent, PreviewNote(CasterPreview.Mode));
            if (CasterPreview.Mode == PreviewMode.Timed) BuildTimed(parent);

            BuildFill(parent);
        }

        private static void BuildModeChoice(Transform parent)
        {
            GameObject modes = LineRow(parent);
            Caption(modes.transform, "Show stages", CaptionWidth);
            for (int i = 0; i < PreviewModes.Length; i++)
            {
                var mode = (PreviewMode)i;
                MenuWidgets.Press(modes.transform, PreviewModes[i], () => ChoosePreview(mode),
                                  primary: CasterPreview.Mode == mode);
            }
        }

        // PlanPreview rebuilds the panel when a preview starts or ends, so Hide is only offered while one runs.
        private static void BuildTimed(Transform parent)
        {
            GameObject row = LineRow(parent);
            Caption(row.transform, "Show for", CaptionWidth);

            foreach (float seconds in PreviewSeconds)
                MenuWidgets.Press(row.transform, $"{seconds:0}s", () => PlanPreview.Show(seconds));

            if (PlanPreview.IsShowing) MenuWidgets.Press(row.transform, "Hide", PlanPreview.Hide, primary: true);
        }

        private static void BuildFill(Transform parent)
        {
            Row(parent, new SliderRow { Title = "Fill", Min = 0f, Max = CasterPreview.MaxFillWidth, Value = CasterPreview.FillWidth },
                CasterPreview.SetFillWidth);
            Row(parent, new SliderRow { Title = "Fill opacity", Min = 0f, Max = CasterPreview.MaxFillPercent, Value = CasterPreview.FillPercent },
                CasterPreview.SetFill);
            Note(parent, "Rings use your wall color from the Display tab. Fill is how far in from the line the " +
                         "tint reaches, in meters, and Fill opacity is how strong it starts.");
        }

        private static void ChoosePreview(PreviewMode mode)
        {
            CasterPreview.SetMode(mode);
            PlanPreview.Hide();
            ZonePanel.Refresh();
        }

        private static string PreviewNote(PreviewMode mode)
        {
            switch (mode)
            {
                case PreviewMode.Timed:
                    return "Shows every stage still to come for the time you press, then fades out over its last " +
                           $"{RingFade.FadeSeconds:0} seconds.";
                case PreviewMode.Permanent:
                    return "Shows every stage still to come until you turn it off, and comes back every round.";
                default:
                    return "Nothing is drawn.";
            }
        }

        private static void BuildNextCircle(Transform parent)
        {
            Head(parent, "Next circle", "Only drawn on your screen");

            GameObject row = LineRow(parent);
            Caption(row.transform, "Show when closing", CaptionWidth);
            MenuWidgets.Check(row.transform, CasterPreview.NextCircle, on =>
            {
                CasterPreview.SetNextCircle(on);
                ZonePanel.Refresh();
            });

            Note(parent, "When a stage starts closing, where it will end fades in on the ground over " +
                         $"{RingFade.FadeSeconds:0} seconds and stays until the circle gets there.");
        }

        private static void BuildRound(Transform parent)
        {
            Head(parent, "Round", "Replies arrive as a private message");

            GameObject row = LineRow(parent);
            MenuWidgets.Press(row.transform, "Validate", () => Send(MenuCommands.Validate()));
            MenuWidgets.Press(row.transform, "Status", () => Send(MenuCommands.Status()));
            MenuWidgets.Press(row.transform, "Re-send", () => Send(MenuCommands.Push()));
            BuildAdvance(row.transform);

            Note(parent, "Advance starts the next stage now and brings every stage after it forward by the same " +
                         "amount, so the gaps between them are unchanged.");
        }

        private static void BuildAdvance(Transform row)
        {
            Button skip = null;
            bool armed = false;

            skip = MenuWidgets.Press(row, "Advance to next stage", () =>
            {
                // Two presses, like Clear all: it moves the round along for everybody and cannot be undone.
                if (!armed)
                {
                    armed = true;
                    Label(skip, "Advance? press again");
                    return;
                }

                Send(MenuCommands.AdvanceStage());
                ZonePanel.Refresh();
            }, width: 320f);
        }

        /* ---------------- Locked ---------------- */

        public static void BuildLocked(Transform parent)
        {
            Head(parent, "Admin tools locked", string.Empty);

            Note(parent, "These tools are available to server admins. Unlocking asks the server whether you " +
                         "are one. If you are whitelisted it will simply work, with nothing typed.");

            GameObject row = LineRow(parent);
            MenuWidgets.Press(row.transform, "Unlock admin tools", () =>
            {
                AdminAccess.Probe();
                ZonePanel.Sends(MenuCommands.Whoami());
            }, primary: true, width: 300f);

            if (!AdminAccess.Refused) return;

            Note(parent, "No reply, so this server does not consider you an admin. If it uses a password, " +
                         "enter it here.");

            GameObject login = LineRow(parent);
            TMP_InputField password = MenuWidgets.Field(login.transform, string.Empty, 320f, null);
            password.contentType = TMP_InputField.ContentType.Password;
            password.onSubmit.AddListener(value => AdminAccess.Login(value));

            MenuWidgets.Press(login.transform, "Log in", () => AdminAccess.Login(password.text));

            if (string.IsNullOrEmpty(AdminAccess.LoginProblem)) return;

            TextMeshProUGUI problem = MenuWidgets.Text(parent, AdminAccess.LoginProblem, MenuWidgets.Tiny,
                                                       MenuWidgets.Accent);
            problem.enableWordWrapping = true;
            MenuWidgets.Size(problem.gameObject, 0f, 40f);
        }

        /* ---------------- shared bits ---------------- */

        private static void Head(Transform parent, string title, string scope)
        {
            GameObject row = LineRow(parent);

            TextMeshProUGUI heading = MenuWidgets.Text(row.transform, title.ToUpperInvariant(),
                                                       MenuWidgets.Small, MenuWidgets.Dim);
            heading.characterSpacing = 10f;
            MenuWidgets.Size(heading.gameObject, 0f, 30f).flexibleWidth = 1f;

            if (!string.IsNullOrEmpty(scope))
            {
                TextMeshProUGUI note = MenuWidgets.Text(row.transform, scope, MenuWidgets.Tiny,
                                                        MenuWidgets.Faint, TextAlignmentOptions.Right);
                MenuWidgets.Size(note.gameObject, 520f, 30f);
            }

            GameObject rule = MenuWidgets.Node("Rule", parent);
            MenuWidgets.Panel(rule, MenuWidgets.Line);
            MenuWidgets.Size(rule, 0f, 1f);
        }

        // The height matters: a LayoutElement beats what the children want, so a row holding something taller than it says is centered in its own band and spills over its neighbors in both directions.
        private static GameObject LineRow(Transform parent, float height = 38f)
        {
            GameObject row = MenuWidgets.Node("Row", parent);
            MenuWidgets.Line_(row, 14f, new RectOffset(0, 0, 0, 0));
            MenuWidgets.Size(row, 0f, height);
            return row;
        }

        private static TextMeshProUGUI Caption(Transform parent, string text, float width, bool pending = false)
        {
            TextMeshProUGUI label = MenuWidgets.Text(parent, text, MenuWidgets.Body,
                                                     pending ? MenuWidgets.Accent : MenuWidgets.Ink);
            MenuWidgets.Size(label.gameObject, width, 30f);
            return label;
        }

        private static void Note(Transform parent, string text)
        {
            TextMeshProUGUI label = MenuWidgets.Text(parent, text, MenuWidgets.Tiny, MenuWidgets.Faint);
            label.enableWordWrapping = true;
            MenuWidgets.Size(label.gameObject, 0f, 40f);
        }

        private struct SliderRow
        {
            public string Title;
            public float Min;
            public float Max;
            public float Value;

            // Set by the Zone tab only: a staged edit turns the caption red, and the key lets Stage find it again.
            public bool Pending;
            public string Key;
        }

        private static Slider Row(Transform parent, SliderRow spec, System.Action<float> changed)
        {
            GameObject row = LineRow(parent);
            TextMeshProUGUI caption = Caption(row.transform, spec.Title, CaptionWidth, spec.Pending);
            if (spec.Key != null) Captions[spec.Key] = caption;

            TextMeshProUGUI readout = null;
            Slider bar = MenuWidgets.Bar(row.transform, spec.Min, spec.Max, spec.Value, v =>
            {
                readout.text = v.ToString(ReadoutFormat);
                changed?.Invoke(v);
            });

            readout = MenuWidgets.Text(row.transform, spec.Value.ToString(ReadoutFormat), MenuWidgets.Small,
                                       MenuWidgets.Dim);
            MenuWidgets.Size(readout.gameObject, SliderReadoutWidth, LabelHeight);
            return bar;
        }

        // Bounds come from SettingRanges, which is also what the server validates against, so the slider cannot offer a value that would be refused.
        // Shown units and wire units differ for Spread and Fade.
        private static void Admin(Transform parent, string title, float wire, string key)
        {
            SettingRange range = SettingRanges.Get(key);
            float shown = range.Shown(Staged(key, wire));

            var spec = new SliderRow
            {
                Title = title, Min = range.SliderMin, Max = range.SliderMax, Value = shown, Pending = Dirty(key), Key = key
            };
            Row(parent, spec, v => Stage(key, range.Wire(v)));
        }

        private static void Toggle(Transform parent, string title, bool on, string key)
        {
            GameObject row = LineRow(parent);
            Captions[key] = Caption(row.transform, title, CaptionWidth, Dirty(key));
            MenuWidgets.Check(row.transform, Staged(key, on), value => Stage(key, value));
        }

        private static void Send(string command)
        {
            GameFacade.Execute(command, logResult: false);
            ZonePanel.Sends(command);
        }

        private static CenterMode Mode(string name)
        {
            if (name == "Random") return CenterMode.Random;
            if (name == "Team") return CenterMode.Team;
            if (name == "Players") return CenterMode.Players;
            if (name == "Fixed") return CenterMode.Fixed;

            return CenterMode.Bisector;
        }

        private static string Channels(Color color) =>
            $"{Mathf.RoundToInt(color.r * 255f)}, {Mathf.RoundToInt(color.g * 255f)}, " +
            $"{Mathf.RoundToInt(color.b * 255f)}";

        private static string Point(Vector2 point) => $"{point.x:0.#},{point.y:0.#}";

        private static string Bisector() =>
            ZoneService.HasBisector
                ? $"{ZoneService.BisectorPoint.x:0.#},{ZoneService.BisectorPoint.y:0.#}," +
                  $"{ZoneService.BisectorHeading:0.#}"
                : "0,0,90";
    }
}
