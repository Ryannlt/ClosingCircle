using ClosingCircle.Domain;
using UnityEngine;

// An admin's own preview settings, kept on their PC so a caster sets them once.
// The mod reloads every round and takes its statics with it, so they are read back from the prefs at every load.

namespace ClosingCircle.Systems
{
    public static class CasterPreview
    {
        public const float MaxFillWidth = 50f;
        public const float MaxFillPercent = 100f;

        private const string ModeKey = "Preview.Mode";
        private const string FillWidthKey = "Preview.FillWidth";
        private const string FillKey = "Preview.Fill";
        private const string NextKey = "Next.On";

        private const int DefaultFillWidth = 10;
        private const int DefaultFillPercent = 35;

        public static PreviewMode Mode { get; private set; }
        public static float FillWidth { get; private set; } = DefaultFillWidth;
        public static float FillPercent { get; private set; } = DefaultFillPercent;
        public static bool NextCircle { get; private set; }

        // The share the ground tint starts at beside the line, from 0 to 1.
        public static float Fill => FillPercent / MaxFillPercent;

        // Bumped when the fill width changes, since the rings' rows depend on it and have to be rebuilt.
        public static int ShapeVersion { get; private set; }

        // Called once the client knows who it is, since the store is scoped per steam id.
        public static void Load()
        {
            Mode = (PreviewMode)Mathf.Clamp(ClientPrefs.GetInt(ModeKey, 0), 0, (int)PreviewMode.Permanent);
            FillWidth = Mathf.Clamp(ClientPrefs.GetInt(FillWidthKey, DefaultFillWidth), 0f, MaxFillWidth);
            FillPercent = Mathf.Clamp(ClientPrefs.GetInt(FillKey, DefaultFillPercent), 0f, MaxFillPercent);
            NextCircle = ClientPrefs.GetBool(NextKey, false);
            ShapeVersion++;
        }

        public static void SetMode(PreviewMode mode)
        {
            Mode = mode;
            ClientPrefs.SetInt(ModeKey, (int)mode);
        }

        public static void SetFillWidth(float meters)
        {
            FillWidth = Mathf.Round(Mathf.Clamp(meters, 0f, MaxFillWidth));
            ClientPrefs.SetInt(FillWidthKey, (int)FillWidth);
            ShapeVersion++;
        }

        public static void SetFill(float percent)
        {
            FillPercent = Mathf.Round(Mathf.Clamp(percent, 0f, MaxFillPercent));
            ClientPrefs.SetInt(FillKey, (int)FillPercent);
        }

        public static void SetNextCircle(bool on)
        {
            NextCircle = on;
            ClientPrefs.SetBool(NextKey, on);
        }
    }
}
