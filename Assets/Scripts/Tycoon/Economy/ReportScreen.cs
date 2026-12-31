using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Rapordaki tek para satırı.
    public class ReportRow { public string name; public int amount; }

    /// Gecenin para satırları yerlerine ayrılmış: gelir, beş gider, olaylar, eski mekânlar, borç ve gündüz alışverişi.
    /// Her satır tam bir yere gider, toplamları kasadaki değişimin kendisidir.
    public class ReportSheet
    {
        public const string Upkeep = "Upkeep", Deals = "Deals";
        static readonly string[] five = { Costs.Rent, Costs.Wages, Costs.Power, Upkeep, Deals };
        const string Place = "Venue", Walls = "Floor and walls", Works = "Renovations", RoomsBought = "Rooms", Items = "Items", Repairs = "Repairs", Sold = "Sold", Other = "Other";
        static readonly string[] byDay = { Place, Walls, Works, RoomsBought, Items, Repairs, Sold, Other };

        public readonly List<ReportRow> income = new(), costs = new(), events = new(), loans = new();
        /// Eski mekânların net kazancı, mekân başına bir satır (#333).
        public readonly List<ReportRow> venues = new();
        static readonly string[] places = VenueDefs.All.Select(v => v.name).Concat(RivalInfo.Waiting.Select(r => r.name)).ToArray(); // rakibin binası da (#848)
        public readonly int shopping, total;
        /// Alınan ve geri ödenen anapara: kazanç da gider de değil.
        public readonly int principal;
        /// Gündüz alışverişinin dökümü (#504). Toplamı shopping + repairs eder.
        public readonly List<ReportRow> day = new();
        /// Gündüz ödenen tamir. Hesapta Upkeep'te kalır, raporda gündüz bölümünde yazılır.
        public readonly int repairs;
        /// Gider satırında yazılacak tutar: gündüz bölümünde yazılan tamir ikinci kez görünmez.
        public int Shown(ReportRow cost) => cost.name == Upkeep ? cost.amount - repairs : cost.amount;

        /// Alışveriş ve anapara dışında bugün ne kaldı?
        public int Night => total - shopping - principal;
        /// Gündüz gelen para: kart hediyesi, avans. Hesapta olaylarda kalır, raporda gündüz bölümünde yazılır.
        public readonly List<ReportRow> gifts = new();
        /// Yalnız gecenin sonucu (#676): defterin büyük sayısı ve üstteki satırların toplamı. Fiş grafiğindeki son sütunla aynıdır.
        public int Tonight => Night - repairs - gifts.Sum(x => x.amount);
        /// Gündüz bölümünün toplamı.
        public int ByDay => shopping + repairs + gifts.Sum(x => x.amount);
        /// Olay satırında yazılacak tutar: gündüz bölümünde yazılan hediye ikinci kez görünmez.
        public int ShownEvent(ReportRow e) => e.amount - (gifts.Find(x => x.name == e.name)?.amount ?? 0);

        public ReportSheet(NightReport r)
        {
            foreach (var name in five) costs.Add(new ReportRow { name = name });
            foreach (var name in byDay) day.Add(new ReportRow { name = name });
            foreach (var l in r.lines)
            {
                if (l.stat != Stat.Cash) continue;
                int amount = Mathf.RoundToInt(l.amount);
                total += amount;
                if (l.why is Debt.BankLoan or Debt.SharkLoan or Debt.Interest)
                {
                    Put(loans, l.why, amount); // gündüz alınan para da burada: alışverişe karışmaz
                    if (l.why != Debt.Interest) principal += amount;
                }
                else if (!l.day && places.Contains(l.why)) Put(venues, l.why, amount);
                else if (CostOf(l.why) is { } cost)
                {
                    Put(costs, cost, amount);
                    if (!l.day || l.why != Repairs) continue;
                    repairs += amount;
                    Put(day, Repairs, amount);
                }
                else if (titles.ContainsKey(l.why) || l.why == "Opening advance")
                {
                    Put(events, l.why, amount);
                    if (l.day && amount > 0) Put(gifts, l.why, amount);
                }
                else if (l.day || l.why == "The building") // bina gece gelen kartla da alınabiliyor
                {
                    shopping += amount;
                    Put(day, DayRow(l.why, amount), amount);
                }
                else Put(IsIncome(l.why) ? income : events, l.why, amount);
            }
            income.RemoveAll(x => x.amount == 0);
            events.RemoveAll(x => x.amount == 0);
            loans.RemoveAll(x => x.amount == 0);
            day.RemoveAll(x => x.amount == 0);
        }

        static void Put(List<ReportRow> rows, string name, int amount)
        {
            var row = rows.Find(x => x.name == name);
            if (row == null) rows.Add(row = new ReportRow { name = name });
            row.amount += amount;
        }

        /// Olay adı → numarası.
        static readonly Dictionary<string, string> titles = new(EventTexts.All.ToDictionary(t => t.title, t => t.id)) { ["Hasan Amca"] = "6.1" }; // 6.1'in parası kart başlığıyla değil kişinin adıyla yazılır (#741)
        static bool IsIncome(string why) => why is "Drinks" or Kitchen.Income or ClubTable.Lease or ClubTable.Bar or Vending.Income or StarNight.Tickets or Lobby.Income || HouseEdge.Games.Any(g => g.name == why);

        /// Gündüz satırlarından hangisi? Aynı adlı eşyanın alışı ve satışı defterde tek satırdır, neti nereye düşerse oraya yazılır.
        static string DayRow(string why, int amount)
        {
            if (why == Walls) return Walls;
            if (VenueNumbers.Renovations.Any(r => r.name == why)) return Works;
            if (why == Rooms.OldWiderName || Rooms.Parcels.Any(p => p.name == why) || RoomDefs.All.Any(r => r.name == why) || VenueDefs.All.Any(v => RoomDefs.FrontOf(v.tier)?.name == why)) return RoomsBought;
            if (why == "The building" || places.Contains(why)) return Place;
            if (why.StartsWith("Sold the ")) return Sold; // eski mekân (OldVenues)
            if (Catalog.All.Any(d => Lang.T(d.name) == why)) return amount > 0 ? Sold : Items;
            return Other; // iş ilanı ve tanınmayan adlar
        }

        /// Beş giderden hangisi? Hiçbiri değilse null.
        static string CostOf(string why)
        {
            if (why is Costs.Rent or Costs.Wages or Costs.Power) return why;
            if (why is StarNight.Fee or LateGoals.GalaName or NightReport.Adverts or Service.Food) return why; // yalnız ödendiği gece, kendi satırında
            if (why is "Maintenance" or "Repairs") return Upkeep;
            if (why is CityNights.HotelCut or CityNights.HotelVan) return Deals; // her gece ödenir (9.6)
            if (!titles.TryGetValue(why, out var id)) return null;
            if (id is "2.1" or "2.2" or "2.5") return Upkeep;
            if (id == "7.3") return null; // kara para gider değil, olaylarda görünür
            return id.StartsWith("5.") || id.StartsWith("7.") ? Deals : null; // polis ve yeraltı: rüşvet, harç, avukat
        }
    }

    /// Kara Necmi'nin geceye tek cümlesi. Konular önem sırasıyla dizilir, en önemlisi söylenir; hangisinin söylendiğini ReportScreen hatırlar.
    public static class Necmi
    {
        /// Aynı konu en çok bu kadar gece üst üste gelir, sonra sıradaki konu.
        public const int InARow = 2;
        /// Her gece söylenebilen söz: geceyle ilgili bir şey iddia etmez.
        const string Chat = "chat";
        /// "hot" konusunun 2. ve 3. mekândaki cümleleri: orada kapının önünden sokak geçmez, polis arabası görünmez (GameMode.HasStreet, #646). Kayda yine "hot" yazılır.
        const string HotInside = "hot inside";

        static readonly Dictionary<string, string[]> lines = new()
        {
            ["unpaid"] = new[] { "You kept your people and not their wages. They can count, you know.", "A hungry dealer looks at the till too often. Pay them first." },
            ["late"] = new[] { "You missed a payment. People who lend money have very good memories.", "A debt does not sleep. Pay it before somebody comes for your tables." },
            ["broke"] = new[] { "The till is below zero. Sell something before it sells you.", "I have seen empty tills before. A table pays, a lamp does not. Choose well." },
            ["first"] = new[] { "First night done. The roof held, and so did you.", "So the doors opened. The rest is only repeating it." },
            ["hot"] = new[]
            {
                "People in uniform are asking about you. Be boring for a while.", "Close early one night. You earn less, and the police lose interest faster.",
                "I counted three police cars tonight. I stopped counting after that.", "The louder the front door, the more uniforms. Spend something on privacy.",
                "Too much noise about this place. A quiet night is also worth money.", "Haydar has a price and a short memory. Remember both when it gets this hot."
            },
            [HotInside] = new[]
            {
                "People in uniform are asking about you. Be boring for a while.", "Close early one night. You earn less, and the police lose interest faster.",
                "Two quiet men played nothing all night and wrote everything down.", "The louder the front door, the more uniforms. Spend something on privacy.",
                "Too much noise about this place. A quiet night is also worth money.", "Haydar has a price and a short memory. Remember both when it gets this hot."
            },
            ["empty"] = new[] { "All night I listened to the clock. It has a nice voice.", "No guests, no trouble, no money. Buy a table people want to sit at." },
            ["sour"] = new[] { "They left poor and angry. Poor is fine, angry is not.", "Nobody smiled on the way out. Look at your rules, and at your chairs." },
            ["cards"] = new[] { "The cards went against the house. It happens. Do not chase them.", "Tonight the guests were lucky. Luck goes home, the house stays." },
            ["rent"] = new[] { "You worked all night for the landlord.", "The walls earned more than you did. Fill them with players." },
            ["wages"] = new[] { "More staff than guests. Count them again.", "Good people cost money. Too many good people cost everything." },
            ["power"] = new[] { "The meter was the fastest wheel in the room.", "Everything hums and blinks. Ask yourself what it brings in." },
            ["upkeep"] = new[] { "Old things ask for money every night. So do I, but I ask nicely.", "Fix it early or pay for it late. You paid for it late." },
            ["deals"] = new[] { "Everyone had a hand out tonight, and you filled them all.", "Paying people to look away is still a bill. Add it up." },
            ["star"] = new[] { "You paid a fortune for one song. I must admit, I hummed it home.", "Fame costs more than whisky, and it is gone by morning." },
            ["crowd"] = new[] { "You paid to fill the room, and the room did not pay you back.", "A crowd you buy goes home at dawn. The bill stays here." },
            ["trouble"] = new[] { "Trouble has a price, and tonight you paid it.", "The tables did their job. The rest of the night did not." },
            ["good"] = new[] { "A good night. Count it twice, then hide it.", "Now that is a till. Do not let it make you brave.", "I have waited years to see a drawer this full." },
            ["calm"] = new[] { "A little more than coffee money. That is how it starts.", "Nothing broke and nobody cried. I call that a good night.", "Slow and steady. The house always has time." },
            ["happy"] = new[] { "They lost their money and thanked you for it. Never ask why, just keep it up.", "I saw people smile on the way out. They will be back, and so will their money." },
            [Chat] = new[] { "Luck visits everybody. It only lives with the house.", "My coffee was warm tonight. At my age I write that down too.", "Every night ends the same way, boss. I turn off the lights and you count." }
        };

        public static readonly string[] All = lines.Values.SelectMany(x => x).Distinct().ToArray();

        /// Bu kadar kâr iyi gecedir, mekâna göre: dengeli botun gecelik ortalamasının üçte ikisi kadar (docs/DENGE.md, #1010: $850, $4.122, $18.918; #1234).
        static readonly int[] Good = { 550, 2700, 12500 };
        public static int GoodNight(int tier) => Good[System.Math.Clamp(tier, 1, Good.Length) - 1];
        const float Hot = 60, Sour = 35, Happy = 70;

        /// Konunun n. cümlesi, bitince başa döner.
        public static string Line(string topic, int n, int tier = 1) => lines.TryGetValue(topic == "hot" && tier > 1 ? HotInside : topic, out var all) ? all[n % all.Length] : Line(Chat, n);

        /// O gecenin en önemli konusu.
        public static string About(NightReport r, int tier) => Line(Topics(r, tier)[0], r.night, tier);

        /// Bu gece söylenecek konu. before: son söylenen konu, times: kaç gecedir üst üste söylendiği.
        public static string Next(NightReport r, int tier, string before, int times)
        {
            var all = Topics(r, tier);
            return times >= InARow && all[0] == before ? all[1] : all[0];
        }

        /// Bu geceye uyan konular, en önemlisi başta. Sonunda hep Chat vardır: en az iki konu olur.
        public static List<string> Topics(NightReport r, int tier)
        {
            var s = new ReportSheet(r);
            var all = new List<string>();
            void Say(bool fits, string topic) { if (fits) all.Add(topic); }

            Say(r.notes.Exists(n => n.StartsWith(Costs.NotPaid)), "unpaid");
            Say(r.notes.Exists(n => n.StartsWith(Debt.MissedNote)), "late");
            Say(r.End(Stat.Cash) < 0, "broke");
            Say(r.night <= 1, "first");
            Say(r.End(Stat.Heat) >= Hot, "hot");
            Say(s.income.Count == 0, "empty");
            Say(r.End(Stat.Satisfaction) < Sour, "sour");
            all.Add(Money(s, tier));
            Say(r.End(Stat.Satisfaction) >= Happy && s.income.Count > 0, "happy");
            all.Add(Chat);
            return all;
        }

        static string Money(ReportSheet s, int tier)
        {
            if (s.Tonight >= GoodNight(tier)) return "good";
            if (s.Tonight >= 0) return "calm";
            if (s.income.Sum(x => x.amount) < 0) return "cards";

            var worst = s.costs.Concat(s.events).Concat(s.venues).OrderBy(x => x.amount).First();
            return worst.name switch
            {
                Costs.Rent => "rent",
                Costs.Wages => "wages",
                Costs.Power => "power",
                ReportSheet.Upkeep => "upkeep",
                ReportSheet.Deals => "deals",
                StarNight.Fee => "star",
                LateGoals.GalaName or NightReport.Adverts => "crowd",
                _ => "trouble"
            };
        }
    }

    /// Gece raporu: Kara Necmi'nin defteri. Solda para, sağda sözü, göstergeler ve ilgilenilen olaylar.
    public class ReportScreen : GameSystem<ReportScreen.Save>
    {
        /// Bir konunun kaç kere açıldığı.
        [System.Serializable] public class Told { public string topic; public int n; }

        /// Necmi'nin son konusu: hangi gece söyledi, konunun kaçıncı cümlesiydi, kaç gecedir üst üste aynı konu.
        [System.Serializable] public class Save { public string topic = ""; public int night, line, times; public List<Told> told = new(); }

        // ---------- çözülen olaylar ----------
        Events watched;
        OpenCard card; // sonucu deftere yazılmış ya da hâlâ soran kart
        bool written;
        readonly List<Live> open = new();

        public override void NewGame() => Watch();
        public override void Loaded() => Watch();

        void Watch()
        {
            // ekran çizilmese de (atlanan gece) her gecenin konusu sırayla seçilsin
            G.PhaseChanged -= Speak;
            G.PhaseChanged += Speak;

            var events = G.Find<Events>();
            if (events == null || events == watched) return;
            watched = events;
            events.Changed += Look;
        }

        void Speak() { if (G.Phase == Phase.Report && G.Report is { } r) { Words(r); CountHint(r); } }

        void Look()
        {
            if (watched.Card != card)
            {
                card = watched.Card;
                written = false;
            }
            if (card?.result != null && !written)
            {
                written = true;
                Write(card.what);
            }

            // kalkan ikon: tıklandıysa ya da biri gittiyse ve süresi dolmadıysa çözülmüştür; yoksa kaçmış ya da kendi geçmiştir
            foreach (var e in open)
                if (!watched.Lives.Contains(e) && G.Phase == Phase.Night && e.left > 0 && (e.paid || !ReferenceEquals(e.helper, null))) Write(e.what);
            open.Clear();
            open.AddRange(watched.Lives);
        }

        void Write(GameEvent e)
        {
            var list = G.Core.today.solved;
            if (!list.Contains(e.Text.title)) list.Add(e.Text.title);
        }

        // ---------- ekran ----------
        static readonly (Stat stat, string name)[] gauges =
            { (Stat.Reputation, "Reputation"), (Stat.Heat, "Heat"), (Stat.Satisfaction, "Mood"), (Stat.Trust, "Customer trust") };

        public const string Title = "Last night";

        /// Sol menüdeki düğme: dünkü raporu gündüz de açar. Gün ilerlemez.
        public override void BuildUI(TycoonHud hud)
        {
            VisualElement button = null;
            button = hud.MenuButton(Ico.Book, Title, () =>
            {
                if (G.Report is not { } r) { Sfx.Play("no"); Hud.I.Toast("No night to look back on yet"); return; }
                Sfx.Play("paper");
                hud.Sheet(Title, page => Draw(page, r, "Close", hud.CloseWindow));
            });
            void Look() => button.EnableInClassList("off", G.Report == null);
            G.PhaseChanged += Look;
            Look();
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Profit, last nights", () => G.Core.week.Count == 0 ? "-" : string.Join(", ", G.Core.week.Select(p => Lang.Money(p))));
            m.Button("Sample week in the report", () => { G.Core.week.Clear(); G.Core.week.AddRange(new[] { 480, 1265, -975, 1840, 0, 2310, 1100 }); });
            m.Row("Necmi talks about", () => Data.topic == "" ? "-" : $"{Data.topic}, {Data.times} in a row");
        }

        public override bool DrawPage(Phase phase, VisualElement page)
        {
            if (phase != Phase.Report || G.Report is not { } r) return false;
            Draw(page, r, "Next day", G.NextDay);
            return true;
        }

        /// Necmi'nin bu rapordaki sözü. Bir kere seçilir: rapor yeniden açılınca da kayıttan sonra da aynı kalır.
        public string Words(NightReport r)
        {
            if (Data.night != r.night)
            {
                bool row = Data.night == r.night - 1;
                string topic = Necmi.Next(r, PlaceOf(r)?.tier ?? 1, Data.topic, row ? Data.times : 0);
                (Data.times, Data.topic, Data.night) = (row && topic == Data.topic ? Data.times + 1 : 1, topic, r.night);

                // konunun cümleleri sırayla gelir, bitmeden başa dönmez; hangisinden başlandığı oyundan oyuna değişir
                var told = Data.told.Find(t => t.topic == topic);
                if (told == null) Data.told.Add(told = new Told { topic = topic });
                Data.line = G.Core.seed % 60 + told.n++;
            }
            return Necmi.Line(Data.topic, Data.line, PlaceOf(r)?.tier ?? 1);
        }

        public const string UnhappyDealer = "Chips go missing more often around a dealer marked May steal.",
            CheatNoCamera = "A cheat took most of it. Put a camera over the tables or hire a doorman.",
            CheatCamera = "A cheat took most of it. Put a camera over the tables.",
            CheatUnseen = "A cheat took most of it. Your cameras don't see every table.",
            CheatFlagged = "A cheat took most of it. Act fast when a camera flags one.",
            BrokenItem = "A few chips may have rolled under something broken.", LostChips = "On a busy night, chips get lost under the tables.",
            NoSafe = "A steel safe keeps part of the cash out of reach.", MoreSecurity = "Better security keeps more of the cash in.";
        /// Hırsızın notunun altındaki tek cümle ipucu (#912).
        public const string ThiefHint = SecurityNotes.Hint;

        /// Hırsızın notlarının altındaki tek cümle ipucu: not yoksa boş, varsa bir kere seçilir.
        public string ThiefHintFor(NightReport r)
        {
            if (r == null || !r.HasThiefNotes) return "";
            if (string.IsNullOrEmpty(r.thiefHint)) r.thiefHint = ThiefHint;
            return r.thiefHint;
        }

        /// Kapanış sayımının altındaki tek cümle (#909): kimseyi suçlamaz, bakılacak yeri söyler. Büyük olan eksiğe göre bir kere seçilir, sonra değişmez.
        public string CountHint(NightReport r)
        {
            if (r.CountLine == null || !string.IsNullOrEmpty(r.countHint)) return r.countHint;
            var hall = PlaceOf(r)?.hall;
            bool Has(System.Predicate<ItemData> which) => hall != null && hall.items.Exists(which);
            return r.countHint = r.CashShort > r.TablesShort ? Has(d => d.type == "safe") ? MoreSecurity : NoSafe
                : r.CheatsTook * 2 > r.TablesShort ? CheatHint(hall)
                : r.DealersTook > 0 && G.Find<Staff>()?.All.Any(w => w.Role == Role.Dealer && w.loyalty <= StaffEventTuning.ThiefLoyalty) == true ? UnhappyDealer
                : Has(Wear.IsBroken) ? BrokenItem : LostChips;
        }

        /// Eksiğin çoğunu hileci aldıysa çaresi söylenir (#1141): kamera yoksa kamera ya da kapı görevlisi, varsa görmediği masa.
        string CheatHint(LayoutData hall)
        {
            if (hall == null || !hall.items.Exists(d => d.type == "camera")) return G.Find<Staff>()?.Has(Role.Doorman) == true ? CheatCamera : CheatNoCamera;
            return hall.items.Exists(d => HouseEdge.Of(d.type) != null && !VipRoom.Holds(d) && !Zones.Sees(G, d.id)) ? CheatUnseen : CheatFlagged; // hileci VIP masaya oturmaz
        }

        /// Rapor hangi mekânın gecesi? Taşınılan sabah dün gece hâlâ eskisinindir.
        public VenueData PlaceOf(NightReport r) => G.Core.past.FindLast(v => v.moved <= r.night && r.night < v.left) ?? G.Venue;

        void Draw(VisualElement page, NightReport r, string next, System.Action act)
        {
            var sheet = new ReportSheet(r);
            page.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Report"));

            var book = TycoonHud.Box("rp", page, true);
            int tier = PlaceOf(r)?.tier ?? 1;
            book.AddToClassList(tier == 2 ? "venue-club" : tier == 3 ? "venue-casino" : "venue-coffee");
            var holes = TycoonHud.Box("rp-holes", book);
            for (int i = 0; i < 11; i++) TycoonHud.Box("rp-hole", holes);
            var body = TycoonHud.Box("rp-body", book);

            var head = TycoonHud.Box("rp-head", body);
            head.Add(Hud.Text($"Night {r.night}", "rp-title"));
            head.Add(Hud.Text(PlaceOf(r)?.Shown ?? "", "rp-place"));
            VisualElement more = null;
            head.Add(more = Hud.Btn(null, "Details", () => { Sfx.Play("click"); All(!details); }, null, "paper-btn rp-more-btn"));

            Top(TycoonHud.Box("rp-top", body), sheet, r);

            var cols = TycoonHud.Box("rp-cols", body);
            Money(TycoonHud.Box("rp-money", cols), sheet, r);
            var side = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; // çok olaylı gecede uzar
            side.AddToClassList("rp-side");
            cols.Add(side);
            Say(side, r);
            Heard(side, r);
            Gauges(side, r);
            Solved(side, r);

            var foot = TycoonHud.Box("rp-foot", body);
            if (G.Core.week.Count > 1) foot.Add(new WeekLine(G.Core.week, r.night));
            foot.Add(Hud.Btn(null, next, act, null, "paper-btn rp-next"));
            All(details);

            void All(bool open)
            {
                details = open;
                more.Q<Label>().text = open ? "Summary" : "Details";
                foreach (var fold in book.Query(className: "rp-fold").ToList()) Open(fold, open);
            }
        }

        /// Defter özetle açılır (#784): bölüm başına bir satır. Düğme hepsini, satırın kendisi yalnız kendi ayrıntısını açar.
        bool details;

        /// Başlığın altındaki kapalı ayrıntı kutusu; başlığa tıklanınca açılıp kapanır.
        /// press: basılan yer başlıktan büyükse (göstergenin çubuğu da basılır).
        static VisualElement Fold(VisualElement list, VisualElement head, VisualElement press = null)
        {
            press ??= head;
            var fold = TycoonHud.Box("rp-fold", list);
            var sign = Hud.Text("+", "rp-sign");
            head.Add(sign);
            press.AddToClassList("rp-opens");
            press.pickingMode = PickingMode.Position;
            press.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Open(fold, !fold.ClassListContains("rp-open")); });
            fold.userData = sign;
            return fold;
        }
        static void Open(VisualElement fold, bool open)
        {
            fold.EnableInClassList("rp-open", open);
            ((Label)fold.userData).text = open ? "–" : "+";
        }

        /// Bölüm: adı, çubuğu ve toplamı tek satırda, satırları altında kapalı.
        static VisualElement Part(VisualElement list, string name, int total, int most)
        {
            var head = Row(list, name, total, most, true);
            head.AddToClassList("rp-part-row");
            return Fold(list, head);
        }

        /// Gece raporu açılışında kâr/sonuç sayı sayma değeri (#1280).
        public static int CountUpValue(int target, float progress)
        {
            float p = Mathf.Clamp01(progress);
            float ease = 1f - Mathf.Pow(1f - p, 3f);
            return Mathf.RoundToInt(target * ease);
        }

        /// Defterin başı: gecenin sonucu büyük, kasa yanında küçük (#676). Gündüz ve borç kendi bölümlerinde yazar.
        static void Top(VisualElement top, ReportSheet s, NightReport r)
        {
            bool lost = s.Tonight < 0;
            var night = TycoonHud.Box("rp-result", top);
            night.Add(Hud.Text(lost ? "Loss of the night" : "Profit of the night", "rp-sum-name"));
            bool animate = s.Tonight != 0 && Game.I is not { Skipping: true };
            var sum = Hud.Text(Signed(animate ? 0 : s.Tonight), "rp-total");
            sum.EnableInClassList("neg", lost);
            night.Add(sum);
            if (animate)
            {
                const float duration = .6f;
                float start = Time.unscaledTime, nextTick = start;
                sum.schedule.Execute(() =>
                {
                    float now = Time.unscaledTime;
                    float progress = Mathf.Clamp01((now - start) / duration);
                    sum.text = Signed(CountUpValue(s.Tonight, progress));
                    if (progress < 1f && now >= nextTick) { nextTick = now + .09f; Sfx.Play("chip"); }
                    if (progress >= 1f)
                    {
                        sum.text = Signed(s.Tonight);
                        if (s.Tonight > 0) Sfx.Play("cash");
                        else if (lost) Sfx.Play("no");
                    }
                }).Every(16).Until(() => Time.unscaledTime - start >= duration + .02f);
            }

            var stamp = Hud.Text(lost ? "IN THE RED" : "IN THE BLACK", "rp-stamp");
            stamp.EnableInClassList("neg", lost);
            top.Add(stamp);

            var till = TycoonHud.Box("rp-till", top);
            var line = TycoonHud.Box("rp-till-line", till);
            line.Add(Hud.Text("Cash", "rp-sum-name"));
            line.Add(Hud.Text($"{Lang.Money(r.Start(Stat.Cash))}  →  {Lang.Money(r.End(Stat.Cash))}", "rp-from"));
        }

        /// Önce gece: satırların toplamı üstteki büyük sayıdır. Altında gündüz ve borcun anaparası. Sıfır satır yazılmaz.
        void Money(VisualElement col, ReportSheet s, NightReport r)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("rp-list");
            col.Add(scroll);
            var list = scroll.contentContainer;
            var interest = s.loans.Where(x => x.name == Debt.Interest).ToList();
            int most = Most(s.income.Select(x => x.amount).Concat(s.costs.Select(s.Shown)).Concat(s.events.Select(s.ShownEvent)).Concat(s.venues.Concat(interest).Select(x => x.amount)));
            int earned = s.income.Sum(x => x.amount), spent = s.costs.Sum(s.Shown) + interest.Sum(x => x.amount), happened = s.events.Sum(s.ShownEvent), old = s.venues.Sum(x => x.amount);
            int top = Most(new[] { earned, spent, happened, old });

            if (s.income.Count == 0) { Row(list, "Income", 0, top, true).AddToClassList("rp-part-row"); list.Add(Hud.Text("Nobody played tonight", "rp-why")); }
            else
            {
                var income = Part(list, "Income", earned, top);
                foreach (var x in s.income) Row(income, x.name, x.amount, most);
            }

            string worn = G.Find<Wear>()?.ReportLine(r);
            if (worn != null || interest.Count > 0 || s.costs.Exists(x => s.Shown(x) != 0))
            {
                var costs = Part(list, "Costs", spent, top);
                foreach (var x in s.costs)
                {
                    Row(costs, x.name, s.Shown(x), most);
                    if (x.name == Costs.Power && r.power.Count > 0) costs.Add(Hud.Text(PowerNote(r), "rp-why"));
                    if (x.name == ReportSheet.Upkeep && worn != null) costs.Add(Hud.Text(worn, "rp-why"));
                }
                foreach (var x in interest) Row(costs, x.name, x.amount, most);
            }
            if (s.events.Exists(x => s.ShownEvent(x) != 0))
            {
                var events = Part(list, "Events", happened, top);
                foreach (var x in s.events) Row(events, x.name, s.ShownEvent(x), most);
            }
            if (r.CountLine is { } count) // özet kapalıyken de görünür; temiz gecede hiç yok
            {
                var box = TycoonHud.Box("rp-count", list);
                box.Add(Hud.Text(count, "rp-count-line"));
                box.Add(Hud.Text(CountHint(r), "rp-why"));
            }
            OldPlaces(list, s, r, most, old, top);
            ByDay(list, s);
            var debts = s.loans.Except(interest).ToList();
            if (debts.Count == 0) return;
            var loans = Part(list, "Loans", s.principal, Mathf.Abs(s.principal));
            foreach (var x in debts) Row(loans, x.name, x.amount, Most(debts.Select(d => d.amount)));
        }
        static int Most(IEnumerable<int> amounts) => amounts.Select(Mathf.Abs).DefaultIfEmpty(0).Max();

        /// Gündüz ne alındı, ne satıldı, ne geldi? Sıfır satır yazılmaz, hiçbiri yoksa başlık da yazılmaz.
        public static void ByDay(VisualElement list, ReportSheet s)
        {
            var rows = s.day.Concat(s.gifts).ToList();
            if (rows.Count == 0) return;
            var fold = Part(list, "By day", s.ByDay, Mathf.Abs(s.ByDay));
            foreach (var x in rows) Row(fold, x.name, x.amount, Most(rows.Select(d => d.amount)));
        }

        /// En çok yakan üç eşya: "Air conditioner x3 $75, Neon sign $10".
        public static string PowerNote(NightReport r) => string.Join(", ", r.power.Take(PowerShown).Select(p => $"{VenueStats.Name(p.type, p.count)} {Lang.Money(p.amount)}")) + (More(r.power.Count, PowerShown) is { } more ? " " + more : "");
        /// Listeye sığmayanların sayısı: "and 2 more". Hepsi sığdıysa null.
        public static string More(int all, int shown) => all > shown ? $"and {all - shown} more" : null;

        /// Eski mekân başına net, altında küçük kazanç ve gider. Başa baş geçen gecede kasaya satır düşmez, yine yazılır.
        void OldPlaces(VisualElement list, ReportSheet s, NightReport r, int most, int total, int top)
        {
            var rows = new List<(string name, int net, OldVenue detail)>();
            foreach (var v in Moving.Past)
                if (G.Find<OldVenues>()?.Of(v.tier) is { } d && d.night == r.night)
                    rows.Add((v.name, s.venues.Find(x => x.name == v.name)?.amount ?? 0, d));
            if (G.Find<OldVenues>() is { } old)
                foreach (var v in old.Data.bought)
                    if (OldVenues.ManagerOf(v) != null && old.NightOf(v) is { } d && d.night == r.night)
                        rows.Add((v.name, s.venues.Find(x => x.name == v.name)?.amount ?? 0, d));
            foreach (var x in s.venues)
                if (!rows.Exists(o => o.name == x.name)) rows.Add((x.name, x.amount, null));
            if (rows.Count == 0) return;

            list = Part(list, "Old venues", total, top);
            foreach (var (name, net, detail) in rows)
            {
                Row(list, name, net, most, true);
                if (detail != null) list.Add(Hud.Text($"earned {Lang.Money(detail.earned)}, cost {Lang.Money(detail.cost)}", "rp-why"));
            }
        }

        /// most: bölümün en büyük tutarı, satırın çubuğu ona göre uzar. Sıfır satır yalnız always ise yazılır (başa baş geçen eski mekân).
        static VisualElement Row(VisualElement list, string name, int amount, int most, bool always = false)
        {
            if (amount == 0 && !always) return null;
            var row = TycoonHud.Box("rp-row" + (amount == 0 ? " none" : ""), list);
            row.Add(Hud.Text(name, "rp-name"));
            var bar = TycoonHud.Box("rp-bar", row);
            if (amount != 0)
            {
                var fill = TycoonHud.Box("rp-fill" + (amount < 0 ? " neg" : ""), bar);
                fill.style.width = Length.Percent(Mathf.Max(3, 100f * Mathf.Abs(amount) / most));
            }
            var value = Hud.Text(amount == 0 ? "–" : Signed(amount), "rp-num");
            value.EnableInClassList("neg", amount < 0);
            row.Add(value);
            return row;
        }

        void Say(VisualElement col, NightReport r)
        {
            var box = TycoonHud.Box("rp-say", col);
            var look = EventFaces.Of(Speaker.Necmi);
            TycoonHud.Box("rp-face", box).style.backgroundImage = Portraits.Of("paper " + look.Key, () => look, Portraits.Paper);
            var text = TycoonHud.Box("rp-words", box);
            text.Add(Hud.Text(EventTexts.Name(Speaker.Necmi), "rp-who"));
            text.Add(Hud.Text(Words(r), "rp-line"));
            G.Find<SecurityNotes>()?.Prune(); // kapanan not raporda da kapanır
            foreach (var note in r.notes) col.Add(Hud.Text(note, "rp-note"));
            if (r.HasThiefNotes) col.Add(Hud.Text(ThiefHintFor(r), "rp-why"));
            foreach (var note in r.good)
            {
                var line = Hud.Text(note, "rp-note");
                line.AddToClassList("good");
                col.Add(line);
            }
        }

        /// Kapıdan çıkarken en çok duyulan üç şikâyet; özette yalnız birincisi.
        static void Heard(VisualElement col, NightReport r)
        {
            if (r.heard.Count == 0) return;
            var head = Head(col, "Heard at the door");
            Line(col, r.heard[0]);
            if (r.heard.Count == 1) return;
            var rest = Fold(col, head);
            foreach (var h in r.heard.Take(HeardShown).Skip(1)) Line(rest, h);
            if (More(r.heard.Count, HeardShown) is { } more) rest.Add(Hud.Text(more, "rp-more"));

            static void Line(VisualElement list, HeardLine h)
            {
                var row = TycoonHud.Box("rp-row rp-heard", list);
                row.Add(Hud.Text($"“{h.text}”", "rp-name"));
                row.Add(Hud.Text(h.count == 1 ? "1 guest" : $"{h.count} guests", "rp-num"));
            }
        }

        /// Sağ sütunun bölüm başlığı.
        static VisualElement Head(VisualElement col, string name)
        {
            var head = TycoonHud.Box("rp-row rp-part-row", col);
            head.Add(Hud.Text(name, "rp-name"));
            return head;
        }

        static void Gauges(VisualElement col, NightReport r)
        {
            foreach (var (stat, name) in gauges)
            {
                var box = TycoonHud.Box("rp-gauge-box", col);
                var row = TycoonHud.Box("rp-row rp-gauge", box);
                row.Add(Hud.Text(name, "rp-name"));
                row.Add(Hud.Text(Span(r, stat), "rp-num"));
                var track = TycoonHud.Box("rp-track", box);
                TycoonHud.Box("rp-now", track).style.width = Length.Percent(Mathf.Clamp(r.End(stat), 0, 100));
                TycoonHud.Box("rp-was", track).style.left = Length.Percent(Mathf.Clamp(r.Start(stat), 0, 100)); // dünkü yeri
                row.tooltip = box.tooltip = Why(r, stat); // nedenler üstüne gelince de okunur
                Fold(col, row, box).Add(Hud.Text(Why(r, stat), "rp-why"));
            }
        }

        /// "57 → 64". İki uç aynı sayıya yuvarlanıyor ama değer değiştiyse bir ondalık yazar: "57.4 → 57.1".
        public static string Span(NightReport r, Stat stat)
        {
            float a = r.Start(stat), b = r.End(stat);
            string Say(float v, string f) => v.ToString(f, CultureInfo.InvariantCulture);
            string f = Say(a, "0") == Say(b, "0") && Mathf.Abs(a - b) >= Felt ? "0.0" : "0";
            return $"{Say(a, f)}  →  {Say(b, f)}";
        }

        /// Göstergeyi en çok oynatan üç neden; sığmayanların sayısı da yazılır.
        public static string Why(NightReport r, Stat stat)
        {
            var all = r.lines.Where(l => l.stat == stat && Mathf.Abs(l.amount) >= Felt).OrderByDescending(l => Mathf.Abs(l.amount)).ToList();
            if (all.Count == 0) return "No change";
            string text = string.Join(", ", all.Take(WhyShown).Select(l => $"{l.why} {l.amount.ToString("+0.#;-0.#", CultureInfo.InvariantCulture)}"));
            return More(all.Count, WhyShown) is { } more ? $"{text} {more}" : text;
        }
        /// Bir ondalıkla görünen en küçük değişim.
        const float Felt = .05f;

        static void Solved(VisualElement col, NightReport r)
        {
            if (r.solved.Count == 0) return;
            var head = Head(col, "Taken care of");
            head.Add(Hud.Text(r.solved.Count.ToString(), "rp-num"));
            var list = TycoonHud.Box("rp-solved", Fold(col, head));
            foreach (var title in r.solved.Take(SolvedShown))
            {
                var item = TycoonHud.Box("rp-done", list);
                item.Add(new Icon(Ico.Check, 18));
                item.Add(Hud.Text(title, "rp-done-text"));
            }
            if (More(r.solved.Count, SolvedShown) is { } more) list.Add(Hud.Text(more, "rp-more"));
        }
        const int SolvedShown = 6, PowerShown = 3, WhyShown = 3, HeardShown = 3;

        static string Signed(float v) => (v > 0 ? "+" : "") + Lang.Money(v);
    }
}
