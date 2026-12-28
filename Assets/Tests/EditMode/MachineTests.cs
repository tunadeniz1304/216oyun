using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// Roket, mayın ve video pokerin kuralları: geri ödeme gerçekten bu kurallardan mı çıkıyor?
    public class MachineGameTests
    {
        static HouseEdge.GameInfo G(string key) => HouseEdge.Of(key);
        static T Play<T>(string key, float edge, Random dice, int bet = 10) where T : MachineRound { HouseEdge.Deal(G(key), bet, edge, dice); return (T)MachineGames.Last; }
        /// "KH 10S 2D" gibi yazılan kartlar.
        static int[] Cards(string text) => text.Split(' ').Select(c => { string rank = c[..^1]; return "2,3,4,5,6,7,8,9,10,J,Q,K,A".Split(',').ToList().IndexOf(rank) * 4 + "CDHS".IndexOf(c[^1]); }).ToArray();

        static IEnumerable<TestCaseData> Sliders() { foreach (var key in new[] { "rocket", "mines" }) for (int p = 92; p <= 97; p++) yield return new TestCaseData(key, p).SetName($"Payback_{key}_{p}"); }

        /// Gece hesabındaki makine: 100.000 oyun, yüzde kaydırıcının gösterdiği yüzde.
        [TestCaseSource(nameof(Sliders))] public void A_hundred_thousand_plays_pay_back_the_chosen_percent(string key, int percent)
        {
            var d = new ItemData { type = key }; HouseEdge.SetPayout(d, percent); float edge = HouseEdge.Edge(d); Assert.AreEqual((100 - percent) / 100f, edge, 1e-5f);
            var t = new GameTable { type = key, edge = edge, seats = 1 }; var dice = new Random(330); for (int i = 0; i < 100000; i++) t.Hand(20, dice);
            Assert.AreEqual(percent, 100 - 100f * t.take / t.bets, .2f, "gece hesabı");
            // gecenin şans düzeltmesi olmadan, yalnız oyunun kendi kuralı
            dice = new Random(percent); double back = 0; for (int i = 0; i < 100000; i++) { HouseEdge.Deal(G(key), 20, edge, dice); back += MachineGames.Last.pays; }
            TestContext.Out.WriteLine($"{key} {percent}: gece {100 - 100f * t.take / t.bets:0.00}, kural {back / 1000:0.00}"); Assert.AreEqual(percent, back / 1000, 1.5, "kuralın kendisi");
        }

        [TestCase(0, "9/6", 99.53)] [TestCase(1, "8/5", 97.29)] [TestCase(2, "6/5", 94.99)] public void A_hundred_thousand_hands_pay_back_the_chosen_table(int rule, string name, double payback)
        {
            var d = new ItemData { type = "videopoker" }; HouseEdge.SetRule(d, rule); StringAssert.StartsWith(name, G("videopoker").rules[rule].name); float edge = HouseEdge.Edge(d); Assert.AreEqual(payback, 100 - edge * 100, .02, "ekranda yazan");
            var t = new GameTable { type = "videopoker", edge = edge, seats = 1 }; var dice = new Random(330); for (int i = 0; i < 100000; i++) t.Hand(20, dice);
            double back = 100 - 100.0 * t.take / t.bets; TestContext.Out.WriteLine($"{name}: gece {back:0.00}"); Assert.AreEqual(payback, back, .3);
        }

        /// Her elin sıklığı, bütün el sayımıyla bulunan gerçek ihtimale yakın.
        [Test] public void Video_poker_hands_come_as_often_as_the_full_count_says()
        {
            double[] want = { .544798, .215356, .129297, .074456, .011220, .010865, .011513, .002363, .000107, .000025 }; var seen = new int[10]; var dice = new Random(5); const int n = 100000; for (int i = 0; i < n; i++) seen[(int)Play<PokerRound>("videopoker", .0501f, dice).hand]++;
            for (int h = 0; h < 10; h++) Assert.AreEqual(want[h], seen[h] / (double)n, 4 * Math.Sqrt(want[h] / n) + 1e-5, ((PokerHand)h).ToString()); Assert.AreEqual(want[0], MachineGames.Miss, 1e-9);
        }

        // ---------- roket ----------
        [Test] public void The_rocket_pays_only_when_the_guest_pulls_the_lever_in_time()
        {
            var dice = new Random(1); int two = 0, early = 0; const int n = 50000;
            for (int i = 0; i < n; i++)
            {
                int gain = HouseEdge.Deal(G("rocket"), 100, .05f, dice); var r = (RocketRound)MachineGames.Last; Assert.That(r.stop, Is.InRange(1.2f, 10)); Assert.That(r.crash, Is.InRange(1, 100)); Assert.AreEqual(r.crash >= r.stop, r.Won); Assert.AreEqual(r.Won ? r.stop : 0, r.pays);
                Assert.AreEqual(100 - r.pays * 100, gain, 1.01f, "ekrandaki kat ile ödenen para aynı değil"); if (r.crash >= 2) two++; if (r.stop < 2) early++;
            }
            Assert.AreEqual(.95 / 2, two / (double)n, .01); Assert.AreEqual(.6, early / (double)n, .01, "çoğu müşteri erken bırakır");
        }

        // ---------- mayın ----------
        [Test] public void The_mines_board_is_honest()
        {
            var dice = new Random(2); var won = new int[9];
            for (int i = 0; i < 60000; i++)
            {
                int gain = HouseEdge.Deal(G("mines"), 100, .05f, dice); var r = (MinesRound)MachineGames.Last; int mines = 0, all = 0; for (int k = 0; k < 25; k++) { if (r.mines[k]) mines++; all |= 1 << r.order[k]; } if (mines != 5 || all != (1 << 25) - 1 || r.opened is < 1 or > 8) Assert.Fail($"{mines} mayın, {r.opened} kutu");
                for (int k = 0; k < r.opened; k++) if (r.mines[r.order[k]] != (!r.Won && k == r.opened - 1)) Assert.Fail("mayın yanlış yerde"); Assert.AreEqual(100 - r.pays * 100, gain, 1.01f); if (r.Won) { Assert.AreEqual(r.PaysAt(r.opened), r.pays); won[r.opened]++; }
            }
            var a = Play<MinesRound>("mines", .05f, dice); for (int k = 1; k < 9; k++) { Assert.Greater(a.PaysAt(k), a.PaysAt(k - 1)); Assert.AreEqual(.95, a.PaysAt(k) * MachineGames.Clear(k), 1e-6); if (k > 1) Assert.Greater(won[k], 0, k + " kutu"); }
            Assert.AreEqual(20 / 25.0 * 19 / 24 * 18 / 23, MachineGames.Clear(3), 1e-12); Assert.AreEqual(1.92f, a.PaysAt(3), .005f);
        }

        // ---------- video poker ----------
        [TestCase("AH KH QH JH 10H", PokerHand.Royal)] [TestCase("9S KS QS JS 10S", PokerHand.StraightFlush)] [TestCase("AD 2D 3D 4D 5D", PokerHand.StraightFlush)] [TestCase("7C 7D 7H 7S 2C", PokerHand.Four)] [TestCase("7C 7D 7H 2S 2C", PokerHand.FullHouse)] [TestCase("2C 7C 9C JC KC", PokerHand.Flush)]
        [TestCase("AC 2D 3H 4S 5C", PokerHand.Straight)] [TestCase("10C JD QH KS AC", PokerHand.Straight)] [TestCase("QC KD AH 2S 3C", PokerHand.Nothing)] [TestCase("7C 7D 7H 3S 2C", PokerHand.Three)] [TestCase("7C 7D 3H 3S 2C", PokerHand.TwoPair)] [TestCase("JC JD 3H 4S 2C", PokerHand.Jacks)] [TestCase("10C 10D 3H 4S 2C", PokerHand.Nothing)]
        public void Hands_are_read_right(string cards, PokerHand want) => Assert.AreEqual(want, MachineGames.HandOf(Cards(cards)));

        [TestCase("AH KH QH JH 10H", "AH KH QH JH 10H")] [TestCase("AH KH QH JH 3H", "AH KH QH JH")] [TestCase("7C 7D 7H 2S 2C", "7C 7D 7H 2S 2C")] [TestCase("7C 7D 7H 3S 2C", "7C 7D 7H")] [TestCase("JC JD 3H 4S 2C", "JC JD")] [TestCase("6C 6D KH AS 2C", "6C 6D")]
        [TestCase("2C 7C 9C JC KD", "2C 7C 9C JC")] [TestCase("5C 6D 7H 8S KC", "5C 6D 7H 8S")] [TestCase("KH QH 3C 7D 8S", "KH QH")] [TestCase("KH 9C 3C 7D 5S", "KH")] [TestCase("2H 9C 3C 7D 5S", "")]
        public void The_guest_holds_what_a_sensible_player_holds(string cards, string want) { var c = Cards(cards); int held = MachineGames.Hold(c); CollectionAssert.AreEqual(want == "" ? new int[0] : Cards(want), c.Where((_, i) => (held >> i & 1) == 1)); }

        [Test] public void The_three_pay_tables_differ_only_in_full_house_and_flush()
        {
            foreach (PokerHand h in Enum.GetValues(typeof(PokerHand))) { var p = Enumerable.Range(0, 3).Select(t => MachineGames.Pays(h, t)).ToArray(); if (h == PokerHand.FullHouse) CollectionAssert.AreEqual(new[] { 9, 8, 6 }, p); else if (h == PokerHand.Flush) CollectionAssert.AreEqual(new[] { 6, 5, 5 }, p); else Assert.AreEqual(1, p.Distinct().Count(), h.ToString()); }
            CollectionAssert.AreEqual(new[] { "9/6 pay table", "8/5 pay table", "6/5 pay table" }, G("videopoker").rules.Select(r => r.name)); CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 25, 50, 800 }, Enumerable.Range(0, 10).Select(h => MachineGames.Pays((PokerHand)h, 2)));
        }
        /// Pay ayardan ne kadar ayrılırsa ayrılsın ödeme verilen tablodan gelir.
        [Test] public void The_chosen_table_is_the_one_that_pays()
        {
            var dice = new Random(8); for (int rule = 0; rule < 3; rule++) foreach (float pull in new[] { -.3f, 0, .3f }) for (int i = 0; i < 2000; i++) { float keep = G("videopoker").rules[rule].edge; int gain = MachineGames.VideoPoker(7, keep + pull, keep, dice); var r = (PokerRound)MachineGames.Last; Assert.AreEqual(rule, r.table); Assert.AreEqual(MachineGames.Pays(r.hand, rule), r.pays); Assert.AreEqual(7 - 7 * (int)r.pays, gain); Assert.AreEqual(r.hand, MachineGames.HandOf(r.final)); CollectionAssert.AllItemsAreUnique(r.final); for (int c = 0; c < 5; c++) if ((r.held >> c & 1) == 1) Assert.AreEqual(r.dealt[c], r.final[c]); else CollectionAssert.DoesNotContain(r.dealt, r.final[c]); }
        }

        /// Pay ayardan ayrılırsa ortalama tam istenen yere gider.
        [TestCase("rocket")] [TestCase("mines")] [TestCase("videopoker")] public void The_night_can_shift_the_luck(string key)
        {
            foreach (float pull in new[] { -.35f, -.15f, .15f, .35f }) { var dice = new Random(4); double back = 0; const int n = 60000; float keep = key == "videopoker" ? .0501f : .05f; for (int i = 0; i < n; i++) { G(key).play(10, keep + pull, keep, dice); back += Math.Min(MachineGames.Last.pays, 50); } Assert.AreEqual(1 - keep - pull, back / n, .04, $"{pull}"); }
        }
        [Test] public void Small_bets_are_not_rounded_against_anyone() { var dice = new Random(6); double take = 0, back = 0; const int n = 200000; for (int i = 0; i < n; i++) { take += HouseEdge.Deal(G("mines"), 2, .05f, dice); back += MachineGames.Last.pays; } Assert.AreEqual(1 - back / n, take / n / 2, .003); }

        /// Bütün 2.598.960 el tek tek sayılır; HouseEdge içindeki üç pay ve MachineGames.Miss buradan geldi. Beş saniye kadar sürer.
        [Test] public void Exact_payback_of_video_poker()
        {
            var choose = new int[53, 6]; for (int i = 0; i <= 52; i++) { choose[i, 0] = 1; for (int j = 1; j < 6 && i > 0; j++) choose[i, j] = choose[i - 1, j - 1] + choose[i - 1, j]; }
            int Index(int[] c, int n) { int r = 0; for (int i = 0; i < n; i++) r += choose[c[i], i + 1]; return r; }
            // hangi kartları içeren kaç el hangi sonucu verir
            var count = new int[6][]; for (int n = 0; n < 6; n++) count[n] = new int[choose[52, n] * 10]; var h = new int[5];
            void Every(Action<int[]> see) { var c = new int[5]; for (c[4] = 4; c[4] < 52; c[4]++) for (c[3] = 3; c[3] < c[4]; c[3]++) for (c[2] = 2; c[2] < c[3]; c[2]++) for (c[1] = 1; c[1] < c[2]; c[1]++) for (c[0] = 0; c[0] < c[1]; c[0]++) see(c); }
            Every(c => { int k = (int)MachineGames.HandOf(c); for (int m = 0; m < 32; m++) { int n = 0; for (int i = 0; i < 5; i++) if ((m >> i & 1) == 1) h[n++] = c[i]; count[n][Index(h, n) * 10 + k]++; } });
            var sum = new double[10]; long hands = 0; double[] draws = { 1, 47, 1081, 16215, 178365, 1533939 };
            Every(c =>
            {
                hands++; int held = MachineGames.Hold(c), off = 31 & ~held, kept = 0; for (int i = 0; i < 5; i++) kept += held >> i & 1;
                // tutulanları içeren, atılanların hiçbirini içermeyen eller: dahil et, çıkar
                for (int x = off; ; x = (x - 1) & off) { int n = 0; for (int i = 0; i < 5; i++) if (((held | x) >> i & 1) == 1) h[n++] = c[i]; int at = Index(h, n) * 10; double w = ((n - kept) % 2 == 0 ? 1 : -1) / draws[5 - kept]; for (int k = 0; k < 10; k++) sum[k] += w * count[n][at + k]; if (x == 0) break; }
            });
            Assert.AreEqual(2598960, hands); Assert.AreEqual(MachineGames.Miss, sum[0] / hands, 1e-6);
            for (int t = 0; t < 3; t++) { double back = 0; for (int k = 0; k < 10; k++) back += sum[k] / hands * MachineGames.Pays((PokerHand)k, t); TestContext.Out.WriteLine($"{G("videopoker").rules[t].name}: {back:0.000000}"); Assert.AreEqual(1 - G("videopoker").rules[t].edge, back, .00005); }
        }
    }

    /// Makineler dükkânda ve gecede.
    public class MachineNightTests
    {
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; }
        /// Elini MachineGames.Last ile veren ilk üç makine. Paketle gelen ekranlı oyunların (Dev slot, Keno) kendi testleri vardır.
        static IEnumerable<string> Own => Machines.Keys.Where(k => GamePacks.Of(k) == null);
        static ItemData Put(Game g, string key) { var d = Catalog.Get(key).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }

        [Test] public void Old_modes_never_see_them() { foreach (var k in Machines.Keys) { GameMode.OldMenu = false; Make.Day(); CollectionAssert.Contains(Catalog.All, Catalog.Get(k)); Game.Close(); GameMode.OldMenu = true; CollectionAssert.DoesNotContain(Catalog.All, Catalog.Get(k), k); } }
        [TestCase(1, "")] [TestCase(2, "rocket,mines")] [TestCase(3, "rocket,mines,videopoker")] public void They_open_at_their_venue(int tier, string open)
        {
            var g = Make.Map(new ItemShop()); g.MoveIn(Make.Room(tier), 0); Assert.AreEqual(open, string.Join(",", Own.Where(k => !GameMode.Locked(Catalog.Get(k))))); foreach (var k in Machines.Keys) Assert.IsTrue(GameMode.InShop(Catalog.Get(k)));
        }
        [Test] public void Slots_and_the_three_machines_are_machines() => CollectionAssert.AreEquivalent(new[] { "slot", "rocket", "mines", "videopoker", "plinko" }.Concat(ItemPacks.All.OfType<GamePack>().Where(p => p.Machine).Select(p => p.Key)), Catalog.All.Where(d => d.Machine).Select(d => d.key));
        [Test] public void One_guest_plays_at_a_time() { foreach (var k in Own) { var seats = Catalog.Build(Catalog.Get(k).NewData()).seats; Assert.AreEqual(1, seats.Count); Assert.AreEqual(SeatKind.Slot, seats[0].kind); Assert.IsFalse(HouseEdge.NeedsDealer(k)); } }

        [Test] public void A_night_with_the_machines_goes_to_the_till_and_the_report()
        {
            var g = Make.Map(new NightShift(), new Machines()); g.MoveIn(Make.Room(3), 0); g.Add(Stat.Cash, 90000, "x"); foreach (var k in Machines.Keys) for (int i = 0; i < 3; i++) Put(g, k); g.Set(Stat.Reputation, 80, "x"); int before = g.Cash; Make.PlayNight(g);
            var sim = g.Find<NightShift>().Sim; Assert.AreEqual(sim.Take, g.Cash - before); foreach (var k in Machines.Keys) { var tables = sim.Plan.tables.Where(t => t.type == k).ToList(); Assert.Greater(tables.Sum(t => t.hands), 50, k); Assert.AreEqual(tables.Sum(t => t.take), g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == HouseEdge.Of(k).name).Sum(l => l.amount), .5f, k); }
        }
        static NightSim Night(int seed, int tier, params (string key, float edge)[] tables) => new(new NightPlan { seed = seed, guests = 9, tier = tier, tables = tables.Select((t, i) => new GameTable { id = i, type = t.key, edge = t.edge, seats = 1 }).ToList() });

        /// Gece hesabının şans düzeltmesi (NightNumbers.Leash) açıkken bir makinenin bir gecede bıraktığı pay. Büyük ödeme seyrek geldikçe pay panelde yazanın altında kalır; varsayılan
        /// ayarda üçü de kasaya kazandırır, video pokerin 8/5 tablosu yüzde 2,3 bırakır, 9/6 tablosu yüzde 0,6 götürür. Sapma gece hesabının kendisinden gelir (slotta da var); video pokerde düzeltme bu yüzden yumuşaktır (GameInfo.leash, #391).
        [TestCase("rocket", .05f, .008f, 600)] [TestCase("mines", .05f, .008f, 600)] [TestCase("videopoker", .0501f, .02f, 6000)] public void A_night_keeps_less_than_the_panel_says_but_still_earns(string key, float edge, float less, int nights)
        {
            double take = 0, bets = 0; for (int seed = 0; seed < nights; seed++) { var s = Night(seed, 2, Enumerable.Repeat((key, edge), 5).ToArray()); s.Run(80); s.Close(); take += s.Plan.tables.Sum(t => t.take); bets += s.Plan.tables.Sum(t => t.bets); }
            TestContext.Out.WriteLine($"{key}: panelde {edge:0.0000}, gecede {take / bets:0.0000}"); Assert.That(take / bets, Is.InRange(edge - less, edge + .001));
        }

        /// Şans düzeltmesi payı ayardan ayırsa da ekrandaki el ödenen eldir: yazan kat × bahis = müşterinin aldığı para.
        static void Honest(string key, int bet, int gain)
        {
            var r = MachineGames.Last; float got = bet - gain; if (key == "videopoker") { if (got != bet * r.pays) Assert.Fail($"video poker {r.pays} kat yazdı, {got}/{bet} ödedi"); } else if (Mathf.Abs(got - bet * r.pays) >= 1.001f) Assert.Fail($"{key} {r.pays} kat yazdı, {got}/{bet} ödedi");
            switch (r)
            {
                case RocketRound k: if (k.pays != (k.crash >= k.stop ? k.stop : 0)) Assert.Fail("roket"); break;
                case MinesRound m:
                    if (m.pays != (m.Won ? m.PaysAt(m.opened) : 0) || m.mines.Count(x => x) != 5) Assert.Fail("mayın katı"); for (int i = 0; i < m.opened; i++) if (m.mines[m.order[i]] != (!m.Won && i == m.opened - 1)) Assert.Fail("mayın yanlış kutuda");
                    double back = m.PaysAt(3) * MachineGames.Clear(3); if (back is < .9199 or > .9701) Assert.Fail("kat kaydırıcının dışında: " + back); break;
                case PokerRound p:
                    if (p.hand != MachineGames.HandOf(p.final) || p.pays != MachineGames.Pays(p.hand, p.table)) Assert.Fail("ekrandaki el ödenen el değil"); for (int i = 0; i < 5; i++) if ((p.held >> i & 1) == 1 && p.dealt[i] != p.final[i]) Assert.Fail("tutulan kart değişti"); break;
            }
        }
        [Test] public void The_screen_shows_exactly_the_round_that_was_paid()
        {
            var dice = new Random(21); foreach (var key in Own) foreach (float pull in new[] { -.4f, -.1f, .1f, .4f }) for (int i = 0; i < 4000; i++) { int bet = 2 + i % 90; Honest(key, bet, HouseEdge.Deal(HouseEdge.Of(key), bet, .05f + pull, dice)); }
            int hands = 0; for (int seed = 0; seed < 40; seed++) { int take = 0; var s = Night(seed, 3, ("rocket", .08f), ("rocket", .03f), ("mines", .08f), ("mines", .03f), ("videopoker", .0501f), ("videopoker", .0047f)); s.Played += (g, t, gain) => { hands++; take += gain; Honest(t.type, Math.Min(g.bet, g.wallet + gain), gain); }; s.Run(80); s.Close(); Assert.AreEqual(take, s.Take); }
            Assert.Greater(hands, 3000);
        }
        [Test] public void The_setting_is_saved_with_the_machine()
        {
            var g = Make.Map(new NightShift(), new Machines()); g.MoveIn(Make.Room(3), 0); HouseEdge.SetPayout(Put(g, "rocket"), 92); HouseEdge.SetPayout(Put(g, "mines"), 97); HouseEdge.SetRule(Put(g, "videopoker"), 0); var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var h = Game.Open(new NightShift(), new Machines()); h.Load(f);
            var i = h.Venue.hall.items; Assert.AreEqual(92, HouseEdge.PayoutOf(i[0])); Assert.AreEqual(97, HouseEdge.PayoutOf(i[1])); Assert.AreEqual(0, HouseEdge.RuleOf(i[2])); CollectionAssert.AreEqual(new[] { .08f, .03f, .0047f }, h.Find<NightShift>().Plan().tables.Select(t => t.edge).Select(e => Mathf.Round(e * 10000) / 10000));
        }
    }

    /// Ekranlar: oynanan eli gösterir, oynayan yokken hiçbir şey çizmez.
    public class MachineScreenTests
    {
        World oldWorld, world;
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); world.data.room.w = 12; world.data.room.d = 10; world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform); }
        [TearDown] public void Down() { Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Game.Close(); }
        PlacedItem Place(string key) { var d = Catalog.Get(key).NewData(); Assert.IsTrue(ItemShop.FindSpot(world, d)); return world.Add(d); }
        static Mesh Shown(MachineScreen s) => s.GetComponent<MeshFilter>().sharedMesh;
        static int Picture(MachineScreen s) { var m = Shown(s); int h = 17; foreach (var v in m.vertices) h = h * 31 + v.GetHashCode(); foreach (var v in m.uv) h = h * 31 + v.GetHashCode(); return h; }

        [Test] public void Only_the_three_machines_have_a_live_screen() { foreach (var k in Machines.Keys) Assert.IsNotNull(Place(k).Screen, k); foreach (var k in new[] { "slot", "tv", "roulette", "plant" }) Assert.IsNull(Place(k).Screen, k); }

        [TestCase("rocket")] [TestCase("mines")] [TestCase("videopoker")] public void The_picture_changes_while_someone_plays_and_rests_after(string key)
        {
            var p = Place(key); var other = Place(key); var s = p.Screen; var idle = Shown(s); Assert.AreSame(idle, Shown(other.Screen), "bekleyen makineler resmi paylaşır");
            foreach (bool won in new[] { true, false })
            {
                var r = Machines.Sample(p.data, won, new Random(3)); s.Play(r); Assert.AreSame(r, s.Round); var seen = new HashSet<int>(); for (float t = 0; t < ScreenArt.Length(r); t += .05f) { seen.Add(Picture(s)); s.Step(.05f); } Assert.Greater(seen.Count, 2, "ekran değişmiyor"); Assert.AreSame(idle, Shown(other.Screen), "komşu makinenin ekranı da değişti");
                for (int i = 0; i < 60 && s.Round != null; i++) s.Step(.05f); Assert.IsNull(s.Round); Assert.AreSame(idle, Shown(s));
            }
        }
        // ---------- slot (#442) ----------
        PlacedItem Row(int machines, int look = 4) { if (!GameMode.HouseEdge) Game.Open(); var d = Catalog.Get("slot").NewData(); d.len = machines; d.variant = look; Assert.IsTrue(ItemShop.FindSpot(world, d)); return world.Add(d); }

        [Test] public void Every_slot_in_the_row_has_its_own_screen()
        {
            var p = Row(4); Assert.AreEqual(4, p.Screens.Count); CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, p.Screens.Select(s => s.look), "karışık sıra");
            for (int i = 0; i < 4; i++) Assert.AreEqual(p.seats[i].spec.pos.x, p.Screens[i].transform.localPosition.x, .001f, "sandalyenin karşısında");
            var idle = p.Screens.Select(Shown).ToList(); p.Screens[1].Play(Machines.Sample(p.data, true, new Random(2))); for (int i = 0; i < 4; i++) Assert.AreEqual(i != 1, idle[i] == Shown(p.Screens[i]), "yalnız oynanan döner");
            Assert.AreEqual(2, Row(2, 1).Screens.Count);
        }
        [Test] public void The_reels_stop_from_left_to_right_and_stay_there()
        {
            var s = Row(1).Screens[0]; s.Play(new SlotRound { stops = new[] { 1, 2, 4 } }); var stopped = new float[3]; var was = new int[3];
            for (float t = 0; t < 2.5f; t += .05f) { for (int i = 0; i < 3; i++) { int now = Reel(s, i); if (now != was[i]) stopped[i] = t; was[i] = now; } s.Step(.05f); }
            Assert.Greater(stopped[0], .3f); Assert.Greater(stopped[1], stopped[0] + .15f); Assert.Greater(stopped[2], stopped[1] + .15f); Assert.Less(stopped[2], 1.4f);
            int end = Picture(s); s.Step(9); Assert.IsNull(s.Round); Assert.AreEqual(end, Picture(s), "durduğu yerde kalır"); s.Step(1); Assert.AreEqual(end, Picture(s));
        }
        /// Bir makaranın içindeki resim.
        static int Reel(MachineScreen s, int reel)
        {
            var f = ScreenArt.Frame("slot"); var m = Shown(s); var v = m.vertices; var uv = m.uv; int h = 17;
            for (int i = 0; i < v.Length; i++) { float x = ((v[i].x - f.at.x) / f.w + .5f) * f.cols; if (x > 2.2f + reel * 11 && x < 11.8f + reel * 11) h = (h * 31 + v[i].GetHashCode()) * 31 + uv[i].GetHashCode(); }
            return h;
        }
        [Test] public void Only_a_win_lines_up_three_of_a_kind()
        {
            var dice = new Random(4); var seen = new HashSet<int>();
            for (int i = 0; i < 500; i++)
            {
                var lost = MachineGames.Reels(0, dice); Assert.Greater(lost.stops.Distinct().Count(), 1); Assert.IsFalse(lost.Won);
                foreach (float pays in new[] { 3, 6, 21 }) { var won = MachineGames.Reels(pays, dice); Assert.AreEqual(1, won.stops.Distinct().Count()); Assert.AreEqual(pays == 21, won.stops[0] == 0, "yedi yalnız büyük kazanç"); seen.Add(won.stops[0]); }
            }
            Assert.AreEqual(MachineGames.Symbols, seen.Count);
        }
        [Test] public void A_broken_row_goes_dark() { var p = Row(2); foreach (var s in p.Screens) s.On = false; int dark = Picture(p.Screens[0]); p.Screens[0].Play(Machines.Sample(p.data, true, new Random(1))); Assert.AreEqual(dark, Picture(p.Screens[0])); Assert.AreEqual(dark, Picture(p.Screens[1])); }
        [Test] public void Old_modes_keep_the_printed_reels() { var b = Catalog.Build(Catalog.Get("slot").NewData()); Assert.IsTrue(b.partMeshes.Exists(p => p.kind == TableBets.Still)); Assert.AreEqual(0, Place("slot").Screens.Count); Assert.IsTrue(b.partMeshes.Where(p => p.kind != TableBets.Still).All(p => TableBets.IsLive(p.kind)), "canlı parçalar eski modlarda gizli"); }

        [Test] public void A_quick_guest_skips_rounds_but_never_a_big_win()
        {
            var p = Place("videopoker"); PokerRound Hand(PokerHand h) => new() { dealt = new[] { 0, 5, 10, 15, 20 }, final = new[] { 0, 5, 10, 15, 20 }, held = 31, hand = h, pays = MachineGames.Pays(h, 2) };
            PokerRound a = Hand(PokerHand.Nothing), big = Hand(PokerHand.Four), late = Hand(PokerHand.Jacks), last = Hand(PokerHand.TwoPair); p.Screen.Play(a); p.Screen.Play(late); p.Screen.Play(big); p.Screen.Play(last); Assert.AreSame(a, p.Screen.Round); p.Screen.Step(9); Assert.AreSame(big, p.Screen.Round); p.Screen.Step(9); Assert.IsNull(p.Screen.Round);
            p.Screen.Play(a); p.Screen.Play(late); p.Screen.Play(last); p.Screen.Step(9); Assert.AreSame(last, p.Screen.Round);
        }
        [Test] public void A_broken_machine_goes_dark() { var p = Place("mines"); var idle = Shown(p.Screen); var r = Machines.Sample(p.data, true, new Random(1)); p.Screen.Play(r); p.Screen.On = false; int dark = Picture(p.Screen); p.Screen.Play(r); p.Screen.Step(1); Assert.IsNull(p.Screen.Round); Assert.AreEqual(dark, Picture(p.Screen)); p.Screen.On = true; Assert.AreSame(idle, Shown(p.Screen)); }

        /// Binlerce rastgele el ve an: hiçbir şey patlamaz, resim ekranın dışına taşmaz, küçük kalır.
        [TestCase("rocket")] [TestCase("mines")] [TestCase("videopoker")] [TestCase("slot")] public void Every_round_stays_on_the_glass(string key)
        {
            var f = ScreenArt.Frame(key); var c = new ScreenCanvas(f); var m = new Mesh(); var d = Catalog.Get(key).NewData(); var dice = new Random(12); int most = 0; var back = Quaternion.Inverse(f.Rot);
            for (int i = 0; i < 400; i++)
            {
                var r = Machines.Sample(d, i % 2 == 0, dice); ScreenArt.Draw(c, key, r, (float)dice.NextDouble() * (ScreenArt.Length(r) + .5f)); c.Into(m); most = Math.Max(most, m.vertexCount);
                foreach (var v in m.vertices) { var q = back * (v - f.at); if (Mathf.Abs(q.x) > f.w / 2 + .001f || Mathf.Abs(q.y) > f.h / 2 + .001f || q.z > .001f || q.z < -.04f) Assert.Fail($"ekrandan taştı {q}"); }
                Assert.Less(ScreenArt.End(r), 2.2f, "el çok uzun sürüyor");
            }
            Object.DestroyImmediate(m); TestContext.Out.WriteLine($"{key}: en çok {most} köşe"); Assert.Less(most, 4000);
        }
    }
}
