using System;
using System.Collections.Generic;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Core;

namespace ClosingCircle.Features.XuiTab
{
    // A press in XUI runs the command a typed rc would, after the part of the tab it belongs to is checked for this player.
    // A staged Apply sends several lines in one request, joined with ';'.
    public sealed class TabDoor
    {
        private const char Separator = ';';
        private const string Done = "Done.";
        private const int CommandWord = 1;
        private const int FormWord = 2;

        private readonly Func<int, string, bool> _mayUse;

        // mayUse: player, part of the tab (TabParts).
        public TabDoor(Func<int, string, bool> mayUse)
        {
            _mayUse = mayUse;
        }

        public bool Run(int playerId, string text, out string reply)
        {
            var answers = new List<string>();
            bool ok = true;
            foreach (string part in text.Split(Separator))
            {
                string line = part.Trim();
                if (line.Length == 0) continue;
                ok &= RunLine(playerId, line, answers);
            }
            reply = answers.Count > 0 ? string.Join(" ", answers) : Done;
            return ok;
        }

        private bool RunLine(int playerId, string line, List<string> answers)
        {
            string part = PartOf(line.Split(' '));
            if (part == null || !_mayUse(playerId, part))
            {
                answers.Add("You may not change that.");
                return false;
            }

            bool ran = Captured(playerId, line, out string said);
            answers.Add(said.Length > 0 ? said : Done);
            return ran;
        }

        private static bool Captured(int playerId, string line, out string said)
        {
            GameFacade.BeginCapture();
            try
            {
                return ConsoleCommandHandler.Process(playerId, line) == CommandResult.Ran;
            }
            finally
            {
                said = GameFacade.EndCapture();
            }
        }

        // The tab's part a line changes; null for anything the panel doesn't send, which only a typed rc may run.
        public static string PartOf(string[] words)
        {
            if (words.Length <= CommandWord || !words[0].Equals(ConsoleCommandHandler.Keyword, StringComparison.OrdinalIgnoreCase)) return null;

            switch (words[CommandWord])
            {
                case "look": return TabParts.Look;
                case "caster": return TabParts.Caster;
                case "stage": return TabParts.Stages;
                case "form": return words.Length > FormWord ? PartOfForm(words[FormWord]) : null;
                default: return null;
            }
        }

        private static string PartOfForm(string form)
        {
            switch (form)
            {
                case FormCommand.Color:
                case FormCommand.Wall:
                case FormCommand.Screen: return TabParts.Look;
                case FormCommand.Caster: return TabParts.Caster;
                case FormCommand.AddStage: return TabParts.Stages;
                default: return ZoneForms.IsForm(form) ? TabParts.Zone : null;
            }
        }
    }
}
