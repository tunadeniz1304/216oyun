using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kapı ve kalabalık (#559): personelin ilk gelişi, dolu gece ve kapanış. Kapı ağzında iç içe geçenleri, boş dikilenleri ve kare süresini sayar.
    /// Resimler Builds/flow_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class DoorFlowGallery
    {
        static Game G => Game.I;
        static World W => World.I;
        static void Shot(string name) => PlayGallery.Shot("flow_" + name);

        [MenuItem("Casino/Kapı Akışı Galerisi")]
        public static void Run() => PlayGallery.Run("AKIŞ", Walk);

        /// Kapının çevresinde görünenler.
        static List<Agent> AtDoor()
        {
            float wall = -W.data.room.w / 2;
            return Crowd.I.all.Where(a => a && a.transform.localScale.x > .5f && a.waitAt == null && Mathf.Abs(a.Pos.x - wall) < 3 && Mathf.Abs(a.Pos.y) < 4).ToList();
        }
        /// Bir bölümde kapı ağzının en kalabalık anları.
        class Crush
        {
            int most, pairs, stack, frames, bad; float sum; readonly Dictionary<string, int> who = new();
            public void Look()
            {
                var at = AtDoor(); frames++; most = Mathf.Max(most, at.Count); int now = 0;
                foreach (var a in at)
                {
                    int same = 1;
                    foreach (var b in at)
                    {
                        if (a == b) continue; float d = (a.Pos - b.Pos).magnitude;
                        if (d < .12f) same++;
                        if (d < .25f) { now++; if (string.CompareOrdinal(a.StateName, b.StateName) <= 0) { string k = $"{a.StateName}+{b.StateName}{(a.Pos.x < -W.data.room.w / 2 ? " dışarıda" : "")}"; who[k] = who.GetValueOrDefault(k) + 1; } }
                    }
                    stack = Mathf.Max(stack, same);
                }
                now /= 2; pairs = Mathf.Max(pairs, now); sum += now; if (now > 0) bad++;
            }
            public void Say(string part, int allowed)
            {
                Debug.Log($"AKIŞ {part}: kapıda en çok {most} kişi, iç içe en çok {pairs} çift (kare başına {sum / Mathf.Max(1, frames):0.00}, karelerin %{100f * bad / Mathf.Max(1, frames):0}'i), aynı noktada en çok {stack}; " + string.Join(", ", who.OrderByDescending(x => x.Value).Take(5).Select(x => $"{x.Key} {x.Value}")));
                Check(stack <= 2 && pairs <= allowed, $"{part}: iç içe {pairs} çift, aynı noktada {stack}");
            }
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 3;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 338;
            G.Set(Stat.Cash, 80000, "Test");
            yield return 30;
            Look(3.4f); Root.style.display = UnityEngine.UIElements.DisplayStyle.None;

            // ---------- personel gelir ----------
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            var crush = new Crush(); float t = 0; int shot = 0;
            while (t < 14)
            {
                t += Sim.Dt; crush.Look();
                if (shot < 4 && t > .8f + shot * 1.6f) Shot($"staff_{shot++}");
                yield return 0;
            }
            int staff = Crowd.I.all.Count(a => a.worker != null), left = Crowd.I.all.Count(a => a.worker != null && a.StateName == "Enter");
            Debug.Log($"AKIŞ personel: {staff} kişi, 14 saniye sonra dışarıda {left}");
            Check(left == 0, $"{left} çalışan hâlâ dışarıda");
            crush.Say("personel gelişi", 2);

            // ---------- gece ----------
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 90, "Test");
            G.Find<Events>().Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            yield return 5; Look(3.4f);
            crush = new Crush(); shot = 0;
            var idle = new Dictionary<Agent, float>(); var acts = new Dictionary<Agent, string>(); float longest = 0; int still = 0, looks = 0, met = 0; var looking = new HashSet<Agent>();
            float took = 0; int frames = 0, close = 0, most = 0;
            while (G.Phase == Phase.Night)
            {
                crush.Look(); most = Mathf.Max(most, Crowd.I.all.Count); if (G.Clock > 46) Sim.Speed = 2;
                if (G.Clock > 30 && G.Clock < 45) { took += Time.unscaledDeltaTime; frames++; }
                foreach (var a in Crowd.I.all)
                {
                    if (a.role != Role.Guest || a.waitAt != null) continue;
                    if (a.StateName == "Think" && a.body.act == Act.Idle)
                    {
                        float was = idle.GetValueOrDefault(a), now = idle[a] = was + Sim.Dt; longest = Mathf.Max(longest, now); if (was < 3 && now >= 3 && still++ < 8) Debug.Log($"AKIŞ boş dikilen: {G.Clock:0} sn, {a.Pos} {Rooms.At(a.Pos)}, gidiyor {a.wantsOut}, akıl {a.brain?.Method.DeclaringType?.Name}.{a.brain?.Method.Name}, önce {acts.GetValueOrDefault(a)}, karanlık {GameMode.Dark}, olaylar {string.Join(",", G.Find<Events>().Lives.Select(e => e.what.Id))}");
                    }
                    else { idle[a] = 0; acts[a] = $"{G.Clock:0.0} {a.StateName} {a.body.act}"; }
                    if (!a.Noticing) looking.Remove(a);
                    else if (looking.Add(a)) { if (a.Using) looks++; else met++; }
                }
                if (shot < 3 && G.Clock > 3 + shot * 3) Shot($"open_{shot++}");
                // bakışanlar yakından: iki oturan, sonra iki yürüyen
                if (G.Clock > 25 && close < 6 && Pair(close < 3) is { } p)
                {
                    IsoCamera.I.target = new Vector3(p.Pos2.x, 0, p.Pos2.y); IsoCamera.I.size = 2;
                    Hud.I.SetSpeed(0); yield return 45; Shot($"look_{close++}"); Hud.I.SetSpeed(1); Look(3.4f); yield return 40;
                }
                yield return 0;
            }
            Debug.Log($"AKIŞ gece: en çok {most} kişi, kare {1000 * took / Mathf.Max(1, frames):0.0} ms, en uzun boş dikilme {longest:0.0} sn, 3 sn'den uzun {still}; oturanların bakışı {looks}, yürüyenlerin {met}");
            Check(longest < 3, $"boş dikilen: {longest:0.0} sn");
            Check(looks > 5 && met > 5, "bakışan yok");
            crush.Say("gece girişi", 5);

            // ---------- kapanış ----------
            Hud.I.SetSpeed(1);
            crush = new Crush(); shot = 0; t = 0; string left0 = ""; int guests = Crowd.I.all.Count(a => a.role == Role.Guest), out0 = Crowd.I.all.Count(a => a.role == Role.Guest);
            while (G.Phase == Phase.Closing)
            {
                Look(3.4f); crush.Look(); t += Sim.Dt; if (shot < 6 && t > .8f + shot * .9f) Shot($"close_{shot++}");
                out0 = Crowd.I.all.Count(a => a.role == Role.Guest); left0 = string.Join(", ", Crowd.I.all.Where(a => a.role == Role.Guest).GroupBy(a => a.StateName).Select(g => $"{g.Key} {g.Count()} ({g.Average(a => (a.Pos2 - Crowd.I.DoorInside).magnitude):0.0} m)"));
                yield return 0;
            }
            Debug.Log($"AKIŞ kapanış: {t:0.0} sn sürdü, {guests} misafirden içeride kalan {out0}: {left0}");
            crush.Say("kapanış", 4);
            yield return 5;
        }

        static void Look(float size) { IsoCamera.I.target = new Vector3(-W.data.room.w / 2, 0, 0); IsoCamera.I.size = size; }

        /// Birbirine yakın iki kişiden bakan.
        static Agent Pair(bool sits) => Crowd.I.all.FirstOrDefault(a => a.role == Role.Guest && a.Noticing && a.Using == sits && (!sits || a.Seated) && Crowd.I.all.Any(b => b != a && b.Noticing && (b.Pos2 - a.Pos2).magnitude < 1.6f));
    }
}
