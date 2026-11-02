using ClosingCircle.Core;
using UnityEngine;

// Which player this client is, and where they are. The client queries name the local player's id outright, and
// OnPlayerSpawned hands over the object.

namespace ClosingCircle.Systems
{
    public static class LocalPlayer
    {
        private static GameObject _body;

        // A free-roaming admin is a camera, not a participant, so nothing the zone does should apply to them.
        public static bool FreeFlying { get; private set; }

        public static void Reset()
        {
            _body = null;
            FreeFlying = false;
        }

        // Raised on this client for its own player only, so there is no id to match against.
        public static void OnFreeflight(bool flying) => FreeFlying = flying;

        public static void OnSpawned(int playerId, GameObject body)
        {
            if (!IsMe(playerId)) return;

            _body = body;
        }

        public static void OnLeft(int playerId)
        {
            if (!IsMe(playerId)) return;

            _body = null;
        }

        // False while spectating, in free flight, or before the first spawn, which all read as "nowhere in
        // particular" and are handled by the caller rather than guessed at here.
        public static bool TryGetGroundPosition(out Vector2 position)
        {
            position = Vector2.zero;
            if (_body == null) return false;

            Vector3 world = _body.transform.position;
            position = new Vector2(world.x, world.z);
            return true;
        }

        private static bool IsMe(int playerId) => GameFacade.TryGetLocalPlayerId(out int me) && me == playerId;
    }
}
