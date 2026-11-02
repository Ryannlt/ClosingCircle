// The names of the mod messages and requests the two sides exchange, in one place so neither side can drift.

namespace ClosingCircle.Sync
{
    public static class ModMessages
    {
        // Server to one client.
        public const string Preview = "preview";
        public const string Granted = "granted";

        // Client to server, as requests.
        public const string Probe = "whoami";
        public const string Command = "command";

        // A probe's two answers. A command from someone who is not an admin is answered Denied too.
        public const string Admin = "admin";
        public const string Denied = "denied";
    }
}
