using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hesap motorunu oyuna bağlar: planı kurar, her eli kasaya yazar, gece sonunda memnuniyet, itibar ve güveni değiştirir.
    public class NightShift : GameSystem
    {
        /// Bu gecenin hesabı. İlk gece açılana kadar null.
        public NightSim Sim { get; private set; } float look, joyBefore, trustBefore;
        /// Gece sürerken göstergeyi oynatan satırın adı; gece bitince asıl nedeni yazılır.
        const string Tonight = "Guests tonight";

        public override void Mods(ModSheet m)
        {
            int n = 0; if (G.Venue != null) foreach (var d in G.Venue.hall.items) if (HouseEdge.Of(d.type) != null && G.OutOfUse(d) == null) n++; m.Add(Mod.Appeal, n * NightNumbers.GameAppeal, "Games");
            // dün gecenin keyfi: ilk geceden önce soracak kimse yok. Gece planı kapılar açılırken kurulur, gece içinde değişen keyif yarını etkiler.
            if (G.Report != null) { float times = NightNumbers.JoyDemand(G.Get(Stat.Satisfaction)); m.Times(Mod.Demand, times, times > 1 ? "Happy guests" : "Unhappy guests"); }
            m.Times(Mod.Demand, NightNumbers.TrustDemand(G.Get(Stat.Trust)), "Low customer trust");
        }

        // ---------- plan ----------
        /// Eşyanın müşteri oturan yeri. Ekran varsa yalnız ulaşılabilenler sayılır.
        int Seats(ItemData d) { if (G.Find<NightFloor>()?.Seats(d) is { } n) return n; n = 0; foreach (var s in Catalog.Build(d).seats) if (s.kind is SeatKind.Table or SeatKind.Slot) n++; return n; }

        public NightPlan Plan()
        {
            var p = new NightPlan { seed = G.Dice("night").Next(), tier = G.Venue.tier, trust = G.Get(Stat.Trust), comfort = G.Value(Mod.Comfort), drinkTimes = G.Value(Mod.DrinkIncome) }; int seats = 0, vip = 0;
            p.drinkInterval = Rooms.DrinkInterval;
            p.machineCash = SlotFloor.Reach(G);
            Service.Fill(G, p);
            Kitchen.Plan(p);
            p.doorWait = StaffHelp.DoorWait(G);
            p.air = Terrace.Places(G);
            p.edgeTimes = G.Value(Rivals.EdgeTimes); p.pull = new(); foreach (var t in NightNumbers.Types) p.pull[t.kind] = G.Value(Tycoon.Guests.PullOf(t.kind));
            bool book = G.Find<CityNights>()?.TakesBets == true; // derbi gecesi, maça bahis (#1008)
            foreach (var d in G.Venue.hall.items)
            {
                if (Bars.Is(d.type) && G.OutOfUse(d) == null) { p.bar = true; p.stools += Catalog.Build(d).seats.FindAll(s => s.kind == SeatKind.Bar).Count; } if (HouseEdge.Of(d.type) == null) continue;
                float setting = HouseEdge.Edge(d);
                var t = new GameTable { id = d.id, type = d.type, setting = setting, edge = setting * p.edgeTimes, seats = Seats(d), skill = G.DealerSkill(d) ?? NightNumbers.DealerSkill, open = G.OutOfUse(d) == null, vip = VipRoom.Holds(d), near = Zones.Mood(G, d), stay = Zones.Stay(G, d), loud = GuestMind.Loud(G.Venue.hall, d), sight = DoorView.Pull(G.Venue.hall, d) * StaffHelp.Pull(G, d), haste = StaffHelp.Speed(G, d) }; p.tables.Add(t);
                if (book && t.type == RaceBookPack.Id) t.sight *= RaceBookPack.DerbyPull;
                if (t.open) { if (t.vip) vip += t.seats; else seats += t.seats; }
            }
            foreach (var d in G.Venue.hall.items)
                if (ItemStats.Enjoyed(d.type) != null && !Zones.Hidden(d)) p.decor.Add(new PlacedDecor { id = d.id, type = d.type, open = Zones.Usable(G, d), vip = Rooms.At(HallPlan.Spot(G.Venue.hall, d)) == RoomKind.Vip });
            foreach (var d in G.Venue.hall.items) if (Pastimes.Plan(G, d) is { } pastime) p.pastimes.Add(pastime);
            p.guards = G.Find<Staff>()?.Count(Role.Guard) ?? 0; p.tellers = G.Find<Staff>()?.Tellers() ?? p.tellers;
            p.show = StarNight.On; int room = p.show ? Mathf.CeilToInt(seats * StarNumbers.Crowd) : seats; // seyirciye masa gerekmez
            if (G.Find<CarRaffle>() is { Crowd: > 1 } raffle) room = Mathf.CeilToInt(room * raffle.Crowd); // çekiliş için gelene de (#987): dolu salonda yoksa kimse artmazdı
            p.crew = G.OnBoat ? 0 : G.Find<Press>()?.Crew ?? 0;
            p.capacity = NightNumbers.Capacity(room);
            p.guests = NightNumbers.Demand(p.tier, G.Get(Stat.Reputation), G.Value(Mod.Appeal), G.Value(Mod.Demand), room); p.vips = NightNumbers.Vips(G.Value(VipRoom.Guests), G.Get(Stat.Reputation), vip);
            // Kimsenin gelmediği salona gece vardiyası da uğramaz.
            p.late = G.OnBoat || p.guests == 0 || p.tier < NightNumbers.LateTier ? 0 : G.Dice("late shift").Next(NightNumbers.LateLeast, NightNumbers.LateMost + 1);
            // Gemi günü (#940): boş kapıya gemiden de kimse gelmez.
            p.cruise = p.guests == 0 ? 0 : G.Find<BoatNight>()?.Visitors ?? 0;
            if (G.Find<CareerBook>() is { LastNight: true } career) p.friends = career.Friends(); // veda gecesi (#942)
            return p;
        }

        // İki plan da kendi zarını kurar. Seçimi olduğu gibi geri koy.
        public (NightPlan before, NightPlan after) Compare<T>(ref T field, T without, T withOption)
        {
            var saved = field;
            try
            {
                field = without;
                var before = Plan();
                field = withOption;
                return (before, Plan());
            }
            finally { field = saved; }
        }

        // ---------- gece ----------
        public override void NightStart()
        {
            look = 0; joyBefore = G.Get(Stat.Satisfaction); trustBefore = G.Get(Stat.Trust); Sim = new NightSim(Plan()) { Till = () => G.Cash, BetMultiplier = G.Value(NightPoster.Bets) };
            Sim.OrderDrink = (g, pay) => !G.Skipping && StaffFloor.OrderDrink(g, pay, () => Sim.ServeDrink(g, pay));
            Sim.Played += (_, t, gain) => G.Add(Stat.Cash, gain, HouseEdge.Of(t.type).name); Sim.Drank += (_, pay) => G.Add(Stat.Cash, pay, "Drinks");
            Sim.OrderFood = (g, pay) => !G.Skipping && StaffFloor.OrderFood(g, pay, () => Sim.ServeFood(g, pay));
            Sim.Ate += (_, pay) => G.Add(Stat.Cash, pay, Kitchen.Income);
            Sim.Rounded += (_, pay) => G.Add(Stat.Cash, pay, "Drinks");
        }
        public override void Tick(float dt)
        {
            if (Sim == null || G.LightsOff || G.Find<SecretExit>()?.Running == true) return;
            float nowTrust = G.Get(Stat.Trust);
            if (nowTrust < trustBefore - NightNumbers.TrustDropMin) { Sim.ReactToTrustDrop(trustBefore - nowTrust, G.Trust == TrustLevel.Low); trustBefore = nowTrust; }
            else if (nowTrust > trustBefore) trustBefore = nowTrust;
            if ((look -= dt) <= 0) { look = 1; Look(); Feel(); }
            if (G.Find<NightMoves>() is { Remaining: > 0 } moves && moves.Remaining < dt)
            {
                Sim.Run(moves.Remaining);
                dt -= moves.Remaining;
                Sim.BetMultiplier = G.Value(NightPoster.Bets);
            }
            Sim.Run(dt);
        }
        /// Gece içinde bozulan, kapatılan ya da götürülen masa ve süs var mı?
        void Look()
        {
            Sim.Plan.machineCash = SlotFloor.Reach(G);
            Sim.Plan.air = Terrace.Places(G); // su basarsa kimse çıkmaz
            Service.Fill(G, Sim.Plan);
            foreach (var t in Sim.Plan.tables) { var d = G.Venue.hall.items.Find(x => x.id == t.id); t.open = d != null && G.OutOfUse(d) == null; }
            foreach (var s in Sim.Plan.decor) s.open = G.Venue.hall.items.Find(x => x.id == s.id) is { } d && Zones.Usable(G, d);
            foreach (var s in Sim.Plan.pastimes) s.open = G.Venue.hall.items.Find(x => x.id == s.id) is { } d && Pastimes.Works(G, d);
        }

        /// Kartların bugün değiştirdiği memnuniyet. Bu gecenin sonunda da sayılır (#446), ertesi gece unutulur.
        float ByCards(bool day) { float sum = 0; foreach (var l in G.Core.today.lines) if (l.stat == Stat.Satisfaction && l.day == day && l.why != Tonight) sum += l.amount; return sum; }
        /// Salonun keyfi göstergeye geçer. Müşteri geldikçe dünün sayısından bu geceninkine kayar: ilk gelen tek başına göstergeyi zıplatmasın.
        void Feel(bool over = false)
        {
            if (Sim.Guests.Count == 0) return; float share = over ? 1 : Mathf.Clamp01(Sim.Guests.Count / (float)Mathf.Max(1, Sim.Plan.Total + Sim.Plan.Groups)), joy = Mathf.Lerp(joyBefore, Sim.Mood + ByCards(true), share) + ByCards(false);
            G.Set(Stat.Satisfaction, Mathf.Clamp(over ? Tenth(joy) : joy, 0, 100), Tonight);
        }

        public override void NightEnd(NightReport report)
        {
            if (Sim == null) return; Sim.Close(); int n = Sim.Guests.Count; if (n == 0) return; float mood = Sim.Mood; int played = 0, noSeat = 0; var edge = 0f;
            foreach (var g in Sim.Guests) { if (g.why == Leave.NoSeat) noSeat++; if (g.hands > 0) { played++; edge += g.edgeMood; } }
            int hands = 0; foreach (var t in Sim.Plan.tables) hands += t.hands; float room = hands > 0 ? (float)(Sim.TrustSum / hands) : 0; edge = played > 0 ? edge / played : 0;

            Feel(true); if (report.lines.Find(l => l.stat == Stat.Satisfaction && l.why == Tonight) is { } line) line.why = MoodWhy(line.amount, mood, edge, noSeat * 4 > n, Sim.Unpaid);
            float joy = G.Get(Stat.Satisfaction); G.Add(Stat.Reputation, Tenth((joy - 50) / NightNumbers.ReputationStep), joy >= 50 ? "Happy guests" : "Unhappy guests");
            float trustDamp = G.Get(Stat.Trust) >= Tuning.TrustHigh ? NightNumbers.TrustHighDamp : 1f;
            if (hands > 0)
            {
                float fair = Mathf.Clamp(room * NightNumbers.TrustPerPoint, -NightNumbers.TrustMost, NightNumbers.TrustMost);
                if (fair > 0) fair *= trustDamp;
                G.Add(Stat.Trust, Tenth(fair), room >= 0 ? "Fair tables" : "High house edge");
            }
            if (Sim.BigWins > 0) G.Add(Stat.Trust, Tenth(Math.Min(Sim.BigWins * NightNumbers.TrustBigWin, NightNumbers.TrustBigWinMost) * trustDamp), "Big wins paid");
            if (Sim.Unpaid > 0) G.Add(Stat.Trust, -Math.Min(Sim.Unpaid * NightNumbers.TrustNotPaid, NightNumbers.TrustNotPaidMost), "Unpaid wins");
            float shame = Tenth(NightNumbers.DistrustReputation[Math.Clamp(G.Venue.tier, 1, 3) - 1] * NightNumbers.Distrust(G.Get(Stat.Trust)));
            if (shame > 0) G.Add(Stat.Reputation, -shame, "Low customer trust");
            SplitToke(report);
            G.Count("guests", n); G.Count("big wins", Sim.BigWins);
        }
        /// Uygun neden yoksa yazılan tarafsız söz.
        public const string PlainNight = "Ordinary night";
        /// Keyif satırının nedeni değişimle aynı yöndedir (#1141): düşüşte olumlu, artışta olumsuz neden yazılmaz.
        public static string MoodWhy(float change, float mood, float edge, bool noSeats, int unpaid) =>
            change >= 0 ? mood >= 60 ? "Happy guests" : PlainNight
            : edge < -4 ? "High house edge" : noSeats ? "No free seats" : unpaid > 0 && mood < 50 ? "Unpaid wins" : mood < 60 ? "Dull night" : PlainNight;
        /// Büyük kazananın bıraktığı bahşiş, o gece masasında el oynanan krupiyelere bölünür (#931). Kasaya girmez.
        void SplitToke(NightReport report)
        {
            if (Sim.Toke <= 0 || G.Find<Staff>() is not { } staff) return;
            var dealers = new List<Worker>();
            foreach (var t in Sim.Plan.tables) if (t.hands > 0) dealers.AddRange(staff.DealersOf(t.id));
            if (dealers.Count == 0 || Sim.Toke / dealers.Count is not (var each and > 0)) return;
            foreach (var w in dealers) staff.AddLoyalty(w, 1);
            report.good.Add($"Toke split: {Lang.Money(each)} each");
        }
        static float Tenth(float v) => Mathf.Round(v * 10) / 10;

        public override void Dev(DevMenu m)
        {
            if (G.Venue == null) return; m.Row("Guests tonight", () => (G.Phase == Phase.Day ? Plan().guests : Sim?.Plan.guests ?? 0).ToString()); m.Row("Average mood", () => Sim == null ? "-" : Sim.Mood.ToString("0"));
            m.Row("Seen from the door", () => { int Count(DoorView.Place p) => G.Venue.hall.items.FindAll(d => DoorView.Of(G.Venue.hall, d) == p).Count; return $"{DoorView.Anchor(G.Venue.hall)?.room ?? "no room"}: {Count(DoorView.Place.OnTheWay)} on the way, {Count(DoorView.Place.HiddenCorner)} hidden"; });
            m.Button("Night shift comes now", () => Sim?.Hurry(GuestType.NightShift));
            m.Button("Upset the hall", () => { if (Sim != null) foreach (var g in Sim.Inside) g.mood = Mathf.Max(0, g.mood - 30); });
            m.Row("Customer trust", () => $"{G.Get(Stat.Trust):0} ({G.Trust})", ("Drop trust -15", () => G.Add(Stat.Trust, -15, "Test")));
        }
    }
}
