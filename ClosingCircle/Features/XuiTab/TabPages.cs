using System;
using System.Collections.Generic;
using ClosingCircle.Domain;
using ClosingCircle.Shared.Panel.Protocol;
using ClosingCircle.Systems;

namespace ClosingCircle.Features.XuiTab
{
    // The sections one player gets, in order, each only if they may use that part of the tab.
    public sealed class TabPages
    {
        public const string Module = "circle";
        private const string Tab = "Circle";
        private const string Icon = "C";
        private const int Order = 20;

        private readonly CircleAccess _access;
        private readonly LookBook _looks;

        public TabPages(CircleAccess access, LookBook looks)
        {
            _access = access;
            _looks = looks;
        }

        public List<PanelPage> For(int playerId, string hello)
        {
            var pages = new List<PanelPage>();
            if (!Compat.CanRead(hello)) pages.Add(new PanelPage { Page = "Look", Layout = BlockTypes.Layout, Blocks = { PageKit.Note($"This tab needs XUI {Compat.Text} or newer.") } });
            else Sections(playerId, pages);

            if (pages.Count == 0) pages.Add(new PanelPage { Denied = true });
            for (int i = 0; i < pages.Count; i++) Stamp(pages[i], i, pages.Count);
            return pages;
        }

        private void Sections(int playerId, List<PanelPage> pages)
        {
            if (_access.MayUse(playerId, TabParts.Look))
            {
                bool forced = ZoneService.ForceDisplay && !_access.RightsOf(playerId).Contains(AdminAccess.AdminRight);
                pages.Add(LookPage.Build(_looks.Of(playerId), ZoneService.Look, forced));
            }
            if (_access.MayUse(playerId, TabParts.Caster)) pages.Add(CasterPage.Build(_looks.Of(playerId).Caster));
            if (_access.MayUse(playerId, TabParts.Stages)) pages.Add(StagesPage.Build(ZoneService.Plan, (ZoneService.TimeRemaining, ZoneService.RoundSeconds), PlanAudit.Run()));
            if (_access.MayUse(playerId, TabParts.Zone)) pages.Add(ZonePage.Build(SpawnLayout.IsOnMap));
        }

        // Changes when the stages page would: a zone change of any kind, or a stage starting or finishing.
        public static string Signature()
        {
            List<StageState> states = StageTable.States(ZoneService.Plan.Stages, ZoneService.TimeRemaining, ZoneService.RoundSeconds > 0f);
            return $"{ZoneService.Revision}|{ZoneService.LookVersion}|{string.Join(",", states)}";
        }

        private static void Stamp(PanelPage page, int index, int count)
        {
            page.Module = Module;
            page.Tab = Tab;
            page.Icon = Icon;
            page.Order = Order;
            page.PageIndex = index;
            page.PageCount = count;
            if (page.Blocks.Count > 0) page.Layout = BlockTypes.Layout;
        }
    }
}
