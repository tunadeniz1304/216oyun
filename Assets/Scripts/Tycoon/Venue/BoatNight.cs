using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Gemi gecesinin sayıları: öneri, botla ölçüldü (docs/DENGE.md).
    public static class BoatNumbers
    {
        /// Gemiye zenginler biner: bahisler mekâna göre bu kadar katıdır. Sıra mekân basamağıdır.
        public static readonly float[] Bets = { 1, 3, 5 };
    }

    /// Gemi gecesi (#844) oyundan kalktı (#936): davet gelmez, gemiye binilmez, her gece salonda geçer. Kodu durur, girişi Open kapatır.
    /// Açıkken seçilen gecede mekânın yerine geminin hazır salonu çalışır (Game.OnBoat), sabah salona dönülür.
    public class BoatNight : GameSystem<BoatNight.State>
    {
        [Serializable] public class State { public int night; }
        public const string Name = "Riverboat";
        /// Oyunda hep kapalıdır. Yalnız gemi gecesinin kendi testleri açar.
        internal static bool Open;
        /// Geminin eşya numaraları salonunkilerle karışmasın.
        const int FirstId = 900000;

        /// Bu gece gemi mi seçildi?
        public bool Chosen => Open && Data.night > 0 && Data.night == G.Night;
        public static bool Tonight => Game.I?.Find<BoatNight>()?.Chosen == true;

        /// Gemideki eşya: kapı düğmesi kasayı binmeden önce buna göre ölçer.
        internal static readonly List<ItemData> Items = RiverBoat.Hall().items;

        public void Choose() => Data.night = G.Night;

        /// Eski kayıtta gemi seçilmişse unutulur: kayıt biniş öncesidir, gece salonda açılır.
        public override void Loaded() { if (!Open) Data.night = 0; }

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
    }
}
