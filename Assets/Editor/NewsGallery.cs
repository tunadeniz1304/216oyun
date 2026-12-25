using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar: açılış gecesi, ertesi sabahın gazetesi, F1'den altı büyük an, ilk baskın, haciz, telefon kartları ve gazeteci.
    /// Resimleri Builds/news_*.png olarak çeker.
    public static class NewsGallery
    {
        [MenuItem("Casino/Anlatım Galerisi")]
        public static void Run() => PlayGallery.Run("ANLATIM", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static Press Press => G.Find<Press>();
        static SceneStage Stage => SceneStage.I;
        static VisualElement Paper => Root.Q(className: "np");
        static VisualElement Window => Root.Q("window");
        static VisualElement Card => Root.Q(className: "ev-card");
        static Keyboard keys;

        static IEnumerator Walk()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keys = InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();

            // ---------- 1. mekânın açılış gecesi ----------
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = KeepStory = true;
            Put("hilo", -.6f, .6f);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], W.data.items.First(i => i.type == "hilo").id);
            yield return 30;
            var (target, size) = (IsoCamera.I.target, IsoCamera.I.size);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Check(Stage.Key == Moments.OpeningScene(1), "ilk gecede açılış sahnesi yok");
            for (var e = Watch("opening1"); e.MoveNext();) yield return e.Current;
            Check(G.Clock < 1.5f, $"sahne boyunca gece ilerledi: {G.Clock}");
            for (var e = Wait(1); e.MoveNext();) yield return e.Current;
            Check((IsoCamera.I.target - target).magnitude < 2.5f && Root.Children().All(c => c.resolvedStyle.opacity > .99f || c.resolvedStyle.display == DisplayStyle.None), "kamera ya da arayüz dönmedi");
            Check(G.Clock > .5f && G.Phase == Phase.Night, "sahneden sonra gece işlemiyor");
            Check(!GameObject.Find("SceneActor"), "sahnenin insanları salonda kaldı");
            Hud.I.SetSpeed(3);
            while (G.Phase is Phase.Night or Phase.Closing) { Events.Data.waiting.Clear(); Answer(); yield return 1; }
            yield return 10;

            // ---------- ertesi sabah: önce gazete, sonra kart ----------
            G.Find<Events>().Data.nightCards = 0;
            for (var e = Tap(Key.Enter); e.MoveNext();) yield return e.Current; // raporu klavyeyle kapat
            Events.Data.waiting.Add("9.3");
            Check(G.Phase == Phase.Day && Paper != null && Press.Fresh?.key == NewsTexts.Opening(1, G.Find<NightShift>().Sim.Guests.Count), "açılış ertesi sabah gazetede yok");
            for (var e = Wait(.8f); e.MoveNext();) yield return e.Current;
            Check(Events.Card == null, "gazete açıkken kart geldi");
            for (var e = See("paper_opening"); e.MoveNext();) yield return e.Current;
            for (var e = Tap(Key.Space); e.MoveNext();) yield return e.Current;
            Check(Paper == null && Sim.Speed != 0, "boşluk gazeteyi kapatmadı ya da oyunu durdurdu");
            yield return 5;
            Check(Events.Card?.what.Id == "9.3", "gazeteden sonra sabah kartı gelmedi");
            Clear();
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return 20;
            Clear();
            Check(Paper == null, "okunan gazete kayıttan yeniden açıldı");

            // ---------- F1'den altı büyük an ----------
            var dev = Object.FindFirstObjectByType<DevMenu>();
            foreach (var (name, make) in Moments.All)
            {
                dev.Toggle();
                yield return 3;
                var button = Root.Q(className: "he-dev").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Scene: " + name);
                Check(button != null, $"F1'de düğme yok: {name}");
                Click(button);
                Check(Stage.Playing, name + " oynamadı");
                for (var e = Watch(Stage.Key + "_dev"); e.MoveNext();) yield return e.Current;
                yield return 40;
            }

            // ---------- banka ve Rıza aynı sabah gelirse (#591) ----------
            Stage.Play(Moments.Seizure(new[] { Lender.Bank, Lender.Shark }));
            for (var e = Watch("seizure_both"); e.MoveNext();) yield return e.Current;
            yield return 40;

            // ---------- Boşluk durdurur, tıklama ilerletir, Skip geçer (#670) ----------
            Stage.Play(Moments.All[5].make());
            for (var e = Wait(1); e.MoveNext();) yield return e.Current;
            int line = Stage.BeatNow;
            for (var e = Tap(Key.Space); e.MoveNext();) yield return e.Current;
            for (var e = Wait(5); e.MoveNext();) yield return e.Current;
            Check(Stage.Playing && Stage.Stopped && Stage.BeatNow == line, "Boşluk sahneyi durdurmadı");
            Shot("news_paused");
            for (var e = Tap(Key.Space); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "sc-stage")); yield return 2;
            Check(Stage.Playing && !Stage.Stopped && Stage.BeatNow == line + 1, "tıklama sıradaki repliğe geçmedi");
            bool byHand = Settings.ScenesByHand;
            Settings.ScenesByHand = true;
            line = Stage.BeatNow;
            for (var e = Wait(6); e.MoveNext();) yield return e.Current;
            Check(Stage.Playing && Stage.BeatNow == line, "\"Wait for me\" beklemedi");
            Settings.ScenesByHand = byHand;
            Click(Root.Q(className: "sc-stage").Q(className: "sc-skip"));
            for (var e = Wait(.6f); e.MoveNext();) yield return e.Current;
            Check(!Stage.Playing && !Sim.Scene, "Skip sahneyi geçmedi");
            Stage.Play(Moments.All[3].make());
            for (var e = Wait(1); e.MoveNext();) yield return e.Current;
            for (var e = Tap(Key.Escape); e.MoveNext();) yield return e.Current;
            Check(Stage.Stopped && !PauseMenu.On, "Esc sahneyi durdurmadı ya da menüyü açtı");
            for (var e = Tap(Key.Enter); e.MoveNext();) yield return e.Current;
            for (var e = Wait(1); e.MoveNext();) yield return e.Current;
            Check(!Stage.Playing && !PauseMenu.On, "Enter sahneyi geçmedi");

            // ---------- ilk baskın: önce sahne, sonra soru ----------
            G.Set(Stat.Cash, 20000, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Check(!Stage.Playing, "ikinci gecede de açılış oynadı");
            while (G.Clock < 6) yield return 1;
            Check(Events.Try("5.4") == null, "baskın gelmedi");
            Check(Stage.Key == Moments.RaidScene, "ilk baskının sahnesi yok");
            yield return 3;
            Check(Card == null || Card.worldBound.width == 0 || Hidden(Card), "baskın kartı sahnenin önünde");
            for (var e = Watch("raid"); e.MoveNext();) yield return e.Current;
            yield return 5;
            Check(Card != null && !Hidden(Card) && Events.Card?.what.Id == "5.4", "sahneden sonra baskın kartı yok");
            Shot("news_raid_card");
            Events.Pick("lawyer");
            Events.Continue();
            G.SkipNight();
            G.NextDay();
            yield return 5;
            Debug.Log($"ANLATIM 3. sabah: {Press.Fresh?.head ?? "gazete yok"}");
            PaperView.I.Close();
            Clear();

            // ---------- kulüp: açılış, telefon ve gazeteci ----------
            var why = G.Find<Moving>().Jump(2);
            Check(why == null, "kulübe geçilemedi: " + why);
            yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            Clear();
            yield return 60;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Watch("opening2"); e.MoveNext();) yield return e.Current;
            Hud.I.SetSpeed(3);
            while (G.Phase == Phase.Night && G.Clock < 50) { Answer(); yield return 1; }
            Clear();
            Check(Events.Try("9.2") == null, "gazeteci gelmedi");
            yield return 20;
            for (var e = See("reporter"); e.MoveNext();) yield return e.Current;
            Events.Pick("interview");
            Events.Continue();
            while (G.Phase is Phase.Night or Phase.Closing) { Answer(); yield return 1; }
            G.NextDay();
            Check(Press.Fresh?.key == NewsTexts.Opening(2), "kulübün açılışı gazetede yok: " + Press.Fresh?.key);
            for (var e = Wait(.8f); e.MoveNext();) yield return e.Current;
            for (var e = See("paper_club"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "np-next"));
            Clear();
            G.SkipNight();
            G.NextDay();
            Check(Press.Fresh?.key == NewsTexts.Interview, "röportaj gazetede yok: " + Press.Fresh?.key);
            for (var e = Wait(.8f); e.MoveNext();) yield return e.Current;
            for (var e = See("paper_interview"); e.MoveNext();) yield return e.Current;
            PaperView.I.Close();
            Clear();
            G.Find<Staff>().AddSkill(G.Find<Staff>().ForceHire(Role.Dealer), 4);
            G.Set(Stat.Cash, 9000, "Test");
            foreach (var id in new[] { "8.1", "8.3", "8.4", "8.5", "8.6" })
            {
                Clear();
                Check(Events.Try(id) == null, id + " açılmadı");
                yield return 15;
                Check(Root.Q(className: "ph") != null == (id != "8.6"), $"{id}: telefon {(id == "8.6" ? "olmamalıydı" : "yok")}");
                for (var e = See("phone_" + id.Replace('.', '_')); e.MoveNext();) yield return e.Current;
            }
            Clear();
            var bet = G.Find<Rivals>().Data.bet;
            (bet.rival, bet.stake, bet.ours, bet.theirs, bet.won, bet.over, bet.news) = ("market", 500, 4100, 3900, true, true, true);
            yield return 15;
            Check(Window?.Q(className: "ph") != null, "iddianın sonucu telefonla gelmedi");
            for (var e = See("phone_bet_result"); e.MoveNext();) yield return e.Current;
            TycoonHud.I.CloseWindow();
            yield return 5;
            if (Window != null) TycoonHud.I.CloseWindow();

            // ---------- haciz: sahne, sonra pencere ----------
            dev.Toggle();
            yield return 3;
            Click(Root.Q(className: "he-dev").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Seizure now"));
            dev.Toggle();
            yield return 3;
            Check(Stage.Key == Moments.SeizureScene && Window == null, "haciz sahnesi oynamadı");
            for (var e = Watch("seizure"); e.MoveNext();) yield return e.Current;
            yield return 5;
            Check(G.Phase == Phase.Over || Window != null, "sahneden sonra haciz penceresi yok");
            Shot("news_seizure_window");
            TycoonHud.I.CloseWindow();

            // ---------- 1 numara: rapordan önce ----------
            if (G.Phase == Phase.Day)
            {
                Clear();
                G.SkipNight();
                Press.Data.printed.Clear(); // beş günde dört gazete çıktı, beşincisi sırasını beklerdi
                G.Find<Goals>().Force(Goals.NumberOne);
                yield return 3;
                Check(Stage.Key == Moments.FirstScene, "1 numara sahnesi oynamadı");
                for (var e = Watch("first"); e.MoveNext();) yield return e.Current;
                yield return 5;
                Check(G.Phase == Phase.Report && Root.Q(className: "rp") != null, "sahneden sonra rapor yok");
                G.NextDay();
                Check(Press.Fresh?.key == NewsTexts.NumberOne, "1 numara gazetede yok");
                for (var e = Wait(.8f); e.MoveNext();) yield return e.Current;
                Shot("news_paper_first");
            }
        }

        // ---------- yardımcılar ----------
        /// Sahneyi sonuna kadar izler, her parçada bir resim çeker.
        static IEnumerator Watch(string name)
        {
            int seen = -1;
            float start = Time.unscaledTime;
            while (Stage.Playing && Time.unscaledTime - start < 20)
            {
                if (Stage.BeatNow != seen)
                {
                    seen = Stage.BeatNow;
                    for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t && Stage.Playing;) yield return 1;
                    LangGallery.Look($"{name} {seen}");
                    Shot($"news_{name}_{seen}");
                }
                yield return 1;
            }
            Check(!Stage.Playing, name + " sahnesi bitmedi");
            Check(seen >= 2, $"{name}: yalnız {seen + 1} parça oynadı");
        }

        static IEnumerator See(string name)
        {
            Size(1920, 1080); yield return 12;
            LangGallery.Look(name + " 1080"); Shot($"news_{name}_1080");
            Size(1280, 720); yield return 12;
            LangGallery.Look(name + " 720"); Shot($"news_{name}_720");
        }

        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }
        static IEnumerator Tap(Key k)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return 3;
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return 3;
        }

        static bool Hidden(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .01f) return true; return false; }

        static void Answer()
        {
            if (Events.Card is not { } card) return;
            var open = card.result == null ? card.choices.Find(c => c.why == null) : null;
            if (open != null) Events.Pick(open.key);
            Events.Continue();
        }
        static void Clear()
        {
            Events.Data.waiting.Clear();
            for (int i = 0; i < 10 && Events.Card != null; i++) Answer();
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            W.ClampToRoom(d);
            Check(W.CanPlace(d, out var why), $"{type}: {why}");
            W.Add(d);
        }
    }
}
