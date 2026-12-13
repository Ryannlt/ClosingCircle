// In one place so neither side can drift.

namespace ClosingCircle.Sync
{
    public static class ModMessages
    {
        // Server to one client: preview seconds, the look to use and save, the caster settings to use and save, and what this player may do (AdminAccess).
        public const string Preview = "preview";
        public const string Look = "look";
        public const string Caster = "caster";
        public const string Rights = "rights";

        // Client to server, once the client has loaded: a LookState.
        public const string State = "state";
    }
}
