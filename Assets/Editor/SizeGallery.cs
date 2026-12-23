using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Sabit boylu eşyaların panelini, eğimi, eski kaydın dönüşümünü ve Serbest Mod'un boy ayarlarını oyunun içinde gezer (#411); resimleri Builds/size_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class SizeGallery
    {
        [MenuItem("Casino/Sabit Boy Galerisi")]
        public static void Run() => PlayGallery.Run("BOY", Walk);

        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static ItemData Item(string type) => W.data.items.First(i => i.type == type);
        static void Select(string type) { BuildController.I.Select(null); BuildController.I.Select(W.items[Item(type).id]); }
        static int Steppers => Root.Q(className: "side").Query(className: "stepper").ToList().Count;

        static void Add(string type)
        {
            var d = Catalog.Get(type).NewData();
            Check(ItemShop.FindSpot(W, d), type + " için yer yok");
            W.Add(d);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<FirstNight>().Again(false);
            G.OpenMap();
            yield return 5;
            G.Set(Stat.Cash, 60000, "Test");
            G.MoveIn(VenueDefs.Of(2).Make(), 6000);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            foreach (var t in new[] { "roulette", "chandelier", "mirror", "neon", "sofa" }) Add(t);
            yield return Quiet;

            // ---------- panel: ayar yok, düğmeler açıkta ----------
            foreach (var (w, h) in new[] { (1280, 720), (1600, 900), (1920, 1080) })
            {
                Size(w, h);
                yield return Quiet;
                foreach (var type in new[] { "roulette", "chandelier", "mirror", "neon" })
                {
                    Select(type);
                    yield return Quiet;
                    Shot($"size_{w}_{type}");
                    Check(Steppers == (Catalog.Get(type).wall ? 1 : 0), $"{type}: {Steppers} ayar var"); // duvardakinde yalnız yerden yükseklik
                    var side = Root.Q(className: "side").worldBound;
                    Check(side.height > 100, $"{w} {type}: panel görünmüyor");
                    foreach (var b in Root.Q(className: "br").Query(className: "btn").ToList())
                    {
                        Check(!side.Overlaps(b.worldBound), $"{w} {type}: panel düğmeyi örtüyor");
                        var hit = Root.panel.Pick(b.worldBound.center);
                        Check(hit != null && (hit == b || b.Contains(hit)), $"{w} {type}: düğmeye basılamıyor");
                    }
                }
            }
            Size(1280, 720);
            foreach (var r in ItemStats.All.Where(r => r.key is "roulette" or "chandelier" or "mirror")) Check(Economy.Price(Item(r.key)) == r.price, r.key + " fiyatı tablodaki değil");

            // ---------- eğim ----------
            Select("mirror"); // köşede, neonun yanında: yer olmadığı için dönmemeli
            BuildController.I.Rotate(1);
            Check(Item("mirror").rot == 0, "sığmayan ayna döndü");
            var middle = Item("mirror").Clone();
            middle.u = 0;
            Check(W.CanPlace(middle, out var why), "ayna ortaya sığmadı: " + why);
            W.Replace(middle);
            yield return 5;
            foreach (var (type, most) in new[] { ("mirror", 15f), ("neon", 0f) })
            {
                Select(type);
                for (int i = 0; i < 12; i++) BuildController.I.Rotate(1);
                yield return 5;
                Check(Mathf.Abs(Mathf.DeltaAngle(Item(type).rot, most)) < .1f, $"{type} eğimi {Item(type).rot}");
            }

            // ---------- eski kayıt ----------
            foreach (var type in new[] { "roulette", "sofa" }) { var n = Item(type).Clone(); n.scale = .7f; n.len = Catalog.Get(type).len.min; W.Replace(n, false); }
            yield return Quiet;
            int count = W.data.items.Count;
            GameRunner.I.ToMenu();
            yield return Quiet;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G != null && W.data == G.Venue.hall, "kayıt açılmadı");
            Check(W.data.items.Count == count, $"eşya eksildi: {count} → {W.data.items.Count}");
            foreach (var type in new[] { "roulette", "sofa" }) Check(Item(type).scale == 1 && Item(type).len == Catalog.Get(type).len.def, type + " ilk boyuna dönmedi");
            Shot("size_loaded");

            // ---------- Serbest Mod ----------
            GameRunner.I.ToMenu();
            yield return Quiet;
            GameRunner.I.OpenFree();
            yield return Quiet;
            BuildController.I.Select(W.items.Values.First(p => p.data.type == "roulette"));
            yield return Quiet;
            Shot("size_free");
            Check(Steppers == 4, $"Serbest Mod'da {Steppers} ayar var, 4 olmalı");
        }
    }
}
