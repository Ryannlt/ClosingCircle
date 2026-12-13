using System.Collections.Generic;

// This file is copied into every module (shared code is copied), so a change goes into every copy and the protocol version.
namespace ClosingCircle.Shared.Panel.Protocol
{
    // One part of a blocks page (layout "blocks"): a tree, so a column holds blocks, a bar its controls, a table its sections, a section its rows and a row its cells.
    // Every field is optional; each block type reads the few it needs, as XUI-PROTOCOL.md's table lists them.
    public sealed class PanelBlock
    {
        public string Type { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;

        // What a press sends to the module, as rc text after "rc"; {value} is filled with the search text or the dropdown pick.
        public string Run { get; set; } = string.Empty;
        public string Placeholder { get; set; } = string.Empty;
        public string Current { get; set; } = string.Empty;

        // dim, ok, refused or staged; anything else reads as body text.
        public string Tone { get; set; } = string.Empty;
        public string Swatch { get; set; } = string.Empty;
        public bool On { get; set; }
        public bool Confirm { get; set; }
        public bool Primary { get; set; }
        public bool Rail { get; set; }
        public bool Folded { get; set; }
        public bool Tagged { get; set; }
        public double Width { get; set; }
        public double Weight { get; set; }
        public List<PanelBlock> Items { get; set; } = new();
        public List<PanelBlock> Columns { get; set; } = new();
        public List<PanelChoice> Choices { get; set; } = new();
        public List<PanelAction> Actions { get; set; } = new();
    }

    public static class BlockTypes
    {
        public const string Layout = "blocks";
        public const string Bar = "bar";
        public const string Segments = "segments";
        public const string Chips = "chips";
        public const string Search = "search";
        public const string Dropdown = "dropdown";
        public const string Button = "button";
        public const string Text = "text";
        public const string Spacer = "spacer";
        public const string Columns = "columns";
        public const string Column = "column";
        public const string Entries = "entries";
        public const string Table = "table";
        public const string Section = "section";
        public const string Row = "row";
        public const string Facts = "facts";
        public const string Heading = "heading";
        public const string Note = "note";
        public const string Status = "status";

        // One entry of the page's groups drawn as option rows with its buttons, no list; the staged Apply and Revert; named swatches, each a press.
        public const string Form = "form";
        public const string Apply = "apply";
        public const string Swatches = "swatches";
    }

    // A block's run text with the player's value put in: newlines, ";" and double quotes are taken out first, so one value can never become two commands or close a quoted argument.
    public static class RunText
    {
        public const string Value = "{value}";

        public static string Fill(string run, string value)
        {
            string safe = (value ?? string.Empty).Replace(";", string.Empty).Replace("\"", string.Empty).Replace("\n", " ").Replace("\r", " ").Trim();
            return (run ?? string.Empty).Replace(Value, safe).Trim();
        }
    }
}
