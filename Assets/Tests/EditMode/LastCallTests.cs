using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Veda gecesi (#942): 60. geceden sonra bir kez açılan son akşam, gelenler ve duvardaki plaka.
    public class LastCallTests
    {
        Game g;
        World oldWorld;
        Crowd oldCrowd;

        [SetUp] public void Up()
        {
            ItemNames.Register();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            (World.I, Crowd.I) = (null, null);
        }
        [TearDown] public void Down() { Game.Close(); (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        CareerBook Book => g.Find<CareerBook>();
        static SaveFile Copy(Game g) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
        void Reopen() { var f = Copy(g); g = Game.Open(Game.FindSystems()); g.Load(f); }
        static void Clear(Events e) { while (e.Card != null) { var c = e.Card; if (c.result == null && !c.stuck) e.Pick(c.choices.First(x => x.why == null).key); e.Continue(); } }

        /// 60. gecesi bitmiş, kariyer sayfası açık oyun.
        void Finish()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(942);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            Night();
            g.NextDay();
            Clear(g.Find<Events>());
            g.Set(Stat.Cash, 20000, "test");
            Book.JumpTo(Tuning.Nights);
            Night();
            g.NextDay();
            Assert.AreEqual(Game.NightsDone, g.Ending);
        }
        void Night() { for (int i = 0; i < 50 && !g.SkipNight(); i++) Clear(g.Find<Events>()); Assert.AreEqual(Phase.Report, g.Phase); }

        /// Sayfadaki düğme buna bakar; sayfanın kendisini Veda Gecesi Galerisi çizer.
        bool Button() => Book.CanLastCall;

        [Test] public void The_button_is_there_once_and_the_night_ends_on_the_same_page()
        {
            Finish();
            Assert.IsTrue(Button());
            Reopen();
            Assert.IsTrue(Button(), "kayıttan açılınca da durur");

            g.LastCall();
            Assert.AreEqual((Phase.Day, 61, 61), (g.Phase, g.Night, Book.Data.lastCall));
            Assert.IsNull(g.Ending);
            Assert.IsFalse(g.Core.endless);
            Reopen();
            Assert.IsTrue(Book.LastNight, "kayıttan devam eden de veda gecesindedir");

            Clear(g.Find<Events>());
            Night();
            Assert.AreEqual(1, g.Report.good.Count(l => l.EndsWith("came back for the last call.")));
            g.NextDay();
            Assert.AreEqual((Phase.Over, Game.NightsDone, 61), (g.Phase, g.Ending, g.Night));
            Assert.IsFalse(Button(), "düğme ikinci kez çıkmaz");
            StringAssert.Contains("night 61", new CareerSheet(g).reason);
            g.LastCall();
            Assert.AreEqual(Phase.Over, g.Phase, "ikinci kez açılmaz");

            g.KeepPlaying();
            Assert.AreEqual((Phase.Day, 62, true), (g.Phase, g.Night, g.Core.endless));
            Assert.IsEmpty(Book.Friends());
            Clear(g.Find<Events>());
            Night();
            g.NextDay();
            Assert.AreEqual((Phase.Day, 63), (g.Phase, g.Night));
            Assert.AreEqual(61, g.Find<Memories>().Data.lastCall, "plaka kalır");
        }

        [Test] public void Keep_playing_works_without_the_last_call()
        {
            Finish();
            g.KeepPlaying();
            Assert.AreEqual((Phase.Day, 61, true), (g.Phase, g.Night, g.Core.endless));
            Assert.IsFalse(Book.LastNight);
            Assert.IsEmpty(g.Find<NightShift>().Plan().friends);
            g.LastCall();
            Assert.AreEqual(61, g.Night);
            Clear(g.Find<Events>());
            Night();
            Assert.AreEqual(0, g.Find<Memories>().Data.lastCall);
        }

        [Test] public void A_lost_game_has_no_last_call()
        {
            Finish();
            g.Core.ending = Police.Ending;
            Assert.IsFalse(Book.CanLastCall);
            g.LastCall();
            Assert.AreEqual(Phase.Over, g.Phase);
        }

        [Test] public void Two_or_three_old_friends_come_from_the_save()
        {
            Finish();
            g.LastCall();
            var staff = g.Find<Staff>();
            staff.Data.fired.Clear();
            string first = g.Find<Guests>().FirstNightName(1);
            var names = Book.Friends().Select(f => f.name).ToList();
            CollectionAssert.AreEqual(new[] { "Hasan Amca", first }, names);

            string gone = StaffTuning.Names.First(n => n != first && staff.All.All(w => w.name != n));
            RememberedName.Add(staff.Data.fired, gone, 12);
            CollectionAssert.AreEqual(new[] { "Hasan Amca", gone, first }, Book.Friends().Select(f => f.name));

            // Hasan Amca burada çalışıyorsa misafir gelmez, yine en az iki kişi vardır
            staff.All[0].who = Worker.Hasan;
            names = Book.Friends().Select(f => f.name).ToList();
            Assert.AreEqual(2, names.Count);
            CollectionAssert.DoesNotContain(names, "Hasan Amca");
            CollectionAssert.AllItemsAreUnique(names);
        }

        [Test] public void The_first_guest_keeps_the_name_of_the_first_night()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(7);
            string name = g.Find<Guests>().NameOf(1);
            g.Core.night = 61;
            Assert.AreEqual(name, g.Find<Guests>().FirstNightName(1));
        }

        [Test] public void They_come_first_and_hasan_never_plays()
        {
            var plan = new NightPlan { seed = 5, tier = 1, guests = 6, capacity = 20, bar = true, tables = { new GameTable { id = 1, type = "hilo", seats = 6, edge = .05f }, new GameTable { id = 2, type = "barbut", seats = 6, edge = .05f } } };
            plan.friends.Add(new OldFriend { name = "Hasan Amca", hasan = true });
            plan.friends.Add(new OldFriend { name = "Ece" });
            var sim = new NightSim(plan) { Till = () => int.MaxValue };
            sim.Run(Tuning.NightLength - 1);
            var hasan = sim.Guests.Single(x => x.old?.hasan == true);
            var ece = sim.Guests.Single(x => x.old?.name == "Ece");
            Assert.AreEqual((0, 0, Leave.None), (hasan.hands, hasan.Net, hasan.why));
            Assert.Greater(ece.hands, 0);
            Assert.AreEqual(8, sim.Guests.Count);
            CollectionAssert.AllItemsAreUnique(sim.Guests.Select(x => x.no));
            Assert.AreEqual("Ece", GuestPanel.TitleOf(ece));
        }

        [Test] public void Names_are_listed_in_plain_words()
        {
            string List(params string[] names) => OldFriend.List(names.Select(n => new OldFriend { name = n }).ToList());
            Assert.AreEqual("Ece", List("Ece"));
            Assert.AreEqual("Ece and Ali", List("Ece", "Ali"));
            Assert.AreEqual("Hasan Amca, Ece and Ali", List("Hasan Amca", "Ece", "Ali"));
        }

        [Test] public void The_scene_is_short()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(7);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            var longest = StaffTuning.Names.OrderByDescending(n => n.Length).Take(2).Select(n => new OldFriend { name = n }).Prepend(new OldFriend { name = "Hasan Amca", hasan = true }).ToList();
            var world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            var crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            Scene scene;
            try { scene = Moments.LastCall(longest); }
            finally { Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); (World.I, Crowd.I) = (null, null); }
            Assert.That(scene.beats.Sum(b => b.seconds), Is.InRange(6, 12));
            foreach (var b in scene.beats) { Assert.LessOrEqual(b.line.Length, 80, b.line); Assert.IsNull(b.photo); }
        }

        /// Haciz ya da baskın oyunu bitirirse veda gecesinin plakası yazılmaz (#1159).
        [Test] public void A_seizure_after_the_last_call_leaves_no_plaque()
        {
            Finish();
            g.LastCall();
            Clear(g.Find<Events>());
            var debt = g.Find<Debt>();
            g.Venue.hall.items.Clear();
            Assert.IsTrue(debt.Borrow(Lender.Shark, 5000), debt.WhyNot(Lender.Shark, 5000));
            Night();
            debt.Data.shark = new Loan { owed = 5000, principal = 4000, left = 3, misses = DebtNumbers.Misses };
            g.NextDay();
            Assert.AreEqual((Phase.Over, Debt.Ending), (g.Phase, g.Ending));
            Assert.AreEqual(0, g.Find<Memories>().Data.lastCall);
        }

        [Test] public void A_raid_on_the_last_call_leaves_no_plaque()
        {
            Finish();
            g.LastCall();
            Clear(g.Find<Events>());
            g.OpenNight();
            g.GameOver(Police.Ending);
            Assert.AreEqual(0, g.Find<Memories>().Data.lastCall);
        }

        [Test] public void The_plaque_is_apart_from_the_six()
        {
            Finish();
            var memories = g.Find<Memories>();
            for (int n = 1; n <= 8; n++) { g.Core.night = n; memories.Remember(Memories.Raid); }
            g.Core.night = 60;
            string before = Memories.Key(g);
            g.LastCall();
            Clear(g.Find<Events>());
            Night();
            g.NextDay();
            Assert.AreEqual(Memories.MaxPlaques, memories.Plaques.Count);
            Assert.AreEqual($"Last call, {g.Venue.Shown}, night 61", Memories.LastCallText(memories.Data));
            Assert.AreNotEqual(before, Memories.Key(g), "duvardaki model yenilenir");
            memories.Data.photo = "";
            Book.Data.badges.Clear(); // rozet çerçevesi önce asılır
            g.Venue.hall.items.RemoveAll(i => i.type == Trophies.Memories);
            Assert.AreEqual(Trophies.Memories, Trophies.Waiting(g), "fotoğraf yoksa da asılır");
            Reopen();
            Assert.AreEqual(61, g.Find<Memories>().Data.lastCall);
        }
    }
}
