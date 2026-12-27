using System.Collections;
using System.Collections.Generic;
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
    /// İlk gece ve yeni mekân rehberleri. Oyunu gerçekten açar, mekânı alır, ara sahneyi izler ve ilk geceyi yalnız okun gösterdiği yerlere basarak açar.
    /// Her adımı Builds/first_*.png olarak çeker. Okun gösterdiğinin ve başka düğmelerin üstü kapanıyorsa söyler.
    public static class FirstNightGallery
    {
        [MenuItem("Casino/İlk Gece Galerisi")]
        public static void Run() => PlayGallery.Run("ILK GECE", Walk);

        static Game G => Game.I;
        static FirstNight First => G.Find<FirstNight>();
        static GuideView Guide => GuideView.I;
        static BuildController B => BuildController.I;
        static VisualElement OpenButton => Root.Q(className: "he-bottom").Q(className: "open");
        static string Toast => Root.Q<Label>(className: "toast-in").text;
        static bool ToastSeen => Root.Q(className: "toast").ClassListContains("show");

        static IEnumerator Walk()
        {
            Devices();
            // ---------- ara sahne ----------
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 1;
            Check(VenueIntro.Playing, "ara sahne başlamadı");
            foreach (var (at, name) in new[] { (1.25f, "1_before"), (1.95f, "2_dust"), (3.4f, "3_work"), (4.95f, "4_swap"), (5.9f, "5_after"), (7.1f, "6_title") })
            {
                while (VenueIntro.Playing && IntroStage.I.Clock < at) yield return 1;
                Shot("first_intro_" + name);
            }
            float end = 0;
            while (VenueIntro.Playing && end++ < 2000) yield return 1;
            Check(!VenueIntro.Playing, "ara sahne bitmedi");
            yield return 20;
            Whole("sahneden sonra");

            // ---------- ilk gün notu ----------
            for (var n = FirstNote("ilk gün"); n.MoveNext();) yield return n.Current;

            // ---------- kapalı yerler ----------
            Check(First.Step == GuideStep.Table, "ilk adım masa değil");
            Click(MenuButton("Staff")); yield return 3;
            Check(ToastSeen && Toast == FirstNight.Later && Root.Q("window") == null, "Staff ilk geceden önce açıldı");
            Click(Root.Q(className: "bl").Q(className: "btn")); yield return 20;
            Check(!Hud.I.DrawerOpen, "dükkân kapanmadı");
            Check(Root.Q(className: "fn-note").resolvedStyle.display == DisplayStyle.None, "dükkân kapalıyken ilk gün notu kaldı");
            for (var w = Quiet(); w.MoveNext();) yield return w.Current;
            Shot("first_guide_0_shop_closed"); Look("dükkân kapalı");
            Click(OpenButton); yield return 3;
            Check(ToastSeen && Toast == "Buy a game table first" && Hud.I.DrawerOpen, $"pasif düğme dükkânı açmadı: {Toast}");
            Check(Root.Q(className: "fn-note").resolvedStyle.display == DisplayStyle.Flex, "dükkân açılınca ilk gün notu gelmedi");
            Shot("first_open_refused");
            for (var w = Quiet(); w.MoveNext();) yield return w.Current;

            for (var f = Follow("first_guide", 3); f.MoveNext();) yield return f.Current;
            yield return 30;
            Check(Guide.Sentence == null, "gece yönlendirme kaldı");
            Shot("first_night");
            G.SkipNight(); yield return 5;
            G.NextDay(); yield return 30;
            Check(Guide.Sentence == null && First.Step == GuideStep.None, "ikinci sabah yönlendirme kaldı");
            Check(!MenuButton("Staff").ClassListContains("fn-later"), "Staff ikinci sabah kapalı");
            Check(Root.Q(className: "fn-note").resolvedStyle.display == DisplayStyle.None, "ilk geceden sonra dükkân notu kaldı");
            Shot("first_shop_after");

            // ilk geceden sonra da pasif düğme eksik olan yere götürür
            var staff = G.Find<Staff>();
            staff.Assign(staff.All[0], 0); yield return 15;
            Click(OpenButton); yield return 5;
            Check(G.Phase == Phase.Day && ToastSeen && Toast == "Assign a dealer to a table" && B.selected && HouseEdge.Of(B.selected.data.type) != null, "ikinci gün pasif düğme krupiyesiz masaya götürmedi");

            // F1 menüsü: yönlendirme yeniden açılıp kapanır, sahne yeniden oynar
            First.Again(true); yield return 10;
            Check(Guide.Sentence != null, "F1 yönlendirmeyi açmadı");
            First.Again(false); yield return 10;
            Check(Guide.Sentence == null, "F1 yönlendirmeyi kapatmadı");
            var menu = Object.FindFirstObjectByType<DevMenu>();
            menu.Toggle(); yield return 3;
            Click(Root.Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == "Play the opening scene")); yield return 5;
            Check(VenueIntro.Playing, "F1 sahneyi oynatmadı");
            Click(Root.Q(className: "in-stage").Q(className: "sc-skip"));
            while (VenueIntro.Playing) yield return 1;
            yield return 5;
            Whole("F1 sahnesinden sonra");

            for (var o = Others(); o.MoveNext();) yield return o.Current;
        }

        /// Yalnız okun gösterdiği yerlere basarak geceyi açar. quitAt. adımdan sonra oyunu kapatıp kayıttan sürer.
        static IEnumerator Follow(string file, int quitAt = 0)
        {
            var steps = new List<string>();
            for (int i = 1; i < 14 && G.Phase == Phase.Day; i++)
            {
                float wait = 0;
                while (Guide.Sentence == null && wait++ < 200) yield return 1;
                yield return 25;
                if (Guide.Sentence == null) { Problems.Add($"{file}: yönlendirme sustu, adım {First.Step}"); break; }
                steps.Add(Guide.Sentence);
                Shot($"{file}_{i}_{First.Step.ToString().ToLowerInvariant()}");
                Look($"{file} {i}: {Guide.Sentence}");
                if (quitAt > 0) // başka ekran oranlarında da örtmesin
                {
                    foreach (var (w, h) in new[] { (1024, 768), (1680, 720) }) { Size(w, h); yield return 25; Look($"{file} {i} {w}x{h}: {Guide.Sentence}"); if (w == 1024) Shot($"{file}_{i}_4x3"); }
                    Size(1280, 720);
                    yield return 25;
                }
                for (var press = Press(); press.MoveNext();) yield return press.Current;

                if (i != quitAt) continue;
                var step = First.Step;
                GameRunner.I.ToMenu(); yield return 5;
                GameRunner.I.Continue(); yield return 15;
                if (SaveUI.ModalOpen) // dönüş özeti masanın önünde durur: rehber onu bekler, oyuncu "Got it"e basar (#670)
                {
                    Check(Guide.Sentence == null, "rehber dönüş özetinin üstüne çıktı");
                    Click(Root.Q(className: "sv-summary").Q(className: "btn")); yield return 5;
                    Check(!SaveUI.ModalOpen, "Got it özeti kapatmadı");
                }
                Check(!VenueIntro.Playing && First.Step == step, $"kayıttan sonra {step} yerine {First.Step}");
            }
            Debug.Log($"ILK GECE {file}: " + string.Join(" > ", steps));
            Check(G.Phase == Phase.Night, $"{file}: oku izleyerek gece açılamadı: {G.Phase}, {First.Step}, {G.WhyClosed()}");
        }

        /// Ana yolun dışı: sahneyi geçme, krupiyesiz kalma, parasız kalma, ulaşılamayan masa, ikinci mekân.
        static IEnumerator Others()
        {
            // tıklayınca sahne geçilir ve unvan yine de söylenir
            for (var n = New(); n.MoveNext();) yield return n.Current;
            Check(VenueIntro.Playing, "ikinci oyunda sahne başlamadı");
            Size(1024, 768);
            while (IntroStage.I.Clock < 1.2f) yield return 1;
            Shot("first_intro_4x3");
            Size(1280, 720);
            Click(Root.Q(className: "in-stage").Q(className: "sc-skip"));
            float left = 0;
            while (VenueIntro.Playing && left++ < 200) yield return 1;
            Check(!VenueIntro.Playing && ToastSeen && Toast == "New title: Back Room Owner", "sahne tıklayınca geçilmedi ya da unvan söylenmedi");
            yield return 5;
            Whole("geçilen sahneden sonra");
            Shot("first_skipped");

            // çırak kovulmuş, para bitmiş: avans gelir, krupiye tutulur, ok yine geceye götürür
            var staff = G.Find<Staff>();
            staff.Fire(staff.All[0]);
            G.Set(Stat.Cash, 120, "Test"); yield return 3;
            Check(G.Cash == 400 && ToastSeen, $"avans gelmedi: {G.Cash}");
            for (var w = Quiet(); w.MoveNext();) yield return w.Current;
            for (var f = Follow("first_nodealer"); f.MoveNext();) yield return f.Current;

            // barbut alan da aynı yoldan gider; masa sandıkların arkasında kalırsa ok onu gösterir
            for (var n = New(); n.MoveNext();) yield return n.Current;
            IntroStage.I.End(); yield return 10;
            G.Set(Stat.Cash, 9000, "Test");
            void Put(string type, float x, float z) { var d = Catalog.Get(type).NewData(); d.x = x; d.z = z; World.I.ClampToRoom(d); World.I.Add(d); }
            Put("hilo", 3, 2.6f);
            for (float x = -.4f; x <= 4.4f; x += .4f) Put("crate", x, .1f);
            for (float z = .1f; z <= 3.9f; z += .4f) Put("crate", -.4f, z);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], G.Venue.hall.items.Find(i => i.type == "hilo").id);
            yield return 30;
            Check(First.Step == GuideStep.Reach, "kapalı masa ulaşılabilir sayıldı: " + First.Step);
            Shot("first_reach"); Look("kapalı masa");
            Click(OpenButton); yield return 6;
            Check(B.selected && B.selected.data.type == "hilo" && Toast == "Guests cannot reach your table", "pasif düğme masaya götürmedi");
            Shot("first_reach_led");
            for (var drag = Drag(Guide.Target.center, new Vector3(-2.2f, 0, -1.8f)); drag.MoveNext();) yield return drag.Current;
            Check(First.Step == GuideStep.Open, "masa taşınınca adım ilerlemedi: " + First.Step);
            for (var f = Follow("first_moved"); f.MoveNext();) yield return f.Current;

            // aynı sahne ikinci mekânda
            G.SkipNight(); yield return 5;
            G.NextDay(); yield return 5;
            G.Find<CityMap>().Open(); yield return 3;
            G.MoveIn(VenueDefs.Of(2).Make(), 0); yield return 1;
            Check(VenueIntro.Playing, "2. mekânda sahne başlamadı");
            foreach (var (at, name) in new[] { (1.25f, "before"), (3.4f, "work"), (7.1f, "title") })
            {
                while (VenueIntro.Playing && IntroStage.I.Clock < at) yield return 1;
                Shot("first_second_venue_" + name);
            }
            GameRunner.I.ToMenu(); yield return 5; // sahnenin ortasında çıkmak da temiz olmalı
            Check(!VenueIntro.Playing && Crowd.I.enabled && World.I.items.Values.All(p => p.gameObject.activeSelf), "yarıda kalan sahne iz bıraktı");
            GameRunner.I.OpenFree(); yield return 10;
            Check(G == null && Root.Q(className: "fn-say") == null && Root.Q(className: "in-stage") == null, "Serbest Mod'da yönlendirme kaldı");
            Shot("first_old_mode");
            GameRunner.I.BackToHouseEdge(); yield return 4;
        }

        // ---------- yeni mekânın ilk günü ----------
        [MenuItem("Casino/Yeni Mekân Rehberi Galerisi")]
        public static void Tours() => PlayGallery.Run("MEKAN REHBERI", WalkTours);

        /// Kulübün ve kumarhanenin rehberini yalnız okun gösterdiği yerlere basarak bitirir, sonra atlar.
        static IEnumerator WalkTours()
        {
            Devices();
            foreach (var (tier, name) in new[] { (2, "club"), (3, "casino") })
            {
                for (var a = Arrive(tier, 9000, tier == 2); a.MoveNext();) yield return a.Current; // kumarhaneye boştaki krupiye gelmez
                Check(Root.Q(className: "fn-note").resolvedStyle.display == DisplayStyle.None, name + ": ilk gün notu yeni mekânda çıktı");
                for (var t = Tour("tour_" + name); t.MoveNext();) yield return t.Current;

                // atlama: düğme gerçekten farenin altında ve kayıttan sonra da geri gelmiyor
                for (var a = Arrive(tier, 9000, false); a.MoveNext();) yield return a.Current;
                yield return 30;
                Check(Guide.Sentence != null, name + ": rehber başlamadı");
                var skip = Root.Q(className: "fn-skip");
                Check(Root.panel.Pick(skip.worldBound.center) is { } top && (top == skip || skip.Contains(top)), name + ": atlama düğmesine basılamıyor");
                Click(skip); yield return 20;
                Check(Guide.Sentence == null && First.Tour == TourStep.None, name + ": atlanmadı");
                Shot($"tour_{name}_skipped");
                GameRunner.I.ToMenu(); yield return 5;
                GameRunner.I.Continue(); yield return 40;
                Check(G.Venue.tier == tier && Guide.Sentence == null, name + ": atlanan rehber kayıttan sonra döndü");
                Check(!MenuButton("Staff").ClassListContains("fn-later"), name + ": menü kapalı");
            }

            // başka işle uğraşırken susar, başka sekmedeyken sekmeyi gösterir
            for (var a = Arrive(3, 9000, false); a.MoveNext();) yield return a.Current;
            Click(MenuButton("Ranking")); yield return 20;
            Check(Guide.Sentence == null, "ilgisiz pencerede konuştu");
            Click(Root.Q("window").Q(className: "x")); yield return 20;
            Click(Hud.I.TabOf("Masalar")); yield return 30;
            Shot("tour_other_tab"); Look("başka sekme");

            // parasız: kulüpte masaya, odaya yetmeyen para
            for (var a = Arrive(2, 0, false); a.MoveNext();) yield return a.Current;
            yield return 30;
            Shot("tour_no_cash"); Look("parasız");
            Check(First.Tour == TourStep.Rest && Guide.Sentence.Contains("Loans"), "parasız oyuncuya borç gösterilmedi: " + Guide.Sentence);
            G.Set(Stat.Cash, 1000, "Test");
            for (var t = Tour("tour_poor"); t.MoveNext();) yield return t.Current;

            // F1 düğmeleri
            foreach (var (label, step) in new[] { ("First day guide: nightclub", TourStep.Table), ("First day guide: casino", TourStep.Machine) })
            {
                GameRunner.I.ToMenu(); yield return 5;
                GameRunner.I.StartNew(); yield return 10;
                var menu = Object.FindFirstObjectByType<DevMenu>();
                menu.Toggle(); yield return 3;
                Click(Root.Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == label)); yield return 5;
                IntroStage.I.End(); yield return 40;
                Check(First.Tour == step && Guide.Sentence != null, label + " çalışmadı: " + First.Tour);
            }
            Shot("tour_f1");
        }

        /// O mekâna haritadan yeni taşınılmış ilk gün, ara sahne geçilmiş.
        static IEnumerator Arrive(int tier, int cash, bool people)
        {
            if (G != null) { GameRunner.I.ToMenu(); yield return 5; }
            GameRunner.I.StartNew(); yield return 10;
            Check(G.Find<Moving>().Jump(tier - 1) == null, "önceki mekâna gidilemedi"); yield return 3;
            IntroStage.I.End(); yield return 3;
            G.OpenMap();
            G.Find<Goals>().ReadyForNext();
            Check(G.Find<CityMap>().Buy(VenueDefs.Of(tier), people ? G.Find<Staff>().All : null), "mekân alınamadı"); yield return 3;
            IntroStage.I.End();
            G.Set(Stat.Cash, cash, "Test");
            for (var w = Quiet(); w.MoveNext();) yield return w.Current;
        }

        /// Okun gösterdiği yerlere basa basa gece açılana kadar gider.
        static IEnumerator Tour(string file)
        {
            var said = new List<string>();
            for (int i = 1; i < 25 && G.Phase == Phase.Day; i++)
            {
                float wait = 0;
                while (Guide.Sentence == null && wait++ < 200) yield return 1;
                yield return 30;
                if (Guide.Sentence == null) { Problems.Add($"{file}: rehber sustu, adım {First.Tour}"); break; }
                said.Add(Guide.Sentence);
                Shot($"{file}_{i:00}");
                Look($"{file} {i}: {Guide.Sentence}");
                foreach (var (w, h) in new[] { (1024, 768), (1680, 720) }) { Size(w, h); yield return 25; Look($"{file} {i} {w}x{h}: {Guide.Sentence}"); if (w == 1024) Shot($"{file}_{i:00}_4x3"); }
                Size(1280, 720); yield return 25;
                for (var press = Press(); press.MoveNext();) yield return press.Current;
                yield return 12;
            }
            Debug.Log($"MEKAN REHBERI {file}: " + string.Join(" > ", said));
            Check(G.Phase == Phase.Night, $"{file}: oku izleyerek gece açılamadı: {G.Phase}, {First.Tour}, {G.WhyClosed()}");
            yield return 20;
            Check(Guide.Sentence == null, file + ": gece rehber kaldı");
        }

        static IEnumerator New()
        {
            if (G != null) { GameRunner.I.ToMenu(); yield return 5; }
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
        }

        /// İlk gün dükkân notu: tek satır, 1600 ve 1280'de büyük yazıda da sekmelere ve Close'a binmiyor.
        static IEnumerator FirstNote(string when)
        {
            var before = Settings.Text;
            foreach (var (w, h) in new[] { (1600, 900), (1280, 720) })
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; Size(w, h); yield return 30;
                    Note(when, w, h, text);
                }
            Settings.Text = before; Size(1280, 720); yield return 20;
        }

        static void Note(string when, int w, int h, TextSize text)
        {
            string at = $"{when} {w}x{h} {text}";
            var box = Root.Q(className: "fn-note");
            var label = Root.Q<Label>(className: "fn-note-text");
            Check(box != null && box.resolvedStyle.display == DisplayStyle.Flex && box.worldBound.width > 1, at + ": ilk gün notu yok");
            if (box == null || label == null) return;
            Check(label.text == FirstNight.LaterItems && label.text == "More opens after night 1", at + $": not yazısı '{label.text}'");
            var one = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            var fit = label.MeasureTextSize(label.text, label.contentRect.width + 1, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
            Check(one.x <= label.contentRect.width + 1, at + $": not kutuya sığmıyor ({one.x:0} > {label.contentRect.width:0})");
            Check(fit.y <= one.y + 1, at + $": not alt satıra kaydı ({one.y:0} > {fit.y:0})");
            var r = box.worldBound;
            var avoid = Root.Query(className: "tab").ToList().Where(t => t.resolvedStyle.display != DisplayStyle.None && t.worldBound.width > 1).ToList();
            avoid.Add(Root.Q(className: "drawer-close"));
            avoid.Add(Root.Q(className: "tray-title"));
            foreach (var e in avoid)
                if (e != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.width > 1)
                    Check(!r.Overlaps(e.worldBound), at + $": not '{e.Q<Label>()?.text ?? e.tooltip ?? e.name}' üstünde {r} {e.worldBound}");
        }

        /// Üstteki kısa uyarı kapanana kadar bekler: resimlerde eski uyarı kalmasın.
        static IEnumerator Quiet() { yield return 3; while (ToastSeen) yield return 1; yield return 20; }

        /// Sahneden sonra arayüz ve salon eski hâlinde mi?
        static void Whole(string when)
        {
            foreach (var e in Root.Children()) Check(e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity > .99f, $"{when}: arayüzün bir katı soluk kaldı");
            foreach (var p in World.I.items.Values) Check(p.gameObject.activeInHierarchy, $"{when}: {p.name} görünmüyor");
            foreach (var n in new[] { "IntroMess", "IntroTools", "Worker" }) Check(!GameObject.Find(n), $"{when}: {n} salonda kaldı");
            Check(Crowd.I.enabled, $"{when}: kalabalık durmuş");
        }

        // ---------- okun gösterdiği yere basma ----------
        static Mouse mouse;

        static void Devices()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = InputSystem.AddDevice<Mouse>();
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            mouse.MakeCurrent();
            Debug.Log($"ILK GECE ekran {Screen.width}x{Screen.height}");
        }

        /// Ok bir düğmeyi gösteriyorsa ucunun değdiği yere, salonu gösteriyorsa gösterilen alanın ortasına basar.
        static IEnumerator Press()
        {
            Rect r = Guide.Target;
            var at = new Vector2(Mathf.Clamp(Guide.Tip.x, r.xMin + 6, r.xMax - 6), Mathf.Clamp(Guide.Tip.y, r.yMin + 6, r.yMax - 6));
            var hit = Root.panel.Pick(at);
            bool people = Root.Q(className: "staff-cards") is { } cards && cards.worldBound.Contains(r.center);
            // kart gösteriliyorsa oyuncu içindeki düğmeye basar
            if (hit != null) { Click(hit.Q(className: "vs-buy") ?? (people ? Root.Q(className: "hire") : hit)); yield return 6; yield break; }

            var px = Pixel(r.center);
            Send(px, false); yield return 6;
            Send(px, true); yield return 3;
            Send(px, false); yield return 6;
        }

        /// Masayı tutup zemindeki bir yere sürükler.
        static IEnumerator Drag(Vector2 from, Vector3 to)
        {
            Vector2 a = Pixel(from), b = IsoCamera.I.cam.WorldToScreenPoint(to);
            Send(a, false); yield return 6;
            Send(a, true); yield return 3;
            for (float k = .1f; k <= 1.01f; k += .1f) { Send(Vector2.Lerp(a, b, k), true); yield return 2; }
            yield return 4;
            Send(b, false); yield return 10;
        }

        /// Oyun fareyi kameranın pikseliyle okur; Unity'nin kendi ekranı başka boyda olabilir, resmin boyu da değişebilir (#670).
        static Vector2 Pixel(Vector2 at) => new(at.x / Root.layout.width * IsoCamera.I.cam.pixelWidth, (1 - at.y / Root.layout.height) * IsoCamera.I.cam.pixelHeight);
        static void Send(Vector2 px, bool down) => InputSystem.QueueStateEvent(mouse, new MouseState { position = px }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, down));

        // ---------- göz ----------
        /// Cümle ve ok gösterdiği yeri örtmüyor, ekrandan taşmıyor, kesilmiyor mu?
        static void Look(string when)
        {
            var say = Root.Q(className: "fn-say");
            var arrow = Root.Q(className: "fn-arrow");
            var screen = Root.worldBound;
            Rect target = Guide.Target, box = say.worldBound, tip = arrow.worldBound;
            Check(target.width > 1, $"{when}: gösterilecek yer yok");
            Check(!box.Overlaps(target), $"{when}: cümle gösterdiği yeri örtüyor {box} {target}");
            Check(!tip.Overlaps(new Rect(target.x + 4, target.y + 4, target.width - 8, target.height - 8)), $"{when}: ok gösterdiği yeri örtüyor");
            Check(box.xMin >= screen.xMin && box.yMin >= screen.yMin && box.xMax <= screen.xMax && box.yMax <= screen.yMax, $"{when}: cümle ekrandan taşıyor {box} {screen}");
            var l = say.Q<Label>();
            Check(l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= l.contentRect.width + 1, $"{when}: cümle kesiliyor");
            Check(Root.Query(className: "fn-say").ToList().Count(e => e.resolvedStyle.display == DisplayStyle.Flex) == 1, $"{when}: birden çok cümle var");
            foreach (var b in Root.Query(className: "btn").ToList().Concat(Root.Query(className: "open").ToList()))
                if (!say.Contains(b) && b.resolvedStyle.display == DisplayStyle.Flex && Root.panel.Pick(b.worldBound.center) is { } top && (top == b || b.Contains(top)) && b.worldBound.Overlaps(box))
                    Debug.Log($"ILK GECE {when}: cümle bir düğmenin üstünde duruyor: {b.Q<Label>()?.text}");
        }
    }
}
