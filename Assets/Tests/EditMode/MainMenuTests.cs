using System;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Ana menü kartı, içindeki kayıtlar, geceyi baştan başlatma ve veda gecesinden vazgeçme (#1155).
    /// Ekranın kendisini Casino > Kalan Ekranlar Galerisi ve Veda Gecesi Galerisi gezer.
    public class MainMenuTests
    {
        string dir;

        [SetUp] public void Up() { dir = Path.Combine(Path.GetTempPath(), "HouseEdgeMenu_" + Guid.NewGuid().ToString("N")); Saves.Dir = dir; }
        [TearDown] public void Down()
        {
            SaveUI.CloseOverlay(); Game.Close(); Saves.Dir = null;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        /// n. yuvada, verilen gecede ve sonla duran bir oyun.
        static void Slot(int slot, int night = 1, string ending = null)
        {
            var g = Game.Open(); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 0); g.Core.night = night; g.Core.ending = ending;
            Assert.IsTrue(Saves.TryWrite(slot, g.ToSave(), out var error), error);
            Game.Close();
        }
        static SlotInfo At(int slot, string auto, string manual = null, string ending = null) =>
            new() { slot = slot, file = new SaveFile { core = new CoreData { ending = ending } }, autoTime = auto, manualTime = manual };

        static VisualElement Menu(out Func<bool> quit)
        {
            var title = new VisualElement(); bool left = false; SaveUI.DrawMainMenu(title, () => left = true); quit = () => left; return title;
        }
        static string[] Buttons(VisualElement at) => at.Query(className: "menu").ToList().Select(b => b.Q<Label>().text).ToArray();
        static void Press(VisualElement at, string text, int which = 0) => ((Action)at.Query(className: "menu").ToList().Where(b => b.Q<Label>().text == text).ElementAt(which).userData)();
        static string[] Texts(VisualElement at) => at.Query<Label>().ToList().Select(l => l.text).ToArray();

        // ---------- kart ----------
        [Test] public void The_first_time_the_card_offers_a_new_game()
        {
            var menu = Menu(out var quit);
            CollectionAssert.AreEqual(new[] { "New game", "Saves", "Settings", "Quit" }, Buttons(menu));
            Assert.IsTrue(menu.Query(className: "menu").First().ClassListContains("main"));
            Press(menu, "Quit"); Assert.IsTrue(quit());
        }

        [Test] public void With_a_save_the_card_starts_with_continue()
        {
            Slot(2, 7);
            var menu = Menu(out _);
            CollectionAssert.AreEqual(new[] { "Continue, night 7", "New game", "Saves", "Settings", "Quit" }, Buttons(menu));
            Assert.IsTrue(Texts(menu).Any(t => t.StartsWith("Slot 2")), "hangi yuvayı açacağı yazar");
            Assert.AreEqual(1, menu.Query(className: "main").ToList().Count, "ekranda tek ana düğme olur");
        }

        [Test] public void Continue_opens_the_newest_unfinished_game()
        {
            Assert.IsNull(SaveUI.Latest(new[] { new SlotInfo { slot = 1 } }));
            Assert.AreEqual(2, SaveUI.Latest(new[] { At(1, "2026-12-28 10:00"), At(2, "2026-12-29 09:00"), At(3, "2026-12-01 23:00") }).slot);
            Assert.AreEqual(1, SaveUI.Latest(new[] { At(1, "2026-12-28 10:00", "2026-12-29 12:00"), At(2, "2026-12-29 09:00") }).slot, "elle kayıt da sayılır");
            Assert.AreEqual(1, SaveUI.Latest(new[] { At(1, "2026-12-01 10:00"), At(2, "2026-12-29 09:00", null, Police.Ending) }).slot, "kaybedilen oyun öne geçmez");
            Assert.AreEqual(2, SaveUI.Latest(new[] { At(2, "2026-12-29 09:00", null, Police.Ending) }).slot, "başka oyun yoksa özeti açılır");
        }

        // ---------- duraklat menüsünün onayları (#1232) ----------
        static void Click(VisualElement at, string text) => ((Action)at.Query(className: "btn").ToList().Single(b => b.Q<Label>().text == text).userData)();

        [Test] public void Saving_over_a_game_asks_first()
        {
            Slot(2, 7);
            var host = new VisualElement(); int cancelled = 0, saved = 0;
            SaveUI.DrawOverwriteConfirm(host, Saves.Inspect(2), () => cancelled++, () => saved++);
            CollectionAssert.Contains(Texts(host), "Slot 2 already has Night 7. Overwrite it?");
            Click(host, "Cancel"); Assert.AreEqual((1, 0), (cancelled, saved));
            Click(host, "Overwrite"); Assert.AreEqual((1, 1), (cancelled, saved));
        }

        [TestCase(Phase.Night, "Load Slot 2, Night 7? Your night is not saved.")]
        [TestCase(Phase.Closing, "Load Slot 2, Night 7? Your night is not saved.")]
        [TestCase(Phase.Day, "Load Slot 2, Night 7? Anything since your last save is lost.")]
        public void Loading_over_a_running_game_asks_first(Phase now, string says)
        {
            Slot(2, 7);
            var host = new VisualElement(); int cancelled = 0, loaded = 0;
            SaveUI.DrawLoadConfirm(host, Saves.Inspect(2), now, () => cancelled++, () => loaded++);
            CollectionAssert.Contains(Texts(host), says);
            Click(host, "Cancel"); Assert.AreEqual((1, 0), (cancelled, loaded));
            Click(host, "Load"); Assert.AreEqual((1, 1), (cancelled, loaded));
        }

        // ---------- kartın içindeki kayıtlar ----------
        [Test] public void Saves_opens_inside_the_same_card_and_back_returns()
        {
            Slot(1, 4);
            var menu = Menu(out _); var card = menu.Q(className: "sv-card");
            Press(menu, "Saves");
            Assert.AreSame(card, menu.Q(className: "sv-card")); Assert.AreEqual(1, menu.childCount, "ayrı pencere açılmaz");
            Assert.AreEqual(3, card.Query(className: "sv-slot").ToList().Count);
            CollectionAssert.AreEqual(new[] { "Load", "New", "Delete", "New", "New", "Back" }, Buttons(card));
            Assert.IsTrue(Texts(card).Any(t => t.Contains("Night 4")));
            Press(menu, "Back");
            CollectionAssert.Contains(Buttons(menu), "Continue, night 4");
        }

        [Test] public void Deleting_stays_on_the_list()
        {
            Slot(1); Slot(2);
            var menu = Menu(out _); Press(menu, "Saves"); Press(menu, "Delete", 1);
            Assert.IsTrue(SaveUI.ModalOpen, "silmeden önce sorar");
            Assert.IsTrue(Saves.InspectAll()[1].HasSave);
            ((Action)menu.Q(className: "sv-confirm").userData)();
            Assert.IsFalse(Saves.InspectAll()[1].HasSave); Assert.IsTrue(Saves.InspectAll()[0].HasSave);
            CollectionAssert.AreEqual(new[] { "Load", "New", "Delete", "New", "New", "Back" }, Buttons(menu));
        }

        [Test] public void A_new_game_takes_an_empty_slot_and_never_erases_without_asking()
        {
            Slot(1); Slot(2);
            var menu = Menu(out _); Press(menu, "New game");
            Assert.AreEqual(1, menu.Query(className: "sv-levels").ToList().Count, "boş yuva varken yalnız zorluk sorulur");
            SaveUI.CloseOverlay();

            Slot(3);
            menu = Menu(out _); Press(menu, "New game");
            Assert.IsFalse(SaveUI.ModalOpen);
            CollectionAssert.AreEqual(new[] { "New", "New", "New", "Back" }, Buttons(menu), "yuvalar doluysa oyuncu seçer");
            Press(menu, "New", 2);
            Assert.IsTrue(Texts(menu).Contains("Start a new game?"));
            Assert.IsTrue(Saves.InspectAll().All(s => s.HasSave));
        }

        // ---------- geceyi baştan başlatma ----------
        [Test] public void Leaving_the_night_goes_back_to_the_same_evening()
        {
            var g = Make.Day(); g.OnSave = _ => { };
            Assert.IsNull(g.Evening, "gündüz dönülecek akşam yok");
            float cash = g.Cash; Assert.IsTrue(g.OpenNight());
            for (int i = 0; i < 200; i++) g.Tick(.05f);
            g.Add(Stat.Cash, 900, "Test"); g.Add(Stat.Heat, 20, "Test");
            var back = g.Evening; Assert.IsNotNull(back);
            var again = Game.Open(); again.Load(back);
            Assert.AreEqual((Phase.Day, 1), (again.Phase, again.Night)); Assert.AreEqual(cash, again.Cash); Assert.AreEqual(0, again.Get(Stat.Heat), .001f);
            Assert.IsTrue(again.OpenNight(), "akşam yeniden açılır");
        }

        // ---------- veda gecesi ----------
        [Test] public void Skipping_the_last_call_asks_first()
        {
            var host = new VisualElement(); int gone = 0;
            SaveUI.ShowKeepPlayingConfirm(host, () => gone++);
            StringAssert.Contains("only once", string.Join(" ", Texts(host)));
            ((Action)host.Q(className: "sv-cancel").userData)(); Assert.AreEqual(0, gone); Assert.IsFalse(SaveUI.ModalOpen);
            SaveUI.ShowKeepPlayingConfirm(host, () => gone++);
            ((Action)host.Q(className: "sv-confirm").userData)(); Assert.AreEqual(1, gone); Assert.IsFalse(SaveUI.ModalOpen);
        }
    }
}
