using UnityEngine;

namespace Casino.Tycoon
{
    /// 1.5 Kirlilik: kalabalık gecede yere çöp birikir. Temizlikçi kendisi toplar, yoksa oyuncu tıklar.
    public class LitterEvent : InstantEvent
    {
        const int Crowded = 5, ComfortLost = 8;
        bool dirty; // bu gece konfor düşük

        public override string Id => "1.5";
        public override Ico Icon => Ico.Litter;
        public override float Seconds => 25;
        public override float Chance => .5f;
        public override Role[] Helpers => new[] { Role.Janitor };
        public override Act Work => Act.Sweep;
        public override float WorkSeconds => 3;

        public override bool CanHappen() => G.Find<NightShift>()?.Sim?.Inside.Count >= Crowded;

        public override bool Place(Live e)
        {
            var world = World.I;
            if (!world || !Crowd.I) return true; // ekran yoksa yerin önemi yok
            return world.nav.RandomFree(world.nav.Region(Crowd.I.DoorInside), out e.spot);
        }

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
