using UnityEngine;

namespace Casino.Tycoon
{
    /// 1.5 Kirlilik: kalabalık gecede yere çöp birikir. Temizlikçi ya da müdür simge çıkmadan toplar, yoksa oyuncu tıklar.
    public class LitterEvent : InstantEvent
    {
        const int Crowded = 5, ComfortLost = 8;
        bool dirty; // bu gece konfor düşük

        public override string Id => "1.5";
        public override Ico Icon => Ico.Litter;
        public override float Seconds => 25;
        public override bool Tiring => true;
        public override float Chance => (G.Venue?.tier >= 3 ? .15f : .3f) * G.Value(Decor.LitterTimes); // kumarhanede yarı sıklıkta (#435), hepsi #552'de seyrekleşti; yıkanabilir zemin azaltır (#682)
        public override Role[] Helpers => Duty;
        public override Role[] Duty => new[] { Role.Janitor, Role.Manager };
        public override Act Work => Act.Sweep;
        public override float WorkSeconds => 3 * StaffHelp.LitterTimes(G);

        public override bool CanHappen() => G.Find<NightShift>()?.Sim?.Inside.Count >= Crowded;

        public override bool Place(Live e)
        {
            var world = World.I;
            if (!world || !Crowd.I) return true; // ekran yoksa yerin önemi yok
            return world.nav.RandomFree(world.nav.Region(Crowd.I.DoorInside), out e.spot);
        }

        public override void Solved(Live e) => Effects.Show(Spark.Clean, new Vector3(e.spot.x, .05f, e.spot.y));

        public override void Missed(Live e)
        {
            G.Add(Stat.Reputation, -1, "Dirty floor");
            if (dirty) return;
            dirty = true;

            // süren gecenin hesabı da görsün; Mods toplamı eksiye düşmediği için plandan doğrudan çıkarılır
            var sim = G.Find<NightShift>()?.Sim;
            if (sim != null) sim.Plan.comfort -= ComfortLost;
        }

        public override void Mods(ModSheet m)
        {
            if (dirty) m.Add(Mod.Comfort, -ComfortLost, "Litter");
        }

        public override void NightEnd(NightReport report) => dirty = false;
    }
}
