using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP4;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    [TestFixture]
    public class NecmiTutorialTests
    {
        private static int IndexOfStep(string id)
        {
            List<NecmiTutorialStep> steps = NecmiDialogueCatalog.CreateDefaultSteps();
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Id == id) return i;
            }
            return -1;
        }

        [Test]
        public void DefaultSteps_FollowTaskSequenceWithPortraits()
        {
            List<NecmiTutorialStep> steps = NecmiDialogueCatalog.CreateDefaultSteps();

            Assert.That(steps.Count, Is.EqualTo(11));
            string[] ids =
            {
                "welcome", "pick_spot", "place_bet", "cheat_space", "end_night",
                "chase_500", "open_map", "get_venue", "table_and_dealer",
                "open_night", "read_report"
            };
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.That(steps[i].Id, Is.EqualTo(ids[i]), "step " + i);
                Assert.That(steps[i].TextEn, Is.Not.Null.And.Not.Empty, ids[i]);
                Assert.That(steps[i].PortraitId, Does.StartWith("chr_kara_necmi_portrait_"), ids[i]);
                Assert.That(NecmiDialogueCatalog.ParseTrigger(
                    NecmiDialogueCatalog.TriggerKey(steps[i].Trigger)), Is.EqualTo(steps[i].Trigger), ids[i]);
            }
        }

        [Test]
        public void TryAdvance_OnlyMatchingTriggerAdvances()
        {
            var session = new NecmiTutorialSession(NecmiDialogueCatalog.CreateDefaultSteps());

            Assert.That(session.CurrentStep.Id, Is.EqualTo("welcome"));
            Assert.That(session.TryAdvance(TutorialTrigger.BetPlaced), Is.False);
            Assert.That(session.StepIndex, Is.EqualTo(0));
            Assert.That(session.AdvanceManually(), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("pick_spot"));
            Assert.That(session.AdvanceManually(), Is.False, "pick_spot is not manual");
            Assert.That(session.TryAdvance(TutorialTrigger.GameSelected), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("place_bet"));
        }

        [Test]
        public void SaveAndRestore_KeepsStepIndexInGameStateFlags()
        {
            var state = new GameState();
            var session = new NecmiTutorialSession(NecmiDialogueCatalog.CreateDefaultSteps());
            session.AdvanceManually();
            session.TryAdvance(TutorialTrigger.GameSelected);
            session.SaveToState(state);

            Assert.That(NecmiTutorialSession.GetFlagInt(state, NecmiTutorialSession.StepFlagKey, -1), Is.EqualTo(2));
            NecmiTutorialSession restored = NecmiTutorialSession.Restore(state);
            Assert.That(restored.CurrentStep.Id, Is.EqualTo("place_bet"));
            Assert.That(NecmiTutorialSession.IsEnabled(state), Is.True);
        }

        [Test]
        public void Skip_WritesFlagsAndRestoresClosed()
        {
            var state = new GameState();
            var session = new NecmiTutorialSession(NecmiDialogueCatalog.CreateDefaultSteps());
            session.Skip();
            session.SaveToState(state);

            Assert.That(session.IsComplete, Is.True);
            Assert.That(NecmiTutorialSession.GetFlagBool(state, NecmiTutorialSession.SkippedFlagKey), Is.True);
            Assert.That(NecmiTutorialSession.IsEnabled(state), Is.False);
            Assert.That(NecmiTutorialSession.Restore(state).IsComplete, Is.True);
        }

        [Test]
        public void DisabledFlag_ClosesTutorialAndSettingsCanReopen()
        {
            var state = new GameState();
            NecmiTutorialSession.SetDisabled(state, true);
            Assert.That(NecmiTutorialSession.IsEnabled(state), Is.False);
            Assert.That(NecmiTutorialSession.Restore(state).IsComplete, Is.True);

            NecmiTutorialSession.SetDisabled(state, false);
            Assert.That(NecmiTutorialSession.IsEnabled(state), Is.True);
            Assert.That(NecmiTutorialSession.Restore(state).CurrentStep.Id, Is.EqualTo("welcome"));
        }

        [Test]
        public void EvaluateState_StreetHandsThenCheatBaseline()
        {
            var state = new GameState();
            state.NightNumber = 1;
            var session = new NecmiTutorialSession(
                NecmiDialogueCatalog.CreateDefaultSteps(), IndexOfStep("pick_spot"));

            Assert.That(session.EvaluateState(state, new BalanceConfigData(), "Street"), Is.False);
            state.Street.HandsPlayedTonight = 1;
            Assert.That(session.EvaluateState(state, new BalanceConfigData(), "Street"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("place_bet"));
            Assert.That(session.EvaluateState(state, new BalanceConfigData(), "Street"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("cheat_space"));
            // Baseline bu adimda yakalandi; ayni sayaclarla ilerlemez.
            Assert.That(session.EvaluateState(state, new BalanceConfigData(), "Street"), Is.False);
            state.Career.SuccessfulStreetCheats++;
            Assert.That(session.EvaluateState(state, new BalanceConfigData(), "Street"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("end_night"));
            state.NightNumber++;
            Assert.That(session.EvaluateState(state, new BalanceConfigData(), "Street"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("chase_500"));
        }

        [Test]
        public void EvaluateState_GoalMapVenueTableNightReport()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            var state = new GameState();
            state.Resources.Cash = 499;
            var session = new NecmiTutorialSession(
                NecmiDialogueCatalog.CreateDefaultSteps(), IndexOfStep("chase_500"));

            Assert.That(session.EvaluateState(state, catalog.Balance, "Street"), Is.False);
            state.Resources.Cash = 500;
            Assert.That(session.EvaluateState(state, catalog.Balance, "Street"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("open_map"));
            Assert.That(session.EvaluateState(state, catalog.Balance, "Street"), Is.False);
            Assert.That(session.EvaluateState(state, catalog.Balance, "CityMap"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("get_venue"));

            VenueDefinitionData def;
            catalog.TryGetVenue("venue_tier1_harbor", out def);
            VenueInstanceState venue = BuildVenueService.CreateVenueInstance(def, catalog, "");
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = venue.InstanceId;
            state.CurrentMode = NightMode.Venue;
            Assert.That(session.EvaluateState(state, catalog.Balance, "Venue"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("table_and_dealer"));

            Assert.That(session.EvaluateState(state, catalog.Balance, "Venue"), Is.False,
                "table without dealer is not ready");
            venue.Rooms[0].Placements.Add(new ItemPlacementState
            {
                PlacementId = "p1",
                AssignedDealerStaffId = "dealer_1"
            });
            Assert.That(session.EvaluateState(state, catalog.Balance, "Venue"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("open_night"));

            state.CurrentPhase = NightPhase.Open;
            Assert.That(session.EvaluateState(state, catalog.Balance, "Venue"), Is.True);
            Assert.That(session.CurrentStep.Id, Is.EqualTo("read_report"));

            state.CurrentPhase = NightPhase.Report;
            Assert.That(session.EvaluateState(state, catalog.Balance, "Venue"), Is.True);
            Assert.That(session.IsComplete, Is.True);
        }

        [Test]
        public void HintCopy_MatchesButtonCasing_AndContentJsonStaysInSync()
        {
            List<NecmiTutorialStep> steps = NecmiDialogueCatalog.CreateDefaultSteps();
            foreach (NecmiTutorialStep step in steps)
            {
                Assert.That(step.HintEn, Does.Not.Contain("Got it"), step.Id + " buton adı GOT IT ile aynı büyük harf");
            }
            NecmiTutorialStep welcome = steps.Find(s => s.Id == "welcome");
            Assert.That(welcome.HintEn, Is.EqualTo("Press GOT IT, then pick a street game."));
            NecmiTutorialStep report = steps.Find(s => s.Id == "read_report");
            Assert.That(report.HintEn, Does.EndWith("press GOT IT."));

            string path = ResolveContentFile("necmi_steps.json");
            Assert.That(System.IO.File.Exists(path), Is.True, "content/tutorial/necmi_steps.json bulunmalı: " + path);
            List<NecmiTutorialStep> parsed;
            string error;
            Assert.That(NecmiDialogueCatalog.TryParseSteps(System.IO.File.ReadAllText(path), out parsed, out error),
                Is.True, error);
            Assert.That(parsed.Count, Is.EqualTo(steps.Count));
            for (int i = 0; i < steps.Count; i++)
            {
                Assert.That(parsed[i].Id, Is.EqualTo(steps[i].Id));
                Assert.That(parsed[i].TextEn, Is.EqualTo(steps[i].TextEn), steps[i].Id + " text_en tek kaynak");
                Assert.That(parsed[i].HintEn, Is.EqualTo(steps[i].HintEn), steps[i].Id + " hint_en tek kaynak");
            }
        }

        private static string ResolveContentFile(string fileName)
        {
            string[] starts =
            {
                System.IO.Directory.GetCurrentDirectory(),
                System.AppContext.BaseDirectory,
                TestContext.CurrentContext.TestDirectory,
                UnityEngine.Application.dataPath
            };
            for (int s = 0; s < starts.Length; s++)
            {
                if (string.IsNullOrEmpty(starts[s])) continue;
                var dir = new System.IO.DirectoryInfo(starts[s]);
                for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
                {
                    string candidate = System.IO.Path.Combine(dir.FullName, "content", "tutorial", fileName);
                    if (System.IO.File.Exists(candidate)) return candidate;
                }
            }
            return System.IO.Path.Combine("content", "tutorial", fileName);
        }

        [Test]
        public void TryParseSteps_ParsesContentJsonShape()
        {
            string json = "{\"steps\":["
                + "{\"id\":\"welcome\",\"trigger\":\"manual_next\","
                + "\"portrait_id\":\"chr_kara_necmi_portrait_neutral\",\"allow_manual_next\":true,"
                + "\"text_en\":\"Welcome.\",\"hint_en\":\"Go.\"},"
                + "{\"id\":\"chase_500\",\"trigger\":\"city_map_goal\","
                + "\"portrait_id\":\"chr_kara_necmi_portrait_serious\",\"allow_manual_next\":false,"
                + "\"text_en\":\"Reach $500.\",\"hint_en\":\"Earn.\"}]}";

            List<NecmiTutorialStep> steps;
            string error;
            Assert.That(NecmiDialogueCatalog.TryParseSteps(json, out steps, out error), Is.True, error);
            Assert.That(steps.Count, Is.EqualTo(2));
            Assert.That(steps[0].Trigger, Is.EqualTo(TutorialTrigger.ManualNext));
            Assert.That(steps[0].AllowManualNext, Is.True);
            Assert.That(steps[1].Trigger, Is.EqualTo(TutorialTrigger.CityMapGoalReached));
            Assert.That(steps[1].PortraitId, Is.EqualTo("chr_kara_necmi_portrait_serious"));

            Assert.That(NecmiDialogueCatalog.TryParseSteps("{}", out steps, out error), Is.False);
            Assert.That(NecmiDialogueCatalog.TryParseSteps("", out steps, out error), Is.False);
        }
    }
}
