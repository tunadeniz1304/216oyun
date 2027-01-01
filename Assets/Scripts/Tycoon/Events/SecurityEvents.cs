using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 4.1 Hileci şüphesi: kamera ya da kapı görevlisi işaretler. Fedai boştaysa simge çıkmadan yakalar (#552); yoksa tıklanınca yakalanır.
    /// Yakalananın çaldığı geri gelir, kendisi dışarı atılır; bırakılırsa çalmaya devam eder. Kuralları HiddenGuests'te.
    public class CheatEvent : InstantEvent
    {
        public override string Id => "4.1";
        public override Ico Icon => Ico.Eye;
        public override int MinTier => 2;
        public override float Seconds => HiddenNumbers.CatchSeconds;
        public override Role[] Helpers => Duty;
        public override Role[] Duty => new[] { Role.Guard };
        /// Olay başladığında meşgul olan fedai sonradan kendiliğinden gitmez: simge çıktıysa karar oyuncunundur.
        public override bool Alone => false;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        HiddenGuests Hidden => G.Find<HiddenGuests>();

        /// Masasına yürüyen hileciyi fedai oturacağı yerde bulur.
        public override Vector3 Meet(Live e) => e.agent && e.agent.seat != null ? e.agent.seat.Pos : e.At;

        /// Zarla değil işaretle gelir.
        public override void Watch()
        {
            if (Hidden?.Flagged.Count > 0 && owner.Rested(Id, 3)) owner.Start(Id);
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
                // yürüyen değil, masasında oynayan seçilir
                var floor = G.Find<NightFloor>();
                var playing = seated.FindAll(g => floor?.BodyOf(g) is { } a && a && a.Using);
                if (playing.Count > 0) seated = playing;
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
            // Quiet: tıklama yok, fedai kendisi yakaladı
            bool taken = e.helper && e.Quiet;
            var seat = e.agent && e.agent.Using ? e.agent.seat : null;
            // fedai yoksa yakalanan kavga çıkarabilir (OLAYLAR 1.2)
            if (!e.helper && !e.Quiet && G.Dice("cheat fight " + who.no).NextDouble() < HiddenNumbers.FightChance && owner.Start("1.2", e) != null) return;
            Sim?.SendAway(who);
            if (taken) Hidden?.TakeOut(e.agent, e.helper, seat);
        }
    }

    /// 5.2 Sivil polis fark edildi: kapı görevlisinin tanıdığı polisin üstünde rozet durur, o gidene kadar.
    /// Yalnız uyarıdır, tıklanmaz. Sarhoşu ya da kavgayı görmesi HiddenGuests'te.
    public class OfficerEvent : InstantEvent
    {
        public override string Id => "5.2";
        public override Ico Icon => Ico.Badge;
        public override int MinTier => 2;
        /// Süresi dolmaz.
        public override float Seconds => float.MaxValue;
        public override bool CanAttend => false;
        public override bool Alone => false;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        HiddenGuests Hidden => G.Find<HiddenGuests>();
        Guest marked;
        Guest Spotted => Hidden?.Known.FirstOrDefault(g => g.why == Leave.None && g != marked);

        /// Bu olayı yalnız kapı görevlisi olan görür; ipucu nedenini söyler (#638).
        public override string Hint(Live e) => G.Find<Staff>()?.Has(Role.Doorman) == true ? "Your doorman knows this undercover officer. Stop any trouble fast." : Text.hint;

        /// Zarla değil kapı görevlisiyle gelir.
        public override void Watch()
        {
            if (Spotted != null) owner.Start(Id);
        }

        public override bool Place(Live e)
        {
            if (Sim == null || Hidden == null) return false;
            var who = Spotted;
            if (who == null)
            {
                if (Sim.Guests.Contains(marked)) return false;
                // F1'den çağrıldı: denenebilsin diye oturan biri polis olur
                var seated = Sim.Inside.FindAll(g => g.table != null && !g.vip && g.kind != GuestType.Cheat);
                if (seated.Count == 0) return false;
                who = seated[Random.Range(0, seated.Count)];
                who.kind = GuestType.Undercover;
            }
            marked = who;

            e.guest = who;
            e.agent = G.Find<NightFloor>()?.BodyOf(who);
            return true;
        }

        /// Görmeden kendi gittiyse atlatıldı. Kapı dışarı edildiyse (gördü ya da oyuncu çıkardı) yazıyı başkası gösterir.
        public override bool Over(Live e)
        {
            if (e.guest.why == Leave.None) return false;
            if (e.guest.why != Leave.SentAway && Hud.I) Hud.I.Toast(Text.solved, true);
            return true;
        }
    }
}
