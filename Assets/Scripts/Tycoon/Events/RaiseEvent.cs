using UnityEngine;

namespace Casino.Tycoon
{
    /// 3.1 Zam isteği: sadakati en düşük eski çalışan maaşını az bulur.
    public class RaiseEvent : CardEvent
    {
        const int Waited = 3, LeastRaise = 5, BonusNights = 2;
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
            string raise = text == Text.Option("accept").label ? RaiseNote(who.wage) : ""; // tutar düğmenin üstünde yazsın
            return text.Replace("{name}", who.name) + raise;
        }
        public override int Cost(string key) => key == "bonus" ? who.wage * BonusNights : 0;

        public override Outcome Choose(string key)
        {
            if (key == "accept")
            {
                Staff.Raise(who, RaiseOf(who.wage));
                Staff.AddLoyalty(who, 1);
            }
            else if (key == "refuse") Staff.AddLoyalty(who, -1);
            return Outcome.Done;
        }
    }
}
