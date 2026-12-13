using System.Collections.Generic;
using System.Linq;
using ClosingCircle.ConfigVariables;
using ClosingCircle.Domain;
using ClosingCircle.Features.XuiTab;
using ClosingCircle.Shared.Panel.Protocol;
using NUnit.Framework;
using UnityEngine;

namespace ClosingCircle.Tests
{
    // The Circle tab in XUI: what a form sends, who may send it, and that every value a page offers is one the mod accepts.
    [TestFixture]
    public class XuiTabTests
    {
        private static FormFields Fields(params string[] words)
        {
            Assert.IsTrue(FormFields.TryParse(words, out FormFields fields));
            return fields;
        }

        // What the panel sends for an entry left as it is, word for word as XUI's CommandText writes it: a flag that is on is its bare name, one that is off is left out.
        private static string[] SentFor(PanelEntry entry) => entry.Options
            .Where(o => o.Type != OptionTypes.Flag || o.Value == "true")
            .Where(o => o.Value.Length > 0)
            .Select(o => o.Type == OptionTypes.Flag ? o.Name : $"{o.Name}={o.Value}").ToArray();

        [Test]
        public void A_switch_that_is_off_reads_as_off_because_the_panel_leaves_it_out()
        {
            List<string> pairs = ZoneForms.Pairs(ZoneForms.Enforcement, Fields("Damage=150", "PushMode=Velocity"));

            CollectionAssert.AreEqual(new[] { "Damage", "150", "Solid", "false", "PushMode", "Velocity" }, pairs);
        }

