using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 1. mekânın önünden geçen devriye: kapının önündeyken içerideki ışığı görürse ısı artar.
    /// Işık kapalıyken herkes susar, oyun durur ama saat işler: karanlıkta kalmanın bedeli kazanılmayan paradır.
    public class Patrol : GameSystem
    {
        readonly List<(float at, bool cop)> plan = new();
        bool caught, passed; // bu araba ışığı gördü mü, kapıyı geçti mi

        public override int Order => 35;

        /// Bu gece geçecek arabalar.
        public IReadOnlyList<(float at, bool cop)> Plan => plan;
        /// Devriye ışığı ne kadar gördü, 0-1.
        public float Seen { get; private set; }

        /// Gizli zil çaldı, devriye birazdan sokağa girecek (#977).
        public bool Soon { get; private set; }

        /// Işık düğmesi yalnız burada var.
        public bool Here => G.Venue?.tier == 1;
        /// Düğme gösterilsin mi? Devriyenin gelmeyeceği ilk gecede gerek yok (#1332). Işık L ile kapatıldıysa ya da denemeden polis geldiyse yine çıkar.
        public bool Needed => Here && (G.Night >= PoliceNumbers.FirstPatrol || G.LightsOff || Outside || plan.Exists(c => c.cop));
        /// Sokakta polis arabası var.
        public static bool Outside => Street.I && Street.I.Police;

        /// Işığı açar, kapatır.
        public void Switch()
        {
            if (!Here || G.Phase != Phase.Night || G.Find<Events>()?.Card != null) return;
            G.LightsOff = !G.LightsOff;
            Sfx.Play("switch");
        }

        // ---------- gece ----------
        public override void NightStart()
        {
            plan.Clear();
            Soon = false;
            Forget();
            if (!Here || G.Night < PoliceNumbers.FirstPatrol) return;
            var d = G.Dice("patrol");
            float Between(float from, float to) => Mathf.Lerp(from, to, (float)d.NextDouble());
            plan.Add((Between(14, 28), true));
            if (d.NextDouble() < PoliceNumbers.PlainCar) plan.Add((Between(33, 40), false));
            if (d.NextDouble() < PoliceNumbers.SecondPatrol) plan.Add((Between(47, 58), true));
        }

        public override void Tick(float dt)
        {
            if (G.Skipping) { plan.Clear(); Soon = false; return; } // geçilen gecede ışığı kapatacak kimse yok
            if (!Street.I || !GameMode.HasStreet || G.Find<Police>()?.Coming == true) return;
            var car = Street.I;
            if (car.Police) Watch(dt, car.AtDoor, car.Z < -Street.Zone);
            else
            {
                Forget();
                if (car.Busy || plan.Count == 0) return;
                Listen();
                if (G.Clock >= plan[0].at) Send();
            }
        }

        /// Gizli zil: düğme uyarır, haber gelir, hızlı oynayan yetişsin diye oyun yavaşlar.
        public void Listen()
        {
            if (Soon || plan.Count == 0 || !plan[0].cop || G.Clock < plan[0].at - BackRoom.Early || !BackRoom.Has(G, BackRoom.Bell)) return;
            Soon = true;
            BackRoom.PatrolNews(G);
            if (Sim.Speed > 1 && Hud.I) Hud.I.SetSpeed(1);
        }

        void Send()
        {
            bool cop = plan[0].cop;
            if (cop && !Soon) BackRoom.PatrolNews(G); // zil söylediyse ikinci kez söylenmez
            Soon = false;
            plan.RemoveAt(0);
            Forget();
            Street.I.Send(cop, cop ? PoliceNumbers.PatrolSpeed : PoliceNumbers.CarSpeed);
            if (cop && Sim.Speed > 1 && Hud.I) Hud.I.SetSpeed(1); // hızlı oynayan yetişebilsin
        }

        /// Devriyenin bir karesi. gone: kapıyı geçti.
        public void Watch(float dt, bool atDoor, bool gone)
        {
            if (gone)
            {
                if (!caught && !passed)
                {
                    G.Add(Stat.Heat, -PoliceNumbers.PatrolMissed, "Hidden from the patrol");
                    if (Hud.I) Hud.I.Toast("The patrol drives on. They saw nothing.", true);
                }
                passed = true;
                Seen = 0;
                return;
            }
            if (passed) Forget(); // yeni araba
            if (caught || !atDoor || G.LightsOff) return;
            Seen += dt / PoliceNumbers.SightSeconds;
            if (Seen < 1) return;

            Seen = 0;
            caught = true;
            G.Add(Stat.Heat, PoliceNumbers.PatrolHeat, "Patrol saw the light");
            if (Hud.I) Hud.I.Toast("The patrol saw your lights!");
            if (Street.I) Street.I.Alarm();
        }

        void Forget()
        {
            caught = passed = false;
            Seen = 0;
        }

        public override void NightEnd(NightReport report)
        {
            plan.Clear();
            Soon = false;
            Forget();
            if (Street.I) Street.I.Clear();
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => LightSwitch.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            if (G.Venue?.tier == 3) m.Button("Whale's car", () => { if (Surroundings.I) Surroundings.I.WhaleCar(); });
            if (G.Venue?.tier >= 2) m.Button("Fill the parking lot", () => { if (Surroundings.I) Surroundings.I.FillLot(); });
            if (G.Venue?.tier == 1) { m.Button("Send a bus", () => { if (Surroundings.I) Surroundings.I.Bus(true); }); m.Button("Send a taxi", () => { if (Surroundings.I) Surroundings.I.Bus(false); }); }
            if (!Here) return;
            m.Button("Send a patrol", () => { if (G.Phase == Phase.Night) plan.Insert(0, (G.Clock + (BackRoom.Has(G, BackRoom.Bell) ? BackRoom.Early : 0), true)); });
            m.Button("Send a car", () => { if (Street.I && !Street.I.Busy) Street.I.Send(false, PoliceNumbers.CarSpeed); });
        }
    }
}
