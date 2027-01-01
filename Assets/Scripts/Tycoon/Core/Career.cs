using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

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
            ("6.4", "pay", Trait.Fair), ("6.4", "borrow", Trait.Fair), ("6.4", "broken", Trait.Greedy), ("6.4", "instalments", Trait.Careful), ("6.4", "onemore", Trait.Bold),
            ("6.5", "vip", Trait.Generous), ("6.5", "leak", Trait.Greedy), ("6.5", "normal", Trait.Fair),
            ("6.6", "accept", Trait.Bold), ("6.6", "refuse", Trait.Careful),
            ("6.7", "discount", Trait.Generous), ("6.7", "edge", Trait.Greedy),
            ("6.8", "accept", Trait.Greedy), ("6.8", "refuse", Trait.Fair),
            ("7.1", "pay", Trait.Careful), ("7.1", "haggle", Trait.Bold), ("7.1", "resist", Trait.Bold),
            ("7.2", "pay", Trait.Fair), ("7.2", "wait", Trait.Careful), ("7.2", "bouncer", Trait.Bold), ("7.2", "hand", Trait.Bold),
            ("7.3", "accept", Trait.Greedy), ("7.3", "refuse", Trait.Fair),
            ("8.1", "cut", Trait.Generous), ("8.1", "advertise", Trait.Fair), ("8.1", "sabotage", Trait.Greedy),
            ("8.2", "notice", Trait.Fair), ("8.2", "rumour", Trait.Bold), ("8.2", "prove", Trait.Bold), ("8.2", "ignore", Trait.Careful),
            ("8.3", "counter", Trait.Generous), ("8.3", "let", Trait.Careful), ("8.3", "threaten", Trait.Bold),
            ("8.4", "accept", Trait.Bold), ("8.4", "pass", Trait.Careful),
            ("8.5", "treat", Trait.Generous), ("8.5", "ignore", Trait.Careful),
            ("8.6", "open", Trait.Bold), ("8.6", "quiet", Trait.Careful),
            ("8.7", "show", Trait.Generous), ("8.7", "ignore", Trait.Careful),
            ("8.8", "wage", Trait.Greedy), ("8.8", "quiet", Trait.Bold), ("8.8", "leave", Trait.Fair),
            ("9.1", "screen", Trait.Generous), ("9.1", "accept", Trait.Careful), ("9.1", "book", Trait.Bold), ("9.1", "watch", Trait.Careful),
            ("9.2", "interview", Trait.Bold), ("9.2", "silence", Trait.Careful), ("9.2", "door", Trait.Fair),
            ("9.3", "pay", Trait.Generous), ("9.3", "refuse", Trait.Careful),
            ("9.4", "pay", Trait.Generous), ("9.4", "refuse", Trait.Greedy),
            ("9.6", "deal", Trait.Careful), ("9.6", "shuttle", Trait.Generous),
            ("9.8", "high", Trait.Bold), ("9.8", "full", Trait.Generous), ("9.8", "back", Trait.Careful),
            ("9.9", "city", Trait.Careful), ("9.9", "classic", Trait.Generous), ("9.9", "sport", Trait.Bold), ("9.9", "no", Trait.Careful),
            ("9.10", "lease", Trait.Careful), ("9.10", "no", Trait.Bold),
            ("10.1", "hang", Trait.Fair), ("10.1", "keep", Trait.Generous), ("10.1", "sell", Trait.Greedy),
            ("10.2", "chair", Trait.Generous), ("10.2", "listen", Trait.Fair), ("10.2", "play", Trait.Greedy),
            ("10.3", "give", Trait.Generous), ("10.3", "frame", Trait.Bold), ("10.3", "leave", Trait.Careful),
            ("8.9", "counter", Trait.Bold), ("8.9", "undercut", Trait.Fair), ("8.9", "weather", Trait.Careful),
            ("11.1", "accept", Trait.Bold), ("11.1", "vip", Trait.Careful), ("11.1", "decline", Trait.Careful),
            ("11.2", "double", Trait.Bold), ("11.2", "cap", Trait.Careful), ("11.2", "cut", Trait.Fair),
            ("11.3", "bribe", Trait.Greedy), ("11.3", "bluff", Trait.Bold), ("11.3", "close", Trait.Careful),
            ("12.1", "vip", Trait.Bold), ("12.1", "floor", Trait.Careful),
            ("12.2", "police", Trait.Careful), ("12.2", "thief", Trait.Bold),
            ("13.1", "coffee", Trait.Generous), ("13.1", "turnaway", Trait.Greedy),
            ("13.2", "protect", Trait.Generous), ("13.2", "fire", Trait.Careful),
            ("13.3", "welcome", Trait.Bold), ("13.3", "refuse", Trait.Careful),
            ("13.4", "accept", Trait.Greedy), ("13.4", "refuse", Trait.Fair),
            ("1.7", "pay", Trait.Fair), ("1.7", "comp", Trait.Generous), ("1.7", "stand", Trait.Bold),
            ("7.4", "armored", Trait.Careful), ("7.4", "keep", Trait.Bold),
            ("9.11", "host", Trait.Generous), ("9.11", "vip", Trait.Careful), ("9.11", "pass", Trait.Careful),
            ("9.12", "open", Trait.Bold), ("9.12", "quiet", Trait.Careful), ("9.12", "decline", Trait.Careful),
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
        [Serializable]
        public class Save
        {
            public List<Moment> moments = new();
            /// Geçen gecelerin özeti, en eskiden (#672).
            public List<NightPast> nights = new();
            /// Kazanılan rozetlerin anahtarları (Badges).
            public List<string> badges = new();
            /// Bu alanlar hangi geceden beri tutuluyor? 1: oyunun başından. 0: bu alandan önceki kayıt.
            public int since;
            /// Hiç borç alındı mı? riza: tefeciden alındı mı?
            public bool borrowed, riza;
            /// Verilen bütün rüşvetler; Haydar'ın aldıkları ve oyuncunun hayır dedikleri.
            public int bribes, haydarPaid, haydarRefused;
            /// Haydar'a son verilen cevap: Paid, Refused ya da boş.
            public string haydar = "";
            /// Baskın anında okunabilecek kararlar, gecesiyle: key "kart seçenek" (#836).
            public List<Moment> deeds = new();
            /// Veda gecesinin numarası (#942). 0: daha açılmadı. Oyun boyunca bir kez yazılır.
            public int lastCall;
        }

        // ---------- veda gecesi (#942) ----------
        /// 60 gece bitti ve veda gecesi daha oynanmadı.
        public bool CanLastCall => Data.lastCall == 0 && G.Phase == Phase.Over && G.Ending == Game.NightsDone;
        /// Bu gece veda gecesi mi?
        public bool LastNight => Data.lastCall > 0 && Data.lastCall == G.Night && G.Phase != Phase.Over;

        /// En az, en çok kaç eski tanıdık gelir?
        public const int FewFriends = 2, MostFriends = 3;
        /// Veda gecesine gelenler: Hasan Amca, işten ayrılan eski çalışan ve ilk gecenin ilk müşterisi. Eksik kalırsa ilk gecenin öbür müşterileri.
        /// Hepsi kayıtta duranlardan bulunur, ayrıca saklanmaz. Başka gece kimse yok.
        public List<OldFriend> Friends()
        {
            var list = new List<OldFriend>();
            if (!LastNight) return list;
            var staff = G.Find<Staff>();
            bool Here(string name) => list.Exists(f => f.name == name) || staff?.All.Any(w => w.name == name) == true;
            if (G.Find<HasanMemory>() is { } hasan && hasan.CanVisit) list.Add(new OldFriend { name = "Hasan Amca", past = "Ran a coffee house", hasan = true });
            if (staff?.Data.fired?.FindLast(x => !Here(x.name)) is { } gone) list.Add(new OldFriend { name = gone.name, past = "Used to work for you" });
            if (G.Find<Guests>() is { } guests)
                for (int no = 1; no <= StaffTuning.Names.Length && list.Count < (no == 1 ? MostFriends : FewFriends); no++)
                    if (guests.FirstNightName(no) is var name && !Here(name)) list.Add(new OldFriend { name = name, past = no == 1 ? "Your very first guest" : "Here on your first night" });
            return list;
        }

        public const string Raid = "raid";
        /// Bu mekânda atlatılan ilk baskın: "raid-3".
        public static string RaidIn(int tier) => "raid-" + tier;
        /// Mekânın kapılarını ilk açış: "open-2".
        public static string Opening(int tier) => "open-" + tier;

        // ---------- insanlar ----------
        public const string Paid = "paid", Refused = "refused";
        /// Rüşvet sayılan cevaplar. 5.5 vergi müfettişinindir, ötekiler Haydar'ın.
        static readonly (string card, string option)[] bribes = { ("5.1", "pay"), ("5.3", "pay"), ("5.4", "bribe"), ("5.5", "bribe") };

        /// Defter oyunun ilk gecesinden beri tutuluyor: "hiç" diyen rozetler ancak o zaman bilinir.
        public bool WholeStory => Data.since == 1;

        void Heard(string card, string option)
        {
            if (Array.Exists(bribes, b => b.card == card && b.option == option))
            {
                Data.bribes++;
                if (card == "5.5") return;
                Data.haydarPaid++;
                Data.haydar = Paid;
            }
            else if (card == "5.1" && option == "refuse") { Data.haydarRefused++; Data.haydar = Refused; }
        }

        /// Kararın gecesini yazar. Okunacak cümlesi olmayan karar yazılmaz.
        public void Note(string key, int night)
        {
            if (EventTexts.Memory(key) != null && !Data.deeds.Exists(d => d.key == key && d.night == night)) Data.deeds.Add(new Moment { key = key, night = night });
        }
        /// night gecesinden önceki en yeni karar, aynı gecede sonra verileni. Yoksa null.
        public Moment LastDeed(int night)
        {
            Moment last = null;
            foreach (var d in Data.deeds)
                if (d.night < night && EventTexts.Memory(d.key) != null && (last == null || d.night >= last.night)) last = d;
            return last;
        }

        /// Borç aynı gün geri ödense de alınmış sayılır.
        void Owed(Stat stat, float amount, string why)
        {
            if (stat != Stat.Cash || amount <= 0 || why != Debt.BankLoan && why != Debt.SharkLoan) return;
            Data.borrowed = true;
            Data.riza |= why == Debt.SharkLoan;
        }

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
            Heard(id, option);
            if (card.outcome == Outcome.Done) Note($"{id} {option}", G.Night); // geri itilen zarf ödenmiş sayılmaz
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
        int raids, guests; // gece başlarken gelmiş baskın ve müşteri sayısı
        bool open;         // kapılar açıldı, gece daha deftere yazılmadı

        public override void NewGame() => Begin(); // bu sistemden önceki kayıt da buradan gelir
        public override void Loaded() => Begin();
        void Begin()
        {
            open = false;
            if (Data.since == 0)
            {
                Data.since = G.Night;
                if (G.Find<Debt>() is { } debt && (debt.Data.bank.owed > 0 || debt.Data.shark.owed > 0)) (Data.borrowed, Data.riza) = (true, debt.Data.shark.owed > 0);
            }
            NightLog.FromWeek(Data.nights, G);
            Watch();
            AddButton();
        }

        void Watch()
        {
            if (watched == G) return;
            watched = G;
            if (G.Find<Events>() is { } events) events.Picked += Chose;
            if (G.Find<Goals>() is { } goals) goals.Reached += goal => Remember(goal.key, G.Night);
            G.Changed += Owed;
            G.PhaseChanged += Turned; // kayıttan önce gelir: gecenin satırı da kayda girer
        }

        // ---------- geceler ve rozetler ----------
        void Turned()
        {
            if (Game.I != G) return;
            if (G.Phase == Phase.Report && G.Report is { } r && r.night == G.Night) Write(r);
            else if (G.Phase == Phase.Over)
            {
                if (open) Write(G.Core.today); // baskın ya da haciz geceyi yarıda bitirdi
                Award();
            }
        }

        void Write(NightReport r)
        {
            open = false;
            NightLog.Write(Data.nights, NightLog.Of(G, r, G.CountOf("guests") - guests, G.CountOf(Police.Counter) > raids));
        }

        /// Hak edilen rozetleri verir. 60. geceden önce hiç rozet yoktur.
        public List<Badge> Award()
        {
            bool finished = G.Phase == Phase.Over && G.Ending == Game.NightsDone;
            if (!finished && !G.Core.endless) return new();
            var won = Badges.New(G, this, finished);
            foreach (var b in won) Data.badges.Add(b.key);
            if (won.Count > 0) Redraw();
            return won;
        }
        /// Duvardaki çerçeve yeni madalyayı göstersin.
        void Redraw() { if (Application.isPlaying && World.I && World.I.data == G.Venue?.hall) World.I.Repose(); }

        public override void DayStart()
        {
            AddButton();
            foreach (var b in Award()) if (Hud.I) Hud.I.Toast("New badge: " + b.name);
        }

        public override void NightStart()
        {
            open = true;
            (raids, guests) = (G.CountOf(Police.Counter), G.CountOf("guests"));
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
        bool button, stats;

        public override void BuildUI(TycoonHud hud) => this.hud = hud;

        public override bool DrawPage(Phase phase, VisualElement page)
        {
            if (phase != Phase.Over) return false;
            Award(); // ekran bizden önce haberdar olabilir
            CareerPage.Draw(page, new CareerSheet(G), G);
            return true;
        }

        /// Gecelerin çizgisi hep açılır. 60 geceden sonra özet de soldaki raydadır.
        void AddButton()
        {
            if (hud == null) return;
            if (!stats)
            {
                stats = true;
                hud.MenuButton(Ico.Chart, "Stats", () => CareerPage.OpenNights(hud, G));
            }
            if (button || !G.Core.endless) return;
            button = true;
            hud.MenuButton(Ico.Badge, "Career", Open);
        }
        void Open() => CareerPage.Open(hud, new CareerSheet(G), G);

        /// F1 menüsü: çizgi denenebilsin diye uydurma geceler. Kâr toplamına ve paraya dokunmaz.
        public void Invent(int nights)
        {
            var dice = new System.Random(672);
            Data.nights.Clear();
            int cash = 3000;
            for (int n = 1; n <= nights; n++)
            {
                int tier = n < 20 ? 1 : n < 40 ? 2 : 3, came = new[] { 14, 55, 115 }[tier - 1] + dice.Next(-6, 18);
                int income = came * new[] { 42, 60, 95 }[tier - 1] + dice.Next(-300, 500) * tier * 2, cost = new[] { 330, 1900, 6400 }[tier - 1] + dice.Next(0, 300) * tier;
                bool raid = n is 17 or 34 or 51;
                if (raid) cost += 1500 * tier;
                cash += income - cost;
                Data.nights.Add(new NightPast { night = n, tier = tier, income = income, cost = cost, profit = income - cost, cash = cash, guests = came, satisfaction = 55 + dice.Next(0, 30), heat = dice.Next(5, 70), raid = raid });
            }
        }

        public override void Dev(DevMenu m)
        {
            m.Button($"Go to night {Tuning.Nights}", () =>
            {
                if (G.Phase != Phase.Day || G.Night >= Tuning.Nights) Hud.I.Toast("Only by day, before the last night");
                else JumpTo(Tuning.Nights);
            });
            m.Button("Career so far", () => { if (G.Phase == Phase.Day) Open(); else Hud.I.Toast("Only by day"); });
            m.Button($"Invent {Tuning.Nights} past nights", () => { Invent(Tuning.Nights); Hud.I.Toast("Open Stats to see them"); });
            m.Row("Badges", () => $"{Data.badges.Count} of {Badges.All.Length}",
                ("None", () => { Data.badges.Clear(); Redraw(); }),
                ("+1", () => { if (Array.Find(Badges.All, b => !Data.badges.Contains(b.key)) is { } next) { Data.badges.Add(next.key); Redraw(); } }),
                ("All", () => { Data.badges = Badges.All.Select(b => b.key).ToList(); Redraw(); }));
            m.Row("Haydar remembers", () => Data.haydar == "" ? "Nothing" : $"{Data.haydar}, took {Data.haydarPaid}, refused {Data.haydarRefused}");
            m.Row("Last call", () => Data.lastCall == 0 ? "not used" : $"night {Data.lastCall}", ("Reset", () => Data.lastCall = 0));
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
        public readonly List<(string name, string value)> venues = new(), money = new(), city = new(), numbers = new(), people = new();

        public CareerSheet(Game g)
        {
            var book = g.Find<CareerBook>();
            var career = g.Core.career;
            night = g.Night;
            profit = career.profit;
            title = g.Find<Goals>()?.Title ?? VenueDefs.Of(g.Venue?.tier ?? 1).title;
            reason = g.Ending == Game.NightsDone && book?.Data.lastCall > 0 ? $"Last call was night {book.Data.lastCall}. Your story is sealed in brass." : Reason(g.Ending);
            if (g.Ending == Game.NightsDone && g.Find<Debt>() is { } seized && seized.TakenToday.Count > 0)
                reason += $" Creditors took {string.Join(", ", seized.TakenToday)} to settle your debt.";
            lost = g.Ending != null && g.Ending != Game.NightsDone;

            (boss, words) = CareerNumbers.Boss(book?.Nature);
            choices = Choices(book);
            (moment, momentNight) = Biggest(g, book);

            Venues(g);
            Money(g, career);
            City(g);
            People(g, book);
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
                if (g.Venue?.tier == tier) venues.Add((g.Venue.Shown, now));
                else if (old?.Status(tier) is { } status) venues.Add((VenueDefs.Of(tier).name, status));
                else if (g.Core.past.Exists(v => v.tier == tier)) venues.Add((VenueDefs.Of(tier).name, "Closed"));
            }
            if (old != null) foreach (var v in old.Data.bought) venues.Add((v.name, OldVenues.StateOf(v)));
        }

        void Money(Game g, Career career)
        {
            if (career.bestNightNo > 0) money.Add(($"Best night (night {career.bestNightNo})", Lang.Money(career.bestNight)));
            money.Add(("Cash", Lang.Money(g.Cash)));
            int worth = g.Core.past.Sum(Debt.ValueOf) + Debt.ValueOf(g.Venue) + (g.Find<OldVenues>()?.Data.bought.Sum(v => OldVenueNumbers.BuildingPrice[v.tier - 1]) ?? 0);
            if (worth > 0) money.Add((lost ? "Your venues were worth" : "Your venues are worth", Lang.Money(worth)));
            if (g.Find<Debt>() is { } debt && debt.Data.bank.owed + debt.Data.shark.owed is var owed and > 0) money.Add(("Still owed", Lang.Money(owed)));
        }

        /// Oyuncunun yolundan geçenler: Hasan Amca, Rıza, Haydar ve bir rakip. Bilinmeyen yazılmaz.
        void People(Game g, CareerBook book)
        {
            if (Hasan(g) is { } hasan) people.Add(("Hasan Amca", hasan));
            if (g.Find<Debt>() is { } debt && Riza(debt, book) is { } riza) people.Add(("Rıza", riza));
            if (book != null && Haydar(book.Data) is { } haydar) people.Add(("Haydar", haydar));
            if (g.Find<Rivals>() is { } rivals && Rival(rivals) is { } rival) people.Add(rival);
        }

        static string Hasan(Game g)
        {
            var memory = g.Find<HasanMemory>();
            string paper = g.Find<CoffeeHouse>()?.Data.paper switch { CoffeeHouse.Give => "has his old paper back", CoffeeHouse.Frame => "his paper is on your wall", _ => null };
            string work = memory == null ? null : memory.Hired ? "works for you" : memory.Away ? "works at your old place" : memory.Fired ? "you let him go" : memory.Data.worked ? "worked for you once" : null;
            string last = work ?? memory?.Data.last switch { "play" => "played his savings here", "refuse" => "you kept him from playing", _ => null };
            var both = new[] { last, paper }.Where(x => x != null).ToList();
            return both.Count == 0 ? null : Capital(string.Join(", ", both));
        }

        static string Riza(Debt debt, CareerBook book)
        {
            if (debt.Data.shark.owed > 0) return $"You still owe him {Lang.Money(debt.Data.shark.owed)}";
            if (book?.Data.riza == true)
                return debt.Data.ended switch
                {
                    Debt.ByHand => "You won your debt back in one hand",
                    Debt.BySmuggler => "The smuggler settled your debt",
                    Debt.BySeizure => "He took your things for the debt",
                    _ => "You paid him back"
                };
            return book?.WholeStory == true ? "You never took his money" : null;
        }

        static string Haydar(CareerBook.Save d)
        {
            static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : n + " times";
            if (d.haydarPaid > 0 && d.haydarRefused > 0) return $"Paid {Times(d.haydarPaid)}, refused {Times(d.haydarRefused)}";
            return d.haydarPaid > 0 ? $"You paid him {Times(d.haydarPaid)}" : d.haydarRefused > 0 ? $"You refused him {Times(d.haydarRefused)}" : null;
        }

        /// İddiaya girilen rakip, yoksa haftalık kazancı bize en yakın olan.
        static (string, string)? Rival(Rivals r)
        {
            if (r.Data.bet is { over: true } bet && !string.IsNullOrEmpty(bet.rival)) return (r.NameOf(bet.rival), bet.won ? $"Lost a {Lang.Money(bet.stake)} bet to you" : $"Won a {Lang.Money(bet.stake)} bet from you");
            var near = r.Active.OrderBy(x => Math.Abs(x.Week - r.OurWeek)).FirstOrDefault();
            return near == null ? null : (r.NameOf(near.key), near.Week >= r.OurWeek ? "Still earns more than you" : "Earns less than you now");
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s[1..];

        void City(Game g)
        {
            if (g.Find<Rivals>() is { } rivals) city.Add(("Ranking", $"{rivals.Standing} of {rivals.Active.Count + 1}"));
            city.Add(("Reputation", g.Get(Stat.Reputation).ToString("0")));
            city.Add(("Customer trust", $"{g.Trust} ({g.Get(Stat.Trust):0})"));
        }
    }
}
