using ClosingCircle.ConfigVariables;
using ClosingCircle.Core;
using ClosingCircle.Domain;
using System.Collections.Generic;
using System.Text;

// The keys are the config variable names and the validation is theirs, so a value accepted here is accepted in a config file.
// Several pairs may be given at once, which is what the panel's Apply sends.

namespace ClosingCircle.ConsoleCommands
{
    public class SetCommand : IConsoleCommand
    {
        private const int PairLength = 2;

        public string Name => "set";

        public string Usage => "set <key> <value> [<key> <value> ...]";

        public bool Validate(string[] args, out string error)
        {
            error = null;
            if (args.Length >= 2) return true;

            error = "set needs a key and a value. keys: " + ConfigManager.Keys();
            return false;
        }

        public bool Execute(int playerId, string[] args)
        {
            if (SetArgs.LooksLikePairs(args, ConfigManager.IsKey))
            {
                bool applied = TryApplyPairs(args, out string summary);
                GameFacade.Reply(playerId, summary);
                return applied;
            }

            string data = SetArgs.JoinValue(args);

            string error;
            if (!ConfigManager.TryApply(args[0], data, out error))
            {
                GameFacade.Reply(playerId, error);
                return false;
            }

            ZoneService.MarkChanged();
            GameFacade.Reply(playerId, $"{args[0]} = {data}.");
            return true;
        }

        // Keys and values in turn; the XUI tab's forms end up here too.
        public static bool TryApplyPairs(IReadOnlyList<string> pairs, out string reply)
        {
            // Checked in full first: a batch that applied half of itself and then complained would leave the zone in a state nobody asked for.
            for (int i = 0; i < pairs.Count; i += PairLength)
                if (!ConfigManager.TryValidate(pairs[i], pairs[i + 1], out reply)) return false;

            var summary = new StringBuilder();

            for (int i = 0; i < pairs.Count; i += PairLength)
            {
                ConfigManager.TryApply(pairs[i], pairs[i + 1], out _);

                if (summary.Length > 0) summary.Append(", ");
                summary.Append(pairs[i]).Append(" = ").Append(pairs[i + 1]);
            }

            ZoneService.MarkChanged();
            reply = summary.Append('.').ToString();
            return true;
        }
    }
}
