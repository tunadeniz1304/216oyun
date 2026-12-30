using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masa bekleyen müşterinin oyalandığı oyunlar ve oturduğu banklar (#995). Kumar değildir: para dönmez, denetimde temizdir.
    /// Tek kural hepsinde ortaktır ve NightSim'de işler: yer bekleyen boş bir yere gider, sabrı yarı hızda azalır, masa açılınca kalkar.
    public static class Pastimes
    {
        /// Oyalanan müşterinin sabrı bu hızda azalır.
        public const float PatienceRate = .5f;
        /// Tilt oynanan gecede yeni rekor ihtimali.
        public const float HighScore = .2f;
        public const string Pinball = "pinball", Hockey = "airhockey";

        static readonly string[] games = { "pooltable", "foosball", Hockey, "arcade", Pinball, "cocktailarcade" }, seats = { "queuebench", "borne" };
        public static bool Is(string type) => IsGame(type) || Array.IndexOf(seats, type) >= 0;
        /// Oyun mu, yoksa oturacak yer mi? Bekleyen önce oyuna bakar.
        public static bool IsGame(string type) => Array.IndexOf(games, type) >= 0;

        /// Bu yerdeki insan ne yapar? Hava hokeyinin ilk iki yeri oyuncunun, ötekiler seyircinindir.
        public static Act ActOf(string type, int seat) => !IsGame(type) ? Act.Sit : type == Hockey && seat > 1 ? Act.Look : Act.PlayTable;
        /// Eğlence masasının kısa imza sesi; oturma banklarında null.
        public static string SoundOf(string type) => type switch
        {
            "pooltable" => "pool",
            "foosball" => "foosball",
            Hockey => "airhockey",
            "arcade" or "cocktailarcade" => "arcade",
            Pinball => "pinball",
            _ => null,
        };

        /// Gecenin planına giren kaydı. Bu eşya oyalamıyorsa ya da müşterinin girmediği bir odadaysa null.
        public static PlacedPastime Plan(Game g, ItemData d)
        {
            if (!Is(d.type) || Zones.Hidden(d)) return null;
            return new PlacedPastime { id = d.id, type = d.type, places = Places(d), open = Works(g, d), vip = Rooms.At(HallPlan.Spot(g.Venue.hall, d)) == RoomKind.Vip };
        }
        public static bool Works(Game g, ItemData d) => !d.broken && g.OutOfUse(d) == null;

        /// Gidilebilen yer sayısı. Salon ekranda yoksa hepsi.
        static int Places(ItemData d)
        {
            if (World.I is not { nav: not null } w || !w.items.TryGetValue(d.id, out var p) || !p) return Catalog.Build(d).seats.Count;
            int n = 0;
            foreach (var s in p.seats) if (CanSit(s)) n++;
            return n;
        }

        /// İnsanı eşyadaki boş bir yere yollar. Yer yoksa ya da hiçbirine yürünemiyorsa false.
        public static bool Join(Agent a, PlacedItem p) => p.seats.Exists(s => !s.user && CanSit(s) && a.GoToSeat(s));
        /// Kapıdan bu yere yürünebiliyor mu?
        static bool CanSit(Seat s) => Agent.Reachable(s) && World.I.nav.Region(Agent.Approach(s)) == Mathf.Max(1, World.I.nav.Region(Crowd.I ? Crowd.I.DoorInside : Vector2.zero));

        /// Deneme menüsü: bütün yerlerine geçilebilen boş bir köşe bulur.
        public static bool OpenSpot(World w, ItemData d)
        {
            var seats = Catalog.Build(d).seats;
            var all = HallPlan.Hall(w.data);
            for (float z = all.yMax; z >= all.yMin; z -= .5f)
                for (float x = all.xMin; x <= all.xMax; x += .5f)
                {
                    (d.x, d.z) = (x, z);
                    if (w.CanPlace(d, out _) && seats.TrueForAll(s => w.nav.IsFree(new Vector2(x + s.pos.x * 1.25f, z + s.pos.z * 1.25f)))) return true;
                }
            return false;
        }
    }

    /// Hesaptaki bir oyalanma yeri.
    public class PlacedPastime
    {
        public int id, places; public string type; public bool open = true;
        /// VIP odadakine yalnız zengin müşteri gider.
        public bool vip;
        public readonly List<Guest> users = new();
        /// Bu gece buraya kaç kere gelindi?
        public int visits;
        public bool HasPlace => open && users.Count < places;
    }

    /// Rekor notu ve deneme menüsü. Oyalanmanın kendisi NightSim'dedir.
    public class PastimeNight : GameSystem
    {
        public const string Record = "Someone set a new high score on the pinball machine.";

        static NightSim Sim => Game.I?.Find<NightShift>()?.Sim;

        public override void NightEnd(NightReport report)
        {
            if (Sim is { } sim && sim.Plan.pastimes.Exists(p => p.type == Pastimes.Pinball && p.visits > 0) && G.Dice("pinball").NextDouble() < Pastimes.HighScore)
                report.notes.Add(Record);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Waiting games", () => Sim is { } sim ? $"{sim.Plan.pastimes.FindAll(p => p.users.Count > 0).Count} in use, {sim.PastimeVisits} visits tonight" : "-");
            m.Button("Place the waiting games", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                foreach (var pack in ItemPacks.All)
                {
                    if (pack is not PastimePack) continue;
                    var d = Catalog.Get(pack.Key).NewData();
                    if (!Pastimes.OpenSpot(World.I, d)) { Hud.I.Toast("No room for " + pack.EnglishName.ToLowerInvariant()); continue; }
                    G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
                    World.I.Add(d);
                }
            });
        }
    }

    public abstract class PastimePack : ItemPack
    {
        protected abstract int Price { get; }
        protected abstract Action<Shape> Build { get; }
        protected virtual Swatch Cloth => null;
        protected virtual Swatch Wood => null;
        public override ItemDef MakeCard() => new() { cat = Pastimes.IsGame(Key) ? PackWords.Decor : PackWords.Seating, a = Cloth, b = Wood, build = Build };
        public override ItemStat MakeStats() => new() { price = Price };
    }

    public class PoolTablePack : PastimePack
    {
        public override string Key => "pooltable";
        public override string EnglishName => "Pool table";
        public override int Venue => 1;
        public override string Does => "Two waiting guests play, so they wait longer.";
        protected override int Price => 700;
        protected override Action<Shape> Build => Shapes.PoolTable;
        protected override Swatch Cloth => new(PackWords.Cloth, Palette.Felts);
        protected override Swatch Wood => new(PackWords.Wood, Palette.Woods);
    }

    public class FoosballPack : PastimePack
    {
        public override string Key => "foosball";
        public override string EnglishName => "Foosball";
        public override int Venue => 1;
        public override string Does => "Four waiting guests play, so they wait longer.";
        protected override int Price => 420;
        protected override Action<Shape> Build => Shapes.Foosball;
        protected override Swatch Wood => new(PackWords.Wood, Palette.Woods);
    }

    public class AirHockeyPack : PastimePack
    {
        public override string Key => Pastimes.Hockey;
        public override string EnglishName => "Air hockey";
        public override int Venue => 2;
        public override string Does => "Two waiting guests play and two watch, so they wait longer.";
        protected override int Price => 850;
        protected override Action<Shape> Build => Shapes.AirHockey;
    }

    public class ArcadePack : PastimePack
    {
        public override string Key => "arcade";
        public override string EnglishName => "Arcade cabinet";
        public override int Venue => 2;
        public override string Does => "Two waiting guests play, so they wait longer. Not gambling.";
        protected override int Price => 450;
        protected override Action<Shape> Build => Shapes.Arcade;
    }

    public class PinballPack : PastimePack
    {
        public override string Key => Pastimes.Pinball;
        public override string EnglishName => "Pinball";
        public override int Venue => 2;
        public override string Does => "A waiting guest plays, so they wait longer. Not gambling.";
        protected override int Price => 700;
        protected override Action<Shape> Build => Shapes.Pinball;
    }

    public class TableArcadePack : PastimePack
    {
        public override string Key => "cocktailarcade";
        public override string EnglishName => "Table arcade";
        public override int Venue => 2;
        public override string Does => "Two waiting guests sit and play, so they wait longer.";
        protected override int Price => 520;
        protected override Action<Shape> Build => Shapes.TableArcade;
        protected override Swatch Wood => new(PackWords.Wood, Palette.Woods);
    }

    public class WaitingBenchPack : PastimePack
    {
        public override string Key => "queuebench";
        public override string EnglishName => "Waiting bench";
        public override int Venue => 2;
        public override string Does => "Three waiting guests sit down, so they wait longer.";
        protected override int Price => 200;
        protected override Action<Shape> Build => Shapes.WaitingBench;
        protected override Swatch Cloth => new(PackWords.Cloth, Palette.Fabrics);
    }

    public class LobbySetteePack : PastimePack
    {
        public override string Key => "borne";
        public override string EnglishName => "Lobby settee";
        public override int Venue => 3;
        public override string Does => "Ten waiting guests sit down, so they wait longer.";
        protected override int Price => 1200;
        protected override Action<Shape> Build => Shapes.LobbySettee;
        protected override Swatch Cloth => new(PackWords.Cloth, Palette.Fabrics);
        protected override Swatch Wood => new(PackWords.Wood, Palette.Woods);
    }
}

