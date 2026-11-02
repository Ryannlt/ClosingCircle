using Holdfast.Modding;
using System;
using System.Globalization;
using System.Text;
using UnityEngine;

// The only route out to the game. Everything the mod does to the world goes through a console command here, and
// everything one side tells the other goes through the networking handle, so this file and
// ClosingCircleHoldfastMod are the only two that name a Holdfast type.

namespace ClosingCircle.Core
{
    public static class GameFacade
    {
        public const string PlanKey = "plan";

        // Long enough to cover a round trip on a bad connection, short enough that the panel does not feel broken
        // while it waits.
        private const float RequestTimeout = 5f;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private static IModConsole _gameMethods;
        private static IModNetworking _networking;
        private static IClientModQueries _clientQueries;

        // Set while a panel request is being answered, so command replies go back in the response rather than chat.
        private static StringBuilder _capture;

        // The pad chords tried for opening the panel, a held modifier plus a pressed control, in order of
        // preference. The first the game leaves free is used, its bare control included, because a game action on
        // the bare control would still fire alongside the chord.
        private static readonly GamepadBinding[] PanelChords =
        {
            GamepadBinding.For(GamepadElement.Center1, GamepadModifier.LeftShoulder1),
            GamepadBinding.For(GamepadElement.Center1, GamepadModifier.RightShoulder1),
            GamepadBinding.For(GamepadElement.RightStickButton, GamepadModifier.LeftStickButton),
            GamepadBinding.For(GamepadElement.DPadUp, GamepadModifier.LeftShoulder1 | GamepadModifier.RightShoulder1),
            GamepadBinding.For(GamepadElement.DPadDown, GamepadModifier.LeftShoulder1 | GamepadModifier.RightShoulder1)
        };

        // The panel holds the game's UI-focus flag while it is open, and a closed panel can be wanted over the
        // escape menu or a death screen, so only typing in chat or the console keeps the key from reading.
        private const InputStateFlags PanelGates =
            InputStateFlags.IncludeWhileMenuOpen | InputStateFlags.IncludeWhileCursorUnlocked |
            InputStateFlags.IncludeWhileDead | InputStateFlags.IncludeWhileSpectating |
            InputStateFlags.IncludeWhileScoreboardOpen | InputStateFlags.IncludeWhileWheelOpen;

        private const InputStateFlags EveryGate = PanelGates | InputStateFlags.IncludeWhileChatOpen |
                                                  InputStateFlags.IncludeWhileConsoleOpen;

        private static InputBindingSet _panelKeys;
        private static bool _panelKeysChosen;

        public static bool Ready => _gameMethods != null;

        // From the sign-in platform the game reports. Unity's own Application.isConsolePlatform is stripped from
        // the game, and calling it threw while the panel was being built, leaving the window empty.
        public static bool OnConsole { get; private set; }

        public static void NotePlatform(PlayerPlatform platform) =>
            OnConsole = platform == PlayerPlatform.Xbox || platform == PlayerPlatform.PSN;

        public static void Initialize(IModConsole gameMethods, IModNetworking networking,
                                      IClientModQueries clientQueries)
        {
            _gameMethods = gameMethods;
            _networking = networking;
            _clientQueries = clientQueries;
            _capture = null;
            _panelKeysChosen = false;

            Logger.Log(gameMethods == null ? "Game methods were not supplied." : "Game methods ready.",
                       gameMethods == null ? LogLevel.ERROR : LogLevel.INFO);

            if (networking == null)
                Logger.Log("No networking handle was supplied, so the zone cannot be shared.", LogLevel.ERROR);
        }

        // logResult=false marks a routine command so a busy round does not flood the log.
        public static void Execute(string command, bool logResult = true)
        {
            if (_gameMethods == null)
            {
                Logger.Log($"Cannot execute '{command}', game methods are not ready.", LogLevel.ERROR);
                return;
            }

            bool success = _gameMethods.Execute(command, out string output, out Exception exception, -1);

            if (exception != null)
            {
                Logger.Log($"Failed to execute '{command}': {exception}", LogLevel.ERROR);
                return;
            }

            // A refused command is always worth a warning. Logging failures at DEBUG once hid a broadcast that
            // was failing every time it fired, and nothing said so unless debug logging happened to be on.
            if (!success)
            {
                Logger.Log($"Command refused: '{command}' -> {output}", LogLevel.WARNING);
                return;
            }

            if (!logResult) return;

            Logger.Log($"Executed '{command}' -> output='{output}'", LogLevel.DEBUG);
        }

