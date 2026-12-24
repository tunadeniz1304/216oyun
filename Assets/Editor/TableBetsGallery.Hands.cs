using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Masadaki eller (#557): gerçek gecede dört oyunun birer eli kare kare. Her karede krupiyenin ve oyuncuların avucu, masanın söylediği yerde mi?
    /// Sonuç da denetlenir: ruletin rengi, blackjack'in toplamı. Resimler Builds/hands_*.png.
    public static partial class TableBetsGallery
    {
        /// Karelerin anı, elin başından (saniye).
        static readonly (string type, float[] at)[] films =
        {
            ("blackjack", new[] { .1f, .4f, .6f, .8f, 1.1f, 1.45f, 1.8f, 2.2f, 2.8f }),
            ("roulette", new[] { .1f, .24f, .34f, .5f, 1f, 2f, 2.9f, 3.15f, 3.75f }),
            ("hilo", new[] { .1f, .25f, .4f, .6f, .8f, 1.1f, 1.5f, 2f, 2.6f }),
            ("barbut", new[] { .1f, .25f, .4f, .5f, .6f, .75f, 1.5f, 2f, 2.6f }),
        };

        [MenuItem("Casino/Masadaki Eller Filmi")] public static void Hands() => PlayGallery.Run("ELLER", HandFilm);

        static IEnumerator HandFilm()
        {
            for (var e = Enter(); e.MoveNext();) yield return e.Current;
            Size(960, 540); Root.style.display = UnityEngine.UIElements.DisplayStyle.None; G.Find<CityNights>().Data.holiday = G.Night; // bayram: masalar dolsun
            G.Core.seed = 557; Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            foreach (var (type, at) in films)
            {
                var tables = World.I.items.Values.Where(p => p.data.type == type && p.data.rot == 0).ToList(); PlacedItem item = null;
                int Players(PlacedItem p) => Enumerable.Range(0, p.Bets.Count).Count(p.Bets.InHand);
                bool Starts(PlacedItem p) => Players(p) >= 2 && (p.Ball != null ? p.Ball.Time < .1f : p.Bets.Deal != null ? p.Bets.Deal.Playing && !p.Bets.Deal.Landed && p.Bets.Deal.Time < .1f : p.Bets.Toss.Playing && p.Bets.Toss.Time < .1f);
                Sim.Speed = 2; while (G.Phase == Phase.Night && !(item = tables.Where(p => Players(p) >= 2).OrderByDescending(Players).FirstOrDefault())) yield return 1; // en kalabalığı: biri kalkarsa da el sürsün
                if (!item) { Check(false, type + ": iki oyunculu masa olmadı"); yield break; }
                // krupiyenin karşısından, yandan: iki tarafın kolu da görünsün
                Sim.Speed = 1; Near(item, 1.15f); IsoCamera.I.target += new Vector3(.2f, 0, .1f);
                for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return 1;
                float limit = G.Clock + 20; while (G.Phase == Phase.Night && !Starts(item) && G.Clock < limit) yield return 1;
                Check(Starts(item), type + ": yeni el başlamadı"); if (!Starts(item)) continue;
                var play = Enumerable.Range(0, item.Bets.Count).Where(item.Bets.InHand).ToList(); var won = play.ToDictionary(i => i, item.Bets.Won); float start = G.Clock, worst = 0; int frames = 0, far = 0;
                for (int i = 0; i < at.Length; i++)
                {
                    while (G.Clock < start + at[i])
                    {
                        yield return 1;
                        foreach (var s in item.seats) if (s.user && s.user.Using && s.user.TryGetComponent(out HandReach h) && h.enabled && s.user.body.Doing == Gesture.None) { float off = (h.Palm - h.Point).magnitude; frames++; if (off > .2f) far++; worst = Mathf.Max(worst, off); }
                    }
                    PlayGallery.Shot($"hands_{type}_{i}");
                    if (item.Bets.Deal is { Landed: true, Playing: true } d) foreach (int p in play) Check(!won[p] || d.Sum(p) > d.DealerSum, $"blackjack: kazanan {d.Sum(p)}, krupiye {d.DealerSum}");
                }
                Debug.Log($"ELLER {type}: {play.Count} oyuncu, {won.Values.Count(x => x)} kazanan, avuç en çok {worst:0.00} m uzakta, {far}/{frames} karede 20 cm'den uzak");
                Check(frames > 0 && far < frames * .15f, type + ": eller yerinde değil");
            }
            Near(World.I.items.Values.First(p => p.data.type == "roulette"), 4.5f); for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return 1;
            PlayGallery.Shot("hands_far");
        }
    }
}
