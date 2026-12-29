using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Fedai yakaladığı hileciyi kapıya kadar götürür, arada bir kamera da iner (#929). Yakalamanın hesabı aynı kalır.
    public class CheatEscortTests
    {
        class Fight : BrawlEvent { public override float Chance => 0; }

        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        bool oldLook;
        Game g;
        Staff staff;
        NightShift shift;
        NightFloor floor;
        HiddenGuests hidden;
        Events events;
        bool oldFewer;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI, oldLook) = (World.I, Crowd.I, StoryUI.I, Settings.CloseUps);
            (oldFewer, Effects.Fewer) = (Effects.Fewer, false); // oyuncunun ayarı açıksa kısa sahne oynar
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            Make();
        }

        void Make()
        {
            staff = new Staff();
            shift = new NightShift();
            floor = new NightFloor();
            hidden = new HiddenGuests();
            events = new Events(new CheatEvent(), new Fight(), new BrawlCard());
            g = Tests.Make.Map(staff, shift, floor, hidden, events);
            g.Core.seed = 1;
            Assert.IsTrue(g.MoveIn(Tests.Make.Room(2), 1500));
            g.Core.night = 2;
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            Rebuild();
            Random.InitState(1);
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Effects.Fewer = oldFewer;
            if (Settings.CloseUps != oldLook) Settings.CloseUps = oldLook;
            Game.Close();
            StaffFloor.DropErrands();
            if (around) Object.DestroyImmediate(around);
            Surroundings.I = null;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));

        void Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (id, x, z);
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            world.items[id] = p;
            Rebuild();
        }

        void Frame()
        {
            g.Tick(.05f);
            foreach (var a in crowd.all.ToArray()) if (a) { a.Step(.05f); if (a) a.body.Advance(.05f); }
        }

        Agent Guard => crowd.all.Find(a => a && a.role == Role.Guard);

        /// Slotlu salon, bir fedai, oturan müşteriler; sonra biri hileci olur ve 4.1 başlar.
        Live Catch(bool guard = true)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar
            Put("slot", 1, -2, 3);
            Put("slot", 2, 2.5f, 3);
            if (guard) Assert.IsNotNull(staff.ForceHire(Role.Guard));
            StaffFloor.Sync(true);
            g.Set(Stat.Cash, 9000, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 1200 && !shift.Sim.Inside.Any(x => floor.BodyOf(x) is { } b && b && b.Using); i++) Frame();
            foreach (var x in shift.Sim.Inside) if (floor.BodyOf(x) is not { } b || !b || !b.Using) x.vip = true;
            var live = events.Start("4.1");
            Assert.IsNotNull(live, "olay başlamadı");
            return live;
        }

        /// Her tohumda başka bedende bir hileci gelir: tutuş hepsinde oturur.
        [TestCase(1)] [TestCase(5)] [TestCase(12)] [TestCase(20)] public void The_guard_walks_the_cheat_to_the_door(int seed)
        {
            g.Core.seed = seed;
            Random.InitState(seed);
            Settings.CloseUps = true;
            var live = Catch();
            var (guard, cheat) = (Guard, live.agent);
            Assert.IsTrue(live.Quiet, "fedai kendisi gider");
            for (int i = 0; i < 400 && events.Lives.Count > 0; i++) Frame();
            Assert.AreEqual(Leave.SentAway, live.guest.why);
            Assert.IsTrue(guard.Escorting);
            Assert.IsTrue(cheat.Held);
            Assert.IsFalse(cheat.HasChips, "fişleri kasaya götürmez");
            Assert.IsNotNull(world.GetComponentInChildren<DroppedChips>(), "fişleri düşürdü");

            bool gripped = false;
            float miss = 0;
            int shots = 0;
            float start = (cheat.Pos2 - crowd.DoorInside).magnitude, close = start;
            for (int i = 0; i < 600 && guard.Escorting; i++)
            {
                Frame();
                if (!guard.Escorting || !cheat) break;
                Assert.IsFalse(StaffFloor.IsBusy(guard), "fedai yeni işe gidebilir");
                if (guard.body.holding)
                {
                    gripped = true;
                    Assert.AreSame(cheat.body, guard.body.holding);
                    Assert.Less((guard.Pos2 - cheat.Pos2).magnitude, .7f, "yanından ayrılmaz");
                    if (guard.EscortTime > 2) { cheat.body.PoseAt(0); guard.body.PoseAt(0); miss += guard.body.GripMiss; shots++; }
                }
                else Assert.IsFalse(gripped, "yolda bırakmaz");
                close = (cheat.Pos2 - crowd.DoorInside).magnitude;
            }
            Assert.IsTrue(gripped, "tutmadı");
            Assert.IsTrue(guard.body.Drawn);
            Assert.Greater(shots, 20);
            Assert.Less(miss / shots, .06f, "eli havada kaldı");
            Assert.Less(close, .6f, "kapıya varmadı");
            Assert.IsFalse(guard.Escorting);
            Assert.IsTrue(world.nav.IsFree(guard.Pos), "fedai kapıda sıkışmaz");
            for (int i = 0; i < 200; i++) Frame();
            Assert.IsTrue(guard && guard.StateName is "Think" or "Walk", "işine döner");
            Assert.IsFalse(TableLook.On, "ekran yokken kamera inmez");
            Assert.AreEqual(0, hidden.Data.look);
        }

        // ---------- kapı dışarı (#1210) ----------
        /// Çevreyi kurar, kapının içine tutulmuş bir hileci koyar ve atılana kadar oynatır.
        (Agent guard, ThrownGuest cheat) ThrowOut(string figure = null)
        {
            LogAssert.ignoreFailingMessages = true;
            around = new GameObject("Around");
            Surroundings.I = around.AddComponent<Surroundings>();
            Surroundings.I.UseRoot(around);
            Assert.IsNotNull(staff.ForceHire(Role.Guard));
            StaffFloor.Sync(true);
            g.Set(Stat.Cash, 9000, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            return ThrowNext(figure);
        }

        (Agent guard, ThrownGuest cheat) ThrowNext(string figure = null)
        {
            if (figure != null) { var l = Look.For(Role.Guest); l.figure = figure; crowd.nextLook = l; }
            var guard = Guard;
            guard.LetGo();
            var cheat = crowd.SendInside(guard.Pos2 + new Vector2(-.5f, 0)); // yanında başlar: yetişmesi beklenmez
            cheat.SendOut();
            guard.TakeOut(cheat);
            var body = cheat.gameObject;
            for (int i = 0; i < 900 && body && !body.GetComponent<ThrownGuest>(); i++) Frame();
            Assert.IsTrue(body, "atılmadan kayboldu");
            return (guard, body.GetComponent<ThrownGuest>());
        }
        GameObject around;

        [Test] public void A_thrown_cheat_lands_gets_up_and_limps_away()
        {
            var (guard, cheat) = ThrowOut();
            Assert.IsNotNull(cheat, "atılmadı");
            Assert.IsFalse(crowd.all.Any(a => a && a.gameObject == cheat.gameObject), "kalabalıkta kaldı");
            Assert.IsFalse(guard.Escorting);
            var body = cheat.GetComponent<PersonBody>();
            float high = 0, low = 9, door = crowd.DoorInside.x;
            for (float t = 0; t < ThrownGuest.Whole(cheat.Kind) + .2f && cheat; t += .05f)
            {
                cheat.Step(.05f);
                if (!cheat) break;
                body.PoseAt(t);
                float hip = body.transform.TransformPoint(0, body.HipNow, 0).y;
                (high, low) = (Mathf.Max(high, hip), Mathf.Min(low, hip));
                Assert.Greater(hip, .05f, "yere gömüldü");
            }
            Assert.IsFalse(cheat, "yerde kaldı");
            Assert.IsTrue(body, "kalkmadan silindi");
            Assert.Greater(high, .55f, "havalanmadı");
            Assert.Less(low, .2f, "yere kapaklanmadı");
            Assert.Less(body.transform.position.x, door - 1, "kaldırıma çıkmadı");
            Assert.Less(Vector3.Angle(body.transform.up, Vector3.up), 1, "ayağa kalkmadı");
            var walk = body.GetComponent<Passer>();
            Assert.IsNotNull(walk);
            Assert.AreEqual(PersonBody.TossPose.Limp, body.Tossing);
            for (int i = 0; i < 400 && walk; i++) walk.Step(.05f);
            Assert.IsFalse(body, "sahneden silinmedi");
        }

        [Test] public void Two_in_a_row_fly_differently_and_quickly()
        {
            var next = Agent.NextThrow;
            Assert.AreEqual(next, ThrowOut().cheat.Kind);
            Assert.AreNotEqual(next, Agent.NextThrow, "sıradaki aynı biçimde uçacak");
            foreach (var k in new[] { Throw.Fling, Throw.Kick }) Assert.LessOrEqual(Agent.Wind + ThrownGuest.Whole(k), 3);
        }

        [Test] public void With_fewer_effects_he_only_trips()
        {
            bool was = Effects.Fewer;
            try
            {
                Effects.Fewer = true;
                Assert.AreEqual(Throw.Trip, ThrowOut().cheat.Kind);
            }
            finally { Effects.Fewer = was; }
        }

        [Test] public void The_guard_can_leave_for_a_new_job_at_the_door()
        {
            LogAssert.ignoreFailingMessages = true;
            around = new GameObject("Around");
            Surroundings.I = around.AddComponent<Surroundings>();
            Surroundings.I.UseRoot(around);
            staff.ForceHire(Role.Guard);
            StaffFloor.Sync(true);
            g.Set(Stat.Cash, 9000, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var guard = Guard;
            var cheat = crowd.SendInside(guard.Pos2 + new Vector2(-.5f, 0));
            cheat.SendOut();
            guard.TakeOut(cheat);
            for (int i = 0; i < 900 && guard.body.Tossing == PersonBody.TossPose.None; i++) Frame();
            Assert.AreNotEqual(PersonBody.TossPose.None, guard.body.Tossing, "atmaya başlamadı");
            Assert.IsTrue(StaffFloor.Send(guard, new Vector2(0, -2), Act.Look, 1, null));
            Assert.IsFalse(guard.Escorting);
            Assert.AreEqual(PersonBody.TossPose.None, guard.body.Tossing);
            Assert.IsTrue(!cheat || !cheat.Held && cheat.body.Tossing == PersonBody.TossPose.None);
            for (int i = 0; i < 300 && crowd.all.Contains(cheat); i++) Frame();
            Assert.IsFalse(crowd.all.Contains(cheat), "hileci kendi çıkar");
        }

        [Test] public void Nobody_stays_on_the_ground_when_the_night_ends()
        {
            var (_, cheat) = ThrowOut();
            cheat.Step(.3f);
            Assert.IsTrue(cheat.Down);
            var body = cheat.gameObject;
            Assert.IsTrue(g.SkipNight());
            Assert.AreEqual(Phase.Report, g.Phase);
            cheat.Step(.05f);
            Assert.IsFalse(body, "raporda havada kaldı");
        }

        [TestCase("local_behcet", true)] [TestCase("tourist_yusuf", true)] [TestCase("guest_arda", false)]
        public void The_hat_flies_after_its_owner(string figure, bool hat)
        {
            var (_, cheat) = ThrowOut(figure);
            var body = cheat.GetComponent<PersonBody>();
            int Corners() => body.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.triangles.Length;
            int bare = Corners();
            Assert.AreEqual(hat, around.transform.Find("Hat") != null);
            while (cheat) cheat.Step(.05f);
            Assert.IsNull(around.transform.Find("Hat"), "şapka yerde kaldı");
            if (hat) Assert.Greater(Corners(), bare + 900, "takmadı");
            else Assert.AreEqual(bare, Corners());
        }

        [Test] public void A_new_job_comes_first()
        {
            var live = Catch();
            var (guard, cheat) = (Guard, live.agent);
            for (int i = 0; i < 400 && !guard.body.holding; i++) Frame();
            Assert.IsTrue(guard.Escorting);
            Assert.IsTrue(StaffFloor.Send(guard, new Vector2(0, -2), Act.Look, 1, null));
            Assert.IsFalse(guard.Escorting);
            Assert.IsFalse(cheat.Held);
            Assert.IsTrue(!guard.body.holding && !cheat.body.heldBy);
            for (int i = 0; i < 400 && cheat && cheat.StateName != "Exit"; i++) Frame();
            Assert.IsTrue(!cheat || cheat.StateName == "Exit", "hileci kendi çıkar");
        }

        [Test] public void The_cheat_stays_seated_while_the_guard_comes()
        {
            var live = Catch();
            var cheat = live.agent;
            Assert.IsTrue(cheat.Using && cheat.Awaited);
            var seat = cheat.seat;
            for (int i = 0; i < 400 && events.Lives.Count > 0; i++)
            {
                Assert.AreSame(seat, cheat.seat, "molaya kalktı");
                Frame();
            }
            Assert.IsFalse(cheat.Awaited);
            Assert.IsTrue(cheat.Held);
        }

        [Test] public void The_guard_goes_to_the_seat_of_a_walking_cheat()
        {
            var live = Catch();
            var (cheat, slot) = (live.agent, world.items.Values.First(p => p.seats.Contains(live.agent.seat)));
            Assert.AreEqual(cheat.seat.Pos, live.what.Meet(live));
            var free = slot.seats.First(s => !s.user);
            cheat.StandUp();
            for (int i = 0; i < 40 && cheat.StateName == "StandUp"; i++) cheat.Step(.05f);
            Assert.AreEqual(live.At, live.what.Meet(live), "yeri yoksa olduğu yer");
            Assert.IsTrue(cheat.GoToSeat(free));
            Assert.AreEqual("Walk", cheat.StateName);
            Assert.AreEqual(free.Pos, live.what.Meet(live));
        }

        [Test] public void A_guard_far_away_holds_nobody()
        {
            Settings.CloseUps = true;
            var live = Catch();
            var (guard, cheat) = (Guard, live.agent);
            Assert.IsNotNull(cheat);
            var at = guard.transform.position;
            guard.transform.position = cheat.transform.position + new Vector3(HiddenNumbers.Grab + 1, 0, 0);
            hidden.TakeOut(cheat, guard, cheat.seat);
            Assert.IsFalse(guard.Escorting);
            Assert.IsNull(world.GetComponentInChildren<DroppedChips>());
            guard.transform.position = at;
        }

        [Test] public void A_click_keeps_the_old_way_out()
        {
            var live = Catch();
            live.Quiet = false; // oyuncu tıkladı, fedai sonra gitti
            for (int i = 0; i < 400 && events.Lives.Count > 0; i++) Frame();
            Assert.AreEqual(Leave.SentAway, live.guest.why);
            Assert.IsFalse(Guard.Escorting);
            Assert.IsNull(world.GetComponentInChildren<DroppedChips>());
        }

        [Test] public void Without_a_guard_nobody_holds_anyone()
        {
            var live = Catch(false);
            Assert.IsFalse(live.Quiet);
            events.Attend(live);
            Assert.IsFalse(live.agent && live.agent.Held);
        }

        [Test] public void The_camera_comes_down_only_now_and_then()
        {
            Settings.CloseUps = true;
            Assert.IsTrue(hidden.MayLook);
            hidden.Data.look = 5;
            foreach (var (night, may) in new[] { (5, false), (6, false), (7, false), (8, true), (20, true) })
            {
                g.Core.night = night;
                Assert.AreEqual(may, hidden.MayLook, night + ". gece");
            }
            Settings.CloseUps = false;
            Assert.IsFalse(hidden.MayLook, "ayar kapalı");
        }

        [Test] public void No_camera_during_a_fight()
        {
            Settings.CloseUps = true;
            Catch(false);
            for (int i = 0; i < 1200 && shift.Sim.Inside.Count(x => !x.vip) < 3; i++) Frame(); // kavgaya iki kişi gerek
            Assert.IsTrue(hidden.MayLook);
            Assert.IsNotNull(events.Start("1.2"));
            Assert.IsFalse(hidden.MayLook);
        }

        [Test] public void The_last_night_is_saved_and_old_saves_load()
        {
            hidden.Data.look = 7;
            string json = hidden.SaveJson();
            StringAssert.Contains("7", json);
            var other = new HiddenGuests();
            other.LoadJson("{}");
            Assert.AreEqual(0, other.Data.look);
            other.LoadJson(json);
            Assert.AreEqual(7, other.Data.look);
        }

        [Test] public void The_catch_is_a_short_look()
        {
            Assert.That(TableLook.Stay, Is.InRange(1.5f, 2));
            Assert.Less(TableLook.CatchDown, TableLook.Down);
            Assert.Less(TableLook.CatchUp, TableLook.Up);
            Assert.AreEqual(1, TableLook.Near(TableLook.CatchDown, -1, 0, 1, TableLook.CatchDown));
            float last = 0;
            for (float t = 0; t < TableLook.CatchDown; t += 1 / 60f)
            {
                float now = TableLook.Near(t, -1, 0, 1, TableLook.CatchDown);
                Assert.That(now - last, Is.InRange(0, .04f), "sıçramaz");
                last = now;
            }
            Assert.IsFalse(TableLook.Go(null, null, null));
            Assert.IsFalse(TableLook.Catching);
        }

        [Test] public void The_chips_fall_once_and_disappear()
        {
            var chips = DroppedChips.Drop(new Vector3(1, 0, 1));
            float high = chips.transform.GetChild(0).position.y;
            Assert.Greater(high, .5f);
            for (int i = 0; i < 40; i++) chips.Step(.05f);
            foreach (Transform c in chips.transform)
            {
                Assert.Less(c.position.y, .02f, "yerde");
                Assert.Less((c.position - new Vector3(1, 0, 1)).magnitude, .5f, "dağılmaz");
            }
            for (int i = 0; i < 400 && chips; i++) chips.Step(.05f);
            Assert.IsFalse(chips);
        }
    }
}