        // The reason is passed as None on purpose: SendPMWithActionReason skips the private message for exactly
        // that value, and the wall is explanation enough. An empty reason would suppress it too but would leave
        // the admin action log reading 'Slap Reason: ' with nothing after it.
        public static void Slap(int playerId, int damage) =>
            Execute($"serverAdmin slap {playerId} {damage} None", logResult: false);

        // Silent for a plain id with coordinates: the chat notice in the teleport command only fires for the
        // "teleport me to them" forms.
        public static void Teleport(int playerId, Vector3 position) =>
            Execute($"teleport {playerId} {N(position.x)},{N(position.y)},{N(position.z)}", logResult: false);

        // A velocity rather than a position, so the game moves the player itself and its own collisions keep them
        // out of walls. Knockdown is a word the command takes when wanted, not a true or false, so it is left off:
        // this is a nudge back inside, not a hit.
        public static void Push(int playerId, Vector3 velocity, float seconds) =>
            Execute($"push {playerId} {N(velocity.x)},{N(velocity.y)},{N(velocity.z)} {N(seconds)}",
                    logResult: false);

        // Command feedback. A panel request gets it back in the response. A typed command gets it as a visible
        // private message, because the game console shows the admin an error for every command it does not
        // recognize, so this is the only place they learn it actually worked.
        public static void Reply(int playerId, string message)
        {
            if (_capture != null)
            {
                if (_capture.Length > 0) _capture.Append('\n');
                _capture.Append(message);
                return;
            }

            if (playerId < 0)
            {
                Logger.Log(message, LogLevel.INFO);
                return;
            }

            Execute($"serverAdmin privateMessage {playerId} {message}", logResult: false);
        }

        public static void BeginCapture() => _capture = new StringBuilder();

        public static string EndCapture()
        {
            string captured = _capture != null ? _capture.ToString() : string.Empty;
            _capture = null;
            return captured;
        }

        // Top-level command, not a serverAdmin subcommand. Commands run with an admin id of -1, which the game
        // reads as a game message rather than an admin speaking.
        public static void Broadcast(string message) =>
            Execute($"broadcast {message}", logResult: false);

        // Server side. The store hands this to every client, including anyone who connects later.
        public static bool PublishPlan(string payload)
        {
            if (_networking == null) return false;

            bool stored = _networking.SessionDataStore.SetValue(PlanKey, Bytes(payload));
            if (!stored)
                Logger.Log($"The session store refused the zone plan ({payload.Length} characters).",
                           LogLevel.WARNING);

            return stored;
        }

        // Client side, for a plan that was already in the store before this client loaded.
        public static string ReadPlan()
        {
            if (_networking == null) return null;

            return _networking.SessionDataStore.TryGetValue(PlanKey, out byte[] value) ? Text(value) : null;
        }

        public static void SendToPlayer(int playerId, string name, string text)
        {
            if (_networking != null && _networking.SendModMessageToPlayer(playerId, name, Bytes(text))) return;

            Logger.Log($"Could not send '{name}' to player {playerId}.", LogLevel.WARNING);
        }

        public static bool RequestFromServer(string name, string text, Action<string> onReply, Action onTimeout)
        {
            if (_networking == null) return false;

            return _networking.SendModMessageRequestToServer(name, Bytes(text), data => onReply(Text(data)),
                                                             onTimeout, RequestTimeout);
        }

        public static void Respond(int requestId, string text)
        {
            if (_networking != null && _networking.SendModMessageResponse(requestId, Bytes(text))) return;

            Logger.Log($"Could not answer request {requestId}.", LogLevel.WARNING);
        }

        // Client side. Null on a server, which is handed server queries instead.
        public static bool TryGetLocalPlayerId(out int playerId)
        {
            playerId = -1;
            return _clientQueries != null && _clientQueries.TryGetLocalPlayerId(out playerId);
        }

        // Client side. Whichever device the player last touched, which decides both the hint and how the panel is
        // driven.
        public static bool UsingGamepad =>
            _clientQueries != null && _clientQueries.ActiveInputDevice == InputDeviceKind.Gamepad;

