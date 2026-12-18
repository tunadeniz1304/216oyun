using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.W3
{
    public class NarrativeTriggerTests
    {
        [Test]
        public void Defaults_CoverEveryBigMomentAndPhoneCaller()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();

            Assert.IsNotNull(content.FindNewspaper("first_venue"));
            Assert.IsNotNull(content.FindNewspaper("rank_changed"));
            Assert.IsNotNull(content.FindNewspaper("rank_one"));
            Assert.IsNotNull(content.FindNewspaper("raid"));
            Assert.IsNotNull(content.FindNewspaper("big_jackpot"));
            Assert.IsNotNull(content.FindNewspaper("foreclosure"));

            Assert.IsNotNull(content.FindPhone("commissioner_heat"));
            Assert.AreEqual("Commissioner Haydar", content.FindPhone("commissioner_heat").CallerEn);
            Assert.IsNotNull(content.FindPhone("riza_due"));
            Assert.AreEqual("Riza", content.FindPhone("riza_due").CallerEn);
            Assert.IsNotNull(content.FindPhone("necmi_street"));
            Assert.AreEqual("Kara Necmi", content.FindPhone("necmi_street").CallerEn);

            Assert.IsNotNull(content.FindCutscene("first_opening"));
            Assert.IsNotNull(content.FindCutscene("first_raid"));
            Assert.IsNotNull(content.FindCutscene("foreclosure"));
            Assert.IsNotNull(content.FindCutscene("rank_one"));
            Assert.AreEqual("King of the Harbor", content.FindCutscene("rank_one").TitleEn);
            Assert.AreEqual("cut_first_raid", content.FindCutscene("first_raid").Frames[0].ImageId);
            Assert.AreEqual("cut_foreclosure", content.FindCutscene("foreclosure").Frames[0].ImageId);
            Assert.AreEqual("cut_opening_night_tier1", content.FindCutscene("first_opening").Frames[0].ImageId);
        }

        [Test]
        public void FirstVenue_FiresCutsceneAndNewspaper_OnceAfterMarkSeen()
        {
            GameState state = StateWithVenue("Deniz Evi", VenueTier.Tier1);
            NarrativeContent content = NarrativeCatalog.CreateDefaults();

            List<NarrativeEvent> events = NarrativeTriggers.Evaluate(state, null, content);
            Assert.IsTrue(Contains(events, NarrativeKind.Cutscene, "first_opening"));
            Assert.IsTrue(Contains(events, NarrativeKind.Newspaper, "first_venue"));

            foreach (NarrativeEvent narrativeEvent in events)
            {
                NarrativeTriggers.MarkSeen(state, narrativeEvent);
            }

            List<NarrativeEvent> again = NarrativeTriggers.Evaluate(state, null, content);
            Assert.IsFalse(Contains(again, NarrativeKind.Cutscene, "first_opening"));
            Assert.IsFalse(Contains(again, NarrativeKind.Newspaper, "first_venue"));
        }

        [Test]
        public void NoVenueNoReport_NoBigMoments()
        {
            GameState state = GameStateFactory.CreateNewGame();
            List<NarrativeEvent> events = NarrativeTriggers.Evaluate(state, null, NarrativeCatalog.CreateDefaults());
            Assert.IsFalse(Contains(events, NarrativeKind.Cutscene, "first_opening"));
            Assert.IsFalse(Contains(events, NarrativeKind.Newspaper, "raid"));
        }

        [Test]
        public void RaidReport_FiresNewspaperEachNight_CutsceneOnlyFirstRaid()
        {
            GameState state = StateWithVenue("Deniz Evi", VenueTier.Tier1);
            NarrativeContent content = NarrativeCatalog.CreateDefaults();
            MarkAll(state, NarrativeTriggers.Evaluate(state, null, content));

            NightReport raidNight3 = new NightReport { NightNumber = 3, RaidTriggered = true };
            List<NarrativeEvent> first = NarrativeTriggers.Evaluate(state, raidNight3, content);
            Assert.IsTrue(Contains(first, NarrativeKind.Newspaper, "raid"));
            Assert.IsTrue(Contains(first, NarrativeKind.Cutscene, "first_raid"));
            MarkAll(state, first);

            NightReport raidNight4 = new NightReport { NightNumber = 4, RaidTriggered = true };
            List<NarrativeEvent> second = NarrativeTriggers.Evaluate(state, raidNight4, content);
            Assert.IsTrue(Contains(second, NarrativeKind.Newspaper, "raid"));
            Assert.IsFalse(Contains(second, NarrativeKind.Cutscene, "first_raid"));
        }

        [Test]
        public void RankChange_FiresNewspaper_RankOneAlsoFiresCutscene()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();

            GameState climbing = GameStateFactory.CreateNewGame();
            SetRankHistory(climbing, 7, 4, 14, 2);
            List<NarrativeEvent> change = NarrativeTriggers.Evaluate(climbing, null, content);
            Assert.IsTrue(Contains(change, NarrativeKind.Newspaper, "rank_changed"));
            Assert.AreEqual(2, FindEvent(change, "rank_changed").Rank);

            GameState top = GameStateFactory.CreateNewGame();
            SetRankHistory(top, 7, 2, 14, 1);
            List<NarrativeEvent> crown = NarrativeTriggers.Evaluate(top, null, content);
            Assert.IsTrue(Contains(crown, NarrativeKind.Cutscene, "rank_one"));
            Assert.IsTrue(Contains(crown, NarrativeKind.Newspaper, "rank_one"));
            Assert.IsFalse(Contains(crown, NarrativeKind.Newspaper, "rank_changed"));
        }

        [Test]
        public void SameRank_NoRankNewspaper()
        {
            GameState state = GameStateFactory.CreateNewGame();
            SetRankHistory(state, 7, 3, 14, 3);
            List<NarrativeEvent> events = NarrativeTriggers.Evaluate(state, null, NarrativeCatalog.CreateDefaults());
            Assert.IsFalse(Contains(events, NarrativeKind.Newspaper, "rank_changed"));
            Assert.IsFalse(Contains(events, NarrativeKind.Cutscene, "rank_one"));
        }

        [Test]
        public void BigJackpot_RequiresReportAndThreshold()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();
            GameState state = GameStateFactory.CreateNewGame();
            state.Career.BiggestMiniGameWin = NarrativeTriggers.BigJackpotThreshold + 250;
            NightReport report = new NightReport { NightNumber = 5, GrossGamingRevenue = 2000 };
            report.MajorEventIds.Add("jackpot");

            List<NarrativeEvent> events = NarrativeTriggers.Evaluate(state, report, content);
            Assert.IsTrue(Contains(events, NarrativeKind.Newspaper, "big_jackpot"));
            Assert.AreEqual(NarrativeTriggers.BigJackpotThreshold + 250, FindEvent(events, "big_jackpot").Amount);

            // Rapor baglami yoksa (sahne girisi) rekor tek basina manset acmaz.
            List<NarrativeEvent> withoutReport = NarrativeTriggers.Evaluate(state, null, content);
            Assert.IsFalse(Contains(withoutReport, NarrativeKind.Newspaper, "big_jackpot"));
        }

        [Test]
        public void Foreclosure_FiresCutsceneAndNewspaper()
        {
            GameState state = StateWithVenue("Deniz Evi", VenueTier.Tier1);
            NightReport report = new NightReport { NightNumber = 9, ForeclosureTriggered = true };
            List<NarrativeEvent> events = NarrativeTriggers.Evaluate(state, report, NarrativeCatalog.CreateDefaults());
            Assert.IsTrue(Contains(events, NarrativeKind.Cutscene, "foreclosure"));
            Assert.IsTrue(Contains(events, NarrativeKind.Newspaper, "foreclosure"));
        }

        [Test]
        public void Phones_HeatDebtAndLowStreetCash()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();

            GameState hot = GameStateFactory.CreateNewGame();
            hot.Resources.Heat = NarrativeTriggers.CommissionerHeatThreshold + 5;
            Assert.IsTrue(Contains(NarrativeTriggers.Evaluate(hot, null, content), NarrativeKind.PhoneCall, "commissioner_heat"));

            GameState owing = GameStateFactory.CreateNewGame();
            owing.Debts.Add(new DebtState
            {
                DebtId = "d1", Source = DebtSource.LoanShark, Status = DebtStatus.Active,
                Principal = 1000, RemainingPrincipal = 800, ConsecutiveMissed = 1
            });
            Assert.IsTrue(Contains(NarrativeTriggers.Evaluate(owing, null, content), NarrativeKind.PhoneCall, "riza_due"));

            GameState broke = GameStateFactory.CreateNewGame();
            broke.Resources.Cash = 40;
            Assert.IsTrue(Contains(NarrativeTriggers.Evaluate(broke, null, content), NarrativeKind.PhoneCall, "necmi_street"));
        }

        // QA r18: dusuk kasa tetikleyicisi tam esikte ($100) calmaz, $99'da Street'te
        // calar, bir kez gorulunce tekrar etmez; mekan modunda dusuk kasa bu aramayi acmaz.
        [Test]
        public void NecmiStreet_LowCashThreshold_StreetOnly_AndSeenOnce()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();

            GameState atThreshold = GameStateFactory.CreateNewGame();
            atThreshold.CurrentMode = NightMode.Street;
            atThreshold.Resources.Cash = NarrativeTriggers.NecmiLowCashThreshold;
            Assert.IsFalse(Contains(NarrativeTriggers.Evaluate(atThreshold, null, content),
                NarrativeKind.PhoneCall, "necmi_street"), "esikte ($100) Necmi aramaz");

            GameState below = GameStateFactory.CreateNewGame();
            below.CurrentMode = NightMode.Street;
            below.Resources.Cash = NarrativeTriggers.NecmiLowCashThreshold - 1;
            List<NarrativeEvent> events = NarrativeTriggers.Evaluate(below, null, content);
            NarrativeEvent call = FindEvent(events, "necmi_street", NarrativeKind.PhoneCall);
            Assert.IsNotNull(call, "$99 Street'te necmi_street tetiklenir");
            NarrativeTriggers.MarkSeen(below, call);
            Assert.IsFalse(Contains(NarrativeTriggers.Evaluate(below, null, content),
                NarrativeKind.PhoneCall, "necmi_street"), "gorulen arama tekrar etmez");

            GameState venue = StateWithVenue("Deniz Evi", VenueTier.Tier1);
            venue.Resources.Cash = 40;
            Assert.IsFalse(Contains(NarrativeTriggers.Evaluate(venue, null, content),
                NarrativeKind.PhoneCall, "necmi_street"), "mekan modunda dusuk kasa Street aramasi acmaz");
        }

        [Test]
        public void Format_ReplacesVenuePlayerAmountRank()
        {
            GameState state = StateWithVenue("Deniz Evi", VenueTier.Tier1);
            state.Player.Nickname = "Joker";
            NarrativeEvent narrativeEvent = new NarrativeEvent
            {
                EntryId = "big_jackpot", Amount = 750, Rank = 2, NightNumber = 8, VenueName = "Deniz Evi"
            };
            string formatted = NarrativeTriggers.Format("{player} won ${amount} at {venue} on night {night} (rank {rank})", narrativeEvent, state);
            Assert.AreEqual("Joker won $750 at Deniz Evi on night 8 (rank 2)", formatted);
        }

        [Test]
        public void JsonParsers_ReadNarrativeFiles()
        {
            List<NewspaperEntry> newspapers;
            string error;
            Assert.IsTrue(NarrativeCatalog.TryParseNewspapers(
                "{\"newspapers\":[{\"id\":\"x\",\"trigger\":\"raid\",\"headline_en\":\"H!\",\"subheadline_en\":\"S\",\"body_en\":\"B\",\"image_id\":\"ui_newspaper_template\"}]}",
                out newspapers, out error), error);
            Assert.AreEqual(1, newspapers.Count);
            Assert.AreEqual(NarrativeTriggerKind.Raid, newspapers[0].Trigger);

            List<PhoneCallEntry> phones;
            Assert.IsTrue(NarrativeCatalog.TryParsePhoneCalls(
                "{\"phone_calls\":[{\"id\":\"p\",\"trigger\":\"riza_due\",\"caller_en\":\"Riza\",\"portrait_id\":\"chr_tefeci_riza_portrait_cold\",\"line_en\":\"Pay.\",\"subline_en\":\"Now.\"}]}",
                out phones, out error), error);
            Assert.AreEqual("Riza", phones[0].CallerEn);

            List<CutsceneEntry> cutscenes;
            Assert.IsTrue(NarrativeCatalog.TryParseCutscenes(
                "{\"cutscenes\":[{\"id\":\"c\",\"trigger\":\"rank_one\",\"title_en\":\"King\",\"frames\":[{\"image_id\":\"cut_rank_one\",\"caption_en\":\"Top.\",\"speaker_en\":\"Necmi\"}]}]}",
                out cutscenes, out error), error);
            Assert.AreEqual(1, cutscenes[0].Frames.Count);
            Assert.AreEqual("cut_rank_one", cutscenes[0].Frames[0].ImageId);

            List<NewspaperEntry> broken;
            Assert.IsFalse(NarrativeCatalog.TryParseNewspapers("", out broken, out error));
            Assert.IsFalse(NarrativeCatalog.TryParseNewspapers("{\"newspapers\":[]}", out broken, out error));
        }

        [Test]
        public void Defaults_MatchContentNarrativeFiles()
        {
            string root = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            string papersPath = !string.IsNullOrEmpty(root)
                ? Path.Combine(root, "content", "narrative", "newspapers.json")
                : Path.Combine("content", "narrative", "newspapers.json");
            if (!File.Exists(papersPath))
            {
                Assert.Ignore("content/narrative bulunamadi (repo koku yok).");
            }

            NarrativeContent defaults = NarrativeCatalog.CreateDefaults();
            string error;

            List<NewspaperEntry> newspapers;
            Assert.IsTrue(NarrativeCatalog.TryParseNewspapers(File.ReadAllText(papersPath), out newspapers, out error), error);
            Assert.AreEqual(defaults.Newspapers.Count, newspapers.Count);
            for (int i = 0; i < newspapers.Count; i++)
            {
                NewspaperEntry expected = defaults.FindNewspaper(newspapers[i].Id);
                Assert.IsNotNull(expected, "bilinmeyen gazete id: " + newspapers[i].Id);
                Assert.AreEqual(expected.Trigger, newspapers[i].Trigger);
                Assert.AreEqual(expected.HeadlineEn, newspapers[i].HeadlineEn);
                Assert.AreEqual(expected.SubheadlineEn, newspapers[i].SubheadlineEn);
                Assert.AreEqual(expected.BodyEn, newspapers[i].BodyEn);
                Assert.AreEqual(expected.ImageId, newspapers[i].ImageId);
            }

            List<PhoneCallEntry> phones;
            Assert.IsTrue(NarrativeCatalog.TryParsePhoneCalls(
                File.ReadAllText(Path.Combine(Path.GetDirectoryName(papersPath), "phone_calls.json")), out phones, out error), error);
            Assert.AreEqual(defaults.PhoneCalls.Count, phones.Count);
            for (int i = 0; i < phones.Count; i++)
            {
                PhoneCallEntry expected = defaults.FindPhone(phones[i].Id);
                Assert.IsNotNull(expected, "bilinmeyen telefon id: " + phones[i].Id);
                Assert.AreEqual(expected.Trigger, phones[i].Trigger);
                Assert.AreEqual(expected.CallerEn, phones[i].CallerEn);
                Assert.AreEqual(expected.PortraitId, phones[i].PortraitId);
                Assert.AreEqual(expected.LineEn, phones[i].LineEn);
                Assert.AreEqual(expected.SubLineEn, phones[i].SubLineEn);
            }

            List<CutsceneEntry> cutscenes;
            Assert.IsTrue(NarrativeCatalog.TryParseCutscenes(
                File.ReadAllText(Path.Combine(Path.GetDirectoryName(papersPath), "cutscenes.json")), out cutscenes, out error), error);
            Assert.AreEqual(defaults.Cutscenes.Count, cutscenes.Count);
            for (int i = 0; i < cutscenes.Count; i++)
            {
                CutsceneEntry expected = defaults.FindCutscene(cutscenes[i].Id);
                Assert.IsNotNull(expected, "bilinmeyen ara sahne id: " + cutscenes[i].Id);
                Assert.AreEqual(expected.Trigger, cutscenes[i].Trigger);
                Assert.AreEqual(expected.TitleEn, cutscenes[i].TitleEn);
                Assert.AreEqual(expected.Frames.Count, cutscenes[i].Frames.Count);
                for (int f = 0; f < expected.Frames.Count; f++)
                {
                    Assert.AreEqual(expected.Frames[f].ImageId, cutscenes[i].Frames[f].ImageId);
                    Assert.AreEqual(expected.Frames[f].CaptionEn, cutscenes[i].Frames[f].CaptionEn);
                    Assert.AreEqual(expected.Frames[f].SpeakerEn, cutscenes[i].Frames[f].SpeakerEn);
                }
            }
        }

        private static void MarkAll(GameState state, List<NarrativeEvent> events)
        {
            for (int i = 0; i < events.Count; i++) NarrativeTriggers.MarkSeen(state, events[i]);
        }

        private static bool Contains(List<NarrativeEvent> events, NarrativeKind kind, string entryId)
        {
            return FindEvent(events, entryId, kind) != null;
        }

        private static NarrativeEvent FindEvent(List<NarrativeEvent> events, string entryId)
        {
            return FindEvent(events, entryId, NarrativeKind.Newspaper);
        }

        private static NarrativeEvent FindEvent(List<NarrativeEvent> events, string entryId, NarrativeKind? kind = null)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].EntryId == entryId && (kind == null || events[i].Kind == kind.Value)) return events[i];
            }
            return null;
        }

        private static GameState StateWithVenue(string venueName, VenueTier tier)
        {
            GameState state = GameStateFactory.CreateNewGame();
            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.VenueDefinitionId = "harbor_tier1";
            venue.Tier = tier;
            venue.Neighborhood = Neighborhood.Harbor;
            venue.DisplayName = venueName;
            venue.Status = VenueStatus.Active;
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;
            return state;
        }

        private static void SetRankHistory(GameState state, int firstNight, int firstRank, int secondNight, int secondRank)
        {
            var first = new WeeklyRankSnapshotState { NightNumber = firstNight };
            first.Entries.Add(new RankEntryState { Name = "Joker", Rank = firstRank, IsPlayer = true });
            var second = new WeeklyRankSnapshotState { NightNumber = secondNight };
            second.Entries.Add(new RankEntryState { Name = "Joker", Rank = secondRank, IsPlayer = true });
            state.RankHistory = new List<WeeklyRankSnapshotState> { first, second };
            state.LatestRankSnapshot = second;
        }
    }

    public class CutsceneSessionTests
    {
        private static CutsceneEntry ThreeFrames()
        {
            var entry = new CutsceneEntry { Id = "test", TitleEn = "Test" };
            entry.Frames.Add(new CutsceneFrame { ImageId = "cut_a", CaptionEn = "One" });
            entry.Frames.Add(new CutsceneFrame { ImageId = "cut_b", CaptionEn = "Two", SpeakerEn = "Necmi" });
            entry.Frames.Add(new CutsceneFrame { ImageId = "cut_c", CaptionEn = "Three" });
            return entry;
        }

        [Test]
        public void PlayAdvance_WalksFramesThenFinishes()
        {
            var session = new CutsceneSession();
            Assert.IsFalse(session.IsPlaying);
            Assert.IsFalse(session.IsFinished);

            session.Play(ThreeFrames());
            Assert.IsTrue(session.IsPlaying);
            Assert.AreEqual("One", session.CurrentFrame.CaptionEn);
            Assert.AreEqual("1 / 3", session.ProgressText);

            Assert.IsTrue(session.Advance());
            Assert.AreEqual("Two", session.CurrentFrame.CaptionEn);
            Assert.AreEqual(1, session.Index);

            Assert.IsTrue(session.Advance());
            Assert.AreEqual("Three", session.CurrentFrame.CaptionEn);

            Assert.IsTrue(session.Advance());
            Assert.IsTrue(session.IsFinished);
            Assert.IsFalse(session.IsPlaying);
            Assert.IsNull(session.CurrentFrame);

            // Bitmis oturumda ilerleme yok.
            Assert.IsFalse(session.Advance());
        }

        [Test]
        public void Skip_FinishesImmediately()
        {
            var session = new CutsceneSession();
            session.Play(ThreeFrames());
            session.Skip();
            Assert.IsTrue(session.IsFinished);
            Assert.IsFalse(session.IsPlaying);
            Assert.IsFalse(session.Advance());
        }

        [Test]
        public void PlayEmpty_FinishesImmediately()
        {
            var session = new CutsceneSession();
            session.Play(null);
            Assert.IsTrue(session.IsFinished);
            Assert.IsNull(session.CurrentFrame);
            Assert.AreEqual("", session.ProgressText);

            session.Play(new CutsceneEntry { Id = "empty" });
            Assert.IsTrue(session.IsFinished);
            Assert.AreEqual(0, session.FrameCount);
        }
    }
}
