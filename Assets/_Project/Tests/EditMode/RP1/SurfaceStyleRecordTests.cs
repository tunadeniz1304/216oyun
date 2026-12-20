using System;
using System.IO;
using System.Text.RegularExpressions;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP1;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// M13 B paketi: VenueInstanceState.SurfaceStyleId kayıt hattı. Şema v3 kalır; alanı olmayan eski kayıt
    /// yüklenir, tur-dönüş korunur, null "" olur, bilinmeyen kimlik kayıtta korunur (okuma tarafı düşürür).
    /// </summary>
    public class SurfaceStyleRecordTests
    {
        private string _directory;
        private string _path;
        private JsonUtilityTestSerializer _serializer;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "houseedge-m13b-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "autosave.json");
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
                // Test temizliği ana hatayı gölgelemez.
            }
        }

        private static GameState StateWithVenue(string styleId)
        {
            GameState state = GameStateFactory.CreateNewGame();
            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.VenueDefinitionId = "harbor_tier1";
            venue.Tier = VenueTier.Tier1;
            venue.Neighborhood = Neighborhood.Harbor;
            venue.DisplayName = "Style Test";
            venue.Status = VenueStatus.Active;
            venue.SurfaceStyleId = styleId;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = "room_1";
            room.RoomDefinitionId = "main_hall";
            room.Kind = RoomKind.MainHall;
            room.GridWidth = 10;
            room.GridHeight = 8;
            venue.Rooms.Add(room);
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;
            return state;
        }

        private GameState SaveAndLoad(GameState state)
        {
            SaveFileStore store = new SaveFileStore(_path, _serializer);
            Assert.IsTrue(store.TrySave(state), store.LastError);
            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            return loaded;
        }

        [Test]
        public void NewVenueInstance_DefaultsToEmptyStyle_AndSchemaStaysV3()
        {
            Assert.AreEqual("", new VenueInstanceState().SurfaceStyleId);
            Assert.AreEqual(3, SaveSchema.CurrentVersion);
            Assert.AreEqual(VenueSurfaceStyles.DefaultStyleId, VenueSurfaceStyles.Resolve(new VenueInstanceState().SurfaceStyleId));
        }

        [Test]
        public void OldSaveWithoutSurfaceStyleField_LoadsWithEmptyStyle()
        {
            // Mevcut v3 kaydı yaz, sonra alanı JSON'dan sök: eski (M13 öncesi) kaydı taklit eder.
            SaveFileStore store = new SaveFileStore(_path, _serializer);
            Assert.IsTrue(store.TrySave(StateWithVenue("dark_slate")), store.LastError);
            string json = File.ReadAllText(_path);
            Assert.IsTrue(json.Contains("SurfaceStyleId"), "Kayıt yeni alanı yazmalı");
            string legacy = Regex.Replace(json, "\"SurfaceStyleId\"\\s*:\\s*\"[^\"]*\"\\s*,?", "");
            Assert.IsFalse(legacy.Contains("SurfaceStyleId"), "Alan eski kayıttan sökülemedi");
            File.WriteAllText(_path, legacy);

            GameState loaded;
            Assert.IsTrue(store.TryLoad(out loaded), store.LastError);
            Assert.AreEqual(1, loaded.Venues.Count);
            Assert.AreEqual("", loaded.Venues[0].SurfaceStyleId);
            Assert.AreEqual(SaveSchema.CurrentVersion, loaded.SchemaVersion);
            Assert.AreEqual(10, loaded.Venues[0].Rooms[0].GridWidth, "Diğer alanlar etkilenmemeli");
        }

        [TestCase("warm_wood")]
        [TestCase("dark_slate")]
        [TestCase("mint_teal")]
        public void SurfaceStyleId_SurvivesSaveLoadRoundTrip(string styleId)
        {
            GameState loaded = SaveAndLoad(StateWithVenue(styleId));
            Assert.AreEqual(styleId, loaded.Venues[0].SurfaceStyleId);

            // İkinci tur: yüklenen durum tekrar yazılıp okunur.
            SaveFileStore second = new SaveFileStore(Path.Combine(_directory, "second.json"), _serializer);
            Assert.IsTrue(second.TrySave(loaded), second.LastError);
            GameState reloaded;
            Assert.IsTrue(second.TryLoad(out reloaded), second.LastError);
            Assert.AreEqual(styleId, reloaded.Venues[0].SurfaceStyleId);
        }

        [Test]
        public void NullSurfaceStyleId_NormalizesToEmpty()
        {
            GameState state = StateWithVenue(null);
            GameStateValidator.Normalize(state);
            Assert.AreEqual("", state.Venues[0].SurfaceStyleId);

            // Kayıttan geçince de "" gelir (serileştirici null yazsa bile).
            GameState loaded = SaveAndLoad(StateWithVenue(null));
            Assert.AreEqual("", loaded.Venues[0].SurfaceStyleId);
            Assert.IsTrue(GameStateValidator.Validate(loaded).IsValid);
        }

        [Test]
        public void UnknownSurfaceStyleId_IsKeptInRecord_ButResolvesToDefault()
        {
            GameState loaded = SaveAndLoad(StateWithVenue("neon_pink_v9"));
            Assert.AreEqual("neon_pink_v9", loaded.Venues[0].SurfaceStyleId, "Kayıt bilinmeyen kimliği silmemeli");
            Assert.AreEqual(VenueSurfaceStyles.DefaultStyleId, VenueSurfaceStyles.Resolve(loaded.Venues[0].SurfaceStyleId));
            Assert.IsTrue(GameStateValidator.Validate(loaded).IsValid);

            GameStateValidator.Normalize(loaded);
            Assert.AreEqual("neon_pink_v9", loaded.Venues[0].SurfaceStyleId, "Normalize bilinmeyeni mutasyona uğratmaz");
        }
    }
}
