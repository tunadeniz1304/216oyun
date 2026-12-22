using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Personel olaylarının (OLAYLAR.md 3. grup) bütün sayıları.
    public static class StaffEventTuning
    {
        // hırsızlık: yalnız sadakati düşük, masada duran ve yeni gelmemiş krupiye
        public const int ThiefLoyalty = 2, Settled = 2;
        public const float ChanceAtOne = .45f, ChanceAtTwo = .2f;
        public const float TheftFrom = 10, TheftUntil = 60;           // gecenin saniyesi
        public const float LeastShare = .5f, MostShare = 1;           // maaşın payı
        // 3.2 kasadan çekme
        public const int CardGap = 3, RaiseLoyalty = 2;
    }

    /// Krupiyelerin kasadan çekmesi. Kart sınıfları kayda girmediği için gecenin işleri burada durur.
    public class StaffTrouble : GameSystem<StaffTrouble.Save>
    {
        [Serializable] public class Save { public int partsUntil; }

        /// Kamera henüz yok (#334); değeri 0'dan büyükse var sayılır.
        public static readonly Mod Camera = new("Camera");

        /// Bu gece çalacaklar: saniye ve kişi.
        readonly List<(float at, Worker who)> planned = new();

        /// Kartı henüz ekrana gelmemiş hırsızlık. Yoksa null.
        public Worker Caught { get; private set; }
        public int CaughtAmount { get; private set; }

        public override int Order => 30;

        Staff Staff => G.Find<Staff>();

        public bool CanSteal(Worker w)
        {
            if (w.Role != Role.Dealer || w.loyalty > StaffEventTuning.ThiefLoyalty) return false;
            if (G.Night - w.hired < StaffEventTuning.Settled || w.table == 0) return false;
            var table = G.Venue?.hall.items.Find(i => i.id == w.table);
            return table != null && G.OutOfUse(table) == null;
        }

        /// Kasadan para alır: maaşın bir payı, en çok kasadaki kadar. Alınanı döndürür.
        public int Steal(Worker w, int times = 1)
        {
            if (G.Cash <= 0) return 0;
            var share = Mathf.Lerp(StaffEventTuning.LeastShare, StaffEventTuning.MostShare, (float)G.Dice("steal" + w.id).NextDouble());
            int amount = Mathf.Min(Mathf.RoundToInt(w.wage * share) * times, G.Cash);
            G.Add(Stat.Cash, -amount, "Missing cash");
            return amount;
        }

        /// Bekleyen hırsızlığın kartı gösterildi ya da artık gösterilemez.
        public void Forget()
        {
            Caught = null;
            CaughtAmount = 0;
        }

        public override void NightStart()
        {
            planned.Clear();
            Forget();
            if (Staff == null) return;
            foreach (var w in Staff.All)
            {
                if (!CanSteal(w)) continue;
                var dice = G.Dice("theft" + w.id);
                if (dice.NextDouble() >= (w.loyalty <= 1 ? StaffEventTuning.ChanceAtOne : StaffEventTuning.ChanceAtTwo)) continue;
                planned.Add((Mathf.Lerp(StaffEventTuning.TheftFrom, StaffEventTuning.TheftUntil, (float)dice.NextDouble()), w));
            }
        }

        public override void Tick(float dt)
        {
            for (int i = 0; i < planned.Count; i++)
            {
                if (G.Clock < planned[i].at) continue;
                var w = planned[i].who;
                planned.RemoveAt(i--);
                if (Staff.Holds(w) && CanSteal(w)) Theft(w);
            }
        }

        /// Gece içindeki hırsızlık: para eksilir, yakınlarda sorulmadıysa kart da gelir.
        void Theft(Worker w)
        {
            int amount = Steal(w);
            var events = G.Find<Events>();
            if (amount == 0 || events == null || Caught != null) return;
            var seen = events.Data.seen.Find(s => s.id == "3.2");
            if (seen != null && G.Night - seen.night < StaffEventTuning.CardGap) return;

            Caught = w;
            CaughtAmount = amount;
            if (!events.Open("3.2")) Forget();
        }

        public override void NightEnd(NightReport report)
        {
            planned.Clear();
            Forget();
        }
    }

    /// 3.2 Kasa eksik: çalan krupiye kovulur, zam alır, görmezden gelinir ya da polise verilir.
    public class TillEvent : CardEvent
    {
        Worker who;
        int taken;

        public override string Id => "3.2";
        public override float Weight => 0; // yalnız çalınınca ya da F1'den

        Staff Staff => G.Find<Staff>();
        StaffTrouble Trouble => G.Find<StaffTrouble>();

        public override bool Prepare()
        {
            who = null;
            if (Staff == null || Trouble == null) return false;
            if (Trouble.Caught != null)
            {
                who = Trouble.Caught;
                if (Staff.Holds(who)) return true;
                Trouble.Forget(); // sırada beklerken kovuldu: başkası suçlanmasın
                return false;
            }
            foreach (var w in Staff.All)
                if (w.Role == Role.Dealer && (who == null || w.loyalty < who.loyalty)) who = w;
            return who != null;
        }

        /// Arkasında gerçek hırsızlık yoksa (F1) para şimdi eksilir.
        public override void Shown()
        {
            if (Trouble.Caught == who)
            {
                taken = Trouble.CaughtAmount;
                Trouble.Forget();
            }
            else taken = Trouble.Steal(who);
        }

        public override string Fill(string text) => text.Replace("{name}", who.name);
        public override string WhyNot(string key) => key == "police" && G.Value(StaffTrouble.Camera) <= 0 ? "" : null;

        public override Outcome Choose(string key)
        {
            if (key == "raise")
            {
                Staff.Raise(who, RaiseEvent.RaiseOf(who.wage));
                Staff.AddLoyalty(who, StaffEventTuning.RaiseLoyalty);
            }
            else if (key == "ignore") Staff.AddLoyalty(who, -1);
            else
            {
                if (key == "police") G.Add(Stat.Cash, taken, "Recovered cash");
                Staff.Fire(who);
            }
            return Outcome.Done;
        }
    }
}
