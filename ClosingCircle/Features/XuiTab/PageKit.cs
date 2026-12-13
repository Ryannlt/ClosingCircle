using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Shared.Panel.Protocol;

namespace ClosingCircle.Features.XuiTab
{
    // The pieces the tab's pages are built from.
    public static class PageKit
    {
        private const string FormCommand = "form";

        // Fine enough to place a stage, coarse enough that a pad crosses the round in a few seconds.
        private const double ClockStep = 15;

        public static string Run(string words) => $"{ConsoleCommandHandler.Keyword} {words}";

        public static PanelEntry Form(string label, string form, params PanelOption[] options) =>
            new PanelEntry { Label = label, Command = Run($"{FormCommand} {form}"), Options = options.ToList() };

        public static PanelOption Number(string name, string label, (float Value, float Min, float Max) range, string description) => new PanelOption
        {
            Name = name, Label = label, Type = OptionTypes.Number, Typed = true, Value = Text(range.Value), Min = range.Min, Max = range.Max, Description = description
        };

        public static PanelOption Clock(string name, string label, (float Seconds, float Max) time, string description) => new PanelOption
        {
            Name = name, Label = label, Type = OptionTypes.Number, Clock = true, Value = Text(time.Seconds), Min = 0, Max = time.Max, Step = ClockStep, Description = description
        };

        public static PanelOption Switch(string name, string label, bool on, string description) => new PanelOption
        {
            Name = name, Label = label, Type = OptionTypes.Flag, Value = on ? "true" : string.Empty, Description = description
        };

        public static PanelOption Segments(string name, string label, string value, (string Value, string Label)[] choices, string description) => new PanelOption
        {
            Name = name, Label = label, Type = OptionTypes.Set, Segments = true, Value = value, Description = description,
            Values = choices.Select(c => new PanelChoice { Value = c.Value, Label = c.Label }).ToList()
        };

        public static PanelOption Point(string name, string label, (float X, float Z) at) => new PanelOption
        {
            Name = name, Label = label, Type = OptionTypes.Point, Value = $"({Text(at.X)},{Text(at.Z)})", Description = "x and z on the map."
        };

        public static PanelOption ShownWhen(this PanelOption option, string other, string value)
        {
            option.When[other] = new List<string> { value };
            return option;
        }

        public static PanelBlock Column(float width, bool rail, params PanelBlock[] items) =>
            new PanelBlock { Type = BlockTypes.Column, Width = width, Rail = rail, Items = items.ToList() };

        public static PanelBlock Columns(params PanelBlock[] columns) => new PanelBlock { Type = BlockTypes.Columns, Items = columns.ToList() };

        public static PanelBlock FormOf(PanelEntry entry) => new PanelBlock { Type = BlockTypes.Form, Id = entry.Label, Label = entry.Label };

        public static PanelBlock Heading(string text) => new PanelBlock { Type = BlockTypes.Heading, Text = text };

        public static PanelBlock Note(string text, string tone = "dim") => new PanelBlock { Type = BlockTypes.Note, Text = text, Tone = tone };

        public static PanelBlock Apply() => new PanelBlock { Type = BlockTypes.Apply };

        public static PanelBlock Button(string label, string run, bool confirm = false) => new PanelBlock { Type = BlockTypes.Button, Label = label, Run = run, Confirm = confirm };

        public static PanelBlock Bar(params PanelBlock[] items) => new PanelBlock { Type = BlockTypes.Bar, Items = items.ToList() };

        public static string Text(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
