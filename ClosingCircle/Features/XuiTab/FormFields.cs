using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ClosingCircle.Features.XuiTab
{
    // A form's values as the panel sends them, one Key=value word per option.
    // A switch that is on sends its name alone and one that is off sends nothing, so a form's own flags read a missing word as off.
    public sealed class FormFields
    {
        private const char Separator = '=';
        private const int PointParts = 2;
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

        public static bool TryParse(IEnumerable<string> words, out FormFields fields)
        {
            fields = new FormFields();
            foreach (string word in words)
            {
                int split = word.IndexOf(Separator);
                if (split > 0) fields._values[word.Substring(0, split)] = word.Substring(split + 1);
                else if (word.All(char.IsLetter)) fields._values[word] = bool.TrueString;
                else return false;
            }
            return true;
        }

        public bool TryGet(string key, out string value) => _values.TryGetValue(key, out value) && value.Length > 0;

        public bool Flag(string key) => TryGet(key, out string value) && value.Equals(bool.TrueString, StringComparison.OrdinalIgnoreCase);

        public bool TryNumber(string key, out float number)
        {
            number = 0f;
            return TryGet(key, out string value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        // XUI writes a point as "(x,z)", where the config takes "x,z".
        public bool TryPoint(string key, out string point)
        {
            point = string.Empty;
            if (!TryGet(key, out string value)) return false;

            point = value.Trim('(', ')');
            return point.Split(',').Length == PointParts;
        }
    }
}
