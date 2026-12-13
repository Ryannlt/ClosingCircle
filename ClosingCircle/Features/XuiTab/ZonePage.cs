using System.Collections.Generic;
using System.Linq;
using ClosingCircle.Domain;
using ClosingCircle.Shared.Panel.Protocol;
using UnityEngine;

namespace ClosingCircle.Features.XuiTab
{
    // The zone's settings for the round that is running, staged until Apply.
    public static class ZonePage
    {
        private const float MaxRadius = 600f;
        private const float MinRadius = 20f;
        private const float FullTurn = 360f;
        private static readonly (int Sides, string Name)[] Shapes =
        {
            (3, "Triangle"), (4, "Square"), (5, "Pentagon"), (6, "Hexagon"), (7, "Heptagon"), (8, "Octagon")
        };
        private static readonly (string, string)[] Sources = { (ZoneForms.PointSource, "Point"), (ZoneForms.SpawnSource, "Custom Spawns") };

        private const float Percent = 100f;
        private const float MaxDamage = 500f;
        private const float MaxRepeat = 30f;

        // hasSpawnLayout: whether this map publishes one; without it a center and a fair line can only be typed.
        public static PanelPage Build(bool hasSpawnLayout)
        {
            PanelEntry zone = ZoneForm(hasSpawnLayout), fairness = FairnessForm(hasSpawnLayout), enforcement = EnforcementForm();
            PanelEntry messages = PageKit.Form("Messages", ZoneForms.Messages, PageKit.Switch("Announce", "Announce", ZoneService.Announce, "A chat message when a stage starts closing."));
            return new PanelPage
            {
                Page = "Zone", Staged = true, Groups = { new PanelGroup { Name = "Zone", Entries = { zone, fairness, enforcement, messages } } },
                Blocks =
                {
                    PageKit.Columns(
                        PageKit.Column(0f, false, PageKit.FormOf(zone), PageKit.FormOf(fairness)),
                        PageKit.Column(0f, false, PageKit.FormOf(enforcement), PageKit.FormOf(messages), PageKit.Heading("Changes"),
                            PageKit.Note("Changes act on this round. The config is the default again at the next map."), PageKit.Apply()))
                }
            };
        }

        private static PanelEntry ZoneForm(bool hasSpawnLayout)
        {
            PanelEntry form = PageKit.Form("Zone", ZoneForms.Zone,
                PageKit.Switch("EnableCircle", "Circle on", ZoneService.Enabled, "Off hides the wall and stops all damage."),
                ShapeOption(),
                PageKit.Number("Rotation", "Rotation", (ZoneService.Shape.Rotation, 0f, FullTurn), "Degrees to turn the shape."),
                PageKit.Number("StartRadius", "Start radius", (ZoneService.Plan.StartRadius, MinRadius, MaxRadius), "Meters from the center to the edge before the first stage."));
            PanelOption point = PageKit.Point("StartPoint", hasSpawnLayout ? "Point" : "Start center", At(ZoneService.Plan.StartCenter));
            if (hasSpawnLayout) form.Options.Add(PageKit.Segments("StartFrom", "Start center", Source(ZoneService.StartFromSpawns), Sources, "A point, or between the map's spawns each round."));
            form.Options.Add(hasSpawnLayout ? point.ShownWhen("StartFrom", ZoneForms.PointSource) : point);
            return form;
        }

        private static PanelEntry FairnessForm(bool hasSpawnLayout)
        {
            PanelEntry form = PageKit.Form("Fairness", ZoneForms.Fairness);
            PanelOption point = PageKit.Point("LinePoint", hasSpawnLayout ? "Point" : "Fair line", At(ZoneService.BisectorPoint));
            PanelOption heading = PageKit.Number("Heading", "Heading", (ZoneService.BisectorHeading, 0f, FullTurn), "Degrees clockwise from north.");
            if (hasSpawnLayout)
            {
                form.Options.Add(PageKit.Segments("LineFrom", "Fair line", Source(ZoneService.BisectorFromSpawns), Sources, "The line Bisector stages close along."));
                point.ShownWhen("LineFrom", ZoneForms.PointSource);
                heading.ShownWhen("LineFrom", ZoneForms.PointSource);
            }
            form.Options.Add(point);
            form.Options.Add(heading);
            form.Options.Add(PageKit.Number("Spread", "Spread", (SettingRanges.Get("Spread").Shown(ZoneService.Spread), 0f, Percent), "How much of the legal range a randomized center may use."));
            return form;
        }

        private static PanelEntry EnforcementForm() => PageKit.Form("Enforcement", ZoneForms.Enforcement,
            PageKit.Number("Damage", "Damage", (ZoneService.Damage, 1f, MaxDamage), "Damage on leaving the zone."),
            PageKit.Number("RepeatSeconds", "Repeat every", (ZoneService.RepeatSeconds, 0f, MaxRepeat), "Seconds between hits while outside, 0 for one per crossing."),
            PageKit.Switch("Solid", "Solid", ZoneService.Solid, "A barrier instead of damage."),
            PageKit.Segments("PushMode", "Push back", ZoneService.PushMode.ToString(), new[] { ("Velocity", "Velocity"), ("Teleport", "Teleport") }, "How a solid zone puts people back inside."));

        // A side count with no name of its own, such as 12, is offered as it is.
        private static PanelOption ShapeOption()
        {
            int sides = ZoneService.Shape.Sides;
            string current = sides == ZoneShape.Circle.Sides ? "Circle" : Shapes.FirstOrDefault(s => s.Sides == sides).Name ?? sides.ToString();
            var names = new List<string> { "Circle" };
            names.AddRange(Shapes.Select(s => s.Name));
            if (!names.Contains(current)) names.Add(current);
            return new PanelOption { Name = "Shape", Label = "Shape", Type = OptionTypes.Set, Value = current, Description = "Circle, or 3 to 8 sides.", Values = names.Select(n => new PanelChoice { Value = n }).ToList() };
        }

        private static string Source(bool fromSpawns) => fromSpawns ? ZoneForms.SpawnSource : ZoneForms.PointSource;

        private static (float, float) At(Vector2 point) => (point.x, point.y);
    }
}
