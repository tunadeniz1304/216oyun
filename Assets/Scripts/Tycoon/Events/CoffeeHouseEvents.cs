using System;

namespace Casino.Tycoon
{
    /// Kahvehane hikâyesinin (OLAYLAR.md 10. grup) bütün sayıları, hepsi öneri.
    public static class CoffeeHouseTuning
    {
        // 10.1 duvardan çıkan fotoğraf
        public const int HangReputation = 1, KeepTrust = 1;
        public static readonly int[] FrameMoney = { 150, 550, 2000 };   // mekâna göre (#742, #1234): hikâye geç gelirse de gecelik kâra göre aynı kalsın
        // 10.2 fotoğraftaki adam; oynarsa 6.1'in sayıları
        public const int Chair = 180, ChairTrust = 2, ListenTrust = 1;
        // 10.3 kahvehanenin kâğıdı. Etkisi oyun sonuna kadar sürer: esnaf ilk mekânda müşterinin üçte biridir, toplam %5 artar
        public static readonly int[] Paper = { 450, 2200, 10000 };      // mekâna göre (#742, #1234)
        public const float Locals = 1.15f;
        public const int Comfort = 3;
    }

    /// Kahvehanenin eski sahibiyle ilgili seçimler ve son kartın kalıcı etkisi. Taşınınca da sürer.
    public class CoffeeHouse : GameSystem<CoffeeHouse.Save>
    {
        /// 10.3'ün seçenekleri.
        public const string Give = "give", Frame = "frame";

        /// Kartlarda seçilenler, boş: daha gelmedi.
        [Serializable] public class Save { public string photo = "", visit = "", paper = ""; }

        public override void Mods(ModSheet m)
        {
            if (Data.paper == Frame) m.Add(Mod.Comfort, CoffeeHouseTuning.Comfort, "The old paper");
            if (Data.paper != Give || G.Venue == null) return;
            // esnaf başkasının yerine değil onların üstüne gelir (otelle aynı kural)
            m.Times(Tycoon.Guests.PullOf(GuestType.Local), CoffeeHouseTuning.Locals, "Hasan Amca’s friends");
            m.Times(Mod.Demand, 1 + NightNumbers.Share(NightNumbers.Of(GuestType.Local), G.Venue.tier) * (CoffeeHouseTuning.Locals - 1), "Hasan Amca’s friends");
        }

        public override void Dev(DevMenu m) =>
            m.Row("Coffee house story", () => Data.photo + Data.visit + Data.paper == "" ? "Not yet" : $"{Data.photo}, {Data.visit}, {Data.paper}".Trim(',', ' '));
    }

    /// Hikâyenin kartı: her mekânda sırası gelince (EventCalendar.StoryOn), rastgele gelmez.
    public abstract class CoffeeHouseCard : CardEvent
    {
        public override string Note(string key) => key == "leave" ? null : "?";
        protected CoffeeHouse House => G.Find<CoffeeHouse>();
        public override bool CanHappen() => House != null && G.Venue != null;
        public override string Fill(string text) => EventTexts.At(G.Venue.tier, text);
        public override bool Prepare() => CanHappen();
    }

    /// 10.1 Duvardan eski bir fotoğraf çıkar: kahvehaneyi işleten Hasan Amca'ymış.
    public class OldPhotoEvent : CoffeeHouseCard
    {
        public override string Id => "10.1";
        public override string Default => "keep";

        public override Outcome Choose(string key)
        {
            House.Data.photo = key;
            if (key == "hang") G.Add(Stat.Reputation, CoffeeHouseTuning.HangReputation, Text.title);
            else if (key == "keep") G.Add(Stat.Trust, CoffeeHouseTuning.KeepTrust, Text.title);
            else G.Add(Stat.Cash, StaffEventTuning.ByTier(CoffeeHouseTuning.FrameMoney, G.Venue.tier), Text.title);
            return Outcome.Done;
        }
    }

    /// 10.2 Hasan Amca fotoğrafı görmüştür: kahvehaneyi bir gecede masada kaybetmiş. Bağımlılık şaka değildir.
    public class ManInPhotoEvent : CoffeeHouseCard
    {
        public override string Id => "10.2";
        public override string Default => "listen";

        HasanMemory Memory => G.Find<HasanMemory>();

        /// Fotoğrafa ne yapıldığını bilir.
        public const string HiredIntro = " Now I serve tea here again.";
        public const string AwayIntro = " Now I serve tea at your old place.";
        public const string FiredIntro = " I miss serving tea here since you let me go.";
        public override string Intro(int times) =>
            Text.intros[House.Data.photo switch { "hang" => 1, "keep" => 2, _ => 0 }] +
            (Memory?.Hired == true ? HiredIntro : Away ? AwayIntro : Memory?.Fired == true ? FiredIntro : "");

        /// Eski mekânda çalışıyorsa gelmez, oradan arar: hikâye yine sürer (#1168).
        bool Away => G != null && Memory is { Hired: false, Away: true };
        public override bool Phone => owner != null && Away;
        /// Çalışansa zaten salondadır.
        public override void Shown() { if (Memory is { CanVisit: true }) Memory.Visit(); }

        public override int Cost(string key) => key == "chair" ? CoffeeHouseTuning.Chair : 0;
        /// Çalışana sandalye önerilmez (#497).
        public override bool Hidden(string key) => key == "chair" && Memory is { CanVisit: false };
        public override string WhyNot(string key) => key != "play" ? null : Memory == null ? "Not possible now" : Memory.Hired ? "He works here now" : Away ? "He is at work" : null;

        public override Outcome Choose(string key)
        {
            House.Data.visit = key;
            if (key == "play") Memory.Lose();
            else G.Add(Stat.Trust, key == "chair" ? CoffeeHouseTuning.ChairTrust : CoffeeHouseTuning.ListenTrust, Text.title);
            if (Memory is { CanVisit: true }) Memory.Answer(key == "play" ? "play" : "refuse"); // oynamayan evine döner
            return Outcome.Done;
        }
    }

    /// 10.3 Rıza kahvehanenin eski kâğıdını satar. Kime verildiği oyun sonuna kadar hatırlanır.
    public class OldPaperEvent : CoffeeHouseCard
    {
        public override string Id => "10.3";
        public override string Default => "leave";

        /// Hasan Amca'ya sandalye verildiyse Rıza duymuştur.
        public const string DebtIntro = " You still owe me money, too.";
        public override string Intro(int times) => Text.intros[House.Data.visit == "chair" ? 1 : 0] +
            (G.Find<Debt>()?.Of(Lender.Shark).left > 0 ? DebtIntro : "");
        public override string Fill(string text) => base.Fill(text).Replace("{cost}", Lang.Money(Price));
        public override int Cost(string key) => key == "leave" ? 0 : Price;
        int Price => StaffEventTuning.ByTier(CoffeeHouseTuning.Paper, G.Venue.tier);

        public override Outcome Choose(string key)
        {
            House.Data.paper = key;
            return Outcome.Done;
        }
    }
}
