using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Poker masası ve Çarkıfelek canlı oyunda gerçekten oynuyor mu (#651)? Birer elin filmi, ayrıca gece boyu ölçüm:
    /// masada oturan varken kaç el geldi, kaçı masada göründü, çark kaç derece döndü, ışık yandı mı. Resimler Builds/live_*.png.
    public static partial class TableBetsGallery
    {
        [MenuItem("Casino/Poker ve Çark Filmi")] public static void Live() => PlayGallery.Run("CANLI", LiveFilm);

        /// Karelerin anı, elin başından (saniye).
        static readonly (string type, float[] at)[] liveFilms =
        {
            ("fortune", new[] { .1f, .6f, .8f, 1f, 1.3f, 1.7f, 2.2f, 2.7f, 3.6f }),
            ("poker", new[] { .15f, .45f, .7f, .85f, 1.2f, 1.5f, 1.85f, 2.4f, 3.05f }),
        };

        /// Bir masanın gece boyu ölçümü.
        class Watch { public float sits, turned, last = -1, idle, longest; public int hands, near, seen, lit; public bool was, glow; }

        static bool Sits(PlacedItem p) => p.seats.Any(s => !s.IsStaff && s.user && s.user.Seated);

        static IEnumerator LiveFilm()
        {
            for (var e = Enter(); e.MoveNext();) yield return e.Current;
            Size(960, 540); Root.style.display = UnityEngine.UIElements.DisplayStyle.None; G.Find<CityNights>().Data.holiday = G.Night; // bayram: masalar dolsun
            G.Core.seed = 651; Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            var items = World.I.items.Values.Where(p => p.data.type is "poker" or "fortune").ToList();
            var watch = items.ToDictionary(p => p, _ => new Watch());
            G.Find<NightShift>().Sim.Played += (_, table, _) => { foreach (var p in items) if (p.data.id == table.id) { watch[p].hands++; if (Sits(p)) watch[p].near++; } };
            float clock = G.Clock;
            void Look()
            {
                float dt = G.Clock - clock; clock = G.Clock;
                foreach (var p in items)
                {
                    var w = watch[p]; bool any = Sits(p); if (any) w.sits += dt;
                    bool moves = p.Bets != null && Enumerable.Range(0, p.Bets.Count).Any(p.Bets.InHand); if (moves && !w.was) w.seen++; w.was = moves;
                    w.idle = any && !moves ? w.idle + dt : 0; w.longest = Mathf.Max(w.longest, w.idle);
                    if (p.transform.Find("Model/" + FortuneWheel.Part) is not { } wheel) continue;
                    Check(p.transform.Find("Model/fortune").localRotation == Quaternion.identity, "çarkın masası döndü"); float z = wheel.localEulerAngles.z; if (w.last >= 0) w.turned += Mathf.Abs(Mathf.DeltaAngle(w.last, z)); w.last = z;
                    bool lit = p.Bets?.Wheel is { Lit: true }; if (lit && !w.glow) w.lit++; w.glow = lit;
                }
            }
            void Wait(ref float left) { Look(); left -= Time.unscaledDeltaTime; }
            foreach (var (type, at) in liveFilms)
            {
                var item = items.Where(p => p.data.type == type).OrderByDescending(p => p.seats.Count).First(); var b = item.Bets; Check(b != null, type + " masası cansız"); if (b == null) continue;
                bool Playing() => b.Poker != null ? b.Poker.Playing : b.Wheel.Playing; int Players() => Enumerable.Range(0, b.Count).Count(b.InHand); bool Winner() => type != "poker" || Enumerable.Range(0, b.Count).Any(i => b.InHand(i) && b.Won(i));
                Sim.Speed = 2; while (G.Phase == Phase.Night && Players() < (type == "poker" ? 2 : 1)) { Look(); yield return 1; }
                Sim.Speed = 1; Near(item, type == "poker" ? 1.05f : 1.3f); IsoCamera.I.target += Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * (type == "poker" ? .8f : 1.35f);
                for (float left = 1.5f; left > 0;) { Wait(ref left); yield return 1; }
                // yeni bir el; pokerde kazananı olsun: eller açılır
                float limit = G.Clock + 30; bool was = true; while (G.Phase == Phase.Night && G.Clock < limit) { bool now = Playing(); if (now && !was && Players() >= (type == "poker" ? 2 : 1) && Winner()) break; was = now; Look(); yield return 1; }
                Check(Playing() && Winner(), type + ": yeni el başlamadı"); float start = G.Clock; var play = Enumerable.Range(0, b.Count).Where(b.InHand).ToList(); var won = play.Where(b.Won).ToList();
                var angles = new List<string>(); var wheel = item.transform.Find("Model/" + FortuneWheel.Part);
                for (int i = 0; i < at.Length; i++) { while (G.Clock < start + at[i]) { Look(); yield return 1; } if (wheel) angles.Add($"{wheel.localEulerAngles.z:0}"); PlayGallery.Shot($"live_{type}_{i:00}"); }
                Debug.Log($"CANLI FILM {type}: {play.Count} oyuncu, {won.Count} kazanan{(wheel ? ", çarkın açıları " + string.Join(" ", angles) + $", gelen {b.Wheel.Value}" : "")}");
            }
            Near(items.First(p => p.data.type == "poker"), 4.5f); for (float left = 1.5f; left > 0;) { Wait(ref left); yield return 1; } PlayGallery.Shot("live_far");
            Sim.Speed = 2; while (G.Phase == Phase.Night) { Look(); yield return 1; }
            foreach (var p in items)
            {
                var w = watch[p]; Debug.Log($"CANLI {p.data.type} {p.data.id}: oturulan {w.sits:0} sn, el {w.hands} ({w.near} oturan varken), görünen el {w.seen}, elsiz en uzun {w.longest:0.0} sn, dönüş {w.turned:0} derece, ışık {w.lit}, masa {(p.Bets == null ? "cansız" : "canlı")}");
                Check(p.Bets != null, p.data.type + " masası cansız"); if (w.near < 5) continue; Check(w.seen > 1 && w.longest < 4, $"{p.data.type}: {w.seen} el göründü, {w.longest:0.0} sn elsiz");
                if (p.data.type == "fortune") Check(w.lit > 0 && w.turned > w.seen * 900, $"çark {w.turned:0} derece döndü, ışık {w.lit} kez yandı");
            }
        }
    }
}
