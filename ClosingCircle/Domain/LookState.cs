// What a player's PC keeps for itself: their own look, if they set one, and their caster settings.
// The client reports it when the mod loads and the server sends back every change made in XUI, so both sides write it through this one codec.

namespace ClosingCircle.Domain
{
    public struct LookState
    {
        // Stands for "no look of my own", so the server's config decides.
        public const string ServerLook = "server";
        private const char Separator = '\n';
        private const int Parts = 2;

        public bool HasOwn;
        public DisplaySettings Look;
        public CasterSettings Caster;

        public static LookState None => new LookState { Caster = CasterSettings.Default };

        public string Encode() => EncodeLook(HasOwn, Look) + Separator + Caster.Encode();

        public static string EncodeLook(bool hasOwn, DisplaySettings look) => hasOwn ? DisplayCodec.Encode(look) : ServerLook;

        public static bool TryDecode(string text, out LookState state)
        {
            state = None;
            string[] parts = (text ?? string.Empty).Split(Separator);
            if (parts.Length != Parts) return false;

            bool own = parts[0] != ServerLook;
            DisplaySettings look = default;
            if (own && !DisplayCodec.TryDecode(parts[0], out look, out _)) return false;
            if (!CasterSettings.TryDecode(parts[1], out CasterSettings caster)) return false;

            state = new LookState { HasOwn = own, Look = look, Caster = caster };
            return true;
        }
    }
}
