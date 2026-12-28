using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Bardağın elden ele geçmesi, sıradan elin tepkisi, muhasebecinin sayımı ve kapıcının çevirmesi (#558).
    public class GestureTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI;
        Game g; Staff staff; NightShift shift; NightFloor floor; HiddenGuests hidden;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            staff = new Staff(); shift = new NightShift(); floor = new NightFloor(); hidden = new HiddenGuests();
            g = Make.Map(staff, shift, floor, hidden); g.Core.seed = 1;
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12; Rebuild();
            Random.InitState(1);
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }
        Agent Hire(Role r) { var w = staff.ForceHire(r); Assert.IsNotNull(w); StaffFloor.Sync(true); return crowd.all.Single(a => a.worker == w); }
        PersonBody Body(Role r) { var b = new GameObject(r.ToString()).AddComponent<PersonBody>(); b.transform.SetParent(crowd.transform); b.Init(Casino.Look.For(r)); return b; }
        void Frame(bool night = true) { if (night) g.Tick(.05f); foreach (var a in crowd.all.ToArray()) if (a) { a.Step(.05f); a.body.Advance(.05f); } }

        /// Açık gece: bir Hi-Lo masası, bar ve bir garson.
        Agent OpenWithWaiter()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar
            Put("hilo", 1, -1.5f, 2.2f); Put("bar", 20, 0, -3.2f); staff.Assign(staff.All[0], 1);
            Assert.IsNotNull(staff.ForceHire(Role.Bartender)); var waiter = Hire(Role.Waiter);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            return waiter;
        }

        // ---------- bardak ----------
        [Test] public void The_glass_goes_from_the_tray_to_the_guest_and_the_tray_is_filled_at_the_bar()
        {
            var waiter = OpenWithWaiter(); Assert.AreEqual(PersonBody.FullTray, waiter.body.TrayGlasses);
            Guest served = null; shift.Sim.Drank += (guest, _) => served = guest;
            for (int i = 0; i < 3000 && waiter.body.Doing != Gesture.Give; i++) Frame();
            Assert.AreEqual(Gesture.Give, waiter.body.Doing, "bardağı uzatıyor");
            waiter.body.PoseAt(0); Assert.IsFalse(waiter.body.GlassShown, "eli tepsiye varmadan elinde bardak yok"); Assert.AreEqual(PersonBody.FullTray, waiter.body.TrayGlasses);
            for (int i = 0; i < 40 && waiter.body.GlassWaits; i++) Frame();
            int left = waiter.body.TrayGlasses; Assert.Less(left, PersonBody.FullTray, "tepsiden eksildi");
            waiter.body.PoseAt(0); Assert.IsTrue(waiter.body.GlassShown, "bardak garsonun elinde");

            served = null; for (int i = 0; i < 40 && served == null; i++) Frame();
            Assert.IsNotNull(served, "teslim edildi"); var guest = floor.BodyOf(served);
            Assert.IsTrue(guest.body.HasGlass); guest.body.PoseAt(0); Assert.IsTrue(guest.body.GlassShown, "bardak müşteride");
            waiter.body.PoseAt(0); Assert.IsFalse(waiter.body.GlassShown, "garsonun elinde kalmadı");

            shift.Sim.OrderDrink = (_, _) => true; // yeni sipariş gelmesin
            for (int i = 0; i < 1200 && waiter.body.TrayGlasses < PersonBody.FullTray; i++) Frame(false);
            Assert.AreEqual(PersonBody.FullTray, waiter.body.TrayGlasses);
            var bar = world.items[20]; Assert.IsTrue(bar.Footprint.Contains(waiter.Pos, 1.2f), "barın yanında doldurdu");
        }

        [Test] public void A_dropped_order_puts_the_glass_back()
        {
            var waiter = OpenWithWaiter();
            for (int i = 0; i < 3000 && waiter.body.Doing != Gesture.Give; i++) Frame();
            for (int i = 0; i < 40 && waiter.body.GlassWaits; i++) Frame();
            int left = waiter.body.TrayGlasses; StaffFloor.DropErrands();
            for (int i = 0; i < 30; i++) waiter.body.Advance(.05f);
            Assert.AreEqual(left + 1, waiter.body.TrayGlasses); Assert.AreEqual(Gesture.None, waiter.body.Doing);
        }

        [Test] public void The_guest_finishes_the_drink()
        {
            var b = Body(Role.Guest); b.act = Act.PlayTable; b.PoseAt(0); Assert.IsFalse(b.GlassShown);
            b.GiveGlass(5, 1); b.PoseAt(0); Assert.IsTrue(b.GlassShown);
            b.act = Act.Fight; b.PoseAt(0); Assert.IsFalse(b.GlassShown, "kavgada bardak yok"); b.act = Act.PlayTable;
            b.Advance(5.1f); b.PoseAt(0); Assert.IsFalse(b.GlassShown); Assert.IsFalse(b.HasGlass);
            b.act = Act.Drink; b.PoseAt(0); Assert.IsTrue(b.GlassShown, "barda içenin elinde bardak var");
        }

        [Test] public void Old_modes_keep_the_tray_and_the_empty_hand()
        {
            Game.Close(); GameMode.OldMenu = true; Assert.IsFalse(GameMode.HouseEdge);
            var w = Body(Role.Waiter); Assert.AreEqual(0, w.TrayGlasses, "bardaklar tepsinin parçası"); Assert.IsNotNull(w.transform.Find("Tray"));
            var b = Body(Role.Guest); b.act = Act.Drink; b.PoseAt(0); Assert.IsFalse(b.GlassShown);
        }

        // ---------- sıradan el ----------
        (PlacedItem item, Agent a) Player(string type)
        {
            var item = Put(type, 1, 0, 0); var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, Vector2.zero, true); a.StartAt(item.seats.First(s => s.spec.kind is SeatKind.Table or SeatKind.Slot)); a.Stay(1000); crowd.all.Add(a); return (item, a);
        }

        [TestCase(true, Gesture.Win, MoodFace.Happy), TestCase(false, Gesture.Lose, MoodFace.Sad)]
        public void An_ordinary_hand_gets_a_short_reaction_when_the_reels_stop(bool won, Gesture move, MoodFace face)
        {
            var (item, a) = Player("slot"); var cheer = new HallCheer();
            var screen = item.Screens[item.seats.IndexOf(a.seat)]; var round = MachineGames.Reels(won ? 2 : 0, new System.Random(2)); float end = ScreenArt.End(round);
            cheer.Small(a, item, won, false, 0); screen.Play(round); // ekran eli tepkiden sonra alır (Machines.Order)
            screen.Step(end - .1f); cheer.Tick(end - .1f); Assert.AreEqual(Gesture.None, a.body.Doing, "sonuç daha görünmedi");
            screen.Step(.2f); cheer.Tick(end + .1f); Assert.AreEqual(move, a.body.Doing);
            a.body.PoseAt(0); Assert.AreEqual(face, a.body.CurrentFace);
            Assert.AreEqual(0, cheer.Wins); Assert.AreEqual(0, cheer.Noticed, "salon dönmez");
            a.body.Advance(HallCheer.SmallSeconds + .01f); a.body.PoseAt(0); Assert.AreEqual(MoodFace.Neutral, a.body.CurrentFace);
        }

        [Test] public void Last_money_and_big_wins_stay_stronger()
        {
            var (item, a) = Player("slot"); var cheer = new HallCheer();
            cheer.Small(a, item, false, true, 0); cheer.Tick(2); a.Step(.05f); Assert.AreEqual(Act.Sad, a.body.act, "parası bitiyor");
            cheer.Small(a, item, true, false, 3); cheer.Won(a, item, 3); cheer.Small(a, item, false, false, 3.1f); cheer.Tick(5); cheer.Tick(5.01f + HallCheer.Breath); a.Step(.05f);
            Assert.AreEqual(Act.Cheer, a.body.act); Assert.AreEqual(Gesture.None, a.body.Doing); Assert.AreEqual(1, cheer.Wins);
        }

        [TestCase("hilo"), TestCase("barbut")] public void The_loser_waits_for_the_throw(string type)
        {
            var (item, a) = Player(type); var cheer = new HallCheer(); int seat = item.seats.IndexOf(a.seat); var taken = item.seats.Select(s => !s.IsStaff && s.user).ToList();
            item.Bets.Step(.05f, taken); item.Hand(); item.Bets.Played(seat, 20); cheer.Small(a, item, false, false, 0);
            float t = 0; for (; t < 9 && a.body.Doing == Gesture.None; t += .05f) { item.Bets.Step(.05f, taken); cheer.Tick(t); }
            Assert.AreEqual(Gesture.Lose, a.body.Doing); Assert.IsTrue(item.Bets.Toss.Landed); Assert.That(t, Is.InRange(TableThrow.Land - .1f, HallCheer.Latest));
        }

        // ---------- muhasebeci ve kapıcı ----------
        [Test] public void The_accountant_writes_and_counts()
        {
            var b = Body(Role.Accountant); b.act = Act.Note; var arm = b.transform.Find("Rig/Hips/Torso/ShR"); var head = b.transform.Find("Rig/Hips/Torso/Head");
            var arms = new List<float>(); var heads = new List<float>();
            for (float t = 0; t < 9; t += .25f) { b.PoseAt(t); arms.Add(Mathf.DeltaAngle(0, arm.localEulerAngles.x)); heads.Add(Mathf.DeltaAngle(0, head.localEulerAngles.x)); }
            Assert.Greater(arms.Max() - arms.Min(), 25, "kolu çalışır"); Assert.Greater(heads.Max() - heads.Min(), 15, "deftere eğilip kasalara bakar");
        }

        [Test] public void The_doorman_stops_the_one_he_turns_away()
        {
            LogAssert.ignoreFailingMessages = true;
            Put("slot", 1, 3, 3); var doorman = Hire(Role.Doorman);
            for (int i = 0; i < 400; i++) Frame(false); // yerine geçsin
            Assert.AreEqual(Act.Post, doorman.body.act);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); hidden.TurnNextAway();
            for (int i = 0; i < 2000 && doorman.body.Doing != Gesture.Stop; i++) Frame();
            Assert.AreEqual(Gesture.Stop, doorman.body.Doing);
            var away = shift.Sim.Guests.First(x => x.why == Leave.SentAway); Assert.AreEqual(0, away.hands);
            var guest = crowd.all.First(a => a.role == Role.Guest && a.wantsOut); Assert.Less((guest.Pos - crowd.DoorInside).magnitude, .6f, "kapıda durduruldu");
            for (int i = 0; i < 400 && guest; i++) Frame(false);
            Assert.IsFalse(crowd.all.Contains(guest), "sonra çıktı"); Assert.AreEqual(Act.Post, doorman.body.act, "yine kapıyı bekler");
        }
    }
}