namespace Casino
{
    // Oyuncuların yeri eşyanın dışında, yüzleri ona dönük. Hepsi SeatKind.Lounge: kumar koltuğu sayılmazlar.
    public static partial class Shapes
    {
        public static void PoolTable(Shape s)
        {
            FromFile(s, "pooltable");
            s.Foot(2.94f, 1.28f, -.3f, 0); s.o.height = 1;
            s.o.nav = new() { new(-1.15f, -.64f, 2.3f, 1.28f) }; // soldaki boşluk ıstakayı tutanın
            s.Seat(V(-1.52f, 0, .1f), 90, 0, SeatKind.Lounge);
            s.Seat(V(.45f, 0, -.95f), 0, 0, SeatKind.Lounge);
        }

        public static void Foosball(Shape s)
        {
            FromFile(s, "foosball");
            s.Foot(1.46f, 1.38f, 0, -.08f); s.o.height = .93f;
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 2; i++) s.Seat(V((i - .5f) * .68f, 0, side * .88f), side < 0 ? 0 : 180, 0, SeatKind.Lounge);
        }

        public static void AirHockey(Shape s)
        {
            FromFile(s, "airhockey"); s.Foot(1.94f, 1.02f); s.o.height = 1.56f;
            foreach (int side in new[] { -1, 1 }) s.Seat(V(side * 1.24f, 0, 0), -side * 90, 0, SeatKind.Lounge);
            foreach (int side in new[] { -1, 1 }) s.Seat(V(side * .4f, 0, -.95f), 0, 0, SeatKind.Lounge); // seyirci
        }

