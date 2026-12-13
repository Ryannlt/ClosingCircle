// What the server lets this player do on their own screen: admins are exempt from ForceDisplay, and casters (circle.caster, or an admin) see the stage rings.
// The server answers this client's look report with its rights and sends them again whenever they change, so nothing here is asked for twice.

namespace ClosingCircle.Systems
{
    public static class AdminAccess
    {
        public const string AdminRight = "admin";
        public const string CasterRight = "caster";

        public static bool IsAdmin { get; private set; }
        public static bool MayPreview { get; private set; }

        // Whether the server has answered at all this load.
        public static bool Heard { get; private set; }

        public static void Reset()
        {
            IsAdmin = false;
            MayPreview = false;
            Heard = false;
        }

        public static void Grant(string rights)
        {
            Heard = true;
            string[] words = (rights ?? string.Empty).Split(',');
            bool admin = System.Array.IndexOf(words, AdminRight) >= 0;
            MayPreview = System.Array.IndexOf(words, CasterRight) >= 0;
            if (admin == IsAdmin) return;

            IsAdmin = admin;
            // ForceDisplay exempts an admin, so their own look is due back, or due away.
            ZoneService.MarkLookChanged();
        }
    }
}
