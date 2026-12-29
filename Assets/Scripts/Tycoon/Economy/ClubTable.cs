using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kulübe kiralanan masanın sayıları (#938): öneri, kira botla ölçüldü (docs/DENGE.md).
    public static class ClubNumbers
    {
        public const int MinTier = 2, Nights = 3;
        /// Kartın kendiliğinden gelmesi için kiralanandan başka bu kadar oyun açık kalmalı.
        public const int OthersOpen = 2;
        /// Gecelik kira, mekâna göre.
        static readonly int[] leases = { 0, 300, 500 };
        public static int Lease(int tier) => leases[Mathf.Clamp(tier, 1, 3) - 1];
        /// Kira bu saniyede ödenir: erken kapatılan gecede kulüp de para bırakmaz.
        public const float PayAt = Tuning.EarlyUntil;
        /// Salona gelen en çok üye ve bir üyenin içtiği kadeh.
        public const int Members = 4, GlassesLeast = 1, GlassesMost = 3;
        /// Gecelik tartışma ihtimali. Anlaşma boyunca en çok bir kez olur, bedeli büyümez.
        public const float RowChance = .25f;
        /// Bütün anlaşma boyunca tartışma çıkma ihtimali; kartta bu yazar (#1167).
        public static float RowChanceAll => 1 - Mathf.Pow(1 - RowChance, Nights);
        public const int RowHeat = 1, RowReputation = 1;
    }

    /// Kulübün kiralık masası (#938): kart kabul edilince bir masa üç gece kulübün olur. Krupiyesi, kuralı ve parası kulübündür;
    /// eve kira ve bar kalır. Masa hesapta kapalıdır (OutOfUse): kasa payına, haksız oyuna ve kuralı yükseltmeye girmez.
    public class ClubTable : GameSystem<ClubTable.Save>
    {
        /// table: kiradaki masa, 0: yok. last: son gece. rowed: bu anlaşmada tartışma çıktı.
        [Serializable] public class Save { public int table, last; public bool rowed; }

        public const string Card = "9.10", Lease = "Table lease", Bar = "Club bar", Row = "Club argument", Leased = "Leased to a club";

        /// Isıdan (Heat 50) sonra: tartışma sakin geceyi bozmaz, yalnız kendi ısısını getirir.
        public override int Order => 60;

        public bool Active => Data.table != 0 && G.Night <= Data.last;
        public bool Holds(ItemData d) => d != null && d.id != 0 && d.id == Data.table && Active && !G.OnBoat;
        public int NightsLeft => Active ? Data.last - G.Night + 1 : 0;
        ItemData Table => Active ? G.Venue?.hall.items.Find(d => d.id == Data.table) : null;
        /// Bu gece kulüpten gelen para. Kâr sayılır ama polisin gözüne batmaz (Heat).
        public int Income { get; private set; }

        public override void MovedIn() => Data.table = 0;
        public override string OutOfUse(ItemData d) => Holds(d) ? Leased : null;

        // ---------- anlaşma ----------
        /// Kulübün isteyebileceği masalar: krupiyeli, açık, VIP odanın dışında.
        internal List<ItemData> Wanted() => G.Venue == null || Active ? new() :
            G.Venue.hall.items.FindAll(d => HouseEdge.NeedsDealer(d.type) && G.OutOfUse(d) == null && !VipRoom.Holds(d));
        internal int OpenGames => G.Venue?.hall.items.Count(d => HouseEdge.Of(d.type) != null && G.OutOfUse(d) == null) ?? 0;
        internal void Begin(int table)
        {
            Data.table = table;
            Data.last = G.Night + ClubNumbers.Nights - 1;
            Data.rowed = false;
        }

        // ---------- gece ----------
        bool paid;
        readonly List<Agent> members = new();
        float nextHand;

        /// Su basan, bozulan, elektriği kesilen ya da satılan masada kulüp oynayamaz.
        bool Playable => Table is { } d && G.Systems.All(s => s is ClubTable or Staff || s.OutOfUse(d) == null);

        public override void NightStart()
        {
            paid = false;
            Income = 0;
            members.Clear();
            nextHand = 0;
        }

        public override void Tick(float dt)
        {
            if (!Active) return;
            if (!paid && G.Clock >= ClubNumbers.PayAt) Pay();
            Show();
        }

        void Pay()
        {
            paid = true;
            if (!Playable) return;
            int tier = G.Venue.tier;
            Earn(ClubNumbers.Lease(tier), Lease);
            if (!G.Venue.hall.items.Exists(d => Bars.Is(d.type) && G.OutOfUse(d) == null)) return;
            var dice = G.Dice("club bar");
            int glasses = 0;
            for (int i = 0; i < ClubNumbers.Members; i++) glasses += dice.Next(ClubNumbers.GlassesLeast, ClubNumbers.GlassesMost + 1);
            float glass = (NightNumbers.DrinkMin + NightNumbers.DrinkMax) / 2f * NightNumbers.DrinkPrice(tier) * G.Value(Mod.DrinkIncome);
            Earn(Mathf.RoundToInt(glasses * glass), Bar);
        }
        void Earn(int amount, string why) { Income += amount; G.Add(Stat.Cash, amount, why); }

        public override void NightEnd(NightReport report)
        {
            members.Clear();
            if (!Active) return;
            if (paid && Income > 0 && !Data.rowed && G.Dice("club row").NextDouble() < ClubNumbers.RowChance)
            {
                Data.rowed = true;
                G.Add(Stat.Heat, ClubNumbers.RowHeat, Row);
                G.Add(Stat.Reputation, -ClubNumbers.RowReputation, Row);
                report.notes.Add("The club argued loudly at its table.");
            }
            if (Income == 0) report.notes.Add(G.ClosedEarly ? "You closed early, so the club did not pay." : "The club could not use its table and did not pay.");
            if (G.Night < Data.last) return;
            Data.table = 0;
            report.good.Add("The club lease is over. The table is yours again.");
        }

        // ---------- salondaki üyeler: yalnız görüntü, hesaptaki müşteri değildir ----------
        static bool Stage => Crowd.I && World.I && World.I.nav != null;
        PlacedItem Item => World.I.items.TryGetValue(Data.table, out var p) && p ? p : null;
        internal IReadOnlyList<Agent> Members => members;
        public bool IsMember(Agent a) => a && members.Contains(a);

        void Show()
        {
            if (!Stage || G.Skipping || G.LightsOff || Item is not { } table) return;
            int want = Mathf.Min(ClubNumbers.Members, table.seats.Count(IsPlay));
            if (members.Count < want && G.Clock > 1 + members.Count * 1.5f && G.Clock < ClubNumbers.PayAt)
            {
                var a = Crowd.I.Send(Role.Guest, Tycoon.Guests.ClubDress());
                a.hurry = 1.35f;
                a.brain = Think;
                members.Add(a);
            }
            bool playing = false;
            foreach (var a in members)
                if (a && a.Using && !a.wantsOut) { a.KeepSeat(); playing |= a.seat.item == table; }
            if (!playing || (nextHand -= Sim.Dt) > 0) return;
            nextHand = HouseEdge.Of(table.data.type).pace;
            table.Hand();
            foreach (var a in members)
                if (a && a.Using && a.seat.item == table) table.Bets?.Played(table.seats.IndexOf(a.seat), UnityEngine.Random.value < .5f ? 1 : -1); // kulübün kendi fişleri, kasaya girmez
        }
        static bool IsPlay(Seat s) => s.spec.kind == SeatKind.Table;

        void Think(Agent a)
        {
            if (!Active || Item is not { } table) { a.SendOut(); return; }
            foreach (var s in table.seats)
                if (IsPlay(s) && !s.user && Agent.Reachable(s) && a.GoToSeat(s)) return;
            if (!a.GoNear(new Vector2(table.data.x, table.data.z), Act.Look, 1.5f, table.transform.position)) a.Halt(Act.Look, 1);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Club table", () => Active ? $"#{Data.table}, {NightsLeft} nights left" : "none");
            m.Button("Offer club table", () => { if (G.Find<Events>()?.Try(Card) is { } why) Hud.I?.Toast(why); else m.Toggle(); });
        }
    }
}
