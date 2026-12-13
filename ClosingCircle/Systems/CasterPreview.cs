using ClosingCircle.Domain;

// The caster's own settings, kept on their PC and read back at every load because the mod reloads every round.
// The server changes them through XUI, so this only stores and answers.

namespace ClosingCircle.Systems
{
    public static class CasterPreview
    {
        private const string ModeKey = "Preview.Mode";
        private const string SecondsKey = "Preview.Seconds";
        private const string FillWidthKey = "Preview.FillWidth";
        private const string FillKey = "Preview.Fill";
        private const string NextKey = "Next.On";

        public static CasterSettings Current { get; private set; } = CasterSettings.Default;

        public static PreviewMode Mode => Current.Mode;
        public static float FillWidth => Current.FillWidth;
        public static bool NextCircle => Current.NextCircle;

        // The share the ground tint starts at beside the line, from 0 to 1.
        public static float Fill => Current.FillPercent / CasterSettings.MaxFillPercent;

        // Bumped when the fill width changes, since the rings' rows depend on it and have to be rebuilt.
        public static int ShapeVersion { get; private set; }

        // Called once the client knows who it is, since the store is scoped per steam id.
        public static void Load()
        {
            CasterSettings defaults = CasterSettings.Default;
            Current = new CasterSettings
            {
                Mode = (PreviewMode)ClientPrefs.GetInt(ModeKey, (int)defaults.Mode),
                Seconds = ClientPrefs.GetInt(SecondsKey, defaults.Seconds),
                FillWidth = ClientPrefs.GetInt(FillWidthKey, (int)defaults.FillWidth),
                FillPercent = ClientPrefs.GetInt(FillKey, (int)defaults.FillPercent),
                NextCircle = ClientPrefs.GetBool(NextKey, defaults.NextCircle)
            }.Clamped();
            ShapeVersion++;
        }

        public static void Apply(CasterSettings settings)
        {
            Current = settings.Clamped();
            ClientPrefs.SetInt(ModeKey, (int)Current.Mode);
            ClientPrefs.SetInt(SecondsKey, Current.Seconds);
            ClientPrefs.SetInt(FillWidthKey, (int)Current.FillWidth);
            ClientPrefs.SetInt(FillKey, (int)Current.FillPercent);
            ClientPrefs.SetBool(NextKey, Current.NextCircle);
            ShapeVersion++;
        }
    }
}
