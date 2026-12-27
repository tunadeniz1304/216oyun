using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Müşterinin ve balinanın huyları (#834): bilgi kartı, çay, kapıya bakış, homurdanma, köşe. Resimleri Builds/traits_*.png.
    public static class GuestTraitsGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static NightSim Night => G.Find<NightShift>().Sim;
        static NightFloor Floor => G.Find<NightFloor>();
        static Whales Whales => G.Find<Whales>();
        static void Shot(string name) => PlayGallery.Shot("traits_" + name);

        [MenuItem("Casino/Müşteri Huyları Galerisi")]
        public static void Run() => PlayGallery.Run("HUY", Walk);

        static bool Plays(Guest g) => g.why == Leave.None && Floor.BodyOf(g) is { Using: true } b && b.seat.spec.kind is SeatKind.Table or SeatKind.Slot;
        static Guest Find(Habit h) => Night.Inside.Where(g => g.nature?.habit == h && Plays(g) && g.table is { seats: > 2 }).OrderByDescending(Facing).FirstOrDefault();
        /// Yüzü kameraya dönük, daha kalacak bir oyuncu. Resimde seçilsin diye alışkanlığı ona verilir; köşe kendi müşterisinde aranır.
        static Guest Give(Habit h) { var g = Night.Inside.Where(x => x.nature is { habit: not Habit.None } && !shown.Contains(x) && Plays(x) && x.hands is > 0 and < 5 && Facing(x) > .2f).OrderByDescending(Facing).FirstOrDefault(); if (g != null) { g.nature.habit = h; shown.Add(g); } return g; }
        static readonly System.Collections.Generic.HashSet<Guest> shown = new();
        /// Yüzü kameraya ne kadar dönük?
        static float Facing(Guest g) => -Vector3.Dot(Floor.BodyOf(g).transform.forward, Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized);
        static void LookAt(Guest g) { var cam = Camera.main.GetComponent<IsoCamera>(); var p = Floor.BodyOf(g).transform.position; cam.target = new Vector3(p.x, .5f, p.z); cam.size = 2.2f; }
        static bool Shown(string text) => Root.Query<Label>().ToList().Any(l => l.text == text && l.resolvedStyle.display == DisplayStyle.Flex);

        static IEnumerator Walk()
        {
            shown.Clear(); GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); IntroStage.I.End();
            G.Set(Stat.Cash, 300000, "Test"); yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Trust, 60, "Test"); yield return Quiet;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());

            // balina önce: gece yarısından sonra "erken kalkan" huyu verilse hemen giderdi
            var whale = Whales.Here ?? Whales.Enter();
            Check(whale != null && whale.nature.quirk != Quirk.None, "balina huysuz geldi");
            if (whale == null) yield break;
            for (int n = 0; n < 4 && !Plays(whale); n++)
            {
                for (int i = 0; i < 3000 && !Plays(whale) && whale.why == Leave.None; i++) yield return 1;
                if (whale.why == Leave.None) break;
                Debug.Log($"HUY balina oturmadan gitti: {whale.why}, {whale.hands} el, cebi {whale.wallet}/{whale.budget}, huyu {whale.nature.quirk}, saat {G.ClockText}");
                if (Whales.Enter() is { } next) whale = next;
            }
            Check(Plays(whale), "balina oturmadı");
            if (!Plays(whale)) yield break;
            LookAt(whale);
            foreach (var q in new[] { Quirk.Roulette, Quirk.Raises, Quirk.Early })
            {
                if (!Plays(whale)) break;
                var had = whale.nature.quirk; whale.nature.quirk = q;
                G.Find<GuestPanel>().Clicked(Floor.BodyOf(whale)); yield return 5;
                Check(Shown(Whales.Say(q)), "balina kartında yok: " + q);
                Shot("whale_" + q.ToString().ToLower());
                G.Find<GuestPanel>().Clicked(Floor.BodyOf(whale)); whale.nature.quirk = had; yield return 1;
            }

            // her alışkanlıktan bir müşteri: kart ve hareket
            int tries = 0;
            foreach (var habit in new[] { Habit.Tea, Habit.Door, Habit.Grumble, Habit.Corner })
            {
                tries = 0;
            again:
                Guest who = null;
                for (int i = 0; i < 3000 && who == null && G.Phase == Phase.Night; i++) { who = habit == Habit.Corner ? Find(habit) : Give(habit); yield return 1; }
                if (who == null) { Problems.Add("oturan yok: " + habit); continue; }
                LookAt(who);
                Check(G.Find<GuestPanel>().Clicked(Floor.BodyOf(who)), "tıklanmadı: " + habit);
                yield return 5;
                foreach (var (name, value) in GuestPanel.Traits(who)) Check(Shown(name) && Shown(value), $"kartta yok: {name} {value}");
                bool seen = false;
                var body = Floor.BodyOf(who);
                float until = Time.realtimeSinceStartup + 25;
                while (Time.realtimeSinceStartup < until && Plays(who) && !seen)
                {
                    seen = habit switch { Habit.Tea => body.body.HasGlass, Habit.Door => body.GetComponent<Glance>() is { On: true, Casual: true }, Habit.Grumble => body.body.Doing == Gesture.Lose, _ => !body.seat.item.seats.Exists(s => s.spec.kind == body.seat.spec.kind && s.spec.pos.sqrMagnitude > body.seat.spec.pos.sqrMagnitude + .01f && !s.user && Agent.Reachable(s)) };
                    yield return 1;
                }
                Debug.Log($"HUY {habit}: {who.kind} {who.nature.want}/{who.nature.fear}, görüldü {seen}, saniye {G.Clock:0}");
                if (!seen && !Plays(who) && ++tries < 4) goto again; // göstermeden kalktı: başkasına bak
                Check(seen, "hareketi görülmedi: " + habit);
                yield return habit == Habit.Tea ? 60 : 12; Shot(habit.ToString().ToLower());
                if (body && Shown("Habit")) G.Find<GuestPanel>().Clicked(body);
            }
            foreach (var g in Night.Inside.GroupBy(x => x.nature.fear)) Debug.Log($"HUY korku {g.Key}: {g.Count()} kişi, ortalama keyif {g.Average(x => x.mood):0}");
        }
    }
}
