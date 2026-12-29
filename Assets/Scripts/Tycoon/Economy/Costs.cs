using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Gecelik giderlerin sayıları. Denge işi (#343) burayı ayarlar.
    /// Maaşlar StaffTuning'de, odaların kirası RoomDefs'te, eşyaların elektriği ItemStats'ta, bakım fonu WearNumbers'ta durur.
    public static class CostNumbers
    {
        /// Öneri: mekânın kendi kirası, bir gecede. MASTER'daki $100'ı DECISIONS D-03 geçersiz saydı, yerine sayı yazılmadı.
        /// 1. mekân ölçülerek seçildi: tek Hi-Lo ve çırakla ilk gecenin ortanca kârı D-03'teki $20-60 arasında kalıyor. Hepsi #343 ve #391'de bot ile ayarlandı (docs/DENGE.md).
        /// #1162: 2. ve 3. mekân güncel kâra göre büyüdü ($200→$300, $1.000→$1.700; docs/DENGE.md #1010: $850/$4.122/$18.918). 1. mekân ilk gece kuralı için sabit.
        public static readonly int[] Rent = { 110, 300, 1700 };

        /// Kapı uyarısında sayılan büyük kazanç, bahsin kaç katı? Tablodan oynanan oyunlarda tablonun en büyüğü.
        /// Kendi kuralıyla oynananlarda: roket en geç 10 katta durdurulur, mayında en çok 8 kutu açılır.
        /// Video pokerde dörtlü (25). Royal (800) kırk bin elde bir gelir, sayılsaydı uyarı hiç kalkmazdı.
        public static float BigPay(HouseEdge.GameInfo game) => game.key switch
        {
            "videopoker" => MachineGames.Pays(PokerHand.Four, 0),
            "rocket" => 10,
            "mines" => 9,
            "plinko" => MachineGames.PlinkoPays[0],
            _ => GamePacks.Of(game.key)?.BigPay ?? game.wins.Max(w => w.pays)
        };

        /// Öneri (#1139): kasa en büyük kazancın bu katından azsa kapı uyarır. Tek kazanca yeten kasa, arka arkaya gelen kazançlara yetmiyor.
        public const float SafeWins = 1.5f;
    }

    /// Gece sonunun giderleri: kira, elektrik ve maaş. Bakım fonunu Wear, rüşvet ve haracı olaylar kendisi yazar; rapor hepsini beş satırda toplar.
    /// Kasa maaşlara yetmezse kasada kalan kadarı ödenir, yine de herkes küser. Kasa eksideyse sabah satacak bir şey varken kapılar açılmaz.
    public class Costs : GameSystem
    {
        public const string Rent = "Rent", Wages = "Wages", Power = "Electricity";
        /// Eksik ödenen maaşın rapordaki cümlesi de bununla başlar.
        public const string NotPaid = "Wages were not paid";

        /// Bakım fonundan (Wear), olaylardan (Events) ve borç taksidinden (Debt, 38) sonra: maaşa kalan para belli olsun.
        public override int Order => 40;

        LayoutData Hall => G.Venue?.hall;
        Staff People => G.Find<Staff>();

        // ---------- bu gece ne ödenecek ----------
        /// Mekânın ve odaların kirası birlikte. Ev sahibinin zammı ve muhasebecinin indirimi içinde.
        public int RentDue => G.Venue == null || BoatNight.Tonight ? 0 :
            Mathf.RoundToInt((CostNumbers.Rent[Mathf.Clamp(G.Venue.tier, 1, 3) - 1] + Rooms.Rent) * G.Value(Building.RentTimes) * G.Value(Mod.Costs));

        /// Çalışan eşyaların elektriği; bozuk ya da kapalı olan yakmaz.
        public int PowerDue
        {
            get
            {
                int sum = 0;
                if (Hall != null && !BoatNight.Tonight) foreach (var d in Hall.items) if (G.OutOfUse(d) == null) sum += ItemStats.Nightly(d);
                return Mathf.RoundToInt(sum * G.Value(Mod.Costs));
            }
        }

        /// Bu eşya çalıştığı bir gecede ne kadar yakar? Muhasebecinin indirimi içinde. Yakmıyorsa 0.
        public int PowerOf(ItemData d) => Mathf.RoundToInt(ItemStats.Nightly(d) * G.Value(Mod.Costs));

        /// Bu gece yakanlar türlerine göre, çoktan aza.
        public List<PowerLine> PowerUsers()
        {
            var list = new List<PowerLine>();
            if (Hall == null || BoatNight.Tonight) return list;
            foreach (var d in Hall.items)
            {
                int amount = G.OutOfUse(d) == null ? ItemStats.Nightly(d) : 0;
                if (amount <= 0) continue;
                var line = list.Find(x => x.type == d.type);
                if (line == null) list.Add(line = new PowerLine { type = d.type });
                line.count++;
                line.amount += amount;
            }
            float times = G.Value(Mod.Costs);
            foreach (var x in list) x.amount = Mathf.RoundToInt(x.amount * times);
            return list.OrderByDescending(x => x.amount).ToList();
        }

        public int WagesDue => People?.Wages ?? 0;

        /// Seçilen bakım fonu (Wear). Gece çıkan arızanın parası önceden bilinmez.
        public int UpkeepDue => G.Find<Wear>()?.FundTonight ?? 0;
        /// Bu gece istenecek borç taksitleri, banka ve tefeci birlikte. Raporda giderlerden ayrı durur (#1139).
        public int LoansDue => G.Find<Debt>()?.Tonight ?? 0;
        string Hotel => G.Find<CityNights>()?.Data.hotel;
        /// Otel servisinin gecelik tabanı (9.6). Taşınan turist başı bedel ve otelin payı gece sonunda belli olur.
        public int DealsDue => Hotel == CityNights.Shuttle ? CityTuning.Shuttle : 0;

        /// Bu gecenin giderlerinin dökümü: raporun beş gideri (#501, #539) ve borç varsa taksidi (#1139). Olağan gecede düğmede yalnız toplam yazar, bu üstüne gelince çıkar.
        /// Fon varsa son ikisi "other" diye toplanır. Otelin payı ve servisin yolcu parası önceden bilinmediği için adı yazılır.
        public string Bill
        {
            get
            {
                string loan = LoansDue > 0 ? $" + loan {Lang.Money(LoansDue)}" : "";
                if (BoatNight.Tonight) return $"No rent tonight. Wages {Lang.Money(WagesDue)}{loan}";
                if (Hotel == CityNights.Deal) return $"Costs tonight: {Lang.Money(Tonight)} and the hotel's share";
                if (Hotel == CityNights.Shuttle) return $"Costs tonight: {Lang.Money(Tonight)} and the shuttle's fares";
                int more = UpkeepDue + DealsDue + Service.FoodDue(G);
                return $"Rent {Lang.Money(RentDue)} + wages {Lang.Money(WagesDue)} + {(more > 0 ? "other" : "electricity")} {Lang.Money(PowerDue + more)}{loan} = {Lang.Money(Tonight)}";
            }
        }
        public int Tonight => RentDue + WagesDue + PowerDue + UpkeepDue + DealsDue + Service.FoodDue(G) + LoansDue;

        // ---------- kasa kazananı öder mi? ----------
        /// Bu gece bir masaya konabilecek en büyük bahis: gelenlerin en zengininin cebi × oyunun bahis payı. Açık oyun yoksa 0.
        /// Bahis çarpanları içindedir (#1161): afiş, evin tarzı ve sürdüğü sürece "Raise the limit". Balina sayılmaz: ödenemeyen kazancını 6.4 kartı sorar.
        public int BiggestBet => Biggest(_ => 1);
        /// Bu gece kasadan bir elde çıkabilecek büyük ödeme: en büyük bahis × oyunun büyük kazancı. Açık oyun yoksa 0.
        public int BiggestWin => Biggest(CostNumbers.BigPay);
        /// Kapının "Low cash" sınırı: kazananlar için kasada durması iyi olan para (#1139).
        public int SafeCash => Mathf.CeilToInt(BiggestWin * CostNumbers.SafeWins);

        int Biggest(System.Func<HouseEdge.GameInfo, float> pays)
        {
            if (Hall == null) return 0;
            bool boat = BoatNight.Tonight;
            float rich = 0, most = 0;
            foreach (var t in NightNumbers.Types) if (NightNumbers.Share(t, G.Venue.tier) > 0) rich = Mathf.Max(rich, t.maxBudget * t.risk);
            foreach (var d in boat && !G.OnBoat ? BoatNight.Items : Hall.items)
                if (HouseEdge.Of(d.type) is { } game && (boat || G.OutOfUse(d) == null)) most = Mathf.Max(most, game.stake * pays(game) * (VipRoom.Holds(d) ? NightNumbers.VipPocket : 1));
            return Mathf.CeilToInt(rich * most * BetTimes * NightNumbers.Pocket(G.Venue.tier, G.Get(Stat.Trust)));
        }

        /// Bahislerin şu anki çarpanı. Teknenin payı ancak binince Bets'e girer, gündüz burada eklenir.
        float BetTimes => G.Value(NightPoster.Bets) * (BoatNight.Tonight && !G.OnBoat ? BoatNumbers.Bets[G.Venue.tier - 1] : 1) *
            (G.Find<NightMoves>()?.Running == NightMove.Raise ? NightMoveNumbers.Raise : 1);

        /// Kasa bu gecenin en büyük bahsini bire bir bile ödeyemiyorsa kapı bir kere sorar, ikinci tık açar.
        public override string AskFirst()
        {
            if (G.Venue == null) return null;
            if (G.Cash <= 0) return "You have no cash to pay winners";
            int bet = BiggestBet;
            return G.Cash < bet ? $"Only {Lang.Money(G.Cash)} for winners, keep {Lang.Money(bet)}" : null;
        }

        public override void NightEnd(NightReport report)
        {
            // mekânın ve odaların kirası birlikte: oda kirası da borç taksidinden önce kesilmez (#687)
            G.Add(Stat.Cash, -RentDue, Rent);
            G.Add(Stat.Cash, -PowerDue, Power);
            report.power = PowerUsers();
            wagesLeft = wagesTonight = WagesDue;
            PayWages();
        }

        /// Bu gecenin maaşları ve daha ödenmeyen kısmı. Gece sonunda bir kerede başlar ve biter, kayda girmez.
        int wagesTonight, wagesLeft;

        /// Kalan maaşa kasada ne varsa verir: kasa bir dolar eksik diye bütün maaşlar bedavaya gelmesin.
        /// Geç hedef ve bahis ikramiyeleri maaştan sonra gelir, çünkü gecenin kârına bakarlar. Eksik kalan maaş onlar geldikçe tamamlanır (#687).
        internal void PayWages()
        {
            int paid = Mathf.Clamp(Mathf.FloorToInt(G.Cash), 0, wagesLeft);
            if (paid <= 0) return;
            wagesLeft -= paid;
            G.Add(Stat.Cash, -paid, Wages);
        }

        /// Gecenin bütün parası geldi. Maaş hâlâ eksikse çalışanlar şimdi küser.
        public override void NightDone(NightReport report)
        {
            if (lateMoney) G.Add(Stat.Cash, LateMoney, "Dev menu");
            lateMoney = false;
            PayWages();
            bool none = wagesLeft == wagesTonight;
            if (wagesLeft <= 0) return;
            wagesLeft = 0;
            var gone = People.Unpaid();
            report.notes.Add(NotPaid + (none ? "" : " in full") + ". Your people are less loyal.");
            if (gone != null) report.notes.Add(People.QuitText(gone));
        }

        // ---------- sabah kasa eksideyse ----------
        /// Kasa ekside ve gündüz: önce para bulunmalı.
        public bool Short => G.Phase == Phase.Day && G.Venue != null && G.Cash < 0;

        /// Bugün satılırsa kasaya girecek para. Dükkân kuralının aynısı: alındığı gün hepsi, sonra yarısı.
        public static int SalePrice(ItemData d) => Mathf.RoundToInt(Economy.Worth(d));

        /// Eksiyi kapatmak için satılabilecekler, en değerliden başlayarak. Çalışan son oyun listede yoktur: onsuz para kazanılmaz.
        public List<ItemData> ForSale
        {
            get
            {
                var list = new List<ItemData>();
                if (!Short) return list;
                foreach (var d in Hall.items) if (SalePrice(d) > 0 && !IsLastGame(d)) list.Add(d);
                foreach (var d in Hall.box) if (SalePrice(d) > 0 && !IsLastGame(d)) list.Add(d); // eşyayı kutuya saklamak kapıyı açmaz (#1160)
                list.Sort((a, b) => SalePrice(a) != SalePrice(b) ? SalePrice(b).CompareTo(SalePrice(a)) : a.id.CompareTo(b.id));
                return list;
            }
        }

        /// Bu gece oynanabilir mi? Krupiye tutmak bedavadır; bozuk ya da elektriksiz makineyi açmak ise para ister.
        bool Runs(ItemData d) => HouseEdge.Of(d.type) != null && (Staff.NeedsDealer(d) ? !Wear.IsBroken(d) : G.OutOfUse(d) == null);
        /// Salondakinin yerini yalnız salondaki oyun tutar; kutudaki, ancak ne salonda ne kutuda başka oyun varsa sondur.
        bool IsLastGame(ItemData d) => Runs(d) && !Hall.items.Exists(i => i.id != d.id && Runs(i)) && !(InBox(d) && Hall.box.Exists(i => i.id != d.id && Runs(i)));
        public bool InBox(ItemData d) => Hall.box.Exists(i => i.id == d.id);

        /// Eşyayı satar, parasını dükkân öder. Listede yoksa hiçbir şey olmaz.
        public bool Sell(ItemData d)
        {
            if (!ForSale.Exists(i => i.id == d.id)) return false;
            if (World.I && World.I.data == Hall)
            {
                if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
                if (InBox(d)) World.I.RemoveFromBox(d.id); else World.I.Remove(d.id); // salon değişince dükkân kasayı günceller
                return true;
            }
            Hall.items.RemoveAll(i => i.id == d.id); Hall.box.RemoveAll(i => i.id == d.id);
            G.Find<Shop>()?.Settle();
            return true;
        }

        /// Satılacak bir şey kalmadıysa kapılar eksi kasayla da açılır, oyun kilitlenmez.
        public override string WhyClosed() => Short && ForSale.Count > 0 ? "Your cash is below zero. Sell something or borrow" : null;

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => ShortView.Attach(hud, this, G);

        const int LateMoney = 5000;
        bool lateMoney;

        public override void Dev(DevMenu m)
        {
            m.Row("Costs tonight", () => $"{Lang.Money(RentDue)} + {Lang.Money(PowerDue)} + {Lang.Money(WagesDue)} + {Lang.Money(UpkeepDue)} + {Lang.Money(DealsDue)} + loan {Lang.Money(LoansDue)}");
            m.Row("Biggest bet and win", () => $"{Lang.Money(BiggestBet)}, {Lang.Money(BiggestWin)}, warns below {Lang.Money(SafeCash)}");
            m.Button("Cash below zero (−$500)", () => G.Set(Stat.Cash, -500, "Dev menu"));
            m.Button("A $5,000 bonus after wages tonight", () => lateMoney = true);
        }
    }
}
