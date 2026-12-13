using System;
using System.Collections.Generic;
using System.Linq;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Core;
using ClosingCircle.Domain;
using UnityEngine;

namespace ClosingCircle.Features.XuiTab
{
    // One form of the XUI tab, sent as a whole: "form <name> Key=value ...".
    // The player's own look and caster settings go to their PC through the look book, the zone's settings through the same checks as set, and a new stage through the stage command.
    public sealed class FormCommand : IConsoleCommand
    {
        public const string Color = "color";
        public const string Wall = "wall";
        public const string Screen = "screen";
        public const string Caster = "caster";
        public const string AddStage = "addstage";

        private const int Channels = 3;

        private static readonly string[] OwnForms = { Color, Wall, Screen, Caster, AddStage };

        private readonly LookBook _looks;
        private readonly StageCommand _stages = new StageCommand();

        public FormCommand(LookBook looks)
        {
            _looks = looks;
        }

        public string Name => "form";
        public string Usage => "form <name> <key>=<value> ...";

        public bool Validate(string[] args, out string error)
        {
            error = null;
            if (args.Length == 0 || !IsForm(args[0]))
            {
                error = "there is no such form.";
                return false;
            }
            if (!FormFields.TryParse(args.Skip(1), out FormFields fields))
            {
                error = "a form takes key=value words.";
                return false;
            }
            return args[0] != AddStage || _stages.Validate(StageArgs(fields), out error);
        }

        public bool Execute(int playerId, string[] args)
        {
            FormFields.TryParse(args.Skip(1), out FormFields fields);
            switch (args[0])
            {
                case Color: return ApplyColor(playerId, fields);
                case Wall: return ApplyWall(playerId, fields);
                case Screen: return ApplyScreen(playerId, fields);
                case Caster: return ApplyCaster(playerId, fields);
                case AddStage: return _stages.Execute(playerId, StageArgs(fields));
                default: return ApplyZone(playerId, args[0], fields);
            }
        }

        public static bool IsForm(string name) => Array.IndexOf(OwnForms, name) >= 0 || ZoneForms.IsForm(name);

        private bool ApplyColor(int playerId, FormFields fields)
        {
            if (!fields.TryGet("Color", out string text) || !TryColor(text, out UnityEngine.Color color)) return Refuse(playerId, "that is not a color.");

            DisplaySettings look = _looks.LookOf(playerId);
            look.Color = color;
            return SaveLook(playerId, look);
        }

        private bool ApplyWall(int playerId, FormFields fields)
        {
            DisplaySettings look = _looks.LookOf(playerId);
            if (fields.TryNumber("Opacity", out float opacity)) look.OpacityPercent = opacity;
            if (fields.TryNumber("Height", out float height)) look.Height = height;
            if (fields.TryNumber("Fade", out float fade)) look.FadePercent = fade;
            if (fields.TryNumber("Blur", out float blur)) look.BlurPercent = blur;
            return SaveLook(playerId, look);
        }

        private bool ApplyScreen(int playerId, FormFields fields)
        {
            DisplaySettings look = _looks.LookOf(playerId);
            look.Hud = fields.Flag("Hud");
            return SaveLook(playerId, look);
        }

        private bool ApplyCaster(int playerId, FormFields fields)
        {
            CasterSettings caster = _looks.Of(playerId).Caster;
            if (fields.TryGet("Show", out string mode) && Enum.TryParse(mode, true, out PreviewMode picked)) caster.Mode = picked;
            if (fields.TryNumber("For", out float seconds)) caster.Seconds = (int)seconds;
            if (fields.TryNumber("Fill", out float fill)) caster.FillWidth = fill;
            if (fields.TryNumber("FillOpacity", out float percent)) caster.FillPercent = percent;
            caster.NextCircle = fields.Flag("Closing");
            _looks.SetCaster(playerId, caster);
            GameFacade.Reply(playerId, "caster settings saved on your PC.");
            return true;
        }

        private static bool ApplyZone(int playerId, string form, FormFields fields)
        {
            bool applied = SetCommand.TryApplyPairs(ZoneForms.Pairs(form, fields), out string reply);
            GameFacade.Reply(playerId, reply);
            return applied;
        }

        private bool SaveLook(int playerId, DisplaySettings look)
        {
            _looks.SetLook(playerId, look);
            GameFacade.Reply(playerId, "look saved on your PC.");
            return true;
        }

        // A Point center sends its two numbers, anything else the mode that will pick one.
        private static string[] StageArgs(FormFields fields)
        {
            fields.TryGet("From", out string from);
            fields.TryGet("To", out string to);
            fields.TryGet("Radius", out string radius);
            var args = new List<string> { "add", from ?? string.Empty, to ?? string.Empty, radius ?? string.Empty };
            if (fields.TryGet("Center", out string center) && center != ZoneForms.PointSource) args.Add(center);
            else if (fields.TryPoint("Point", out string point)) args.AddRange(point.Split(','));
            return args.ToArray();
        }

        private static bool TryColor(string text, out UnityEngine.Color color)
        {
            color = default;
            string[] parts = text.Split(',');
            var channels = new List<byte>();
            foreach (string part in parts)
                if (byte.TryParse(part, out byte channel)) channels.Add(channel);
            if (parts.Length != Channels || channels.Count != Channels) return false;

            color = new Color32(channels[0], channels[1], channels[2], byte.MaxValue);
            return true;
        }

        private static bool Refuse(int playerId, string reply)
        {
            GameFacade.Reply(playerId, reply);
            return false;
        }
    }
}
