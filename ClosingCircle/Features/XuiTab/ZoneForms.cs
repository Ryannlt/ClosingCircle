using System.Collections.Generic;
using System.Globalization;
using ClosingCircle.Domain;

namespace ClosingCircle.Features.XuiTab
{
    // The Zone page's forms as the config keys they set, so a press and a config line go through the same validation.
    public static class ZoneForms
    {
        public const string Zone = "zone";
        public const string Fairness = "fairness";
        public const string Enforcement = "enforcement";
        public const string Messages = "messages";

        // The Start center and Fair line choices: a point typed beside them, or the map's spawns.
        public const string PointSource = "Point";
        public const string SpawnSource = "CustomSpawns";

        public static bool IsForm(string name) => name is Zone or Fairness or Enforcement or Messages;

        // Keys and values in turn, as the set command takes them.
        public static List<string> Pairs(string form, FormFields fields)
        {
            var pairs = new List<string>();
            switch (form)
            {
                case Zone:
                    Flag(pairs, fields, "EnableCircle");
                    Copy(pairs, fields, "Shape", "Rotation", "StartRadius");
                    StartCenter(pairs, fields);
                    break;
                case Fairness:
                    Bisector(pairs, fields);
                    Percent(pairs, fields, "Spread");
                    break;
                case Enforcement:
                    Copy(pairs, fields, "Damage", "RepeatSeconds");
                    Flag(pairs, fields, "Solid");
                    Copy(pairs, fields, "PushMode");
                    break;
                case Messages:
                    Flag(pairs, fields, "Announce");
                    break;
            }
            return pairs;
        }

        private static void StartCenter(List<string> pairs, FormFields fields)
        {
            if (IsSpawns(fields, "StartFrom")) Add(pairs, "StartCenter", SpawnSource);
            else if (fields.TryPoint("StartPoint", out string point)) Add(pairs, "StartCenter", point);
        }

        private static void Bisector(List<string> pairs, FormFields fields)
        {
            if (IsSpawns(fields, "LineFrom")) Add(pairs, "Bisector", SpawnSource);
            else if (fields.TryPoint("LinePoint", out string point) && fields.TryNumber("Heading", out float heading)) Add(pairs, "Bisector", $"{point},{Text(heading)}");
        }

        private static bool IsSpawns(FormFields fields, string key) => fields.TryGet(key, out string source) && source == SpawnSource;

        private static void Copy(List<string> pairs, FormFields fields, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (fields.TryGet(key, out string value)) Add(pairs, key, value);
            }
        }

        private static void Flag(List<string> pairs, FormFields fields, string key) => Add(pairs, key, fields.Flag(key) ? "true" : "false");

        // Shown as 0 to 100, kept as the config's 0 to 1.
        private static void Percent(List<string> pairs, FormFields fields, string key)
        {
            if (fields.TryNumber(key, out float shown)) Add(pairs, key, Text(SettingRanges.Get(key).Wire(shown)));
        }

        private static void Add(List<string> pairs, string key, string value)
        {
            pairs.Add(key);
            pairs.Add(value);
        }

        private static string Text(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