        [Test]
        public void A_switch_that_is_on_arrives_as_its_bare_name()
        {
            CollectionAssert.AreEqual(new[] { "Announce", "true" }, ZoneForms.Pairs(ZoneForms.Messages, Fields("Announce")));
            Assert.IsFalse(FormFields.TryParse(new[] { "-40)" }, out _));
            Assert.IsFalse(FormFields.TryParse(new[] { "=5" }, out _));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Every_form_is_taken_with_its_switches_on_and_off(bool on)
        {
            var form = new FormCommand(new LookBook((_, __, ___) => { }));
            var pages = new[] { LookPage.Build(LookState.None, ZoneService.Look, false), CasterPage.Build(CasterSettings.Default), ZonePage.Build(false) };
            foreach (PanelEntry entry in pages.SelectMany(p => p.Groups[0].Entries))
            {
                foreach (PanelOption flag in entry.Options.Where(o => o.Type == OptionTypes.Flag)) flag.Value = on ? "true" : string.Empty;
                string[] sent = SentFor(entry);

                Assert.IsTrue(form.Validate(new[] { entry.Command.Split(' ').Last() }.Concat(sent).ToArray(), out string error), $"{entry.Label}: {error}");
                foreach (PanelOption flag in entry.Options.Where(o => o.Type == OptionTypes.Flag)) Assert.AreEqual(on, Fields(sent).Flag(flag.Name), flag.Name);
            }
        }

        [Test]
        public void A_start_center_is_the_point_or_the_map_s_spawns()
        {
            CollectionAssert.Contains(ZoneForms.Pairs(ZoneForms.Zone, Fields("StartFrom=Point", "StartPoint=(12.5,-40)")), "12.5,-40");

            List<string> spawns = ZoneForms.Pairs(ZoneForms.Zone, Fields("StartFrom=CustomSpawns", "StartPoint=(0,0)"));
            Assert.AreEqual("CustomSpawns", spawns[spawns.IndexOf("StartCenter") + 1]);
        }

        [Test]
        public void A_fair_line_is_its_point_and_heading_and_spread_goes_as_a_fraction()
        {
            List<string> pairs = ZoneForms.Pairs(ZoneForms.Fairness, Fields("LineFrom=Point", "LinePoint=(0,0)", "Heading=90", "Spread=80"));

            CollectionAssert.AreEqual(new[] { "Bisector", "0,0,90", "Spread", "0.8" }, pairs);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Every_zone_form_the_page_offers_sends_values_the_config_accepts(bool hasSpawnLayout)
        {
            PanelPage page = ZonePage.Build(hasSpawnLayout);
            foreach (PanelEntry entry in page.Groups[0].Entries)
            {
                string form = entry.Command.Split(' ').Last();
                List<string> pairs = ZoneForms.Pairs(form, Fields(SentFor(entry)));
                Assert.Greater(pairs.Count, 0, form);
                for (int i = 0; i < pairs.Count; i += 2) Assert.IsTrue(ConfigManager.TryValidate(pairs[i], pairs[i + 1], out string error), $"{form}: {error}");
            }
        }

        [Test]
        public void Custom_spawns_are_offered_only_on_a_map_that_publishes_them()
        {
            static bool Offers(PanelPage page) => page.Groups[0].Entries.Any(e => e.Options.Any(o => o.Values.Any(v => v.Value == ZoneForms.SpawnSource)));

            Assert.IsTrue(Offers(ZonePage.Build(true)));
            Assert.IsFalse(Offers(ZonePage.Build(false)));
        }

        [Test]
        public void Every_dropdown_row_has_words_once_it_reaches_xui()
        {
            foreach (PanelPage page in new[] { ZonePage.Build(true), StagesPage.Build(new ZonePlan(), (0f, 0f), new List<Finding>()) })
            {
                page.Module = TabPages.Module;
                page.Tab = "Circle";
                Assert.IsTrue(PanelCodec.TryRead(PanelCodec.Write(page), out PanelPage back));
                foreach (PanelChoice choice in back.Groups[0].Entries.SelectMany(e => e.Options).SelectMany(o => o.Values)) Assert.IsNotEmpty(choice.Label, choice.Value);
            }
        }

        [Test]
        public void The_add_stage_form_starts_on_a_stage_the_command_accepts()
        {
            var plan = new ZonePlan();
            plan.Add(new Stage { FromTime = 600f, ToTime = 510f, Radius = 120f });
            PanelPage page = StagesPage.Build(plan, (700f, 900f), new List<Finding>());

            var form = new FormCommand(new LookBook((_, __, ___) => { }));
            string[] args = new[] { FormCommand.AddStage }.Concat(SentFor(page.Groups[0].Entries[0])).ToArray();

            Assert.IsTrue(form.Validate(args, out string error), error);
        }

        [Test]
        public void A_point_center_sends_its_coordinates_and_a_mode_sends_its_name()
        {
            var form = new FormCommand(new LookBook((_, __, ___) => { }));

            Assert.IsTrue(form.Validate(new[] { "addstage", "From=240", "To=150", "Radius=30", "Center=Point", "Point=(5,-5)" }, out _));
            Assert.IsTrue(form.Validate(new[] { "addstage", "From=240", "To=150", "Radius=30", "Center=Team" }, out _));
            Assert.IsFalse(form.Validate(new[] { "addstage", "From=150", "To=240", "Radius=30", "Center=Team" }, out _));
            Assert.IsFalse(form.Validate(new[] { "nosuchform" }, out _));
        }

        [Test]
        public void Stage_states_follow_the_round_clock()
        {
            var stages = new List<Stage>
            {
                new Stage { FromTime = 780f, ToTime = 690f }, new Stage { FromTime = 600f, ToTime = 510f },
                new Stage { FromTime = 420f, ToTime = 330f }, new Stage { FromTime = 240f, ToTime = 150f }
            };

            CollectionAssert.AreEqual(new[] { StageState.Done, StageState.Closing, StageState.Next, StageState.Waiting }, StageTable.States(stages, 550f, true));
            CollectionAssert.AreEqual(new[] { StageState.Next, StageState.Waiting, StageState.Waiting, StageState.Waiting }, StageTable.States(stages, 0f, false));
        }

        [Test]
        public void Stage_times_and_centers_read_short()
        {
            Assert.AreEqual("12:30", StageTable.Clock(750f));
            Assert.AreEqual("20, -15", StageTable.CenterOf(new Stage { Center = new Vector2(20f, -15f) }));
            Assert.AreEqual("Bisector", StageTable.CenterOf(new Stage { Mode = CenterMode.Bisector }));
            Assert.AreEqual("Random 31, 4", StageTable.CenterOf(new Stage { Mode = CenterMode.Random, Resolved = true, Center = new Vector2(31f, 4f) }));
        }

        [Test]
        public void Each_press_belongs_to_one_part_of_the_tab()
        {
            Assert.AreEqual(TabParts.Look, TabDoor.PartOf("closingCircle look preset Fog".Split(' ')));
            Assert.AreEqual(TabParts.Look, TabDoor.PartOf("closingCircle form wall Opacity=35".Split(' ')));
            Assert.AreEqual(TabParts.Caster, TabDoor.PartOf("closingCircle caster show".Split(' ')));
            Assert.AreEqual(TabParts.Stages, TabDoor.PartOf("closingCircle form addstage From=240".Split(' ')));
            Assert.AreEqual(TabParts.Stages, TabDoor.PartOf("closingCircle stage next".Split(' ')));
            Assert.AreEqual(TabParts.Zone, TabDoor.PartOf("closingCircle form enforcement Damage=150".Split(' ')));
        }

        [Test]
        public void A_press_outside_the_tab_s_own_commands_belongs_to_nobody()
        {
            Assert.IsNull(TabDoor.PartOf("closingCircle set Damage 1".Split(' ')));
            Assert.IsNull(TabDoor.PartOf("closingCircle push".Split(' ')));
            Assert.IsNull(TabDoor.PartOf("serverAdmin kick 3".Split(' ')));
            Assert.IsNull(TabDoor.PartOf("closingCircle form nosuch".Split(' ')));
        }

        [Test]
        public void A_press_without_the_part_is_refused_before_it_runs()
        {
            var door = new TabDoor((_, part) => part == TabParts.Look);

            Assert.IsFalse(door.Run(4, "closingCircle form zone EnableCircle=true", out string reply));
            Assert.AreEqual("You may not change that.", reply);
        }

        [Test]
        public void What_everyone_gets_is_a_list_of_the_tab_s_parts_or_none()
        {
            Assert.IsTrue(TabParts.TryParse("look, Caster", out List<string> parts));
            CollectionAssert.AreEqual(new[] { TabParts.Look, TabParts.Caster }, parts);
            Assert.IsTrue(TabParts.TryParse("none", out parts));
            Assert.AreEqual(0, parts.Count);
            Assert.IsFalse(TabParts.TryParse("look,stage", out _));
        }

        [Test]
        public void A_player_s_saved_look_and_caster_settings_survive_the_trip()
        {
            var state = new LookState
            {
                HasOwn = true, Look = LookPresets.All[2].Look,
                Caster = new CasterSettings { Mode = PreviewMode.Permanent, Seconds = 60, FillWidth = 25f, FillPercent = 50f, NextCircle = true }
            };

            Assert.IsTrue(LookState.TryDecode(state.Encode(), out LookState back));

            Assert.IsTrue(back.HasOwn);
            Assert.AreEqual(DisplayCodec.Encode(state.Look), DisplayCodec.Encode(back.Look));
            Assert.AreEqual(state.Caster, back.Caster);
            Assert.IsTrue(LookState.TryDecode(LookState.None.Encode(), out back));
            Assert.IsFalse(back.HasOwn);
        }

        [Test]
        public void Every_preset_is_kept_as_picked_and_no_two_are_the_same_look()
        {
            foreach (LookPreset preset in LookPresets.All)
            {
                Assert.IsTrue(LookPresets.Matches(preset, DisplayCodec.Clamp(preset.Look)), preset.Name);
                Assert.AreEqual(1, LookPresets.All.Count(other => LookPresets.Matches(other, preset.Look)), preset.Name);
            }
        }

        [Test]
        public void Changing_a_look_keeps_it_for_the_player_and_sends_it_to_their_pc()
        {
            var sent = new List<(int, string, string)>();
            var looks = new LookBook((player, name, text) => sent.Add((player, name, text)));

            looks.SetLook(7, LookPresets.All[0].Look);
            looks.UseServerLook(7);

            Assert.AreEqual(2, sent.Count);
            Assert.AreEqual(LookState.ServerLook, sent[1].Item3);
            Assert.IsFalse(looks.Of(7).HasOwn);
        }

        [Test]
        public void Every_page_reads_back_through_the_protocol()
        {
            var pages = new[]
            {
                LookPage.Build(LookState.None, ZoneService.Look, false), CasterPage.Build(CasterSettings.Default),
                StagesPage.Build(new ZonePlan(), (0f, 0f), new List<Finding>()), ZonePage.Build(true)
            };
            foreach (PanelPage page in pages)
            {
                page.Module = TabPages.Module;
                page.Tab = "Circle";
                Assert.IsTrue(PanelCodec.TryRead(PanelCodec.Write(page), out PanelPage back), page.Page);
                Assert.AreEqual(page.Blocks[0].Items.Count, back.Blocks[0].Items.Count, page.Page);
            }
        }
    }
}
