using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Masadaki fiş ve kartlar (#441): blackjack ve rulette bir elin sekiz karesi, krupiyesiz boş masalar, gece boyu "boş sandalyenin önü boş" kontrolü.
    /// Resimler Builds/bets_*.png.
    public static partial class TableBetsGallery
    {
        [MenuItem("Casino/Masa Fişleri Galerisi")]
        public static void Run() => PlayGallery.Run("MASA", Walk);
        static void Shot(string name) => PlayGallery.Shot("bets_" + name);

        static readonly Dictionary<(int, int), int> wrong = new();
        static int worst, seen;
        /// Fişler ile oturanlar uyuşmuyorsa sayar. Bir iki kare gecikme olağan: oturan ve masa ayrı ayrı işler.
        static void Look()
        {
            foreach (var p in World.I.items.Values)
                if (p.Bets != null)
                    for (int i = 0; i < p.Bets.Count; i++)
                    {
                        bool sits = p.seats[i].user && p.seats[i].user.Seated; if (sits) seen++;
                        int n = p.Bets.Shown(i) == sits ? 0 : wrong.GetValueOrDefault((p.data.id, i)) + 1;
                        wrong[(p.data.id, i)] = n; worst = Mathf.Max(worst, n);
                    }
        }
        static void Near(PlacedItem p, float size) { IsoCamera.I.target = new Vector3(p.transform.position.x, 0, p.transform.position.z); IsoCamera.I.size = size; }

        static IEnumerator Walk()
        {
            for (var e = Enter(); e.MoveNext();) yield return e.Current;
            var staff = G.Find<Staff>();
            var tables = World.I.items.Values.Where(p => p.Bets != null && !VipRoom.Holds(p.data)).ToList(); // VIP masasına sıradan müşteri oturmaz, kapısı da görüntüyü kapatır
            Check(tables.Any(p => p.data.type == "blackjack") && tables.Any(p => p.data.type == "roulette"), "masa eksik");
            Check(tables.All(p => Enumerable.Range(0, p.Bets.Count).All(i => !p.Bets.Shown(i))), "gündüz masada fiş var");
            var empty = tables.Where(p => p.data.type == "blackjack").Last();
            staff.Assign(staff.DealerOf(empty.data.id), 0); yield return 5; // krupiyesiz masaya kimse oturmaz
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 10;
            foreach (var type in new[] { "blackjack", "roulette" })
            {
                Hud.I.SetSpeed(3);
                PlacedItem busy = null;
                while (G.Phase == Phase.Night && busy == null)
                {
                    Look();
                    // en az iki oturan, en az bir boş sandalye: ikisi yan yana görünsün. Yan duran masa VIP kapısının arkasındadır
                    busy = tables.Find(p => p != empty && p.data.type == type && p.data.rot == empty.data.rot && Enumerable.Range(0, p.Bets.Count).Count(p.Bets.Shown) is var n && n >= 2 && n < p.Bets.Count);
                    yield return 1;
                }
                Check(busy, type + " masasına oturan olmadı"); if (!busy) yield break;
                Hud.I.SetSpeed(1); Near(busy, 1.7f); if (type == "blackjack") IsoCamera.I.Turn(2); // krupiyenin arkasından: oturanların başı fişleri örtmesin
                for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) { Look(); yield return 1; }
                bool Any() => Enumerable.Range(0, busy.Bets.Count).Any(busy.Bets.Moving);
                float limit = G.Clock + 15;
                while ((Any() || Enumerable.Range(0, busy.Bets.Count).Count(busy.Bets.Shown) < 2) && G.Clock < limit) { Look(); yield return 1; }
                Shot(type + "_before");
                while (!Any() && G.Clock < limit) { Look(); yield return 1; }
                Check(Any(), type + ": el oynanınca kımıldamadı");
                float at = G.Clock;
                for (int i = 0; i < 8; i++) { while (G.Clock < at + i * .14f) { Look(); yield return 1; } Shot($"{type}_{i}"); }
                if (type == "blackjack") IsoCamera.I.Turn(-2);
            }
            Near(empty, 2);
            for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) { Look(); yield return 1; }
            Check(Enumerable.Range(0, empty.Bets.Count).All(i => !empty.Bets.Shown(i)), "boş masada fiş var"); Shot("empty");
            Hud.I.SetSpeed(3); IsoCamera.I.Frame();
            while (G.Phase == Phase.Night) { Look(); yield return 1; }
            Check(seen > 0 && worst <= 3, $"oturan {seen}, fişler {worst} kare yanlış");
            for (float end = Time.realtimeSinceStartup + 1; Time.realtimeSinceStartup < end;) yield return 1;
        }
    }
}
