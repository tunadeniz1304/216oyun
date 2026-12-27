using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Büyük kazancı salon da görsün (#509): dolu kumarhanede bir masada ve bir makinede gerçek büyük kazancın filmi, bir de 1. mekânın küçük masası.
    /// Resimler Builds/cheer_*.png.
    public static class CheerGallery
    {
        static Game G => Game.I;
        static World W => World.I;
        static HallCheer Cheer => G.Find<NightFloor>().Cheer;

        [MenuItem("Casino/Büyük Kazanç Galerisi")]
        public static void Run() => PlayGallery.Run("SEVİNÇ", Walk);
        static void Shot(string name) => PlayGallery.Shot("cheer_" + name);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear(); G.Find<CityNights>().Data.holiday = G.Night; yield return 20;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3);
            while (G.Clock < 24 && G.Phase == Phase.Night) yield return 1;

            // ne sıklıkta geliyor
            Hud.I.SetSpeed(1);
            (int wins, int noticed, float from) = (Cheer.Wins, Cheer.Noticed, G.Clock); int most = 0;
            while (G.Clock < from + 10 && G.Phase == Phase.Night) { most = Mathf.Max(most, WinSpark.Shown); yield return 1; }
            Debug.Log($"SEVİNÇ 10 saniyede {Cheer.Wins - wins} büyük kazanç, salon {Cheer.Noticed - noticed} kez baktı, aynı anda en çok {most} parıltı, {Crowd.I.Count(Role.Guest)} misafir");

            for (var e = Film("machine", p => p.data.type == "slot", false); e.MoveNext();) yield return e.Current;
            for (var e = Film("table", p => HouseEdge.NeedsDealer(p.data.type), true); e.MoveNext();) yield return e.Current;
            for (var e = Lights(); e.MoveNext();) yield return e.Current;
            G.SkipNight(); yield return 5;
            Check(!WinGlow.On, "gece bitti, altın ışık kaldı");
            Check(WinSpark.Shown == 0, "gece bitti, parıltı kaldı");
        }

        /// Uygun bir büyük kazancı bekler, o an durdurup kamerayı çevirir, sonra dört saniyesini çeker.
        static IEnumerator Film(string name, System.Func<PlacedItem, bool> fits, bool dealer)
        {
            Hud.I.SetSpeed(1);
            bool Good() => Cheer.Winner && Cheer.Winner.Using && fits(Cheer.Winner.seat.item) && Cheer.Watching.Count(a => a.role == Role.Guest) >= 2;
            int last = Cheer.Noticed; bool found = false; float until = G.Clock + 7;
            while (G.Phase == Phase.Night && G.Clock < until && !found)
            {
                yield return 1;
                if (Cheer.Noticed == last) continue;
                last = Cheer.Noticed; found = Good();
            }
            // beklenen gelmediyse F1'deki düğmenin yaptığı: uygun masadaki biri kazanmış gibi
            bool real = found;
            if (!found) foreach (var a in Crowd.I.all.Where(a => a.role == Role.Guest && a.Using && fits(a.seat.item) && !a.wantsOut).ToList())
                if (Cheer.React(a, a.seat.item, G.Clock + 100) && (found = Good())) break;
            Check(found, name + ": uygun büyük kazanç gelmedi"); if (!found) yield break;

            Hud.I.SetSpeed(0);
            var (winner, watching) = (Cheer.Winner, Cheer.Watching.ToList());
            var item = winner.seat.item;
            IsoCamera.I.target = new Vector3(winner.Pos2.x, 0, winner.Pos2.y); IsoCamera.I.size = 2.4f;
            yield return 50;
            Debug.Log($"SEVİNÇ {name}: {(real ? "gerçek" : "deneme")}, {item.data.type}, üst {item.built.height * item.data.scale:0.00} m, bakan {watching.Count}: " +
                string.Join(", ", watching.Select(a => $"{a.role} {(a.seat?.item == item ? "aynı masa" : a.StateName)} {(a.Pos2 - winner.Pos2).magnitude:0.0} m")));
            if (real) Check(!(item.Ball?.Spinning ?? false) && (item.Bets?.Toss == null || item.Bets.Toss.Landed), name + ": sonuç görünmeden sevindiler");
            Check(WinGlow.On && WinGlow.Table == item, name + ": altın ışık kazananın masasında değil");
            if (dealer) Check(watching.Any(a => a.role == Role.Dealer), name + ": krupiye bakmıyor");

            Hud.I.SetSpeed(1);
            float start = G.Clock, joy = 0, before = G.Clock, lit = 0; bool dark = false; int shot = 0; var looked = new HashSet<Agent>();
            while (G.Clock < start + 4 && G.Phase == Phase.Night)
            {
                if (shot < 10 && G.Clock >= start + shot * .3f) Shot($"{name}_{shot++}");
                yield return 1;
                if (winner && winner.body.act == Act.Cheer) joy += G.Clock - before;
                if (!dark && WinGlow.On && WinGlow.Table == item) lit = G.Clock - start; else dark = true; // sonraki kazancın ışığı sayılmaz
                before = G.Clock;
                foreach (var a in watching) if (a && Off(a, winner) < 35) looked.Add(a);
            }
            Check(lit is > .7f and < 1.4f, $"{name}: altın ışık {lit:0.0} saniye");
            Debug.Log($"SEVİNÇ {name}: ışık {lit:0.0} sn, sevinç {joy:0.0} sn, kazanana dönen {looked.Count}/{watching.Count}");
            Check(joy is > 1.8f and < 3.4f, $"{name}: sevinç {joy:0.0} saniye");
            Check(looked.Count(a => a.role == Role.Guest) >= 2, $"{name}: yalnız {looked.Count} kişi baktı");
            Check(watching.All(a => !a || !a.Glancing || a == winner || Cheer.Watching.Contains(a)), name + ": dört saniye sonra hâlâ bakıyorlar");
        }

        /// Her çeşit masada ve makinede ışığın en parlak anı, bir de yanıp sönme azaltılmışken (#819).
        static IEnumerator Lights()
        {
            Hud.I.SetSpeed(0);
            foreach (var (name, type, calm) in new[] { ("roulette", "roulette", false), ("roulette_calm", "roulette", true), ("blackjack", "blackjack", false), ("poker", "poker", false), ("hilo", "hilo", false), ("barbut", "barbut", false), ("fortune", "fortune", false), ("slot", "slot", false), ("rocket", "rocket", false) })
            {
                var item = W.items.Values.FirstOrDefault(p => p.data.type == type); if (!item) continue;
                var seats = item.seats.Where(s => s.spec.kind is SeatKind.Table or SeatKind.Slot).ToList();
                bool was = Settings.FewerFlashes; Settings.FewerFlashes = calm;
                WinSpark.HideAll(); IsoCamera.I.target = new Vector3(item.Footprint.c.x, 0, item.Footprint.c.y); IsoCamera.I.size = 3; yield return 40;
                Check(WinGlow.Show(seats[seats.Count / 2]), name + ": ışık yanmadı");
                Check(!WinGlow.Show(seats[0]), name + ": ikinci ışık birincinin üstüne bindi");
                WinGlow.Now.Step(WinGlow.Open + .05f); yield return 3;
                Shot("glow_" + name);
                Settings.FewerFlashes = was; WinSpark.HideAll();
            }
            Hud.I.SetSpeed(1);
        }

        /// Başın yönü kazanandan kaç derece sapıyor?
        static float Off(Agent a, Agent winner)
        {
            var f = a.transform.Find("Rig/Hips/Torso/Head").forward; var d = winner.transform.position - a.transform.position;
            return Vector2.Angle(new Vector2(f.x, f.z), new Vector2(d.x, d.z));
        }
    }
}
