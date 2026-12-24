using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kulüp ile kumarhanenin kimliği (#555): hazır düzenler gündüz ve dolu gecede, pist, DJ, localar, kasa bankosu, dinlenme köşesi ve kasa odası yakından.
    /// Sonunda dükkândan alınan eşyanın mekânın renginde geldiğine bakar. Resimler Builds/look_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class VenueLookGallery
    {
        [MenuItem("Casino/Mekân Kimliği Galerisi")]
        public static void Run() => PlayGallery.Run("KIMLIK", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static void Shot(string name) => PlayGallery.Shot("look_" + name);
        static Vector3 At(string type, int n = 0) => W.items.Values.Where(p => p.data.type == type).OrderBy(p => p.data.id).ElementAt(n).transform.position;

        static IEnumerator Walk()
        {
            for (int tier = 2; tier <= 3; tier++)
            {
                GameRunner.I.StartNew();
                yield return 5;
                G.Core.seed = 7;
                Check(G.Find<Moving>().Jump(tier) == null && G.Venue.tier == tier, tier + ". mekâna geçilemedi");
                IntroStage.I.End();
                G.Set(Stat.Cash, 90000, "Test");
                yield return 2;
                Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, tier + ". mekânda eşyaların hepsi sığmadı");
                foreach (var p in W.items.Values)
                {
                    Check(W.CanPlace(p.data, out var why), $"{tier}: {p.data.type} iç içe: {why}");
                    foreach (var s in p.seats) Check(Agent.Reachable(s), $"{tier}: {p.data.type} ({p.data.x}, {p.data.z}) koltuğuna ulaşılmıyor");
                }
                foreach (var z in W.data.rooms) Check(W.nav.IsFree(new Vector2(z.door, HallPlan.Of(z).yMax - .3f)), $"{tier}: {z.room} kapısı kapalı");
                G.Find<Events>().Data.waiting.Clear();
                Size(1600, 900);
                TycoonHud.I.CloseWindow();
                for (var e = Wait(6); e.MoveNext();) yield return e.Current; // personel yerine geçsin, kutlama kalksın
                string name = tier == 2 ? "club" : "casino";
                for (var e = Tour(tier, name + "_day"); e.MoveNext();) yield return e.Current;

                G.Set(Stat.Reputation, 85, "Test");
                G.Find<CityNights>().Data.holiday = G.Night; // bayram: salon dolsun
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                int rested = 0, danced = 0;
                var floor = W.items.Values.FirstOrDefault(p => p.data.type == "dancepad");
                while (G.Clock < 34 && G.Phase == Phase.Night)
                {
                    rested = Mathf.Max(rested, W.items.Values.Where(p => p.data.type is "loca" or "sofa" or "armchair").Sum(p => p.seats.Count(s => s.user)));
                    if (floor) danced = Mathf.Max(danced, Crowd.I.all.Count(a => a && Mathf.Abs(a.transform.position.x - floor.data.x) < floor.data.len / 2 && Mathf.Abs(a.transform.position.z - floor.data.z) < floor.data.wid / 2));
                    yield return 1;
                }
                Check(!floor || danced > 0, "pistin üstünden kimse geçmedi");
                for (var e = Tour(tier, name + "_night"); e.MoveNext();) yield return e.Current;
                var sim = G.Find<NightShift>().Sim;
                Check(sim.Plan.tables.Where(t => t.open).Count(t => t.hands == 0) <= 2, $"{tier}: oynanmayan masalar: " + string.Join(", ", sim.Plan.tables.Where(t => t.open && t.hands == 0).Select(t => t.type)));
                Debug.Log($"KIMLIK {tier}. mekân: {W.data.items.Count} eşya, {sim.Plan.tables.Where(t => t.open).Sum(t => t.seats)} oyun yeri, {sim.Inside.Count} müşteri içeride, aynı anda en çok {rested} dinlenen, pistte {danced}");
                G.SkipNight();
                yield return 10;
                G.NextDay();
                for (var e = Wait(1); e.MoveNext();) yield return e.Current;
                G.Find<Events>().Data.waiting.Clear();

                // dükkândan alınan yeni eşya
                foreach (var type in new[] { "sofa", "roulette" })
                {
                    BuildController.I.BeginPlace(Catalog.Get(type));
                    yield return 20;
                    var ghost = VenueColours.Dress(Catalog.Get(type).NewData());
                    Check(ghost.colA != Catalog.Get(type).a.def || ghost.colB != Catalog.Get(type).b.def, $"{tier}: {type} mekânın renginde gelmiyor");
                    Shot($"{name}_buy_{type}");
                    BuildController.I.Cancel();
                }
                GameRunner.I.ToMenu();
                yield return 5;
            }
        }

        static IEnumerator Tour(int tier, string name)
        {
            IsoCamera.I.Frame();
            for (var e = Wait(1.5f); e.MoveNext();) yield return e.Current;
            Shot(name);
            Root.style.display = DisplayStyle.None; // yakın çekimde yalnız salon görünsün
            for (var e = Near(name + "_hall", new Vector3(0, 0, -.5f), tier == 2 ? 6 : 7.4f); e.MoveNext();) yield return e.Current;
            if (tier == 2)
            {
                for (var e = Near(name + "_floor", At("dancepad") + new Vector3(0, .6f, 1.4f), 3.4f); e.MoveNext();) yield return e.Current;
                for (var e = Near(name + "_dj", At("dj") + new Vector3(0, .8f, -.3f), 2.3f); e.MoveNext();) yield return e.Current;
            }
            else
            {
                for (var e = Near(name + "_cashier", At("cashier") + new Vector3(.6f, .6f, .6f), 2.8f); e.MoveNext();) yield return e.Current;
                for (var e = Near(name + "_lounge", At("coffee"), 2.4f); e.MoveNext();) yield return e.Current;
            }
            for (var e = Near(name + "_vault", At("safe") + Vector3.up * .4f, 1.9f); e.MoveNext();) yield return e.Current;
            for (var e = Near(name + "_toilet", At("wc") + new Vector3(.6f, .4f, .4f), 2); e.MoveNext();) yield return e.Current;
            Root.style.display = DisplayStyle.Flex;
        }

        static IEnumerator Near(string name, Vector3 at, float size)
        {
            (IsoCamera.I.target, IsoCamera.I.size) = (at, size);
            for (var e = Wait(1.2f); e.MoveNext();) yield return e.Current;
            Shot(name);
        }
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }
    }
}
