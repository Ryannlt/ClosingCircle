using System.Collections.Generic;

// This file is copied into every module (shared code is copied), so a change goes into every copy and the protocol version.
namespace ClosingCircle.Shared.Panel.Protocol
{
    // A block and its children, with PanelCodec's rule that empty texts, false switches, zero sizes and empty lists are left out.
    // A block type the reader doesn't know still reads; the view skips it, so a newer revision's blocks never break an older XUI.
    public static class BlockCodec
    {
        public static void Write(JsonWriter json, PanelBlock block)
        {
            json.BeginObject().Name("type").String(block.Type);
            WriteTexts(json, block);
            WriteSwitches(json, block);
            if (block.Width > 0) json.Name("width").Number(block.Width);
            if (block.Weight > 0) json.Name("weight").Number(block.Weight);
            PanelCodec.PutList(json, "items", block.Items, Write);
            PanelCodec.PutList(json, "columns", block.Columns, Write);
            PanelCodec.PutList(json, "choices", block.Choices, PanelCodec.WriteChoice);
            PanelCodec.PutList(json, "actions", block.Actions, PanelCodec.WriteAction);
            json.EndObject();
        }

        private static void WriteTexts(JsonWriter json, PanelBlock block)
        {
            PanelCodec.Put(json, "id", block.Id);
            PanelCodec.Put(json, "label", block.Label);
            PanelCodec.Put(json, "text", block.Text);
            PanelCodec.Put(json, "run", block.Run);
            PanelCodec.Put(json, "placeholder", block.Placeholder);
            PanelCodec.Put(json, "current", block.Current);
            PanelCodec.Put(json, "tone", block.Tone);
            PanelCodec.Put(json, "swatch", block.Swatch);
        }

        private static void WriteSwitches(JsonWriter json, PanelBlock block)
        {
            PanelCodec.Put(json, "on", block.On);
            PanelCodec.Put(json, "confirm", block.Confirm);
            PanelCodec.Put(json, "primary", block.Primary);
            PanelCodec.Put(json, "rail", block.Rail);
            PanelCodec.Put(json, "folded", block.Folded);
            PanelCodec.Put(json, "tagged", block.Tagged);
        }

        public static PanelBlock Read(Dictionary<string, object> json) => new()
        {
            Type = PanelCodec.Str(json, "type"), Id = PanelCodec.Str(json, "id"), Label = PanelCodec.Str(json, "label"),
            Text = PanelCodec.Str(json, "text"), Run = PanelCodec.Str(json, "run"), Placeholder = PanelCodec.Str(json, "placeholder"),
            Current = PanelCodec.Str(json, "current"), Tone = PanelCodec.Str(json, "tone"), Swatch = PanelCodec.Str(json, "swatch"),
            On = PanelCodec.Flag(json, "on"), Confirm = PanelCodec.Flag(json, "confirm"), Primary = PanelCodec.Flag(json, "primary"),
            Rail = PanelCodec.Flag(json, "rail"), Folded = PanelCodec.Flag(json, "folded"), Tagged = PanelCodec.Flag(json, "tagged"),
            Width = PanelCodec.Num(json, "width") ?? 0, Weight = PanelCodec.Num(json, "weight") ?? 0,
            Items = PanelCodec.ReadList(json, "items", Read), Columns = PanelCodec.ReadList(json, "columns", Read),
            Choices = PanelCodec.ReadList(json, "choices", PanelCodec.ReadChoice), Actions = PanelCodec.ReadList(json, "actions", PanelCodec.ReadAction),
        };
    }
}
