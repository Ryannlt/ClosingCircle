using ClosingCircle.Core;
using System;
using System.Collections.Generic;

// The game console does not know our keyword, so it reports an unrecognized command to a typing admin and only then hands it to mods.
// That is why a typed command is answered by private message, while a press in XUI is answered in the panel.

namespace ClosingCircle.ConsoleCommands
{
    public enum CommandResult
    {
        NotMine,
        Refused,
        Ran
    }

    public static class ConsoleCommandHandler
    {
        public const string Keyword = "closingCircle";

        private static readonly Dictionary<string, IConsoleCommand> Commands =
            new Dictionary<string, IConsoleCommand>(StringComparer.OrdinalIgnoreCase);

        static ConsoleCommandHandler()
        {
            // uMod forbids reflection, so the registry is written out by hand.
            Register(new StageCommand());
            Register(new SetCommand());
            Register(new PreviewCommand());
            Register(new StatusCommand());
            Register(new ValidateCommand());
            Register(new WhoamiCommand());
            Register(new PushCommand());
        }

        // The XUI tab adds its own commands when it starts, since they need the players' looks it keeps.
        public static void Register(IConsoleCommand command) => Commands[command.Name] = command;

        public static IReadOnlyCollection<string> CommandNames => Names();

        public static CommandResult Process(int playerId, string input)
        {
            if (string.IsNullOrEmpty(input)) return CommandResult.NotMine;

            string[] parts = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return CommandResult.NotMine;

            // Anything that is not ours passes silently.
            // Every other mod's commands come through here too.
            if (!parts[0].Equals(Keyword, StringComparison.OrdinalIgnoreCase)) return CommandResult.NotMine;

            if (parts.Length == 1)
            {
                GameFacade.Reply(playerId, "commands: " + string.Join(" ", Names()));
                return CommandResult.Ran;
            }

            if (!Commands.TryGetValue(parts[1], out IConsoleCommand command))
            {
                GameFacade.Reply(playerId, $"unknown command '{parts[1]}'. try: " + string.Join(" ", Names()));
                return CommandResult.Refused;
            }

            string[] args = parts.Length > 2 ? parts[2..] : Array.Empty<string>();

            if (!command.Validate(args, out string error))
            {
                GameFacade.Reply(playerId, $"{error} usage: {Keyword} {command.Usage}");
                return CommandResult.Refused;
            }

            return command.Execute(playerId, args) ? CommandResult.Ran : CommandResult.Refused;
        }

        private static List<string> Names()
        {
            var names = new List<string>(Commands.Keys);
            names.Sort();
            return names;
        }
    }
}
