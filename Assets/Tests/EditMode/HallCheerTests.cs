using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Büyük kazancı salon da görür (#509): sevinç uzun sürer, yakındakiler ve krupiye bakar, masada para parlar.
    public class HallCheerTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; bool oldFewer;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false;
            (oldWorld, oldCrowd, oldUI, oldFewer) = (World.I, Crowd.I, StoryUI.I, Effects.Fewer);
            Effects.Fewer = false; // ayar bilgisayarda saklanır: açık kalmışsa uçan para 4'te kalır
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            Make.Map(); // masadaki top, zar ve ekranlar yalnız House Edge'de canlı
            world.data = new LayoutData(); world.data.room.w = 16; world.data.room.d = 14;
            Rebuild();
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close(); StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I, Effects.Fewer) = (oldWorld, oldCrowd, oldUI, oldFewer);
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));

        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (world.data.items.Count + 1, x, z); world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[d.id] = p; Rebuild(); return p;
        }

        Agent Person(Role r, Seat s)
        {
            var a = new GameObject(r.ToString()).AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(r, Vector2.zero, true); a.StartAt(s); crowd.all.Add(a); return a;
        }
        Agent Standing(float x, float z)
        {
            var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, new Vector2(x, z), true); a.Halt(Act.Look, 30); crowd.all.Add(a); return a;
        }
        List<Agent> Fill(PlacedItem p) => p.seats.Where(s => s.spec.kind is SeatKind.Table or SeatKind.Slot or SeatKind.Dealer).Select(s => Person(s.IsStaff ? Role.Dealer : Role.Guest, s)).ToList();

        static float Joy(Agent a) { float t = 0; a.Step(.05f); while (a.body.act == Act.Cheer && t < 10) { t += .05f; a.Step(.05f); } return t; }

        // ---------- sevinç ----------
        [Test] public void Big_winner_cheers_for_two_to_three_seconds()
        {
            var table = Put("hilo", 0, 0); var a = Fill(table).First(x => x.role == Role.Guest); a.Stay(1000);
            for (int i = 0; i < 20; i++) { new HallCheer().React(a, table, 0); Assert.That(Joy(a), Is.InRange(2f, 3f)); }
            Assert.AreEqual(Act.PlayTable, a.body.act, "sonra oyuna döner");
        }

        [Test] public void Short_cheer_is_as_before()
        {
            var a = Fill(Put("hilo", 0, 0)).First(x => x.role == Role.Guest);
            a.React(true); Assert.That(Joy(a), Is.InRange(1.3f, 1.5f), "küçük kazanç ve eski modlar");
            a.Celebrate(2.5f); Joy(a);
            a.React(true); Assert.That(Joy(a), Is.InRange(1.3f, 1.5f), "uzun sevinç sonrakine kalmaz");
        }

        [Test] public void Small_win_does_not_restart_the_long_cheer()
        {
            var a = Fill(Put("hilo", 0, 0)).First(x => x.role == Role.Guest);
            a.Celebrate(2.5f); for (int i = 0; i < 30; i++) a.Step(.05f);
            a.React(true);
            Assert.That(1.5f + Joy(a), Is.InRange(2.3f, 2.8f));
        }

        [Test] public void Winner_whose_time_is_up_leaves_after_the_cheer()
        {
            var table = Put("hilo", 0, 0); var a = Fill(table).First(x => x.role == Role.Guest);
            a.Celebrate(2.5f); a.Step(.05f); a.SendOut();
            float t = .05f; for (; t < 10 && a.StateName == "Use"; t += .05f) { Assert.AreEqual(Act.Cheer, a.body.act); a.Step(.05f); }
            Assert.That(t, Is.InRange(2.3f, 2.8f)); Assert.AreEqual("StandUp", a.StateName); Assert.IsNull(a.seat);
            var other = Fill(table).First(x => x.role == Role.Guest && x.seat != null); other.React(true); other.Step(.05f); other.SendOut();
            Assert.AreEqual("StandUp", other.StateName, "kısa sevinç bekletmez");
        }

        [Test] public void Winner_called_away_gets_up_after_the_cheer()
        {
            // RoomVisits: çıkmadan önce tuvalete ya da bara uğrayan
            var table = Put("hilo", 0, 0); var a = Fill(table).First(x => x.role == Role.Guest); a.Stay(1000); int asked = 0;
            a.Celebrate(2.5f); a.Step(.05f); a.SendOut(); a.wantsOut = false; a.brain = x => { asked++; x.Halt(Act.Idle, 99); }; a.StandUp();
            float t = .05f; for (; t < 10 && a.StateName == "Use"; t += .05f) { Assert.AreEqual(Act.Cheer, a.body.act); Assert.AreEqual(0, asked); a.Step(.05f); }
            Assert.That(t, Is.InRange(2.3f, 2.8f)); for (int i = 0; i < 20; i++) a.Step(.05f); Assert.AreEqual(1, asked, "sonra gideceği yeri sorar");
            var other = Fill(Put("hilo", 5, 0)).First(x => x.role == Role.Guest); other.StandUp(); Assert.AreEqual("StandUp", other.StateName, "sevinmeyen hemen kalkar");
        }

        // ---------- bakanlar ----------
        [Test] public void Dealer_and_nearest_guests_look()
        {
            var table = Put("roulette", -1, 0); var people = Fill(table); var winner = people.First(a => a.role == Role.Guest);
            var beside = Standing(winner.Pos2.x - 1.6f, winner.Pos2.y - 1.2f); var far = Standing(7, 6);
            var cheer = new HallCheer();
            Assert.IsTrue(cheer.React(winner, table, 10));
            Assert.AreSame(winner, cheer.Winner);
            Assert.AreEqual(1, cheer.Watching.Count(a => a.role == Role.Dealer), "krupiye");
            Assert.AreEqual(HallCheer.Most, cheer.Watching.Count(a => a.role == Role.Guest));
            CollectionAssert.Contains(cheer.Watching, beside, "yan taraftaki de bakar, yalnız masadakiler değil");
            CollectionAssert.DoesNotContain(cheer.Watching, far);
            CollectionAssert.DoesNotContain(cheer.Watching, winner);
            Assert.IsTrue(cheer.Watching.All(a => a.Glancing)); Assert.IsFalse(winner.Glancing);
        }

        [Test] public void Lonely_winner_still_gets_the_sparkle()
        {
            var table = Put("slot", 0, 0); var a = Person(Role.Guest, table.seats.First(s => s.spec.kind == SeatKind.Slot));
            var cheer = new HallCheer();
            Assert.IsTrue(cheer.React(a, table, 0)); Assert.IsEmpty(cheer.Watching); Assert.AreEqual(1, WinSpark.Shown);
            cheer.Clear(); Assert.AreEqual(0, WinSpark.Shown, "gece bitince söner");
        }

        [Test] public void Leaving_fighting_and_sad_guests_do_not_look()
        {
            var table = Put("slot", 0, 0); var winner = Person(Role.Guest, table.seats.First(s => s.spec.kind == SeatKind.Slot));
            var leaving = Standing(-1.5f, -1.5f); leaving.wantsOut = true;
            var fighter = Standing(1.5f, -1.5f); fighter.Halt(Act.Fight, 5);
            var cheer = new HallCheer(); cheer.React(winner, table, 0);
            Assert.IsEmpty(cheer.Watching);
        }

        [Test] public void Same_corner_looks_once_in_a_while()
        {
            var table = Put("hilo", 0, 0); var guests = Fill(table).Where(a => a.role == Role.Guest).ToList(); var cheer = new HallCheer();
            Assert.IsTrue(cheer.React(guests[0], table, 10));
            Assert.IsFalse(cheer.React(guests[1], table, 12), "az önce baktılar");
            guests[1].Step(.05f); Assert.AreEqual(Act.Cheer, guests[1].body.act, "kazanan yine sevinir");
            Assert.IsTrue(cheer.React(guests[1], table, 10 + HallCheer.RestHere + .1f));
            Assert.AreEqual(2, cheer.Noticed);
        }

        [Test] public void Winner_who_is_not_at_the_table_gets_only_the_icon()
        {
            var table = Put("hilo", 0, 0); var a = Standing(-3, -3); var cheer = new HallCheer(); int icons = 0; cheer.Started = _ => icons++;
            cheer.Won(a, table, 0);
            Assert.AreEqual(1, icons); Assert.AreEqual(0, cheer.Noticed); Assert.AreEqual(0, WinSpark.Shown); Assert.AreEqual(Act.Look, a.body.act);
        }

        // ---------- sonuç görününce ----------
        /// Masayı ve geceyi birlikte ilerletir; tepki başlayınca geçen süreyi verir.
        static float Until(HallCheer cheer, PlacedItem table, float most, System.Action onStart = null)
        {
            bool started = false; cheer.Started = _ => started = true; var taken = table.seats.Select(s => !s.IsStaff && s.user).ToList(); float t = 0;
            for (; t < most && !started; t += .05f) { table.Ball?.Step(.05f, true); table.Bets?.Step(.05f, taken); foreach (var m in table.Screens) m.Step(.05f); cheer.Tick(t); }
            if (started) onStart?.Invoke();
            return started ? t : -1;
        }

        [Test] public void Nobody_cheers_before_the_ball_drops()
        {
            var table = Put("roulette", 0, 0); var a = Fill(table).First(x => x.role == Role.Guest); var cheer = new HallCheer();
            table.Hand(); Assert.IsTrue(table.Ball.Spinning);
            cheer.Won(a, table, 0); a.Step(.05f); Assert.AreNotEqual(Act.Cheer, a.body.act, "top dönüyor");
            Assert.That(Until(cheer, table, 9, () => Assert.IsFalse(table.Ball.Spinning)), Is.InRange(RouletteBall.Seconds + HallCheer.Breath - .1f, RouletteBall.Seconds + HallCheer.Breath + .25f));
            a.Step(.05f); Assert.AreEqual(Act.Cheer, a.body.act); Assert.AreEqual(1, cheer.Noticed);
        }

        [TestCase("barbut"), TestCase("hilo")] public void Nobody_cheers_before_the_throw_lands(string type)
        {
            var table = Put(type, 0, 0); var a = Fill(table).First(x => x.role == Role.Guest); var cheer = new HallCheer(); int seat = table.seats.IndexOf(a.seat);
            table.Bets.Step(.05f, table.seats.Select(s => !s.IsStaff && s.user).ToList()); // oturdular
            table.Hand(); table.Bets.Played(seat, -400); cheer.Won(a, table, 0);
            float at = Until(cheer, table, 9, () => { Assert.IsTrue(table.Bets.Toss.Landed); Assert.IsTrue(table.Bets.Won(seat)); });
            Assert.That(at, Is.InRange(TableThrow.Land - .1f, HallCheer.Latest - .5f), "beklemeden zar durunca");
        }

        [Test] public void Slot_waits_for_the_reels()
        {
            var bank = Put("slot", 0, 0); var a = Person(Role.Guest, bank.seats.First(s => s.spec.kind == SeatKind.Slot)); var cheer = new HallCheer(); var round = MachineGames.Reels(9, new System.Random(2));
            cheer.Won(a, bank, 0); bank.Screens[bank.seats.IndexOf(a.seat)].Play(round); // ekran eli tepkiden sonra alır (Machines.Order)
            Assert.That(Until(cheer, bank, 9), Is.InRange(ScreenArt.End(round) + HallCheer.Breath - .1f, ScreenArt.End(round) + HallCheer.Breath + .2f), "üçüncü makara durunca");
        }

        [Test] public void Wins_in_the_same_throw_are_one_cheer()
        {
            var bank = Put("slot", 0, 0); var a = Person(Role.Guest, bank.seats.First(s => s.spec.kind == SeatKind.Slot)); var cheer = new HallCheer(); int started = 0; cheer.Started = _ => started++;
            cheer.Won(a, bank, 0); cheer.Won(a, bank, .5f); for (float t = .5f; t < 3; t += .1f) cheer.Tick(t);
            Assert.AreEqual(2, cheer.Wins); Assert.AreEqual(1, started);
        }

        [Test] public void Hidden_result_does_not_wait_forever_and_a_leaver_is_dropped()
        {
            var table = Put("roulette", 0, 0); var guests = Fill(table).Where(x => x.role == Role.Guest).ToList(); var cheer = new HallCheer(); int started = 0; cheer.Started = _ => started++;
            table.Hand(); cheer.Won(guests[0], table, 0); cheer.Won(guests[1], table, 0); guests[1].wantsOut = true;
            cheer.Tick(HallCheer.Latest - .1f); Assert.AreEqual(0, started, "top hiç durmadı");
            cheer.Tick(HallCheer.Latest + .1f); Assert.AreEqual(1, started, "giden sayılmaz");
        }

        // ---------- baş ----------
        /// Bir kare: PersonBody pozu kurar, bakış üstüne ekler.
        static void Frame(Agent a, Glance g, float dt) { a.body.PoseAt(0); g.Step(dt); }
        static float Head(Agent a) { var f = a.transform.Find("Rig/Hips/Torso/Head").forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }

        [Test] public void Head_turns_to_the_point_and_back()
        {
            var a = Person(Role.Guest, Put("hilo", 0, 0).seats.First(s => !s.IsStaff));
            a.body.PoseAt(0); float idle = Head(a), yaw = a.transform.eulerAngles.y;
            var p = a.transform.position + Quaternion.Euler(0, yaw + 70, 0) * Vector3.forward * 2;
            var g = Glance.At(a, p, .2f, 1);
            Frame(a, g, .1f); Assert.AreEqual(idle, Head(a), .01f, "daha fark etmedi");
            for (int i = 0; i < 12; i++) Frame(a, g, .05f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw + 70, Head(a))), 12, "kazanana bakıyor");
            Assert.AreEqual(yaw, a.transform.eulerAngles.y, .01f, "oturan yerinde dönmez");
            for (int i = 0; i < 40; i++) Frame(a, g, .05f);
            Assert.IsFalse(g.On); Assert.IsFalse(a.Glancing); Assert.AreEqual(idle, Head(a), .01f, "sonra önüne döner");
        }

        [Test] public void Head_never_turns_all_the_way_around()
        {
            var a = Person(Role.Guest, Put("hilo", 0, 0).seats.First(s => !s.IsStaff));
            var g = Glance.At(a, a.transform.position - a.transform.forward * 2 + a.transform.right * .2f, 0, 1);
            for (int i = 0; i < 12; i++) Frame(a, g, .05f);
            Assert.AreEqual(Glance.Most, Mathf.Abs(g.Yaw), .5f);
        }

        [Test] public void Paused_game_holds_the_head()
        {
            var a = Person(Role.Guest, Put("hilo", 0, 0).seats.First(s => !s.IsStaff));
            var g = Glance.At(a, a.transform.position + a.transform.right * 2, 0, 1);
            for (int i = 0; i < 8; i++) Frame(a, g, .05f);
            float held = Head(a); for (int i = 0; i < 30; i++) g.Step(0);
            Assert.AreEqual(held, Head(a), .001f);
        }

        // ---------- parıltı ----------
        [Test] public void Sparkle_ends_and_is_reused()
        {
            var s = WinSpark.Show(new Vector3(1, .8f, 2)); Assert.IsTrue(s.On); Assert.AreEqual(new Vector3(1, .8f, 2), s.transform.position);
            s.Step(.3f); float high = s.GetComponentsInChildren<Transform>().Max(t => t.position.y); Assert.Greater(high, 1);
            s.Step(0); Assert.AreEqual(high, s.GetComponentsInChildren<Transform>().Max(t => t.position.y), "duraklatınca havada kalır");
            var other = WinSpark.Show(Vector3.zero); Assert.AreNotSame(s, other, "biri sürerken ikincisi ayrı");
            s.Step(WinSpark.Seconds); Assert.IsFalse(s.On); Assert.IsFalse(s.gameObject.activeSelf);
            Assert.AreSame(s, WinSpark.Show(Vector3.one), "biten yeniden kullanılır");
            WinSpark.HideAll(); Assert.AreEqual(0, WinSpark.Shown);
        }

        [Test] public void Sparkle_is_over_the_winners_own_place()
        {
            foreach (var type in new[] { "slot", "roulette", "hilo", "barbut", "blackjack", "rocket", "videopoker" })
            {
                var item = Put(type, 0, 0); var foot = item.Footprint;
                foreach (var s in item.seats.Where(s => s.spec.kind is SeatKind.Table or SeatKind.Slot))
                {
                    var at = HallCheer.Top(s);
                    Assert.IsTrue(foot.Contains(new Vector2(at.x, at.z)), $"{type}: parıltı eşyanın dışında");
                    Assert.Less(new Vector2(at.x - s.Pos.x, at.z - s.Pos.z).magnitude, 1.2f, type);
                    Assert.Greater(at.y, .6f, type);
                }
                Object.DestroyImmediate(item.gameObject); world.items.Clear(); world.data.items.Clear();
            }
        }

        // ---------- nefes ve kademe (#921) ----------
        [Test] public void The_hall_holds_its_breath_before_the_cheer()
        {
            var bank = Put("slot", 0, 0); var a = Person(Role.Guest, bank.seats.First(s => s.spec.kind == SeatKind.Slot)); var near = Standing(-1.5f, -1.5f); var far = Standing(6, 5);
            var cheer = new HallCheer(); int started = 0; cheer.Started = _ => started++;
            Assert.AreEqual(1, cheer.Hum);
            cheer.Won(a, bank, 4.99f); cheer.Tick(5); // makine sonucu bir an sonra gösterir
            Assert.IsTrue(cheer.Breathing); Assert.AreEqual(HallCheer.BreathHum, cheer.Hum); Assert.AreEqual(0, started, "zil bekler"); Assert.IsFalse(WinGlow.On);
            Assert.IsTrue(a.body.Still(0)); Assert.IsTrue(near.body.Still(0)); Assert.IsFalse(far.body.Still(0), "bütün salon durmaz");
            cheer.Tick(5 + HallCheer.Breath - .05f); Assert.AreEqual(0, started);
            cheer.Tick(5 + HallCheer.Breath + .01f); Assert.AreEqual(1, started); Assert.IsTrue(WinGlow.On); Assert.IsFalse(cheer.Breathing);
            Assert.IsTrue(near.body.Still(HallCheer.Breath + .01f)); Assert.IsFalse(near.body.Still(.01f), "nefes biter");
        }

        [Test] public void A_win_while_the_light_is_on_does_not_wait()
        {
            var first = Put("slot", -5, 0); var second = Put("slot", 5, 0); Seat At(PlacedItem p) => p.seats.First(s => s.spec.kind == SeatKind.Slot);
            var a = Person(Role.Guest, At(first)); var b = Person(Role.Guest, At(second)); var cheer = new HallCheer(); int started = 0; cheer.Started = _ => started++;
            cheer.React(a, first, 0); Assert.IsTrue(WinGlow.On);
            cheer.Won(b, second, 2); cheer.Tick(2.01f); Assert.AreEqual(1, started); Assert.IsFalse(cheer.Breathing);
        }

        [Test] public void Fewer_effects_keeps_the_breath_and_lowers_the_tier()
        {
            bool old = Effects.Fewer; Effects.Fewer = true;
            try
            {
                var bank = Put("slot", 0, 0); var a = Person(Role.Guest, bank.seats.First(s => s.spec.kind == SeatKind.Slot)); var cheer = new HallCheer();
                cheer.Won(a, bank, 0, WinTier.Record); cheer.Tick(.01f); Assert.IsTrue(cheer.Breathing);
                cheer.Tick(HallCheer.Breath + .02f); Assert.AreEqual(WinTier.Record, cheer.Tier); Assert.LessOrEqual(WinSpark.Flying, WinSpark.Few);
            }
            finally { Effects.Fewer = old; }
        }

        [Test] public void Tiers_follow_the_bet_and_the_best_win_so_far()
        {
            Assert.AreEqual(WinTier.Nice, HallCheer.TierOf(20, 80, 0)); Assert.AreEqual(WinTier.Big, HallCheer.TierOf(20, 200, 0));
            Assert.AreEqual(WinTier.Big, HallCheer.TierOf(5, HallCheer.RecordFrom, 0), "küçük geceler rekor sayılmaz");
            Assert.AreEqual(WinTier.Record, HallCheer.TierOf(200, 900, 800)); Assert.AreEqual(WinTier.Nice, HallCheer.TierOf(200, 800, 800), "eşitlemek kırmak değildir");
        }

        [Test] public void Bigger_wins_throw_more_coins_and_only_a_record_turns_more_heads()
        {
            var table = Put("roulette", 0, 0); var winner = Fill(table).First(x => x.role == Role.Guest); for (int i = 0; i < 4; i++) Standing(-3 + i * 2, -4.8f);
            int coins = 0; var heads = new List<int>();
            foreach (WinTier tier in System.Enum.GetValues(typeof(WinTier)))
            {
                var cheer = new HallCheer(); cheer.Clear(); Assert.IsTrue(cheer.React(winner, table, 0, tier));
                Assert.Greater(WinSpark.Flying, coins); coins = WinSpark.Flying; Assert.AreEqual(tier, cheer.Tier); heads.Add(cheer.Watching.Count);
                foreach (var o in cheer.Watching) foreach (var g in o.GetComponents<Glance>()) Object.DestroyImmediate(g);
            }
            Assert.AreEqual(heads[0], heads[1]); Assert.Greater(heads[2], heads[1]);
        }

        [Test] public void The_hum_swells_and_settles()
        {
            var bank = Put("slot", 0, 0); var a = Person(Role.Guest, bank.seats.First(s => s.spec.kind == SeatKind.Slot)); var cheer = new HallCheer();
            cheer.React(a, bank, 3, WinTier.Record); cheer.Tick(3.9f); Assert.That(cheer.Hum, Is.InRange(1f, 1.33f)); cheer.Tick(6); Assert.AreEqual(1, cheer.Hum);
        }

        // ---------- gerçek gece ----------
        [Test] public void Only_big_wins_reach_the_hall()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar
            var staff = new Staff(); var shift = new NightShift(); var floor = new NightFloor();
            var g = Make.Map(staff, shift, floor); g.Core.seed = 5; Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            foreach (var i in world.items.Values.ToList()) Object.DestroyImmediate(i.gameObject); world.items.Clear(); world.data.items.Clear();
            for (int i = 0; i < 4; i++) Put("slot", -4.5f + i * 3, 2.5f);
            Random.InitState(5); StaffFloor.Sync(true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            int big = 0, hands = 0; shift.Sim.Played += (who, _, gain) => { if (floor.BodyOf(who) is not { } body) return; hands++; if (body.WatchingTable) return; /* başka masayı izleyen, kendi masasındaki kazanca sevinmez (#913) */ if (gain <= -who.bet * NightNumbers.BigWin) big++; };
            int most = 0;
            for (int i = 0; i < 4000 && g.Phase == Phase.Night; i++) { g.Tick(.05f); foreach (var a in crowd.all.ToArray()) if (a) a.Step(.05f); if (g.Phase == Phase.Night) { Assert.AreEqual(big, floor.Cheer.Wins); most = Mathf.Max(most, floor.Cheer.Noticed); } }
            Assert.Greater(hands, 50); Assert.Greater(big, 0, "bu tohumda büyük kazanç var"); Assert.Greater(most, 0, "salon en az birini gördü"); Assert.LessOrEqual(most, big);
        }
    }
}
