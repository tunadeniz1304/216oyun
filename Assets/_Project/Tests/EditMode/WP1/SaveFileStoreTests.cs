using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using NUnit.Framework;

namespace HouseEdge.Tests.WP1
{
    public class SaveFileStoreTests
    {
        private string _directory;
        private string _path;
        private JsonUtilityTestSerializer _serializer;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "houseedge-wp1-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "autosave.json");
            _serializer = new JsonUtilityTestSerializer();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(_directory))
                {
                    Directory.Delete(_directory, true);
                }
            }
            catch (Exception)
            {
                // Test temizliği ana hatayı gölgelemez.
            }
        }

        [Test]
        public void SaveLoad_RoundTripPreservesRichState()
        {
            GameState state = CreateRichState();
            SaveFileStore store = new SaveFileStore(_path, _serializer);

            Assert.IsFalse(store.HasAutosave());
            Assert.IsTrue(store.TrySave(state), store.LastError);
            Assert.IsTrue(store.HasAutosave());
            Assert.IsFalse(File.Exists(_path + ".tmp"));

            string savedJson = File.ReadAllText(_path);
            Assert.IsTrue(savedJson.Length > 100);

            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.AreEqual(7, store.LastLoadedSavedNight);
            AssertLoadedRichState(loaded);

            // Yeniden serileştirme derin esitlik uretmelidir. W3: zarf artik
            // SavedAtUtc tasir (her kayitta guncellenir) bu yuzden bayt bayt
            // esitlik yerine ikinci tur yuklemede alan alan dogrulama yapilir.
            SaveFileStore secondStore = new SaveFileStore(Path.Combine(_directory, "second.json"), _serializer);
            Assert.IsTrue(secondStore.TrySave(loaded), secondStore.LastError);
            GameState reloaded;
            Assert.IsTrue(secondStore.TryLoad(out reloaded), secondStore.LastError);
            AssertLoadedRichState(reloaded);
        }

        [Test]
        public void Save_SetsSavedPhaseToPlanAndSavedNight()
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.NightNumber = 12;
            state.CurrentPhase = NightPhase.Report;

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            Assert.IsTrue(store.TrySave(state), store.LastError);

            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.AreEqual(NightPhase.Report, state.CurrentPhase);
            Assert.AreEqual(NightPhase.Plan, loaded.CurrentPhase);
            Assert.AreEqual(12, loaded.NightNumber);
            Assert.AreEqual(12, store.LastLoadedSavedNight);
        }

        /// <summary>
        /// QA18 fix T1 (REV-09): test gercek SaveManager ile gecersiz/çakışan
        /// geçici dosya üretip Debug.LogError basıyordu (Console kirliliği).
        /// Yazma hatası artık yan etkisiz sahte slot yöneticisiyle sınanır.
        /// </summary>
        private sealed class FailingSlotSaveManager : ISlotSaveManager
        {
            public int SaveAttempts;
            public string AutosavePath { get { return "fake_autosave.json"; } }
            public bool HasAutosave() { return false; }
            public void SaveNightEnd(GameState state) { }
            public bool TryLoad(out GameState state) { state = null; return false; }
            public void DeleteAutosave() { }
            public bool SaveToSlot(int slotId, GameState state) { SaveAttempts++; return false; }
            public bool TryLoadSlot(int slotId, out GameState state) { state = null; return false; }
            public bool HasSlot(int slotId) { return false; }
            public void DeleteSlot(int slotId) { }
            public bool TryGetSlotSummary(int slotId, out SaveSlotSummary summary)
            {
                summary = SaveSlotSummary.Empty(slotId);
                return false;
            }
            public bool HasAnySlot() { return false; }
        }

        [TestCase(SaveSlots.Autosave)]
        [TestCase(SaveSlots.FirstManual)]
        public void Session_WriteFailureReturnsFalseAndPreservesLivePhase(int slot)
        {
            var root = new UnityEngine.GameObject("SaveFailureTest");
            try
            {
                var failing = new FailingSlotSaveManager();
                var session = root.AddComponent<GameSession>();
                session.BindSaveManager(failing);
                var state = session.StartNewGame(new NewGameOptions());
                state.CurrentPhase = NightPhase.Open;

                Assert.IsFalse(session.SaveToSlot(slot));
                Assert.AreEqual(1, failing.SaveAttempts, "slot yöneticisine tam bir yazma denemesi gitmeli");
                Assert.AreEqual(NightPhase.Open, state.CurrentPhase, "başarısız yazma canlı fazı bozmamalı");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Session_DamagedManualSlotRemainsVisibleForRecovery()
        {
            Directory.CreateDirectory(_directory);
            var root = new UnityEngine.GameObject("DamagedSaveTest");
            try
            {
                var manager = root.AddComponent<HouseEdge.Managers.SaveManager>();
                manager.ConfigureSavePath(_path);
                var session = root.AddComponent<GameSession>();
                session.BindSaveManager(manager);
                File.WriteAllText(new SaveFileStore(_path, _serializer).PathForSlot(2), "{broken");
                var summary = session.GetSlotSummaries()[2];
                Assert.IsTrue(summary.FileExists);
                Assert.IsFalse(summary.Exists);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Load_MissingFile_FailsSafely()
        {
            SaveFileStore store = new SaveFileStore(_path, _serializer);
            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
            Assert.IsNull(loaded);
            Assert.IsFalse(string.IsNullOrEmpty(store.LastError));
        }

        [Test]
        public void Load_CorruptFile_FailsSafely()
        {
            File.WriteAllText(_path, "this is not json {{{");
            SaveFileStore store = new SaveFileStore(_path, _serializer);

            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
            Assert.IsNull(loaded);
            Assert.IsFalse(string.IsNullOrEmpty(store.LastError));
        }

        [Test]
        public void Load_EmptyFile_FailsSafely()
        {
            File.WriteAllText(_path, "   ");
            SaveFileStore store = new SaveFileStore(_path, _serializer);

            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
            Assert.IsNull(loaded);
        }

        [Test]
        public void Load_JsonWithoutState_FailsSafely()
        {
            File.WriteAllText(_path, "{\"SchemaVersion\":1,\"SavedNight\":1}");
            SaveFileStore store = new SaveFileStore(_path, _serializer);

            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
        }

        [Test]
        public void Save_InvalidState_DoesNotOverwriteExistingSave()
        {
            SaveFileStore store = new SaveFileStore(_path, _serializer);
            GameState good = GameStateFactory.CreateNewGame();
            good.NightNumber = 3;
            Assert.IsTrue(store.TrySave(good), store.LastError);
            string before = File.ReadAllText(_path);

            GameState broken = GameStateFactory.CreateNewGame();
            broken.NightNumber = 0;
            Assert.IsFalse(store.TrySave(broken));
            Assert.AreEqual(before, File.ReadAllText(_path));

            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.AreEqual(3, loaded.NightNumber);
        }

        [Test]
        public void Load_NewerSchemaVersion_IsRejected()
        {
            GameState state = GameStateFactory.CreateNewGame();
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 999;
            envelope.SavedNight = state.NightNumber;
            envelope.State = state;
            File.WriteAllText(_path, _serializer.Serialize(envelope));

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
            StringAssert.Contains("newer", store.LastError);
        }

        [Test]
        public void Load_OlderSchemaWithoutMigration_IsRejected()
        {
            WriteEnvelopeWithVersion(0);

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
            StringAssert.Contains("migration", store.LastError.ToLower());
        }

        [Test]
        public void Load_OlderSchemaWithMigration_IsUpgraded()
        {
            WriteEnvelopeWithVersion(0);

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            store.RegisterMigration(0, delegate(SaveEnvelope envelope)
            {
                if (string.IsNullOrEmpty(envelope.State.Player.Nickname))
                {
                    envelope.State.Player.Nickname = envelope.State.Player.DisplayName;
                }

                envelope.SchemaVersion = 1;
                envelope.State.SchemaVersion = 1;
                return true;
            });

            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            // W3: v1->v2 yerlesik migrasyonu zinciri tamamlar (0->1 ozel + 1->2 yerlesik).
            Assert.AreEqual(SaveSchema.CurrentVersion, loaded.SchemaVersion);
            Assert.AreEqual("LegacyName", loaded.Player.Nickname);
        }

        [Test]
        public void Load_MigrationThatDoesNotAdvanceVersion_IsRejected()
        {
            WriteEnvelopeWithVersion(0);

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            store.RegisterMigration(0, delegate(SaveEnvelope envelope) { return true; });

            GameState loaded;
            Assert.IsFalse(store.TryLoad(out loaded));
        }

        [Test]
        public void Delete_RemovesAutosave()
        {
            SaveFileStore store = new SaveFileStore(_path, _serializer);
            Assert.IsTrue(store.TrySave(GameStateFactory.CreateNewGame()), store.LastError);
            Assert.IsTrue(store.HasAutosave());

            store.DeleteAutosave();
            Assert.IsFalse(store.HasAutosave());
        }

        [Test]
        public void Save_CreatesMissingDirectory()
        {
            string nested = Path.Combine(_directory, "a", "b", "autosave.json");
            SaveFileStore store = new SaveFileStore(nested, _serializer);
            Assert.IsTrue(store.TrySave(GameStateFactory.CreateNewGame()), store.LastError);
            Assert.IsTrue(File.Exists(nested));
        }

        // ---------------------------------------------------------------
        // M01 / D-29: v2 -> v3 migrasyonu (DECISIONS D-29 ek karar 2)
        // ---------------------------------------------------------------

        [Test]
        public void MigrateV2ToV3_StreetStageSave_StartsOnCityMapWith3000AtNight1()
        {
            GameState state = CreateStreetStageV2State();
            WriteV2Envelope(state);

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            SaveEnvelope envelope;
            Assert.IsTrue(store.TryLoadEnvelope(SaveSlots.Autosave, out envelope), store.LastError);
            GameState loaded = envelope.State;

            Assert.AreEqual(3, SaveSchema.CurrentVersion);
            Assert.AreEqual(SaveSchema.CurrentVersion, envelope.SchemaVersion);
            Assert.AreEqual(SaveSchema.CurrentVersion, loaded.SchemaVersion);
            Assert.AreEqual(3000, loaded.Resources.Cash);
            Assert.AreEqual(1, loaded.NightNumber);
            Assert.AreEqual(1, store.LastLoadedSavedNight);
            Assert.AreEqual(1, envelope.SavedNight);
            Assert.AreEqual(NightPhase.Plan, loaded.CurrentPhase);
            Assert.AreEqual("", loaded.ActiveVenueInstanceId);
            Assert.AreEqual(SceneNames.CityMap, SceneFlow.SceneForGame(loaded));
            Assert.AreEqual(0, loaded.Career.NightsPlayed);
            Assert.AreEqual(0, loaded.Career.TotalProfitLifetime);
            Assert.AreEqual("", loaded.PendingDecisionEventId);
            Assert.AreEqual("StreetKid", loaded.Player.DisplayName);
            Assert.AreEqual(3, loaded.Player.Attributes.Charisma);

            AssertStreetDataCleared(loaded);
            Assert.IsTrue(GameStateValidator.Validate(loaded).IsValid,
                string.Join("; ", GameStateValidator.Validate(loaded).Errors));
        }

        [Test]
        public void MigrateV2ToV3_VenueSave_KeepsNightCashAndVenue_ClearsStreetData()
        {
            GameState state = CreateRichState();
            state.SchemaVersion = 2;
            state.NightNumber = 12;
            state.Resources.Cash = 2500;
            AddStreetLeftovers(state);
            WriteV2Envelope(state);

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            SaveEnvelope envelope;
            Assert.IsTrue(store.TryLoadEnvelope(SaveSlots.Autosave, out envelope), store.LastError);
            GameState loaded = envelope.State;

            Assert.AreEqual(SaveSchema.CurrentVersion, envelope.SchemaVersion);
            Assert.AreEqual(12, loaded.NightNumber);
            Assert.AreEqual(12, store.LastLoadedSavedNight);
            Assert.AreEqual(2500, loaded.Resources.Cash);
            Assert.AreEqual("venue_1", loaded.ActiveVenueInstanceId);
            Assert.AreEqual(NightMode.Venue, loaded.CurrentMode);
            Assert.AreEqual(1, loaded.Venues.Count);
            Assert.AreEqual("Joker's Place", loaded.Venues[0].DisplayName);
            Assert.AreEqual(1, loaded.Staff.Count);
            Assert.AreEqual(6, loaded.Career.NightsPlayed);
            Assert.AreEqual(9000, loaded.Career.TotalProfitLifetime);
            Assert.AreEqual(SceneNames.Venue, SceneFlow.SceneForGame(loaded));

            // Banka borcu kalir, yalniz Kara Necmi IOU'su silinir.
            Assert.AreEqual(1, loaded.Debts.Count);
            Assert.AreEqual(DebtSource.Bank, loaded.Debts[0].Source);
            Assert.AreEqual("debt_1", loaded.Debts[0].DebtId);
            AssertStreetDataCleared(loaded);
            // Mekan kilometre taslari ve ilgisiz bayraklar korunur.
            Assert.IsNotNull(FindMilestone(loaded, "first_venue"));
            Assert.IsTrue(FindMilestone(loaded, "first_venue").IsCompleted);
            Assert.IsNotNull(FindFlag(loaded, "story_flag"));
            Assert.IsTrue(GameStateValidator.Validate(loaded).IsValid,
                string.Join("; ", GameStateValidator.Validate(loaded).Errors));
        }

        [Test]
        public void LoadV3Save_IsNotMigrated()
        {
            // v3 kayitta mekansiz durum (CityMap'te secim bekleyen oyun) bile
            // migrasyondan gecmez: nakit ve gece aynen kalir.
            GameState state = GameStateFactory.CreateNewGame();
            state.NightNumber = 5;
            state.Resources.Cash = 2200;
            state.Career.NightsPlayed = 4;
            state.Milestones.Add(new MilestoneProgressState { MilestoneId = "cash_500_street", IsCompleted = true, CompletedNight = 1 });

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            Assert.IsTrue(store.TrySave(state), store.LastError);
            string savedJson = File.ReadAllText(_path);

            int calls = 0;
            store.RegisterMigration(2, delegate(SaveEnvelope envelope)
            {
                calls++;
                return SaveFileStore.Migrate2To3(envelope);
            });

            SaveEnvelope loadedEnvelope;
            Assert.IsTrue(store.TryLoadEnvelope(SaveSlots.Autosave, out loadedEnvelope), store.LastError);
            GameState loaded = loadedEnvelope.State;
            Assert.AreEqual(0, calls, "v3 kayit migrasyon zincirine girmemeli");
            Assert.AreEqual(3, loadedEnvelope.SchemaVersion);
            Assert.AreEqual(5, loaded.NightNumber);
            Assert.AreEqual(2200, loaded.Resources.Cash);
            Assert.AreEqual(4, loaded.Career.NightsPlayed);
            Assert.IsNotNull(FindMilestone(loaded, "cash_500_street"));
            // Yuklenen kayit dosyaya dokunmaz.
            Assert.AreEqual(savedJson, File.ReadAllText(_path));
        }

        [Test]
        public void MigrateV1Save_ChainsThroughV2ToV3()
        {
            GameState state = CreateStreetStageV2State();
            state.SchemaVersion = 1;
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 1;
            envelope.SavedNight = state.NightNumber;
            envelope.State = state;
            File.WriteAllText(_path, InjectLegacyStreetFields(_serializer.Serialize(envelope)));

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.AreEqual(SaveSchema.CurrentVersion, loaded.SchemaVersion);
            Assert.AreEqual(3000, loaded.Resources.Cash);
            Assert.AreEqual(1, loaded.NightNumber);
            AssertStreetDataCleared(loaded);
        }

        [Test]
        public void Migrate2To3_GameOverWithoutVenue_IsNotResetToNewStart()
        {
            GameState state = CreateStreetStageV2State();
            state.IsGameOver = true;
            state.EndReason = GameEndReason.Foreclosed;
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 2;
            envelope.SavedNight = 5;
            envelope.State = state;

            Assert.IsTrue(SaveFileStore.Migrate2To3(envelope));
            Assert.AreEqual(3, envelope.SchemaVersion);
            Assert.AreEqual(5, state.NightNumber);
            Assert.AreEqual(450, state.Resources.Cash);
            AssertStreetDataCleared(state);
        }

        [Test]
        public void MigrateV2ToV3_LegacyStreetJson_IsIgnoredAndNotWrittenBack()
        {
            GameState state = CreateStreetStageV2State();
            WriteV2Envelope(state);
            StringAssert.Contains("\"CheatSkill\"", File.ReadAllText(_path), "test girdisi eski alanlari icermeli");

            SaveFileStore store = new SaveFileStore(_path, _serializer);
            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.IsTrue(store.TrySave(loaded), store.LastError);
            string rewritten = File.ReadAllText(_path);
            StringAssert.DoesNotContain("\"Street\"", rewritten);
            StringAssert.DoesNotContain("CheatSkill", rewritten);
            StringAssert.DoesNotContain("SuccessfulStreetCheats", rewritten);
        }

        [Test]
        public void LoadV3Save_LegacyStreetModeValue_NormalizesToVenue()
        {
            // M01 1. paketin yazdigi v3 mekan oncesi kayit NightMode 0 tasiyabilir.
            GameState state = GameStateFactory.CreateNewGame();
            SaveFileStore store = new SaveFileStore(_path, _serializer);
            Assert.IsTrue(store.TrySave(state), store.LastError);
            // Kaydetme normalize eder; eski 0 degerini dosyaya elle geri yaz.
            string json = File.ReadAllText(_path);
            json = Regex.Replace(json, "\"CurrentMode\"(\\s*):(\\s*)1\\b", "\"CurrentMode\"$1:${2}0");
            json = Regex.Replace(json, "\"Mode\"(\\s*):(\\s*)1\\b", "\"Mode\"$1:${2}0");
            File.WriteAllText(_path, json);
            Assert.IsTrue(Regex.IsMatch(json, "\"CurrentMode\"\\s*:\\s*0\\b"), "eski deger 0 yazilmali");
            Assert.AreEqual((NightMode)0, LegacyStreetMode);

            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.AreEqual(NightMode.Venue, loaded.CurrentMode);
            Assert.AreEqual(NightMode.Venue, loaded.TonightPlan.Mode);
            Assert.IsTrue(GameStateValidator.IsBeforeFirstVenue(loaded));
            Assert.AreEqual(SceneNames.CityMap, SceneFlow.SceneForGame(loaded));
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(5, 1)]
        [TestCase(6, 1)]
        [TestCase(7, 2)]
        [TestCase(11, 6)]
        [TestCase(12, 7)]
        public void Migrate2To3_RemapsTutorialStepPastRemovedStreetSteps(int oldIndex, int expected)
        {
            GameState state = CreateStreetStageV2State();
            state.Flags.Add(new FlagState { Key = "tutorial_step", IntValue = oldIndex });
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 2;
            envelope.SavedNight = 5;
            envelope.State = state;

            Assert.IsTrue(SaveFileStore.Migrate2To3(envelope));
            Assert.AreEqual(expected, FindFlag(state, "tutorial_step").IntValue);
        }

        [Test]
        public void Migrate2To3_KeepsFirstVenueMilestone()
        {
            GameState state = CreateStreetStageV2State();
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 2;
            envelope.SavedNight = 5;
            envelope.State = state;

            Assert.IsTrue(SaveFileStore.Migrate2To3(envelope));
            Assert.IsNotNull(FindMilestone(state, "first_venue"), "first_venue kilometre tasi kalir (D-29 karari)");
        }

        [Test]
        public void Migrate2To3_NullEnvelopeOrState_IsDeclined()
        {
            Assert.IsFalse(SaveFileStore.Migrate2To3(null));
            SaveEnvelope empty = new SaveEnvelope();
            empty.SchemaVersion = 2;
            empty.State = null;
            Assert.IsFalse(SaveFileStore.Migrate2To3(empty));
        }

        private static GameState CreateStreetStageV2State()
        {
            NewGameOptions options = new NewGameOptions();
            options.PlayerDisplayName = "StreetKid";
            options.Charisma = 3;
            options.SaveId = "save-street";
            options.MasterSeed = 4242;
            GameState state = GameStateFactory.CreateNewGame(options, new BalanceConfigData());
            state.SchemaVersion = 2;
            state.NightNumber = 5;
            state.Resources.Cash = 450;
            // v2 sokak gecesi: NightMode 0 (D-29 ile enum'dan kalkti).
            state.CurrentMode = LegacyStreetMode;
            state.TonightPlan.Mode = LegacyStreetMode;
            state.Career.NightsPlayed = 4;
            state.Career.TotalProfitLifetime = 250;
            state.PendingDecisionEventId = "necmi_street_offer";
            AddStreetLeftovers(state);
            return state;
        }

        private static void AddStreetLeftovers(GameState state)
        {
            state.Debts.Add(new DebtState
            {
                DebtId = "iou_necmi",
#pragma warning disable 618 // D-29: korunan enum degeri v2 -> v3 IOU migrasyon testinin girdisidir.
                Source = DebtSource.IOU,
#pragma warning restore 618
                Status = DebtStatus.Active,
                Principal = 50,
                RemainingPrincipal = 50,
                TermNights = 3,
                StartNight = 2,
                InstallmentAmount = 0,
                NextDueNight = 5
            });
            state.Milestones.Add(new MilestoneProgressState { MilestoneId = "cash_500_street", CurrentValue = 450f });
            state.Milestones.Add(new MilestoneProgressState { MilestoneId = "street_cheats_3", CurrentValue = 2f });
            state.Milestones.Add(new MilestoneProgressState { MilestoneId = "first_venue", CurrentValue = state.Venues.Count, IsCompleted = state.Venues.Count > 0, CompletedNight = state.Venues.Count > 0 ? 3 : -1 });
            state.Flags.Add(new FlagState { Key = "milestone_completed_street_cheats_3", BoolValue = true, IntValue = 4 });
        }

        private static readonly NightMode LegacyStreetMode = (NightMode)0;

        /// <summary>
        /// v2 JSON'unda olup D-29 ile sozlesmeden kalkan alanlari (GameState.Street,
        /// Player.CheatSkill, sokak kariyer sayaclari) eski kayit gibi yazar.
        /// </summary>
        private static string InjectLegacyStreetFields(string json)
        {
            json = Regex.Replace(json, "\"Career\"\\s*:\\s*\\{", delegate (Match m)
            {
                return "\"Street\": { \"IsCityMapUnlocked\": false, \"ClosedGameIds\": [\"shell_game\"], "
                    + "\"ClosedUntilNight\": 9, \"CashEarnedTonight\": 120, \"HandsPlayedTonight\": 7 },\n"
                    + m.Value + " \"SuccessfulStreetCheats\": 2, \"StreetTimesCaught\": 1,";
            });
            json = Regex.Replace(json, "\"Player\"\\s*:\\s*\\{", delegate (Match m)
            {
                return m.Value + " \"CheatSkill\": 3,";
            });
            return json;
        }

        private static void AssertStreetDataCleared(GameState state)
        {
            // Street/CheatSkill/sokak sayaclari sozlesmede yok; eski NightMode 0 Venue'ya doner.
            Assert.AreEqual(NightMode.Venue, state.CurrentMode);
            Assert.AreEqual(NightMode.Venue, state.TonightPlan.Mode);
            foreach (DebtState debt in state.Debts)
            {
#pragma warning disable 618 // D-29: korunan enum degeri IOU borcunun temizlendigini dogrulamak icin okunur.
                Assert.AreNotEqual(DebtSource.IOU, debt.Source, "IOU borcu kalmamali");
#pragma warning restore 618
            }
            Assert.IsNull(FindMilestone(state, "cash_500_street"));
            Assert.IsNull(FindMilestone(state, "street_cheats_3"));
            Assert.IsNull(FindFlag(state, "milestone_completed_street_cheats_3"));
        }

        private static MilestoneProgressState FindMilestone(GameState state, string id)
        {
            foreach (MilestoneProgressState progress in state.Milestones)
            {
                if (progress != null && progress.MilestoneId == id) return progress;
            }
            return null;
        }

        private static FlagState FindFlag(GameState state, string key)
        {
            foreach (FlagState flag in state.Flags)
            {
                if (flag != null && flag.Key == key) return flag;
            }
            return null;
        }

        private void WriteV2Envelope(GameState state)
        {
            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = 2;
            envelope.SavedNight = state.NightNumber;
            envelope.SlotId = SaveSlots.Autosave;
            envelope.SavedAtUtc = "2026-12-01T00:00:00.0000000Z";
            envelope.State = state;
            File.WriteAllText(_path, InjectLegacyStreetFields(_serializer.Serialize(envelope)));
        }

        private void WriteEnvelopeWithVersion(int version)
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.SchemaVersion = version;
            state.Player.DisplayName = "LegacyName";
            state.Player.Nickname = "";

            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = version;
            envelope.SavedNight = 1;
            envelope.State = state;
            File.WriteAllText(_path, _serializer.Serialize(envelope));
        }

        private static GameState CreateRichState()
        {
            NewGameOptions options = new NewGameOptions();
            options.PlayerDisplayName = "Berke";
            options.PlayerNickname = "Joker";
            options.Gender = CharacterGender.Male;
            options.HairId = "hair_1";
            options.FaceId = "face_1";
            options.SkinToneId = "skin_1";
            options.SaveId = "save-rich";
            options.MasterSeed = 777;
            options.StartingOutfitIds = new List<string> { "starter_tee" };

            GameState state = GameStateFactory.CreateNewGame(options, new BalanceConfigData());
            state.NightNumber = 7;
            state.Resources.Cash = 1234;
            state.Resources.Reputation = 42.5f;
            state.Resources.Heat = 33f;
            state.Resources.CustomerTrust = 61f;
            state.Resources.LastNightSatisfaction = 70f;
            state.Resources.TonightSatisfaction = 55f;
            state.Secondary.CommissionerRelation = 44f;
            state.Secondary.CreditScore = 66;
            state.Secondary.CreditLimit = 750;
            state.Secondary.Prestige = 120;
            state.Career.TotalProfitLifetime = 9000;
            state.Career.NightsPlayed = 6;
            state.Player.TitleIds.Add("back_room_owner");
            state.Player.PerkIds.Add("police_friend");
            state.Flags.Add(new FlagState { Key = "story_flag", BoolValue = true, IntValue = 2 });
            state.UnlockedFeatureIds.Add("city_map");

            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.VenueDefinitionId = "harbor_tier1";
            venue.Tier = VenueTier.Tier1;
            venue.Neighborhood = Neighborhood.Harbor;
            venue.DisplayName = "Joker's Place";
            venue.Status = VenueStatus.Active;
            venue.ParavanLevel = 1;
            venue.FullGridUnlocked = true;
            venue.CompletedRenovationIds.Add("paint_and_signage");
            venue.Metrics.Attraction = 12;
            venue.Metrics.Comfort = 9;
            venue.Metrics.Capacity = 8;
            venue.Metrics.Security = 4;
            venue.Metrics.Concealment = 6;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = "room_1";
            room.RoomDefinitionId = "main_hall";
            room.Kind = RoomKind.MainHall;
            room.GridWidth = 6;
            room.GridHeight = 4;
            room.BlockedCells.Add(new GridCellState { X = 0, Y = 0 });
            ItemPlacementState placement = new ItemPlacementState();
            placement.PlacementId = "placement_1";
            placement.ItemDefinitionId = "hilo_table";
            placement.GameKind = GameKind.HiLo;
            placement.Quality = ItemQuality.Luxury;
            placement.GridX = 1;
            placement.GridY = 2;
            placement.RotationQuarterTurns = 1;
            placement.WidthCells = 1;
            placement.HeightCells = 2;
            placement.Durability = 87;
            placement.IsRigged = true;
            placement.RigRiskTier = RiskTier.Medium;
            placement.RuleVariantId = "hilo_push";
            placement.TargetRtp = 0.95f;
            room.Placements.Add(placement);
            venue.Rooms.Add(room);
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;

            state.Staff.Add(new StaffMemberState
            {
                StaffId = "staff_1",
                RoleDefinitionId = "dealer",
                RoleKind = StaffRoleKind.Dealer,
                DisplayName = "Ayla",
                Skill = 4,
                Loyalty = 3,
                WagePerNight = 55,
                Morale = 80,
                Fatigue = 20,
                AssignedVenueInstanceId = "venue_1",
                AssignedPlacementId = "placement_1"
            });

            state.Debts.Add(new DebtState
            {
                DebtId = "debt_1",
                Source = DebtSource.Bank,
                Status = DebtStatus.Active,
                Principal = 1000,
                RemainingPrincipal = 600,
                TotalInterestRate = 0.10f,
                TermNights = 7,
                StartNight = 6,
                InstallmentAmount = 157,
                InstallmentsPaid = 1,
                NextDueNight = 8
            });

            state.Milestones.Add(new MilestoneProgressState
            {
                MilestoneId = "first_500",
                CurrentValue = 1234f,
                IsCompleted = true,
                CompletedNight = 5
            });

            state.Rivals.Add(new RivalState
            {
                RivalId = "rival_1",
                DisplayName = "Golden Palace",
                Neighborhood = Neighborhood.Market,
                Tier = VenueTier.Tier2,
                Attraction = 20f,
                Reputation = 55f,
                VenueValue = 6000,
                Cash = 3000,
                CustomersLastNight = 12,
                Heat = 10,
                Rank = 1
            });

            WeeklyRankSnapshotState snapshot = new WeeklyRankSnapshotState();
            snapshot.NightNumber = 7;
            snapshot.Entries.Add(new RankEntryState { Name = "Joker", Value = 5000, Rank = 2, IsPlayer = true });
            state.LatestRankSnapshot = snapshot;
            state.RankHistory.Add(snapshot);

            state.ActiveInstantEvents.Add(new EventInstanceState
            {
                InstanceId = "event_1",
                EventDefinitionId = "machine_breakdown",
                Kind = EventKind.Instant,
                Incident = IncidentKind.MachineBreakdown,
                SpawnedNight = 7,
                SpawnedSliceIndex = 1,
                SecondsToEscalate = 20f,
                TargetPlacementId = "placement_1"
            });

            state.TonightPlan.BribePaidTonight = 200;
            return state;
        }

        private static void AssertLoadedRichState(GameState state)
        {
            Assert.AreEqual("save-rich", state.SaveId);
            Assert.AreEqual(777, state.MasterSeed);
            Assert.AreEqual(7, state.NightNumber);
            Assert.AreEqual(NightMode.Venue, state.CurrentMode);
            Assert.AreEqual("Joker", state.Player.Nickname);
            Assert.AreEqual(1234, state.Resources.Cash);
            Assert.AreEqual(42.5f, state.Resources.Reputation);
            Assert.AreEqual(33f, state.Resources.Heat);
            Assert.AreEqual(61f, state.Resources.CustomerTrust);
            Assert.AreEqual(120, state.Secondary.Prestige);
            Assert.AreEqual(9000, state.Career.TotalProfitLifetime);
            Assert.AreEqual(new[] { "city_map" }, state.UnlockedFeatureIds);
            Assert.AreEqual(1, state.Venues.Count);
            Assert.AreEqual("Joker's Place", state.Venues[0].DisplayName);
            Assert.AreEqual(1, state.Venues[0].Rooms[0].Placements.Count);
            Assert.AreEqual(87, state.Venues[0].Rooms[0].Placements[0].Durability);
            Assert.IsTrue(state.Venues[0].Rooms[0].Placements[0].IsRigged);
            Assert.AreEqual(1, state.Staff.Count);
            Assert.AreEqual("Ayla", state.Staff[0].DisplayName);
            Assert.AreEqual(600, state.Debts[0].RemainingPrincipal);
            Assert.IsTrue(state.Milestones[0].IsCompleted);
            Assert.AreEqual(1, state.Rivals.Count);
            Assert.AreEqual(7, state.LatestRankSnapshot.NightNumber);
            Assert.AreEqual(1, state.ActiveInstantEvents.Count);
            Assert.AreEqual(200, state.TonightPlan.BribePaidTonight);
        }
    }
}
