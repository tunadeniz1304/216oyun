using System;
using System.IO;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Tests.WP1;
using NUnit.Framework;

namespace HouseEdge.Tests.W3
{
    public class SaveSlotTests
    {
        private string _directory;
        private string _autosavePath;
        private JsonUtilityTestSerializer _serializer;
        private static readonly DateTime FixedNow = new DateTime(2026, 12, 14, 21, 30, 0, DateTimeKind.Utc);

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "houseedge-w3-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _autosavePath = Path.Combine(_directory, "houseedge_autosave.json");
            _serializer = new JsonUtilityTestSerializer();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
            }
            catch (Exception)
            {
                // Test temizligi ana hatayi golgelemez.
            }
        }

        private SaveFileStore CreateStore()
        {
            return new SaveFileStore(_autosavePath, _serializer, null, delegate { return FixedNow; });
        }

        [Test]
        public void SlotPaths_AutosaveKeepsLegacyName_ManualSlotsGetSuffix()
        {
            Assert.AreEqual(_autosavePath, SaveSlots.PathForSlot(_autosavePath, SaveSlots.Autosave));
            Assert.AreEqual(Path.Combine(_directory, "houseedge_autosave_slot1.json"),
                SaveSlots.PathForSlot(_autosavePath, 1));
            Assert.AreEqual(Path.Combine(_directory, "houseedge_autosave_slot3.json"),
                SaveSlots.PathForSlot(_autosavePath, 3));
            Assert.IsTrue(SaveSlots.IsManual(2));
            Assert.IsFalse(SaveSlots.IsManual(0));
            Assert.IsFalse(SaveSlots.IsValid(4));
            Assert.IsFalse(SaveSlots.IsValid(-1));
        }

        [Test]
        public void ThreeManualSlotsAndAutosave_AreIndependent()
        {
            SaveFileStore store = CreateStore();
            Assert.IsTrue(store.TrySave(StateWith(3, 300, "Berke", "Joker", ""), SaveSlots.Autosave), store.LastError);
            Assert.IsTrue(store.TrySave(StateWith(4, 400, "Berke", "Joker", "Deniz Evi"), 1), store.LastError);
            Assert.IsTrue(store.TrySave(StateWith(9, 900, "Ayla", "", "Liman Kulubu"), 2), store.LastError);
            Assert.IsTrue(store.TrySave(StateWith(21, 2100, "Mert", "Firtina", ""), 3), store.LastError);

            Assert.IsTrue(store.HasAnySlot());
            Assert.IsTrue(store.HasSlot(2));
            Assert.IsFalse(store.HasSlot(4));

            GameState slot2;
            Assert.IsTrue(store.TryLoadSlot(2, out slot2), store.LastError);
            Assert.AreEqual(9, slot2.NightNumber);
            Assert.AreEqual(900, slot2.Resources.Cash);
            Assert.AreEqual("Ayla", slot2.Player.DisplayName);

            GameState autosave;
            Assert.IsTrue(store.TryLoad(out autosave), store.LastError);
            Assert.AreEqual(3, autosave.NightNumber);
        }

        [Test]
        public void SlotSummary_CarriesNameNightVenueCashAndDate()
        {
            SaveFileStore store = CreateStore();
            Assert.IsTrue(store.TrySave(StateWith(12, 1500, "Berke", "Joker", "Deniz Evi"), 2), store.LastError);

            SaveSlotSummary summary;
            Assert.IsTrue(store.TryGetSlotSummary(2, out summary), store.LastError);
            Assert.AreEqual(2, summary.SlotId);
            Assert.AreEqual("Slot 2", summary.SlotLabel);
            Assert.IsTrue(summary.Exists);
            Assert.AreEqual("Joker", summary.PlayerName);
            Assert.AreEqual(12, summary.NightNumber);
            Assert.AreEqual(1500, summary.Cash);
            Assert.AreEqual("Deniz Evi", summary.VenueName);
            Assert.AreEqual("2026-12-14 21:30 UTC", summary.SavedDateText);
            Assert.AreEqual(SaveSchema.CurrentVersion, summary.SchemaVersion);
        }

        [Test]
        public void SlotSummary_EmptySlot_IsSafe()
        {
            SaveFileStore store = CreateStore();
            SaveSlotSummary summary;
            Assert.IsFalse(store.TryGetSlotSummary(3, out summary));
            Assert.IsNotNull(summary);
            Assert.IsFalse(summary.Exists);
            Assert.IsFalse(summary.FileExists);
            Assert.AreEqual("Slot 3", summary.SlotLabel);
        }

        [Test]
        public void Envelope_PersistsSlotIdAndSavedAt()
        {
            SaveFileStore store = CreateStore();
            Assert.IsTrue(store.TrySave(StateWith(5, 500, "Berke", "", ""), 1), store.LastError);

            SaveEnvelope envelope;
            Assert.IsTrue(store.TryLoadEnvelope(1, out envelope), store.LastError);
            Assert.AreEqual(1, envelope.SlotId);
            Assert.AreEqual(FixedNow.ToString("o"), envelope.SavedAtUtc);
            Assert.AreEqual(5, envelope.SavedNight);
        }

        [Test]
        public void DeleteSlot_OnlyDeletesThatSlot()
        {
            SaveFileStore store = CreateStore();
            Assert.IsTrue(store.TrySave(StateWith(2, 200, "Berke", "", ""), 1), store.LastError);
            Assert.IsTrue(store.TrySave(StateWith(3, 300, "Berke", "", ""), 2), store.LastError);

            store.DeleteSlot(1);
            Assert.IsFalse(store.HasSlot(1));
            Assert.IsTrue(store.HasSlot(2));

            store.DeleteSlot(99);
            Assert.IsTrue(store.HasSlot(2));
        }

        [Test]
        public void InvalidSlot_IsRejectedSafely()
        {
            SaveFileStore store = CreateStore();
            GameState state = StateWith(1, 200, "Berke", "", "");
            Assert.IsFalse(store.TrySave(state, 4));
            GameState loaded;
            Assert.IsFalse(store.TryLoadSlot(-1, out loaded));
            Assert.IsNull(loaded);
            Assert.IsFalse(store.HasSlot(7));
            SaveSlotSummary summary;
            Assert.IsFalse(store.TryGetSlotSummary(7, out summary));
        }

        [Test]
        public void LegacyV1Save_MovesToSlot1OnFirstEnsure()
        {
            WriteLegacyV1Envelope(_autosavePath, 7, "LegacyPlayer", 777);
            string originalJson = File.ReadAllText(_autosavePath);
            string slot1Path = SaveSlots.PathForSlot(_autosavePath, 1);
            Assert.IsFalse(File.Exists(slot1Path));

            SaveFileStore store = CreateStore();
            Assert.IsTrue(store.EnsureLegacyMigratedToSlot1());
            Assert.IsTrue(File.Exists(slot1Path));
            Assert.IsFalse(File.Exists(_autosavePath));
            // Tasima oncesi .bak yedegi: orijinal v1 icerigi bire bir durur.
            Assert.IsTrue(File.Exists(_autosavePath + ".bak"));
            Assert.AreEqual(originalJson, File.ReadAllText(_autosavePath + ".bak"));

            GameState loaded;
            Assert.IsTrue(store.TryLoadSlot(1, out loaded), store.LastError);
            Assert.AreEqual(SaveSchema.CurrentVersion, loaded.SchemaVersion);
            Assert.AreEqual("LegacyPlayer", loaded.Player.DisplayName);
            // D-29: mekansiz (sokak asamasindaki) v1 kayit v1->v2->v3 zincirinde
            // $3.000 ve 1. geceyle sehir haritasindan baslar.
            Assert.AreEqual(1, loaded.NightNumber);
            Assert.AreEqual(SaveSchema.V3StartingCash, loaded.Resources.Cash);

            // Idempotent: ikinci cagrida tasima yok, slot 1 aynen durur.
            Assert.IsFalse(store.EnsureLegacyMigratedToSlot1());
            Assert.IsTrue(File.Exists(slot1Path));
        }

        [Test]
        public void LegacyV1InSlot1_LoadsViaBuiltinMigration()
        {
            string slot1Path = SaveSlots.PathForSlot(_autosavePath, 1);
            WriteLegacyV1Envelope(slot1Path, 4, "OldSave", 444);

            SaveFileStore store = CreateStore();
            SaveEnvelope envelope;
            Assert.IsTrue(store.TryLoadEnvelope(1, out envelope), store.LastError);
            Assert.AreEqual(SaveSchema.CurrentVersion, envelope.SchemaVersion);
            Assert.AreEqual(1, envelope.SlotId);
            Assert.AreEqual("Unknown date", envelope.SavedAtUtc == "" ? "Unknown date" : envelope.SavedAtUtc);
            Assert.AreEqual("OldSave", envelope.State.Player.DisplayName);
        }

        [Test]
        public void NewV2Autosave_IsNotMovedToSlot1()
        {
            SaveFileStore store = CreateStore();
            Assert.IsTrue(store.TrySave(StateWith(6, 600, "Berke", "", ""), SaveSlots.Autosave), store.LastError);

            Assert.IsFalse(store.EnsureLegacyMigratedToSlot1());
            Assert.IsTrue(File.Exists(_autosavePath));
            Assert.IsFalse(File.Exists(SaveSlots.PathForSlot(_autosavePath, 1)));
        }

        [Test]
        public void V2AutosaveAwaitingV3Migration_IsNotMovedToSlot1()
        {
            GameState state = StateWith(6, 600, "Berke", "", "");
            state.SchemaVersion = 2;
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 2;
            envelope.SavedNight = 6;
            envelope.SlotId = SaveSlots.Autosave;
            envelope.State = state;
            File.WriteAllText(_autosavePath, _serializer.Serialize(envelope));

            SaveFileStore store = CreateStore();
            Assert.IsFalse(store.EnsureLegacyMigratedToSlot1());
            Assert.IsTrue(File.Exists(_autosavePath));
            Assert.IsFalse(File.Exists(SaveSlots.PathForSlot(_autosavePath, 1)));

            SaveEnvelope loaded;
            Assert.IsTrue(store.TryLoadEnvelope(SaveSlots.Autosave, out loaded), store.LastError);
            Assert.AreEqual(SaveSchema.CurrentVersion, loaded.SchemaVersion);
        }

        [Test]
        public void CorruptLegacyFile_IsLeftInPlace()
        {
            File.WriteAllText(_autosavePath, "this is not json {{{");
            SaveFileStore store = CreateStore();
            Assert.IsFalse(store.EnsureLegacyMigratedToSlot1());
            Assert.IsTrue(File.Exists(_autosavePath));
        }

        private void WriteLegacyV1Envelope(string path, int night, string displayName, int cash)
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.SchemaVersion = 1;
            state.NightNumber = night;
            state.Player.DisplayName = displayName;
            state.Player.Nickname = "";
            state.Resources.Cash = cash;

            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 1;
            envelope.SavedNight = night;
            envelope.State = state;
            File.WriteAllText(path, _serializer.Serialize(envelope));
        }

        private static GameState StateWith(int night, int cash, string displayName, string nickname, string venueName)
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.NightNumber = night;
            state.Resources.Cash = cash;
            state.Player.DisplayName = displayName;
            state.Player.Nickname = nickname;
            if (!string.IsNullOrEmpty(venueName))
            {
                VenueInstanceState venue = new VenueInstanceState();
                venue.InstanceId = "venue_1";
                venue.VenueDefinitionId = "harbor_tier1";
                venue.Tier = VenueTier.Tier1;
                venue.Neighborhood = Neighborhood.Harbor;
                venue.DisplayName = venueName;
                venue.Status = VenueStatus.Active;
                state.Venues.Add(venue);
                state.ActiveVenueInstanceId = "venue_1";
                state.CurrentMode = NightMode.Venue;
            }
            return state;
        }

        [Test]
        public void SessionEvents_SkipSubscribersWhoseSceneObjectWasDestroyed()
        {
            // Pasif başlayan sahne paneli Awake almadan yok edilince OnDestroy çalışmaz,
            // abonelik kalır; menüden kayıt yüklerken PhaseChanged ölü bileşende
            // NullReferenceException atıp yüklemeyi kesiyordu (Load düğmesi tepkisiz).
            var go = new UnityEngine.GameObject("DeadPhaseSubscriber");
            PhaseProbe dead = go.AddComponent<PhaseProbe>();
            int liveCalls = 0;
            Action<NightPhase, NightPhase> handlers = dead.OnPhase;
            handlers += delegate { liveCalls++; };
            UnityEngine.Object.DestroyImmediate(go);

            handlers = GameSession.WithoutDestroyedTargets(handlers);
            Assert.IsNotNull(handlers);
            Assert.AreEqual(1, handlers.GetInvocationList().Length, "yalnız canlı abone kalır");
            Assert.DoesNotThrow(delegate { handlers(NightPhase.Open, NightPhase.Plan); });
            Assert.AreEqual(1, liveCalls);

            var onlyDeadObject = new UnityEngine.GameObject("OnlyDead");
            Action<NightPhase, NightPhase> onlyDead = onlyDeadObject.AddComponent<PhaseProbe>().OnPhase;
            UnityEngine.Object.DestroyImmediate(onlyDeadObject);
            Assert.IsNull(GameSession.WithoutDestroyedTargets(onlyDead));
            Assert.IsNull(GameSession.WithoutDestroyedTargets<Action>(null));
        }

        private sealed class PhaseProbe : UnityEngine.MonoBehaviour
        {
            public void OnPhase(NightPhase previous, NightPhase next)
            {
                // Gerçek hatadaki gibi: yok edilmiş bileşende gameObject erişimi patlar.
                gameObject.SetActive(false);
            }
        }

        [Test]
        public void SaveSlots_InGameSaveKeepsTheGameVisible_MenuLoadUsesIllustration()
        {
            // Oyun içi Save'de menü illüstrasyonu kapanır, oyun karartmanın altında
            // görünür kalır; ana menü Load görünümü illüstrasyonu kullanır (BUG-R7-08).
            Assert.IsFalse(HouseEdge.UI.SaveSlotsPanel.ShowsMenuBackdrop(true));
            Assert.IsTrue(HouseEdge.UI.SaveSlotsPanel.ShowsMenuBackdrop(false));
        }

        [Test]
        public void MainMenuContinue_LoadsAutosaveDirectly_SlotsOnlyWithoutIt()
        {
            // QA rehberi: Continue son otomatik kaydı yükler; Load Game kartları açar.
            Assert.AreEqual(HouseEdge.UI.MainMenuController.ContinueRoute.LoadAutosave,
                HouseEdge.UI.MainMenuController.ResolveContinueRoute(true, true));
            Assert.AreEqual(HouseEdge.UI.MainMenuController.ContinueRoute.LoadAutosave,
                HouseEdge.UI.MainMenuController.ResolveContinueRoute(true, false));
            Assert.AreEqual(HouseEdge.UI.MainMenuController.ContinueRoute.OpenSlots,
                HouseEdge.UI.MainMenuController.ResolveContinueRoute(false, true));
            Assert.AreEqual(HouseEdge.UI.MainMenuController.ContinueRoute.None,
                HouseEdge.UI.MainMenuController.ResolveContinueRoute(false, false));
        }
    }
}
