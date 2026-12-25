using UnityEngine;

namespace Casino.Tycoon
{
    /// 3.1 Zam isteği: sadakati en düşük eski çalışan maaşını az bulur.
    public class RaiseEvent : CardEvent
    {
        const int Waited = 3, LeastRaise = 5;
        /// Bonus kaç gecelik maaştır?
        public const int BonusNights = 2;
        /// Kartın olağan bekleyişine eklenen gece (#600). Zam konuyu uzun süre kapatır ve sadakat getirir, bonus yalnız biraz zaman kazandırır (#645).
        public const int RaiseRest = 6, BonusRest = 2;
        const float RaiseShare = .2f;
        Worker who;

        /// Zam miktarı. 3.2 de aynı zammı verir.
        public static int RaiseOf(int wage) => Mathf.Max(LeastRaise, Mathf.RoundToInt(wage * RaiseShare));

        /// Düğme yazısının sonu: " (+$7 a night)".
        public static string RaiseNote(int wage) => $" (+{Lang.Money(RaiseOf(wage))} a night)";

        public override string Id => "3.1";
        Staff Staff => G.Find<Staff>();
        bool Old(Worker w) => G.Night - w.hired >= Waited;

        public override bool CanHappen()
        {
            if (Staff == null) return false;
            foreach (var w in Staff.All)
                if (Old(w)) return true;
            return false;
        }

        /// Elle çağırmada süre aranmaz; eski biri varsa yine o seçilir.
        public override bool Prepare()
        {
            who = null;
            if (Staff == null) return false;
            foreach (var w in Staff.All)
                if (who == null || Old(w) && !Old(who) || Old(w) == Old(who) && w.loyalty < who.loyalty) who = w;
            return who != null;
        }

        public override string SpeakerName => who.name;
        public override Look MakeFace() => who.MakeLook();
        public override string Fill(string text)
        {
            var (raise, bonus) = (Text.Option("accept"), Text.Option("bonus"));
            // iki düğme de etkisini seçimden önce yazsın
            string note = text == raise.label ? $" (+{Lang.Money(RaiseOf(who.wage))} a night, {(who.loyalty < StaffTuning.MaxLevel ? "loyalty +1, " : "")}no new request for {Quiet(RaiseRest)} nights)"
                : text == bonus.label ? $" (no new request for {Quiet(BonusRest)} nights)"
                : text == raise.result ? $" No new request for {Quiet(RaiseRest)} nights."
                : text == bonus.result ? $" No new request for {Quiet(BonusRest)} nights." : "";
            return text.Replace("{name}", who.name) + note;
        }
        /// Bu cevaptan sonra kart en erken kaç gece sonra yeniden gelir?
        int Quiet(int rest) => Cooldown * Mathf.Max(1, owner.TimesSeen(Id)) + rest;
        public override void Shown() => owner.RestMore(Id, 0); // eski cevabın süresi doldu
        public override int Cost(string key) => key == "bonus" ? who.wage * BonusNights : 0;

        public override Outcome Choose(string key)
        {
            if (key == "accept")
            {
                Staff.Raise(who, RaiseOf(who.wage));
                Staff.AddLoyalty(who, 1);
                owner.RestMore(Id, RaiseRest);
            }
            else if (key == "refuse") Staff.AddLoyalty(who, -1);
            else if (key == "bonus") owner.RestMore(Id, BonusRest);
            return Outcome.Done;
        }
    }
}
