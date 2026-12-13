using System;
using System.Collections.Generic;

namespace ClosingCircle.Features.XuiTab
{
    // The parts of the Circle tab a group can be given, as grants "circle.<part>", and what everyone gets without a group.
    // XUI's user group can't hold grants, so the mod keeps that default itself (Ryan, 2026-12-11: a caster group should only need the caster part).
    public static class TabParts
    {
        public const string Look = "look";
        public const string Caster = "caster";
        public const string Stages = "stages";
        public const string Zone = "zone";
        public const string GrantPrefix = "circle.";
        private const string Nothing = "none";

        public static readonly string[] All = { Look, Caster, Stages, Zone };

        // What every player gets, from the Everyone config line; a new load starts again from this default.
        public static IReadOnlyCollection<string> Everyone { get; private set; } = new[] { Look };

        public static bool TryParse(string text, out List<string> parts)
        {
            parts = new List<string>();
            string trimmed = (text ?? string.Empty).Trim();
            if (trimmed.Equals(Nothing, StringComparison.OrdinalIgnoreCase)) return true;

            foreach (string word in trimmed.Split(','))
            {
                string part = Array.Find(All, p => p.Equals(word.Trim(), StringComparison.OrdinalIgnoreCase));
                if (part == null) return false;
                if (!parts.Contains(part)) parts.Add(part);
            }
            return true;
        }

        public static void OpenToEveryone(List<string> parts) => Everyone = parts;
    }
}