        // F3 on a keyboard, the chosen chord on a pad, read through the game so remaps and the active device are
        // already accounted for. Without client queries it falls back to the key alone.
        public static bool PanelKeyPressed()
        {
            if (_clientQueries == null) return Input.GetKeyDown(KeyCode.F3);
            if (!_panelKeysChosen) ChoosePanelKeys();

            return _clientQueries.TryGetInputBindingState(_panelKeys, out QueryInputState state, PanelGates) &&
                   state.PressedThisFrame;
        }

        // The key as the player's own device prints it: "F3", or "L1 + Share" on a DualSense and "LB + View" on
        // an Xbox pad.
        public static string PanelKeyLabel()
        {
            if (_clientQueries == null) return "F3";
            if (!_panelKeysChosen) ChoosePanelKeys();

            var text = new StringBuilder();
            if (UsingGamepad) _clientQueries.AppendInputBindingLabel(_panelKeys.Gamepad, text);
            else _clientQueries.AppendInputBindingLabel(_panelKeys.Desktop, text);

            return text.Length > 0 ? text.ToString() : "F3";
        }

        public static string PadLabel(PadInput input)
        {
            if (_clientQueries == null) return input.ToString();

            var text = new StringBuilder();
            _clientQueries.AppendInputBindingLabel(PadBinding(input), text);
            return text.Length > 0 ? text.ToString() : input.ToString();
        }

        public static bool PadPressed(PadInput input) => ReadPad(PadBinding(input), out QueryInputState state) &&
                                                         state.PressedThisFrame;

        public static bool PadHeld(PadInput input) => ReadPad(PadBinding(input), out QueryInputState state) &&
                                                      state.IsHeld;

        // -1 to 1 on each axis, up and right positive.
        public static Vector2 PadStick() =>
            Stick(ModInputAction.Horizontal, ModInputAction.Vertical, GamepadElement.LeftStickX,
                  GamepadElement.LeftStickY);

        public static Vector2 PadRightStick() =>
            Stick(ModInputAction.RotateCameraHorizontal, ModInputAction.RotateCameraVertical,
                  GamepadElement.RightStickX, GamepadElement.RightStickY);

        // The game's own movement and camera actions first, which on a pad are the two sticks and follow the
        // player's remaps. Reading the stick elements directly gave zero on every read in game, a DualSense moved
        // or not, so those stay only as the fallback.
        private static Vector2 Stick(ModInputAction x, ModInputAction y, GamepadElement xElement,
                                     GamepadElement yElement)
        {
            var value = new Vector2(ActionAxis(x), ActionAxis(y));
            if (value.sqrMagnitude > 0.0001f) return value;

            return new Vector2(Axis(xElement), Axis(yElement));
        }

        private static float ActionAxis(ModInputAction action)
        {
            if (_clientQueries == null ||
                !_clientQueries.TryGetInputActionState(action, out QueryInputState state, EveryGate)) return 0f;

            return Mathf.Clamp(state.AxisValue, -1f, 1f);
        }

        // Each half read on its own and subtracted. A whole-axis read came back unsigned in game, which left the
        // color wheel only ever turning clockwise and pinned to its rim.
        private static float Axis(GamepadElement element) =>
            Half(element, AxisDirection.Positive) - Half(element, AxisDirection.Negative);

        private static float Half(GamepadElement element, AxisDirection direction)
        {
            if (!ReadPad(GamepadBinding.For(element, GamepadModifier.None, direction), out QueryInputState state) ||
                !state.IsHeld) return 0f;

            float value = Mathf.Abs(state.AxisValue);
            return value > 0.01f ? Mathf.Clamp01(value) : 1f;
        }

