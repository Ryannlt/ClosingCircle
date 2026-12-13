using System;
using System.Collections.Generic;
using System.Globalization;

namespace ClosingCircle.Shared.Access
{
    // What one group may do with one command, read and written as the words after "restrict <group> <access>".
    // The words are self [on|off], max <option> <number|none>, only <option> <values>, except <option> <values>, or all <option> to lift a choice limit.
    // only and except replace each other for one option, so the panel sends whichever list is shorter and stays under the run size cap.
    public sealed class AccessRestriction
    {
        public const string Self = "self";
        public const string Max = "max";
        public const string Only = "only";
        public const string Except = "except";
        public const string All = "all";
        public const char ValueSeparator = ',';
        private const string On = "on";
        private const string Off = "off";
        private const string NoLimit = "none";
        private const int OptionWords = 3;
        private const int SelfWords = 2;
        private const int AllWords = 2;
        private const int OptionWord = 1;
        private const int ValueWord = 2;

        // Only on the player who runs it, as "me" or their own id.
        public bool SelfOnly { get; private set; }

        public Dictionary<string, double> Maximums { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, List<string>> Allowed { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, List<string>> Excluded { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool IsEmpty => !SelfOnly && Maximums.Count == 0 && Allowed.Count == 0 && Excluded.Count == 0;

        public bool TryApply(string[] words, out string error)
        {
            error = string.Empty;
            string kind = words.Length > 0 ? words[0].ToLowerInvariant() : string.Empty;
            if (kind == Self && words.Length <= SelfWords) return TrySelf(words, out error);
            if (kind == Max && words.Length == OptionWords) return TryMax(words[OptionWord], words[ValueWord], out error);
            if (kind == All && words.Length == AllWords) return SetChoices(words[OptionWord], null, null);
            if (kind == Only && words.Length == OptionWords) return SetChoices(words[OptionWord], Values(words[ValueWord]), null);
            if (kind == Except && words.Length == OptionWords) return SetChoices(words[OptionWord], null, Values(words[ValueWord]));

            error = "A restriction is self [on|off], max <option> <number|none>, only <option> <values>, except <option> <values> or all <option>.";
            return false;
        }

        public bool Allows(string option, string value)
        {
            if (Allowed.TryGetValue(option, out List<string> only)) return Contains(only, value);
            return !Excluded.TryGetValue(option, out List<string> except) || !Contains(except, value);
        }

        // Each part as the words that follow "restrict <group> <access>" in the cfg.
        public List<string> Lines()
        {
            var lines = new List<string>();
            if (SelfOnly) lines.Add(Self);
            foreach (KeyValuePair<string, double> max in Maximums) lines.Add($"{Max} {max.Key} {max.Value.ToString(CultureInfo.InvariantCulture)}");
            foreach (KeyValuePair<string, List<string>> only in Allowed) lines.Add($"{Only} {only.Key} {Joined(only.Value)}");
            foreach (KeyValuePair<string, List<string>> except in Excluded) lines.Add($"{Except} {except.Key} {Joined(except.Value)}");
            return lines;
        }

        public static string Joined(IEnumerable<string> values) => string.Join(ValueSeparator.ToString(), values);

        private bool TrySelf(string[] words, out string error)
        {
            string state = words.Length == SelfWords ? words[1].ToLowerInvariant() : On;
            error = state == On || state == Off ? string.Empty : "self takes on or off.";
            if (error.Length == 0) SelfOnly = state == On;
            return error.Length == 0;
        }

        private bool TryMax(string option, string value, out string error)
        {
            error = string.Empty;
            if (value.Equals(NoLimit, StringComparison.OrdinalIgnoreCase))
            {
                Maximums.Remove(option);
                return true;
            }
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double max))
            {
                Maximums[option] = max;
                return true;
            }

            error = $"max takes a number or none, not {value}.";
            return false;
        }

        private bool SetChoices(string option, List<string> only, List<string> except)
        {
            Allowed.Remove(option);
            Excluded.Remove(option);
            if (only != null) Allowed[option] = only;
            if (except != null) Excluded[option] = except;
            return true;
        }

        private static List<string> Values(string text) => new(text.Split(new[] { ValueSeparator }, StringSplitOptions.RemoveEmptyEntries));

        private static bool Contains(List<string> values, string value) => values.Exists(v => string.Equals(v, value, StringComparison.OrdinalIgnoreCase));
    }
}
