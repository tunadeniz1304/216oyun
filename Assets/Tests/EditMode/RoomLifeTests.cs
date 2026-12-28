using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Odaların içindeki dört küçük hareket (#1002): fiş sayımı, servis penceresi, VIP camı, sahneye dönen başlar. Hiçbiri hesaba karışmaz.
    public class RoomLifeTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        Staff Staff => g.Find<Staff>();
        NightSim Night => g.Find<NightShift>().Sim;
        Agent One(Role r) => crowd.all.Find(a => a && a.worker?.Role == r);

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            UnityEngine.Random.InitState(1002);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar, beden yine listeden çıkar
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Core.seed = 1002;
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            CasinoVenue.Furnish(g);
            foreach (var r in new[] { Role.Accountant, Role.Waiter, Role.Bartender, Role.Cashier, Role.Singer }) if (!Staff.Has(r)) Staff.ForceHire(r);
            g.Set(Stat.Cash, 300000, "test");
            g.Set(Stat.Trust, 70, "test");
            g.Set(Stat.Reputation, 90, "test");
        }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            StaffFloor.DropErrands();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Open()
        {
            LogAssert.ignoreFailingMessages = true;
            g.Find<Events>().Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            StaffFloor.Sync(true);
        }
        void Step(float dt = .05f)
        {
            var events = g.Find<Events>();
            while (events.Card is { } card)
            {
                if (card.result == null && !card.stuck) events.Pick(card.choices.First(c => c.why == null).key);
                events.Continue();
            }
            g.Tick(dt);
            foreach (var a in crowd.all.ToArray()) if (a && a.enabled) { a.Step(dt); a.body.Advance(dt); }
            foreach (var c in Object.FindObjectsByType<ChipCount>(FindObjectsSortMode.None)) c.Step(dt);
            foreach (var c in Object.FindObjectsByType<WindowGlasses>(FindObjectsSortMode.None)) c.Step(dt);
        }
        bool Until(Func<bool> done, float seconds)
        {
            for (float t = 0; t < seconds && !done() && g.Phase == Phase.Night; t += .05f) Step();
            return done();
        }

        // ---------- fiş sayımı ----------
        [Test] public void The_accountant_counts_the_chips_as_the_night_ends()
        {
            Open();
            Assert.IsTrue(Until(() => g.Clock > Tuning.NightLength - ChipCount.Early - 1, 80));
            Assert.IsNull(ChipCount.Who, "daha erken");
            Assert.IsTrue(Until(() => ChipCount.Counting, 12), "saymaya başlamadı");
            Assert.AreEqual(Role.Accountant, ChipCount.Who.worker.Role);
            Assert.AreEqual(RoomKind.Vault, Rooms.At(ChipCount.Who.Pos));
            Assert.IsTrue(Until(() => ChipCount.Done >= 2, 6), "yığın büyümedi");
            for (int i = 0; i < 4000 && g.Phase != Phase.Report; i++) Step();
            g.NextDay();
            Step();
            foreach (var c in Object.FindObjectsByType<ChipCount>(FindObjectsSortMode.None)) c.Step(.05f);
            Assert.IsNull(ChipCount.Who, "sabah masa boş");
        }

        [Test] public void Without_an_accountant_the_cashier_waits_for_the_doors_to_close()
        {
            foreach (var w in Staff.All.Where(w => w.Role == Role.Accountant).ToArray()) Staff.Fire(w);
            g.RoomEmpty = () => false;
            Open();
            Until(() => g.Clock > Tuning.NightLength - .2f, 80);
            Assert.IsNull(ChipCount.Who, "kasiyer müşteri varken bankosunda kalır");
            while (g.Phase == Phase.Night) Step();
            Assert.AreEqual(Phase.Closing, g.Phase);
            Assert.IsTrue(ChipCount.Begin());
            Assert.AreEqual(Role.Cashier, ChipCount.Who.worker.Role);
        }

        [Test] public void No_vault_no_counting()
        {
            Open();
            g.Venue.hall.rooms.RemoveAll(z => z.Is(RoomKind.Vault));
            Assert.IsFalse(ChipCount.Begin(true));
        }

        // ---------- servis penceresi ----------
        [Test] public void The_waiter_takes_the_glasses_from_the_window_without_a_longer_walk()
        {
            Assert.IsTrue(Rooms.Has(RoomKind.Bar), "bar odası yok");
            Open();
            var zone = g.Venue.hall.rooms.Find(z => z.Is(RoomKind.Bar));
            Assert.IsTrue(Until(StaffFloor.TryWindow, 20), "garson boş kalmadı ya da pencerenin önü kapalı");
            Agent waiter = null;
            Assert.IsTrue(Until(() => waiter = crowd.all.Find(a => WindowGlasses.Of(a)), 3), "pencereye gitmedi");
            var glasses = WindowGlasses.Of(waiter);
            Assert.AreEqual(PersonBody.FullTray, glasses.Left);
            bool inside = false, fetched = false;
            Assert.IsTrue(Until(() =>
            {
                if (!WindowGlasses.Of(waiter)) return true;
                inside |= HallPlan.Of(zone).Contains(waiter.Pos);
                fetched |= waiter.body.Doing == Gesture.Fetch;
                return false;
            }, 25), "bardaklar alınmadı");
            Assert.IsTrue(fetched, "eli bardağa uzanmadı");
            Assert.IsFalse(inside, "odaya girdi: yol uzadı");
            Assert.AreEqual(PersonBody.FullTray, waiter.body.TrayGlasses);
        }

        // ---------- VIP camı ----------
        [Test] public void A_guest_looks_through_the_vip_glass_and_goes_back()
        {
            Open();
            var visits = g.Find<RoomVisits>();
            Assert.IsFalse(visits.PeekNow(), "içeride kimse yokken bakılmaz");
            Assert.IsTrue(Until(() => visits.PeekNow(), 60), "kimse bakmadı");
            var zone = g.Venue.hall.rooms.Find(z => z.Is(RoomKind.Vip));
            var spots = VipRoom.GlassSpots(zone, .5f).ToList();
            foreach (var s in spots) Assert.IsFalse(HallPlan.Of(zone).Contains(s));
            Agent looks = null;
            Assert.IsTrue(Until(() => looks = crowd.all.Find(a => a && a.role == Role.Guest && a.StateName == "Think" && a.body.act == Act.Look && visits.Away(a) && spots.Exists(s => (s - a.Pos).sqrMagnitude < .02f)), 15), "camın önüne varmadı");
            Assert.IsTrue(Until(() => !looks || !visits.Away(looks), 10), "oyununa dönmedi");
        }

        // ---------- sahne ----------
        [Test] public void Players_near_the_stage_turn_their_heads_and_keep_playing()
        {
            Open();
            var stage = g.Find<StageRoom>();
            Assert.IsTrue(StageRoom.On, "gösteri yok");
            Assert.IsTrue(Until(() => stage.TurnHeads(true) > 0, 60), "yakında oynayan yok");
            var turned = crowd.all.Where(a => a && a.role == Role.Guest && a.Using && a.TryGetComponent<Glance>(out var l) && l.On && l.Casual).ToList();
            Assert.IsNotEmpty(turned);
            foreach (var a in turned) Assert.IsTrue(a.body.act is Act.PlayTable or Act.PlaySlot or Act.Drink or Act.Sit or Act.Look, a.body.act.ToString());
            var seats = turned.Where(a => a.body.act is Act.PlayTable or Act.PlaySlot).ToDictionary(a => a, a => a.seat);
            Step();
            foreach (var (a, seat) in seats) if (a) Assert.AreSame(seat, a.seat, "masasından kalkmadı");
        }

        // ---------- hesap ----------
        /// Hesap kendi tohumunu kullanır: hareketler oynarken çekilen zarlar gecenin sırasını değiştirmez.
        [Test] public void The_motions_do_not_touch_the_night()
        {
            Open();
            Assert.IsTrue(Until(() => g.Clock > 25, 40));
            int cash = g.Cash, guests = Night.Guests.Count;
            var lines = g.Core.today.lines.Sum(l => l.amount);
            StaffFloor.TryWindow();
            g.Find<RoomVisits>().PeekNow();
            g.Find<StageRoom>().TurnHeads(true);
            ChipCount.Begin(true);
            Assert.AreEqual((cash, guests), (g.Cash, Night.Guests.Count));
            Assert.AreEqual(lines, g.Core.today.lines.Sum(l => l.amount), .001f);
        }
    }
}
