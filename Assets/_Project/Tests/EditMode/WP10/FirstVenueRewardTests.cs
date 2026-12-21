using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP4;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.WP10
{
    /// <summary>
    /// HE-36 (M02, D-29): ilk mekân ödülü (Back Room Owner unvanı + açılış gecesi
    /// sahnesi) kilometre taşından değil, satın alma anından gelir. Alım gerçek
    /// CityMapController üzerinden yapılır; açılış sahnesinin kuyruk isteği
    /// NarrativeTriggers.Evaluate çıktısından okunur.
    /// </summary>
    [TestFixture]
    public class FirstVenueRewardTests
    {
        private const string Tier1Venue = "venue_tier1_harbor";
        private const string Tier2Venue = "venue_tier2_market";
        private const string OpeningCutscene = "first_opening";

        private Wp4FakeCatalog _catalog;
        private NarrativeContent _content;
        private GameObject _host;
        private CityMapController _controller;

        [SetUp]
        public void SetUp()
        {
            _catalog = Wp4TestData.MakeCatalog();
            _catalog.MilestonesList.AddRange(MilestoneDefinitions.CreateWave1Milestones());
            _content = NarrativeCatalog.CreateDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
            _host = null;
            _controller = null;
        }

        private void BindController(GameState state)
        {
            _host = new GameObject("FirstVenueRewardTests");
            var manager = _host.AddComponent<RelocationManager>();
            manager.Initialize(state, _catalog);
            _controller = _host.AddComponent<CityMapController>();
            _controller.RelocationManager = manager;
        }

        private bool Buy(string venueId)
        {
            return _controller.SelectVenue(venueId, RelocationItemHandling.TransportItems);
        }

        private static int CountTitle(GameState state)
        {
            int count = 0;
            foreach (string id in state.Player.TitleIds)
            {
                if (id == MilestoneDefinitions.TitleBackRoomOwner) count++;
            }
            return count;
        }

        private List<NarrativeEvent> OpeningRequests(GameState state)
        {
            return NarrativeTriggers.Evaluate(state, null, _content).FindAll(
                e => e.Kind == NarrativeKind.Cutscene && e.EntryId == OpeningCutscene);
        }

        [Test]
        public void FirstPurchase_GrantsTitle_BeforeVenueSelectedIsRaised()
        {
            GameState state = Wp4TestData.MakePreVenueState(3000);
            BindController(state);
            Assert.AreEqual(0, CountTitle(state), "alımdan önce unvan yok");
            int titlesSeenByListener = -1;
            _controller.VenueSelected += delegate { titlesSeenByListener = CountTitle(state); };

            Assert.IsTrue(Buy(Tier1Venue), _controller.LastFailureReason);

            Assert.AreEqual(1, CountTitle(state));
            Assert.AreEqual(1, titlesSeenByListener, "sahne geçişinden önce unvan verilmiş olmalı");
        }

        [Test]
        public void FirstPurchase_QueuesOpeningCutsceneExactlyOnce()
        {
            GameState state = Wp4TestData.MakePreVenueState(3000);
            BindController(state);
            Assert.AreEqual(0, OpeningRequests(state).Count, "mekân yokken istek yok");

            Assert.IsTrue(Buy(Tier1Venue), _controller.LastFailureReason);

            List<NarrativeEvent> requests = OpeningRequests(state);
            Assert.AreEqual(1, requests.Count);
            NarrativeTriggers.MarkSeen(state, requests[0]);
            Assert.AreEqual(0, OpeningRequests(state).Count, "gösterildikten sonra tekrar etmez");
        }

        [Test]
        public void SecondPurchase_RepeatsNeitherTitleNorOpeningCutscene()
        {
            GameState state = Wp4TestData.MakePreVenueState(100000);
            BindController(state);
            Assert.IsTrue(Buy(Tier1Venue), _controller.LastFailureReason);
            foreach (NarrativeEvent request in OpeningRequests(state)) NarrativeTriggers.MarkSeen(state, request);

            Assert.IsTrue(Buy(Tier2Venue), _controller.LastFailureReason);

            Assert.AreEqual(1, CountTitle(state));
            Assert.AreEqual(0, OpeningRequests(state).Count);
        }

        [Test]
        public void FailedPurchase_GrantsNothing()
        {
            GameState state = Wp4TestData.MakePreVenueState(10);
            BindController(state);

            Assert.IsFalse(Buy(Tier1Venue));

            Assert.AreEqual(0, CountTitle(state));
            Assert.AreEqual(0, OpeningRequests(state).Count);
            Assert.IsFalse(MilestoneDefinitions.GrantFirstVenueTitle(state), "mekân yokken unvan verilmez");
        }

        [Test]
        public void FirstVenue_IsNotACatalogMilestone()
        {
            foreach (MilestoneDefinitionData def in MilestoneDefinitions.CreateWave1Milestones())
            {
                Assert.AreNotEqual(MilestoneDefinitions.IdFirstVenue, def.Id);
                Assert.AreNotEqual(MilestoneMetric.FirstVenueOwned, def.Metric, def.Id);
                Assert.AreNotEqual(MilestoneDefinitions.TitleBackRoomOwner, def.RewardTitleId, def.Id);
            }
        }

        [Test]
        public void OldSaveWithFirstVenueProgress_KeepsSingleTitleAndReadableName()
        {
            // SaveFileStore.Migrate2To3 first_venue kaydını silmez; kalan kayıt zararsız olmalı.
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, Tier1Venue, 1000);
            state.Player.TitleIds.Add(MilestoneDefinitions.TitleBackRoomOwner);
            state.Milestones.Add(new MilestoneProgressState
            {
                MilestoneId = MilestoneDefinitions.IdFirstVenue, CurrentValue = 1f, IsCompleted = true, CompletedNight = 1
            });

            foreach (MilestoneCompletionInfo info in new MilestoneEvaluator().Evaluate(state, _catalog))
            {
                Assert.AreNotEqual(MilestoneDefinitions.IdFirstVenue, info.MilestoneId);
            }

            Assert.IsFalse(MilestoneDefinitions.GrantFirstVenueTitle(state));
            Assert.AreEqual(1, CountTitle(state));
            Assert.AreEqual("Back Room Owner",
                MilestoneDefinitions.ResolveDisplayName(MilestoneDefinitions.IdFirstVenue, _catalog));
        }
    }
}
