using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Systems;
using System.Collections.Generic;
using UnityEngine;

// A client who missed the last push falls back on its own config, where no center is resolved, and watches the zone close on the wrong place.

namespace ClosingCircle.Sync
{
    public static class PlanBroadcaster
    {
        // A connecting client is still loading the map, and its own copy of the mod is not listening yet, so a single push lands on nothing.
        // There is no ack channel, so try a few times and stop.
        private static readonly float[] Attempts = { 5f, 15f, 30f };

        // The mod reloads every round, so the server cannot remember who stayed connected through the map change.
        // Their clients load several seconds after the server and miss the round-start push, and someone in free roam never spawns to be caught up.
        // So the whole server is sent the plan again a few times while everyone finishes loading.
        private static readonly float[] RoundStartAttempts = { 5f, 15f, 30f, 60f };

        private static int _sentRevision = -1;

        private static float _roundStartedAt;
        private static int _nextRoundStartAttempt;

        // Everyone who connected this round, against when their catch-up clock started.
        private static readonly Dictionary<int, float> Connected = new Dictionary<int, float>();

        // Who still needs the plan, against the index of their next attempt.
        private static readonly Dictionary<int, int> Pending = new Dictionary<int, int>();

        private static readonly List<int> Scratch = new List<int>();

        public static void Reset()
        {
            _sentRevision = -1;
            Pending.Clear();
            Connected.Clear();

            _roundStartedAt = Time.time;
            _nextRoundStartAttempt = 0;
        }

        public static void OnConnected(int playerId) => Queue(playerId);

        public static void OnLeft(int playerId)
        {
            Connected.Remove(playerId);
            Pending.Remove(playerId);
        }

        // Cheap enough for every frame: an int compare, with work only when something moved.
        public static void Step()
        {
            CatchUp();
            CatchUpRoundStart();

            if (_sentRevision == ZoneService.Revision) return;

            _sentRevision = ZoneService.Revision;
            PushToAll();
        }

        private static void CatchUpRoundStart()
        {
            if (_nextRoundStartAttempt >= RoundStartAttempts.Length) return;
            if (Time.time - _roundStartedAt < RoundStartAttempts[_nextRoundStartAttempt]) return;

            _nextRoundStartAttempt++;
            PushToAll();
        }

        public static void PushToAll()
        {
            foreach (string chunk in Chunks())
                GameFacade.Execute($"serverAdmin quietBroadcastMessage {chunk}", logResult: false);

            Logger.Log($"Pushed zone revision {ZoneService.Revision} to all clients.", LogLevel.DEBUG);
        }

        // The spawn and preview paths.
        // Both also settle the retries: they have the plan now.
        public static void PushTo(int playerId)
        {
            if (PlayerRegistry.IsBot(playerId)) return;

            Pending.Remove(playerId);
            Send(playerId);
        }

        private static void Queue(int playerId)
        {
            // A bot has no client to draw anything and cannot be sent a private message, so queueing one only buys a refused command per retry.
            if (PlayerRegistry.IsBot(playerId)) return;

            Connected[playerId] = Time.time;
            Pending[playerId] = 0;
        }

        private static void CatchUp()
        {
            if (Pending.Count == 0) return;

            Scratch.Clear();
            foreach (KeyValuePair<int, int> player in Pending)
                if (Time.time - Connected[player.Key] >= Attempts[player.Value]) Scratch.Add(player.Key);

            for (int i = 0; i < Scratch.Count; i++)
            {
                int playerId = Scratch[i];
                int next = Pending[playerId] + 1;

                if (next < Attempts.Length) Pending[playerId] = next;
                else Pending.Remove(playerId);

                // Send rather than PushTo, which would drop the attempts still to come.
                Send(playerId);
            }
        }

        private static void Send(int playerId)
        {
            foreach (string chunk in Chunks())
                GameFacade.Execute($"serverAdmin quietPrivateMessage {playerId} {chunk}", logResult: false);

            Logger.Log($"Pushed zone revision {ZoneService.Revision} to player {playerId}.", LogLevel.DEBUG);
        }

        private static string[] Chunks() =>
            PlanCodec.Chunk(PlanCodec.Encode(Capture()), ZoneService.Revision);

        public static ZoneState Capture()
        {
            var stages = new List<Stage>(ZoneService.Plan.Count);
            for (int i = 0; i < ZoneService.Plan.Count; i++) stages.Add(ZoneService.Plan.Stages[i]);

            return new ZoneState
            {
                Enabled = ZoneService.Enabled,
                Solid = ZoneService.Solid,
                ForceDisplay = ZoneService.ForceDisplay,
                Hud = ZoneService.Hud,
                Sides = ZoneService.Shape.Sides,
                Rotation = ZoneService.Shape.Rotation,
                StartRadius = ZoneService.Plan.StartRadius,
                StartCenter = ZoneService.Plan.StartCenter,
                Stages = stages,
                ColorR = Mathf.RoundToInt(ZoneService.Color.r * 255f),
                ColorG = Mathf.RoundToInt(ZoneService.Color.g * 255f),
                ColorB = Mathf.RoundToInt(ZoneService.Color.b * 255f),
                OpacityPercent = ZoneService.Opacity * 100f,
                Height = ZoneService.Height,
                Fade = ZoneService.Fade,
                Blur = ZoneService.Blur,
                Announce = ZoneService.Announce,
                Damage = ZoneService.Damage,
                Spread = ZoneService.Spread,
                HasBisector = ZoneService.HasBisector,
                BisectorPoint = ZoneService.BisectorPoint,
                BisectorHeading = ZoneService.BisectorHeading
            };
        }
    }
}
