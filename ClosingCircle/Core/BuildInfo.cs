// Constants, because reading assembly attributes means System.Reflection, which the uMod verifier refuses.
// Built is stamped by Editor/StampBuildInfo.cs.

namespace ClosingCircle.Core
{
    public static class BuildInfo
    {
        public const string Name = "ClosingCircle";
        public const string Author = "Ryan";

        // Keep in step with the version in the uMod export profile, which is what the workshop shows.
        public const string Version = "1.1.0";

        public const string Built = "2026-10-08";

        public static string Line => $"{Name} {Version}   by {Author}   built {Built}";
    }
}
