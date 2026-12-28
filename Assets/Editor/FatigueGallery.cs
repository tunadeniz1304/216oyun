using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yorgunluk ve kasa sırası (#850): esneyen çalışanlar, kasadaki sıra ve rapordaki satır. Resimler Builds/tired_*.png.
    public static class FatigueGallery
    {
        [MenuItem("Casino/Yorgunluk Galerisi")]
        public static void Run() => PlayGallery.Run("YORGUN", Walk);

        static Game G => Game.I;

        /// Yüzü kameraya dönük mü?
        static bool Facing(Agent a) => Vector3.Dot(a.transform.forward, new Vector3(-1, 0, -1).normalized) > .3f;

        static bool Ready(Agent a) => a.body.Yawning && a.body.Doing == Gesture.None && Facing(a) && a.body.act is (Act.Idle or Act.Look or Act.Post) && a.worker.Role is (Role.Dealer or Role.Guard or Role.Waiter);

        static void Clear()
        {
            var ev = G.Find<Events>();
            while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); }
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<Moving>().Jump(3); yield return 5; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); CasinoVenue.Furnish(G);
            G.Set(Stat.Cash, 90000, "Test"); G.Set(Stat.Reputation, 88, "Test"); yield return 30;
            var staff = G.Find<Staff>();
            foreach (var w in staff.All.Where(w => w.Role == Role.Cashier).Skip(1).ToList()) staff.Fire(w); // tek kasiyer kalabalığa yetmez
            foreach (var r in new[] { Role.Guard, Role.Doorman, Role.Waiter }) if (!staff.Has(r)) staff.ForceHire(r);
            Clear(); Check(G.OpenNight(), "gece açılmadı " + G.WhyClosed());
            while (G.Phase == Phase.Night && G.Clock < Fatigue.From + 1) { Clear(); G.Tick(.03f); yield return 1; }
            Check(Fatigue.On, "yorgunluk başlamadı");
            // yüzü görünen, ağzını kapatmış esneyen iki kişi
            int shots = 0;
            var since = new Dictionary<Agent, float>();
            var shown = new HashSet<Role>();
            while (shots < 2 && G.Phase == Phase.Night)
            {
                Clear();
                Agent sleepy = null;
                foreach (var a in Crowd.I.all)
                {
                    if (!a || a.worker == null || !Ready(a)) { if (a) since.Remove(a); continue; }
                    since.TryAdd(a, G.Clock);
                    if (G.Clock - since[a] > .5f && !shown.Contains(a.worker.Role)) sleepy = a;
                }
                if (sleepy)
                {
                    // esnerken dondurulur, kamera öyle yaklaşır
                    var root = Hud.I.GetComponent<UIDocument>().rootVisualElement;
                    Hud.I.SetSpeed(0); root.style.display = DisplayStyle.None;
                    IsoCamera.I.target = sleepy.transform.position + Vector3.up * .3f; IsoCamera.I.size = 1.3f;
                    yield return 90;
                    shown.Add(sleepy.worker.Role); Shot($"tired_{shots++}"); yield return 2;
                    root.style.display = DisplayStyle.Flex; Hud.I.SetSpeed(1);
                }
                yield return 1;
            }
            Check(shots >= 1, "esneyen çalışan bulunamadı");
            IsoCamera.I.Frame();
            while (G.Phase is Phase.Night or Phase.Closing) { Clear(); G.Tick(.1f); yield return 1; }
            yield return 60;
            var row = Hud.I.GetComponent<UIDocument>().rootVisualElement.Query(className: "rp-opens").ToList().Find(r => r.Query<Label>().ToList().Exists(l => l.text == "Reputation"));
            Check(row != null, "itibar satırı yok"); if (row != null) Click(row);
            yield return 20; Shot("tired_report"); yield return 2;
            var line = G.Report.heard.Find(h => h.text == "The cash desk line is too long"); Check(line != null, "kapıda kasa sırası duyulmadı");
            Debug.Log($"YORGUN sıra: {G.Find<NightShift>().Sim.Line.Joined} kişi, {line?.count} şikâyet");
        }
    }
}
