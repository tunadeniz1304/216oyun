using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Rapordaki tek satır: hangi gösterge, neden, ne kadar.
    [Serializable] public class ReportLine { public Stat stat; public string why; public float amount; public int times; public bool day; }

    /// Aynı türden eşyaların bir gecede yaktığı elektrik.
    [Serializable] public class PowerLine { public string type; public int count, amount; }

    /// Kapıda duyulan bir şikâyet ve kaç müşterinin söylediği.
    [Serializable] public class HeardLine { public string text; public int count; }

    /// Bir günün defteri. Sabahtan gecenin sonuna kadar her değişiklik nedeniyle birlikte buraya yazılır.
    [Serializable]
    public class NightReport
    {
        public int night;
        public float[] start = new float[5], end = new float[5];
        public List<ReportLine> lines = new();
        /// O gün ilgilenilen olayların adları.
        public List<string> solved = new();
        /// Elektriği yakan eşyalar, en çok yakandan başlayarak.
        public List<PowerLine> power = new();
        /// Oyuncunun kaçırmaması gereken kısa cümleler: ödenmeyen maaş, ayrılan çalışan.
        public List<string> notes = new();
        /// Sevindiren kısa cümleler: ödenen senet.
        public List<string> good = new();
        /// Müşterilerin şikâyetleri, en çok duyulan başta (DoorTalk).
        public List<HeardLine> heard = new();
        /// Kapanış sayımı o gece sayım odasında mı yapıldı (#1004)?
        public bool countRoom;
        /// Kapanış sayımının ipucu (#909). Rapor çizilirken seçilir, sonra değişmez; eksik yoksa boştur.
        public string countHint = "";
        /// Hırsızın notlarının altındaki tek cümle ipucu (#912). Not yoksa boştur.
        public string thiefHint = "";
        /// Bu raporda hırsızın notu var mı?
        public bool HasThiefNotes => notes.Exists(SecurityNotes.IsNote);

        public float Start(Stat s) => start[(int)s];
        public float End(Stat s) => end[(int)s];

        public float Total(Stat s) { float t = 0; foreach (var l in lines) if (l.stat == s) t += l.amount; return t; }
        /// day = true: gündüz alışverişi, false: gecenin kendisi.
        public float Total(Stat s, bool day) { float t = 0; foreach (var l in lines) if (l.stat == s && l.day == day) t += l.amount; return t; }

        /// Gecenin kârı: gecenin para toplamı, alınan ve ödenen anapara sayılmaz. Faiz giderdir.
        /// Gündüz ödenen gece giderleri (ForTonight) de düşülür (#544, #596).
        public int Profit
        {
            get
            {
                float t = 0;
                foreach (var l in lines)
                    if (l.stat == Stat.Cash && (!l.day || ForTonight(l)) && l.why != Debt.BankLoan && l.why != Debt.SharkLoan) t += l.amount;
                return Mathf.RoundToInt(t);
            }
        }

        /// Geç hedefin saydığı kâr: galanın ücreti düşülmez, yoksa gala gecesi hedef hiç ilerlemez (#543).
        public int GoalProfit
        {
            get
            {
                float fee = 0;
                foreach (var l in lines) if (l.stat == Stat.Cash && l.day && l.why == LateGoals.GalaName) fee += l.amount;
                return Profit - Mathf.RoundToInt(fee);
            }
        }

        /// Bu gece masalardan ve bardan gelen para. Çekiliş arabasının getirdiği pay buradan hesaplanır (#987).
        public float FromGuests
        {
            get
            {
                float t = 0;
                foreach (var l in lines) if (l.stat == Stat.Cash && !l.day && (l.why is "Drinks" or Kitchen.Income || Array.Exists(HouseEdge.Games, g => g.name == l.why))) t += l.amount;
                return t;
            }
        }

        // ---------- kapanış sayımı (#909) ----------
        /// Masalardan eksilen: krupiyenin çaldığı (3.2, 3.3) ve hilecinin aldığı (4.1). Geri gelen para düşülür.
        public int TablesShort => Short(StolenAtTables);
        /// Kasadan eksilen: soygun (4.3).
        public int CashShort => Short(why => why == RobberyEvent.Taken);
        /// Krupiyelerin aldığı ve geri gelmeyen.
        public int DealersTook => Short(ByDealer);

        /// Hilecinin aldığı ve geri gelmeyen (#1141).
        public int CheatsTook => Short(ByCheat);

        static bool ByCheat(string why) => why == EventTexts.Get("4.1").title;
        static bool ByDealer(string why) => why.StartsWith(StaffTrouble.Missing) || why == StaffTrouble.Recovered;
        static bool StolenAtTables(string why) => ByDealer(why) || ByCheat(why);
        /// Yalnız deftere gece yazılmış kayıplar toplanır, yeni para kaybı uydurulmaz.
        int Short(Predicate<string> which)
        {
            float t = 0;
            foreach (var l in lines) if (l.stat == Stat.Cash && !l.day && which(l.why)) t -= l.amount;
            return Mathf.Max(0, Mathf.RoundToInt(t));
        }

        /// "Table count is $12 short." Eksik yoksa null.
        public string CountLine => ShortLine is { } line && countRoom ? CountRoom.Counted + char.ToLowerInvariant(line[0]) + line[1..] : ShortLine;
        string ShortLine => (TablesShort, CashShort) switch
        {
            (0, 0) => null,
            (var tables, 0) => $"Table count is {Lang.Money(tables)} short.",
            (0, var cash) => $"Cash count is {Lang.Money(cash)} short.",
            var (tables, cash) => $"Table count is {Lang.Money(tables)} short, cash count is {Lang.Money(cash)} short."
        };

        /// Rivals'ın reklam satırı.
        public const string Adverts = "Adverts";
        /// Gündüz ödenen ama bu gecenin gideri olan satır: şarkıcı, gala, reklam, borç faizi ve sabah kartının bedeli.
        /// Kartın gündüz verdiği para kâr sayılmaz.
        static bool ForTonight(ReportLine l) => l.why is StarNight.Fee or LateGoals.GalaName or Adverts or Debt.Interest || l.amount < 0 && cards.Contains(l.why);
        static readonly HashSet<string> cards = CardTitles();
        static HashSet<string> CardTitles() { var all = new HashSet<string>(); foreach (var t in EventTexts.All) if (!t.instant) all.Add(t.title); return all; }

        /// Aynı nedenin satırları birleşir. Birbirini götüren satır (al, geri al) silinir.
        internal void Write(Stat s, float amount, string why, bool day)
        {
            var l = lines.Find(x => x.stat == s && x.day == day && x.why == why);
            if (l == null) lines.Add(l = new ReportLine { stat = s, why = why, day = day });
            l.amount += amount; l.times++;
            if (day && Math.Abs(l.amount) < .001f) lines.Remove(l);
        }
    }
}