        // Every way of reading the left stick's x axis side by side, for the log, since none of them steered the
        // color wheel in game.
        public static string DescribeSticks()
        {
            var text = new StringBuilder();
            Describe(text, "LX full", GamepadBinding.For(GamepadElement.LeftStickX));
            Describe(text, " LX+", GamepadBinding.For(GamepadElement.LeftStickX, GamepadModifier.None, AxisDirection.Positive));
            Describe(text, " LX-", GamepadBinding.For(GamepadElement.LeftStickX, GamepadModifier.None, AxisDirection.Negative));
            Describe(text, " RX full", GamepadBinding.For(GamepadElement.RightStickX));
            text.Append(" move=").Append(ActionAxis(ModInputAction.Horizontal).ToString("0.00", Invariant))
                .Append(',').Append(ActionAxis(ModInputAction.Vertical).ToString("0.00", Invariant));
            text.Append(" camera=").Append(ActionAxis(ModInputAction.RotateCameraHorizontal).ToString("0.00", Invariant))
                .Append(',').Append(ActionAxis(ModInputAction.RotateCameraVertical).ToString("0.00", Invariant));
            text.Append(" device=").Append(_clientQueries != null ? _clientQueries.ActiveInputDevice.ToString() : "none");
            return text.ToString();
        }

        private static void Describe(StringBuilder text, string name, GamepadBinding binding)
        {
            bool read = ReadPad(binding, out QueryInputState state);
            text.Append(name).Append('=').Append(read ? "ok" : "unread")
                .Append(" held ").Append(state.IsHeld ? 1 : 0)
                .Append(" value ").Append(state.AxisValue.ToString("0.00", Invariant))
                .Append(" from ").Append(state.SourceDevice.ToString());
        }

        private static bool ReadPad(GamepadBinding binding, out QueryInputState state)
        {
            state = default;
            return _clientQueries != null && _clientQueries.TryGetInputBindingState(binding, out state, EveryGate);
        }

        private static GamepadBinding PadBinding(PadInput input)
        {
            switch (input)
            {
                case PadInput.Up: return GamepadBinding.For(GamepadElement.DPadUp);
                case PadInput.Down: return GamepadBinding.For(GamepadElement.DPadDown);
                case PadInput.Left: return GamepadBinding.For(GamepadElement.DPadLeft);
                case PadInput.Right: return GamepadBinding.For(GamepadElement.DPadRight);
                case PadInput.Submit: return GamepadBinding.For(GamepadElement.ActionBottomRow1);
                case PadInput.Cancel: return GamepadBinding.For(GamepadElement.ActionBottomRow2);
                case PadInput.PreviousTab: return GamepadBinding.For(GamepadElement.LeftShoulder1);
                case PadInput.NextTab: return GamepadBinding.For(GamepadElement.RightShoulder1);
                case PadInput.Backspace: return GamepadBinding.For(GamepadElement.ActionTopRow1);
                case PadInput.Space: return GamepadBinding.For(GamepadElement.ActionTopRow2);
                default: return GamepadBinding.For(GamepadElement.Center2);
            }
        }

        // Asked once per load, against the player's live binds, so a remap or another platform's defaults pick a
        // different chord rather than fight the game for one.
        private static void ChoosePanelKeys()
        {
            _panelKeysChosen = true;
            _panelKeys = new InputBindingSet { Desktop = KeyboardMouseBinding.ForKey(KeyCode.F3) };

            GamepadBinding shared = default;

            for (int i = 0; i < PanelChords.Length; i++)
            {
                if (!_clientQueries.TryGetInputBindingInfo(PanelChords[i], out QueryInputBindingInfo info)) continue;
                if (info.ExactBoundActionCount > 0) continue;

                if (info.BareBoundActionCount > 0)
                {
                    if (shared.IsEmpty) shared = PanelChords[i];
                    continue;
                }

                _panelKeys.Gamepad = PanelChords[i];
                Logger.Log($"The panel opens with {Label(PanelChords[i])} on a controller.", LogLevel.INFO);
                return;
            }

            _panelKeys.Gamepad = shared.IsEmpty ? PanelChords[0] : shared;
            Logger.Log($"Every controller chord tried shares a control with the game, so the panel opens with " +
                       $"{Label(_panelKeys.Gamepad)}, which may also trigger that game action.", LogLevel.WARNING);
        }

        private static string Label(GamepadBinding binding)
        {
            var text = new StringBuilder();
            _clientQueries.AppendInputBindingLabel(binding, text);
            return text.ToString();
        }

        // Invalid bytes decode to replacement characters rather than throwing, which suits input that has to be
        // treated as hostile anyway.
        public static string Text(byte[] data) => data == null ? null : Encoding.UTF8.GetString(data);

        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text ?? string.Empty);

        private static string N(float value) => value.ToString("0.###", Invariant);
    }
}
