using System;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Sync;

namespace ClosingCircle.Features.XuiTab
{
    // Shows or hides the stages still to come on this caster's screen, for as long as their settings say.
    public sealed class CasterCommand : IConsoleCommand
    {
        private const string Show = "show";
        private const string Hide = "hide";

        private readonly LookBook _looks;

        public CasterCommand(LookBook looks)
        {
            _looks = looks;
        }

        public string Name => "caster";
        public string Usage => "caster show | caster hide";

        public bool Validate(string[] args, out string error)
        {
            error = "caster needs show or hide.";
            return args.Length == 1 && (Is(args[0], Show) || Is(args[0], Hide));
        }

        public bool Execute(int playerId, string[] args)
        {
            CasterSettings caster = _looks.Of(playerId).Caster;
            bool show = Is(args[0], Show);
            float seconds = !show ? 0f : caster.Mode == PreviewMode.Permanent ? PreviewArgs.HoldSeconds : caster.Seconds;
            GameFacade.SendToPlayer(playerId, ModMessages.Preview, PreviewSignal.Encode(seconds));
            GameFacade.Reply(playerId, !show ? "stages hidden." : caster.Mode == PreviewMode.Permanent ? "stages shown until you hide them." : $"stages shown for {caster.Seconds} seconds.");
            return true;
        }

        private static bool Is(string word, string expected) => string.Equals(word, expected, StringComparison.OrdinalIgnoreCase);
    }
}
