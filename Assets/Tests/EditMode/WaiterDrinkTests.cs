using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Garsonun içki servisi (#510): sipariş garsona düşer, para teslimde yazılır.
    public class WaiterDrinkTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI;
        Game g; Staff staff; NightShift shift; NightFloor floor;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false;
            oldWorld = World.I; oldCrowd = Crowd.I; oldUI = StoryUI.I;
            world = null; crowd = null;
            NewScene();
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close(); GameMode.OldMenu = false; Sim.Hold = false; StaffFloor.DropErrands();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd; StoryUI.I = oldUI;
        }

        /// Test salonunu baştan kurar.
        void NewScene()
        {
            Game.Close(); StaffFloor.DropErrands();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
        }

        /// Masaları, barı ve personeli kurar. Aynı tohum aynı personeli verir.
        void Build(int seed, int tables, int waiters, bool bar)
        {
            NewScene();
            staff = new Staff(); shift = new NightShift(); floor = new NightFloor();
            g = Make.Map(staff, shift, floor);
            g.Core.seed = seed;
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500), "mekâna girilemedi");
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            Rebuild();

            var tableIds = new List<int>(); int id = 1;
            for (int i = 0; i < tables; i++)
            {
                float x = tables == 1 ? -1.5f : i == 0 ? -3.2f : 3.2f;
                Put("hilo", id, x, 2.2f); tableIds.Add(id); id++;
            }
            if (bar) Put("bar", 20, 0, -3.2f);

            for (int i = 0; i < tables; i++)
            {
                Worker dealer = i == 0 ? staff.All[0] : staff.ForceHire(Role.Dealer);
                Assert.IsNotNull(dealer);
                staff.Assign(dealer, tableIds[i]);
            }
            if (bar) Assert.IsNotNull(staff.ForceHire(Role.Bartender));
            for (int i = 0; i < waiters; i++) Assert.IsNotNull(staff.ForceHire(Role.Waiter));
            UnityEngine.Random.InitState(seed);
            StaffFloor.Sync(true);
        }

        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        Agent AgentOf(Worker w) => crowd.all.Single(a => a.worker == w);

        /// Oyunu ve salondaki insanları bir kare ilerletir.
        void Frame(bool tick = true)
        {
            if (tick) g.Tick(.05f);
            if (!crowd) return;
            foreach (var a in crowd.all.ToArray()) if (a) a.Step(.05f);
        }

        float DrinksLine() => g.Core.today.lines.Where(l => l.stat == Stat.Cash && l.why == "Drinks").Sum(l => l.amount);
        static float DrinksIn(NightReport r) => r.lines.Where(l => l.stat == Stat.Cash && l.why == "Drinks").Sum(l => l.amount);

        /// Kapaklı tabak elden ele geçer, masada kapağı açılır ve müşteri kalkana kadar durur (#1172).
        [Test] public void The_plate_goes_from_hand_to_hand_and_stays_on_the_table()
        {
            LogAssert.ignoreFailingMessages = true;
            Build(1, 1, 1, true);
            var waiter = AgentOf(staff.All.Single(w => w.Role == Role.Waiter)); var item = world.items[1];
            var cook = new GameObject("Cook").AddComponent<PersonBody>(); cook.transform.SetParent(world.transform); cook.Init(Look.For(Role.Waiter));
            cook.PoseAt(0); waiter.body.PoseAt(0); bool done = false;
            var pass = TablePlate.Between(cook, waiter.body, .5f, () => done = true);
            Assert.Less((pass.transform.position - cook.PlateAt).magnitude, .001f);
            for (int i = 0; i < 9; i++) pass.Step(.05f); Assert.IsFalse(done); for (int i = 0; i < 3 && !done; i++) pass.Step(.05f);
            Assert.IsTrue(done); Assert.IsFalse(pass, "uçan tabak kalmaz");

            int s = item.seats.FindIndex(x => !x.IsStaff); var guest = crowd.all.First(a => a != waiter); var was = guest.seat; var user = item.seats[s].user;
            (guest.seat, item.seats[s].user) = (item.seats[s], guest);
            var spot = item.PlateSpot(guest); Assert.IsNotNull(spot, "masada yer var");
            waiter.body.Cover(true); var plate = TablePlate.On(waiter.body, guest, spot.Value, 1, .5f);
            for (int i = 0; i < 11; i++) plate.Step(.05f);
            Assert.IsTrue(plate.Laid); Assert.Less((plate.transform.position - spot.Value).magnitude, .001f); Assert.IsNull(plate.transform.Find("Lid"), "kapak tepsiye döndü");
            guest.seat = was; plate.Step(.05f); Assert.IsFalse(plate, "müşteri kalkınca tabak da gider"); item.seats[s].user = user;
            waiter.body.Cover(false);
        }

        [Test] public void Waiter_walks_to_thirsty_guest_and_books_drinks_on_service()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar, beden yine listeden çıkar
            Build(1, 1, 1, true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var sim = shift.Sim;
            Assert.IsTrue(sim.Plan.bar, "bar açık");
            var waiter = AgentOf(staff.All.Single(w => w.Role == Role.Waiter));

            var drank = new List<(Guest g, int pay)>();
            sim.Drank += (guest, pay) => drank.Add((guest, pay));
            var order = sim.OrderDrink; Assert.IsNotNull(order);
            Guest pendingGuest = null; int pendingPay = 0, pendingMark = -1;
            sim.OrderDrink = (guest, pay) =>
            {
                bool taken = order(guest, pay);
                if (taken) { pendingGuest = guest; pendingPay = pay; pendingMark = drank.Count; }
                return taken;
            };

            bool delivered = false;
            for (int i = 0; i < 3000 && !delivered && g.Phase is Phase.Night or Phase.Closing; i++)
            {
                Frame();
                if (!StaffFloor.IsServingDrink(waiter)) continue;
                var guest = pendingGuest; int pay = pendingPay, mark = pendingMark;
                Assert.IsNotNull(guest, "garson sipariş aldı");
                Assert.Greater(pay, 0);
                Assert.IsFalse(drank.Skip(mark).Any(x => x.g == guest && x.pay == pay), "garson yoldayken içki parası henüz yazılmadı");
                int drinksBefore = sim.Drinks; float lineBefore = DrinksLine(); int drankBefore = drank.Count;

                for (int w = 0; w < 600 && StaffFloor.IsServingDrink(waiter) && g.Phase is Phase.Night or Phase.Closing; w++) Frame();
                if (!drank.Skip(drankBefore).Any(x => x.g == guest && x.pay == pay)) continue; // misafir gitti, sipariş düştü

                Assert.IsFalse(StaffFloor.IsServingDrink(waiter), "servis tamamlandı");
                int delta = sim.Drinks - drinksBefore; float lineDelta = DrinksLine() - lineBefore;
                Assert.GreaterOrEqual(delta, pay, "siparişin parası servis bitince yazıldı");
                Assert.AreEqual(delta, drank.Skip(drankBefore).Sum(x => x.pay), "Drinks geliri teslim edilen siparişlerin toplamı");
                Assert.AreEqual(delta, lineDelta, .01f, "rapordaki Drinks satırı kasadaki içki geliriyle aynı");
                delivered = true;
            }
            Assert.IsTrue(delivered, "garson bir içki siparişini teslim etmeli");
        }

        [Test] public void Without_a_waiter_guest_buys_drinks_immediately()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar, beden yine listeden çıkar
            Build(2, 1, 0, true);
            Assert.IsFalse(crowd.all.Any(a => a.role == Role.Waiter), "garson yok");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 4000 && g.Phase != Phase.Report; i++) Frame();
            Assert.AreEqual(Phase.Report, g.Phase);
            var sim = shift.Sim;
            Assert.Greater(sim.Drinks, 0, "içki satıldı");
            Assert.IsNotEmpty(g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == "Drinks" && l.amount > 0).ToArray(), "raporda Drinks satırı");
            Assert.AreEqual((float)sim.Drinks, DrinksIn(g.Report), .01f);
        }

        [Test] public void Idle_waiter_strolls_around_the_floor()
        {
            Build(3, 0, 1, false);
            Assert.IsFalse(shift.Plan().bar, "bar yok");
            var waiter = AgentOf(staff.All.Single(w => w.Role == Role.Waiter));
            var start = waiter.Pos; float far = 0;
            for (float t = 0; t < 15f; t += .05f)
            {
                Frame();
                Assert.IsFalse(StaffFloor.IsServingDrink(waiter));
                far = Mathf.Max(far, (waiter.Pos - start).magnitude);
            }
            Assert.Greater(far, .25f, "boştaki garson yerinde durmaz");
        }

        [Test] public void Firing_waiter_or_ending_night_cancels_pending_drink_order()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar, beden yine listeden çıkar
            // A: garson kovulunca bekleyen sipariş düşer.
            Build(4, 1, 1, true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var waiter = AgentOf(staff.All.Single(w => w.Role == Role.Waiter));
            var sim = shift.Sim;
            int drankCount = 0; sim.Drank += (guest, pay) => drankCount++;
            for (int i = 0; i < 2000 && !StaffFloor.IsServingDrink(waiter); i++) Frame();
            Assert.IsTrue(StaffFloor.IsServingDrink(waiter), "garson servise çıktı");
            int drinksBefore = sim.Drinks; float lineBefore = DrinksLine(); int eventsBefore = drankCount;
            staff.Fire(waiter.worker); StaffFloor.Sync(true);
            Assert.IsFalse(StaffFloor.IsServingDrink(waiter), "kovulunca sipariş düştü");
            for (int i = 0; i < 60; i++) Frame(false); // gece ilerlemez, yeni sipariş olmaz
            Assert.IsFalse(StaffFloor.IsServingDrink(waiter));
            Assert.AreEqual(drinksBefore, sim.Drinks, "hayalet içki geliri yok");
            Assert.AreEqual(lineBefore, DrinksLine(), .01f, "raporda hayalet Drinks yok");
            Assert.AreEqual(eventsBefore, drankCount, "teslim olayı yok");

            // B: gece bitince bekleyen sipariş düşer.
            Build(4, 1, 1, true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            waiter = AgentOf(staff.All.Single(w => w.Role == Role.Waiter));
            sim = shift.Sim;
            for (int i = 0; i < 2000 && !StaffFloor.IsServingDrink(waiter); i++) Frame();
            Assert.IsTrue(StaffFloor.IsServingDrink(waiter), "garson servise çıktı");
            int beforeSkip = sim.Drinks;
            g.LightsOff = true; // atlama sırasında yeni sipariş yazılmasın
            Assert.IsTrue(g.SkipNight(), "gece bitti");
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.IsFalse(StaffFloor.IsServingDrink(waiter), "gece bitince sipariş düştü");
            Assert.AreEqual(beforeSkip, sim.Drinks, "hayalet içki geliri yok");
            Assert.AreEqual((float)beforeSkip, DrinksIn(g.Report), .01f, "raporda hayalet Drinks yok");
        }

        [Test] public void Full_night_drink_income_with_waiter_is_close_to_skipped_night()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar, beden yine listeden çıkar
            int[] seeds = { 1, 2, 3 }; int realTotal = 0, skipTotal = 0;
            foreach (int seed in seeds)
            {
                Build(seed, 2, 2, true);
                Assert.IsTrue(g.OpenNight(), $"tohum {seed}: {g.WhyClosed()}");
                Assert.IsTrue(shift.Sim.Plan.bar, $"tohum {seed}: bar açık");
                for (int i = 0; i < 4000 && g.Phase != Phase.Report; i++) Frame();
                Assert.AreEqual(Phase.Report, g.Phase, $"tohum {seed}: gerçek gece bitti");
                int real = Mathf.RoundToInt(DrinksIn(g.Report));
                Assert.AreEqual(shift.Sim.Drinks, real, $"tohum {seed}: rapor ile hesap aynı");

                Build(seed, 2, 2, true);
                Assert.IsTrue(g.SkipNight(), $"tohum {seed}: gece atlandı");
                Assert.AreEqual(Phase.Report, g.Phase);
                int skip = Mathf.RoundToInt(DrinksIn(g.Report));
                Assert.AreEqual(shift.Sim.Drinks, skip, $"tohum {seed}: rapor ile hesap aynı");
                Assert.Greater(real, 0, $"tohum {seed}: garsonlu içki geliri");
                Assert.Greater(skip, 0, $"tohum {seed}: ekransız içki geliri");
                realTotal += real; skipTotal += skip;
            }
            Assert.GreaterOrEqual((float)realTotal, skipTotal * .65f, $"garsonlu {realTotal}, ekransız {skipTotal}");
            Assert.LessOrEqual((float)realTotal, skipTotal * 1.15f, $"garsonlu {realTotal}, ekransız {skipTotal}");
        }
    }
}
