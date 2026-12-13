using System.Globalization;

// This file is copied into every module (shared code is copied), so a change goes into every copy and the protocol version.
namespace ClosingCircle.Shared.Panel.Protocol
{
    // The protocol's version rules (XUI-PROTOCOL.md, Versions):
    // Version (the major) goes up for a change an older reader would draw wrong, Revision (the minor) for an additive key or block an older reader skips.
    // A reader takes its own major and the one before it; a page from a newer major draws as a note instead of drawing wrong.
    public static class Compat
    {
        public const int Version = 1;
        public const int Revision = 0;
        private const char Dot = '.';

        public static string Text => Of(Version, Revision);

        public static string Of(int major, int minor) => $"{major.ToString(CultureInfo.InvariantCulture)}.{minor.ToString(CultureInfo.InvariantCulture)}";

        // "1.0", "1" or "v1.0".
        public static bool TryParse(string text, out int major, out int minor)
        {
            major = minor = 0;
            string trimmed = (text ?? string.Empty).Trim().TrimStart('v');
            int dot = trimmed.IndexOf(Dot);
            string head = dot < 0 ? trimmed : trimmed.Substring(0, dot);
            if (!int.TryParse(head, NumberStyles.None, CultureInfo.InvariantCulture, out major) || major <= 0) return false;

            return dot < 0 || int.TryParse(trimmed.Substring(dot + 1), NumberStyles.None, CultureInfo.InvariantCulture, out minor);
        }

        public static bool IsNewer(int pageMajor) => pageMajor > Version;

        public static string NewerNote(int pageMajor) =>
            $"This tab needs a newer XUI (v{pageMajor.ToString(CultureInfo.InvariantCulture)}). This server has v{Version.ToString(CultureInfo.InvariantCulture)}.";

        // Whether the XUI that sent this Hello draws everything a page of this copy can hold.
        public static bool CanRead(string hello) =>
            TryParse(hello, out int major, out int minor) && (major > Version || (major == Version && minor >= Revision));
    }
}
