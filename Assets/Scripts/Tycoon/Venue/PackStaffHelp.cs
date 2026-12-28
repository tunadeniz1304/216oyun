using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Çalışanlara yardım eden altı eşya (#999). Bütün sayılar öneri.
    public static class StaffHelpNumbers
    {
        /// Karıştırıcılı masada el bu kadar hızlı döner.
        public const float ShufflerSpeed = 1.1f;
        /// Pano en çok bu kadar uzaktaki ruleti yazar (metre) ve o masayı bu kadar çok seçtirir.
        public const float BoardReach = 5, BoardPull = 1.25f;
        public const int BoardNumbers = 6;
        /// Araba varken çöpün toplanması, dolabın yanında tamirin sürmesi: sürenin payı.
        public const float CartLitter = .5f, CabinetRepair = .5f, CabinetReach = 5;
        /// Hava temizleyicinin alanı, bara en çok uzaklığı ve masadaki keyfe kattığı (klima 4 verir).
        public const float AirReach = 3.5f, AirBar = 4, AirMood = 3;
        /// Dedektör soygun ve kavga ihtimalini çarpar, her müşteriyi kapıda bu kadar saniye tutar.
        public const float ScannerDanger = .7f, ScannerWait = 1;
    }

    /// Blackjack ya da poker masasının üstüne takılır.
    public class ShufflerPack : ItemPack
    {
        public override string Key => StaffHelp.Shuffler;
        public override string EnglishName => "Card shuffler";
        public override int Venue => 2;
        public override string Does => "Sits on a blackjack or poker table and makes its hands a little faster.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, flat = true, build = Shapes.CardShuffler };
        public override ItemStat MakeStats() => new() { price = 600 };
    }

    public class NumberBoardPack : ItemPack
    {
        public override string Key => StaffHelp.Board;
        public override string EnglishName => "Number board";
        public override int Venue => 2;
        public override string Does => "Shows the last six numbers of the roulette table within 5 m and draws guests to it.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, build = Shapes.NumberBoard };
        public override ItemStat MakeStats() => new() { price = 300 };
    }

    public class CleaningCartPack : ItemPack
    {
        public override string Key => StaffHelp.Cart;
        public override string EnglishName => "Cleaning cart";
        public override int Venue => 2;
        public override string Does => "A cleaner takes it along at night and clears litter twice as fast.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, build = Shapes.CleaningCart };
        public override ItemStat MakeStats() => new() { price = 250 };
    }

    public class ToolCabinetPack : ItemPack
    {
        public override string Key => StaffHelp.Cabinet;
        public override string EnglishName => "Tool cabinet";
        public override int Venue => 2;
        public override string Does => "Technicians repair things close to it twice as fast.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, build = Shapes.ToolCabinet };
        public override ItemStat MakeStats() => new() { price = 400 };
    }

    public class AirCleanerPack : ItemPack
    {
        public override string Key => StaffHelp.Air;
        public override string EnglishName => "Air cleaner";
        public override int Venue => 2;
        public override string Does => "Needs a bar within 4 m. Adds nothing where air conditioning already reaches.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, build = Shapes.AirCleaner };
        public override ItemStat MakeStats() => new() { price = 500 };
    }

    public class DoorScannerPack : ItemPack
    {
        public override string Key => StaffHelp.Scanner;
        public override string EnglishName => "Door scanner";
        public override int Venue => 2;
        public override string Does => "Fewer robberies and fights, but guests come in a little slower.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, build = Shapes.DoorScanner };
        public override ItemStat MakeStats() => new() { price = 1100, most = 1 };
    }

    /// Altı eşyanın kuralı. Her etki, eşyayı soran yerin tek satırına bağlanır; kayda bir şey yazılmaz.
    public class StaffHelp : GameSystem
    {
        public const string Shuffler = "shuffler", Board = "numberboard", Cart = "cleaningcart", Cabinet = "toolcabinet", Air = "smokefilter", Scanner = "doorscanner";
        public static readonly string[] All = { Shuffler, Board, Cart, Cabinet, Air, Scanner };
        public const string NoTable = "Not on a table", NoWheel = "No roulette within 5 m";
        /// Kavga ihtimalinin çarpanı (BrawlEvent).
        public static readonly Mod FightTimes = new("Fight chance", 1);

        public override string OutOfUse(ItemData d) => G?.Venue?.hall is not { } l || d.id == 0 ? null
            : d.type == Shuffler && TableUnder(l, d) == null ? NoTable
            : d.type == Board && WheelOf(l, d) == null ? NoWheel : null;

        public override void Mods(ModSheet m)
        {
            if (!Has(G, Scanner)) return;
            m.Times(Press.RobberyTimes, StaffHelpNumbers.ScannerDanger, "Door scanner");
            m.Times(FightTimes, StaffHelpNumbers.ScannerDanger, "Door scanner");
        }

        /// Salonda çalışan bir tane var mı?
        public static bool Has(Game g, string type) => !g.OnBoat && g.Venue?.hall is { } l && l.items.Exists(d => d.type == type && Works(g, d));
        static bool Works(Game g, ItemData d) => !d.broken && g.OutOfUse(d) == null;

        // ---------- kart karıştırıcı ----------
        public static bool Holds(string type) => type is "blackjack" or "poker";
        /// Masanın üstündeki yeri, masanın kendi ölçüsünde: krupiyenin kart kutusunun yanı.
        static Vector2 Slot(ItemData table)
        {
            var shoe = Catalog.Build(table).shoe;
            return table.type == "poker" ? new Vector2(shoe.x - .2f, shoe.z) : new Vector2(Mathf.Clamp(-.37f, shoe.x + .22f, shoe.x + .26f), shoe.z + .12f); // küçük masada fiş tepsisine girmez
        }
        static Vector2 Spot(ItemData table)
        {
            var at = Quaternion.Euler(0, table.rot, 0) * new Vector3(Slot(table).x, 0, Slot(table).y) * table.scale;
            return new Vector2(table.x + at.x, table.z + at.z);
        }
        /// Karıştırıcının takılı olduğu masa, yoksa null.
        public static ItemData TableUnder(LayoutData l, ItemData d) => l.items.Find(t => Holds(t.type) && (Spot(t) - new Vector2(d.x, d.z)).sqrMagnitude < .0025f);
        static ItemData ShufflerOn(LayoutData l, ItemData table) => l.items.Find(d => d.type == Shuffler && (Spot(table) - new Vector2(d.x, d.z)).sqrMagnitude < .0025f);
        static void Seat(ItemData d, ItemData table) { var p = Spot(table); (d.x, d.z, d.rot, d.scale) = (p.x, p.y, table.rot, table.scale); }

        /// Yakındaki boş masaya oturtur. Masa yoksa eşya olduğu yerde kalır ve konamaz (WhyNot).
        public static void Snap(LayoutData l, ItemData d)
        {
            const float Near = 1.5f;
            ItemData best = null; float least = Near * Near; var at = new Vector2(d.x, d.z);
            foreach (var t in l.items)
            {
                if (!Holds(t.type) || ShufflerOn(l, t) is { } other && other.id != d.id) continue;
                float far = Mathf.Min((new Vector2(t.x, t.z) - at).sqrMagnitude, (Spot(t) - at).sqrMagnitude);
                if (far < least) (best, least) = (t, far);
            }
            if (best != null) Seat(d, best);
        }
        public static string WhyNot(LayoutData l, ItemData d) => TableUnder(l, d) == null ? "Put it on a blackjack or poker table"
            : l.items.Exists(o => o.type == Shuffler && o.id != d.id && (new Vector2(o.x, o.z) - new Vector2(d.x, d.z)).sqrMagnitude < .0025f) ? "This table already has a shuffler" : null;
        /// Masanın çuhası kadar yukarıda durur.
        public static float Height(LayoutData l, ItemData d) => TableUnder(l, d) is { } t ? .662f * t.scale : 0;
        /// Masa taşınınca, dönünce ya da boyu değişince üstündeki de gider. Değişen karıştırıcı yoksa null.
        public static ItemData Follow(LayoutData l, ItemData before, ItemData after)
        {
            if (!Holds(before.type) || ShufflerOn(l, before) is not { } d) return null;
            Seat(d, after);
            return d;
        }
        /// Masa elde taşınırken üstündeki yalnız görüntüsüyle gider; bırakınca Follow yazar, vazgeçince World.Repose geri koyar.
        public static void Ride(World w, ItemData before, ItemData held)
        {
            if (before == null || !Holds(before.type) || ShufflerOn(w.data, before) is not { } d || !w.items.TryGetValue(d.id, out var p)) return;
            var at = Spot(held);
            p.transform.SetPositionAndRotation(new Vector3(at.x, .662f * held.scale, at.y), Quaternion.Euler(0, held.rot, 0));
        }
        /// Bu masada el ne kadar hızlı döner? 1: her zamanki gibi.
        public static float Speed(Game g, ItemData table) => Holds(table.type) && ShufflerOn(g.Venue.hall, table) is { } d && Works(g, d) ? StaffHelpNumbers.ShufflerSpeed : 1;

        // ---------- rulet panosu ----------
        /// Panonun yazdığı rulet: aynı yerde, en çok BoardReach uzakta, en yakını. Yoksa null.
        public static ItemData WheelOf(LayoutData l, ItemData board)
        {
            var at = new Vector2(board.x, board.z); var area = HallPlan.At(l, at);
            ItemData best = null; float least = StaffHelpNumbers.BoardReach * StaffHelpNumbers.BoardReach;
            foreach (var d in l.items)
            {
                var p = new Vector2(d.x, d.z);
                if (!Wear.IsWheel(d) || (p - at).sqrMagnitude > least || HallPlan.At(l, p) != area) continue;
                (best, least) = (d, (p - at).sqrMagnitude);
            }
            return best;
        }
        /// Panosu olan rulet daha çok seçilir. 1: her zamanki kadar.
        public static float Pull(Game g, ItemData table) => Wear.IsWheel(table) && g.Venue.hall.items.Exists(d => d.type == Board && Works(g, d) && WheelOf(g.Venue.hall, d) == table) ? StaffHelpNumbers.BoardPull : 1;

        // ---------- ötekiler ----------
        /// Çöpü toplama süresinin çarpanı.
        public static float LitterTimes(Game g) => Has(g, Cart) ? StaffHelpNumbers.CartLitter : 1;
        /// Bu eşyanın tamir süresinin çarpanı.
        public static float RepairTimes(Game g, ItemData d) =>
            d != null && g.Venue.hall.items.Exists(c => c.type == Cabinet && Works(g, c) && Zones.Covers(g.Venue.hall, c, d)) ? StaffHelpNumbers.CabinetRepair : 1;
        /// Hava temizleyicinin yakınında çalışan bir bar var mı?
        public static bool BarNear(Game g, ItemData cleaner) => g.Venue.hall.items.Exists(b => Bars.Is(b.type) && Works(g, b)
            && (HallPlan.Spot(g.Venue.hall, b) - new Vector2(cleaner.x, cleaner.z)).sqrMagnitude <= StaffHelpNumbers.AirBar * StaffHelpNumbers.AirBar);
        /// Müşteri kapıda kaç saniye oyalanır?
        public static float DoorWait(Game g) => Has(g, Scanner) ? StaffHelpNumbers.ScannerWait : 0;

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            foreach (var key in All)
                m.Button("Place: " + ItemPacks.All.First(p => p.Key == key).EnglishName, () =>
                {
                    if (!GameMode.Building || !World.I) { Hud.I.Toast("Only by day"); return; }
                    if (G.Find<ItemShop>() is not { } shop || !shop.Gift(Catalog.Get(key))) Hud.I.Toast(key == Shuffler ? "Needs a blackjack or poker table" : "No room for it");
                });
        }
    }

    /// Panonun altı sayısı: en yakın ruletin topu gerçekten nereye düştüyse o. En yenisi üstte.
    public class NumberBoard : MonoBehaviour
    {
        internal PlacedItem item;
        readonly List<int> shown = new();
        GameObject cells; Mesh mesh; float check;

        void LateUpdate() { if (Time.unscaledTime < check) return; check = Time.unscaledTime + .2f; Step(); }
        internal IReadOnlyList<int> Shown => shown;
        internal void Step()
        {
            var g = Game.I;
            IReadOnlyList<int> last = null;
            if (item && World.I && g != null && !g.LightsOff && World.I.data != null && StaffHelp.WheelOf(World.I.data, item.data) is { } wheel && World.I.items.TryGetValue(wheel.id, out var table) && table) last = table.Ball?.Last;
            if (cells && Same(last)) return;
            shown.Clear(); if (last != null) shown.AddRange(last);
            Drop();
            mesh = Shapes.BoardCells(shown).ToMesh("RouletteNumbers", out var subs);
            cells = Mats.Spawn("RouletteNumbers", mesh, subs, transform, Vector3.zero, false);
        }
        bool Same(IReadOnlyList<int> last) => (last?.Count ?? 0) == shown.Count && (last == null || last.SequenceEqual(shown));

        void OnDestroy() => Drop();
        void Drop()
        {
            if (cells) { if (Application.isPlaying) Destroy(cells); else DestroyImmediate(cells); }
            if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
        }
    }

    /// Gece temizlikçi arabayı yerinden alır, peşinden çekerek gezer. Yalnız görüntüsü gider: eşyanın yeri ve kaydı değişmez, sabah yerindedir.
    [DefaultExecutionOrder(70)]
    public class CartTow : MonoBehaviour
    {
        /// Temizlikçiyle arabanın ortası arasındaki uzaklık, arabanın yetişme hızı (m/sn), arkasına dönme hızı (derece/sn).
        const float Rope = .98f, Pull = 3.2f, Swing = 130;
        internal PlacedItem item;
        Agent called;
        Vector3 at;
        /// Arabayı çeken temizlikçi.
        public Agent By { get; private set; }

        static bool Free(Agent a) => a && a.worker != null && !a.wantsOut;
        bool Open => item && Game.I is { Phase: Phase.Night, Skipping: false } g && !g.LightsOff && g.OutOfUse(item.data) == null;

        /// Temizlikçi ne yapacağını sorunca: boşta araba varsa önce onu alır. false: işine bakar.
        public static bool Fetch(Agent a)
        {
            if (!World.I) return false;
            CartTow near = null; float least = float.MaxValue;
            foreach (var p in World.I.items.Values)
            {
                if (!p || p.data.type != StaffHelp.Cart || p.GetComponentInChildren<CartTow>() is not { } cart) continue;
                if (cart.By == a) return false;
                if (!cart.Open || cart.By || cart.called && cart.called != a && Free(cart.called)) continue;
                float far = (new Vector2(p.data.x, p.data.z) - a.Pos).sqrMagnitude;
                if (far < least) (near, least) = (cart, far);
            }
            if (!near) return false;
            var home = near.item.transform.position;
            if (near.called == a && least < 2.6f * 2.6f) { (near.By, near.called, near.at) = (a, null, home); return false; } // vardı
            near.called = a;
            if (a.GoNear(new Vector2(home.x, home.z), Act.Idle, .3f, home)) return true;
            near.called = null;
            return false;
        }

        /// Araba bir eşyanın içine girecekse arkasında en az dönülen boş yöne kaçar. Boş yön yoksa olduğu gibi kalır.
        static Vector3 Clear(Vector3 who, Vector3 way)
        {
            bool Free(Vector3 w) { var (a, b) = (who + w * Rope, who + w * (Rope + .5f)); return World.I.nav.IsFree(new Vector2(a.x, a.z)) && World.I.nav.IsFree(new Vector2(b.x, b.z)); }
            for (int turn = 0; turn <= 120; turn += 15)
                foreach (int side in new[] { 1, -1 })
                    if (Quaternion.Euler(0, turn * side, 0) * way is var w && Free(w)) return w;
            return way;
        }

        void LateUpdate() => Step(Sim.Dt);
        internal void Step(float dt)
        {
            if (!Open || !Free(By)) { By = null; if (!Open) called = null; return; } // görüntüyü her karede PlacedItem yerine koyar
            var who = By.transform.position;
            var way = at - who; way.y = 0;
            float far = way.magnitude;
            way = far > .01f ? way / far : -By.transform.forward;
            bool walking = By.body.act == Act.Walk;
            if (dt > 0) way = Vector3.RotateTowards(way, Clear(who, walking ? Vector3.RotateTowards(way, -By.transform.forward, Swing * Mathf.Deg2Rad * dt, 0) : way), 2 * Swing * Mathf.Deg2Rad * dt, 0);
            far = Mathf.MoveTowards(far, Rope, Pull * dt);
            at = new Vector3(who.x, item.transform.position.y, who.z) + way * far;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, Mathf.Atan2(way.z, -way.x) * Mathf.Rad2Deg, 0));
            if (walking && By.transform.Find("Rig/Hips/Torso/ShL") is { } arm) arm.localRotation = Quaternion.Euler(42, 0, -10); // sol eli arkada, arabanın kenarında
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public static void CardShuffler(Shape s) { FromFile(s, Tycoon.StaffHelp.Shuffler); s.Foot(.24f, .2f); s.o.nav = new(); s.o.height = .14f; }

        public static void NumberBoard(Shape s) => Small(s, Tycoon.StaffHelp.Board, .47f, .47f, 2.2f);
        /// Sıradaki altı göz: siyah solda, kırmızı sağda, sıfır ortada. Boş göz karanlıktır.
        public static MeshKit BoardCells(IReadOnlyList<int> numbers)
        {
            var k = new MeshKit();
            for (int i = 0; i < Tycoon.StaffHelpNumbers.BoardNumbers; i++)
            {
                float y = 1.942f - i * .165f; bool on = i < numbers.Count;
                var colour = on ? Tycoon.TableBets.ColourOf(numbers[i]) : Tycoon.RouletteBall.Colour.Black;
                k.Box(V(0, y, -.0695f), V(.32f, .145f, .015f), !on ? Pal.Black : colour switch { Tycoon.RouletteBall.Colour.Red => Pal.Red, Tycoon.RouletteBall.Colour.Green => Pal.FeltGreen, _ => Pal.Charcoal }, .004f);
                if (on) Letters(k, numbers[i].ToString(), V(colour switch { Tycoon.RouletteBall.Colour.Red => .06f, Tycoon.RouletteBall.Colour.Green => 0, _ => -.06f }, y, -.082f), .19f, .1f, 0, Pal.Cream);
            }
            return k;
        }

        public static void CleaningCart(Shape s) => Small(s, Tycoon.StaffHelp.Cart, 1.46f, .4f, 1.1f, .01f);
        public static void ToolCabinet(Shape s) => Small(s, Tycoon.StaffHelp.Cabinet, .85f, .56f, 1.14f);
        public static void AirCleaner(Shape s) => Small(s, Tycoon.StaffHelp.Air, .53f, .47f, 1.06f);

        public static void DoorScanner(Shape s)
        {
            Small(s, Tycoon.StaffHelp.Scanner, 1.6f, .62f, 2.24f, .27f);
            s.o.nav = new() { new Rect(-.53f, -.28f, .14f, .56f), new Rect(.39f, -.28f, .67f, .56f) }; // ortasından geçilir
        }
    }
}
