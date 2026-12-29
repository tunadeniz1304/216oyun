using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tests
{
    public class BigSlotKenoTests
    {
        const string Slot = GiantSlotPack.Id, Keno = KenoPack.Id;
        World previous, world;
        bool fewer, oldMenu;

        [SetUp] public void Up()
        {
            Game.Close();
            previous = World.I;
            oldMenu = GameMode.OldMenu;
            GameMode.OldMenu = false;
            fewer = Effects.Fewer;
            Effects.Fewer = false;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous;
            GameMode.OldMenu = oldMenu;
            if (Effects.Fewer != fewer) Effects.Fewer = fewer;
        }

        static ItemData Item(string key) => Catalog.Get(key).NewData();
        PlacedItem Place(string key)
        {
            if (!world)
            {
                world = World.I = new GameObject("BigSlotKenoWorld").AddComponent<World>();
                (world.data.room.w, world.data.room.d) = (12, 10);
                world.room = new GameObject("BigSlotKenoRoom").AddComponent<RoomView>();
                world.room.transform.SetParent(world.transform);
            }
            var d = Item(key);
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            return world.Add(d);
        }

        // ---------- kasanın payı ----------
        [TestCase(Slot, 85)] [TestCase(Slot, 90)] [TestCase(Slot, 95)] [TestCase(Keno, 0)]
        public void House_keeps_what_the_card_says_over_a_hundred_thousand_hands(string key, int payout)
        {
            var d = Item(key);
            if (payout > 0) HouseEdge.SetPayout(d, payout);
            float edge = HouseEdge.Edge(d);
            StringAssert.Contains(EdgePanel.Percent(edge), EdgePanel.Say(d, 3));
            Assert.AreEqual(payout > 0 ? (100 - payout) / 100f : .0842f, edge, .0001f);
            var table = new GameTable { type = key, edge = edge };
            var dice = new Random(973);
            for (int i = 0; i < 100000; i++) table.Hand(10, dice);
            Assert.AreEqual(edge, (double)table.take / table.bets, .002, "gece hesabı");
            // gecenin şans düzeltmesi olmadan, oyunun kendi kuralı
            long kept = 0;
            for (int i = 0; i < 400000; i++) kept += HouseEdge.Deal(HouseEdge.Of(key), 10, edge, dice);
            Assert.AreEqual(edge, kept / 4000000.0, .02, "kuralın kendisi");
        }

        [Test] public void Keno_pays_for_two_or_three_of_three_numbers_as_often_as_real_draws()
        {
            var dice = new Random(80);
            var seen = new Dictionary<int, int>();
            const int n = 200000;
            for (int i = 0; i < n; i++)
            {
                int gain = HouseEdge.Deal(HouseEdge.Of(Keno), 10, KenoPack.Edge, dice);
                seen[gain] = seen.GetValueOrDefault(gain) + 1;
            }
            CollectionAssert.AreEquivalent(new[] { 10, -30, -250 }, seen.Keys);
            Assert.AreEqual(.1388, seen[-30] / (double)n, .003);
            Assert.AreEqual(.0139, seen[-250] / (double)n, .001);
            Assert.AreEqual(25, CostNumbers.BigPay(HouseEdge.Of(Keno)));
            Assert.IsNull(HouseEdge.NextRule(Keno, KenoPack.Edge), "tek kural, gece yükseltilmez");
        }

        [Test] public void Both_open_in_the_casino_without_a_dealer()
        {
            foreach (var (key, name, price, seats) in new[] { (Slot, "Giant slot", 2500, 2), (Keno, "Keno", 1500, 3) })
            {
                Assert.AreEqual(name, HouseEdge.Of(key).name);
                Assert.AreEqual(price, ItemStats.Price(Item(key)));
                Assert.IsFalse(HouseEdge.NeedsDealer(key));
                Assert.IsTrue(Catalog.Get(key).Machine);
                CollectionAssert.Contains(VenueDefs.Of(3).games, key);
                CollectionAssert.DoesNotContain(VenueDefs.Of(2).games, key);
                var built = Catalog.Build(Item(key));
                Assert.AreEqual(seats, built.seats.Count);
                Assert.IsTrue(built.seats.All(s => s.kind == SeatKind.Table && s.height == 0), "ayakta oynanır");
                int triangles = built.mesh.triangles.Length / 3 + built.partMeshes.Sum(p => p.mesh.triangles.Length / 3);
                Assert.Less(triangles, 14000, name);
                TestContext.Out.WriteLine($"{name}: {triangles} üçgen");
            }
            Assert.IsTrue(WallBacked.Is(Keno));
            Assert.IsFalse(WallBacked.Is(Slot));
        }

        // ---------- dev slot ----------
        [Test] public void Two_players_share_every_spin()
        {
            var plan = new NightPlan { seed = 973, tier = 3 };
            plan.tables.Add(new GameTable { type = Slot, seats = 2, edge = .1f });
            var sim = new NightSim(plan);
            var players = sim.Bring(GuestType.Gambler, 2, gap: .25f);
            var spins = new List<(float time, int kind)>();
            sim.Played += (g, t, gain) => spins.Add((sim.Time, gain > 0 ? -1 : -gain / g.bet));
            sim.Run(28);
            var together = spins.GroupBy(s => s.time).Where(g => g.Count() == 2).ToList();
            Assert.GreaterOrEqual(together.Count, 4);
            foreach (var spin in together) Assert.AreEqual(1, spin.Select(s => s.kind).Distinct().Count());
            var times = spins.Select(s => s.time).Distinct().ToList();
            for (int i = 1; i < times.Count; i++) Assert.GreaterOrEqual(times[i] - times[i - 1], 3);
            Assert.IsTrue(players.All(g => g.hands > 0));
        }

        [Test] public void Reels_stop_in_order_and_the_lever_comes_back()
        {
            var item = Place(Slot);
            var screen = item.Screen;
            var lever = screen.transform.parent.Find(GiantReels.Lever);
            var round = Machines.Sample(item.data, true, new Random(5));
            Assert.IsInstanceOf<GiantRound>(round);
            Assert.Less(ScreenArt.Length(round), HouseEdge.Of(Slot).pace, "sıradaki el beklemez");
            screen.Play(round);
            Assert.IsFalse(screen.Told);
            screen.Step(.4f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, lever.localRotation), 50);
            screen.Step(1.6f);
            Assert.IsTrue(screen.Told);
            Assert.AreEqual(0, Quaternion.Angle(Quaternion.identity, lever.localRotation), .1f);
            Assert.AreEqual(1, ((GiantRound)round).stops.Distinct().Count());
            var stopped = screen.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 0; i < 30; i++) screen.Step(.1f);
            Assert.IsNull(screen.Round);
            Assert.AreSame(stopped, screen.GetComponent<MeshFilter>().sharedMesh, "makaralar durduğu yerde kalır");
            Assert.IsTrue(screen.transform.parent.Find(GiantReels.Bulbs).gameObject.activeSelf);

            // yarıda bozulursa kol havada kalmaz
            screen.Play(round);
            screen.Step(.4f);
            screen.On = false;
            Assert.AreEqual(0, Quaternion.Angle(Quaternion.identity, lever.localRotation), .1f);
        }

        // ---------- Keno ----------
        [Test] public void Numbers_are_drawn_when_the_clock_moves_ten_minutes()
        {
            var plan = new NightPlan { seed = 80, tier = 3 };
            plan.tables.Add(new GameTable { type = Keno, seats = 3, edge = KenoPack.Edge });
            var sim = new NightSim(plan);
            sim.Bring(GuestType.Local, 3, gap: 0);
            var draws = new HashSet<float>();
            sim.Played += (g, t, gain) => draws.Add(sim.Time);
            sim.Run(30);
            int Tens(float time) => (int)(Tuning.MinutesOpen(3) / 10f * time / Tuning.NightLength + .001f);
            Assert.GreaterOrEqual(draws.Count, 12);
            foreach (float time in draws) Assert.AreEqual(1, Tens(time) - Tens(time - NightSim.Step), $"{time} çekiliş dakikası değil");
            Assert.AreEqual(draws.Count, draws.Select(Tens).Distinct().Count(), "dakikada bir çekiliş");
        }

        static (NightSim sim, int fromBar, int most) FullHouse(int stools, bool bar = true, bool open = true, GuestType kind = GuestType.Local, bool keno = true)
        {
            var plan = new NightPlan { seed = 9, tier = 3, bar = bar, stools = stools };
            plan.tables.Add(new GameTable { id = 1, type = "roulette", seats = 1, edge = .027f });
            if (keno) plan.tables.Add(new GameTable { id = 2, type = Keno, seats = 0, edge = KenoPack.Edge, open = open });
            var sim = new NightSim(plan);
            sim.Bring(kind, 5, gap: 0);
            int tickets = 0, most = 0;
            var now = new Dictionary<float, int>();
            sim.Played += (g, t, gain) =>
            {
                if (t.id != 2) return;
                Assert.IsNull(g.table, "bardaki masaya oturmaz");
                Assert.IsTrue(g.atBar);
                tickets++;
                now[sim.Time] = now.GetValueOrDefault(sim.Time) + 1;
                most = Mathf.Max(most, now[sim.Time]);
            };
            sim.Run(24);
            return (sim, tickets, most);
        }

        [Test] public void Guests_waiting_at_the_bar_join_the_draw()
        {
            var (sim, tickets, most) = FullHouse(3);
            Assert.Greater(tickets, 0);
            Assert.AreEqual(3, most, "tabure kadar oyuncu");
            var keno = sim.Plan.tables[1];
            Assert.AreEqual(tickets, keno.hands);
            Assert.AreEqual(keno.take + sim.Plan.tables[0].take, sim.Take);
            // bardan oynayan sabrı bitince küsmez, oynamış sayılır; taburesiz kalan küser
            Assert.IsTrue(sim.Guests.Where(g => g.hands > 0).All(g => g.why != Leave.NoSeat));
            Assert.IsTrue(sim.Guests.Any(g => g.why == Leave.NoSeat));
        }

        [Test] public void Nobody_plays_from_a_closed_bar_or_board()
        {
            Assert.AreEqual(0, FullHouse(3, bar: false).fromBar);
            Assert.AreEqual(0, FullHouse(3, open: false).fromBar);
            Assert.AreEqual(0, FullHouse(0).fromBar);
            Assert.AreEqual(0, FullHouse(3, kind: GuestType.Cheat).fromBar);
            var (sim, _, _) = FullHouse(3, keno: false);
            Assert.IsFalse(sim.Guests.Any(g => g.atBar), "Keno yoksa hiçbir şey değişmez");
        }

        [Test] public void Games_for_the_waiting_come_before_the_bar()
        {
            var plan = new NightPlan { seed = 9, tier = 3, bar = true, stools = 6 };
            plan.tables.Add(new GameTable { id = 1, type = "roulette", seats = 1, edge = .027f });
            plan.tables.Add(new GameTable { id = 2, type = Keno, seats = 0, edge = KenoPack.Edge });
            plan.pastimes.Add(new PlacedPastime { id = 3, type = "pooltable", places = 2 });
            var sim = new NightSim(plan);
            sim.Bring(GuestType.Local, 6, gap: 0);
            sim.Run(4);
            Assert.AreEqual(2, sim.Inside.Count(g => g.pastime != null));
            Assert.AreEqual(3, sim.Inside.Count(g => g.atBar));
            Assert.IsFalse(sim.Inside.Any(g => g.atBar && g.pastime != null));
            Assert.IsEmpty(new DoorQueue().Waiting(sim), "barda oturan kapıda beklemez");
        }

        [Test] public void Twenty_numbers_light_up_one_by_one_before_the_next_draw()
        {
            var item = Place(Keno);
            var round = (KenoRound)GamePacks.Of(Keno).ScreenHand(0, new Random(3));
            Assert.AreEqual(20, round.numbers.Distinct().Count());
            Assert.IsTrue(round.numbers.All(n => n is >= 1 and <= 80));
            Assert.Less(ScreenArt.Length(round), HouseEdge.Of(Keno).pace);
            Assert.AreEqual(0, round.Lit(0));
            Assert.Less(round.Lit(.4f), 10);
            Assert.AreEqual(20, round.Lit(round.EndAt.Value));
            Effects.Fewer = true;
            Assert.AreEqual(20, round.Lit(KenoRound.Start), "az ışıkta hepsi birden yanar");
            Effects.Fewer = false;

            var filter = item.Screen.GetComponent<MeshFilter>();
            item.Screen.Play(round);
            item.Screen.Step(.5f);
            int some = filter.sharedMesh.vertexCount;
            item.Screen.Step(.6f);
            Assert.Greater(filter.sharedMesh.vertexCount, some);
            Assert.IsTrue(item.Screen.Told);
        }

        [Test] public void Every_number_fits_inside_its_box()
        {
            var corners = Enumerable.Range(1, 80).Select(KenoLights.Corner).ToList();
            Assert.AreEqual(80, corners.Distinct().Count());
            foreach (var c in corners)
            {
                Assert.That(c.x, Is.InRange(0, KenoLights.Glass.cols - 9f));
                Assert.That(c.y, Is.InRange(0, KenoLights.Glass.rows - 7f));
            }
            Assert.Greater(corners[0].y, corners[79].y, "1 yukarıda, 80 aşağıda");
        }

        [Test]
        public void Giant_slot_and_keno_have_their_own_signature_sounds()
        {
            Assert.AreEqual("giantslot", GamePacks.Of(Slot).HandSound);
            Assert.AreEqual("giantslot", HallSounds.SoundOf(Slot));
            Assert.IsNull(TableSounds.Of(Slot), "ekran oyunu masa sesi değil");
            Assert.AreEqual("keno", GamePacks.Of(Keno).HandSound);
            Assert.AreEqual("keno", HallSounds.SoundOf(Keno));
            Assert.IsNull(TableSounds.Of(Keno), "ekran oyunu masa sesi değil");
            Assert.AreNotEqual("slot", GamePacks.Of(Slot).HandSound);
            Assert.AreNotEqual("peg", GamePacks.Of(Keno).HandSound);
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "giantslot"));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "keno"));
        }

        [TestCase(Slot, "giantslot")] [TestCase(Keno, "keno")]
        public void Machine_sounds_play_the_game_signature_at_hand_start(string key, string sound)
        {
            var item = Place(key);
            var heard = new List<string>();
            var machines = new MachineSounds
            {
                near = _ => 1,
                close = (s, _, _, _) => heard.Add(s),
                far = (s, _, _, _) => heard.Add(s),
            };
            item.Screen.Play(Machines.Sample(item.data, true, new Random(5)));
            machines.Step(world.items.Values, .05f);
            CollectionAssert.Contains(heard, sound);
        }

        // ---------- gece, rapor, kayıt ----------
        [TestCase(Slot)] [TestCase(Keno)]
        public void A_night_is_reported_by_name_and_comes_back_from_the_save(string key)
        {
            var shift = new NightShift();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines());
            g.NewGame(973);
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            g.Set(Stat.Cash, 60000, "test");
            var d = Item(key);
            d.id = 973;
            g.Venue.hall.items.Add(d);
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            string name = HouseEdge.Of(key).name;
            Assert.AreEqual(table.take, g.Report.lines.Single(r => !r.day && r.stat == Stat.Cash && r.why == name).amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop());
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single();
            Assert.AreEqual(key, again.type);
            Assert.AreEqual(HouseEdge.Edge(d), HouseEdge.Edge(again));
            Assert.IsNull(loaded.OutOfUse(again));
        }

        [TestCase(Slot)] [TestCase(Keno)]
        public void Dev_menu_plays_a_round_by_day(string key)
        {
            var item = Place(key);
            Assert.IsTrue(Machines.Preview(key));
            Assert.IsNotNull(item.Screen.Round);
        }
    }
}
