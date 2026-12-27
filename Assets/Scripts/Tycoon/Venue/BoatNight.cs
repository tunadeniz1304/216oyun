using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Gemi gecesinin sayıları: öneri, botla ölçüldü (docs/DENGE.md).
    public static class BoatNumbers
    {
        /// Haftanın iddiasıyla (7, 14, 21...) çakışmayan gecelerde gelir: 11, 18, 25...
        public const int Every = 7, On = 4, MinTier = 2;
        /// Gemiye zenginler biner: bahisler mekâna göre bu kadar katıdır. Sıra mekân basamağıdır.
        public static readonly float[] Bets = { 1, 3, 5 };
        /// Bu gece gemi iskelede mi? Sabit olayın gecesinde gelmez.
        public static bool Due(int night, int tier) => tier >= MinTier && night % Every == On && EventCalendar.Fixed(night, tier) == null;
    }

    /// Gemi gecesi (#844): haftada bir sabah davet gelir. Binilen gece mekânın yerine geminin hazır salonu çalışır (Game.OnBoat), sabah salona dönülür.
    /// Akşamın kaydı biniş öncesidir ve seçimi taşır: gece ortasında kapatan, aynı akşamdan yine gemiyle açılır.
    public class BoatNight : GameSystem<BoatNight.State>
    {
        [Serializable] public class State { public int night; }
        public const string Card = "9.7", Name = "Riverboat";
        /// Geminin eşya numaraları salonunkilerle karışmasın.
        const int FirstId = 900000;

        /// Bu gece gemi mi seçildi?
        public bool Chosen => Data.night > 0 && Data.night == G.Night;
        public static bool Tonight => Game.I?.Find<BoatNight>()?.Chosen == true;

        /// Gemideki eşya: kapı düğmesi kasayı binmeden önce buna göre ölçer.
        internal static readonly List<ItemData> Items = RiverBoat.Hall().items;

        public void Choose() => Data.night = G.Night;

        // ---------- biniş ve iniş (Game çağırır) ----------
        readonly Dictionary<Worker, int> ashore = new();

        /// Mekânın yerine geçecek gemi. Tadilatı yapılmıştır, odası yoktur.
        internal VenueData Board(VenueData home)
        {
            var hall = RiverBoat.Hall();
            hall.room.look = RiverBoat.Look;
            foreach (var d in hall.items) d.id += FirstId;
            hall.nextId += FirstId;
            foreach (RenovationKind r in Enum.GetValues(typeof(RenovationKind))) hall.works.Add(r.ToString());

            // en iyi krupiyeler masalara geçer, salondaki yerleri aklımızda kalır
            ashore.Clear();
            if (G.Find<Staff>() is { } staff)
            {
                foreach (var w in staff.All) { ashore[w] = w.table; w.table = 0; }
                var dealers = staff.All.Where(w => w.Role == Role.Dealer).OrderByDescending(w => w.skill).ToList();
                var tables = hall.items.FindAll(Staff.NeedsDealer);
                for (int i = 0; i < tables.Count && i < dealers.Count; i++) dealers[i].table = tables[i].id;
            }
            return new VenueData { tier = home.tier, name = Name, moved = home.moved, opened = home.opened, hall = hall };
        }

        internal void Land()
        {
            if (G.Find<Staff>() is { } staff) foreach (var w in staff.All) w.table = ashore.GetValueOrDefault(w); // gece işe alınanın salonda yeri yok
            ashore.Clear();
        }

        // ---------- kurallar ----------
        public override void Mods(ModSheet m)
        {
            if (!G.OnBoat) return;
            m.Times(NightPoster.Bets, BoatNumbers.Bets[G.Venue.tier - 1], Name);
            m.Times(Tycoon.Guests.PullOf(GuestType.Undercover), 0, Name); // polis binemez
        }

        public override void Dev(DevMenu m)
        {
            if (G.Venue == null) return;
            m.Button("The boat comes today", () => { if (G.Find<Events>().Try(Card) is { } why) Hud.I.Toast(why); });
            m.Row("Tonight", () => Chosen ? "Boat" : "Hall");
        }
    }

    /// 9.7 Gemi gecesi: tek seçim, gemi ya da salon.
    public class BoatEvent : CardEvent
    {
        public override string Id => BoatNight.Card;
        public override int MinTier => BoatNumbers.MinTier;
        public override bool Morning => true;
        public override string Default => "stay";
        BoatNight Boat => G.Find<BoatNight>();

        /// Kapılar açılmadan sorulur. Gala ya da ünlü şarkıcı tutulmuşsa o gece salonundur; kaptan krupiye ister.
        public override bool CanHappen() => G.Find<Staff>()?.Has(Role.Dealer) == true;
        public override bool Prepare() => CanHappen() && Boat != null && G.Phase == Phase.Day && G.Venue?.tier >= MinTier && !Boat.Chosen
            && G.Find<StarNight>()?.Booked != true && G.Find<LateGoals>()?.GalaBooked != true;
        public override string Note(string key) => key == "board"
            ? $"Bets x{VenueStats.Number(BoatNumbers.Bets[G.Venue.tier - 1])} tonight. No rent, no police"
            : "Your hall opens as usual";
        public override Outcome Choose(string key)
        {
            if (key == "board") Boat.Choose();
            return Outcome.Done;
        }
    }
}
