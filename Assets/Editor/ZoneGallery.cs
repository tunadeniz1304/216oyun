using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Eşyanın yeri (#447): klima, kanepe ve kameranın alanı zeminde, müzik kutusu kasa odasına girince düşen Appeal, klimanın yanındaki masanın keyfi.
    /// Resimler Builds/zone_*.png.
    public static class ZoneGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static ZoneView View => Object.FindAnyObjectByType<ZoneView>();

        [MenuItem("Casino/Eşyanın Yeri Galerisi")]
        public static void Run() => PlayGallery.Run("YER", Walk);
        static void Shot(string name) => PlayGallery.Shot("zone_" + name);
        static string Panel => string.Join(" | ", Root.Query<Label>(className: "vs-cost").ToList().Concat(Root.Query<Label>(className: "vs-adds").ToList()).Select(ItemCard.Full));

        static ItemData Put(string type, float x, float z, int host = 0, float u = 0)
        {
            var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z);
            if (Catalog.Get(type).wall) (d.host, d.u, d.h) = (host, u, Catalog.Get(type).hDef);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} konamadı: {why}"); return null; }
            W.Add(d); return W.data.items[^1];
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Set(Stat.Cash, 60000, "Test"); yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı"); G.Set(Stat.Reputation, 80, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return Quiet;

            // ---------- üç eşyanın alanı ----------
            foreach (var (type, x, z, host, u) in new[] { ("aircon", 0f, 0f, -1, -5.3f), ("camera", 0f, 0f, -2, 2f), ("sofa", -3.3f, .7f, 0, 0f) })
            {
                var d = Put(type, x, z, host, u); if (d == null) continue;
                BuildController.I.Select(W.items[d.id]); yield return Quiet;
                Check(View && View.Shown?.id == d.id && View.Marked > 0, $"{type}: alanı görünmüyor ({View?.Marked} masa)");
                Check(View.Marked == Zones.Reached(W.data, d).Count, $"{type}: çerçeveler tutmuyor");
                Check(Panel.Contains(type == "camera" ? "Watches" : "close to it are happier"), $"{type}: panelde yazmıyor: {Panel}");
                foreach (var l in Root.Query<Label>(className: "vs-adds").ToList()) if (l.worldBound.xMax > l.parent.worldBound.xMax + 1) Problems.Add($"{type}: panelde yazı taşıyor: {l.text}");
                Shot(type);
                // kamera R ile döner: koni, çerçeveler ve model birlikte (#780)
                for (int turn = 0; type == "camera" && turn < 3; turn++)
                {
                    var before = Zones.Look(W.data, W.data.items.Find(i => i.id == d.id));
                    BuildController.I.Rotate(1); yield return Quiet;
                    var now = W.data.items.Find(i => i.id == d.id);
                    Check(View.Shown?.id == d.id && Vector2.Angle(before, Zones.Look(W.data, now)) > 30, "kamera: R ile koni dönmedi");
                    Check(View.Marked == Zones.Reached(W.data, now).Count, "kamera: dönünce çerçeveler tutmuyor");
                    Shot("camera_" + new[] { "straight", "left", "right" }[now.variant]);
                }
                BuildController.I.Select(null); yield return 5;
                Check(View.Shown == null && View.Marked == 0, $"{type}: seçim kalkınca alan kaldı");
            }

            // ---------- koyarken ----------
            BuildController.I.BeginPlace(Catalog.Get("sofa")); yield return 2;
            BuildController.I.enabled = false; // fare yok: yerini burası verir
            var ghost = BuildController.I.ghost; var g = ghost.data.Clone(); (g.x, g.z) = (2.6f, .7f); var (pos, rot) = W.Pose(g); ghost.Set(g, pos, rot, false); yield return 10;
            Check(View.Shown == ghost.data && View.Marked > 0, "koyarken alan görünmüyor"); Shot("placing");
            BuildController.I.enabled = true; BuildController.I.Cancel(); yield return 5; Check(View.Shown == null, "vazgeçince alan kaldı");

            BuildController.I.BeginPlace(Catalog.Get("camera")); yield return 2;
            BuildController.I.enabled = false;
            ghost = BuildController.I.ghost; g = ghost.data.Clone(); (g.host, g.u, g.h, g.variant) = (-1, -1f, Catalog.Get("camera").hDef, 1); (pos, rot) = W.Pose(g); ghost.Set(g, pos, rot, false); yield return 10;
            Check(View.Shown == ghost.data, "kamerayı koyarken koni görünmüyor"); Shot("placing_camera");
            BuildController.I.enabled = true; BuildController.I.Cancel(); yield return 5;

            // ---------- müzik kutusu kasa odasında ----------
            float appeal = G.Value(Mod.Appeal), comfort = G.Value(Mod.Comfort); var box = Put("jukebox", 2.4f, -1.9f);
            if (box != null)
            {
                Check(Mathf.Approximately(G.Value(Mod.Appeal), appeal + 3), $"salondaki kutu Appeal vermedi: {appeal} → {G.Value(Mod.Appeal)}");
                var vault = Rooms.Area(RoomKind.Vault).Value; var moved = box.Clone(); (moved.x, moved.z, moved.rot) = (vault.xMin + 1.1f, vault.yMin + 2, 90); // sayım masasıyla kiralık kasaların arası
                Check(W.CanPlace(moved, out var why), "kasa odasına konamadı: " + why); W.Replace(moved); yield return 5;
                Check(Mathf.Approximately(G.Value(Mod.Appeal), appeal) && Mathf.Approximately(G.Value(Mod.Comfort), comfort), $"kasa odasındaki kutu hâlâ sayılıyor: {G.Value(Mod.Appeal)}, {G.Value(Mod.Comfort)}");
                BuildController.I.Select(W.items[box.id]); yield return Quiet; Check(Panel.Contains("never come in"), "panelde nedeni yazmıyor: " + Panel); Shot("vault"); BuildController.I.Select(null);
            }

            // ---------- gerçek gecede klimanın yanı ----------
            var plan = G.Find<NightShift>().Plan(); var near = plan.tables.Where(t => t.near > 0).Select(t => t.id).ToHashSet();
            Check(near.Count > 0 && near.Count < plan.tables.Count, $"yakın masa {near.Count}/{plan.tables.Count}");
            float close = 0, away = 0; int a = 0, b = 0;
            for (int night = 0; night < 4; night++)
            {
                for (G.Find<Events>().Step(); G.Find<Events>().Card != null; G.Find<Events>().Step()) { var c = G.Find<Events>().Card; if (c.result == null && c.choices.LastOrDefault(x => x.why == null) is { } o) G.Find<Events>().Pick(o.key); G.Find<Events>().Continue(); }
                var last = new System.Collections.Generic.Dictionary<Guest, int>();
                // atlanan gecenin hesabı da aynıdır; kapılar açılınca bağlanıp her elin masasını yazar
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); G.Find<NightShift>().Sim.Played += (x, t, _) => last[x] = t.id; G.SkipNight();
                for (int i = 0; i < 300 && G.Phase != Phase.Report; i++) yield return 1;
                foreach (var (x, id) in last) if (x.hands > 3 && x.why != Leave.NotPaid) { if (near.Contains(id)) { close += x.mood; a++; } else { away += x.mood; b++; } }
                G.NextDay(); yield return 5;
            }
            Debug.Log($"YER keyif: yakında {close / Mathf.Max(1, a):0.0} ({a} müşteri), uzakta {away / Mathf.Max(1, b):0.0} ({b})");
            Check(a > 10 && b > 10 && close / a > away / b, $"klimanın yanında keyif yüksek değil: {close / Mathf.Max(1, a):0.0}, {away / Mathf.Max(1, b):0.0}");
        }
    }
}
