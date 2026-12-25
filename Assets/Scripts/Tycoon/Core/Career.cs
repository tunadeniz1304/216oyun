using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Casino.Tycoon
{
    /// Kartlardaki seçimlerin gösterdiği huylar.
    public enum Trait { Fair, Generous, Careful, Bold, Greedy }

    /// Kariyer özetinin sayıları ve yazıları.
    public static class CareerNumbers
    {
        /// Bundan az seçimle kimseye huy yakıştırılmaz.
        public const int FewChoices = 3;
        /// Müşteri güveni yüksekse adile, düşükse açgözlüye bu kadar seçim eklenir (MASTER: özet, güvenin nasıl kazanıldığını yazar).
        public const float TrustWeight = 3;
        /// Az görülmüş huy tek seçimle öne geçmesin.
        public const float Doubt = 2;

        /// Hangi seçenek hangi huyu gösterir? Yeni kart yazan satırını buraya ekler, CareerTests eksik olanı söyler.
        /// 5.4 yok: baskında seçen değil, kurtulan vardır.
        public static readonly (string card, string option, Trait trait)[] Choices =
        {
            ("1.3", "police", Trait.Careful), ("1.3", "pay", Trait.Generous), ("1.3", "ban", Trait.Bold),
            ("2.6", "soundproof", Trait.Fair), ("2.6", "gift", Trait.Generous), ("2.6", "ignore", Trait.Bold),
            ("2.8", "accept", Trait.Careful), ("2.8", "haggle", Trait.Bold), ("2.8", "buy", Trait.Bold),
            ("3.1", "accept", Trait.Generous), ("3.1", "bonus", Trait.Generous), ("3.1", "refuse", Trait.Greedy),
            ("3.2", "fire", Trait.Bold), ("3.2", "raise", Trait.Generous), ("3.2", "ignore", Trait.Careful), ("3.2", "police", Trait.Fair),
            ("3.3", "both", Trait.Bold), ("3.3", "warn", Trait.Careful),
            ("3.4", "apologise", Trait.Fair), ("3.4", "back", Trait.Bold), ("3.4", "fire", Trait.Fair),
            ("3.5", "give", Trait.Generous), ("3.5", "refuse", Trait.Greedy),
            ("5.1", "pay", Trait.Careful), ("5.1", "refuse", Trait.Bold),
            ("5.3", "close", Trait.Careful), ("5.3", "pay", Trait.Careful), ("5.3", "risk", Trait.Bold),
            ("5.5", "books", Trait.Fair), ("5.5", "fine", Trait.Fair), ("5.5", "bribe", Trait.Greedy),
            ("6.1", "play", Trait.Greedy), ("6.1", "refuse", Trait.Fair), ("6.1", "job", Trait.Generous),
            ("6.4", "borrow", Trait.Fair), ("6.4", "broken", Trait.Greedy), ("6.4", "instalments", Trait.Careful),
            ("6.5", "vip", Trait.Generous), ("6.5", "leak", Trait.Greedy), ("6.5", "normal", Trait.Fair),
            ("6.6", "accept", Trait.Bold), ("6.6", "refuse", Trait.Careful),
            ("6.7", "discount", Trait.Generous), ("6.7", "edge", Trait.Greedy),
            ("7.1", "pay", Trait.Careful), ("7.1", "haggle", Trait.Bold), ("7.1", "resist", Trait.Bold),
            ("7.2", "pay", Trait.Fair), ("7.2", "wait", Trait.Careful), ("7.2", "bouncer", Trait.Bold),
            ("7.3", "accept", Trait.Greedy), ("7.3", "refuse", Trait.Fair),
            ("8.1", "cut", Trait.Generous), ("8.1", "advertise", Trait.Fair), ("8.1", "sabotage", Trait.Greedy),
            ("8.2", "notice", Trait.Fair), ("8.2", "rumour", Trait.Bold), ("8.2", "ignore", Trait.Careful),
            ("8.3", "counter", Trait.Generous), ("8.3", "let", Trait.Careful), ("8.3", "threaten", Trait.Bold),
            ("8.4", "accept", Trait.Bold), ("8.4", "pass", Trait.Careful),
            ("8.5", "treat", Trait.Generous), ("8.5", "ignore", Trait.Careful),
            ("8.6", "open", Trait.Bold), ("8.6", "quiet", Trait.Careful),
            ("8.7", "show", Trait.Generous), ("8.7", "ignore", Trait.Careful),
            ("9.1", "screen", Trait.Generous), ("9.1", "accept", Trait.Careful),
            ("9.2", "interview", Trait.Bold), ("9.2", "silence", Trait.Careful), ("9.2", "door", Trait.Fair),
            ("9.3", "pay", Trait.Generous), ("9.3", "refuse", Trait.Careful),
            ("9.4", "pay", Trait.Generous), ("9.4", "refuse", Trait.Greedy),
            ("9.6", "deal", Trait.Careful), ("9.6", "shuttle", Trait.Generous),
            ("10.1", "hang", Trait.Fair), ("10.1", "keep", Trait.Generous), ("10.1", "sell", Trait.Greedy),
            ("10.2", "chair", Trait.Generous), ("10.2", "listen", Trait.Fair), ("10.2", "play", Trait.Greedy),
            ("10.3", "give", Trait.Generous), ("10.3", "frame", Trait.Bold), ("10.3", "leave", Trait.Careful),
        };

        public static Trait? Of(string card, string option)
        {
            foreach (var c in Choices) if (c.card == card && c.option == option) return c.trait;
            return null;
        }

        /// Kara Necmi'nin patron için dediği. null: tanıyacak kadar seçim görmedi.
        public static (string name, string words) Boss(Trait? t) => t switch
        {
            Trait.Fair => ("A fair boss", "You paid what you owed, boss. People here remember that longer than money."),
            Trait.Generous => ("A generous boss", "Everyone near you ate well, boss. The till complained, and you let it."),
            Trait.Careful => ("A careful boss", "You looked twice before every step, boss. The brave ones are only in my stories."),
            Trait.Bold => ("A bold boss", "You never asked how deep the water was, boss. You just jumped."),
            Trait.Greedy => ("A greedy boss", "You counted every coin in every pocket, boss. Most pockets were not yours."),
            _ => ("A new face", "The city had no time to learn who you are, boss."),
        };
    }

    /// Unutulmayacak bir gece.
    [Serializable] public class Moment { public string key; public int night; }

    /// Oyun boyunca kariyer özetinin sayaçlarını tutar: kartlardaki seçimler ve büyük anların geceleri.
    /// Özet her oyun sonunda açılır (60. gece, baskın, haciz), oyun kayıtta kalır ve özet oradan yeniden görülür.
    public class CareerBook : GameSystem<CareerBook.Save>
    {
        [Serializable] public class Save { public List<Moment> moments = new(); }

        public const string Raid = "raid";
        /// Bu mekânda atlatılan ilk baskın: "raid-3".
        public static string RaidIn(int tier) => "raid-" + tier;
        /// Mekânın kapılarını ilk açış: "open-2".
        public static string Opening(int tier) => "open-" + tier;

        /// Polis (30) ve borçtan (38) sonra: oyunu bitiren baskın "atlatıldı" diye yazılmasın.
        public override int Order => 70;

        // ---------- seçimler ----------
        static string PickedKey(Trait t) => "picked " + t;
        static string OfferedKey(Trait t) => "offered " + t;
        public int Picked(Trait t) => G.CountOf(PickedKey(t));
        /// Bu huyu gösterebileceği kaç kart geldi?
        public int Offered(Trait t) => G.CountOf(OfferedKey(t));

        /// Tek seçim. offered: açık seçeneklerin huyları. Hepsi aynıysa seçim yapılmamıştır.
        public void Count(List<Trait> offered, Trait picked)
        {
            var kinds = offered.Distinct().ToList();
            if (kinds.Count < 2) return;
            foreach (var t in kinds) G.Count(OfferedKey(t));
            G.Count(PickedKey(picked));
        }

        void Chose(OpenCard card, string option)
        {
            string id = card.what.Id;
            if (CareerNumbers.Of(id, option) is not { } picked) return;
            var open = CareerNumbers.Choices.Where(c => c.card == id);
            // "kim?" sorulurken listede kişiler vardır, kartın kendi seçenekleri değil
            if (card.asking == null) open = open.Where(c => card.choices.Exists(x => x.key == c.option && x.why == null));
            Count(open.Select(c => c.trait).ToList(), picked);
        }

        /// Patronun huyu. Kartlarda her huy aynı sıklıkta çıkmaz; o yüzden kaç kez seçtiğine değil, önüne gelince ne kadarını seçtiğine bakılır.
        public Trait? Nature
        {
            get
            {
                var known = Known.ToList();
                return known.Sum(Picked) < CareerNumbers.FewChoices ? null : known[0];
            }
        }
        /// Huylar, en belirgin olandan başlar.
        public IEnumerable<Trait> Known => ((Trait[])Enum.GetValues(typeof(Trait))).OrderByDescending(Share).ThenByDescending(Picked);

        float Share(Trait t)
        {
            bool trusted = t == Trait.Fair && G.Trust == TrustLevel.High || t == Trait.Greedy && G.Trust == TrustLevel.Low;
            float more = trusted && Picked(t) > 0 ? CareerNumbers.TrustWeight : 0; // güven teraziyi eğer, seçilmemiş huyu yakıştırmaz
            return (Picked(t) + more) / (Offered(t) + more + CareerNumbers.Doubt);
        }

        // ---------- büyük anlar ----------
        /// Bir kez yazılır: ilk olduğu gece kalır.
        public void Remember(string key, int night)
        {
            if (!Data.moments.Exists(m => m.key == key)) Data.moments.Add(new Moment { key = key, night = night });
        }
        /// 0: olmadı ya da bu kayıttan önce oldu.
        public int NightOf(string key) => Data.moments.Find(m => m.key == key)?.night ?? 0;

        // ---------- akış ----------
        Game watched;
        int raids; // gece başlarken gelmiş baskın sayısı

        public override void NewGame() => Begin(); // bu sistemden önceki kayıt da buradan gelir
        public override void Loaded() => Begin();
        void Begin()
        {
            Watch();
            AddButton();
        }

        void Watch()
        {
            if (watched == G) return;
            watched = G;
            if (G.Find<Events>() is { } events) events.Picked += Chose;
            if (G.Find<Goals>() is { } goals) goals.Reached += goal => Remember(goal.key, G.Night);
        }

        public override void DayStart() => AddButton();

        public override void NightStart()
        {
            raids = G.CountOf(Police.Counter);
            if (G.Venue is { } v) Remember(Opening(v.tier), v.opened > 0 ? v.opened : G.Night);
        }

        public override void NightEnd(NightReport report)
        {
            if (G.CountOf(Police.Counter) <= raids) return;
            Remember(Raid, G.Night);
            if (G.Venue is { } v) Remember(RaidIn(v.tier), G.Night);
        }

        // ---------- ekran ve deneme ----------
        TycoonHud hud;
        bool button;

        public override void BuildUI(TycoonHud hud) => this.hud = hud;

        public override bool DrawPage(Phase phase, UnityEngine.UIElements.VisualElement page)
        {
            if (phase != Phase.Over) return false;
            CareerPage.Draw(page, new CareerSheet(G), G);
            return true;
        }

        /// 60 geceden sonra özet sol menüde durur, istenince yeniden açılır.
        void AddButton()
        {
            if (hud == null || button || !G.Core.endless) return;
            button = true;
            hud.MenuButton(Ico.Badge, "Career", Open);
        }
        void Open() => CareerPage.Open(hud, new CareerSheet(G));

        public override void Dev(DevMenu m)
        {
            m.Button($"Go to night {Tuning.Nights}", () =>
            {
                if (G.Phase != Phase.Day || G.Night >= Tuning.Nights) Hud.I.Toast("Only by day, before the last night");
                else JumpTo(Tuning.Nights);
            });
            m.Button("Career so far", () => { if (G.Phase == Phase.Day) Open(); else Hud.I.Toast("Only by day"); });
            m.Row("Try again", () => G.Core.retried ? "used" : "not used");
            m.Button("Lose to a raid", () => { if (G.Phase == Phase.Day) { m.Toggle(); G.GameOver(Police.Ending); } else Hud.I.Toast("Only by day"); });
            m.Row("Save slot", () => $"Slot {Saves.ActiveSlot}",
                ("1", () => Saves.ActiveSlot = 1), ("2", () => Saves.ActiveSlot = 2), ("3", () => Saves.ActiveSlot = 3));
            m.Row("Save write error", () => Saves.FailWrite != null ? "blocked" : "normal",
                ("Toggle", () => Saves.FailWrite = Saves.FailWrite == null ? _ => true : null));
            m.Button("Show return summary", () => { m.Toggle(); SaveUI.ShowReturnSummary(ReturnSummary.Build(G)); });
            m.Button($"Night {Tuning.Nights} + 3rd missed debt", () =>
            {
                if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; }
                JumpTo(Tuning.Nights);
                if (G.Find<Debt>() is { } debt)
                {
                    if (debt.Data.shark.left == 0) debt.Borrow(Lender.Shark, debt.Offers(Lender.Shark)[0]);
                    debt.Data.shark.misses = DebtNumbers.Misses - 1;
                    debt.Data.shark.grace = false;
                }
                G.Set(Stat.Cash, 0, "Dev menu");
                G.Save();
                Hud.I.Toast("Skip this night to trigger night 60 seizure", true);
            });
            foreach (Trait t in Enum.GetValues(typeof(Trait)))
            {
                var trait = t;
                m.Row(t.ToString(), () => $"{Picked(trait)} / {Offered(trait)}",
                    ("−", () => { if (Picked(trait) > 0) { G.Count(PickedKey(trait), -1); G.Count(OfferedKey(trait), -1); } }),
                    ("+", () => { G.Count(PickedKey(trait)); G.Count(OfferedKey(trait)); }));
            }
        }

        /// F1 menüsü: aradaki geceler hiç yaşanmamış olur.
        public void JumpTo(int night)
        {
            G.Core.night = G.Core.startedDay = G.Core.today.night = night;
            G.Save();
        }
    }

    /// Özetin yazıları. Ekrandan bağımsızdır, testte de çalışır.
    public class CareerSheet
    {
        public readonly string title, boss, words, choices, moment;
        /// Oyun neden bitti? null: sürüyor.
        public readonly string reason;
        /// 0: gecesi bilinmiyor.
        public readonly int momentNight;
        public readonly int night, profit;
        public readonly bool lost;
        public readonly List<(string name, string value)> venues = new(), money = new(), city = new(), numbers = new();

        public CareerSheet(Game g)
        {
            var book = g.Find<CareerBook>();
            var career = g.Core.career;
            night = g.Night;
            profit = career.profit;
            title = g.Find<Goals>()?.Title ?? VenueDefs.Of(g.Venue?.tier ?? 1).title;
            reason = Reason(g.Ending);
            if (g.Ending == Game.NightsDone && g.Find<Debt>() is { } seized && seized.TakenToday.Count > 0)
                reason += $" Creditors took {string.Join(", ", seized.TakenToday)} to settle your debt.";
            lost = g.Ending != null && g.Ending != Game.NightsDone;

            (boss, words) = CareerNumbers.Boss(book?.Nature);
            choices = Choices(book);
            (moment, momentNight) = Biggest(g, book);

            Venues(g);
            Money(g, career);
            City(g);
            numbers.Add(("Guests", Many(g.CountOf("guests"))));
            numbers.Add(("Big wins paid", Many(g.CountOf("big wins"))));
            numbers.Add(("Fights", Many(g.CountOf("fights"))));
            numbers.Add(("Raids", Many(g.CountOf(Police.Counter))));
        }

        /// Ana menüdeki satır. Kaybedilen oyun sürmez, özeti açılır.
        public static string MenuLine(SaveFile f) =>
            string.IsNullOrEmpty(f.core.ending) || f.core.ending == Game.NightsDone ? $"Continue, night {f.core.night}" : $"How it ended, night {f.core.night}";

        static string Reason(string ending) => ending switch
        {
            null => null,
            Game.NightsDone => $"{Tuning.Nights} nights, and the doors are still open.",
            Police.Ending => "The police raided your place and sealed the door.",
            Debt.Ending => "Your debts took everything that could have paid them back.",
            _ => "It is over."
        };

        static string Many(int n) => n.ToString("N0", CultureInfo.InvariantCulture);

        /// "Generous 6 of 6, fair 7 of 12": patronun bilindiği huydan başlar, kaç fırsattan kaçında seçildiğini yazar.
        static string Choices(CareerBook book)
        {
            if (book == null) return null;
            var list = book.Known.Where(t => book.Picked(t) > 0).Select(t => $"{t} {book.Picked(t)} of {book.Offered(t)}").ToList();
            for (int i = 1; i < list.Count; i++) list[i] = list[i].ToLowerInvariant();
            return list.Count > 0 ? string.Join(", ", list) : null;
        }

        /// En büyükten küçüğe bakılır, ilk olan yazılır. Balina ve kumarhanedeki baskın ancak kumarhane açıldıktan sonra olur,
        /// o yüzden açılışın üstündedirler: altında dursalar hiç sıra gelmezdi (#542).
        static (string, int) Biggest(Game g, CareerBook book)
        {
            int Night(string key) => book?.NightOf(key) ?? 0;
            bool Done(string goal) => g.Find<Goals>()?.IsDone(goal) == true;
            bool Opened(int tier) => Night(CareerBook.Opening(tier)) > 0 || g.Venue?.tier == tier && g.Venue.opened > 0 || g.Core.past.Exists(v => v.tier == tier && v.opened > 0);
            (string, int) Doors(int tier) => ($"You opened the {VenueDefs.Of(tier).name.ToLowerInvariant()}", Night(CareerBook.Opening(tier)));

            // eski kayıtta baskının yalnız gecesi yazar: kumarhane açıldıktan sonraysa oradadır
            int casino = Night(CareerBook.Opening(3)), first = Night(CareerBook.Raid);
            int big = Night(CareerBook.RaidIn(3)) is var there and > 0 ? there : casino > 0 && first >= casino ? first : 0;

            var best = g.Core.career;
            if (Done(Goals.NumberOne)) return ("You became number one in the city", Night(Goals.NumberOne));
            if (Done(Goals.FirstWhale)) return ("Your first whale sat down to play", Night(Goals.FirstWhale));
            if (big > 0) return ("You walked away from a raid on your casino", big);
            if (Opened(3)) return Doors(3);
            if (Night(CareerBook.Raid) > 0) return ("You walked away from a police raid", Night(CareerBook.Raid));
            if (Opened(2)) return Doors(2);
            if (best.bestNight > 0) return ($"You made {Lang.Money(best.bestNight)} in one night", best.bestNightNo);
            return ("You opened your doors for the first time", 1);
        }

        void Venues(Game g)
        {
            var old = g.Find<OldVenues>();
            string now = g.Ending switch { Police.Ending => "Sealed", Debt.Ending => "Seized", _ => "Your place" };
            for (int tier = 1; tier <= 3; tier++)
            {
                if (g.Venue?.tier == tier) venues.Add((g.Venue.name, now));
                else if (old?.Status(tier) is { } status) venues.Add((VenueDefs.Of(tier).name, status));
                else if (g.Core.past.Exists(v => v.tier == tier)) venues.Add((VenueDefs.Of(tier).name, "Closed"));
            }
        }

        void Money(Game g, Career career)
        {
            if (career.bestNightNo > 0) money.Add(($"Best night (night {career.bestNightNo})", Lang.Money(career.bestNight)));
            money.Add(("Cash", Lang.Money(g.Cash)));
            int worth = g.Core.past.Sum(Debt.ValueOf) + Debt.ValueOf(g.Venue);
            if (worth > 0) money.Add((lost ? "Your venues were worth" : "Your venues are worth", Lang.Money(worth)));
            if (g.Find<Debt>() is { } debt && debt.Data.bank.owed + debt.Data.shark.owed is var owed and > 0) money.Add(("Still owed", Lang.Money(owed)));
        }

        void City(Game g)
        {
            if (g.Find<Rivals>() is { } rivals) city.Add(("City ranking", $"{rivals.Standing} of {rivals.Data.list.Count + 1}"));
            city.Add(("Reputation", g.Get(Stat.Reputation).ToString("0")));
            city.Add(("Customer trust", $"{g.Trust} ({g.Get(Stat.Trust):0})"));
        }
    }
}
