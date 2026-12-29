using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    public static class DevMenuGallery
    {
        [MenuItem("Casino/F1 Dev Panel")]
        public static void Run() => PlayGallery.Run("F1", Walk);

        static VisualElement Panel => Root.Q(className: "he-dev");
        static void Press(string text, VisualElement parent = null) =>
            Click((parent ?? Panel).Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == text));

        /// Gerçek tuş: basılır ve bırakılır.
        static IEnumerator Esc()
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Escape));
            yield return 4;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return 4;
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNewSlot(1, Level.Harbor);
            yield return 10;
            var g = Game.I;
            g.Find<CityMap>().Buy(VenueDefs.Of(1));
            yield return 3;
            IntroStage.I.End();
            g.Find<FirstNight>().Again(false);
            g.Find<FirstNight>().EndTour();
            yield return 10;
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 4;
            foreach (var tab in Panel.Query(className: "dev-tab").ToList())
            {
                Click(tab);
                yield return 8;
                PlayGallery.Shot("dev_" + tab.name.ToLowerInvariant());
                yield return 3;
            }
            // Esc önce aramadan çıkar, sonra paneli kapatır; arkada duraklat menüsü açılmaz (#1242)
            Panel.Q<TextField>().Focus();
            yield return 4;
            Check(DevMenu.Typing, "arama kutusu odağı almadı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(Panel != null && !DevMenu.Typing && !PauseMenu.On, "ilk Esc aramadan çıkmadı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(Panel == null && !PauseMenu.On, "ikinci Esc paneli kapatmadı ya da duraklat menüsünü açtı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(PauseMenu.On, "panel kapalıyken Esc duraklat menüsünü açmadı");
            PauseMenu.I.Close();
            dev.Toggle();
            Click(Panel.Q(className: "x"));
            yield return 3;
            Check(Panel == null, "X paneli kapatmadı");
            dev.Toggle();
            yield return 4;
            Press("Venues & Nights");
            var venue = Panel.Query(className: "dev-venue").ToList().Single(r => r.Q<Label>().text == VenueDefs.Of(3).name);
            Press("Ready", venue);
            yield return 15;
            Check(g.Venue.tier == 3 && Rooms.Ready(RoomKind.Vip), "Casino setup failed");
            PlayGallery.Shot("dev_ready");
            Press("Live Triggers");
            Press("Call whale");
            yield return 20;
            Check(g.Find<Whales>().Here != null, "Whale did not arrive");
            PlayGallery.Shot("dev_whale");

            KeepCard = true;
            if (Panel == null) dev.Toggle();
            Press("Events & Rooms");
            var card = EventTexts.All.Single(t => t.id == "5.1");
            Panel.Q<TextField>().value = card.id;
            yield return 4;
            Press($"{card.id} {card.title}");
            yield return 10;
            Check(g.Find<Events>().Card?.what.Id == card.id, "Selected card did not open");
            PlayGallery.Shot("dev_card");
            KeepCard = false;
            yield return 10;

            KeepCard = true;
            if (Panel == null) dev.Toggle();
            Press("Live Triggers");
            Press("Raid now");
            var police = g.Find<Police>();
            for (int i = 0; i < 600 && police.Announcing; i++) yield return 1;
            yield return 8;
            Check(police.Raiding, "Raid did not start");
            PlayGallery.Shot("dev_raid");
            KeepCard = false;
        }
    }
}