        public static void Arcade(Shape s)
        {
            FromFile(s, "arcade"); s.Foot(1.32f, .8f, 0, -.04f); s.o.height = 1.73f;
            foreach (int side in new[] { -1, 1 }) s.Seat(V(side * .34f, 0, -.76f), 0, 0, SeatKind.Lounge);
        }

        public static void Pinball(Shape s)
        {
            FromFile(s, "pinball"); s.Foot(.68f, 1.44f, 0, -.065f); s.o.height = 1.64f;
            s.Seat(V(0, 0, -1.08f), 0, 0, SeatKind.Lounge);
        }

        public static void TableArcade(Shape s)
        {
            FromFile(s, "cocktailarcade"); s.Foot(1, 2.02f, 0, .01f); s.o.height = .76f;
            s.Seat(V(0, 0, -.78f), 0, .43f, SeatKind.Lounge); s.Seat(V(0, 0, .8f), 180, .43f, SeatKind.Lounge);
        }

        public static void WaitingBench(Shape s)
        {
            FromFile(s, "queuebench"); s.Foot(1.72f, .66f, 0, .045f); s.o.height = .96f;
            for (int i = 0; i < 3; i++) s.Seat(V((i - 1) * .56f, 0, -.05f), 180, .46f, SeatKind.Lounge);
        }

        /// Ortasında saksı olan yuvarlak koltuk: on kişi sırt sırta oturur.
        public static void LobbySettee(Shape s)
        {
            FromFile(s, "borne"); s.Foot(2, 2); s.o.height = 1.58f;
            for (int i = 0; i < 10; i++) { float yaw = i * 36 + 18; s.Seat(Quaternion.Euler(0, yaw, 0) * V(0, 0, .76f), yaw, .46f, SeatKind.Lounge); }
        }
    }
}
