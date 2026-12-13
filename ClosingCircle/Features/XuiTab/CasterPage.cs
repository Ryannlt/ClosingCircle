using ClosingCircle.Domain;
using ClosingCircle.Shared.Panel.Protocol;

namespace ClosingCircle.Features.XuiTab
{
    // What a caster's own screen paints over the plan, for casters and admins.
    public static class CasterPage
    {
        private const float FormColumn = 560f;
        private static readonly (string, string)[] Modes = { ("Off", "Off"), ("Timed", "Timed"), ("Permanent", "Permanent") };
        private static readonly (string, string)[] Times = { ("10", "10 s"), ("30", "30 s"), ("60", "60 s") };

        public static PanelPage Build(CasterSettings caster)
        {
            PanelEntry form = Form(caster);
            return new PanelPage
            {
                Page = "Caster", Staged = true, Groups = { new PanelGroup { Name = "Caster", Entries = { form } } },
                Blocks =
                {
                    PageKit.Columns(
                        PageKit.Column(FormColumn, false, PageKit.FormOf(form), PageKit.Apply()),
                        PageKit.Column(0f, true, PageKit.Heading("What it paints"),
                            PageKit.Note("Show stages paints every stage still to come flat on the ground, in your wall color. When closing paints where a closing stage will end."),
                            PageKit.Note("Only on your screen, saved on your PC. Everything fades in and out over 5 seconds.")))
                }
            };
        }

        private static PanelEntry Form(CasterSettings caster)
        {
            PanelOption seconds = PageKit.Segments("For", "For", PageKit.Text(caster.Seconds), Times, "How long Timed shows them.").ShownWhen("Show", PreviewMode.Timed.ToString());
            PanelEntry form = PageKit.Form("Caster preview", FormCommand.Caster,
                PageKit.Segments("Show", "Show stages", caster.Mode.ToString(), Modes, "Paints the stages still to come, on your screen only."),
                seconds,
                PageKit.Number("Fill", "Fill", (caster.FillWidth, 0f, CasterSettings.MaxFillWidth), "Meters in from each ring's line that the ground is tinted."),
                PageKit.Number("FillOpacity", "Fill opacity", (caster.FillPercent, 0f, CasterSettings.MaxFillPercent), "How strong the tint starts."),
                PageKit.Switch("Closing", "When closing", caster.NextCircle, "Paints where a closing stage will end."));
            form.More.Add(new PanelAction { Label = "Show now", Text = PageKit.Run("caster show") });
            form.More.Add(new PanelAction { Label = "Hide", Text = PageKit.Run("caster hide") });

            return form;
        }
    }
}
