using System.Collections.Generic;

// Server side. Who may drive the circle through the panel. The rc path needs no list, because the game itself only
// runs rc commands for logged-in admins. A mod request carries no such check, so the server keeps one.
//
// Filled from three places, since none of them sees everyone: the admin list when a player joins, a password
// login when it happens, and any rc command, which also covers a login from an earlier round that this round's
// list never saw.

namespace ClosingCircle.Systems
{
    public static class AdminRegistry
    {
        private static readonly HashSet<int> Admins = new HashSet<int>();

        public static void Reset() => Admins.Clear();

        public static void Grant(int playerId) => Admins.Add(playerId);

        public static void Revoke(int playerId) => Admins.Remove(playerId);

        public static bool IsAdmin(int playerId) => Admins.Contains(playerId);
    }
}
