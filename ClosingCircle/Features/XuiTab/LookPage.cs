using System.Collections.Generic;
using System.Linq;
using ClosingCircle.Domain;
using ClosingCircle.Shared.Panel.Protocol;
using UnityEngine;

namespace ClosingCircle.Features.XuiTab
{
    // How the wall looks on this player's own screen, on one page: presets and color on the left, the wall, the HUD and the look code on the right.
    public static class LookPage
    {
        private const float PickerColumn = 440f;

        private const float Percent = 100f;

        public static PanelPage Build(LookState state, DisplaySettings server, bool forced)
        {
            DisplaySettings look = state.HasOwn ? state.Look : server;
            PanelEntry color = ColorForm(look, server), wall = WallForm(look), screen = ScreenForm(look);
            PanelBlock note = forced ? PageKit.Note("This server shows its own look to everyone. Your look is saved and comes back on servers that don't.", "staged")
                : PageKit.Note("Saved on your PC. Server is the look this server's config sets.");
            return new PanelPage
            {
                Page = "Look", Staged = true, Groups = { new PanelGroup { Name = "Look", Entries = { color, wall, screen } } },
                Blocks =
                {
                    PageKit.Columns(
                        PageKit.Column(PickerColumn, false, PageKit.Heading("Presets"), Presets(state, server), PageKit.FormOf(color)),
                        PageKit.Column(0f, false, PageKit.FormOf(wall), PageKit.FormOf(screen), PageKit.Heading("Look code"), CodeBar(look), PageKit.Apply(), note))
                }
            };
        }

        private static PanelEntry ColorForm(DisplaySettings look, DisplaySettings server) => PageKit.Form("Color", FormCommand.Color, new PanelOption
        {
            Name = "Color", Type = OptionTypes.Color, Value = Rgb(look.Color), SettingValue = Rgb(server.Color), Description = "Any color."
        });

        private static PanelEntry WallForm(DisplaySettings look) => PageKit.Form("Wall", FormCommand.Wall,
            PageKit.Number("Opacity", "Opacity", (look.OpacityPercent, DisplayCodec.MinOpacityPercent, Percent), "Never below 8, so the zone stays visible."),
            PageKit.Number("Height", "Height", (look.Height, DisplayCodec.MinHeight, DisplayCodec.MaxHeight), "Meters the wall rises above the ground."),
            PageKit.Number("Fade", "Fade", (look.FadePercent, 0f, Percent), "The share of the height the wall fades over, from the top."),
            PageKit.Number("Blur", "Blur", (look.BlurPercent, 0f, Percent), "How much the wall blurs what is behind it."));

        private static PanelEntry ScreenForm(DisplaySettings look) =>
            PageKit.Form("Screen", FormCommand.Screen, PageKit.Switch("Hud", "Show HUD", look.Hud, "The radius and timer pills at the top of the screen."));

        // Enter loads whatever the field holds, so the player's own code can be copied out of it and another pasted in.
        private static PanelBlock CodeBar(DisplaySettings look) => PageKit.Bar(new PanelBlock
        {
            Type = BlockTypes.Search, Current = DisplayCodec.Encode(look), Placeholder = "Paste a look code, Enter", Run = PageKit.Run($"look code {RunText.Value}")
        });

        private static PanelBlock Presets(LookState state, DisplaySettings server)
        {
            var items = new List<PanelBlock> { Swatch(LookPresets.Server, server.Color, !state.HasOwn) };
            items.AddRange(LookPresets.All.Select(p => Swatch(p.Name, p.Look.Color, state.HasOwn && LookPresets.Matches(p, state.Look))));
            return new PanelBlock { Type = BlockTypes.Swatches, Items = items };
        }

        private static PanelBlock Swatch(string name, Color color, bool on) => new PanelBlock
        {
            Label = name, Swatch = $"#{DisplayCodec.Hex(color)}", Run = PageKit.Run($"look preset {name}"), On = on
        };

        private static string Rgb(Color color)
        {
            Color32 bytes = color;
            return $"{bytes.r},{bytes.g},{bytes.b}";
        }
    }
}
