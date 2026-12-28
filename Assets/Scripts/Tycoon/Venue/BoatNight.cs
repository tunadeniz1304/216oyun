using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Geminin sayıları: öneri, botla ölçüldü (docs/DENGE.md).
    public static class BoatNumbers
    {
        /// Gemi haftada bir gün uğrar (#940): 4, 11, 18, 25... Haftanın iddiasıyla (7, 14, 21...) çakışmaz.
        public const int Every = 7, On = 4, MinTier = 2;
        /// O gün gemi limanda mı? Sabit olayın gecesinde gelmez.
        public static bool Due(int night, int tier) => tier >= MinTier && night % Every == On && EventCalendar.Fixed(night, tier) == null;
        /// Gemiden salona kaç turist gelir; ilkinin gelişi ve aradaki saniye.
        public const int Least = 3, Most = 5;
        public const float From = 5, Gap = .7f;

        /// Gemiye zenginler biner: bahisler mekâna göre bu kadar katıdır. Sıra mekân basamağıdır.
        public static readonly float[] Bets = { 1, 3, 5 };
    }

    /// Haftada bir gemi limana uğrar, o gece salona fazladan turist gelir (#940). Oyuncu bir şey seçmez, gece her zamanki gibi geçer.
    /// Gemi gecesi (#844) oyundan kalktı (#936): davet gelmez, gemiye binilmez, her gece salonda geçer. Kodu durur, girişi Open kapatır.
    /// Açıkken seçilen gecede mekânın yerine geminin hazır salonu çalışır (Game.OnBoat), sabah salona dönülür.
    public class BoatNight : GameSystem<BoatNight.State>
    {
        [Serializable] public class State { public int night; /* F1: gemi bu gün de gelir */ public int called; }
        public const string Name = "Riverboat";
        /// Oyunda hep kapalıdır. Yalnız gemi gecesinin kendi testleri açar.
        internal static bool Open;
        /// Geminin eşya numaraları salonunkilerle karışmasın.
        const int FirstId = 900000;

        // ---------- gemi günü (#940) ----------
        /// Bugün gemi limanda mı?
        public bool Docked => G.Venue != null && (Data.called == G.Night || BoatNumbers.Due(G.Night, G.Venue.tier));
        /// Bu gece gemiden kaç turist gelir?
        public int Visitors => Docked && !G.OnBoat ? G.Dice("cruise").Next(BoatNumbers.Least, BoatNumbers.Most + 1) : 0;

        public override void NightEnd(NightReport report)
        {
            int came = G.Find<NightShift>()?.Sim?.Guests.Count(g => g.cruise) ?? 0;
            if (came > 0) report.good.Add($"Cruise visitors +{came}");
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Cruise visitors", () => Visitors.ToString());
            m.Button("The boat comes today", () => Hud.I.Toast(Call() ? "The boat is here" : "Only by day"));
        }
        /// Deneme menüsü ve galeri: gemi bugün de gelir.
        internal bool Call() { if (G.Phase != Phase.Day) return false; Data.called = G.Night; return true; }

        // ---------- gemi gecesi, kapalı ----------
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
