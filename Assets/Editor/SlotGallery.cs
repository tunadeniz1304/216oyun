using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dönen slot makaraları (#442): oynanan ve boş makine yan yana, bir elin sekiz karesi, kazanan ekranlar, gece boyu "boş makine durur" kontrolü.
    /// Resimler Builds/slot_*.png.
    public static partial class SlotGallery
    {
        [MenuItem("Casino/Slot Galerisi")]
        public static void Run() => PlayGallery.Run("SLOT", Walk);
        static void Shot(string name) => PlayGallery.Shot("slot_" + name);
        static bool Sits(PlacedItem p, int i) => p.seats[i].user && p.seats[i].user.Seated;
        static void Near(PlacedItem p, int machine, float size) { var at = p.transform.TransformPoint(p.seats[machine].spec.pos + new Vector3(0, 0, .6f)); IsoCamera.I.target = new Vector3(at.x, 1.35f, at.z); IsoCamera.I.size = size; }
        static IEnumerator Rest(float seconds) { for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return 1; }

        static IEnumerator Walk()
        {
            for (var e = Enter(3, 5); e.MoveNext();) yield return e.Current;
            var rows = W.items.Values.Where(p => p.data.type == "slot").ToList();
            Check(rows.Count == 3 && rows.All(p => p.Screens.Count == 5 && p.seats.Count == 5), "her makinenin ekranı yok");
            Near(rows[0], 2, 1.4f); yield return Rest(1.5f); Shot("idle");
            foreach (var p in rows) foreach (var s in p.Screens) s.Play(Machines.Sample(p.data, true, new System.Random(p.data.id + p.Screens.IndexOf(s))));
            Hud.I.SetSpeed(1); while (rows.Any(p => p.Screens.Any(s => s.Round != null))) yield return 1; Shot("wins");

            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 10;
            PlacedItem row = null; int at = 0, played = 0, alone = 0; float left = 0;
            // oynanan bir makine, yanında boşu
            while (G.Phase == Phase.Night && !row)
            {
                foreach (var p in rows) for (int i = 0; i < 4 && !row; i++) if (Sits(p, i) && !Sits(p, i + 1) && p.Screens[i].Round != null) { row = p; at = i; }
                yield return 1;
            }
            Check(row, "oynayan olmadı"); if (!row) yield break;
            Near(row, at + 1, 1); yield return Rest(1.5f);
            var one = row.Screens[at]; var was = one.Round; float limit = G.Clock + 12;
            while ((one.Round == null || one.Round == was) && G.Clock < limit) yield return 1;
            Check(one.Round != null && one.Round != was, "yeni el dönmedi");
            float from = G.Clock;
            for (int i = 0; i < 8; i++) { while (G.Clock < from + i * .19f) yield return 1; Shot($"spin_{i}"); }
            IsoCamera.I.Frame(); Hud.I.SetSpeed(3);

            // oturan yokken yeni el başlamaz; kalkanın son eli bitebilir
            var last = rows.SelectMany(p => p.Screens).ToDictionary(s => s, s => s.Round);
            var sat = rows.SelectMany(p => p.Screens).ToDictionary(s => s, _ => -9f);
            while (G.Phase == Phase.Night)
            {
                left = G.Clock;
                foreach (var p in rows)
                    for (int i = 0; i < 5; i++)
                    {
                        var s = p.Screens[i]; if (Sits(p, i)) sat[s] = left;
                        if (s.Round == last[s]) continue;
                        last[s] = s.Round; if (s.Round == null) continue;
                        played++; if (left - sat[s] > 3) alone++;
                    }
                yield return 1;
            }
            Debug.Log($"SLOT ekranda {played} el");
            Check(played > 50 && alone == 0, $"ekranda {played} el, boş makinede {alone}");
            yield return Rest(1);
        }
    }
}
