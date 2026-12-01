using ClosingCircle.Domain;
using UnityEngine;

// Cosmetic only: Solid and Damage are not here, because a client that could switch those off could walk out of a lethal zone unharmed.
// PlanReceiver overwrites ZoneService on every push, so the look is held here as one optional override and the visual asks here instead.

namespace ClosingCircle.Systems
{
    public static class ClientDisplay
    {
        private const string StoreKey = "Display";
        private const string SeenPanelKey = "SeenPanel";
        private const string RoundKey = "LastRound.";

        // The look is kept in percent, as the panel and the config show it, and the materials want 0 to 1.
        private const float Percent = 100f;

        private static int _pendingRound;
        private static string _pendingServer;

        private static bool _loaded;
        private static bool _has;
        private static DisplaySettings _mine;

        public static bool HasOverride => _has;

        // What the visual watches instead of ZoneService.LookVersion, because the look can now change from either side.
        // Both halves only ever count up, so their sum is a safe change detector.
        public static int LookVersion => ZoneService.LookVersion + _revision;

        private static int _revision;

        // Whether this player has ever opened the panel, which is what retires the hotkey hint.
        public static bool SeenPanel { get; private set; }

        public static void NotePanelOpened()
        {
            if (SeenPanel) return;

            SeenPanel = true;
            ClientPrefs.SetBool(SeenPanelKey, true);
        }

        // The hint is shown once per server session, so someone who learned the key on another server is still told it here.
        // A server's round numbering restarts when the server does, which is the only session signal a client gets, since the mod reloads on every map change.
        public static void NoteRound(int roundId, string serverName)
        {
            // Load scopes the store by steam id, so writing before it has run would use the wrong keys.
            if (!_loaded)
            {
                _pendingRound = roundId;
                _pendingServer = serverName;
                return;
            }

            string key = RoundKey + (serverName ?? string.Empty);
            int last = ClientPrefs.GetInt(key, 0);

            ClientPrefs.SetInt(key, roundId);

            // Unknown server, or one whose numbering has gone backwards, which means it restarted.
            if (last != 0 && roundId > last) return;

            SeenPanel = false;
            ClientPrefs.SetBool(SeenPanelKey, false);
        }

        // Called once the client knows who it is, since the store is scoped per steam id.
        public static void Load(ulong steamId)
        {
            ClientPrefs.SetScope(steamId);

            _loaded = true;
            _has = false;
            SeenPanel = ClientPrefs.GetBool(SeenPanelKey, false);

            if (_pendingServer != null)
            {
                int round = _pendingRound;
                string server = _pendingServer;

                _pendingServer = null;
                NoteRound(round, server);
            }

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

        // The server's look, which is also what a player without an override sees.
        public static DisplaySettings FromServer() => new DisplaySettings
        {
            Color = ZoneService.Color,
            OpacityPercent = ZoneService.Opacity * Percent,
            Height = ZoneService.Height,
            FadePercent = ZoneService.Fade * Percent,
            BlurPercent = ZoneService.Blur * Percent,
            Hud = ZoneService.Hud
        };

        // The server can insist everyone sees its own circle.
        // The override is kept rather than cleared, so a player's look comes straight back on a server that does not force one.
        public static bool Forced => ZoneService.ForceDisplay && !AdminAccess.IsAdmin;

        public static DisplaySettings Effective()
        {
            DisplaySettings server = DisplayCodec.Clamp(FromServer());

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
                return new Color(color.r, color.g, color.b, look.OpacityPercent / Percent);
            }
        }

        public static float Height => Effective().Height;

        public static float Fade => Effective().FadePercent / Percent;

        public static float Blur => Effective().BlurPercent / Percent;

        public static bool Hud => Effective().Hud;
    }
}
