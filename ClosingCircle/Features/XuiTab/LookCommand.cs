using System;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Core;
using ClosingCircle.Domain;

namespace ClosingCircle.Features.XuiTab
{
    // A player's own look as a whole: a preset, the server's, or a code copied from another PC.
    // The sliders go through the form command, since they change only what they show.
    public sealed class LookCommand : IConsoleCommand
    {
        private const string Preset = "preset";
        private const string Reset = "reset";
        private const string Code = "code";
        private const int WordAndValue = 2;

        private readonly LookBook _looks;

        public LookCommand(LookBook looks)
        {
            _looks = looks;
        }

        public string Name => "look";
        public string Usage => "look preset <name> | look reset | look code <code>";

        public bool Validate(string[] args, out string error)
        {
            error = null;
            if (args.Length == 1 && Is(args[0], Reset)) return true;
            if (args.Length == WordAndValue && Is(args[0], Preset) && (Is(args[1], LookPresets.Server) || LookPresets.TryFind(args[1], out _))) return true;
            if (args.Length == WordAndValue && Is(args[0], Code)) return DisplayCodec.TryDecode(args[1], out _, out error);

            error = "look needs a preset, reset or a code.";
            return false;
        }

        public bool Execute(int playerId, string[] args)
        {
            if (Is(args[0], Reset) || Is(args[args.Length - 1], LookPresets.Server))
            {
                _looks.UseServerLook(playerId);
                GameFacade.Reply(playerId, "your wall follows this server's look.");
                return true;
            }

            _looks.SetLook(playerId, Is(args[0], Preset) ? PresetFor(playerId, args[1]) : FromCode(args[1]));
            GameFacade.Reply(playerId, Is(args[0], Preset) ? $"{args[1]} look saved on your PC." : "look code saved on your PC.");
            return true;
        }

        // A preset is about the wall, so the player's HUD switch stays as it was.
        private DisplaySettings PresetFor(int playerId, string name)
        {
            LookPresets.TryFind(name, out LookPreset preset);
            DisplaySettings look = preset.Look;
            look.Hud = _looks.LookOf(playerId).Hud;
            return look;
        }

        private static DisplaySettings FromCode(string code)
        {
            DisplayCodec.TryDecode(code, out DisplaySettings look, out _);
            return look;
        }

        private static bool Is(string word, string expected) => string.Equals(word, expected, StringComparison.OrdinalIgnoreCase);
    }
}
