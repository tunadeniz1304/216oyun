using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Ses, görünen hareketle aynı anda mı (#695): dağıtılan kart, seken zar, atılan top, çalkalanan içki, dökülen çay? On bir olay kartının kendi sesi var mı?
    public class SyncedSoundTests
    {
        // ---------- masalar ----------
        GameObject root;
        TableBets bets;
        RouletteBall ball;
        bool[] taken;
        float now;
        readonly List<(string sound, float at)> heard = new();

        [SetUp] public void Up() { heard.Clear(); now = 0; }
        [TearDown] public void Down()
        {
            if (root) Object.DestroyImmediate(root);
            LogAssert.ignoreFailingMessages = false;
            if (!world) return;
            Game.Close();
            StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
            undo?.Invoke();
            undo = null;
        }
        Action undo;

        Transform Part(string name) => root.transform.Find(name);
        void Table(string type, int players = 2)
        {
            var built = Catalog.Build(Catalog.Get(type).NewData());
            root = new GameObject(type);
            foreach (var p in built.partMeshes) { var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false); g.transform.localPosition = p.pos; }
            ball = Part("wheel") ? new RouletteBall(Part("wheel"), Part("ball"), 3) : null;
            bets = TableBets.Of(root.transform, built, 3, ball);
            bets.Sounded = (sound, _) => heard.Add((sound, now));
            taken = new bool[bets.Count];
            for (int i = 0; i < players; i++) taken[i] = true;
            Run(.1f);
            Assert.IsEmpty(heard, "el başlamadan sessiz");
        }
        void Run(float seconds, Action each = null) { for (float t = 0; t < seconds; t += .01f) { now += .01f; ball?.Step(.01f, true); bets.Step(.01f, taken); each?.Invoke(); } }
        /// Bir el: birinci oyuncu kazanır, ikincisi kaybeder. Dönen: elin başı.
        float Hand(float seconds, Action each = null)
        {
            heard.Clear();
            float start = now;
            bets.Played(0, -20);
            bets.Played(1, 20);
            Run(seconds, each);
            return start;
        }
        int Count(string sound) => heard.Count(h => h.sound == sound);
        float At(string sound, int nth = 0) => heard.Where(h => h.sound == sound).ElementAt(nth).at;

        [Test] public void Blackjack_is_heard_card_by_card()
        {
            Table("blackjack");
            float start = Hand(TableCards.Seconds + .1f);
            Assert.AreEqual(6, Count("deal"), "iki oyuncuya ve krupiyeye ikişer kart");
            Assert.AreEqual(TableCards.Sweep, At("deal") - start, .03f);
            Assert.Less(At("deal", 5) - start, TableCards.Dealt);
            Assert.AreEqual(1, Count("flip"), "yalnız kapalı kart açılır");
            Assert.That(At("flip") - start, Is.InRange(TableCards.Dealt, TableCards.Land));
            Assert.AreEqual(1, Count("chips"), "ödeme bir kez duyulur");
            Assert.AreEqual(TableCards.Seconds, At("chips") - start, .03f);
            Assert.AreEqual(0, Count("gather"), "masada eski kart yoktu");
            Run(TableCards.Rest);
            Hand(.1f);
            Assert.AreEqual(1, Count("gather"), "ikinci elde eskiler toplanır");
        }

        [Test] public void A_result_that_waits_for_the_next_hand_is_silent()
        {
            Table("blackjack");
            Hand(.5f);
            int before = heard.Count;
            bets.Played(0, 20); // hesap eli çözdü, masada öncekinin kartları dağıtılıyor
            Assert.AreEqual(before, heard.Count, "ses hesabı değil masayı dinler");
        }

        [Test] public void Poker_opens_three_cards_then_one_and_one()
        {
            Table("poker", 3);
            float start = Hand(TablePoker.Seconds + .1f);
            Assert.AreEqual(4, Count("deal"), "eli olan iki oyuncuya ikişer kart");
            Assert.AreEqual((1, 2, 1), (Count("card"), Count("flip"), Count("show")));
            Assert.That(At("card") - start, Is.InRange(TablePoker.Flop, TablePoker.Flop + .2f));
            Assert.Less(At("card"), At("flip"));
            Assert.That(At("flip", 1) - start, Is.InRange(TablePoker.River, TablePoker.River + .2f));
            Assert.Less(At("flip", 1), At("show"), "eller en son");
            Assert.AreEqual(2, Count("chips"), "bahisler ortaya, sonra kazanana");

            // kazanan yoksa eller kapalı kalır
            Run(TablePoker.Rest);
            heard.Clear();
            bets.Played(0, 20);
            bets.Played(1, 20);
            Run(TablePoker.Seconds + .1f);
            Assert.AreEqual((1, 0), (Count("card"), Count("show")));
        }

        [Test] public void Hilo_deals_one_card_and_turns_it()
        {
            Table("hilo");
            float start = Hand(TableThrow.Seconds + .1f);
            Assert.AreEqual((1, 1), (Count("deal"), Count("flip")));
            Assert.AreEqual(TableThrow.Push, At("deal") - start, .03f);
            Assert.That(At("flip") - start, Is.InRange(.9f, TableThrow.Land), "yüzü dönerken");
        }

        [Test] public void The_dice_are_heard_when_they_touch_the_cloth()
        {
            Table("barbut");
            float height = 0, low = 0;
            var die = Part("die0");
            float start = Hand(TableThrow.Seconds + .1f, () => { if (Count("dice") == 1 && height == 0) height = die.localPosition.y; if (bets.Toss.Time > TableThrow.Land) low = die.localPosition.y; });
            Assert.AreEqual((1, 1), (Count("rattle"), Count("dice")));
            Assert.AreEqual(0, At("rattle") - start, .03f, "avuca alınca");
            Assert.AreEqual(low, height, .02f, "ses geldiğinde zar masada");
            // sesteki üç vuruş zarın sekişiyle aynı arada
            float bounce = (TableThrow.Land - TableThrow.Push) * .4f;
            var d = Made("dice");
            foreach (int hit in new[] { 0, 1, 2 }) Assert.Greater(Loud(d, hit * bounce, .05f), Loud(d, hit * bounce + .25f, .05f) * 3, hit + ". sekiş");
        }

        [Test] public void The_ball_is_heard_from_the_throw_until_it_drops()
        {
            Table("roulette");
            float start = Hand(RouletteBall.Seconds + .3f);
            Assert.AreEqual(1, Count("wheel"));
            Assert.That(At("wheel") - start, Is.InRange(RouletteBall.Grab - .03f, RouletteBall.Grab + .06f), "krupiye bırakınca");
            Assert.That(Made("wheel").Length / (float)Synth.Hz, Is.InRange(RouletteBall.Seconds - RouletteBall.Grab, RouletteBall.Seconds));
            Assert.AreEqual(1, Count("chips"));
            Assert.Greater(At("chips") - start, RouletteBall.Seconds - .05f);
        }

        [Test] public void The_fortune_wheel_clacks_while_it_turns()
        {
            Table("fortune");
            float start = Hand(FortuneWheel.Seconds + .1f);
            Assert.AreEqual(1, Count("clack"));
            Assert.AreEqual(FortuneWheel.Push, At("clack") - start, .03f);
            float turn = FortuneWheel.Land - FortuneWheel.Push;
            var d = Made("clack");
            Assert.That(d.Length / (float)Synth.Hz, Is.InRange(turn, turn + .3f));
            Assert.Greater(Loud(d, turn, .05f), Loud(d, turn - .1f, .05f), "son vuruş çark dururken");
        }

        static float[] Made(string name) => SoundKit.All.Single(s => s.name == name).make();
        static float Loud(float[] d, float from, float seconds) => d.Skip((int)(from * Synth.Hz)).Take((int)(seconds * Synth.Hz)).Select(Math.Abs).DefaultIfEmpty().Max();

        // ---------- kulak bir masada ----------
        /// Balinanın yakın çekimi (#923): fişler ve sevinç salondakinden yüksek; makinede fiş sesi yok.
        [Test] public void The_close_up_brings_the_table_forward()
        {
            Hall();
            PlacedItem table = Put("blackjack", -4, 0), slot = Put("slot", 4, 0);
            var heard = new List<(string sound, float loud)>();
            var tables = new TableSounds { near = _ => 1, close = (s, _, loud, _) => heard.Add((s, loud)) };
            tables.Step(world.items.Values);
            table.Bets.Sounded("chips", 1);
            if (tables.Ear != table) Assert.Fail("kulak masada değil");
            tables.Front(table); tables.Front(slot);
            Assert.AreEqual(2, heard.Count); Assert.AreEqual("chips", heard[1].sound); Assert.Greater(heard[1].loud, heard[0].loud);
            tables.quiet = () => true; tables.Front(table); Assert.AreEqual(2, heard.Count);

            string joy = null; float high = 0;
            new PeopleSounds { moment = (s, _, loud) => (joy, high) = (s, loud) }.Front(Vector3.zero);
            Assert.AreEqual("cheerup", joy); Assert.Greater(high, .3f);
        }

        [Test] public void Only_the_nearest_table_is_heard_in_detail()
        {
            Hall();
            PlacedItem a = Put("blackjack", -4, 0), b = Put("hilo", 4, 0);
            var spot = new Vector3(-4, 0, 0);
            var close = new List<string>();
            var far = new List<string>();
            var ears = new TableSounds { near = p => 1 - (p - spot).magnitude / 20, close = (s, _, _, _) => close.Add(s), far = (s, _, _, _) => far.Add(s) };
            ears.Step(world.items.Values);
            Assert.AreSame(a, ears.Ear);
            foreach (var table in new[] { a, b }) { table.Bets.Sounded("deal", 1); table.Bets.Sounded("flip", 1); }
            CollectionAssert.AreEqual(new[] { "deal", "flip" }, close);
            CollectionAssert.AreEqual(new[] { "flip" }, far, "uzaktaki masanın yalnız ana sesi");

            spot = new Vector3(.5f, 0, 0); // az daha yakın olan masa kulağı hemen çekmez
            ears.Step(world.items.Values);
            Assert.AreSame(a, ears.Ear);
            spot = new Vector3(4, 0, 0);
            ears.Step(world.items.Values);
            Assert.AreSame(b, ears.Ear);

            ears.quiet = () => true;
            b.Bets.Sounded("flip", 1);
            Assert.AreEqual(2, close.Count, "atlanan gecede sessiz");
        }

        [Test] public void Every_table_and_machine_can_be_recognised()
        {
            var tables = HouseEdge.Games.Select(x => x.key).Where(k => TableSounds.Of(k) != null).ToList();
            CollectionAssert.AreEquivalent(new[] { "hilo", "blackjack", "poker", "barbut", "roulette", "fortune" }.Concat(ItemPacks.All.OfType<GamePack>().Where(p => !p.HasScreen).Select(p => p.Key)), tables);
            foreach (var k in tables) Assert.IsTrue(TableSounds.Main(TableSounds.Of(k)), k + " uzaktan da duyulmalı");
            foreach (var s in TableSounds.All.Concat(PeopleSounds.All).Concat(PeopleSounds.Moments)) Assert.IsTrue(SoundKit.All.Any(x => x.name == s), s);
            foreach (var s in TableSounds.All) Assert.AreEqual(SoundPart.Tables, Sfx.PartOf(s), s);
        }

        // ---------- çalışanlar ----------
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;
        PeopleSounds people;

        void Hall()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            g = Make.Map(new Staff(), new Rooms());
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
            now = 100;
            people = new PeopleSounds { near = _ => 1, speaker = (s, _, _, _) => { heard.Add((s, now)); return true; }, moment = (s, _, _) => heard.Add((s, now)) };
        }
        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (world.items.Count + 1, x, z);
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            world.items[d.id] = p;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(i => i.NavBlocks()));
            return p;
        }
        Agent Worker(Role role, Vector2 at)
        {
            var a = new GameObject(role.ToString()).AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.worker = new Worker { role = role.ToString() };
            a.Init(role, at, true);
            a.transform.position = new Vector3(at.x, 0, at.y);
            crowd.all.Add(a);
            return a;
        }
        void Watch(Agent a, float seconds, bool pose = false)
        {
            float from = now;
            for (float t = 0; t < seconds; t += .02f) { now += .02f; a.body.Advance(.02f); if (pose) a.body.PoseAt(now - from); people.Step(g, now); }
        }

        [Test] public void A_drink_is_heard_while_it_is_shaken_poured_and_served()
        {
            Hall();
            var a = Worker(Role.Bartender, Vector2.zero);
            a.StartAt(Put("bar", 0, 0).seats.First(s => s.spec.kind == SeatKind.Bartender));
            a.body.act = Act.Tend;
            a.body.counter = 1;
            Watch(a, 10);
            Assert.IsEmpty(heard, "elini oynatmayan barmen sessiz");
            bool served = false;
            Assert.IsTrue(a.body.Mix(1, () => served = true));
            float start = now;
            Watch(a, PersonBody.MixSeconds + .5f);
            Assert.IsTrue(served);
            CollectionAssert.AreEqual(new[] { "shaker", "pour", "glass" }, heard.Select(h => h.sound).ToArray());
            Assert.AreEqual(.3f, At("shaker") - start, .05f);
            Assert.AreEqual(1.5f, At("pour") - start, .05f);
            Assert.AreEqual(2.75f, At("glass") - start, .05f, "bardak tezgâha uzatılınca");
        }

        [Test] public void The_guard_is_heard_once_when_stepping_in()
        {
            Hall();
            var a = Worker(Role.Guard, Vector2.zero);
            Watch(a, 1);
            Assert.IsEmpty(heard);
            a.body.Play(Gesture.Part, 2);
            Watch(a, 4);
            Assert.AreEqual(1, Count("tussle"));
        }

        [Test] public void The_manager_lifts_the_phone_and_turns_papers()
        {
            Hall();
            var a = Worker(Role.Manager, Vector2.zero);
            a.body.act = Act.Look;
            Watch(a, 3, true);
            Assert.IsEmpty(heard);
            a.body.act = Act.Note;
            Watch(a, 30, true);
            Assert.That(Count("phone"), Is.InRange(2, 5));
            Assert.That(Count("papers"), Is.InRange(2, 5));
        }

        [Test] public void The_cashier_counts_and_hands_over_the_notes()
        {
            Hall();
            var a = Worker(Role.Cashier, new Vector2(3, 3));
            Watch(a, 2);
            Assert.IsEmpty(heard, "gişede değil");
            a.StartAt(Put("cashier", 0, 0).seats.First(s => s.spec.kind == SeatKind.Cashier));
            Watch(a, 30);
            Assert.That(Count("notes"), Is.InRange(3, 6), "arada bir");
            heard.Clear();
            a.body.Play(Gesture.Pay, PersonBody.PaySeconds);
            Watch(a, .1f);
            Assert.AreEqual(1, Count("notes"), "para uzatılırken hemen");
        }

        // ---------- çay ----------
        [Test] public void Tea_is_poured_for_a_guest_and_the_tray_is_filled_in_three_goes()
        {
            LogAssert.ignoreFailingMessages = true;
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var oldUI = StoryUI.I;
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            undo = () => StoryUI.I = oldUI;
            var tea = new TeaService();
            var staff = new Staff();
            g = Game.Open(tea, new Rooms(), staff, new NightShift(), new NightFloor());
            g.NewGame(556);
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            world.Apply(g.Venue.hall, false);
            var hilo = Catalog.Get("hilo").NewData();
            world.Add(hilo);
            staff.Assign(staff.All[0], world.data.items[^1].id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            tea.speaker = (s, _, _, _) => heard.Add((s, 0));

            while (tea.CupsOnTray > 0) tea.ForceServe();
            Assert.AreEqual(0, Count("tea"), "müşterisiz hazırlanan bardak sessiz");
            for (int i = 0; i < 100 && tea.CupsOnTray < TeaService.TrayCapacity; i++) g.Tick(.1f);
            Assert.AreEqual(TeaService.TrayCapacity, tea.CupsOnTray);
            Assert.AreEqual(3, Count("pour"), "altı bardağa üç dolum");

            heard.Clear();
            var guest = new GameObject("TeaGuest").AddComponent<Agent>();
            guest.transform.SetParent(crowd.transform);
            var stand = world.items.Values.Single(p => p.data.type == "tea");
            guest.Init(Role.Guest, new Vector2(stand.data.x, stand.data.z - 1.2f), true);
            guest.Halt(Act.Look, 20);
            crowd.all.Add(guest);
            TableReachFortuneTeaTests.Tall(guest, .7f); // boy rastgeledir, çok kısası çağrılmaz
            tea.ForceGuestVisit();
            for (int i = 0; i < 160 && tea.DrinkingGuest != guest && g.Phase == Phase.Night; i++) { g.Tick(.05f); foreach (var a in crowd.all.ToArray()) if (a) a.Step(.05f); }
            Assert.AreEqual(1, Count("tea"));
            Assert.AreEqual(0, Count("glass"), "çay bar içkisi gibi çınlamaz");
        }

        // ---------- olay kartları ----------
        static readonly string[] were = { "3.1", "3.2", "3.3", "3.4", "3.5", "6.4", "6.6", "8.6", "9.3", "9.6", "10.1" };

        [Test] public void No_event_uses_the_plain_beep_and_the_eleven_cards_differ()
        {
            var events = new Events();
            foreach (var t in EventTexts.All) if (events.Find(t.id) is { } e) Assert.AreNotEqual("talk", EventSounds.Of(e), t.id);
            var sounds = were.Select(id => EventSounds.Of(events.Find(id))).ToArray();
            CollectionAssert.AllItemsAreUnique(sounds);
            foreach (var t in EventTexts.All) if (!were.Contains(t.id) && events.Find(t.id) is { } e) CollectionAssert.DoesNotContain(sounds, EventSounds.Of(e), t.id);
        }

        [Test] public void The_eleven_card_sounds_differ_in_shape()
        {
            var events = new Events();
            var shapes = were.Select(id => EventSounds.Of(events.Find(id))).ToDictionary(s => s, s => SoundTests.Shape(Made(s)));
            var twins = from a in shapes from b in shapes where string.CompareOrdinal(a.Key, b.Key) < 0
                        let far = a.Value.Zip(b.Value, (x, y) => Mathf.Abs(x - y)).Sum() where far <= .5f select $"{a.Key} ve {b.Key}: {far:0.00}";
            CollectionAssert.IsEmpty(twins, "birbirine çok benziyor");
        }

        // ---------- kayıtlar ----------
        [Test] public void Every_recording_replaces_a_known_sound_and_is_credited()
        {
            string credits = File.ReadAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "CREDITS.md"));
            foreach (var take in Sfx.Recorded())
            {
                Assert.IsTrue(SoundKit.All.Any(s => s.name == take.Key), take.Key + " adında ses yok");
                StringAssert.Contains($"`{take.Key}`", credits, take.Key + " CREDITS.md içinde yazmıyor");
                foreach (var c in take)
                {
                    Assert.That(c.length, Is.InRange(.03f, 3), c.name);
                    Assert.IsTrue(c.preloadAudioData, c.name + " önden yüklenmeli: ilk çalışta gecikir");
                    var d = new float[c.samples * c.channels];
                    Assert.IsTrue(c.GetData(d, 0), c.name);
                    float peak = d.Max(Math.Abs);
                    Assert.That(peak, Is.InRange(.1f, .7f), c.name + " yüksekliği");
                    Assert.Less(Array.FindIndex(d, x => Math.Abs(x) > peak * .1f) / (float)(c.frequency * c.channels), .03f, c.name + " geç başlıyor: ses hareketin gerisinde kalır");
                }
            }
            CollectionAssert.IsSubsetOf(new[] { "deal", "flip", "card", "chips", "dice" }, Sfx.Recorded().Select(t => t.Key), "kart, fiş ve zar kayıttan çalar");
        }

        // ---------- kavga, jackpot, tombala ve kar rüzgârı (#1201) ----------
        static float[] Samples(AudioClip c) { var d = new float[c.samples * c.channels]; Assert.IsTrue(c.GetData(d, 0), c.name); return d; }
        /// On milisaniyelik dilimlerin yüksekliği.
        static float[] Loudness(AudioClip c)
        {
            var d = Samples(c); int k = c.frequency / 100;
            return Enumerable.Range(0, d.Length / k).Select(i => (float)Math.Sqrt(d.Skip(i * k).Take(k).Average(x => (double)x * x))).ToArray();
        }

        [Test] public void The_fight_the_jackpot_and_the_tombala_are_recordings()
        {
            var takes = Sfx.Recorded().ToDictionary(g => g.Key, g => g.ToArray());
            Assert.GreaterOrEqual(takes["fight"].Length, 2, "kavga arka arkaya aynı çalmasın");
            Assert.GreaterOrEqual(takes["tombala"].Length, 2, "bir elde beş kez çalar");
            Assert.That(takes["jackpot"].Single().length, Is.InRange(2.5f, 3), "en görkemli kazanma sesi");
            foreach (var name in takes.Keys.Where(k => k != "jackpot")) Assert.Less(takes[name].Max(c => Loudness(c).Max()) * .5f, Loudness(takes["jackpot"][0]).Max(), name + " jackpottan görkemli olmasın");
        }

        /// Top kafesten çıkarken çalar, .22 saniyede yerine varır: en gür vuruş o anda olmalı.
        [Test] public void The_tombala_ball_is_heard_when_it_lands()
        {
            foreach (var c in Sfx.Recorded().Single(g => g.Key == "tombala"))
            {
                var e = Loudness(c);
                Assert.That(Array.IndexOf(e, e.Max()) / 100f, Is.InRange(.2f, .26f), c.name);
                Assert.Less(c.length, .7f, c.name + " sıradaki topun üstüne biner");
            }
        }

        [Test] public void The_snow_wind_recording_loops_without_a_seam()
        {
            var c = Resources.Load<AudioClip>(Rain.WindLoop);
            Assert.IsTrue(c, "karlı gecenin rüzgârı kayıttan çalar");
            CollectionAssert.DoesNotContain(Sfx.Recorded().SelectMany(g => g), c, "döngü tek seferlik efekt değildir");
            StringAssert.Contains($"`{c.name}`", File.ReadAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "CREDITS.md")));
            var d = Samples(c); float step = 0;
            for (int i = 1; i < d.Length; i++) step = Math.Max(step, Math.Abs(d[i] - d[i - 1]));
            Assert.LessOrEqual(Math.Abs(d[0] - d[^1]), step, "dikiş tıklaması");
            var e = Loudness(c); float mean = e.Average();
            Assert.That(e[0] / e[^1], Is.InRange(.4f, 2.5f), "başı ile sonu aynı yükseklikte");
            Assert.Less(e.Max(), mean * 3, "esinti yumuşak kabarır, darbe yok");
            Assert.That(mean * Rain.SnowVolume, Is.InRange(.002f, Rain.MaxVolume * .14f), "duyulur ama yağmurdan sessizdir");
        }
    }
}
