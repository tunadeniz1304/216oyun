using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Üç mekânın barı ve arka odanın çay ocağı yakından (#429). Resimler Builds/bar_*.png. Speed: dolu kumarhanede kare süresi, barlar gizli ve görünür.
    public static class BarGallery
    {
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Bar ve Çay Ocağı Galerisi")]
        public static void Run() => PlayGallery.Run("BAR", Walk);
        static void Shot(string name) => PlayGallery.Shot("bar_" + name);
        static PlacedItem Item(string type) => W.items.Values.FirstOrDefault(i => i.data.type == type);

        static IEnumerator Close(string type, string name, float size, float up)
        {
            var it = Item(type);
            if (!it) { Problems.Add(name + ": " + type + " yok"); yield break; }
            var at = it.transform.position;
            // kamera yukarıdan eğik bakar: eşyanın ortası kadrajın ortasına gelsin
            IsoCamera.I.target = new Vector3(at.x, 0, at.z) + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * up; IsoCamera.I.size = size;
            for (float t = Time.unscaledTime + 1.6f; Time.unscaledTime < t;) yield return 1; // kamera yumuşak yaklaşır
            var shown = Root.style.display; Root.style.display = UnityEngine.UIElements.DisplayStyle.None; yield return 3; // yalnız salon
            Shot(name);
            Root.style.display = shown; yield return 2;
        }

        static IEnumerator Enter(int tier)
        {
            GameRunner.I.StartNew(); yield return 5;
            if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
            yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Set(Stat.Cash, 90000, "Test"); G.Find<Events>().Data.waiting.Clear();
            if (tier == 2) Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            else if (tier == 3) Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            else
            {
                G.Find<Renovation>().DoAll(); G.Find<Rooms>().OpenAll(); yield return 5;
                var r = Rooms.Area(RoomKind.Bar).Value;
                foreach (var (type, x, len) in new[] { ("bar", r.xMax - 1.55f, 2.8f), ("barshelf", r.xMax - .17f, 2.4f) })
                {
                    var d = Catalog.Get(type).NewData(); (d.x, d.z, d.rot, d.len) = (x, r.yMin + 1.7f, 90, len); W.ClampToRoom(d);
                    if (W.CanPlace(d, out var why)) W.Add(d); else Problems.Add($"{type} konamadı: {why}");
                }
            }
            BuildController.I.Select(null); yield return 30;
        }

        static IEnumerator Walk()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                for (var e = Enter(tier); e.MoveNext();) yield return e.Current;
                if (tier == 1)
                {
                    for (var e = Close("tea", "tea", 1.05f, .75f); e.MoveNext();) yield return e.Current;
                    IsoCamera.I.Turn(1);
                    for (var e = Close("tea", "tea_turn", 1.05f, .75f); e.MoveNext();) yield return e.Current;
                    IsoCamera.I.Turn(-1);
                }
                for (var e = Close("barshelf", "shelf_" + tier, 1.25f, 1.15f); e.MoveNext();) yield return e.Current;
                for (var e = Close("bar", "counter_" + tier, 1.7f, .7f); e.MoveNext();) yield return e.Current;
                int tris = Item("barshelf").GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3), tea = tier == 1 ? Item("tea").GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3) : 0;
                Debug.Log($"BAR {tier}. mekân: raf {tris} üçgen, çay ocağı {tea}");
                GameRunner.I.ToMenu(); yield return 5;
            }
        }

        // ---------- hız ----------
        public static void Speed() => PlayGallery.Run("BAR HIZ", Measure);

        static IEnumerator Measure()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            for (var e = Enter(3); e.MoveNext();) yield return e.Current;
            G.Core.seed = 429; G.Find<CityNights>().Data.holiday = G.Night; G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear();
            Size(1920, 1080);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 3; while (G.Clock < 34 && G.Phase == Phase.Night) yield return 1;
            Sim.Speed = 0; // salon donuk: bütün ölçümlerde aynı sahne
            var bars = new[] { Item("barshelf").gameObject, Item("bar").gameObject };
            for (int i = 0; i < 8; i++)
            {
                foreach (var b in bars) b.SetActive(i % 2 == 1);
                for (var e = ClubGallery.Sample($"{(i % 2 == 1 ? "barlı" : "barsız")} kumarhane, {Crowd.I.all.Count} insan"); e.MoveNext();) yield return e.Current;
            }
        }
    }
}
