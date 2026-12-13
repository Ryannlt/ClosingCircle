using Holdfast.Modding;
using System;
using System.Globalization;
using System.Text;
using UnityEngine;

// Everything the mod does to the world goes through a console command here and everything one side tells the other goes through the networking handle, so this file and ClosingCircleHoldfastMod are the only two that name a Holdfast type.

namespace ClosingCircle.Core
{
    public static class GameFacade
    {
        public const string PlanKey = "plan";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private static IModConsole _gameMethods;
        private static IModNetworking _networking;
        private static IClientModQueries _clientQueries;

        // Set while a press in XUI is being answered, so command replies go back to the panel rather than chat.
        private static StringBuilder _capture;

        public static bool Ready => _gameMethods != null;

        public static void Initialize(IModConsole gameMethods, IModNetworking networking,
                                      IClientModQueries clientQueries)
        {
            _gameMethods = gameMethods;
            _networking = networking;
            _clientQueries = clientQueries;
            _capture = null;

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

            // A refused command is always worth a warning.
            // Logging failures at DEBUG once hid a broadcast that was failing every time it fired, and nothing said so unless debug logging happened to be on.
            if (!success)
            {
                Logger.Log($"Command refused: '{command}' -> {output}", LogLevel.WARNING);
                return;
            }

            if (!logResult) return;

            Logger.Log($"Executed '{command}' -> output='{output}'", LogLevel.DEBUG);
        }

        // The reason is passed as None on purpose: SendPMWithActionReason skips the private message for exactly that value, and the wall is explanation enough.
        // An empty reason would suppress it too but would leave the admin action log reading 'Slap Reason: ' with nothing after it.
        public static void Slap(int playerId, int damage) =>
            Execute($"serverAdmin slap {playerId} {damage} None", logResult: false);

        // Silent for a plain id with coordinates: the chat notice in the teleport command only fires for the "teleport me to them" forms.
        public static void Teleport(int playerId, Vector3 position) =>
            Execute($"teleport {playerId} {N(position.x)},{N(position.y)},{N(position.z)}", logResult: false);

        // A velocity rather than a position, so the game moves the player itself and its own collisions keep them out of walls.
        // Knockdown is a word the command takes when wanted, not a true or false, so it is left off: this is a nudge back inside, not a hit.
        public static void Push(int playerId, Vector3 velocity, float seconds) =>
            Execute($"push {playerId} {N(velocity.x)},{N(velocity.y)},{N(velocity.z)} {N(seconds)}",
                    logResult: false);

        // Command feedback.
        // A panel request gets it back in the response.
        // A typed command gets it as a visible private message, because the game console shows the admin an error for every command it does not recognize, so this is the only place they learn it actually worked.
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

        // Top-level command, not a serverAdmin subcommand.
        // Commands run with an admin id of -1, which the game reads as a game message rather than an admin speaking.
        public static void Broadcast(string message) =>
            Execute($"broadcast {message}", logResult: false);

        // Server side.
        // The store hands this to every client, including anyone who connects later.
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

        public static bool SendToServer(string name, string text) =>
            _networking != null && _networking.SendModMessageToServer(name, Bytes(text));

        // Client side.
        // Null on a server, which is handed server queries instead.
        public static bool TryGetLocalPlayerId(out int playerId)
        {
            playerId = -1;
            return _clientQueries != null && _clientQueries.TryGetLocalPlayerId(out playerId);
        }

        // Invalid bytes decode to replacement characters rather than throwing, which suits input that has to be treated as hostile anyway.
        public static string Text(byte[] data) => data == null ? null : Encoding.UTF8.GetString(data);

        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text ?? string.Empty);

        private static string N(float value) => value.ToString("0.###", Invariant);
    }
}
