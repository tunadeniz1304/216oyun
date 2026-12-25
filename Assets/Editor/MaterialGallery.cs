using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yan yana makineler ve malzemeler yakından (#605): kulüp ve kumarhanenin makine sıraları, dinlenme köşesi, bar, kasa, rulet ve lavabo.
    /// Resimler Builds/material_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class MaterialGallery
    {
        [MenuItem("Casino/Malzeme Galerisi")]
        public static void Run() => PlayGallery.Run("MALZEME", Walk);

        static Game G => Game.I;
        static World W => World.I;

        static IEnumerator Walk()
        {
            for (int tier = 2; tier <= 3; tier++)
            {
                GameRunner.I.StartNew();
                yield return 5;
                Check(G.Find<Moving>().Jump(tier) == null, tier + ". mekâna geçilemedi");
                yield return 2;
                IntroStage.I.End();
                G.Find<FirstNight>().Again(false);
                G.Set(Stat.Cash, 90000, "Test");
                Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, tier + ". mekânda eşyaların hepsi sığmadı");
                G.Find<Events>().Data.waiting.Clear();
                Size(1600, 900);
                BuildController.I.Select(null);
                yield return 30;
                string name = tier == 2 ? "club_" : "casino_";
                if (tier == 2) IsoCamera.I.Turn(1); // makineler sağ duvarda
                for (var e = Close(name + "machines", 2.6f, .9f, "rocket", "mines"); e.MoveNext();) yield return e.Current;
                if (tier == 2) { IsoCamera.I.Turn(-1); continue; }
                for (var e = Close(name + "poker", 2.4f, .9f, "videopoker"); e.MoveNext();) yield return e.Current;
                for (var e = Close(name + "lounge", 1.7f, .3f, "sofa", "armchair"); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Turn(2); // kanepenin yüzü
                for (var e = Close(name + "lounge_turn", 1.7f, .3f, "sofa", "armchair"); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Turn(-2);
                foreach (var (type, size, up) in new[] { ("barshelf", 1.25f, 1.15f), ("bar", 1.6f, .7f), ("safe", 1f, .6f), ("roulette", 1.5f, .4f) })
                    for (var e = Close(name + type, size, up, type); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Turn(1); // lavabonun yüzü
                for (var e = Close(name + "sink", .9f, .7f, "wc"); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Turn(-1);
            }
        }

        /// Verilen türlerin ortasına yaklaşır, arayüzü gizleyip çeker.
        static IEnumerator Close(string name, float size, float up, params string[] types)
        {
            var all = W.items.Values.Where(p => types.Contains(p.data.type) && (p.data.type != "wc" || p.data.variant == 0)).ToList(); // wc: kabin değil, lavabo
            if (all.Count == 0) { Problems.Add(name + ": eşya yok"); yield break; }
            var at = types.Length > 1 || types[0] == "videopoker" ? all.Aggregate(Vector3.zero, (sum, p) => sum + p.transform.position) / all.Count : all[0].transform.position;
            IsoCamera.I.target = new Vector3(at.x, 0, at.z) + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * up;
            IsoCamera.I.size = size;
            for (float t = Time.unscaledTime + 1.8f; Time.unscaledTime < t;) yield return 1; // kamera yumuşak yaklaşır
            var shown = Root.style.display;
            Root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            yield return 3;
            Shot("material_" + name);
            Root.style.display = shown;
            yield return 2;
        }
    }
}
