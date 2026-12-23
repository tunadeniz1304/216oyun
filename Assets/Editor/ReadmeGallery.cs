using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// README'deki görüntülerin adayları: dolu geceler arayüzsüz ve yakından, ekranlar arayüzle. Builds/readme_*.png.
    /// Seçilenler küçültülüp docs/gorseller/ içine konur.
    public static class ReadmeGallery
    {
        [MenuItem("Casino/README Görselleri")]
        public static void Run() => PlayGallery.Run("README", Halls);
        [MenuItem("Casino/README Ekran Görselleri")]
        public static void RunScreens() => PlayGallery.Run("README EKRAN", Screens);

        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        const int Quiet = 45;
        static void Shot(string name) => PlayGallery.Shot("readme_" + name);

        /// Arayüzsüz, istenen yerden ve yakınlıktan.
        static IEnumerator Bare(string name, float x, float z, float size)
        {
            Root.style.display = DisplayStyle.None;
            IsoCamera.I.target = new Vector3(x, 0, z);
            IsoCamera.I.size = size;
            yield return Quiet;
            Shot(name);
            Root.style.display = DisplayStyle.Flex;
        }

        static IEnumerator Go(int tier)
        {
            Check(G.Find<Moving>().Jump(tier) == null && G.Venue.tier == tier, $"{tier}. mekâna geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 338;
            G.Set(Stat.Cash, 80000, "Test");
            yield return 5;
            if (tier == 1) Furnish();
            else Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyalar sığmadı");
            G.Set(Stat.Cash, tier == 1 ? 2400 : tier == 2 ? 14200 : 48600, "Test");
        }

        static void Furnish()
        {
            G.Find<Renovation>().DoAll();
            G.Find<Rooms>().OpenAll();
            var staff = G.Find<Staff>();
            foreach (var (type, x, z) in new[] { ("hilo", -2f, 2f), ("barbut", 1.6f, .2f), ("hilo", -2f, -1.4f), ("jukebox", -3.6f, 3.6f), ("plant", 4f, 3.6f), ("sofa", 3f, 3.6f), ("rug", 0f, 1f) })
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z) = (x, z);
                World.I.ClampToRoom(d);
                if (!World.I.CanPlace(d, out _)) continue;
                World.I.Add(d);
                if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), World.I.data.items[^1].id);
            }
        }

        static IEnumerator Night(float until)
        {
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 80, "Test");
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            while (G.Clock < until && G.Phase == Phase.Night) yield return 1;
        }

        static IEnumerator Halls()
        {
            GameRunner.I.StartNew();
            yield return 5;
            for (int tier = 1; tier <= 3; tier++)
            {
                for (var e = Go(tier); e.MoveNext();) yield return e.Current;
                Size(1600, 900);
                for (var e = Night(tier == 1 ? 26 : 34); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Frame();
                yield return Quiet;
                Shot($"{tier}_full");
                Size(1000, 750);
                Root.style.display = DisplayStyle.None;
                IsoCamera.I.Frame();
                yield return Quiet;
                Shot($"{tier}_square");
                Root.style.display = DisplayStyle.Flex;
                Size(1600, 900);
                foreach (var (name, x, z, s) in tier == 1 ? new[] { ("a", 0f, 0f, 4.6f), ("b", 0f, 1f, 3.4f) }
                    : tier == 2 ? new[] { ("a", 0f, 0f, 6.5f), ("b", -3f, 1f, 4.8f), ("c", 3f, -2f, 4.8f), ("vip", 4f, -7f, 3.6f) }
                    : new[] { ("a", 0f, -1f, 7.5f), ("b", 2f, -3f, 5.6f), ("c", 5f, -5f, 4.6f), ("d", -4f, 1f, 5.6f), ("e", 5f, 2f, 5.6f) })
                    for (var e = Bare($"{tier}_{name}", x, z, s); e.MoveNext();) yield return e.Current;
                if (tier == 3)
                {
                    var r = Rooms.Area(RoomKind.Stage).Value;
                    for (var e = Bare("3_stage", r.center.x, r.center.y + .3f, 2.9f); e.MoveNext();) yield return e.Current;
                    for (var e = Bare("3_stage_wide", r.center.x - 1.5f, r.center.y + 1.5f, 4); e.MoveNext();) yield return e.Current;
                }
                IsoCamera.I.Frame();
                G.SkipNight();
                G.NextDay();
                yield return 10;
            }
        }

        static IEnumerator Screens()
        {
            Size(1600, 900);
            GameRunner.I.StartNew();
            yield return 5;
            for (var e = Go(2); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Reputation, 58, "Test");
            Events.Data.waiting.Clear();
            Check(G.Find<CityMap>().Open(), "harita açılmadı");
            Click(Pin("Casino"));
            yield return Quiet;
            Shot("map_casino");
            G.CloseMap();
            yield return 10;

            // olay kartları
            KeepCard = true;
            for (var e = Night(24); e.MoveNext();) yield return e.Current;
            IsoCamera.I.Frame();
            foreach (var id in new[] { "6.5", "7.3", "5.1", "7.1", "3.2" })
            {
                while (Events.Card is { } open) { if (open.result == null) Events.Pick(open.choices.First(c => c.why == null).key); Events.Continue(); yield return 1; }
                if (Events.Try(id) is { } why) { Debug.Log($"README EKRAN {id}: {why}"); continue; }
                yield return Quiet;
                Shot("card_" + id.Replace('.', '_'));
            }
            while (Events.Card is { } last) { if (last.result == null) Events.Pick(last.choices.First(c => c.why == null).key); Events.Continue(); yield return 1; }

            // ilk baskının sahnesi, sonra kartı
            KeepStory = true;
            G.Set(Stat.Heat, 85, "Test");
            Check(Events.Try("5.4") == null, "baskın çağrılamadı");
            int seen = -1;
            yield return 2;
            for (float end = Time.unscaledTime + 25; SceneStage.I.Playing && Time.unscaledTime < end;)
            {
                if (SceneStage.I.BeatNow != seen)
                {
                    seen = SceneStage.I.BeatNow;
                    for (float t = Time.unscaledTime + 2; Time.unscaledTime < t && SceneStage.I.Playing;) yield return 1;
                    Shot("raid_" + seen);
                }
                yield return 1;
            }
            yield return Quiet;
            Shot("raid_card");
            G.Set(Stat.Cash, 40000, "Test");
            Events.Pick("lawyer");
            Events.Continue();
            G.SkipNight();
            yield return Quiet;
            G.NextDay();
            for (float t = Time.unscaledTime + 3; Time.unscaledTime < t;) yield return 1;
            Shot("paper");
            // açılış öne geçti, baskının haberi ertesi sabahı bekler
            for (int i = 2; i < 5; i++)
            {
                PaperView.I.Close();
                while (Events.Card is { } card) { if (card.result == null) Events.Pick(card.choices.First(c => c.why == null).key); Events.Continue(); yield return 1; }
                G.SkipNight();
                yield return Quiet;
                G.NextDay();
                for (float t = Time.unscaledTime + 3; Time.unscaledTime < t;) yield return 1;
                Shot("paper_" + i);
            }
            KeepStory = KeepCard = false;
        }
    }
}
