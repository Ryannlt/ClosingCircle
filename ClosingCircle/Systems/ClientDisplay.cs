using ClosingCircle.Domain;
using UnityEngine;

// Cosmetic only: Solid and Damage are not here, because a client that could switch those off could walk out of a lethal zone unharmed.
// PlanReceiver overwrites ZoneService on every push, so the look is held here as one optional override and the visual asks here instead.

namespace ClosingCircle.Systems
{
    public static class ClientDisplay
    {
        private const string StoreKey = "Display";

        private static bool _loaded;
        private static bool _has;
        private static DisplaySettings _mine;

        public static bool HasOverride => _has;

        public static DisplaySettings Mine => _mine;

        // The server's answer to a change made in XUI: a look to save, or the server's own.
        public static void Follow(string text)
        {
            if (text == LookState.ServerLook) ResetToServer();
            else if (!Import(text, out string problem)) Logger.Log($"The server sent a look this build cannot read: {problem}", LogLevel.WARNING);
        }

        // What the visual watches instead of ZoneService.LookVersion, because the look can now change from either side.
        // Both halves only ever count up, so their sum is a safe change detector.
        public static int LookVersion => ZoneService.LookVersion + _revision;

        private static int _revision;

        // Called once the client knows who it is, since the store is scoped per steam id.
        public static void Load(ulong steamId)
        {
            ClientPrefs.SetScope(steamId);

            _loaded = true;
            _has = false;

            string stored = ClientPrefs.Get(StoreKey, string.Empty);
            if (string.IsNullOrEmpty(stored)) return;

            if (DisplayCodec.TryDecode(stored, out DisplaySettings settings, out string problem))
            {
                _mine = settings;
                _has = true;
                _revision++;
                return;
            }

            // A stored string this build cannot read is dropped rather than argued with, so an old format cannot leave somebody stuck with no way back to the server's look.
            Logger.Log($"Stored display settings were discarded: {problem}", LogLevel.DEBUG);
            ClientPrefs.Clear(StoreKey);
        }

        // The server can insist everyone sees its own circle.
        // The override is kept rather than cleared, so a player's look comes straight back on a server that does not force one.
        public static bool Forced => ZoneService.ForceDisplay && !AdminAccess.IsAdmin;

        public static DisplaySettings Effective()
        {
            DisplaySettings server = ZoneService.Look;

            if (!_has) return server;
            if (!Forced) return _mine;

            // Forced means the server's wall, but the HUD stays the player's own business: it shows what anyone can already see, so forcing it would restrict without protecting anything.
            server.Hud = _mine.Hud;
            return server;
        }

        public static void Apply(DisplaySettings settings)
        {
            _mine = DisplayCodec.Clamp(settings);
            _has = true;
            _revision++;

            if (_loaded) ClientPrefs.Set(StoreKey, DisplayCodec.Encode(_mine));
        }

        public static void ResetToServer()
        {
            _has = false;
            _revision++;

            if (_loaded) ClientPrefs.Clear(StoreKey);
        }

        public static string Export() => DisplayCodec.Encode(Effective());

        public static bool Import(string text, out string problem)
        {
            if (!DisplayCodec.TryDecode(text, out DisplaySettings settings, out problem)) return false;

            Apply(settings);
            return true;
        }

        /* What the visual layer actually asks for, so nothing else has to know an override exists. */

        public static Color Color => Effective().Color;

        public static Color Tinted
        {
            get
            {
                DisplaySettings look = Effective();
                Color color = look.Color;
                return new Color(color.r, color.g, color.b, look.OpacityPercent / 100f);
            }
        }

        public static float Height => Effective().Height;

        public static float Fade => Effective().FadePercent / 100f;

        public static float Blur => Effective().BlurPercent / 100f;

        public static bool Hud => Effective().Hud;
    }
}
