using System;
using System.Collections.Generic;
using System.Linq;
using ClosingCircle.Domain;
using ClosingCircle.Shared.Panel.Protocol;

namespace ClosingCircle.Features.XuiTab
{
    // The plan and the round: the stages on the left, where the round stands and the add form on the right.
    // Problems the validator finds in the plan show under the stages on their own, so nobody has to ask for them.
    public static class StagesPage
    {
        private const float RightColumn = 460f;
        private const float StageSeconds = 90f;
        private const float StageGap = 60f;
        private const float UnknownRound = 900f;
        private const float MinRadius = 5f;
        private const float MaxRadius = 600f;
        private const float FirstStageAt = 0.8f;
        private const float HalfAgain = 0.5f;
        private const float NumberWidth = 40f;
        private const float ClosesWidth = 150f;
        private const float RadiusWidth = 80f;
        private const float StateWidth = 90f;
        private static readonly string[] Centers = { ZoneForms.PointSource, nameof(CenterMode.Bisector), nameof(CenterMode.Random), nameof(CenterMode.Team), nameof(CenterMode.Players) };

        public static PanelPage Build(ZonePlan plan, (float Remaining, float Length) clock, IReadOnlyList<Finding> findings)
        {
            List<StageState> states = StageTable.States(plan.Stages, clock.Remaining, clock.Length > 0f);
            PanelEntry add = AddForm(plan, clock.Length > 0f ? clock.Length : UnknownRound);
            var left = new List<PanelBlock> { Table(plan, states), PageKit.Bar(new PanelBlock { Type = BlockTypes.Text, Text = "Times are the round time left.", Tone = "dim" }, new PanelBlock { Type = BlockTypes.Spacer }, PageKit.Button("Clear all", PageKit.Run("stage clear"), true)) };
            left.AddRange(findings.Select(f => PageKit.Note($"{f.Level.ToString().ToUpperInvariant()} {f.Message}", f.Level == FindingLevel.Error ? "refused" : "staged")));

            return new PanelPage
            {
                Page = "Stages", Groups = { new PanelGroup { Name = "Stages", Entries = { add } } },
                Blocks =
                {
                    PageKit.Columns(
                        new PanelBlock { Type = BlockTypes.Column, Items = left },
                        PageKit.Column(RightColumn, true, PageKit.Heading("Round"), Facts(plan, states, clock.Remaining), PageKit.Bar(PageKit.Button("Next stage", PageKit.Run("stage next"))), PageKit.FormOf(add)))
                }
            };
        }

        private static PanelBlock Table(ZonePlan plan, List<StageState> states)
        {
            var rows = plan.Stages.Select((stage, i) => Row(i, stage, states[i])).ToList();
            return new PanelBlock
            {
                Type = BlockTypes.Table, Id = "stages",
                Columns = { Column("#", NumberWidth), Column("Closes", ClosesWidth), Column("Radius", RadiusWidth), new PanelBlock { Label = "Center", Weight = 1 }, Column("State", StateWidth) },
                Items = { new PanelBlock { Type = BlockTypes.Section, Items = rows.Count > 0 ? rows : new List<PanelBlock> { Empty() } } }
            };
        }

        private static PanelBlock Column(string label, float width) => new PanelBlock { Label = label, Width = width };

        private static PanelBlock Empty() => new PanelBlock { Type = BlockTypes.Row, Items = { new PanelBlock { Text = "-" }, new PanelBlock { Text = "No stages: the zone stays at its start size.", Tone = "dim" } } };

        // Stages count from 1 here and from 0 in the command, as stage list prints them.
        private static PanelBlock Row(int index, Stage stage, StageState state)
        {
            string tone = state == StageState.Done ? "dim" : string.Empty;
            string[] cells = { (index + 1).ToString(), $"{StageTable.Clock(stage.FromTime)} to {StageTable.Clock(stage.ToTime)}", $"{PageKit.Text(stage.Radius)} m", StageTable.CenterOf(stage) };
            var row = new PanelBlock { Type = BlockTypes.Row, Items = cells.Select(c => new PanelBlock { Text = c, Tone = tone }).ToList() };
            row.Items.Add(new PanelBlock { Text = state.ToString(), Tone = state == StageState.Closing ? "ok" : tone });
            if (state != StageState.Done) row.Actions.Add(new PanelAction { Label = "Remove", Text = PageKit.Run($"stage remove {index}"), Confirm = true });
            return row;
        }

        private static PanelBlock Facts(ZonePlan plan, List<StageState> states, float remaining)
        {
            int closing = states.IndexOf(StageState.Closing), next = states.IndexOf(StageState.Next);
            int at = closing >= 0 ? closing : next >= 0 ? next - 1 : states.Count - 1;
            string stage = states.Count == 0 ? "none" : $"{Math.Max(0, at + 1)} of {states.Count}{(closing >= 0 ? ", closing" : string.Empty)}";
            string radius = $"{PageKit.Text(PlanEvaluator.Evaluate(plan, remaining).Radius)} m";
            if (closing >= 0) radius += $", {PageKit.Text(plan.Stages[closing].Radius)} m at {StageTable.Clock(plan.Stages[closing].ToTime)}";
            string upcoming = next >= 0 ? $"closes from {StageTable.Clock(plan.Stages[next].FromTime)}" : "none left";
            return new PanelBlock
            {
                Type = BlockTypes.Facts,
                Items = { new PanelBlock { Label = "Stage", Text = stage }, new PanelBlock { Label = "Radius", Text = radius }, new PanelBlock { Label = "Next stage", Text = upcoming } }
            };
        }

        // The sliders start on the stage after the last one, so Add often needs nothing changed but the radius.
        private static PanelEntry AddForm(ZonePlan plan, float roundSeconds)
        {
            bool any = plan.Count > 0;
            float from = any ? Math.Max(0f, plan.Stages[plan.Count - 1].ToTime - StageGap) : roundSeconds * FirstStageAt;
            float to = Math.Max(0f, from - StageSeconds);
            float radius = any ? Math.Max(MinRadius, plan.Stages[plan.Count - 1].Radius * HalfAgain) : plan.StartRadius * HalfAgain;
            PanelEntry add = PageKit.Form("Add stage", FormCommand.AddStage,
                PageKit.Clock("From", "From", (from, roundSeconds), "Round time left when it starts closing."),
                PageKit.Clock("To", "To", (to, roundSeconds), "Round time left when it is closed."),
                PageKit.Number("Radius", "Radius", ((float)Math.Round(radius), MinRadius, MaxRadius), "Meters from the center to the edge."),
                new PanelOption { Name = "Center", Label = "Center", Type = OptionTypes.Set, Value = nameof(CenterMode.Bisector), Description = "Where the center lands.", Values = Centers.Select(c => new PanelChoice { Value = c, Description = CenterHelp(c) }).ToList() },
                PageKit.Point("Point", "Point", (0f, 0f)).ShownWhen("Center", ZoneForms.PointSource));
            add.Run = "Add";
            return add;
        }

        private static string CenterHelp(string center) => center switch
        {
            nameof(CenterMode.Bisector) => "Randomly along the fair line.",
            nameof(CenterMode.Random) => "Randomly inside the previous circle.",
            nameof(CenterMode.Team) => "Between where the two teams are, when it begins.",
            nameof(CenterMode.Players) => "On everyone alive, when it begins.",
            _ => "A point you type."
        };
    }
}
