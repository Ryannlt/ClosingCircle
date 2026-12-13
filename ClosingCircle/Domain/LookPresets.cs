using System;
using System.Collections.Generic;
using UnityEngine;

// Whole looks rather than colors: what sets them apart is how much of the view they keep, which is opacity, fade and blur (Ryan, 2026-12-11).
// They stay low to the ground, since a tall wall gets in the way of the fight; only Fog stands taller, because hiding the outside is its point.

namespace ClosingCircle.Domain
{
    public readonly struct LookPreset
    {
        public LookPreset(string name, DisplaySettings look)
        {
            Name = name;
            Look = look;
        }

        public string Name { get; }
        public DisplaySettings Look { get; }
    }

    public static class LookPresets
    {
        // The look the server's config sets, which is no preset of its own.
        public const string Server = "Server";

        public static readonly IReadOnlyList<LookPreset> All = new[]
        {
            Preset("Classic", (255, 60, 60), (24, 10, 60, 0)),
            Preset("Bold", (255, 60, 60), (60, 12, 20, 0)),
            Preset("Frosted", (220, 235, 255), (35, 10, 40, 70)),
            Preset("Glass", (60, 210, 220), (14, 8, 50, 35)),
            Preset("Fog", (200, 200, 200), (50, 25, 70, 90)),
            Preset("Subtle", (240, 240, 240), (10, 5, 80, 10)),
            Preset("Night", (217, 179, 101), (45, 12, 40, 0)),
            // Blur alone: the least opacity the codec allows over a neutral gray, so almost no color is left.
            Preset("Haze", (128, 128, 128), (8, 10, 50, 100))
        };

        public static bool TryFind(string name, out LookPreset preset)
        {
            foreach (LookPreset candidate in All)
            {
                if (!string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase)) continue;

                preset = candidate;
                return true;
            }
            preset = default;
            return false;
        }

        // Compared as the code a player would copy, so a look that was picked and left alone still counts as that preset.
        // The HUD switch is the player's own and says nothing about which preset it is.
        public static bool Matches(LookPreset preset, DisplaySettings look)
        {
            look.Hud = preset.Look.Hud;
            return DisplayCodec.Encode(preset.Look) == DisplayCodec.Encode(look);
        }

        private static LookPreset Preset(string name, (byte R, byte G, byte B) color, (int Opacity, int Height, int Fade, int Blur) wall) =>
            new LookPreset(name, new DisplaySettings
            {
                Color = new Color32(color.R, color.G, color.B, byte.MaxValue),
                OpacityPercent = wall.Opacity,
                Height = wall.Height,
                FadePercent = wall.Fade,
                BlurPercent = wall.Blur,
                Hud = true
            });
    }
}
