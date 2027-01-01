using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Borcun ve yeraltı olaylarının bütün sayıları. Denge işi (#343) burayı ayarlar.
    public static class DebtNumbers
    {
        // ---------- banka ve tefeci (BALANCE bölüm 8) ----------
        public const float BankRate = .1f, SharkRate = .3f;
        public const int BankNights = 7, SharkNights = 5;
        /// Üst üste bu kadar kaçan taksit haciz demektir.
        public const int Misses = 3;
        /// Ekip kararı (#420): borç bu kadar gerçek saniye içinde kapatılırsa faiz alınmaz.
        public const float FreeSeconds = 60;

        // ---------- kredi notu ve banka limiti (BALANCE 8.1) ----------
        public const int Score = 50, OnTime = 2, Missed = -6;
        public const float LimitShare = .5f, ScoreBase = .5f;
        /// Öneri: kahvehane (ön cephe) alınınca limit bu kadar büyür.
        public const float FrontTimes = 1.25f;
        /// Limit ve hazır tutarlar bunun katıdır.
        public const int Round = 50;
        /// Öneri: tefecinin hazır tutarları ve mekâna göre çarpanı.
        public static readonly int[] SharkOffers = { 500, 1000, 2500, 5000 };
        public static readonly int[] SharkByTier = { 1, 3, 8 };

        // ---------- 7.1 harç (öneri) ----------
        /// Mekâna göre. 2. ve 3. mekânda gecelik kârın yaklaşık beşte biri (#439).
        public static readonly int[] Protection = { 180, 800, 2200 };
        public const float Haggle = .2f, HagglePerReputation = .007f, HaggleMost = .9f;
        /// Pazarlık tutmazsa harç bu kadar artar (#418).
        public const float HaggleFine = .5f;
        public const int FightHeat = 6, FightLoyalty = 1;

        // ---------- 7.2 tefecinin adamları (öneri) ----------
        public const float MoreTime = .1f;
        /// Öneri (#835): gecikmiş borç için tek el. Kazanınca silinir, kaybedince yarısı kadar büyür: ortalama ödenen 0,7 × 1,5 = 1,05 kat.
        /// %33 olsaydı bedava, üstü kârlı olurdu. Oyun boyunca en çok iki el.
        public const float HandChance = .3f, HandGrowth = .5f;
        public const int Hands = 2;
        public const int BrawlHeat = 8, BrawlSatisfaction = 8;

        // ---------- 7.3 kara para (öneri) ----------
        /// Mekâna göre, 2. mekândan gelir. İki mekânda da gecelik kârın beşte ikisi kadar (#742) ve o mekânın en ucuz rüşvetinden az.
        public static readonly int[] Dirty = { 1500, 1500, 3500 };
        public const int DirtyHeat = 20, DirtyTrust = 8;
        /// Isı 100'ü aşamaz: taşan her bu kadar ısı 1 itibar götürür (#742). Yoksa ısı zaten tavandayken para bedavaydı.
        public const float DirtySpill = 4;
        public static int DirtyReputation(float heat) => Mathf.CeilToInt(Mathf.Max(0, heat + DirtyHeat - 100) / DirtySpill);
        public const float DirtyLowTrust = 2, DirtyMidTrust = 1, DirtyHighTrust = .5f;
    }

    public enum Lender { Bank, Shark }

    /// Tek borç. left 0: borç yok.
    [Serializable]
    public class Loan
    {
        /// Kalan toplam, içindeki anapara, kalan taksit, üst üste kaçan.
        public int owed, principal, left, misses;
        /// Bu gece taksit istenmez.
        public bool grace;
        /// Son kaçan taksitin gecesi: tefecinin adamları ertesi sabah gelir.
        public int missedAt;
        /// Faizsiz kapatmak için kalan gerçek saniye. Kayda girer, oyunu açıp kapatmak süreyi yenilemez.
        public float free;
        /// Şimdi kapatmanın bedeli.
        public int Due => free > 0 ? principal : owed;
        /// Sıradaki ödeme. Son taksit kalanın hepsidir.
        public int Instalment => left <= 1 ? owed : Mathf.RoundToInt(owed / (float)left);
    }

    /// Banka ve tefeci borcu, taksit ve haciz. Ekransız çalışır; ekranı LoanView gösterir.
    public class Debt : GameSystem<Debt.Save>
    {
        [Serializable] public class Save { public Loan bank = new(), shark = new(); public int score = DebtNumbers.Score, paidOff; /* Rıza ile oynanan el (#835) */ public int hands; /* tefecinin son borcu ödenmeden nasıl bitti (#1365); boş: ödendi */ public string ended = ""; }
        public const string ByHand = "hand", BySmuggler = "smuggler", BySeizure = "seized";

        /// Game.Ending: borca yetmeyen haciz.
        public const string Ending = "debt";
        /// Para satırlarının adları. İlk ikisi anaparadır, kâra sayılmaz.
        public const string BankLoan = "Bank loan", SharkLoan = "Rıza’s loan", Interest = "Loan interest";
        /// Kaçan taksidin rapordaki cümlesi bununla başlar.
        public const string MissedNote = "Missed payment";

        static readonly Lender[] lenders = { Lender.Bank, Lender.Shark };

        /// Kira ve maaştan (40) önce; Events'ten (20) sonra: sabah kartını sıraya koyabilsin.
        public override int Order => 38;

        /// Bu sabah el konulan eşyalar ve gelenler. Kayda girmez.
        public List<string> TakenToday { get; } = new();
        public List<Lender> CameToday { get; } = new();
        /// Haciz oldu, penceresi daha gösterilmedi.
        public bool News;

        public Loan Of(Lender l) => l == Lender.Bank ? Data.bank : Data.shark;
        /// Borç ödenmeden silinir: Rıza ile el kazanıldı (#835) ya da kaçakçı kapattı. how: kariyer sayfası nasıl bittiğini yazar.
        public void Forgive(Lender l, string how = "") => Clear(l, how);
        /// Borcu sil.
        void Clear(Lender l, string how = "")
        {
            if (l == Lender.Shark && (how == "" || Data.shark.left > 0)) Data.ended = how;
            if (l == Lender.Bank) Data.bank = new Loan();
            else Data.shark = new Loan();
        }

        public static string Line(Lender l) => l == Lender.Bank ? BankLoan : SharkLoan;
        public static int Nights(Lender l) => l == Lender.Bank ? DebtNumbers.BankNights : DebtNumbers.SharkNights;
        public static float Rate(Lender l) => l == Lender.Bank ? DebtNumbers.BankRate : DebtNumbers.SharkRate;
        /// Alınan paraya karşılık ödenecek toplam.
        public static int Total(Lender l, int amount) => amount + Mathf.RoundToInt(amount * Rate(l));
        /// Bu tutarı alınca gecelik taksit.
        public static int PerNight(Lender l, int amount) => Mathf.RoundToInt(Total(l, amount) / (float)Nights(l));

        // ---------- banka limiti ----------
        /// Mekânın fiyatı ve içindeki eşyaların standart fiyatları.
        public int VenueValue => ValueOf(G.Venue);
        public static int ValueOf(VenueData v)
        {
            if (v == null) return 0;
            float value = VenueDefs.Of(v.tier)?.price ?? 0;
            foreach (var d in v.hall.items) value += ItemStats.Of(d.type) != null ? ItemStats.Price(d, v.tier) : Economy.Price(d);
            return Mathf.RoundToInt(value);
        }

        public int BankLimit
        {
            get
            {
                float limit = VenueValue * DebtNumbers.LimitShare * (DebtNumbers.ScoreBase + Data.score / 100f);
                if (Rooms.Has(RoomKind.Front)) limit *= DebtNumbers.FrontTimes;
                return Mathf.FloorToInt((limit + .01f) / DebtNumbers.Round) * DebtNumbers.Round;
            }
        }

        /// Dört hazır tutar. Banka limitin çeyrekleri, tefeci sabit tutarlar.
        public int[] Offers(Lender l)
        {
            if (l == Lender.Shark)
            {
                int times = DebtNumbers.SharkByTier[Mathf.Clamp(G.Venue?.tier ?? 1, 1, 3) - 1];
                return DebtNumbers.SharkOffers.Select(x => x * times).ToArray();
            }
            int limit = BankLimit;
            return Enumerable.Range(1, 4).Select(i => Mathf.RoundToInt(limit * i / 4f / DebtNumbers.Round) * DebtNumbers.Round)
                .Where(x => x > 0).Distinct().ToArray();
        }

        // ---------- almak ve kapatmak ----------
        /// null: alınabilir.
        public string WhyNot(Lender l, int amount)
        {
            if (G.Phase != Phase.Day || G.Venue == null) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (Of(l).left > 0) return "Pay this loan first";
            if (amount <= 0 || l == Lender.Bank && amount > BankLimit) return "Over your limit";
            return null;
        }

        public bool Borrow(Lender l, int amount)
        {
            if (WhyNot(l, amount) != null) return false;
            Lend(l, amount);
            G.Save();
            return true;
        }

        void Lend(Lender l, int amount)
        {
            var loan = Of(l);
            loan.principal = amount;
            loan.owed = Total(l, amount);
            loan.left = Nights(l);
            loan.free = DebtNumbers.FreeSeconds;
            G.Add(Stat.Cash, amount, Line(l));
        }

        /// Gece acil borç (6.4 jackpot): Rıza'nın kapısı her saat açıktır, ilk taksit yarın gece.
        public bool BorrowTonight(int amount)
        {
            if (amount <= 0 || Of(Lender.Shark).left > 0) return false;
            Lend(Lender.Shark, amount);
            Data.shark.grace = true;
            return true;
        }

        /// Yalnız gündüz, kalanın hepsi.
        public bool PayOff(Lender l)
        {
            var loan = Of(l);
            if (G.Phase != Phase.Day || loan.left == 0 || G.Cash < loan.Due) return false;
            // hiç taksit ödenmeden kapanan borç nota sayılmaz: alıp aynı gün kapatarak not şişirilmesin (#687)
            bool carried = loan.left < Nights(l);
            loan.owed = loan.Due;
            Money(l, loan.owed);
            Clear(l);
            if (l == Lender.Bank && carried && Data.paidOff != G.Night)
            {
                Data.paidOff = G.Night;
                if (Scored(DebtNumbers.OnTime)) G.Core.today.good.Add($"Bank loan paid off. Credit score {Data.score} of 100.");
            }
            G.Save();
            return true;
        }

        /// Gerçek zaman geçti: faizsiz süre azalır. Oyun duraklamışken çağrılmaz (LoanView).
        public void Wait(float seconds)
        {
            bool over = false;
            foreach (var l in lenders)
            {
                var loan = Of(l);
                if (loan.left == 0 || loan.free <= 0) continue;
                loan.free = Mathf.Max(0, loan.free - seconds);
                over |= loan.free <= 0;
            }
            if (over) G.Save();
        }

        /// Sıradaki taksidi kasadan alır.
        internal void Pay(Lender l)
        {
            var loan = Of(l);
            if (loan.left == 0) return;
            Money(l, loan.Instalment);
            loan.misses = 0;
            loan.free = 0; // ilk taksit faiziyle ödendi
            if (--loan.left <= 0 || loan.owed <= 0) Clear(l);
        }

        /// Ödenen para iki satırdır: anapara payı borcun adıyla, faiz payı ayrı.
        void Money(Lender l, int pay)
        {
            var loan = Of(l);
            int part = pay >= loan.owed ? loan.principal : Mathf.Min(loan.principal, Mathf.RoundToInt(loan.principal * (float)pay / loan.owed));
            loan.owed -= pay;
            loan.principal -= part;
            G.Add(Stat.Cash, -part, Line(l));
            G.Add(Stat.Cash, part - pay, Interest);
        }

        void Miss(Lender l, NightReport report)
        {
            var loan = Of(l);
            loan.misses++;
            loan.free = 0;
            loan.missedAt = G.Night;
            string score = l == Lender.Bank && Scored(DebtNumbers.Missed) ? $" Credit score {Data.score} of 100." : "";
            string who = l == Lender.Bank ? "the bank" : "Rıza";
            report.notes.Add($"{MissedNote}: {who}, {loan.misses} of {DebtNumbers.Misses} in a row."
                + (loan.misses >= DebtNumbers.Misses ? " One last night, then game over." : "") + score);
        }

        /// Kredi notu değişir. false: zaten uçtaydı. Yeni not gece raporuna yazılır (#591).
        bool Scored(int change)
        {
            int old = Data.score;
            Data.score = Mathf.Clamp(old + change, 0, 100);
            return Data.score != old;
        }

        // ---------- akış ----------
        public override void NewGame() => Forget();
        public override void Loaded() => Forget();
        void Forget()
        {
            TakenToday.Clear();
            CameToday.Clear();
            News = false;
        }

        /// Bu gece kasadan istenecek taksitler, ikisi birlikte. Kapıdaki gider bunu da sayar (#1139).
        public int Tonight => lenders.Sum(DueTonight);
        /// Bu gece istenecek para: bir taksit, son gecede borcun hepsi (#1159).
        public int DueTonight(Lender l) => Of(l) is var x && x.left == 0 ? 0 : G.FinalNight ? x.owed : x.grace ? 0 : x.Instalment;

        /// Son gecede taksit istenmez, kaçmış da sayılmaz: borcun hepsini NightDone alır (#1233).
        public override void NightEnd(NightReport report)
        {
            if (G.FinalNight) return;
            foreach (var l in lenders)
            {
                var loan = Of(l);
                if (loan.left == 0) continue;
                if (loan.grace) loan.grace = false;
                else if (G.Cash < loan.Instalment) Miss(l, report);
                else
                {
                    Pay(l);
                    if (l == Lender.Bank && Scored(DebtNumbers.OnTime)) report.good.Add($"Bank paid on time. Credit score {Data.score} of 100.");
                }
            }
        }

        /// Son gecede kalan borç kasadan zorunlu alınır, kasa eksiye düşebilir (#1159). Üç taksidi kaçanı haciz çözer.
        public override void NightDone(NightReport report)
        {
            if (!G.FinalNight) return;
            foreach (var l in lenders)
            {
                var loan = Of(l);
                if (loan.left == 0 || loan.misses >= DebtNumbers.Misses) continue;
                bool afforded = G.Cash >= loan.owed;
                report.notes.Add($"Last night: you paid {(l == Lender.Bank ? "the bank" : "Rıza")} the last {Lang.Money(loan.owed)}.");
                Money(l, loan.owed);
                Clear(l);
                if (afforded && l == Lender.Bank && Scored(DebtNumbers.OnTime)) report.good.Add($"Bank paid on time. Credit score {Data.score} of 100.");
            }
        }

        public override void DayStart()
        {
            Forget();
            if (Seize()) return;
            var shark = Data.shark;
            if (shark.left > 0 && shark.misses > 0 && shark.missedAt == G.Night - 1) G.Find<Events>()?.Data.waiting.Add("7.2");
        }

        // ---------- haciz ----------
        /// 60. gecenin kapanışında bekleyen haczi işletir (#669).
        internal bool ResolveSeizure() { Forget(); return Seize(); }

        /// Üç taksidi kaçan borçlar için eşyalar alınır. true: bu sabah biri geldi.
        bool Seize()
        {
            if (G.Venue == null) return false;
            foreach (var l in lenders)
                if (Of(l).left > 0 && Of(l).misses >= DebtNumbers.Misses)
                {
                    Seize(l);
                    if (G.Ending != null) break;
                }
            return CameToday.Count > 0;
        }

        /// En pahalıdan başlar, borç kapanınca durur. Kasaya para girmez.
        void Seize(Lender l)
        {
            CameToday.Add(l);
            News = true;
            var hall = G.Venue.hall;
            float owed = Of(l).owed;
            bool game = false;

            var order = hall.items.Concat(hall.box).Where(d => Economy.Worth(d) > 0).OrderByDescending(Economy.Worth).ThenBy(d => d.id).ToList();
            foreach (var d in order)
            {
                if (owed <= 0) break;
                if (!hall.items.Contains(d) && !hall.box.Contains(d)) continue; // taşıyıcısıyla birlikte gitmiş
                foreach (var x in Take(d))
                {
                    owed -= Economy.Worth(x);
                    TakenToday.Add(Lang.T(Catalog.Get(x.type).name));
                    game |= HouseEdge.Of(x.type) != null;
                }
            }
            Clear(l, BySeizure);
            if (owed > 0 || game && !hall.items.Concat(hall.box).Any(d => HouseEdge.Of(d.type) != null)) G.GameOver(Ending);
        }

        /// Eşyayı ve üstünde asılı olanları salondan bedelsiz çıkarır.
        List<ItemData> Take(ItemData d)
        {
            var hall = G.Venue.hall;
            var gone = hall.items.Where(i => i.id == d.id || i.host == d.id && Catalog.Get(i.type).wall).ToList();
            var shop = G.Find<Shop>();
            if (hall.box.Contains(d)) gone = new List<ItemData> { d }; // kutu da hacizden kaçırmaz (#974)
            foreach (var x in gone) shop?.Forget(x.id);
            if (hall.box.Remove(d)) { if (World.I && World.I.data == hall) World.I.ClearUndo(); return gone; }
            if (World.I && World.I.data == hall)
            {
                if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
                World.I.Remove(d.id);
                World.I.ClearUndo(); // geri alma eşyayı geri getirmesin
            }
            else hall.items.RemoveAll(gone.Contains);
            return gone;
        }

        // ---------- ekran ve deneme ----------
        internal LoanView view;
        /// Borç penceresi. Ekran yoksa bir şey olmaz.
        public void OpenWindow() { if (view) view.Open(); }

        public override void BuildUI(TycoonHud hud) => LoanView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            foreach (var l in lenders)
            {
                var lender = l;
                m.Button($"Borrow from {(lender == Lender.Bank ? "the bank" : "Rıza")}", () =>
                {
                    var offers = Offers(lender);
                    int amount = offers.Length > 1 ? offers[1] : offers.FirstOrDefault();
                    if (!Borrow(lender, amount)) Hud.I.Toast(WhyNot(lender, amount));
                });
            }
            m.Button("Miss a payment", () =>
            {
                foreach (var l in lenders)
                    if (Of(l).left > 0 && Of(l).misses < DebtNumbers.Misses - 1) Miss(l, G.Core.today);
            });
            m.Button("Seizure now", () =>
            {
                if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; }
                if (Data.bank.left == 0 && Data.shark.left == 0) Borrow(Lender.Shark, Offers(Lender.Shark)[0]);
                Forget();
                foreach (var l in lenders)
                    if (Of(l).left > 0) Of(l).misses = DebtNumbers.Misses;
                Seize();
                G.Save();
            });
            m.Row("Credit score", () => Data.score.ToString(),
                ("−", () => Data.score = Mathf.Max(0, Data.score - 10)), ("+", () => Data.score = Mathf.Min(100, Data.score + 10)));
        }
    }
}
