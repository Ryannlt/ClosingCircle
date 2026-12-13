using System;
using System.Globalization;

// What a caster's own screen paints over the plan, sent between their PC and the server as one short string.

namespace ClosingCircle.Domain
{
    public struct CasterSettings : IEquatable<CasterSettings>
    {
        public const int DefaultSeconds = 30;
        public const float MaxFillWidth = 50f;
        public const float MaxFillPercent = 100f;
        private const float DefaultFillWidth = 10f;
        private const float DefaultFillPercent = 35f;

        private const string Version = "CP1";
        private const char Separator = '-';
        private const int Fields = 6;

        public PreviewMode Mode;
        public int Seconds;
        public float FillWidth;
        public float FillPercent;
        public bool NextCircle;

        public static CasterSettings Default => new CasterSettings { Seconds = DefaultSeconds, FillWidth = DefaultFillWidth, FillPercent = DefaultFillPercent };

        public CasterSettings Clamped() => new CasterSettings
        {
            Mode = Enum.IsDefined(typeof(PreviewMode), Mode) ? Mode : PreviewMode.Off,
            Seconds = Math.Max(1, Math.Min((int)PreviewArgs.MaxSeconds, Seconds)),
            FillWidth = Math.Max(0f, Math.Min(MaxFillWidth, (float)Math.Round(FillWidth))),
            FillPercent = Math.Max(0f, Math.Min(MaxFillPercent, (float)Math.Round(FillPercent))),
            NextCircle = NextCircle
        };

        public string Encode()
        {
            CasterSettings c = Clamped();
            return string.Join(Separator.ToString(), Version, (int)c.Mode, c.Seconds, (int)c.FillWidth, (int)c.FillPercent, c.NextCircle ? 1 : 0);
        }

        public static bool TryDecode(string text, out CasterSettings settings)
        {
            settings = Default;
            string[] parts = (text ?? string.Empty).Split(Separator);
            if (parts.Length != Fields || parts[0] != Version) return false;

            var numbers = new int[Fields - 1];
            for (int i = 0; i < numbers.Length; i++)
            {
                if (!int.TryParse(parts[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i])) return false;
            }
            settings = new CasterSettings
            {
                Mode = (PreviewMode)numbers[0], Seconds = numbers[1], FillWidth = numbers[2], FillPercent = numbers[3], NextCircle = numbers[4] == 1
            }.Clamped();
            return true;
        }

        public bool Equals(CasterSettings other) => Encode() == other.Encode();

        public override bool Equals(object obj) => obj is CasterSettings other && Equals(other);

        public override int GetHashCode() => Encode().GetHashCode();
    }
}
