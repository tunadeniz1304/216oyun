using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 4.1 Hileci şüphesi: kamera ya da kapı görevlisi işaretler. Tıklanırsa yakalanır, çaldığı geri gelir ve dışarı atılır;
    /// bırakılırsa çalmaya devam eder. Kuralları HiddenGuests'te.
    public class CheatEvent : InstantEvent
    {
        public override string Id => "4.1";
        public override Ico Icon => Ico.Eye;
        public override int MinTier => 2;
        public override float Seconds => HiddenNumbers.CatchSeconds;
        public override Role[] Helpers => new[] { Role.Guard };
        /// "Tıklayın, yakalayın": fedai kendiliğinden gitmez.
        public override bool Alone => false;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        HiddenGuests Hidden => G.Find<HiddenGuests>();

        /// Zarla değil işaretle gelir.
        public override void Watch()
        {
            if (Hidden?.Flagged.Count > 0) owner.Start(Id);
        }

        public override bool Place(Live e)
        {
            if (Sim == null || Hidden == null) return false;
            var who = Hidden.Flagged.FirstOrDefault(g => g.why == Leave.None);
            if (who == null)
            {
                // F1'den çağrıldı: denenebilsin diye oturan biri hileci olur
                var seated = Sim.Inside.FindAll(g => g.table != null && g.kind != GuestType.Undercover);
                if (seated.Count == 0) return false;
                who = seated[Random.Range(0, seated.Count)];
                who.kind = GuestType.Cheat;
            }

            Hidden.Handled(who);
            who.stay = Mathf.Max(who.stay, HiddenNumbers.CatchStay); // olay sürerken kalkıp gitmesin
            e.guest = who;
            e.agent = G.Find<NightFloor>()?.BodyOf(who);
            return true;
        }

        public override bool Over(Live e) => e.guest.why != Leave.None;

        public override void Solved(Live e)
        {
            var who = e.guest;
            Hidden?.Catch(who);
            // fedai yoksa yakalanan kavga çıkarabilir (OLAYLAR 1.2)
            if (!e.helper && G.Dice("cheat fight " + who.no).NextDouble() < HiddenNumbers.FightChance && owner.Start("1.2", e) != null) return;
            Sim?.SendAway(who);
        }
    }
}
