#if UNITY_EDITOR || HOUSEEDGE_SMOKE
using System;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HouseEdge.SmokeTest
{
    /// <summary>
    /// Editoryal Play duman surucusu (Editor: AutoPlaySmoke menusu; smoke build:
    /// -autoplaysmoke): menuden/komut satirindan baslatilir,
    /// butonlari gercekten tiklayarak MainMenu -> karakter -> Street (Hi-Lo eli
    /// + debug nakit) -> CityMap -> Venue Plan (esya/personel/tadilat) -> gece
    /// (hiz/duraklat/mini oyun) -> rapor -> sonraki gece -> Continue akisini
    /// surer; her adimda [AutoPlaySmoke] PASS/FAIL loglar ve ekran
    /// goruntulerini persistentDataPath/AutoPlaySmoke/screenshots altina yazar.
    /// Dalga 1 yeniden test turu 2: kosulsuz kestirmeler kaldirildi; gercek
    /// akis (panel dugmeleri, HUD hiz/duraklatma dugmeleri, enjekte Space,
    /// kusaktan oturma dugmesi) surulur, kestirmeler yalniz akis bloklanirsa
    /// BUGCTX olarak gunluklenip kullanilir.
    /// </summary>
    public class AutoPlaySmokeDriver : MonoBehaviour
    {
        // Lazy: statik alan baslatici icinde Application.persistentDataPath
        // cagrisi MonoBehaviour ctor baglaminda TypeInitializationException
        // firlatir (alan yeniden yuklemesinde goruldu); ilk erisimde kurulur.
        private static string _screenshotDir;

        public static string ScreenshotDir
        {
            get
            {
                if (_screenshotDir == null)
                {
                    _screenshotDir = Path.Combine(
                        Application.persistentDataPath, "AutoPlaySmoke", "screenshots");
                }
                return _screenshotDir;
            }
        }

        private readonly ConsecutiveResultMerger _results = new ConsecutiveResultMerger();
        private int _failures;
        private int _passes;
        private int _realClickSkips;
        private int _driverOrderWarnings;
        private bool _started;
        // Statik tiklama yardimcilari (ClickButtonNamed/SafeInvoke vb.) FAIL
        // satirlarini ayni surucunun Step/ozet sayacina isleyebilsin diye.
        private static AutoPlaySmokeDriver _active;
        // FIX-28: host sekme secimi dogrulamasi (SelectHostKindCo sonucu).
        private bool _kindSelected;
        // r8 diag: teshis kosusu (masa yerlestir + krupiye ata + karar zorla + instant zorla).
        private bool _diagMode;
        private static bool _diagSpawn;
        // r6: anlatı/karar panelleri ilk gorunumde bir kez karelenir.
        private bool _shotNewspaper;
        private bool _shotPhone;
        private bool _phoneStepRecorded;
        private bool _shotCutscene;
        private bool _shotDecision;
        // QA18: 03_street_hand opsiyonel karesi artik farkli bir sokak eli/oyunu
        // (High Card) gosterir; 05b/05g Hi-Lo eliyle ayni saniye-kare olmasin.
        private bool _shotStreetHand;

        /// <summary>
        /// QA18 / D1: diag smoke'ta hile yakalanma zarini deterministik kilar
        /// (test-only). Yalnizca ilk NextBool cagrisini false dondurur; diger
        /// tum cagrilar ve sonraki zarlar gercek RNG'ye devredilir. Urun kodu
        /// degismez; surucu sarmalayiciyi yalniz cheat denemesi sirasinda takar.
        /// </summary>
        public sealed class SmokeNoCatchRandom : IGameRandom
        {
            private readonly IGameRandom _inner;
            private bool _suppressNextBool;

            public SmokeNoCatchRandom(IGameRandom inner, bool suppressNextBool)
            {
                _inner = inner;
                _suppressNextBool = suppressNextBool;
            }

            public bool ForcedNotCaughtLastRoll { get; private set; }

            public bool NextBool(float probability)
            {
                if (_suppressNextBool)
                {
                    _suppressNextBool = false;
                    ForcedNotCaughtLastRoll = true;
                    return false;
                }
                ForcedNotCaughtLastRoll = false;
                return _inner != null && _inner.NextBool(probability);
            }

            public int NextInt(int minInclusive, int maxExclusive)
            {
                return _inner != null ? _inner.NextInt(minInclusive, maxExclusive) : minInclusive;
            }

            public float NextFloat()
            {
                return _inner != null ? _inner.NextFloat() : 0f;
            }

            public void Shuffle<T>(IList<T> items)
            {
                if (_inner != null) _inner.Shuffle(items);
            }
        }

        /// <summary>
        /// QA18 / D1: yakalanma sonrasi oyun o gece kapali oldugu icin sürücü
        /// ayni masada yeni el denemez; terminal engel nedenleri el dongusunu bitirir.
        /// </summary>
        public static bool IsTerminalStreetHandBlock(string reasonCode)
        {
            switch (reasonCode)
            {
                case "game_closed_tonight":
                case "hand_limit_reached":
                case "night_hand_limit_reached":
                case "not_street_mode":
                case "night_not_begun":
                    return true;
                default:
                    return false;
            }
        }

        private static string LogPath
        {
            get { return Path.Combine(ScreenshotDir, "smoke.log"); }
        }

        private static void FileLog(string message)
        {
            try
            {
                Directory.CreateDirectory(ScreenshotDir);
                File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss") + " " + message + "\n");
            }
            catch { }
        }

        private const string PrefsKey = "HouseEdge.AutoPlaySmoke"; // AutoPlaySmokeMenu (Editor) ile ayni anahtar
        private const string DiagPrefsKey = "HouseEdge.Qa8Diag"; // AutoPlaySmokeMenu diag menusu ile ayni anahtar

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
#if UNITY_EDITOR
            bool diag = UnityEditor.EditorPrefs.GetBool(DiagPrefsKey, false);
            if (!UnityEditor.EditorPrefs.GetBool(PrefsKey, false) && !diag) return;
            UnityEditor.EditorPrefs.SetBool(PrefsKey, false);
            if (diag) UnityEditor.EditorPrefs.SetBool(DiagPrefsKey, false);
#else
            // Player (yalniz HOUSEEDGE_SMOKE build'i): komut satirinda
            // -autoplaysmoke yoksa surucu baslamaz.
            bool diag = false;
            if (!HasAutoPlaySmokeCommandLineArg()) return;
#endif
            _diagSpawn = diag;
            // Editor arka planda/odaksizken PlayerLoop'un duraklamamasi icin:
            // pencere odaklama/simülasyon YOK, akis kendi Update/coroutine
            // dongusuyle surulur (runInBackground = arka planda kare uret).
            Application.runInBackground = true;
            var obj = new GameObject("AutoPlaySmokeDriver");
            UnityEngine.Object.DontDestroyOnLoad(obj);
            obj.AddComponent<AutoPlaySmokeDriver>();
            FileLog("spawned");
        }

#if !UNITY_EDITOR
        private static bool HasAutoPlaySmokeCommandLineArg()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autoplaysmoke", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
#endif

        private void OnEnable()
        {
            Application.runInBackground = true;
            _active = this;
            if (_started) return;
            _started = true;
            _diagMode = _diagSpawn;
            FileLog("onenable, starting coroutine diag=" + _diagMode);
            StartCoroutine(Run());
        }

        private void Start()
        {
            FileLog("start");
        }

        private IEnumerator Run()
        {
            yield return null;
            Step("boot", true, "active scene=" + SceneManager.GetActiveScene().name);
            // Temiz sayfa: onceki kosulardan kalan autosave, Continue ve
            // "autosave olustu" kontrollerini yalanci pozitife cevirir.
            DeleteStaleSaves();

            // --- 1. MainMenu ---
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu", 20f, "mainmenu scene");
            if (_diagMode)
            {
                // r9: menu Awake'i silmeden onceki kayitla hesaplandi; kayitsiz durumu
                // (pasif CONTINUE + NO SAVE YET) kanitlamak icin sahneyi yeniden yukle.
                FileLog("DIAG 01 oncesi menu reload (kayitsiz durum)");
                SceneManager.LoadScene("MainMenu");
                yield return new WaitForSecondsRealtime(1.2f);
            }
            yield return Capture("01_mainmenu.png");
            if (_diagMode)
            {
                HoverObjectNamed("NewGameButton");
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("01b_mainmenu_hover.png");
            }
            // r7: ayarlar paneli karesi (ana menuden ac/kapat).
            {
                bool setClicked = ClickButtonNamed("SettingsButton");
                yield return new WaitForSecondsRealtime(0.7f);
                var pausePanel = FindInScene<PauseSettingsPanel>();
                FileLog("settings panel: clicked=" + setClicked + " found=" + (pausePanel != null)
                    + " active=" + (pausePanel != null && pausePanel.gameObject.activeInHierarchy));
                yield return Capture("27_settings.png");
                if (_diagMode && pausePanel != null)
                {
                    // r14: Fullscreen Toggle bilesenini gercekten cevir + onValueChanged tetikle.
                    Toggle fsToggle = null;
                    foreach (var t in pausePanel.GetComponentsInChildren<Toggle>(true))
                    {
                        if (t.gameObject.name == "FullscreenToggle") { fsToggle = t; break; }
                    }
                    if (fsToggle != null)
                    {
                        fsToggle.isOn = !fsToggle.isOn;
                        fsToggle.onValueChanged.Invoke(fsToggle.isOn);
                        yield return new WaitForSecondsRealtime(0.3f);
                        FileLog("DIAG 27b fullscreen isOn=" + fsToggle.isOn);
                    }
                    else FileLog("DIAG 27b FullscreenToggle bulunamadi");
                    Button resBtn = FindButtonContaining(pausePanel.transform, "1280");
                    if (resBtn != null) SafeInvoke(resBtn, "settings resolution 1280");
                    yield return new WaitForSecondsRealtime(0.4f);
                    // r15: paneli kapatip yeniden ac (toggle gorsel senkron kaniti).
                    yield return ClosePanelWithFallbackCo(pausePanel.transform, "ResumeButton", "PauseSettingsPanel",
                        delegate { return pausePanel != null && pausePanel.IsOpen; },
                        delegate { if (pausePanel != null) pausePanel.Close(); },
                        "HeaderCloseButton", "CloseButton");
                    yield return new WaitForSecondsRealtime(0.5f);
                    ClickButtonNamed("SettingsButton");
                    yield return new WaitForSecondsRealtime(0.8f);
                    var fsToggle2 = null as Toggle;
                    foreach (var t2 in pausePanel.GetComponentsInChildren<Toggle>(true))
                    {
                        if (t2.gameObject.name == "FullscreenToggle") { fsToggle2 = t2; break; }
                    }
                    FileLog("DIAG 27b reopen fullscreen isOn=" + (fsToggle2 != null && fsToggle2.isOn));
                    yield return Capture("27b_settings_toggle.png");
                    // r16 diag: kapat-ac sonrasi secim korunuyor mu (27c)?
                    yield return ClosePanelWithFallbackCo(pausePanel.transform, "ResumeButton", "PauseSettingsPanel",
                        delegate { return pausePanel != null && pausePanel.IsOpen; },
                        delegate { if (pausePanel != null) pausePanel.Close(); },
                        "HeaderCloseButton", "CloseButton");
                    yield return new WaitForSecondsRealtime(0.5f);
                    ClickButtonNamed("SettingsButton");
                    yield return new WaitForSecondsRealtime(0.8f);
                    var fsToggle3 = null as Toggle;
                    foreach (var t3 in pausePanel.GetComponentsInChildren<Toggle>(true))
                    {
                        if (t3.gameObject.name == "FullscreenToggle") { fsToggle3 = t3; break; }
                    }
                    FileLog("DIAG 27c reopen2 fullscreen isOn=" + (fsToggle3 != null && fsToggle3.isOn));
                    yield return Capture("27c_settings_reopen.png");
                }
                if (pausePanel != null)
                {
                    // RP2 ayar paneli kapanisi RESUME dugmesiyle (gercek tiklama,
                    // gerekirse yedek dugmeler + Escape + FAIL'li zorla kapatma).
                    yield return ClosePanelWithFallbackCo(pausePanel.transform, "ResumeButton", "PauseSettingsPanel",
                        delegate { return pausePanel != null && pausePanel.IsOpen; },
                        delegate { if (pausePanel != null) pausePanel.Close(); },
                        "HeaderCloseButton", "CloseButton");
                    yield return new WaitForSecondsRealtime(0.4f);
                    FileLog("settings panel after close: active=" + pausePanel.gameObject.activeInHierarchy);
                }
            }
            if (_diagMode)
            {
                // r13 diag: bos kayit slotlari kaniti (acilisda kayit yok).
                bool loadClicked2 = ClickButtonNamed("LoadButton");
                yield return new WaitForSecondsRealtime(0.8f);
                var slotsEmptyPanel = FindInScene<SaveSlotsPanel>();
                FileLog("DIAG 23b slots clicked=" + loadClicked2 + " open=" + (slotsEmptyPanel != null && slotsEmptyPanel.gameObject.activeInHierarchy));
                yield return Capture("23b_save_slots_empty.png");
                if (slotsEmptyPanel != null)
                {
                    Button backBtn = FindButtonContaining(slotsEmptyPanel.transform, "Back");
                    if (backBtn != null) SafeInvoke(backBtn, "slots back (23b)");
                    else ClickButtonNamed("BackButton");
                    yield return new WaitForSecondsRealtime(0.5f);
                }
            }
            bool newGameOk = ClickButtonNamed("NewGameButton");
            Step("mainmenu NewGame click", newGameOk, "");

            // --- 2. Karakter yaratma ---
            yield return WaitFor(() => FindInScene<CharacterCreationPanel>() != null
                && FindInScene<CharacterCreationPanel>().gameObject.activeInHierarchy, 15f, "character panel open");
            // FIX-28: prefab kökü tam ekran gergin olmalı; layout bir kare otursun.
            // (Eskiden kök 100x100 merkezde kalınca paneller sağdan taşıyordu.)
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            {
                var creationPanelForRect = FindInScene<CharacterCreationPanel>();
                var creationRootRect = creationPanelForRect != null
                    ? creationPanelForRect.transform as RectTransform : null;
                FileLog("DIAG character panel rect=" + (creationRootRect != null
                    ? creationRootRect.rect.width.ToString("0") + "x" + creationRootRect.rect.height.ToString("0")
                    : "?")
                    + " anchors=" + (creationRootRect != null
                        ? creationRootRect.anchorMin.x.ToString("0.#") + ".." + creationRootRect.anchorMax.x.ToString("0.#")
                        : "?"));
            }
            var creationController = FindInScene<CharacterCreationController>();
            // FIX-19: ust-orta isim alani gercek TMP_InputField; QA karelerinde
            // dolu gorunmesi icin adi en basta yaz (gercek klavye yok).
            bool topNameOk = SetInputNamedWithNotify("TopNameInput", "Lucky Tony");
            if (!topNameOk && creationController != null) creationController.SetDisplayName("Lucky Tony");
            yield return new WaitForSecondsRealtime(0.2f);
            // Gercek akis adim sirasi: Cinsiyet -> Gorunum -> Kimlik -> Ozellik -> Onay.
            bool genderClicked = ClickButtonNamed("GenderMaleButton");
            if (!genderClicked && creationController != null)
            {
                FileLog("BUGCTX GenderMaleButton bulunamadi; controller.SelectGender kestirmesi");
                creationController.SelectGender(CharacterGender.Male);
            }
            ClickButtonNamed("NextButton"); // Cinsiyet -> Gorunum
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("02_character.png");
            int previewSprites = CountPreviewSprites();
            Step("character preview sprites", previewSprites >= 2, "sprites=" + previewSprites);
            string nameDraft = creationController != null && creationController.Draft != null
                ? creationController.Draft.DisplayName : "";
            Step("character name field", topNameOk && nameDraft == "Lucky Tony",
                "input=" + topNameOk + " draft='" + nameDraft + "'");
            // r5 (H-19): adim gostergesi + Randomize dugmesi gercek tikla.
            string stepText = TextOfObjectNamed("StepIndicatorText");
            FileLog("character step indicator: '" + stepText + "'");
            Step("character step indicator present", !string.IsNullOrEmpty(stepText), stepText);
            bool randomizeClicked = ClickButtonNamed("RandomizeButton");
            yield return new WaitForSecondsRealtime(0.5f);
            int previewAfterRandomize = CountPreviewSprites();
            Step("character randomize button", randomizeClicked && previewAfterRandomize >= 2,
                "clicked=" + randomizeClicked + " sprites=" + previewAfterRandomize);
            yield return Capture("02b_character_randomize.png");
            ClickButtonNamed("NextButton"); // Gorunum -> Kimlik
            yield return new WaitForSecondsRealtime(0.4f);
            bool idOk = SetInputNamedWithNotify("NameInput", "Lucky Tony")
                && SetInputNamedWithNotify("NicknameInput", "Tony")
                && SetInputNamedWithNotify("VenueNameInput", "Harbor Lounge");
            if (!idOk && creationController != null)
            {
                FileLog("BUGCTX identity inputlari bulunamadi; controller kestirmesi");
                creationController.SetDisplayName("Lucky Tony");
                creationController.SetNickname("Tony");
                creationController.SetVenueName("Harbor Lounge");
            }
            ClickButtonNamed("NextButton"); // Kimlik -> Ozellik
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("02c_character_attributes.png");
            FileLog("character attribute step indicator: '" + TextOfObjectNamed("StepIndicatorText") + "'");
            if (_diagMode)
            {
                // r13 diag: bir puan harca (nitelik cubugu/madalyon dolumu kaniti, 02d).
                // Randomize tum puanlari harcadiysa pasif + dugmesine basma.
                int diagUnspentBefore = creationController != null && creationController.Draft != null
                    ? creationController.Draft.UnspentPoints : 0;
                bool diagSpent = diagUnspentBefore > 0 && ClickButtonNamed("CharismaPlusButton");
                FileLog("DIAG r13 attribute + clicked=" + diagSpent + " unspentBefore=" + diagUnspentBefore
                    + " unspentAfter=" + (creationController != null && creationController.Draft != null
                        ? creationController.Draft.UnspentPoints : -1));
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("02d_character_attributes.png");
            }
            // PT263-02: Randomize puanlari harcadiysa once gercek − ile puan
            // iade et, sonra gercek + ile harcamayi dogrula (pasif dugmeye basma).
            if (creationController != null && creationController.Draft != null
                && creationController.Draft.UnspentPoints == 0)
            {
                CharacterCreationDraft d0 = creationController.Draft;
                PlayerAttributeKind refundKind = PlayerAttributeKind.Charisma;
                string minusButtonName = "CharismaMinusButton";
                if (d0.Charisma <= 1)
                {
                    if (d0.StreetSmarts > 1)
                    {
                        refundKind = PlayerAttributeKind.StreetSmarts;
                        minusButtonName = "StreetSmartsMinusButton";
                    }
                    else if (d0.Cool > 1)
                    {
                        refundKind = PlayerAttributeKind.Cool;
                        minusButtonName = "CoolMinusButton";
                    }
                }
                int unspentBeforeMinus = d0.UnspentPoints;
                bool minusClicked = ClickButtonNamed(minusButtonName);
                yield return new WaitForSecondsRealtime(0.2f);
                int unspentAfterMinus = creationController.Draft != null
                    ? creationController.Draft.UnspentPoints : -1;
                bool minusOk = minusClicked && unspentAfterMinus > unspentBeforeMinus;
                Step("character attribute - refunds point", minusOk,
                    "button=" + minusButtonName + " clicked=" + minusClicked
                    + " unspent=" + unspentBeforeMinus + "->" + unspentAfterMinus);
                if (!minusOk)
                {
                    FileLog("BUGCTX " + minusButtonName + " tiklamasi puan iade etmedi (PT263-02); TryRefundPoint kestirmesi");
                    creationController.TryRefundPoint(refundKind);
                    yield return new WaitForSecondsRealtime(0.15f);
                }
            }
            // Ozellik adimi: kalan puanlari gercek arti dugmesiyle harca.
            int pointUnspentBefore = creationController != null && creationController.Draft != null
                ? creationController.Draft.UnspentPoints : 0;
            bool plusOk = true;
            int plusClicks = 0;
            for (int p = 0; p < pointUnspentBefore; p++)
            {
                if (!ClickButtonNamed("CharismaPlusButton"))
                {
                    plusOk = false;
                    break;
                }
                plusClicks++;
                yield return new WaitForSecondsRealtime(0.1f);
            }
            int pointUnspentAfter = creationController != null && creationController.Draft != null
                ? creationController.Draft.UnspentPoints : -1;
            bool pointsSpent = plusOk && pointUnspentAfter == 0;
            Step("character attribute + spends points", pointsSpent,
                "clicks=" + plusClicks + "/" + pointUnspentBefore
                + " unspent=" + pointUnspentBefore + "->" + pointUnspentAfter);
            if (!pointsSpent && creationController != null)
            {
                FileLog("BUGCTX CharismaPlusButton tiklamasi puan harcamadi (PT263-02); TrySpendPoint kestirmesi");
                for (int guard = 0; guard < 4 && creationController.Draft != null
                    && creationController.Draft.UnspentPoints > 0; guard++)
                {
                    if (!creationController.TrySpendPoint(PlayerAttributeKind.Charisma)) break;
                }
                yield return new WaitForSecondsRealtime(0.15f);
            }
            ClickButtonNamed("NextButton"); // Ozellik -> Onay
            yield return new WaitForSecondsRealtime(0.4f);
            ClickButtonNamed("ConfirmButton");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Street", 20f, "street scene after confirm");

            // --- 3. Street (r4): organik cok-gece dongusu. Hi-Lo elleri gercek
            // dugmelerle oynanir (akilli secim: olasiliga gore Higher/Lower, 2 dogru
            // sonrasi Cash Out); 1. gece 1. elde hile + sanal Space. Sokakta
            // $1,500 ilk mekana en fazla 8 gecede ulasilamazsa ekonomi bulgusu
            // kaydedilip debug nakit tamamlama yalniz o durumda kullanilir.
            // Kasa biterse Kara Necmi (IOU) borcu olusup olusmadigi gunluklenir.
            yield return new WaitForSecondsRealtime(1f);
            var nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            var streetCtrl = FindInScene<StreetNightController>();
            FileLog("street state: phase=" + (nightController != null && nightController.Flow != null && nightController.Flow.State != null
                ? nightController.Flow.State.CurrentPhase.ToString() : "?")
                + " mode=" + (nightController != null && nightController.Flow != null && nightController.Flow.State != null
                ? nightController.Flow.State.CurrentMode.ToString() : "?")
                + " isNightOpen=" + (nightController != null && nightController.IsNightOpen)
                + " streetConfigured=" + (streetCtrl != null && streetCtrl.IsConfigured));
            // r5 (H-15): Kara Necmi ogretici balonu sokak girisinde cikiyor mu?
            {
                var tutorial = FindInScene<TutorialController>();
                float waitedTut = 0f;
                while (tutorial != null && !tutorial.IsShowing && waitedTut < 6f)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    waitedTut += 0.25f;
                }
                bool tutShowing = tutorial != null && tutorial.IsShowing;
                string tutStep = "?";
                if (tutorial != null && tutorial.Tutorial != null && tutorial.Tutorial.CurrentStep != null)
                    tutStep = tutorial.Tutorial.CurrentStep.Id + ": " + tutorial.Tutorial.CurrentStep.TextEn;
                FileLog("tutorial showing=" + tutShowing + " waited=" + waitedTut + " step=" + tutStep);
                Step("tutorial bubble on street entry", tutShowing, tutStep);
                yield return Capture("03_tutorial.png");
                if (tutShowing)
                {
                    // Ilk adim ManualNext izinli: "Got it" (NextButton) ile gec.
                    bool tutNext = ClickButtonIn(tutorial.transform, "NextButton");
                    FileLog("tutorial NextButton clicked=" + tutNext);
                    yield return new WaitForSecondsRealtime(0.5f);
                    // QA18: 03_tutorial tam panel, 04_street_scene temiz sokak
                    // (Hi-Lo ipucu + PLAY) olsun; ayni panelin ikinci adimi 03 ile
                    // neredeyse ayni kareyi uretiyordu (HCI18-02 lint duplicate).
                    bool tutSkipped = ClickButtonIn(tutorial.transform, "SkipButton");
                    FileLog("tutorial SkipButton clicked=" + tutSkipped + " (04 temiz sokak)");
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            // r5 (H-03): tam ekran sokak + 4 nokta; HiLoSpot'a Unity-ici hover
            // (ExecuteEvents, gercek fare yok) sonra sahne goruntusu.
            {
                var spots = FindObjectsByType<StreetSpotView>(FindObjectsInactive.Include);
                FileLog("street spots count=" + spots.Length);
                foreach (var sp in spots)
                    FileLog("street spot kind=" + sp.SpotKind + " closed=" + sp.IsClosed + " obj=" + sp.gameObject.name);
                Step("street spots present (4)", spots.Length >= 4, "count=" + spots.Length);
                HoverObjectNamed("HiLoSpot");
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("04_street_scene.png");
                if (_diagMode)
                {
                    // r9 diag: 07 bu noktada cekilmez; 2. gece basinda farkli HUD ile cekilir (asagida).
                    FileLog("DIAG 07 karesi 2. gece basina ertelendi");
                }
                else
                {
                    foreach (var sp2 in spots)
                    {
                        if (sp2.gameObject.name != "HiLoSpot") { HoverObjectNamed(sp2.gameObject.name); break; }
                    }
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield return Capture("07_hud_goal.png");
                }
            }
            StreetPlayPanel streetPanel = null;
            bool reached500 = false;
            int nightsUsed = 0;
            string economyTrail = "";
            const int organicTargetCash = 500;
            // BAL18-02: $500 organik hedefi bilgi amaçlıdır (gating değil). D-28 dürüst
            // profilde medyan 8-10 gece olduğundan 6 gecelik smoke ufku hedef garanti
            // etmez; reached500/nights/cash/trail bilgi logu olarak yazılır.
            const int maxOrganicNights = 6;
            for (int night = 1; night <= maxOrganicNights && !reached500; night++)
            {
                nightsUsed = night;
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Street", 15f, "street scene night " + night);
                yield return new WaitForSecondsRealtime(1f);
                if (_diagMode && night == 2)
                {
                    // QA18: tutorial 04'te atlandigi icin 07_hud_goal bos sokak
                    // olmasin; HiLo disindaki aktif bir noktaya hover ipucu + PLAY
                    // ile Night 2 HUD hedef karesi 04'ten belirgin ayrilir.
                    string otherSpot = null;
                    string[] preferredSpots = { "ShellSpot", "CrapsSpot", "HighCardSpot" };
                    foreach (string wantedSpot in preferredSpots)
                    {
                        foreach (Button sb in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
                        {
                            if (sb == null || !sb.gameObject.activeInHierarchy || sb.name != wantedSpot) continue;
                            otherSpot = sb.name;
                            break;
                        }
                        if (!string.IsNullOrEmpty(otherSpot)) break;
                    }
                    if (string.IsNullOrEmpty(otherSpot))
                    {
                        foreach (Button sb in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
                        {
                            if (sb == null || !sb.gameObject.activeInHierarchy) continue;
                            if (sb.name == "HiLoSpot") continue;
                            if (sb.name.EndsWith("Spot", StringComparison.Ordinal)) { otherSpot = sb.name; break; }
                        }
                    }
                    if (!string.IsNullOrEmpty(otherSpot))
                    {
                        FileLog("DIAG 07 hover noktasi=" + otherSpot);
                        HoverObjectNamed(otherSpot);
                        yield return new WaitForSecondsRealtime(0.4f);
                    }
                    else
                    {
                        FileLog("DIAG 07 hover: baska sokak noktasi bulunamadi");
                    }
                    yield return Capture("07_hud_goal.png");
                }
                nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
                streetCtrl = FindInScene<StreetNightController>();
                int cashAtNightStart = CashOf(GameSession.Instance);
                int handsThisNight = 0;
                for (int hand = 1; hand <= 4; hand++)
                {
                    int cashNow = CashOf(GameSession.Instance);
                    if (cashNow < 10)
                    {
                        FileLog("street: cash < min bet (" + cashNow + "), el acilmiyor");
                        break;
                    }
                    int bet = cashNow < 50 ? cashNow : 50;
                    // r4: sokak bahis tavani kasanin orani ($197'de $49 gibi);
                    // sabit $50 tavani asarsa el acilmaz. Tavana gore kis.
                    bool hiLoBlockedTerminal = false;
                    if (streetCtrl != null && streetCtrl.Flow != null
                        && GameSession.Instance != null && GameSession.Instance.State != null)
                    {
                        int cap = streetCtrl.Flow.GetMaxBet(GameSession.Instance.State);
                        if (cap > 0 && bet > cap) bet = cap;
                        string why;
                        if (!streetCtrl.Flow.CanPlayGame(GameSession.Instance.State, GameKind.HiLo, bet, out why))
                        {
                            FileLog("street CanPlayGame night=" + night + " hand=" + hand + " bet=" + bet + " cap=" + cap + " why=" + why);
                            // QA18 / D1: caught branch HiLo'yu geceye kapatir; kapali/bitti
                            // masada yeni el denemek (StartHandButton) yetim oturum birakir ve
                            // raporu/END NIGHT'i bloklar. Terminal engelde HiLo el dongusu biter.
                            if (IsTerminalStreetHandBlock(why))
                            {
                                FileLog("DIAG street night " + night + " hand=" + hand + ": terminal engel (" + why + "), kalan HiLo elleri atlaniyor");
                                hiLoBlockedTerminal = true;
                            }
                        }
                    }
                    if (hiLoBlockedTerminal) break;
                    // UX-B: noktaya tıklanır, bahis serbest kutu yerine fiş rayıyla ayarlanır (H-08).
                    // r5 derin tani (yalniz ilk el): zincirin hangi halkasi kirik?
                    if (night == 1 && hand == 1)
                    {
                        var panel0 = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                        var tv0 = panel0 != null
                            ? typeof(StreetPlayPanel).GetField("_tableView", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(panel0) as StreetMiniTableView
                            : null;
                        var root0 = tv0 != null
                            ? typeof(StreetMiniTableView).GetField("_root", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(tv0) as GameObject
                            : null;
                        StreetSpotView hiloSpot = null;
                        foreach (var sp in FindObjectsByType<StreetSpotView>(FindObjectsInactive.Include))
                            if (sp.SpotKind == GameKind.HiLo) { hiloSpot = sp; break; }
                        int spotSubs = -1, ctrlSubs = -1;
                        if (hiloSpot != null)
                        {
                            var d1 = typeof(StreetSpotView).GetField("Clicked", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(hiloSpot) as Delegate;
                            spotSubs = d1 != null ? d1.GetInvocationList().Length : 0;
                            var btn0 = hiloSpot.GetComponent<Button>();
                            FileLog("deepdiag BEFORE click: spotBtn=" + (btn0 != null)
                                + " btnActive=" + (btn0 != null && btn0.gameObject.activeInHierarchy)
                                + " btnInteractable=" + (btn0 != null && btn0.interactable)
                                + " spotClickedSubs=" + spotSubs);
                        }
                        var ctrl0 = FindAnyObjectByType<StreetSceneController>(FindObjectsInactive.Include);
                        if (ctrl0 != null)
                        {
                            var d2 = typeof(StreetSceneController).GetField("SpotClicked", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ctrl0) as Delegate;
                            ctrlSubs = d2 != null ? d2.GetInvocationList().Length : 0;
                        }
                        FileLog("deepdiag BEFORE click: panel=" + (panel0 != null)
                            + " panelTableView=" + (tv0 != null)
                            + " tableRoot=" + (root0 != null ? root0.name + "(activeSelf=" + root0.activeSelf + ")" : "null")
                            + " ctrlSpotClickedSubs=" + ctrlSubs
                            + " panelSelectedKind=" + (panel0 != null ? panel0.SelectedKind.ToString() : "?"));
                    }
                    // DRIVER_ORDER: onceki elden acik kalmis masa modali arkadaki HiLoSpot'u
                    // kapatir; noktaya tiklamadan once masa modalini urun CloseButton'u ile kapat.
                    var panelBeforeSpot = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                    if (panelBeforeSpot != null && IsStreetTableOpen(panelBeforeSpot))
                    {
                        yield return CloseStreetTableCo(panelBeforeSpot, null);
                        yield return new WaitForSecondsRealtime(0.2f);
                    }
                    ClickButtonNamed("HiLoSpot");
                    yield return new WaitForSecondsRealtime(0.3f);
                    if (night == 1 && hand == 1)
                    {
                        var panel1 = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                        FileLog("deepdiag AFTER Invoke click: selectedKind=" + (panel1 != null ? panel1.SelectedKind.ToString() : "?"));
                        // Alternatif tiklama yolu: ExecuteEvents PointerClick.
                        GameObject spotGo = null;
                        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
                            if (b.name == "HiLoSpot" && b.gameObject.activeInHierarchy) { spotGo = b.gameObject; break; }
                        if (spotGo != null)
                        {
                            var ped = new PointerEventData(EventSystem.current);
                            ExecuteEvents.Execute<IPointerClickHandler>(spotGo, ped, (h, ev) => h.OnPointerClick((PointerEventData)ev));
                            yield return new WaitForSecondsRealtime(0.3f);
                            var tv1 = FindAnyObjectByType<StreetMiniTableView>(FindObjectsInactive.Include);
                            FileLog("deepdiag AFTER PointerClick: selectedKind=" + (panel1 != null ? panel1.SelectedKind.ToString() : "?")
                                + " IsTableOpen=" + (tv1 != null && tv1.IsTableOpen));
                        }
                    }
                    {
                        var tv = FindAnyObjectByType<StreetMiniTableView>(FindObjectsInactive.Include);
                        Transform mtr = null;
                        var sp0 = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                        if (sp0 != null) mtr = UiLookup.FindChild(sp0.transform, "MiniTableRoot");
                        FileLog("spotclick diag night=" + night + " hand=" + hand
                            + " tableViewFound=" + (tv != null)
                            + " IsTableOpen=" + (tv != null && tv.IsTableOpen)
                            + " miniTableRootActive=" + (mtr != null && mtr.gameObject.activeInHierarchy)
                            + " title='" + TextOfObjectNamed("TitleText") + "'");
                    }
                    streetPanel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                    // QA18 / D1: nokta tiklamasi reddedilmis olabilir (masa kapali vb.);
                    // masa acik ve secili oyun HiLo degilse START HAND'a basma (yetim oturum yok).
                    if (streetPanel == null || !IsStreetTableOpen(streetPanel)
                        || streetPanel.SelectedKind != GameKind.HiLo)
                    {
                        FileLog("street table not ready for HiLo night=" + night + " hand=" + hand
                            + " tableOpen=" + IsStreetTableOpen(streetPanel)
                            + " selectedKind=" + (streetPanel != null ? streetPanel.SelectedKind.ToString() : "?")
                            + " cash=" + cashNow);
                        break;
                    }
                    for (int step = 0; step < 40 && streetPanel != null
                        && streetPanel.SelectedBet > StreetGameRules.MinBet; step++)
                        ClickButtonNamed("BetMinusButton");
                    for (int step = 0; step < 40 && streetPanel != null
                        && streetPanel.SelectedBet < bet; step++)
                    {
                        int now = streetPanel.SelectedBet;
                        if (now + 10 <= bet) ClickButtonNamed("Chip10Button");
                        else if (now + StreetBetChips.StepAmount <= bet) ClickButtonNamed("BetPlusButton");
                        else break;
                    }
                    if (night == 1 && hand == 1)
                        yield return Capture("05_street_minitable_hilo.png");
                    ClickButtonNamed("StartHandButton");
                    yield return new WaitForSecondsRealtime(0.8f);
                    bool handStarted = streetPanel != null && streetPanel.ActiveSession != null
                        && IsStreetTableOpen(streetPanel);
                    {
                        var tv2 = FindAnyObjectByType<StreetMiniTableView>(FindObjectsInactive.Include);
                        FileLog("starthand diag night=" + night + " hand=" + hand + " started=" + handStarted
                            + " IsTableOpen=" + (tv2 != null && tv2.IsTableOpen)
                            + " selectedKind=" + (streetPanel != null ? streetPanel.SelectedKind.ToString() : "?")
                            + " selectedBet=" + (streetPanel != null ? streetPanel.SelectedBet.ToString() : "?"));
                    }
                    if (night == 1 && hand == 1)
                    {
                        Step("street Hi-Lo hand started", handStarted, handStarted ? "" : "session null");
                    }
                    if (!handStarted)
                    {
                        FileLog("street hand start failed night=" + night + " hand=" + hand + " cash=" + cashNow);
                        if (night == 1 && hand == 1 && streetCtrl != null)
                        {
                            // Shortcut: dogrudan oturum dene ve nedeni gunluge dusur (RAPORLA-VE-GEC).
                            bool ok = streetCtrl.TryStartSession(GameKind.HiLo, bet, out IMiniGameSession directSession, out string reason);
                            FileLog("BUGCTX direct TryStartSession ok=" + ok + " reason=" + reason);
                        }
                        break;
                    }
                    handsThisNight++;
                    if (night == 1 && hand == 1)
                    {
                        // Hile dene (D-08): Cheat dugmesi + enjekte Space (zamanlama cubugu).
                        bool cheatClicked = ClickButtonNamed("CheatButton");
                        yield return new WaitForSecondsRealtime(0.35f);
                        // r5 (H-04): hile zamanlama cubugu ekranda ciziliyor mu?
                        yield return Capture("05b_cheat_bar.png");
                        yield return new WaitForSecondsRealtime(0.35f);
                        // QA18 / D1: diag smoke'ta hile yakalanma zari deterministik olarak
                        // caught=False dondurulur (test-only RNG sarmalayici; urun kodu degismez).
                        // Reflex basarisi (zamanlama) gercek akista kaldigi icin basarili/basarisiz
                        // hile sonucu akilli dugmelerle yine surulur; yalniz yakalanma elenir.
                        FieldInfo cheatRngField = null;
                        IGameRandom originalCheatRng = null;
                        if (_diagMode && streetCtrl != null)
                        {
                            cheatRngField = typeof(StreetNightController).GetField(
                                "_rng", BindingFlags.NonPublic | BindingFlags.Instance);
                            originalCheatRng = cheatRngField != null
                                ? cheatRngField.GetValue(streetCtrl) as IGameRandom : null;
                            if (originalCheatRng != null)
                            {
                                cheatRngField.SetValue(streetCtrl, new SmokeNoCatchRandom(originalCheatRng, true));
                                FileLog("DIAG cheat determinism: caught=False sabitlendi (test-only rng sarmalayici)");
                            }
                            else
                            {
                                FileLog("DIAG cheat determinism: _rng bulunamadi, mevcut rastgelelik korunuyor");
                            }
                        }
                        // r5: Space enjeksiyonu bazen tek seferde refleksi bitirmiyor;
                        // aksiyonlar geri gelene / el cozulene kadar Space'i tekrarla.
                        for (int spaceTry = 0; spaceTry < 4; spaceTry++)
                        {
                            yield return PressSpaceKey();
                            yield return new WaitForSecondsRealtime(0.6f);
                            bool reflexDone = false;
                            if (streetPanel != null)
                            {
                                Transform ar = UiLookup.FindChild(streetPanel.transform, "TablePanel/ActionsRoot");
                                Transform caughtNow2 = UiLookup.FindChild(streetPanel.transform, "CaughtPanel");
                                reflexDone = streetPanel.ActiveSession == null
                                    || (ar != null && ar.gameObject.activeInHierarchy)
                                    || (caughtNow2 != null && caughtNow2.gameObject.activeInHierarchy);
                            }
                            FileLog("street cheat space try=" + spaceTry + " reflexDone=" + reflexDone);
                            if (reflexDone) break;
                        }
                        yield return new WaitForSecondsRealtime(0.4f);
                        if (cheatRngField != null && originalCheatRng != null && streetCtrl != null)
                        {
                            cheatRngField.SetValue(streetCtrl, originalCheatRng);
                            FileLog("DIAG cheat determinism: rng geri yuklendi");
                        }
                        bool caughtPanel = false;
                        if (streetPanel != null)
                        {
                            Transform caught = UiLookup.FindChild(streetPanel.transform, "CaughtPanel");
                            caughtPanel = caught != null && caught.gameObject.activeInHierarchy;
                        }
                        if (caughtPanel)
                        {
                            FileLog("street cheat outcome: CAUGHT panel gosterildi");
                            bool caughtContinueClicked = ClickButtonNamed("CaughtContinueButton");
                            yield return new WaitForSecondsRealtime(0.4f);
                            // QA18 / D1 caught recovery: ceza panelini ve acik masa modalini
                            // urun dugmeleriyle kapat; aktif oturum yakalaninca null olur,
                            // boylece END NIGHT / rapor akisi bloklanmadan devam eder.
                            if (streetPanel != null)
                            {
                                Transform caughtAfter = UiLookup.FindChild(streetPanel.transform, "CaughtPanel");
                                if (caughtAfter != null && caughtAfter.gameObject.activeInHierarchy)
                                    UiLookup.SetActive(streetPanel.transform, "CaughtPanel", false);
                                bool caughtTableClosed = false;
                                yield return CloseStreetTableCo(streetPanel,
                                    delegate (bool r) { caughtTableClosed = r; });
                                if (caughtTableClosed)
                                {
                                    yield return new WaitForSecondsRealtime(0.25f);
                                    FileLog("DIAG caught branch: masa modali kapatildi tableOpen="
                                        + IsStreetTableOpen(streetPanel));
                                }
                            }
                            FileLog("DIAG caught branch recovery: continue=" + caughtContinueClicked
                                + " activeSession=" + (streetPanel != null && streetPanel.ActiveSession != null)
                                + " tableOpen=" + IsStreetTableOpen(streetPanel)
                                + " cash=" + CashOf(GameSession.Instance));
                        }
                        else if (streetPanel.ActiveSession != null)
                        {
                            // UX-B: başarılı hile eli çözmez, kartı kilitler; akıllı düğmelerle sürülür.
                            FileLog("street cheat outcome: hile uygulandi/kilitlendi, akilli dugmelerle devam");
                        }
                        else
                        {
                            FileLog("street cheat outcome: el hile ile cozuldu (session null)");
                        }
                        Step("street cheat attempt", cheatClicked, "caught=" + caughtPanel);
                    }
                    if (night == 1 && hand == 1)
                        yield return Capture("05g_hilo_new.png");
                    yield return PlayStreetHandSmart(streetPanel, "street night" + night + " hand" + hand);
                    FileLog("street hand done night=" + night + " hand=" + hand + " cash=" + CashOf(GameSession.Instance));
                    if (night == 1 && hand == 1)
                    {
                        // r5 (H-06/H-07): barbut Over/Under + Roll; uc kagit kupalari.
                        yield return PlayStreetDemoHand("CrapsSpot", "05c_craps.png", "craps");
                        yield return PlayStreetDemoHand("ShellSpot", "05d_shell.png", "shell");
                    }
                }
                // FIX-28 + BAL18-03: Necmi'nin ufak isleri kademeli oder (el basina $5,
                // 6 elde tavan $30; StreetGameRules.CalculateNecmiOddJobCash). Smoke tam
                // tavani gormek icin 6 ele tamamlar: eksik eller minimum bahisle Yuksek
                // Kart'ta oynanir (gercek oyuncu akisi gibi).
                {
                    var streetFlowForFill = FindInScene<StreetNightController>();
                    int totalHandsTonight = streetFlowForFill != null && streetFlowForFill.Flow != null
                        ? streetFlowForFill.Flow.GetTotalHandsPlayed() : handsThisNight;
                    int missingHands = StreetGameRules.NecmiOddJobMinHands - totalHandsTonight;
                    for (int f = 0; f < missingHands && CashOf(GameSession.Instance) >= StreetGameRules.MinBet; f++)
                    {
                        yield return PlayStreetFillerHandCo("night" + night + "-filler" + f);
                    }
                }
                int cashAfterHands = CashOf(GameSession.Instance);
                int totalHandsLogged = FindInScene<StreetNightController>() != null
                    ? FindInScene<StreetNightController>().Flow.GetTotalHandsPlayed() : handsThisNight;
                GameSession stipendSession = GameSession.Instance;
                BalanceConfigData stipendBalance = stipendSession != null && stipendSession.Catalog != null
                    ? stipendSession.Catalog.Balance : null;
                int stipendTonight = StreetGameRules.CalculateNecmiOddJobCash(totalHandsLogged,
                    stipendBalance != null ? stipendBalance.StreetNightStipendCash : 0);
                economyTrail += " night" + night + "(start=" + cashAtNightStart + ",hands=" + totalHandsLogged
                    + ",stipend=" + stipendTonight + ",after=" + cashAfterHands + ");";
                FileLog("ECONOMY street night " + night + " hands done: startCash=" + cashAtNightStart
                    + " afterHandsCash=" + cashAfterHands + " hands=" + totalHandsLogged + " (hilo=" + handsThisNight
                    + ") stipendTonight=" + stipendTonight + " " + DebtSummary(GameSession.Instance));
                // QA18 / D1: 21_phone karesi akistan bagimsiz alinir. Street aktifken
                // son organik gece ya da bu gece CityMap esigini acabilecekse END NIGHT
                // oncesi kasa $50'ye cekilip Necmi telefonu acilir; boylece Continue
                // CityMap'e gecse bile 21_phone atlanmaz ve kapatma sonrasi akis devam eder.
                if (!_shotPhone && SceneManager.GetActiveScene().name == "Street")
                {
                    GameSession sProj = GameSession.Instance;
                    BalanceConfigData balProj = sProj != null && sProj.Catalog != null
                        ? sProj.Catalog.Balance : null;
                    int unlockThreshold = GoalProgress.GetCityMapUnlockCash(balProj);
                    bool likelyUnlock = unlockThreshold > 0
                        && cashAfterHands + stipendTonight >= unlockThreshold;
                    bool lastOrganicNight = night >= maxOrganicNights;
                    // QA18 C4 / R8-01: 21_phone bağlamı açık masa modalından ve unlock
                    // tahmininden bağımsız, sabit ve temiz bir gece noktasında alınır (Night 2).
                    bool phoneContextNight = night == 2;
                    if (!_shotPhone && (phoneContextNight || likelyUnlock || lastOrganicNight))
                    {
                        FileLog("DIAG low-cash phone early context=night" + night
                            + " likelyUnlock=" + likelyUnlock + " lastOrganicNight=" + lastOrganicNight
                            + " fixedContext=" + phoneContextNight
                            + " cash=" + cashAfterHands);
                        yield return CaptureLowCashPhoneCo("night" + night);
                    }
                }
                streetPanel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                bool nightTableClosed = false;
                yield return CloseStreetTableCo(streetPanel, delegate (bool r) { nightTableClosed = r; });
                if (nightTableClosed)
                    FileLog("DIAG street night " + night + ": acik masa modali EndNight oncesi kapatildi");
                yield return DismissNarrative("street-before-endnight-" + night);
                ClickButtonNamed("EndNightButton");
                yield return WaitForReportWithModalCleanup("street night report night " + night,
                    "street-report-" + night, streetPanel, 10f);
                if (!ReportVisible())
                {
                    LogHostState("street-endnight");
                    streetCtrl = FindInScene<StreetNightController>();
                    nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
                    if (streetCtrl != null)
                    {
                        // Shortcut: dogrudan geciyi kapat.
                        var directReport = streetCtrl.CompleteNight();
                        FileLog("BUGCTX direct CompleteNight=" + (directReport != null));
                        if (directReport != null && nightController != null) nightController.CompleteStreetNight(directReport);
                        yield return WaitForReportWithModalCleanup("street night report night " + night + " (direct)",
                            "street-report-direct-" + night, streetPanel, 5f);
                    }
                }
                if (ReportVisible())
                {
                    if (night == 1)
                    {
                        yield return WaitForReportCountUpCo();
                        yield return Capture("06_street_report.png");
                        List<string> streetSaves = ListSaveFiles();
                        Step("street autosave after street night", streetSaves.Count > 0,
                            string.Join(", ", streetSaves));
                        var rp0 = FindInScene<NightReportPanel>();
                        if (rp0 != null && !string.IsNullOrEmpty(rp0.LastBodyText))
                        {
                            FileLog("street report body: " + rp0.LastBodyText.Replace("\n", " / "));
                        }
                    }
                    ClickButtonIn(FindInScene<NightReportPanel>() != null
                        ? FindInScene<NightReportPanel>().transform : null, "ContinueButton");
                }
                else
                {
                    FileLog("BUGCTX street report panel gosterilmedi; SceneFlow.LoadCityMap kestirmesi");
                    SceneFlow.LoadCityMap();
                }
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap" || SceneManager.GetActiveScene().name == "Street", 15f, "after street report night " + night);
                int cashAfterNight = CashOf(GameSession.Instance);
                FileLog("ECONOMY street night " + night + " after report: cash=" + cashAfterNight + " scene=" + SceneManager.GetActiveScene().name
                    + " " + DebtSummary(GameSession.Instance));
                // Organik hedef yalniz gercek kasadir; CityMap sahnesi (kestirme
                // veya eski bir gecis) tek basina $500 basarisi sayilmaz.
                if (cashAfterNight >= organicTargetCash)
                {
                    reached500 = true;
                    break;
                }
                GameSession sAfter = GameSession.Instance;
                if (sAfter == null || sAfter.State == null || sAfter.State.IsGameOver)
                {
                    FileLog("ECONOMY street: game over / state yok, organik dongu kiriliyor");
                    break;
                }
                if (cashAfterNight < 10)
                {
                    FileLog("ECONOMY street: cash < $10 (min bahis), organik dongu kiriliyor");
                    break;
                }
            }
            // FIX-28 + BAL18-02: $500 hedefi D-28 dürüst profile göre medyan 8-10 gece
            // sürer; 6 gecelik smoke ufku gating degildir (eski FAIL sahte alarmdi).
            // reached500/nights/cash/trail bilgi logu olarak yazilir; mekanik dongu
            // adimlarla (el/rapor/autosave) dogrulanir.
            string organicDetail = "reached500=" + reached500 + " nights=" + nightsUsed
                + " cash=" + CashOf(GameSession.Instance) + " trail:" + economyTrail;
            FileLog("ECONOMY street organic reach $500 (balance target, non-gating): " + organicDetail);
            UnityEngine.Debug.Log("[AutoPlaySmoke] ECONOMY street organic reach $500 (balance target, non-gating): " + organicDetail);
            Step("street organic economy loop", nightsUsed > 0 && !string.IsNullOrEmpty(economyTrail),
                "nights=" + nightsUsed + " cash=" + CashOf(GameSession.Instance) + " targetReached=" + reached500);
            // QA18 / HCI18-16 + D1: dusuk kasa (< $100) Necmi telefonu karesi (21_phone).
            // Asil tetik Street icindeki gece dongusunde (END NIGHT oncesi) calisir;
            // buradaki cagri, dongu Street'te bittiyse kalan guvenlik agidir.
            if (!_shotPhone)
            {
                if (SceneManager.GetActiveScene().name == "Street")
                {
                    yield return CaptureLowCashPhoneCo("after-organic");
                }
                else
                {
                    FileLog("DIAG low-cash phone deferred: scene=" + SceneManager.GetActiveScene().name);
                }
            }
            // Bloklanma kestirmesi (yalnizca gerekliyse): 8 gecede $1,500'e
            // ulasilamadiysa ya da ilk mekan ($1,500) + Hi-Lo masasi ($400) icin
            // kasa yetersizse debug nakitle $3,000'a tamamla ve devam et.
            {
                GameSession sTop = GameSession.Instance;
                int cashTop = CashOf(sTop);
                if (sTop != null && sTop.State != null && cashTop < 3000
                    && SceneManager.GetActiveScene().name != "CareerSummary")
                {
                    if (SceneManager.GetActiveScene().name == "Street")
                    {
                        // Dusuk kasa (< $100) Street girisinde Necmi'nin telefonunu
                        // acmis olabilir; top-up bu modali kapatmaz, once surucu kapatir.
                        yield return DismissNarrative("street-topup-before");
                    }
                    int delta = 3000 - cashTop;
                    if (sTop.ResourceEffects != null)
                    {
                        sTop.ResourceEffects.ApplyDelta(sTop.State, ResourceKind.Cash, delta);
                    }
                    // Debug enjeksiyonu Resources.Cash'i dogrudan degistirir; HUD'u
                    // state ile tutarli tutmak icin StateChanged yayilir (08_citymap).
                    sTop.RaiseStateChanged();
                    FileLog("DEBUGCASH top-up: cash " + cashTop + " -> " + CashOf(sTop)
                        + " (ekonomi/bloklanma kestirmesi; organik kosu ustte gunluklu)");
                    Step("debug cash top-up (blocked/economy)", CashOf(sTop) >= 3000,
                        "cash " + cashTop + " -> " + CashOf(sTop));
                    if (SceneManager.GetActiveScene().name == "Street")
                    {
                        // Esik bayragi gece kapanisinda islenir: top-up sonrasi bir
                        // gece kapatip Continue ile CityMap'e gec.
                        var topStreetPanel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
                        bool topTableClosed = false;
                        yield return CloseStreetTableCo(topStreetPanel, delegate (bool r) { topTableClosed = r; });
                        if (topTableClosed)
                            FileLog("DIAG street-topup: acik masa modali EndNight oncesi kapatildi");
                        yield return DismissNarrative("street-topup");
                        nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
                        streetCtrl = FindInScene<StreetNightController>();
                        if (streetCtrl != null && !streetCtrl.IsNightBegun)
                        {
                            FileLog("BUGCTX street night begun degil; BeginStreetNight kestirmesi (top-up sonrasi kapanis icin)");
                            streetCtrl.BeginStreetNight();
                            yield return new WaitForSecondsRealtime(0.2f);
                        }
                        ClickButtonNamed("EndNightButton");
                        yield return WaitForReportWithModalCleanup("street night report after top-up",
                            "street-topup-report", topStreetPanel, 10f);
                        if (!ReportVisible())
                        {
                            LogHostState("street-topup-endnight");
                            if (streetCtrl != null)
                            {
                                var directTopReport = streetCtrl.CompleteNight();
                                FileLog("BUGCTX street topup direct CompleteNight=" + (directTopReport != null));
                                if (directTopReport != null && nightController != null)
                                    nightController.CompleteStreetNight(directTopReport);
                                yield return WaitForReportWithModalCleanup("street night report after top-up (direct)",
                                    "street-topup-report-direct", topStreetPanel, 5f);
                            }
                        }
                        if (ReportVisible())
                        {
                            ClickButtonIn(FindInScene<NightReportPanel>() != null
                                ? FindInScene<NightReportPanel>().transform : null, "ContinueButton");
                            // Top-up sonrasi kasa $3,000: Continue CityMap'e gecmeli;
                            // Street'te kalmak basari sayilmaz.
                            yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 15f,
                                "citymap after top-up night");
                            if (SceneManager.GetActiveScene().name != "CityMap")
                            {
                                LogHostState("street-topup-citymap");
                                FileLog("BUGCTX top-up sonrasi CityMap acilmadi; SceneFlow.LoadCityMap kestirmesi");
                                SceneFlow.LoadCityMap();
                                yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 8f,
                                    "citymap after top-up (shortcut)");
                            }
                        }
                        else
                        {
                            LogHostState("street-topup-no-report");
                            FileLog("BUGCTX street top-up raporu acilmadi; SceneFlow.LoadCityMap kestirmesi");
                            SceneFlow.LoadCityMap();
                            yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 8f,
                                "citymap after top-up (fallback)");
                        }
                    }
                }
                else
                {
                    FileLog("DEBUGCASH top-up gerekmedi: cash=" + cashTop);
                }
            }

            // --- 4. CityMap: ilk mekânı al ---
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("08_citymap.png");
            FileLog("citymap pins/buttons scan: " + DescribeButtonsNamedContaining("Pin"));
            // r6 (W2c): Rankings dugmesi -> siralama paneli karesi.
            {
                bool rankClicked = ClickButtonNamed("RankingsButton");
                yield return new WaitForSecondsRealtime(0.7f);
                var ranking = FindInScene<RankingPanel>();
                bool rankingOpen = ranking != null && ranking.gameObject.activeInHierarchy;
                FileLog("citymap RankingsButton clicked=" + rankClicked + " panelOpen=" + rankingOpen
                    + " body='" + TextOfObjectNamed("BodyText") + "'");
                if (rankingOpen) yield return Capture("18_ranking.png");
                if (ranking != null)
                {
                    yield return ClosePanelWithFallbackCo(ranking.transform, "CloseButton", "RankingPanel",
                        delegate { return ranking != null && ranking.gameObject.activeInHierarchy; },
                        null);
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            yield return DismissNarrative("citymap");
            var cityMapPanel = FindAnyObjectByType<CityMapPanel>(FindObjectsInactive.Include);
            // r5 (H-18): gorsel harita pinleri PinsRoot altinda; satin alinabilir
            // ForSale pinini sec (yoksa ilk ForSale, o da yoksa ilk pin), detay
            // kartindaki kilit nedenini gunlukle, sonra BuyButton.
            Button venueButton = null;
            if (cityMapPanel != null)
            {
                Transform pinsRoot = UiLookup.FindChild(cityMapPanel.transform, "PinsRoot");
                if (pinsRoot != null)
                {
                    var pinCtrl = FindInScene<CityMapController>();
                    int chosenIndex = -1;
                    int firstForSaleIndex = -1;
                    if (pinCtrl != null && pinCtrl.Pins != null)
                    {
                        for (int i = 0; i < pinCtrl.Pins.Count; i++)
                        {
                            CityMapPin p = pinCtrl.Pins[i];
                            if (p == null) continue;
                            if (p.Kind == CityMapPinKind.ForSale)
                            {
                                if (firstForSaleIndex < 0) firstForSaleIndex = i;
                                if (chosenIndex < 0 && p.CanBuy) chosenIndex = i;
                            }
                        }
                        if (chosenIndex < 0) chosenIndex = firstForSaleIndex;
                    }
                    var pinButtons = new List<Button>();
                    foreach (Button b in pinsRoot.GetComponentsInChildren<Button>(true))
                    {
                        FileLog("citymap pin button: " + b.name + " = " + ButtonLabel(b));
                        pinButtons.Add(b);
                    }
                    for (int i = 0; i < pinButtons.Count; i++)
                    {
                        Button b = pinButtons[i];
                        int idx = -1;
                        if (b.name.StartsWith("Pin_")) int.TryParse(b.name.Substring(4), out idx);
                        if (chosenIndex >= 0 && idx == chosenIndex) venueButton = b;
                    }
                    if (venueButton == null && pinButtons.Count > 0) venueButton = pinButtons[0];
                }
                if (venueButton == null)
                {
                    Transform venuesRoot = UiLookup.FindChild(cityMapPanel.transform, "VenuesRoot");
                    if (venuesRoot != null) venueButton = venuesRoot.GetComponentInChildren<Button>(true);
                }
            }
            bool venueClicked = venueButton != null && RealClickButton(venueButton, "citymap venue pin");
            yield return new WaitForSecondsRealtime(0.6f);
            FileLog("citymap detail lock text: '" + TextOfObjectNamed("DetailLockText") + "' body: '"
                + TextOfObjectNamed("DetailBodyText") + "'");
            bool buyClicked = false;
            if (SceneManager.GetActiveScene().name != "Venue")
            {
                Button buyButton = FindButtonNamed("BuyButton");
                bool buyInteractable = buyButton != null && buyButton.interactable
                    && buyButton.gameObject.activeInHierarchy;
                FileLog("citymap BuyButton state: found=" + (buyButton != null)
                    + " interactable=" + buyInteractable + " label='" + ButtonLabel(buyButton) + "'");
                if (!buyInteractable && cityMapPanel != null)
                {
                    // Urun tarafi nakit degisimini kacirdiysa paneli tazele; bu
                    // bir kestirme degil, kullanicinin gordugu kilitli butonu acar.
                    cityMapPanel.Refresh();
                    yield return null;
                    buyButton = FindButtonNamed("BuyButton");
                    buyInteractable = buyButton != null && buyButton.interactable
                        && buyButton.gameObject.activeInHierarchy;
                    FileLog("BUGCTX citymap BuyButton kilitliydi; Refresh sonrasi interactable="
                        + buyInteractable + " label='" + ButtonLabel(buyButton) + "'");
                }
                buyClicked = buyInteractable && ClickButtonNamed("BuyButton");
                FileLog("citymap BuyButton clicked=" + buyClicked + " interactable=" + buyInteractable);
            }
            Step("citymap first venue click", venueClicked, venueClicked ? ButtonLabel(venueButton) : "no venue button");
            Step("citymap BuyButton enabled", buyClicked, "buyClicked=" + buyClicked);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue", 10f, "venue scene");
            if (SceneManager.GetActiveScene().name != "Venue")
            {
                // Shortcut: dogrudan satin alma dene, sonra sahneyi yukle.
                var cityCtrl = FindInScene<CityMapController>();
                bool bought = false;
                if (cityCtrl != null) bought = cityCtrl.SelectVenue("venue_tier1_harbor", RelocationItemHandling.TransportItems);
                FileLog("BUGCTX direct SelectVenue=" + bought + " reason=" + (cityCtrl != null ? cityCtrl.LastFailureReason : "noctrl"));
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue", 8f, "venue scene (direct buy)");
            }
            if (SceneManager.GetActiveScene().name != "Venue")
            {
                FileLog("BUGCTX Venue sahnesine girilemedi; SceneFlow.LoadVenue kestirmesi");
                SceneFlow.LoadVenue();
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue", 8f, "venue scene (shortcut)");
            }
            yield return new WaitForSecondsRealtime(1.2f);
            yield return DismissNarrative("venue-buy");

            // r18: Venue adimlarina girmeden once state'in gercekten Venue modunda
            // ve aktif bir mekanla hazir oldugunu dogrula (bos Venue + mode=Street
            // zincirleme FAIL uretir); degilse bir kez satin almayi tekrar dene.
            bool venueReady = false;
            for (int attempt = 0; attempt < 2 && !venueReady; attempt++)
            {
                GameSession vSession = GameSession.Instance;
                NightMode vMode = vSession != null && vSession.State != null
                    ? vSession.State.CurrentMode : NightMode.Street;
                VenueInstanceState vActive = vSession != null ? vSession.GetActiveVenue() : null;
                venueReady = SceneManager.GetActiveScene().name == "Venue"
                    && vMode == NightMode.Venue && vActive != null;
                FileLog("venue state check attempt=" + attempt + " scene="
                    + SceneManager.GetActiveScene().name + " mode=" + vMode + " activeVenue="
                    + (vActive != null ? vActive.DisplayName + "/" + vActive.InstanceId : "yok"));
                if (venueReady) break;
                var retryCityCtrl = FindInScene<CityMapController>();
                if (retryCityCtrl != null)
                {
                    bool retryBought = retryCityCtrl.SelectVenue("venue_tier1_harbor", RelocationItemHandling.TransportItems);
                    FileLog("venue state retry SelectVenue=" + retryBought
                        + " reason=" + retryCityCtrl.LastFailureReason);
                }
                yield return new WaitForSecondsRealtime(0.6f);
            }
            Step("venue state mode + active venue", venueReady,
                venueReady ? "" : "scene=" + SceneManager.GetActiveScene().name + " state hazir degil");

            // --- 5. Venue Plan: eşya + personel + tadilat ---
            var planPanel = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            Button hiloButton = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Hi-Lo Table")
                ?? FindButtonWithAnyText(planPanel != null ? planPanel.transform : null, "Hi-Lo Table");
            bool hiloClicked = hiloButton != null && RealClickButton(hiloButton, "plan catalog Hi-Lo Table");
            yield return new WaitForSecondsRealtime(0.8f);
            GameSession session1 = GameSession.Instance;
            // r6 (H-25): katalog tiklamasi artik hayalet yerlestirme modunu acar.
            // Sanal fare ile merkez hucreye hayalet dusur, R ile dondur, sonra
            // PlacementModeController.HandleCellClick ile gercek hucreye yerlestir.
            {
                var plc = FindInScene<PlacementModeController>();
                FileLog("placement mode after catalog click: controller=" + (plc != null)
                    + " mode=" + (plc != null ? plc.Mode.ToString() : "?")
                    + " hint='" + (plc != null ? plc.HintText : "?") + "'"
                    + " readiness='" + TextOfObjectNamed("ReadinessText") + "'"
                    + " estimate='" + TextOfObjectNamed("TonightEstimateText") + "'");
                yield return MoveVirtualMouseToCenter();
                yield return new WaitForSecondsRealtime(0.5f);
                if (plc != null)
                {
                    FileLog("placement ghost: hasCell=" + plc.HasGhostCell
                        + " rotation=" + plc.GhostRotationQuarterTurns
                        + " ghostValid=" + (plc.CurrentGhost != null && plc.CurrentGhost.IsValid)
                        + " ghostCell=(" + (plc.CurrentGhost != null ? plc.CurrentGhost.GridX.ToString() : "?") + "," + (plc.CurrentGhost != null ? plc.CurrentGhost.GridY.ToString() : "?") + ")");
                    if (_diagMode && plc != null)
                    {
                        yield return MoveVirtualMouseToFraction(0.62f, 0.55f);
                        plc.RotateByInput();
                        yield return new WaitForSecondsRealtime(0.4f);
                        FileLog("15 oncesi diag ghost tasindi/donduruldu rotation=" + plc.GhostRotationQuarterTurns);
                    }
                    yield return Capture("15_placement_ghost.png");
                    if (_diagMode) LogHostState("placement-15");
                    bool rotated = plc.RotateByInput();
                    yield return new WaitForSecondsRealtime(0.4f);
                    FileLog("placement rotate(R): ok=" + rotated + " rotationNow=" + plc.GhostRotationQuarterTurns
                        + " ghostValid=" + (plc.CurrentGhost != null && plc.CurrentGhost.IsValid));
                }
                int beforePlace = CountPlacements(session1);
                bool placedViaMode = false;
                if (plc != null)
                {
                    int[,] cells = { { 0, 0 }, { 1, 0 }, { 2, 0 }, { 0, 1 }, { 1, 1 }, { 2, 1 }, { 0, 2 }, { 1, 2 }, { 2, 2 } };
                    for (int ci = 0; ci < cells.GetLength(0) && !placedViaMode; ci++)
                    {
                        plc.HandleCellClick(cells[ci, 0], cells[ci, 1]);
                        yield return new WaitForSecondsRealtime(0.3f);
                        placedViaMode = CountPlacements(session1) > beforePlace;
                        FileLog("placement HandleCellClick(" + cells[ci, 0] + "," + cells[ci, 1] + ") placed=" + placedViaMode);
                    }
                }
                Step("venue placement-mode Hi-Lo table", placedViaMode || CountPlacements(session1) > beforePlace,
                    "viaMode=" + placedViaMode + " placements=" + CountPlacements(session1));
            }
            int placementCount = CountPlacements(session1);
            Step("venue place Hi-Lo table", hiloClicked && placementCount > 0, "placements=" + placementCount);
            if (placementCount == 0)
            {
                var bm = FindInScene<BuildManager>();
                VenueInstanceState av = session1 != null ? session1.GetActiveVenue() : null;
                if (bm != null && av != null && av.Rooms != null && av.Rooms.Count > 0)
                {
                    var r = bm.TryBuyAndPlace(av.Rooms[0], "hilo_table", ItemQuality.Standard, 0, 0, 0);
                    FileLog("BUGCTX direct TryBuyAndPlace success=" + (r != null && r.Success) + " reason=" + (r != null ? r.ReasonCode : "null"));
                    yield return new WaitForSecondsRealtime(0.5f);
                    placementCount = CountPlacements(session1);
                    FileLog("BUGCTX placements after direct=" + placementCount);
                }
            }

            // r8 (RP-3 slot gorseli): Slot Machine de yerlestir (koltuk kapisi kaniti icin).
            {
                Button slotButton = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Slot Machine")
                    ?? FindButtonWithAnyText(planPanel != null ? planPanel.transform : null, "Slot Machine");
                bool slotClicked = slotButton != null && RealClickButton(slotButton, "plan catalog Slot Machine");
                yield return new WaitForSecondsRealtime(0.7f);
                var plc2 = FindInScene<PlacementModeController>();
                int beforeSlot = CountPlacements(session1);
                bool placedSlot = false;
                if (plc2 != null)
                {
                    for (int y2 = 0; y2 <= 5 && !placedSlot; y2++)
                    {
                        for (int x2 = 0; x2 <= 5 && !placedSlot; x2++)
                        {
                            plc2.HandleCellClick(x2, y2);
                            yield return new WaitForSecondsRealtime(0.15f);
                            placedSlot = CountPlacements(session1) > beforeSlot;
                        }
                    }
                }
                FileLog("slot placement: clicked=" + slotClicked + " placed=" + placedSlot + " placements=" + CountPlacements(session1));
                Step("venue place Slot Machine", placedSlot, "placements=" + CountPlacements(session1));
            }

            // r8 diag: rulet + blackjack masalarini da yerlestir (koltuk kapisi kaniti icin).
            if (_diagMode)
            {
                FileLog("DIAG cash: " + CashTopUpTo(6000, "diag-desks"));
                int beforeDiagRoulette = CountPlacements(session1);
                yield return PlaceViaCatalogDiagCo("Roulette Table", "diag-roulette", beforeDiagRoulette);
                int beforeDiagBlackjack = CountPlacements(session1);
                yield return PlaceViaCatalogDiagCo("Blackjack Table", "diag-blackjack", beforeDiagBlackjack);
                FileLog("DIAG desks placed total=" + CountPlacements(session1));
            }

            // QA18 D2: aday/atama kartlari Staff sekmesinde gorunur; gercek
            // sekme dugmesine tiklayip aktif kartlari kullan (pasif/gorunmez
            // dugmeye onClick.Invoke yok).
            if (planPanel != null)
                yield return SelectPlanTabCo(planPanel.transform, "TabStaffButton", "venue-hire");
            // Krupiye (Dealer) adayi bulana kadar en fazla 3 kez tazele; yoksa
            // ilk adayi ise al ve bunu gunluge dusur.
            Button candidate = null;
            for (int attempt = 0; attempt < 5 && candidate == null; attempt++)
            {
                Button refreshBtn = FindActiveButtonIn(planPanel != null ? planPanel.transform : null, "RefreshCandidatesButton");
                ClickActiveButton(refreshBtn, "venue refresh candidates attempt " + attempt);
                yield return new WaitForSecondsRealtime(0.8f);
                // r4: panelde "Assign dealer" satiri da "Dealer" icerir; aday
                // dugmesi yalniz CandidateButtonsRoot icinde ve o satir haric aranir.
                Transform candRoot = planPanel != null
                    ? UiLookup.FindChild(planPanel.transform, "StaffSection/CandidateButtonsRoot") : null;
                if (candRoot != null)
                {
                    foreach (var b in candRoot.GetComponentsInChildren<Button>(true))
                    {
                        string lbl = ButtonLabel(b);
                        if (lbl.Contains("Dealer") && !lbl.Contains("Assign dealer"))
                        { candidate = b; break; }
                    }
                }
                FileLog("hire attempt " + attempt + ": dealerButton=" + (candidate != null ? ButtonLabel(candidate) : "yok"));
            }
            if (candidate == null)
            {
                candidate = FindFirstChildButton(planPanel != null ? planPanel.transform : null, "StaffSection/CandidateButtonsRoot");
                FileLog("BUGCTX Dealer adayi bulunamadi; ilk aday dugmesi kullaniliyor: "
                    + (candidate != null ? ButtonLabel(candidate) : "yok"));
            }
            bool hired = candidate != null;
            string hiredLabel = hired ? ButtonLabel(candidate) : "";
            if (hired) hired = ClickActiveButton(candidate, "venue hire first candidate");
            yield return new WaitForSecondsRealtime(0.6f);
            int staffCount = session1 != null && session1.State != null && session1.State.Staff != null
                ? session1.State.Staff.Count : -1;
            Step("venue hire staff", hired && staffCount > 0, "staff=" + staffCount + " hired=" + hiredLabel);
            // r4: krupiye masaya otomatik atandi mi? (placement.AssignedDealerStaffId /
            // staff.AssignedPlacementId eslesmesi) gunlukle.
            if (session1 != null && session1.State != null)
            {
                var av2 = session1.GetActiveVenue();
                if (av2 != null && av2.Rooms != null && session1.State.Staff != null)
                {
                    foreach (var room in av2.Rooms)
                    {
                        if (room.Placements == null) continue;
                        foreach (var pl in room.Placements)
                            FileLog("DEALERASSIGN placement item=" + pl.ItemDefinitionId + " assignedDealer='" + pl.AssignedDealerStaffId + "'");
                    }
                    foreach (var st in session1.State.Staff)
                        FileLog("DEALERASSIGN staff id=" + st.StaffId + " role=" + st.RoleKind + " assignedPlacement='" + st.AssignedPlacementId + "' venue='" + st.AssignedVenueInstanceId + "'");
                }
            }
            // r8 diag: rulet/blackjack masalarina krupiye ata (koltuk kapisini ac).
            if (_diagMode) yield return HireAssignDealerDiagCo("diag-desks");

            if (staffCount == 0)
            {
                var sm = FindInScene<StaffManager>();
                if (sm != null && session1 != null && session1.State != null && session1.State.PendingCandidates.Count > 0)
                {
                    // Yedek de krupiye (Dealer) adayini alir; ilk aday temizlikci olabilir.
                    string cid = null;
                    foreach (var pc in session1.State.PendingCandidates)
                        if (pc != null && pc.RoleKind == StaffRoleKind.Dealer) { cid = pc.CandidateId; break; }
                    if (cid == null) cid = session1.State.PendingCandidates[0].CandidateId;
                    string vid = session1.GetActiveVenue() != null ? session1.GetActiveVenue().InstanceId : "";
                    bool ok = sm.HireCandidate(cid, vid, "");
                    FileLog("BUGCTX direct HireCandidate=" + ok + " cid=" + cid);
                    yield return new WaitForSecondsRealtime(0.4f);
                    staffCount = session1.State.Staff.Count;
                }
                else
                {
                    FileLog("BUGCTX direct hire atlandi: staffManager=" + (sm != null) + " candidates=" + (session1 != null && session1.State != null ? session1.State.PendingCandidates.Count.ToString() : "?"));
                }
            }

            // QA18 D2: CleanTrashButton yalniz Rooms sekmesinde aktiftir; gercek
            // sekme dugmesiyle acilir, aktif dugmeye tiklanir.
            yield return SelectPlanTabCo(planPanel != null ? planPanel.transform : null, "TabRoomsButton", "venue-trash");
            yield return new WaitForSecondsRealtime(0.15f);
            Button trashBtn = FindActiveButtonIn(planPanel != null ? planPanel.transform : null, "CleanTrashButton");
            bool trashClicked = ClickActiveButton(trashBtn, "venue clean trash");
            yield return new WaitForSecondsRealtime(0.6f);
            Step("venue clean trash click", trashClicked, "placements=" + CountPlacements(session1));

            // Tadilat dugmesi yalnizca RenovationButtonsRoot icinde aranir ve
            // Renovation sekmesinde aktiftir; tum panelde "Trash" aramak sabit
            // CleanTrashButton'a isabet eder.
            yield return SelectPlanTabCo(planPanel != null ? planPanel.transform : null, "TabRenovationButton", "venue-renovation");
            yield return new WaitForSecondsRealtime(0.15f);
            Transform renovationRoot = planPanel != null
                ? UiLookup.FindChild(planPanel.transform, "BuildSection/RenovationButtonsRoot") : null;
            Button renovation = renovationRoot != null ? renovationRoot.GetComponentInChildren<Button>(false) : null;
            bool renovated = renovation != null && ClickActiveButton(renovation, "venue renovation");
            yield return new WaitForSecondsRealtime(0.5f);
            Step("venue renovation click", renovated, renovated ? ButtonLabel(renovation) : "no renovation button");
            yield return SelectPlanTabCo(planPanel != null ? planPanel.transform : null, "TabGamesButton", "venue-renovation-restore");
            // r5: tema dugmesi + katalogda yeni esyalar listede mi, gunlukle.
            FileLog("venue plan buttons containing 'Theme': " + DescribeButtonsNamedContaining("Theme"));
            FileLog("venue plan item Hi-Lo labels sample: " + DescribeButtonsNamedContaining("Table"));
            if (_diagMode)
            {
                // r13 diag: uclu ikonlu toast satirlari kaniti (09b).
                var gsToast = GameSession.Instance;
                if (gsToast != null)
                {
                    gsToast.ShowToast("Trash cleared.");
                    gsToast.ShowToast("Placed Hi-Lo Table (Standard).");
                    gsToast.ShowToast("Hired.");
                    yield return new WaitForSecondsRealtime(0.6f);
                }
                yield return Capture("09b_toast_rows.png");
                // r15 diag: ayni mesaj 4 kez -> dedup tek satir kaniti (09c).
                yield return new WaitForSecondsRealtime(2.5f);
                if (gsToast != null)
                {
                    for (int ti = 0; ti < 4; ti++)
                    {
                        gsToast.ShowToast("Cannot place here (overlap). Press R to rotate or Esc to cancel.");
                        yield return new WaitForSecondsRealtime(0.2f);
                    }
                    yield return new WaitForSecondsRealtime(0.8f);
                }
                yield return Capture("09c_toast_dedup.png");
                // r16 diag: overlap mesaji tek basina tam iki satir gorunsun (09d).
                yield return new WaitForSecondsRealtime(3f);
                if (gsToast != null)
                {
                    gsToast.ShowToast("Cannot place here (overlap). Press R to rotate or Esc to cancel.");
                    yield return new WaitForSecondsRealtime(0.8f);
                }
                yield return Capture("09d_toast_overlap_full.png");
                // FIX-28: diag toast enjeksiyonlari 09/09f/09e temiz plan karelerine
                // sizmasin; toast omru (3.5 sn) bitsin ve secili yerlestirme modu kapansin.
                yield return new WaitForSecondsRealtime(4.0f);
                ClickButtonNamed("CancelPlacementButton");
                yield return new WaitForSecondsRealtime(0.3f);
            }
            yield return Capture("09_venue_plan.png");
            if (_diagMode)
            {
                ClickButtonNamed("TabDecorButton");
                yield return new WaitForSecondsRealtime(0.7f);
                yield return Capture("09f_plan_v3_decor.png");
                ClickButtonNamed("TabGamesButton");
                yield return new WaitForSecondsRealtime(0.7f);
                yield return Capture("09e_plan_v3.png");
            }
            if (_diagMode) LogHostState("plan-09");
            if (_diagMode)
            {
                // QA18 / HCI-R2-02: gercek oyuncu akisiyla kayit slotu karesi:
                // ESC (pause) -> SAVE GAME -> SaveSlotsPanel (Plan'da aktif) -> Slot 1'e
                // kaydet -> slot 1 dolu detayini gosteren kare -> panel/pause kapat.
                // Eskiden pause'da "Load" dugmesi araniyordu; oyuncu-ici pause
                // panelinde yalniz SAVE GAME var (Load Game ana menudedir). Plan
                // ekranindaki PauseButton gece hizi pause'udur, ayarlar panelini acmaz.
                yield return PressEscapeKey();
                yield return new WaitForSecondsRealtime(0.5f);
                var pauseP = FindInScene<PauseSettingsPanel>();
                bool pauseOpen = pauseP != null && pauseP.IsOpen;
                if (!pauseOpen && pauseP != null)
                {
                    FileLog("BUGCTX 23c ESC pause acmadi; PauseSettingsPanel.Open kestirmesi");
                    pauseP.Open();
                    yield return new WaitForSecondsRealtime(0.3f);
                    pauseOpen = pauseP.IsOpen;
                }
                FileLog("DIAG 23c pauseOpen=" + pauseOpen);
                Button saveBtn = pauseP != null ? UiLookup.FindComponent<Button>(pauseP.transform, "SaveGameButton") : null;
                if (saveBtn == null && pauseP != null) saveBtn = FindButtonContaining(pauseP.transform, "SAVE");
                FileLog("DIAG 23c pauseSaveBtn=" + (saveBtn != null ? ButtonLabel(saveBtn) : "yok")
                    + " active=" + (saveBtn != null && saveBtn.gameObject.activeInHierarchy)
                    + " interactable=" + (saveBtn != null && saveBtn.interactable));
                if (saveBtn != null && saveBtn.gameObject.activeInHierarchy && saveBtn.interactable)
                    SafeInvoke(saveBtn, "pause save slots (23c)");
                yield return new WaitForSecondsRealtime(0.8f);
                var slotsP = FindInScene<SaveSlotsPanel>();
                bool slotsOpen = slotsP != null && slotsP.IsOpen;
                FileLog("DIAG 23c slots open=" + slotsOpen);
                if (slotsOpen)
                {
                    Button slot1Save = FindSlotCardButton(slotsP.transform, "SlotCard1", "SaveButton");
                    int saveClicks = 0;
                    for (int attempt = 0; attempt < 2 && slot1Save != null; attempt++)
                    {
                        string lbl = ButtonLabel(slot1Save);
                        FileLog("DIAG 23c slot1 save btn='" + lbl + "' interactable=" + slot1Save.interactable
                            + " active=" + slot1Save.gameObject.activeInHierarchy);
                        if (!slot1Save.interactable || !slot1Save.gameObject.activeInHierarchy) break;
                        SafeInvoke(slot1Save, "slot1 save (23c) attempt" + attempt);
                        saveClicks++;
                        yield return new WaitForSecondsRealtime(0.6f);
                        var slotsNow = FindInScene<SaveSlotsPanel>();
                        slot1Save = FindSlotCardButton(slotsNow != null ? slotsNow.transform : null, "SlotCard1", "SaveButton");
                        if (slot1Save == null) break;
                        string after = ButtonLabel(slot1Save);
                        FileLog("DIAG 23c slot1 save btn after='" + after + "'");
                        // Ilk tik bos slota yazar (etiket Overwrite'a doner); dolu
                        // slotta ilk tik onay kurar ("Confirm overwrite"), ikinci
                        // tik gercekten kaydeder.
                        if (after.IndexOf("Confirm", StringComparison.OrdinalIgnoreCase) < 0) break;
                    }
                    GameSession gs23 = GameSession.Instance;
                    bool slot1Has = gs23 != null && gs23.HasSlot(1);
                    slotsP = FindInScene<SaveSlotsPanel>();
                    TextMeshProUGUI slotsTitle = slotsP != null ? UiLookup.FindText(slotsP.transform, "TitleText") : null;
                    FileLog("DIAG 23c slot1 saved=" + slot1Has + " clicks=" + saveClicks
                        + " title='" + (slotsTitle != null ? slotsTitle.text : "?") + "'");
                    Transform card1 = FindSlotCard(slotsP != null ? slotsP.transform : null, "SlotCard1");
                    if (card1 != null)
                    {
                        var cardSb = new System.Text.StringBuilder();
                        foreach (TextMeshProUGUI tmp in card1.GetComponentsInChildren<TextMeshProUGUI>(true))
                            cardSb.Append("'").Append(tmp.text).Append("' ");
                        FileLog("DIAG 23c slot1 card=" + cardSb);
                    }
                    yield return Capture("23c_save_slots_slot1.png");
                    yield return ClosePanelWithFallbackCo(slotsP != null ? slotsP.transform : null,
                        "CloseButton", "SaveSlotsPanel",
                        delegate { return slotsP != null && slotsP.IsOpen; },
                        delegate { if (slotsP != null) slotsP.Close(); });
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                else
                {
                    yield return Capture("23c_save_slots_slot1.png");
                }
                if (pauseP != null && pauseP.IsOpen)
                {
                    yield return ClosePanelWithFallbackCo(pauseP.transform, "ResumeButton", "PauseSettingsPanel",
                        delegate { return pauseP != null && pauseP.IsOpen; },
                        delegate { if (pauseP != null) pauseP.Close(); },
                        "HeaderCloseButton", "CloseButton");
                    yield return new WaitForSecondsRealtime(0.5f);
                }
            }

            // r6 (W2b): gardırop ve personel panellerini ac/karele/kapat.
            {
                bool wClicked = ClickButtonNamed("WardrobeButton");
                yield return new WaitForSecondsRealtime(0.7f);
                var wardrobe = FindInScene<WardrobeShopPanel>();
                FileLog("wardrobe button clicked=" + wClicked + " panelFound=" + (wardrobe != null)
                    + " active=" + (wardrobe != null && wardrobe.gameObject.activeInHierarchy));
                yield return Capture("16_wardrobe.png");
                if (_diagMode && wardrobe != null)
                {
                    // r13 diag: Hats sekme filtresi kaniti (16c).
                    Button hatsBtn = FindButtonContaining(wardrobe.transform, "Hats");
                    if (hatsBtn != null) SafeInvoke(hatsBtn, "wardrobe Hats tab");
                    yield return new WaitForSecondsRealtime(0.6f);
                    yield return Capture("16c_wardrobe_filter.png");
                    // r14 diag: kilitli satiri sec (16d kaniti: kilit nedeni cipi).
                    Button fedoraBtn = FindButtonContaining(wardrobe.transform, "Fedora");
                    if (fedoraBtn != null) SafeInvoke(fedoraBtn, "wardrobe Fedora row (16d)");
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Capture("16d_wardrobe_row_locked.png");
                    // WP-9 (V44): kilitli Fedora'da Buy/Wear/Remove pasif gorunmeli.
                    Button diagBuy = UiLookup.FindComponent<Button>(wardrobe.transform, "BuyButton");
                    Button diagWear = UiLookup.FindComponent<Button>(wardrobe.transform, "EquipButton");
                    Button diagRemove = UiLookup.FindComponent<Button>(wardrobe.transform, "UnequipButton");
                    FileLog("DIAG 16d locked: buy='" + ButtonLabel(diagBuy) + "' interactable="
                        + (diagBuy != null && diagBuy.interactable) + " wearInteractable="
                        + (diagWear != null && diagWear.interactable) + " removeInteractable="
                        + (diagRemove != null && diagRemove.interactable));
                    // WP-9 (V44): acik ve uygun parca (Flat Cap) secilip satin alinir;
                    // 16e satin alma sonrasi toast + Owned/Wear durumunu gosterir.
                    Button flatCapBtn = FindButtonContaining(wardrobe.transform, "Flat Cap");
                    if (flatCapBtn != null) SafeInvoke(flatCapBtn, "wardrobe Flat Cap row (16e pre)");
                    yield return new WaitForSecondsRealtime(0.4f);
                    FileLog("DIAG 16e beforeBuy: buy='" + ButtonLabel(diagBuy) + "' interactable="
                        + (diagBuy != null && diagBuy.interactable));
                    if (diagBuy != null && diagBuy.interactable) SafeInvoke(diagBuy, "wardrobe BuyButton (16e)");
                    yield return new WaitForSecondsRealtime(0.6f);
                    FileLog("DIAG 16e afterBuy: buy='" + ButtonLabel(diagBuy) + "' interactable="
                        + (diagBuy != null && diagBuy.interactable) + " wearInteractable="
                        + (diagWear != null && diagWear.interactable));
                    yield return Capture("16e_wardrobe_buy_1000.png");
                    Button allBtn = FindButtonContaining(wardrobe.transform, "All");
                    if (allBtn != null) SafeInvoke(allBtn, "wardrobe All tab");
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                if (_diagMode && wardrobe != null)
                {
                    var sr = wardrobe.GetComponentInChildren<ScrollRect>(true);
                    if (sr != null) { sr.verticalNormalizedPosition = 0f; yield return new WaitForSecondsRealtime(0.6f); }
                    yield return Capture("16b_wardrobe_scrolled.png");
                    if (sr != null) sr.verticalNormalizedPosition = 1f;
                }
                if (wardrobe != null)
                {
                    // Ilk giyilebilir esya satirini secmeyi dene (varsa), sonra kapat.
                    Transform shopRoot = UiLookup.FindChild(wardrobe.transform, "ShopListRoot");
                    if (shopRoot != null)
                    {
                        Button firstItem = shopRoot.GetComponentInChildren<Button>(true);
                        FileLog("wardrobe first item button in ShopListRoot: " + (firstItem != null ? ButtonLabel(firstItem) : "yok"));
                    }
                    yield return ClosePanelWithFallbackCo(wardrobe.transform, "CloseButton", "WardrobeShopPanel",
                        delegate { return wardrobe != null && wardrobe.IsOpen; },
                        delegate { if (wardrobe != null) wardrobe.Close(); });
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            {
                bool sClicked = ClickButtonNamed("StaffButton");
                yield return new WaitForSecondsRealtime(0.7f);
                var staffPanel = FindInScene<StaffPanel>();
                FileLog("staff panel button clicked=" + sClicked + " panelFound=" + (staffPanel != null)
                    + " active=" + (staffPanel != null && staffPanel.gameObject.activeInHierarchy));
                yield return Capture("17_staff_panel.png");
                if (_diagMode && staffPanel != null)
                {
                    var srStaff = staffPanel.GetComponentInChildren<ScrollRect>(true);
                    if (srStaff != null) { srStaff.verticalNormalizedPosition = 0f; yield return new WaitForSecondsRealtime(0.6f); }
                    yield return Capture("17b_staff_scrolled.png");
                    if (srStaff != null) { srStaff.verticalNormalizedPosition = 0.45f; yield return new WaitForSecondsRealtime(0.6f); }
                    // r18 fix: yalniz kaydirilmis listeyi degil, Assignments satirina
                    // tiklayarak acilan gercek atama kartini karele (V48).
                    Transform assignmentRoot = UiLookup.FindChild(staffPanel.transform, "AssignmentListRoot");
                    Button assignmentRow = null;
                    if (assignmentRoot != null)
                    {
                        foreach (Button b in assignmentRoot.GetComponentsInChildren<Button>(true))
                        {
                            if (b.gameObject.activeInHierarchy) { assignmentRow = b; break; }
                        }
                    }
                    bool assignCardOpened = false;
                    if (assignmentRow != null)
                    {
                        string assignRowLabel = ButtonLabel(assignmentRow);
                        SafeInvoke(assignmentRow, "staff assignment row (17c)");
                        yield return new WaitForSecondsRealtime(0.5f);
                        Transform assignCard = UiLookup.FindChild(staffPanel.transform, "AssignmentCard");
                        assignCardOpened = staffPanel.IsAssignmentCardOpen && assignCard != null
                            && assignCard.gameObject.activeInHierarchy;
                        FileLog("DIAG 17c assignment card: row='" + assignRowLabel + "' opened=" + assignCardOpened
                            + " isOpen=" + staffPanel.IsAssignmentCardOpen);
                        if (assignCard != null)
                            FileLog("DIAG 17c assignment card nodes: " + string.Join(" | ",
                                assignCard.GetComponentsInChildren<Transform>(true).Length + " transforms"));
                    }
                    else
                    {
                        FileLog("DIAG 17c assignment card: AssignmentListRoot satiri yok");
                    }
                    yield return Capture("17c_staff_assignment_card.png");
                    Step("staff assignment card opens", assignCardOpened, "");
                    if (assignCardOpened)
                    {
                        Button cancelCard = UiLookup.FindComponent<Button>(staffPanel.transform, "AssignmentCard/CancelButton");
                        if (cancelCard != null) SafeInvoke(cancelCard, "staff assignment card cancel");
                        yield return new WaitForSecondsRealtime(0.3f);
                        FileLog("DIAG 17c assignment card after cancel open=" + staffPanel.IsAssignmentCardOpen);
                    }
                    if (srStaff != null) srStaff.verticalNormalizedPosition = 1f;
                }
                if (staffPanel != null)
                {
                    yield return ClosePanelWithFallbackCo(staffPanel.transform, "CloseButton", "StaffPanel",
                        delegate { return staffPanel != null && staffPanel.IsOpen; },
                        delegate { if (staffPanel != null) staffPanel.Close(); },
                        "StaffButton");
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            yield return DismissNarrative("venue-plan");

            // --- 6. Geceyi ac (gercek dugme), HUD hiz/duraklatma + Space, mini oyunlar ---
            int cashBeforeVenueNight = CashOf(session1);
            FileLog("ECONOMY venue night1 start cash=" + cashBeforeVenueNight);
            {
                var hostPre = FindInScene<MiniGamePlayerHost>();
                if (hostPre != null && hostPre.IsOpen)
                {
                    FileLog("host open before night; closing so crowd/decision are visible");
                    yield return ClosePanelWithFallbackCo(hostPre.transform, "CloseButton", "MiniGamePlayerHost",
                        delegate { return hostPre != null && hostPre.IsOpen; },
                        delegate { if (hostPre != null) hostPre.Close(); });
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            // QA18 D2: C2 OPEN NIGHT kilidi tum hazirlik kosullarini ister; once
            // gercek UI akislariyla (cop/krupiye/guc) hazirla, sonra aktif butona bas.
            yield return PrepareVenueNightCo("tier1-night1");
            ClickOpenNightButton("tier1-night1");
            yield return new WaitForSecondsRealtime(1f);
            var nc = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            if (nc != null && !nc.IsNightOpen)
            {
                float openWait = 0f;
                while (openWait < 2f && !nc.IsNightOpen)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    openWait += 0.25f;
                }
            }
            bool nightOpened = nc != null && nc.IsNightOpen;
            FileLog("venue night opened=" + nightOpened + " phase="
                + (nc != null && nc.Flow != null && nc.Flow.State != null ? nc.Flow.State.CurrentPhase.ToString() : "?"));
            yield return DismissNarrative("night-open");
            {
                var hostNight = FindInScene<MiniGamePlayerHost>();
                if (hostNight != null && hostNight.IsOpen)
                {
                    FileLog("host open at night start; closing so crowd/decision visible");
                    yield return ClosePanelWithFallbackCo(hostNight.transform, "CloseButton", "MiniGamePlayerHost",
                        delegate { return hostNight != null && hostNight.IsOpen; },
                        delegate { if (hostNight != null) hostNight.Close(); });
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            bool speedOk = false;
            bool pauseOk = false;
            if (nc != null && nc.Flow != null)
            {
                ClickButtonNamed("Speed1Button");
                yield return new WaitForSecondsRealtime(0.3f);
                bool speed1 = nc.Flow.Speed == NightSpeed.Normal && !nc.Flow.IsPaused;
                ClickButtonNamed("Speed3Button");
                yield return new WaitForSecondsRealtime(0.3f);
                bool speed3 = nc.Flow.Speed == NightSpeed.Triple;
                ClickButtonNamed("PauseButton");
                yield return new WaitForSecondsRealtime(0.3f);
                bool pausedByButton = nc.Flow.IsPaused;
                // Space: enjekte tus gercek HandleSpeedKeys yolundan gecer.
                yield return PressSpaceKey();
                yield return new WaitForSecondsRealtime(0.4f);
                bool resumedBySpace = !nc.Flow.IsPaused;
                string spaceNote = resumedBySpace ? "space-resumed" : "space-injection-ineffective";
                if (!resumedBySpace)
                {
                    FileLog("SPACE: enjekte Space duraklatmayi kaldirmadi (test harnes kisiti olabilir); PauseButton ile devam");
                    ClickButtonNamed("PauseButton");
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                // Rapor bekleme dongusu 3x ile aksin.
                ClickButtonNamed("Speed3Button");
                yield return new WaitForSecondsRealtime(0.3f);
                speedOk = speed1 && speed3 && nc.Flow.Speed == NightSpeed.Triple;
                pauseOk = pausedByButton;
                FileLog("SPACE result: " + spaceNote);
                Step("night speed/pause controls", speedOk && pauseOk,
                    "1x=" + speed1 + " 3x=" + speed3 + " pauseBtn=" + pausedByButton + " " + spaceNote);
            }
            else
            {
                Step("night speed/pause controls", false, "NightController/Flow yok");
            }
            Step("venue night opened", nightOpened, nightOpened ? "" : "IsNightOpen false");
            yield return new WaitForSecondsRealtime(2f);
            yield return Capture("06_venue_night.png");
            if (_diagMode)
            {
                LogHostState("gece-acik-06");
                yield return ForceDecisionCardCo();
                LogHostState("gece-karar-sonrasi");
            }
            var instantBar = FindInScene<InstantEventBar>();
            FileLog("instant event bar active="
                + (instantBar != null && instantBar.gameObject.activeInHierarchy));

            // --- 6a. Anlik olay ikonu: gece akarken ikonu bekle, once ekran
            // goruntusu al, sonra gercek ikon dugmesine tikla. Ikon spawn'i
            // zarla (%35/roll) oldugu icin sinirlari vardir; cikmazsa RAPORLA-VE-GEC.
            bool instantOk = false;
            string instantLabel = "";
            float instantWaited = 0f;
            int instantIconsSeen = 0;
            while (instantWaited < (_diagMode ? 60f : 9f))
            {
                instantBar = FindInScene<InstantEventBar>();
                yield return HandleDecisionCardCo();
                yield return DismissNarrative("venue-night-wait");
                if (_diagMode && instantWaited < 45f && instantBar != null && instantBar.VisibleIconCount == 0)
                {
                    var emDiag = FindInScene<EventManager>();
                    if (emDiag != null)
                    {
                        var spawnedDiag = emDiag.RollInstantNow(null);
                        FileLog("DIAG instant roll spawned=" + (spawnedDiag != null ? spawnedDiag.Count.ToString() : "null"));
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                }
                if (instantBar != null)
                {
                    instantIconsSeen = instantBar.VisibleIconCount;
                    if (instantIconsSeen > 0)
                    {
                        yield return Capture("06b_instant_event.png");
                        Transform iconsRoot = UiLookup.FindChild(instantBar.transform, "IconsRoot");
                        Button icon = iconsRoot != null ? iconsRoot.GetComponentInChildren<Button>(true) : null;
                        instantLabel = icon != null ? ButtonLabel(icon) : "";
                        if (_diagMode && icon != null)
                        {
                            var irt = icon.GetComponent<RectTransform>();
                            FileLog("DIAG pin06 icon=" + icon.gameObject.name + " active=" + icon.gameObject.activeInHierarchy
                                + " sibling=" + (icon.transform.parent != null ? icon.transform.GetSiblingIndex().ToString() : "-")
                                + " screenPos=" + (irt != null ? irt.position.ToString("F0") : "?")
                                + " sizeDelta=" + (irt != null ? irt.sizeDelta.ToString("F0") : "?"));
                        }
                        instantOk = icon != null && SafeInvoke(icon, "instant event icon");
                        yield return new WaitForSecondsRealtime(0.6f);
                        if (_diagMode) yield return Capture("06c_event_pin_clicked.png");
                        // FIX-28: V59 kartı eylem onayıyla çözülür, CONTINUE/Close ile
                        // kapanır. Kart açık bırakılırsa sonraki minigame karelerini
                        // örter ve gece raporu/karar modalını kilitler.
                        yield return ResolveInstantEventCardCo();
                        break;
                    }
                }
                if (ReportVisible()) break;
                yield return new WaitForSecondsRealtime(0.25f);
                instantWaited += 0.25f;
            }
            Step("instant event icon clicked", instantOk,
                "label=" + instantLabel + " waited=" + instantWaited + "s icons=" + instantIconsSeen);
            // r5 (H-12): gece kalabaligi/personel sahnede mi (olay sonrasi kare)?
            // (11_event.png, olay ikonu tiklanmadan onceki 06b karesinin kopyasi olarak saklanir.)
            if (!_diagMode) yield return Capture("10_venue_night_crowd.png");
            else FileLog("DIAG 10 karesi gece sonuna ertelendi (06/06b ile piksel ayrim icin)");
            if (_diagMode) LogHostState("gece-10");

            // --- 6b. Mini oyun: HUD "masaya otur" dugmesiyle ac (gercek akis) ---
            var host = FindInScene<MiniGamePlayerHost>();
            bool hostOpened = OpenHostViaHud(host);
            yield return new WaitForSecondsRealtime(0.6f);
            if (host != null) hostOpened = hostOpened || host.IsOpen;
            bool hiloOk = false;
            bool hiloSelected = false;
            if (host != null && host.IsOpen)
            {
                yield return SelectHostKindCo(host, "KindHiLoButton", GameKind.HiLo);
                hiloSelected = _kindSelected;
                SetInputIn(host.transform, "BetInput", "25");
                ClickButtonIn(host.transform, "StartButton");
                yield return new WaitForSecondsRealtime(0.8f);
                hiloOk = hiloSelected && host.ActiveSession != null && host.ActiveSession.Kind == GameKind.HiLo;
                for (int i = 0; i < 6 && host.ActiveSession != null
                    && host.ActiveSession.State != MiniGameSessionState.Resolved; i++)
                {
                    Button action = FindFirstActionButton(host.transform, null);
                    if (action == null) break;
                    if (!SafeInvoke(action, "hilo action " + ButtonLabel(action))) break;
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                hiloOk = hiloOk && host.ActiveSession != null;
            }
            Step("venue minigame Hi-Lo opened", hostOpened && hiloOk,
                "hostOpen=" + hostOpened + " selected=" + hiloSelected + " session=" + (host != null && host.ActiveSession != null)
                + " kind=" + (host != null && host.ActiveSession != null ? host.ActiveSession.Kind.ToString() : "-"));
            if (host != null) yield return Capture("08_minigame.png");
            if (host != null)
            {
                yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // --- 6c. Mini oyun: rulet ---
            bool rouletteOk = false;
            bool hostReopened = false;
            bool rouletteSelected = false;
            if (host != null)
            {
                hostReopened = OpenHostViaHud(host);
                yield return new WaitForSecondsRealtime(0.6f);
                if (host.IsOpen) hostReopened = true;
                if (host.IsOpen)
                {
                    yield return SelectHostKindCo(host, "KindRouletteButton", GameKind.Roulette);
                    rouletteSelected = _kindSelected;
                }
                if (host.IsOpen && rouletteSelected)
                {
                    SetInputIn(host.transform, "BetInput", "25");
                    SetInputIn(host.transform, "RouletteBetInput", "red");
                    ClickButtonIn(host.transform, "StartButton");
                    yield return new WaitForSecondsRealtime(0.8f);
                    rouletteOk = host.ActiveSession != null && host.ActiveSession.Kind == GameKind.Roulette;
                    // Rulet sirasi: once place_bet, sonra spin (bahissiz spin
                    // Act icinde InvalidOperationException firlatir).
                    Transform actionsRoot = UiLookup.FindChild(host.transform, "ActionsRoot");
                    Button betButton = FindButtonContaining(actionsRoot, "bet");
                    if (betButton != null)
                    {
                        SafeInvoke(betButton, "roulette place_bet");
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    for (int i = 0; i < 4 && host.ActiveSession != null
                        && host.ActiveSession.State != MiniGameSessionState.Resolved; i++)
                    {
                        Button action = FindButtonContaining(actionsRoot, "spin")
                            ?? FindFirstActionButton(host.transform, null);
                        if (action == null) break;
                        if (!SafeInvoke(action, "roulette action " + ButtonLabel(action))) break;
                        yield return new WaitForSecondsRealtime(0.6f);
                    }
                    rouletteOk = rouletteOk && host.ActiveSession != null;
                }
            }
            // r6 (H-11 duzeltmesi): rulet masasi yoksa dugme pasif olmali (koltuk kapisi).
            bool rouletteGated = false;
            if (host != null)
            {
                Button rb = UiLookup.FindComponent<Button>(host.transform, "KindRouletteButton");
                rouletteGated = rb != null && !rb.interactable;
                FileLog("roulette seat gate: buttonInteractable=" + (rb != null && rb.interactable) + " gated=" + rouletteGated);
            }
            Step("venue minigame Roulette opened", hostReopened && ((rouletteSelected && rouletteOk) || rouletteGated),
                "hostOpen=" + hostReopened + " selected=" + rouletteSelected
                + " session=" + (host != null && host.ActiveSession != null)
                + " kind=" + (host != null && host.ActiveSession != null ? host.ActiveSession.Kind.ToString() : "-")
                + " seatGated=" + rouletteGated);
            if (host != null && rouletteSelected) yield return Capture("13_minigame_roulette.png");
            // r10 diag: ek spinlerle LAST NUMBERS'i doldur (13b coklu kare).
            if (_diagMode && host != null && host.IsOpen && host.ActiveSession != null && rouletteSelected)
            {
                int spins = 0;
                for (int i = 0; i < 10 && spins < 4; i++)
                {
                    Transform ar2 = UiLookup.FindChild(host.transform, "ActionsRoot");
                    Button bb2 = FindButtonContaining(ar2, "bet");
                    if (bb2 != null && bb2.interactable)
                    {
                        SafeInvoke(bb2, "roulette place_bet (multi)");
                        yield return new WaitForSecondsRealtime(0.4f);
                    }
                    Button spinBtn = FindButtonContaining(ar2, "spin")
                        ?? FindButtonContaining(host.transform, "PLAY AGAIN")
                        ?? FindFirstActionButton(host.transform, null);
                    if (spinBtn == null) break;
                    if (!SafeInvoke(spinBtn, "roulette multi spin " + ButtonLabel(spinBtn))) break;
                    spins++;
                    yield return new WaitForSecondsRealtime(0.7f);
                }
                FileLog("DIAG roulette multi spins=" + spins);
                yield return Capture("13b_roulette_multi.png");
            }
            if (host != null)
            {
                yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // --- 6c2. Mini oyun: slot (RP-3 kabin gorseli) ---
            bool slotOk = false;
            bool hostReopenedSlot = false;
            bool slotSelected = false;
            if (host != null)
            {
                hostReopenedSlot = OpenHostViaHud(host);
                yield return new WaitForSecondsRealtime(0.6f);
                if (host.IsOpen) hostReopenedSlot = true;
                if (host.IsOpen)
                {
                    yield return SelectHostKindCo(host, "KindSlotButton", GameKind.Slot);
                    slotSelected = _kindSelected;
                }
                if (host.IsOpen && slotSelected)
                {
                    SetInputIn(host.transform, "BetInput", "25");
                    ClickButtonIn(host.transform, "StartButton");
                    yield return new WaitForSecondsRealtime(1.2f);
                    slotOk = host.ActiveSession != null && host.ActiveSession.Kind == GameKind.Slot;
                    yield return Capture("08c_minigame_slot.png");
                    for (int i = 0; i < 5 && host.ActiveSession != null
                        && host.ActiveSession.State != MiniGameSessionState.Resolved; i++)
                    {
                        Button action = FindFirstActionButton(host.transform, null);
                        if (action == null) break;
                        if (!SafeInvoke(action, "slot action " + ButtonLabel(action))) break;
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    slotOk = slotOk && host.ActiveSession != null;
                }
            }
            // r14 diag: $10 bahisle yeniden acip kazanc cizgisi yakala (08c win kaniti).
            if (_diagMode && host != null && host.IsOpen)
            {
                yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                yield return new WaitForSecondsRealtime(0.4f);
                OpenHostViaHud(host);
                yield return new WaitForSecondsRealtime(0.6f);
            }
            if (_diagMode && host != null && host.IsOpen)
            {
                yield return SelectHostKindCo(host, "KindSlotButton", GameKind.Slot);
                if (_kindSelected)
                {
                    SetInputIn(host.transform, "BetInput", "10");
                    ClickButtonIn(host.transform, "StartButton");
                    yield return new WaitForSecondsRealtime(1f);
                    bool slotWon = false;
                    int slotSpins = 0;
                    for (int i = 0; i < 80 && !slotWon; i++)
                    {
                        var slotSession = host.ActiveSession as SlotSession;
                        if (slotSession != null && MiniGameVisualPlanner.SlotIsWinningLine(slotSession.ReelSymbolIds))
                        {
                            slotWon = true;
                            break;
                        }
                        Transform arSlot = UiLookup.FindChild(host.transform, "ActionsRoot");
                        Button spinBtn2 = FindButtonContaining(arSlot, "SPIN") ?? FindFirstActionButton(host.transform, null);
                        if (spinBtn2 == null) break;
                        if (!SafeInvoke(spinBtn2, "slot win spin " + ButtonLabel(spinBtn2))) break;
                        slotSpins++;
                        yield return new WaitForSecondsRealtime(0.7f);
                    }
                    FileLog("DIAG slot win hunt spins=" + slotSpins + " won=" + slotWon);
                    yield return Capture("08c_minigame_slot_win.png");
                }
            }
            bool slotGated = false;
            if (host != null)
            {
                Button sb = UiLookup.FindComponent<Button>(host.transform, "KindSlotButton");
                slotGated = sb != null && !sb.interactable;
                FileLog("slot seat gate: buttonInteractable=" + (sb != null && sb.interactable) + " gated=" + slotGated);
            }
            Step("venue minigame Slot opened", hostReopenedSlot && ((slotSelected && slotOk) || slotGated),
                "hostOpen=" + hostReopenedSlot + " selected=" + slotSelected
                + " session=" + (host != null && host.ActiveSession != null)
                + " kind=" + (host != null && host.ActiveSession != null ? host.ActiveSession.Kind.ToString() : "-")
                + " seatGated=" + slotGated);
            if (host != null)
            {
                yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // --- 6d. Mini oyun: blackjack (r5 gorsel kartlar) ---
            bool blackjackOk = false;
            bool hostReopenedBj = false;
            bool blackjackSelected = false;
            if (host != null)
            {
                hostReopenedBj = OpenHostViaHud(host);
                yield return new WaitForSecondsRealtime(0.6f);
                if (host.IsOpen) hostReopenedBj = true;
                if (host.IsOpen)
                {
                    yield return SelectHostKindCo(host, "KindBlackjackButton", GameKind.Blackjack);
                    blackjackSelected = _kindSelected;
                }
                if (host.IsOpen && blackjackSelected)
                {
                    SetInputIn(host.transform, "BetInput", "25");
                    ClickButtonIn(host.transform, "StartButton");
                    yield return new WaitForSecondsRealtime(1.2f);
                    blackjackOk = host.ActiveSession != null && host.ActiveSession.Kind == GameKind.Blackjack;
                    yield return Capture("14_minigame_blackjack.png");
                    for (int i = 0; i < 6 && host.ActiveSession != null
                        && host.ActiveSession.State != MiniGameSessionState.Resolved; i++)
                    {
                        Button action = FindFirstActionButton(host.transform, null);
                        if (action == null) break;
                        if (!SafeInvoke(action, "blackjack action " + ButtonLabel(action))) break;
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    blackjackOk = blackjackOk && host.ActiveSession != null;
                }
            }
            // r10 diag: 10'luk kart goruntulenene kadar yeni turlar ac (14b kaniti).
            if (_diagMode && blackjackSelected && host != null && host.ActiveSession as BlackjackSession == null)
            {
                if (!host.IsOpen) OpenHostViaHud(host);
                yield return new WaitForSecondsRealtime(0.6f);
                if (host.IsOpen)
                {
                    yield return SelectHostKindCo(host, "KindBlackjackButton", GameKind.Blackjack);
                    if (host.SelectedKind == GameKind.Blackjack)
                    {
                        SetInputIn(host.transform, "BetInput", "25");
                        ClickButtonIn(host.transform, "StartButton");
                    }
                    yield return new WaitForSecondsRealtime(1.2f);
                    FileLog("DIAG bj hunt session hazir=" + (host.ActiveSession as BlackjackSession != null));
                }
            }
            if (_diagMode && host != null && host.IsOpen && blackjackSelected)
            {
                bool foundTen = false;
                for (int attempt = 0; attempt < 12 && !foundTen; attempt++)
                {
                    var bj = host.ActiveSession as BlackjackSession;
                    if (bj == null) break;
                    bool ten = bj.PlayerHand != null && HasTenValue(bj.PlayerHand);
                    if (!ten && bj.IsDealerHoleHidden && bj.DealerUpCard.Rank >= 10) ten = true;
                    if (!ten && !bj.IsDealerHoleHidden && bj.DealerHand != null && HasTenValue(bj.DealerHand)) ten = true;
                    FileLog("DIAG bj10 attempt=" + attempt + " ten=" + ten);
                    if (ten && attempt > 0) { yield return Capture("14b_blackjack_ten.png"); foundTen = true; break; }
                    Transform arBj = UiLookup.FindChild(host.transform, "ActionsRoot");
                    Button standBtn = FindButtonContaining(arBj, "stand") ?? FindFirstActionButton(host.transform, null);
                    if (standBtn != null) SafeInvoke(standBtn, "blackjack stand (10 ara)");
                    yield return new WaitForSecondsRealtime(0.6f);
                    Button againBtn = FindButtonContaining(host.transform, "PLAY AGAIN") ?? FindButtonContaining(host.transform, "Start");
                    if (againBtn != null && againBtn.interactable)
                    {
                        SafeInvoke(againBtn, "blackjack new round (10 ara)");
                    }
                    else
                    {
                        yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                        yield return new WaitForSecondsRealtime(0.4f);
                        OpenHostViaHud(host);
                        yield return new WaitForSecondsRealtime(0.6f);
                        if (host.IsOpen)
                        {
                            yield return SelectHostKindCo(host, "KindBlackjackButton", GameKind.Blackjack);
                            if (host.SelectedKind == GameKind.Blackjack)
                            {
                                SetInputIn(host.transform, "BetInput", "25");
                                ClickButtonIn(host.transform, "StartButton");
                            }
                        }
                    }
                    yield return new WaitForSecondsRealtime(0.9f);
                }
                if (!foundTen) FileLog("DIAG bj10: 10'luk kart bulunamadi, 14b cekilemedi");
            }
            // r11 diag: gorunur As/yuzlu (A/J/Q/K) kartli yeni tur yakala (14c kaniti).
            if (_diagMode && blackjackSelected && host != null && host.IsOpen)
            {
                bool foundFace = false;
                for (int attempt = 0; attempt < 12 && !foundFace; attempt++)
                {
                    var bj2 = host.ActiveSession as BlackjackSession;
                    if (bj2 == null) break;
                    bool face = HasFaceOrAce(bj2.PlayerHand);
                    if (!face && bj2.IsDealerHoleHidden && (bj2.DealerUpCard.Rank == 1 || bj2.DealerUpCard.Rank >= 11)) face = true;
                    if (!face && !bj2.IsDealerHoleHidden && bj2.DealerHand != null && HasFaceOrAce(bj2.DealerHand)) face = true;
                    FileLog("DIAG bjFace attempt=" + attempt + " face=" + face);
                    if (face && attempt > 0) { yield return Capture("14c_blackjack_faces.png"); foundFace = true; break; }
                    Transform arBj2 = UiLookup.FindChild(host.transform, "ActionsRoot");
                    Button standBtn2 = FindButtonContaining(arBj2, "stand") ?? FindFirstActionButton(host.transform, null);
                    if (standBtn2 != null) SafeInvoke(standBtn2, "blackjack stand (yuz ara)");
                    yield return new WaitForSecondsRealtime(0.6f);
                    Button againBtn2 = FindButtonContaining(host.transform, "PLAY AGAIN") ?? FindButtonContaining(host.transform, "Start");
                    if (againBtn2 != null && againBtn2.interactable)
                    {
                        SafeInvoke(againBtn2, "blackjack new round (yuz ara)");
                    }
                    else
                    {
                        yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                        yield return new WaitForSecondsRealtime(0.4f);
                        OpenHostViaHud(host);
                        yield return new WaitForSecondsRealtime(0.6f);
                        if (host.IsOpen)
                        {
                            yield return SelectHostKindCo(host, "KindBlackjackButton", GameKind.Blackjack);
                            if (host.SelectedKind == GameKind.Blackjack)
                            {
                                SetInputIn(host.transform, "BetInput", "25");
                                ClickButtonIn(host.transform, "StartButton");
                            }
                        }
                    }
                    yield return new WaitForSecondsRealtime(0.9f);
                }
                if (!foundFace) FileLog("DIAG bjFace: As/yuzlu kart bulunamadi, 14c cekilemedi");
            }
            bool blackjackGated = false;
            if (host != null)
            {
                Button bb = UiLookup.FindComponent<Button>(host.transform, "KindBlackjackButton");
                blackjackGated = bb != null && !bb.interactable;
                FileLog("blackjack seat gate: buttonInteractable=" + (bb != null && bb.interactable) + " gated=" + blackjackGated);
            }
            Step("venue minigame Blackjack opened", hostReopenedBj && ((blackjackSelected && blackjackOk) || blackjackGated),
                "hostOpen=" + hostReopenedBj + " selected=" + blackjackSelected
                + " session=" + (host != null && host.ActiveSession != null)
                + " kind=" + (host != null && host.ActiveSession != null ? host.ActiveSession.Kind.ToString() : "-")
                + " seatGated=" + blackjackGated);
            if (host != null)
            {
                yield return ClosePanelWithFallbackCo(host.transform, "CloseButton", "MiniGamePlayerHost", delegate { return host != null && host.IsOpen; }, delegate { if (host != null) host.Close(); });
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // --- 7. Gece raporu ---
            // r9 diag: kalabalik karesi gece sonunda (masalarda oturan kalabalik + dusuk sayaç).
            if (_diagMode) { yield return Capture("10_venue_night_crowd.png"); LogHostState("gece-10-gec"); }
            bool reportShown = false;
            float waited = 0f;
            bool queueLoggedVenue = false;
            while (waited < 90f)
            {
                if (ReportVisible()) { reportShown = true; break; }
                if (_diagMode && !queueLoggedVenue)
                {
                    var dcq2 = FindInScene<DecisionEventCard>();
                    if (dcq2 != null && dcq2.gameObject.activeInHierarchy)
                    {
                        queueLoggedVenue = true;
                        FileLog("DIAG queue[venue1]: karar acik, rapor kuyrukta bekleniyor");
                    }
                }
                // Karar karti acilirsa ilk secenegi gercek dugmeyle uygula.
                yield return HandleDecisionCardCo();
                yield return DismissNarrative("report-wait");
                yield return new WaitForSecondsRealtime(0.5f);
                waited += 0.5f;
            }
            Step("venue night report shown", reportShown, "waited=" + waited + "s");
            if (!reportShown)
            {
                // QA18 D2: uydurma/kestirme rapor kaldirildi; gece gercekten
                // acilmazsa FAIL kalir ve 12_report sahte veriyle uretilmez.
                FileLog("BUGCTX gece raporu organik gosterilmedi; kestirme rapor uretilmedi");
            }
            if (reportShown)
            {
                var rp = FindInScene<NightReportPanel>();
                Step("report body present", rp != null && !string.IsNullOrEmpty(rp.LastBodyText),
                    rp != null ? FirstLine(rp.LastBodyText) : "no panel");
                int cashAfterVenueNight = CashOf(session1);
                FileLog("ECONOMY venue night1 result: startCash=" + cashBeforeVenueNight
                    + " afterCash=" + cashAfterVenueNight
                    + " net=" + (cashAfterVenueNight - cashBeforeVenueNight)
                    + " bodyFirstLine=" + (rp != null ? FirstLine(rp.LastBodyText) : "?"));
                FileLog("VENUE REPORT BODY: " + (rp != null && rp.LastBodyText != null
                    ? rp.LastBodyText.Replace("\n", " / ") : "?"));
                FileLog("VENUE CASHCHECK " + DebtSummary(session1));
                Step("venue night1 net cash delta logged", true,
                    "net=" + (cashAfterVenueNight - cashBeforeVenueNight));
                // r10 diag: karar karti raporun ustune bindiyse once temizle (modal katmani kaniti ayrica gunluklenir).
                if (_diagMode) yield return ClearDecisionOverReportCo();
                yield return null;
                var rpCheck = FindInScene<NightReportPanel>();
                FileLog("DIAG 12 oncesi rapor aktif=" + (rpCheck != null && rpCheck.gameObject.activeInHierarchy) + " visible=" + (rpCheck != null && rpCheck.IsVisible));
                yield return WaitForReportCountUpCo();
                yield return Capture("12_report.png");
                ClickButtonIn(rp != null ? rp.transform : null, "ContinueButton");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue"
                    && GameSession.Instance != null && GameSession.Instance.State != null
                    && GameSession.Instance.State.CurrentPhase == NightPhase.Plan, 25f, "next night plan phase");
                FileLog("second night reached: nightNumber="
                    + (GameSession.Instance != null && GameSession.Instance.State != null
                        ? GameSession.Instance.State.NightNumber.ToString() : "?")
                    + " cash=" + CashOf(GameSession.Instance));
            }

            // r11 diag: ikinci mekan gecesi - karar kuyrugu (10b) + zarar raporu (12b/12c).
            if (_diagMode)
            {
                FileLog("DIAG loss-night top-up: " + CashTopUpTo(30000, "loss-night"));
                int cashBeforeLoss = CashOf(GameSession.Instance);
                yield return PrepareVenueNightCo("tier1-loss-night");
                ClickOpenNightButton("tier1-loss-night");
                yield return new WaitForSecondsRealtime(1.2f);
                var ncLoss = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
                if (ncLoss != null && !ncLoss.IsNightOpen)
                {
                    float lossOpenWait = 0f;
                    while (lossOpenWait < 2f && !ncLoss.IsNightOpen)
                    {
                        yield return new WaitForSecondsRealtime(0.25f);
                        lossOpenWait += 0.25f;
                    }
                }
                FileLog("loss-night open: nightOpened=" + (ncLoss != null && ncLoss.IsNightOpen)
                    + " phase=" + (ncLoss != null && ncLoss.Flow != null && ncLoss.Flow.State != null
                        ? ncLoss.Flow.State.CurrentPhase.ToString() : "?"));
                yield return DismissNarrative("loss-night-open");
                ClickButtonNamed("Speed3Button");
                yield return new WaitForSecondsRealtime(0.8f);
                yield return ForceDecisionCardCo("10b_night_decision_queue.png", 1);
                GameSession sl = GameSession.Instance;
                if (sl != null && sl.State != null && sl.ResourceEffects != null)
                {
                    sl.ResourceEffects.ApplyDelta(sl.State, ResourceKind.Cash, -40000);
                    FileLog("DIAG loss-night debug gider: cash=" + CashOf(sl));
                }
                float waitedLoss = 0f;
                bool lossShown = false;
                while (waitedLoss < 90f)
                {
                    if (ReportVisible()) { lossShown = true; break; }
                    yield return HandleDecisionCardCo();
                    yield return DismissNarrative("loss-report-wait");
                    yield return new WaitForSecondsRealtime(0.5f);
                    waitedLoss += 0.5f;
                }
                FileLog("DIAG loss-night reportShown=" + lossShown + " waited=" + waitedLoss
                    + " cashBefore=" + cashBeforeLoss + " cashNow=" + CashOf(GameSession.Instance));
                if (lossShown)
                {
                    yield return WaitForReportCountUpCo();
                    yield return Capture("12c_after_decision.png");
                    yield return new WaitForSecondsRealtime(3f);
                    yield return WaitForReportCountUpCo();
                    yield return Capture("12b_report_loss.png");
                    var rpLoss = FindInScene<NightReportPanel>();
                    FileLog("DIAG loss report body: " + (rpLoss != null && rpLoss.LastBodyText != null ? rpLoss.LastBodyText.Replace("\n", " / ") : "?"));
                    ClickButtonIn(rpLoss != null ? rpLoss.transform : null, "ContinueButton");
                    yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue"
                        && GameSession.Instance != null && GameSession.Instance.State != null
                        && GameSession.Instance.State.CurrentPhase == NightPhase.Plan, 25f, "loss-night next plan");
                }
            }

            // --- 7b. r5 (H-14): Plan fazindan City Map / Relocate dugmesi ---
            {
                yield return new WaitForSecondsRealtime(0.8f);
                // r6 (W3): manuel slota kaydet. UI'da manuel kayit dugmesi
                // bulunmadigi icin gercek GameSession.SaveToSlot API'si kullanilir
                // (gunluklu; slot yukleme asagida panelden gercek dugmeyle yapilir).
                {
                    GameSession sSave = GameSession.Instance;
                    bool savedOk = sSave != null && sSave.SaveToSlot(1);
                    FileLog("manual slot save (API): SaveToSlot(1)=" + savedOk + " saves=" + string.Join(", ", ListSaveFiles()));
                    Step("manual slot save via API", savedOk, "slot1");
                }
                // r7: tier2 + tier3 debug tasinma/geceleri (kalabalik hedefleri 20/25).
                FileLog("tierflow top-up t2: " + CashTopUpTo(30000, "tier2"));
                yield return new WaitForSecondsRealtime(0.4f);
                yield return RelocateCo("Depot", "24_relocate_confirm_t2.png", "tier2");
                yield return RunTierNightCo("tier2", "25_tier2_night.png");
                FileLog("tierflow top-up t3: " + CashTopUpTo(90000, "tier3"));
                yield return new WaitForSecondsRealtime(0.4f);
                yield return RelocateCo("Basement", null, "tier3");
                yield return RunTierNightCo("tier3", "26_tier3_night.png");

                // FIX-28: Tier 3 en ust basamaktir; GoalProgress.CanOpenCityMapFromVenue
                // taşınma haritasını bilinçli olarak kapatır ("Tier 3 is the top...").
                // CityMapButton'ın gerçek geçişi tier1->2 ve tier2->3 RelocateCo
                // adımlarında doğrulanır; burada tier3'te beklenen ret kapısı doğrulanır.
                GameSession mapSession = GameSession.Instance;
                int currentTier = 0;
                if (mapSession != null && mapSession.GetActiveVenue() != null)
                    currentTier = (int)mapSession.GetActiveVenue().Tier;
                bool atTopTier = currentTier >= (int)VenueTier.Tier3;
                bool mapClicked = ClickButtonNamed("CityMapButton");
                yield return new WaitForSecondsRealtime(0.6f);
                bool cityMapReached = SceneManager.GetActiveScene().name == "CityMap";
                bool topTierRefused = false;
                string topTierReason = "";
                if (atTopTier && !cityMapReached)
                {
                    topTierRefused = !GoalProgress.CanOpenCityMapFromVenue(
                        mapSession != null ? mapSession.State : null, out topTierReason);
                }
                FileLog("venue CityMapButton clicked=" + mapClicked + " tier=" + currentTier
                    + " cityMapReached=" + cityMapReached + " topTierGate=" + topTierRefused
                    + " reason='" + topTierReason + "'");
                Step("venue CityMap/Relocate button",
                    mapClicked && (cityMapReached || (atTopTier && topTierRefused)),
                    cityMapReached ? "scene=CityMap"
                        : (atTopTier && topTierRefused
                            ? "tier3 top gate (relocation intentionally closed): " + topTierReason
                            : "timeout/blocked scene=" + SceneManager.GetActiveScene().name));
                if (cityMapReached || _diagMode)
                {
                    // r12 diag: hafta sonrasi siralama (18b canli degerler kaniti).
                    if (SceneManager.GetActiveScene().name != "CityMap")
                    {
                        FileLog("DIAG 18b: tier3 top gate sonrasi siralama karesi icin kestirme gecis");
                        SceneFlow.LoadCityMap();
                        yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 15f, "citymap (18b)");
                        yield return new WaitForSecondsRealtime(0.8f);
                    }
                    if (_diagMode)
                    {
                        bool rank2 = ClickButtonNamed("RankingsButton");
                        yield return new WaitForSecondsRealtime(0.8f);
                        var ranking2 = FindInScene<RankingPanel>();
                        FileLog("DIAG 18b ranking clicked=" + rank2 + " open=" + (ranking2 != null && ranking2.gameObject.activeInHierarchy));
                        yield return Capture("18b_ranking_after_week.png");
                        if (ranking2 != null)
                            yield return ClosePanelWithFallbackCo(ranking2.transform, "CloseButton", "RankingPanel",
                                delegate { return ranking2 != null && ranking2.gameObject.activeInHierarchy; },
                                null);
                        yield return new WaitForSecondsRealtime(0.4f);
                    }
                    if (!_diagMode && cityMapReached) yield return Capture("08b_citymap_relocate.png");
                    // Haritadan geri: LeaveButton ("Back") mekana doner (yoksa kestirme gunluklenir).
                    bool backClicked = ClickButtonNamed("LeaveButton");
                    FileLog("citymap LeaveButton clicked=" + backClicked);
                    if (backClicked)
                    {
                        yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue", 15f, "venue via citymap back");
                    }
                    else
                    {
                        FileLog("BUGCTX citymap BackButton yok; SceneFlow.LoadVenue kestirmesi");
                        SceneFlow.LoadVenue();
                        yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue", 15f, "venue via citymap back (shortcut)");
                    }
                }
            }

            // --- 8. Autosave + Continue ---
            List<string> saveFiles = ListSaveFiles();
            Step("autosave file exists", saveFiles.Count > 0, string.Join(", ", saveFiles));
            if (saveFiles.Count == 0)
            {
                // Shortcut: autosave'i dogrudan yaz (Continue akisini test edebilmek icin).
                FileLog("BUGCTX autosave yok; GameSession.SaveNightEnd kestirmesi");
                GameSession session2 = GameSession.Instance;
                if (session2 != null) session2.SaveNightEnd();
                yield return new WaitForSecondsRealtime(0.5f);
                saveFiles = ListSaveFiles();
                FileLog("BUGCTX save files after shortcut: " + string.Join(", ", saveFiles) + " persistent=" + Application.persistentDataPath);
            }

            SceneFlow.LoadMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu", 20f, "back to main menu");
            yield return new WaitForSecondsRealtime(1f);
            if (_diagMode) { HoverObjectNamed("ContinueButton"); yield return new WaitForSecondsRealtime(0.5f); }
            yield return Capture("09_continue.png");
            yield return DismissNarrative("main-menu-return");
            var menu = FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            Button continueButton = FindButtonNamed("ContinueButton");
            bool continueOk = menu != null && menu.HasSave && continueButton != null && continueButton.interactable;
            Step("main menu Continue available", continueOk,
                continueButton != null ? "interactable=" + continueButton.interactable : "button missing");
            // r6 (W3): once Load dugmesiyle slot panelinden yukle.
            bool loadedViaSlots = false;
            {
                bool loadClicked = ClickButtonNamed("LoadButton");
                yield return new WaitForSecondsRealtime(0.8f);
                var slotsPanel = FindInScene<SaveSlotsPanel>();
                bool slotsOpen = slotsPanel != null && slotsPanel.IsOpen;
                FileLog("slots panel: LoadButton clicked=" + loadClicked + " found=" + (slotsPanel != null) + " isOpen=" + slotsOpen);
                if (slotsOpen)
                {
                    yield return Capture("23_save_slots.png");
                    Transform cardsRoot = UiLookup.FindChild(slotsPanel.transform, "CardsRoot");
                    Button firstLoad = null;
                    if (cardsRoot != null)
                    {
                        foreach (Button b in cardsRoot.GetComponentsInChildren<Button>(true))
                        {
                            FileLog("slot card button: name=" + b.name + " label='" + ButtonLabel(b) + "' interactable=" + b.interactable + " active=" + b.gameObject.activeInHierarchy);
                            if (firstLoad == null && b.name == "LoadButton" && b.interactable && b.gameObject.activeInHierarchy)
                                firstLoad = b;
                        }
                    }
                    if (firstLoad != null)
                    {
                        RealClickButton(firstLoad, "slot card LoadButton");
                        yield return WaitFor(() => SceneManager.GetActiveScene().name != "MainMenu", 20f, "slot load loads game scene");
                        loadedViaSlots = SceneManager.GetActiveScene().name != "MainMenu";
                        Step("slot panel load", loadedViaSlots, "scene=" + SceneManager.GetActiveScene().name);
                    }
                    else
                    {
                        FileLog("BUGCTX slots panelde interactable LoadButton yok; Continue'a dusuluyor");
                    }
                }
            }
            if (!loadedViaSlots)
            {
                if (continueOk) RealClickButton(continueButton, "main menu ContinueButton");
                yield return WaitFor(() => SceneManager.GetActiveScene().name != "MainMenu", 20f, "continue loads game scene");
                Step("continue loaded scene", SceneManager.GetActiveScene().name != "MainMenu",
                    "scene=" + SceneManager.GetActiveScene().name);
            }

            // --- Özet --- (REALCLICK_FAIL/FORCED_CLOSE_FAIL/ESC_CLOSE FAIL dahil)
            EmitReady(_results.Flush());
            string summary = FormatSummary(_passes, _failures, _realClickSkips, _driverOrderWarnings);
            string ozet = "===== OZET: " + _results.Count + " satir, PASS=" + _passes + " FAIL=" + _failures
                + " REALCLICK_SKIP=" + _realClickSkips + " DRIVER_ORDER=" + _driverOrderWarnings + " =====";
            UnityEngine.Debug.Log("[AutoPlaySmoke] " + ozet);
            FileLog(ozet);
            UnityEngine.Debug.Log("[AutoPlaySmoke] " + summary);
            FileLog(summary);
            for (int i = 0; i < _results.Count; i++) UnityEngine.Debug.Log("[AutoPlaySmoke] " + _results.Lines[i]);
            yield return new WaitForSecondsRealtime(1f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            FileLog("run complete, Application.Quit");
            Application.Quit();
#endif
        }

        private IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds, string stepName)
        {
            float waited = 0f;
            while (waited < timeoutSeconds)
            {
                bool ok = false;
                try { ok = condition(); } catch (Exception ex) { UnityEngine.Debug.LogError("[AutoPlaySmoke] wait err " + stepName + ": " + ex.Message); }
                if (ok) break;
                yield return new WaitForSecondsRealtime(0.25f);
                waited += 0.25f;
                if (Mathf.RoundToInt(waited * 4f) % 20 == 0)
                {
                    FileLog("wait " + stepName + " waited=" + waited + " scene=" + SceneManager.GetActiveScene().name);
                }
            }
            bool passed = false;
            try { passed = condition(); } catch { passed = false; }
            Step(stepName, passed, passed ? "" : "timeout " + timeoutSeconds + "s");
        }

        // Ekran goruntusu: Canvas'i gecici ScreenSpaceCamera'ya alip ana
        // kamerayi 1920x1080 RenderTexture'a cizdiririz (UI dahil, tam
        // cozunurluk; Game view boyutu editor penceresine bagli degil).
        private IEnumerator Capture(string fileName)
        {
            Directory.CreateDirectory(ScreenshotDir);
            string path = Path.Combine(ScreenshotDir, fileName);
            // r5: NecmiTutorialCanvas gibi ikinci bir overlay canvas var;
            // FindAnyObjectByType rasgele birini secip ana UI'i RenderTexture'a
            // alamiyordu (siyah/eksik kareler). Tum canvas'lari kamera moduna al.
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            Camera cam = Camera.main;
            if (canvases == null || canvases.Length == 0 || cam == null)
            {
                FileLog("capture skip (canvas/camera yok): " + fileName);
                yield break;
            }
            var prevModes = new RenderMode[canvases.Length];
            var prevCams = new Camera[canvases.Length];
            var prevPlanes = new float[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                prevModes[i] = canvases[i].renderMode;
                prevCams[i] = canvases[i].worldCamera;
                prevPlanes[i] = canvases[i].planeDistance;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = cam;
                canvases[i].planeDistance = 1f;
            }

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            cam.targetTexture = prevTarget;
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
                canvases[i].worldCamera = prevCams[i];
                canvases[i].planeDistance = prevPlanes[i];
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            rt.Release();
            Destroy(rt);
            Step("screenshot " + fileName, File.Exists(path), path);
            LogCaptureMeta(fileName);
        }

        /// <summary>
        /// QA18 fix T1 (REV-10): rapor paneli acikken HUD/oyun durumu bir sonraki
        /// geceye donmus olur (NightFlow rapor sonrasi State.NightNumber++).
        /// CAPTUREMETA oynanan rapor gecesini yazmali; aksi halde +1 kaymasi olur.
        /// </summary>
        public static int CaptureNightNumber(int stateNight, bool reportVisible, int reportNight)
        {
            if (reportVisible && reportNight > 0) return reportNight;
            return stateNight;
        }

        // r14: her kareden hemen sonra kanit metadatasini loga yaz (kare <-> log birebir).
        private void LogCaptureMeta(string fileName)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.Append("CAPTUREMETA file=").Append(fileName);
                sb.Append(" scene=").Append(SceneManager.GetActiveScene().name);
                GameSession gs = GameSession.Instance;
                var rp = FindInScene<NightReportPanel>();
                bool reportVisible = rp != null && rp.IsVisible;
                int reportNight = rp != null ? rp.LastReportNight : 0;
                if (gs != null && gs.State != null)
                {
                    sb.Append(" night=").Append(CaptureNightNumber(gs.State.NightNumber, reportVisible, reportNight))
                        .Append(" phase=").Append(gs.State.CurrentPhase)
                        .Append(" mode=").Append(gs.State.CurrentMode)
                        .Append(" cash=").Append(CashOf(gs));
                }
                if (reportVisible)
                {
                    sb.Append(" REPORT first='").Append(FirstLine(rp.LastBodyText ?? ""))
                        .Append("' totalCashText='").Append(TextOfObjectNamed("TotalCashText")).Append("'");
                }
                sb.Append(" roots=[");
                Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
                foreach (var c in canvases)
                {
                    for (int i = 0; i < c.transform.childCount; i++)
                    {
                        Transform ch = c.transform.GetChild(i);
                        if (ch != null && ch.gameObject.activeInHierarchy)
                            sb.Append(ch.name).Append('@').Append(i).Append(';');
                    }
                }
                sb.Append(']');
                FileLog(sb.ToString());
            }
            catch (Exception ex)
            {
                FileLog("CAPTUREMETA err " + ex.Message);
            }
        }

        private void Step(string name, bool passed, string detail)
        {
            string suffix = string.IsNullOrEmpty(detail) ? "" : " | " + detail;
            if (passed)
            {
                _passes++;
                EmitReady(_results.Add(null, "PASS " + name + suffix));
            }
            else
            {
                _failures++;
                EmitReady(_results.Add("STEPFAIL|" + name + "|" + detail, "FAIL " + name + suffix));
            }
        }

        private void EmitReady(List<string> ready)
        {
            if (ready == null) return;
            for (int i = 0; i < ready.Count; i++)
            {
                UnityEngine.Debug.Log("[AutoPlaySmoke] " + ready[i]);
                FileLog(ready[i]);
            }
        }

        private static T FindInScene<T>() where T : UnityEngine.Object
        {
            return FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        private static bool ReportVisible()
        {
            var panel = FindInScene<NightReportPanel>();
            return panel != null && panel.IsVisible;
        }

        private static int CashOf(GameSession session)
        {
            return session != null && session.State != null && session.State.Resources != null
                ? session.State.Resources.Cash : -1;
        }

        private static string DebtSummary(GameSession session)
        {
            if (session == null || session.State == null || session.State.Debts == null) return "debts=?";
            var sb = new System.Text.StringBuilder();
            sb.Append("debts=").Append(session.State.Debts.Count);
            foreach (var d in session.State.Debts)
                sb.Append(" [").Append(d.Source).Append("/").Append(d.Status)
                  .Append(" principal=").Append(d.Principal).Append(" id=").Append(d.DebtId).Append("]");
            return sb.ToString();
        }

        private static int CountPlacements(GameSession session)
        {
            if (session == null || session.State == null) return -1;
            VenueInstanceState venue = session.GetActiveVenue();
            if (venue == null || venue.Rooms == null || venue.Rooms.Count == 0) return 0;
            return venue.Rooms[0].Placements != null ? venue.Rooms[0].Placements.Count : 0;
        }

        private static List<string> ListSaveFiles()
        {
            var names = new List<string>();
            try
            {
                foreach (string f in Directory.GetFiles(Application.persistentDataPath, "*", SearchOption.AllDirectories))
                {
                    string n = Path.GetFileName(f);
                    if (n.Contains("save") || n.Contains("Save") || n.EndsWith(".json") || n.EndsWith(".dat") || n.EndsWith(".he") || n.EndsWith(".bin"))
                        names.Add(f.Replace(Application.persistentDataPath, ""));
                }
            }
            catch (Exception ex)
            {
                names.Add("ERR " + ex.Message);
            }
            return names;
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int nl = text.IndexOf('\n');
            return nl >= 0 ? text.Substring(0, nl) : text;
        }

        private static string ButtonLabel(Button button)
        {
            if (button == null) return "";
            var tmp = button.GetComponentInChildren<TextMeshProUGUI>(true);
            return tmp != null ? tmp.text : button.name;
        }

        private static Button FindButtonNamed(string objectName)
        {
            Button best = null;
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                if (b.name != objectName) continue;
                if (b.gameObject.activeInHierarchy) return b;
                if (best == null) best = b;
            }
            return best;
        }

        private static string HierarchyPath(Transform t)
        {
            if (t == null) return "<null>";
            var parts = new List<string>();
            Transform cur = t;
            while (cur != null)
            {
                parts.Add(cur.name);
                cur = cur.parent;
            }
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }

        /// <summary>
        /// Gercek tiklama denemesi sinifi: hedef hazir ve ilk isabet hedefin kendisi/altiysa
        /// tiklama yapilir; pasif hedef REALCLICK_SKIP; acik modalarkasindaki hedef DRIVER_ORDER;
        /// diger engellenmeler/eksikler gercek FAIL'dir.
        /// </summary>
        public enum ClickClassification
        {
            Proceed,
            RealFail,
            ExpectedSkip,
            DriverOrder
        }

        // Arka plandaki hedefi ortebilen modal/kaplama kokleri (hierarchy segment adlari).
        private static readonly string[] ModalRootNames =
        {
            "MiniTableRoot", "DimImage", "PauseSettingsPanel", "SaveSlotsPanel",
            "WardrobeShopPanel", "StaffPanel", "InstantEventCard", "DecisionEventCard",
            "NewspaperPanel", "PhoneCallPanel", "CutscenePlayer", "NightReportPanel",
            "CharacterCreationPanel", "RankingPanel", "NarrativeDirectorPanel",
            "StreetMiniTable", "PlanPanel", "CityMapPanel"
        };

        /// <summary>
        /// Ayni buton+neden icin ardisik tekrarlanan sonuclari tek satirda birlestirir;
        /// satir sonuna (xN) sayaci ekler. Farkli anahtar geldiginde onceki satir kesinlesir.
        /// Saf C# (Unity API'si yok): EditMode testlerinde dogrudan kullanilir.
        /// </summary>
        public sealed class ConsecutiveResultMerger
        {
            private readonly List<string> _lines = new List<string>();
            private string _pendingKey;
            private string _pendingBase;
            private int _pendingCount;

            public IReadOnlyList<string> Lines { get { return _lines; } }
            public int Count { get { return _lines.Count; } }

            public List<string> Add(string key, string line)
            {
                if (!string.IsNullOrEmpty(key) && _pendingCount > 0
                    && string.Equals(key, _pendingKey, StringComparison.Ordinal))
                {
                    _pendingCount++;
                    _lines[_lines.Count - 1] = _pendingBase + " (x" + _pendingCount + ")";
                    return new List<string>();
                }
                var ready = new List<string>();
                string previous = FinalizePending();
                if (previous != null) ready.Add(previous);
                if (string.IsNullOrEmpty(key))
                {
                    _lines.Add(line);
                    ready.Add(line);
                    return ready;
                }
                _pendingKey = key;
                _pendingBase = line;
                _pendingCount = 1;
                _lines.Add(line);
                return ready;
            }

            public List<string> Flush()
            {
                var ready = new List<string>();
                string previous = FinalizePending();
                if (previous != null) ready.Add(previous);
                return ready;
            }

            private string FinalizePending()
            {
                if (_pendingCount == 0) return null;
                string final = _pendingCount > 1 ? _pendingBase + " (x" + _pendingCount + ")" : _pendingBase;
                _lines[_lines.Count - 1] = final;
                _pendingKey = null;
                _pendingBase = null;
                _pendingCount = 0;
                return final;
            }
        }

        public static ClickClassification ClassifyClickTarget(bool exists, bool active, bool interactable, out string reason)
        {
            if (!exists)
            {
                reason = "not_found";
                return ClickClassification.RealFail;
            }
            if (!active)
            {
                reason = "inactive";
                return ClickClassification.ExpectedSkip;
            }
            if (!interactable)
            {
                reason = "interactable_false";
                return ClickClassification.ExpectedSkip;
            }
            reason = null;
            return ClickClassification.Proceed;
        }

        public static bool IsSameOrDescendantPath(string ancestorPath, string candidatePath)
        {
            if (string.IsNullOrEmpty(ancestorPath) || string.IsNullOrEmpty(candidatePath)) return false;
            return string.Equals(candidatePath, ancestorPath, StringComparison.Ordinal)
                || candidatePath.StartsWith(ancestorPath + "/", StringComparison.Ordinal);
        }

        public static string ModalRootOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                for (int j = 0; j < ModalRootNames.Length; j++)
                {
                    if (string.Equals(segments[i], ModalRootNames[j], StringComparison.Ordinal))
                        return ModalRootNames[j];
                }
            }
            return null;
        }

        public static bool IsModalBlocking(string targetPath, string blockerPath)
        {
            string blockerModal = ModalRootOf(blockerPath);
            if (blockerModal == null) return false;
            string targetModal = ModalRootOf(targetPath);
            return !string.Equals(blockerModal, targetModal, StringComparison.Ordinal);
        }

        public static ClickClassification ClassifyRaycastHit(bool hasHit, bool hitIsTarget,
            string targetPath, string hitPath, out string reason)
        {
            if (!hasHit)
            {
                reason = "raycast_none";
                return ClickClassification.RealFail;
            }
            if (hitIsTarget || IsSameOrDescendantPath(targetPath, hitPath))
            {
                reason = null;
                return ClickClassification.Proceed;
            }
            if (IsModalBlocking(targetPath, hitPath))
            {
                reason = "modal_open";
                return ClickClassification.DriverOrder;
            }
            reason = "blocked";
            return ClickClassification.RealFail;
        }

        public static string FormatRealClickFailLine(string path, string blocker, string reason)
        {
            return "REALCLICK_FAIL " + path + " blocked_by=" + blocker
                + (string.IsNullOrEmpty(reason) ? "" : " reason=" + reason);
        }

        public static string FormatRealClickSkipLine(string path, string reason)
        {
            return "REALCLICK_SKIP " + path + " reason=" + reason;
        }

        public static string FormatDriverOrderLine(string targetPath, string blockerPath)
        {
            return "DRIVER_ORDER " + targetPath + " blocked_by=" + blockerPath;
        }

        public static string FormatSummary(int pass, int fail, int realClickSkip, int driverOrder)
        {
            return "SUMMARY PASS=" + pass + " FAIL=" + fail
                + " REALCLICK_SKIP=" + realClickSkip + " DRIVER_ORDER=" + driverOrder;
        }

        private static void RecordClickRealFail(string path, string blocker, string reason)
        {
            string body = FormatRealClickFailLine(path, blocker, reason);
            string line = "FAIL " + body;
            if (_active != null)
            {
                _active._failures++;
                string key = "REALFAIL|" + path + "|" + blocker + "|" + reason;
                _active.EmitReady(_active._results.Add(key, line));
            }
            else
            {
                FileLog(line);
                UnityEngine.Debug.Log("[AutoPlaySmoke] " + line);
            }
        }

        private static void RecordClickSkip(string path, string reason)
        {
            string line = FormatRealClickSkipLine(path, reason);
            if (_active != null)
            {
                _active._realClickSkips++;
                string key = "REALCLICK_SKIP|" + path + "|" + reason;
                _active.EmitReady(_active._results.Add(key, line));
            }
            else
            {
                FileLog(line);
                UnityEngine.Debug.Log("[AutoPlaySmoke] " + line);
            }
        }

        private static void RecordDriverOrder(string targetPath, string blockerPath)
        {
            string line = FormatDriverOrderLine(targetPath, blockerPath);
            if (_active != null)
            {
                _active._driverOrderWarnings++;
                string key = "DRIVER_ORDER|" + targetPath + "|" + blockerPath;
                _active.EmitReady(_active._results.Add(key, line));
            }
            else
            {
                FileLog(line);
                UnityEngine.Debug.Log("[AutoPlaySmoke] " + line);
            }
        }

        /// <summary>
        /// Gercek oyuncu tiklamasi: buton merkezinin ekran noktasinda EventSystem
        /// RaycastAll ile ilk isabeti bulur. Hedef aktif+interactable degilse
        /// REALCLICK_SKIP reason=... (bilgi) yazilir ve tiklama yapilmaz. Ilk isabet
        /// hedefin kendisi/altiysa ve hedef interactable ise pointerEnter, pointerDown,
        /// pointerUp, pointerClick sirasiyle ExecuteEvents gonderilir. Baska bir obje
        /// engelliyorsa: engelleyici acik bir modal katmaniysa DRIVER_ORDER uyarisi,
        /// degilse REALCLICK_FAIL ... blocked_by=... reason=blocked FAIL sayilir.
        /// </summary>
        private static bool RealClickButton(Button button, string context)
        {
            if (button == null)
            {
                RecordClickRealFail(string.IsNullOrEmpty(context) ? "<button>" : context, "<null>", "not_found");
                return false;
            }
            string path = HierarchyPath(button.transform);
            string reason;
            ClickClassification state = ClassifyClickTarget(true,
                button.gameObject.activeInHierarchy, button.interactable, out reason);
            if (state == ClickClassification.ExpectedSkip)
            {
                RecordClickSkip(path, reason);
                return false;
            }
            if (state != ClickClassification.Proceed)
            {
                RecordClickRealFail(path, "<state>", reason);
                return false;
            }
            RectTransform rt = button.transform as RectTransform;
            if (rt == null)
            {
                RecordClickRealFail(path, "<no_rect_transform>", "no_rect_transform");
                return false;
            }
            Canvas.ForceUpdateCanvases();
            if (rt.rect.width <= 0f || rt.rect.height <= 0f)
            {
                RecordClickRealFail(path, "<zero_size_rect>", rt.rect.width.ToString("0") + "x" + rt.rect.height.ToString("0"));
                return false;
            }
            EventSystem es = EventSystem.current;
            if (es == null)
            {
                RecordClickRealFail(path, "<no_event_system>", "no_event_system");
                return false;
            }
            Vector3 worldCenter = rt.TransformPoint(rt.rect.center);
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, worldCenter);
            var ped = new PointerEventData(es);
            ped.position = screenPoint;
            ped.delta = Vector2.zero;
            ped.button = PointerEventData.InputButton.Left;
            ped.clickCount = 1;
            ped.pointerId = -1;
            ped.eligibleForClick = true;
            var hits = new List<RaycastResult>();
            es.RaycastAll(ped, hits);
            bool hasHit = hits.Count > 0 && hits[0].gameObject != null;
            GameObject hitGo = hasHit ? hits[0].gameObject : null;
            bool hitIsTarget = hitGo != null
                && (hitGo == button.gameObject || hitGo.transform.IsChildOf(button.transform));
            string hitPath = hasHit ? HierarchyPath(hitGo.transform) : "<none>";
            ClickClassification hitClass = ClassifyRaycastHit(hasHit, hitIsTarget, path, hitPath, out reason);
            if (hitClass == ClickClassification.DriverOrder)
            {
                RecordDriverOrder(path, hitPath);
                return false;
            }
            if (hitClass != ClickClassification.Proceed)
            {
                string failReason = reason;
                if (!hasHit)
                    failReason = reason + " screen=" + screenPoint.x.ToString("0") + "," + screenPoint.y.ToString("0");
                RecordClickRealFail(path, hasHit ? hitPath : "<none>", failReason);
                return false;
            }
            // Ilk isabet hedefin kendisi ya da alt parcasi ve hedef interactable: tikla.
            RaycastResult hit = hits[0];
            ped.pointerCurrentRaycast = hit;
            ped.pointerPressRaycast = hit;
            ped.pressPosition = screenPoint;
            try
            {
                ExecuteEvents.ExecuteHierarchy(hitGo, ped, ExecuteEvents.pointerEnterHandler);
                ped.rawPointerPress = hitGo;
                GameObject pressTarget = ExecuteEvents.ExecuteHierarchy(hitGo, ped, ExecuteEvents.pointerDownHandler);
                if (pressTarget == null) pressTarget = hitGo;
                ped.pointerPress = pressTarget;
                ExecuteEvents.Execute(pressTarget, ped, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(pressTarget, ped, ExecuteEvents.pointerClickHandler);
                return true;
            }
            catch (Exception ex)
            {
                FileLog("BUGCTX action invoke exception [" + (context ?? path) + "]: "
                    + ex.GetType().Name + ": " + ex.Message);
                RecordClickRealFail(path, "<exception>", ex.GetType().Name);
                return false;
            }
        }

        private static bool ClickButtonNamed(string objectName)
        {
            Button b = FindButtonNamed(objectName);
            if (b == null)
            {
                RecordClickRealFail(objectName, "<missing>", "not_found");
                return false;
            }
            return RealClickButton(b, objectName);
        }

        // Aksiyon dugmesi tiklari oyun kodunda istisna firlatirsa surucunun
        // coroutine'i olmesin (RAPORLA-VE-GEC): istisna gunluklenir, false donulur.
        private static bool SafeInvoke(Button button, string context)
        {
            return RealClickButton(button, context);
        }

        private static bool ClickButtonIn(Transform root, string objectName)
        {
            if (root == null)
            {
                RecordClickRealFail("<root=null>/" + objectName, "<root_null>", "not_found");
                return false;
            }
            Button b = UiLookup.FindComponent<Button>(root, objectName);
            if (b == null)
            {
                RecordClickRealFail(HierarchyPath(root) + "/" + objectName, "<missing>", "not_found");
                return false;
            }
            return RealClickButton(b, "in:" + objectName);
        }

        /// <summary>
        /// Panel kapatma: once gercek tiklama ile birincil (ve varsa yedek)
        /// dugmeleri dener, kapanmazsa Escape enjekte eder ve ESC_CLOSE pass|fail
        /// <panel> yazar. Hala aciksa zorla kapatmayi FORCED_CLOSE_FAIL <panel>
        /// FAIL satiriyla kayda gecirir (smoke devam edebilsin diye).
        /// </summary>
        private IEnumerator ClosePanelWithFallbackCo(Transform root, string primaryButtonName, string panelName,
            Func<bool> isOpen, Action forcedClose, params string[] altButtons)
        {
            bool open = isOpen != null && isOpen();
            if (!open) yield break;
            ClickButtonIn(root, primaryButtonName);
            yield return new WaitForSecondsRealtime(0.35f);
            open = isOpen();
            if (!open) yield break;
            if (altButtons != null)
            {
                for (int i = 0; i < altButtons.Length && open; i++)
                {
                    if (string.IsNullOrEmpty(altButtons[i])) continue;
                    Button alt = root != null ? UiLookup.FindComponent<Button>(root, altButtons[i]) : null;
                    if (alt == null) alt = FindButtonNamed(altButtons[i]);
                    if (alt == null) continue;
                    RealClickButton(alt, "alt close:" + altButtons[i]);
                    yield return new WaitForSecondsRealtime(0.35f);
                    open = isOpen();
                }
                if (!open) yield break;
            }
            yield return PressEscapeKey();
            yield return new WaitForSecondsRealtime(0.35f);
            open = isOpen();
            Step((open ? "ESC_CLOSE fail " : "ESC_CLOSE pass ") + panelName, !open, "");
            if (!open) yield break;
            if (forcedClose != null)
            {
                Step("FORCED_CLOSE_FAIL " + panelName, false, "");
                try { forcedClose(); }
                catch (Exception ex) { FileLog("FORCED_CLOSE exception " + panelName + ": " + ex.Message); }
                yield return new WaitForSecondsRealtime(0.35f);
            }
        }

        // FIX-28: V59 anlik olay kartini gercek kullanici akisiyla bitir:
        // onizleme -> eylem onayi (olay cozulur, sonuc gorunumu) -> CONTINUE (kapanir).
        // Kart acik kalirsa sonraki kareleri orter ve rapor/karar modalini bloklar.
        private IEnumerator ResolveInstantEventCardCo()
        {
            var card = FindInScene<InstantEventCard>();
            if (card == null || !card.IsShowing || !card.gameObject.activeInHierarchy)
            {
                FileLog("DIAG instant event card: acik kart yok");
                yield break;
            }
            string instanceId = card.CurrentInstanceId ?? "";
            bool preview = card.IsPreview;
            Button actionBtn = UiLookup.FindComponent<Button>(card.transform, "ActionButton");
            string actionLabel = actionBtn != null ? ButtonLabel(actionBtn) : "";
            if (actionBtn != null) SafeInvoke(actionBtn, "instant event card action (resolve)");
            yield return new WaitForSecondsRealtime(0.5f);
            bool resolvedShown = card.IsShowing && !card.IsPreview;
            FileLog("DIAG instant event card: id=" + instanceId + " action='" + actionLabel
                + "' preview=" + preview + " resolvedShown=" + resolvedShown);
            if (card.IsShowing)
            {
                actionBtn = UiLookup.FindComponent<Button>(card.transform, "ActionButton");
                if (actionBtn != null) SafeInvoke(actionBtn, "instant event card action (continue/close)");
                yield return new WaitForSecondsRealtime(0.35f);
            }
            if (card.IsShowing)
            {
                yield return ClosePanelWithFallbackCo(card.transform, "CloseButton", "InstantEventCard",
                    delegate { return card != null && card.IsShowing; },
                    delegate { if (card != null) card.Hide(); });
                yield return new WaitForSecondsRealtime(0.25f);
            }
            GameState state = GameSession.Instance != null ? GameSession.Instance.State : null;
            int activeLeft = state != null ? InstantEventBar.CountActiveInstantEvents(state) : -1;
            bool closed = !card.IsShowing && !card.gameObject.activeInHierarchy;
            Step("instant event card resolved and closed", closed,
                "id=" + instanceId + " preview=" + preview + " action='" + actionLabel
                + "' closed=" + closed + " activeLeft=" + activeLeft);
        }

        // FIX-28: host oyun sekmesini yalniz etkin dugmeyle degistirir ve
        // state.SelectedKind eslesmesini dogrular; pasif/koltuk kapali sekmede
        // eski oyunun oturumu yanlislikla baslatilmaz.
        private IEnumerator SelectHostKindCo(MiniGamePlayerHost host, string buttonName, GameKind kind)
        {
            _kindSelected = false;
            if (host == null) yield break;
            Button button = UiLookup.FindComponent<Button>(host.transform, buttonName);
            if (button == null)
            {
                FileLog("DIAG kind " + kind + " button yok: " + buttonName);
                yield break;
            }
            if (!button.interactable)
            {
                FileLog("DIAG kind " + kind + " seat gated (button pasif) hostKind=" + host.SelectedKind);
                yield break;
            }
            if (!RealClickButton(button, "host kind " + kind))
            {
                FileLog("DIAG kind " + kind + " tiklama basarisiz; secim denenmedi");
                yield break;
            }
            yield return new WaitForSecondsRealtime(0.35f);
            _kindSelected = host.IsOpen && host.SelectedKind == kind;
            FileLog("DIAG kind " + kind + " selected=" + _kindSelected + " hostKind=" + host.SelectedKind
                + " title='" + TextOfObjectNamed("TitleText") + "'");
        }

        private static void SetInputNamed(string objectName, string value)
        {
            foreach (TMP_InputField input in FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include))
            {
                if (input.name == objectName && input.gameObject.activeInHierarchy)
                {
                    input.SetTextWithoutNotify(value);
                    return;
                }
            }
        }

        private static void SetInputIn(Transform root, string path, string value)
        {
            if (root == null) return;
            TMP_InputField input = UiLookup.FindInput(root, path);
            if (input != null) input.SetTextWithoutNotify(value);
        }

        private static bool SetInputNamedWithNotify(string objectName, string value)
        {
            foreach (TMP_InputField input in FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include))
            {
                if (input.name != objectName || !input.gameObject.activeInHierarchy) continue;
                input.text = value;
                input.onValueChanged.Invoke(value);
                return true;
            }
            return false;
        }

        private static string TextOfObjectNamed(string objectName)
        {
            foreach (TextMeshProUGUI tmp in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include))
            {
                if (tmp.name == objectName && tmp.gameObject.activeInHierarchy) return tmp.text ?? "";
            }
            foreach (TextMeshProUGUI tmp in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include))
            {
                if (tmp.name == objectName) return tmp.text ?? "";
            }
            return "";
        }

        private static string DescribeButtonsNamedContaining(string text)
        {
            var sb = new System.Text.StringBuilder();
            int count = 0;
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                string lbl = ButtonLabel(b);
                if (lbl.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 && b.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (count > 0) sb.Append(" | ");
                sb.Append(b.name).Append("='").Append(lbl).Append("' active=").Append(b.gameObject.activeInHierarchy);
                count++;
                if (count >= 12) break;
            }
            return sb.ToString();
        }

        // Unity-ici hover: gercek fare yok, ExecuteEvents ile PointerEnter.
        private static void HoverObjectNamed(string objectName)
        {
            try
            {
                GameObject target = null;
                foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
                {
                    if (b.name == objectName && b.gameObject.activeInHierarchy) { target = b.gameObject; break; }
                }
                if (target == null) { FileLog("hover: obje bulunamadi " + objectName); return; }
                var data = new PointerEventData(EventSystem.current);
                ExecuteEvents.Execute<IPointerEnterHandler>(target, data, (h, ev) => h.OnPointerEnter((PointerEventData)ev));
                FileLog("hover: PointerEnter gonderildi -> " + objectName);
            }
            catch (Exception ex)
            {
                FileLog("hover exception: " + ex.Message);
            }
        }

        // r6: NarrativeDirector kuyrugundaki panelleri gorunur oldukca karele
        // ve gercek kapatma dugmesiyle kapat (gazete/telefon/ara sahne).
        private IEnumerator DismissNarrative(string context)
        {
            for (int guard = 0; guard < 6; guard++)
            {
                bool acted = false;
                var newspaper = FindInScene<NewspaperPanel>();
                if (newspaper != null && newspaper.IsOpen)
                {
                    if (!_shotNewspaper) { _shotNewspaper = true; yield return Capture("20_newspaper.png"); }
                    FileLog("narrative[" + context + "]: newspaper kapatiliyor");
                    yield return ClosePanelWithFallbackCo(newspaper.transform, "CloseButton", "NewspaperPanel",
                        delegate { return newspaper != null && newspaper.IsOpen; },
                        delegate { if (newspaper != null) newspaper.Close(); });
                    acted = true;
                }
                var phone = FindInScene<PhoneCallPanel>();
                if (phone != null && phone.IsOpen)
                {
                    if (!_shotPhone) { _shotPhone = true; yield return Capture("21_phone.png"); }
                    FileLog("narrative[" + context + "]: phone kapatiliyor");
                    yield return ClosePanelWithFallbackCo(phone.transform, "CloseButton", "PhoneCallPanel",
                        delegate { return phone != null && phone.IsOpen; },
                        delegate { if (phone != null) phone.Close(); });
                    acted = true;
                }
                var cutscene = FindInScene<CutscenePlayer>();
                if (cutscene != null && cutscene.IsPlaying)
                {
                    if (!_shotCutscene) { _shotCutscene = true; yield return Capture("22_cutscene.png"); }
                    FileLog("narrative[" + context + "]: cutscene atlaniyor");
                    yield return ClosePanelWithFallbackCo(cutscene.transform, "SkipButton", "CutscenePlayer",
                        delegate { return cutscene != null && cutscene.IsPlaying; },
                        delegate { if (cutscene != null) cutscene.Skip(); });
                    acted = true;
                }
                if (!acted) yield break;
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        // QA18 / D1: dusuk kasa Necmi telefonu (21_phone) tek yardimci; Street aktifken
        // kasa esigin altina cekilir, NarrativeDirector.EvaluateNow ile telefon acilir,
        // DismissNarrative kareyi yakalayip gercek CloseButton (GOT IT) ile kapatir.
        private IEnumerator CaptureLowCashPhoneCo(string context)
        {
            if (_shotPhone) yield break;
            if (SceneManager.GetActiveScene().name != "Street")
            {
                FileLog("DIAG low-cash phone deferred[" + context + "]: scene=" + SceneManager.GetActiveScene().name);
                yield break;
            }
            // R8-01: telefon açılmadan önce açık sokak mini masa modalı gerçek kapatma
            // düğmesiyle kapatılır; böylece telefon arkasında/üstünde masa kalmaz.
            var streetPanelPhone = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            if (streetPanelPhone != null && IsStreetTableOpen(streetPanelPhone))
            {
                bool tableClosed = false;
                yield return CloseStreetTableCo(streetPanelPhone, delegate (bool r) { tableClosed = r; });
                FileLog("DIAG low-cash phone[" + context + "]: open street table closed=" + tableClosed);
                yield return new WaitForSecondsRealtime(0.3f);
            }
            GameSession sPhone = GameSession.Instance;
            NarrativeDirector phoneDirector = FindInScene<NarrativeDirector>();
            if (sPhone == null || sPhone.State == null || phoneDirector == null)
            {
                FileLog("DIAG low-cash phone skipped[" + context + "]: session=" + (sPhone != null)
                    + " state=" + (sPhone != null && sPhone.State != null)
                    + " director=" + (phoneDirector != null));
                yield break;
            }
            int cashBeforePhone = CashOf(sPhone);
            if (cashBeforePhone >= NarrativeTriggers.NecmiLowCashThreshold)
            {
                int deltaPhone = 50 - cashBeforePhone;
                if (sPhone.ResourceEffects != null)
                {
                    sPhone.ResourceEffects.ApplyDelta(sPhone.State, ResourceKind.Cash, deltaPhone);
                }
                sPhone.RaiseStateChanged();
                FileLog("DEBUGCASH low-cash phone[" + context + "]: cash " + cashBeforePhone
                    + " -> " + CashOf(sPhone));
            }
            yield return DismissNarrative("street-before-lowcash-phone-" + context);
            phoneDirector.EvaluateNow();
            float phoneWaited = 0f;
            var phonePanel = FindInScene<PhoneCallPanel>();
            while (phoneWaited < 4f && (phonePanel == null || !phonePanel.IsOpen))
            {
                yield return new WaitForSecondsRealtime(0.25f);
                phoneWaited += 0.25f;
                phonePanel = FindInScene<PhoneCallPanel>();
            }
            bool phoneOpen = phonePanel != null && phonePanel.IsOpen;
            FileLog("DIAG low-cash phone[" + context + "]: open=" + phoneOpen
                + " waited=" + phoneWaited.ToString("0.0")
                + " cash=" + CashOf(sPhone) + " shot=" + _shotPhone);
            yield return DismissNarrative("street-lowcash-phone-" + context);
            if (!_phoneStepRecorded)
            {
                _phoneStepRecorded = true;
                Step("phone call low cash screenshot", _shotPhone,
                    "open=" + phoneOpen + " shot=" + _shotPhone + " cashBefore=" + cashBeforePhone
                    + " context=" + context);
            }
        }

        private static bool HasOpenNarrativeModal()
        {
            var newspaper = FindInScene<NewspaperPanel>();
            if (newspaper != null && newspaper.IsOpen) return true;
            var phone = FindInScene<PhoneCallPanel>();
            if (phone != null && phone.IsOpen) return true;
            var cutscene = FindInScene<CutscenePlayer>();
            return cutscene != null && cutscene.IsPlaying;
        }

        private static bool IsStreetTableOpen(StreetPlayPanel panel)
        {
            if (panel == null) return false;
            StreetMiniTableView tableView = panel.GetComponentInChildren<StreetMiniTableView>(true);
            return tableView != null && tableView.IsTableOpen;
        }

        // Acik sokak mini masasini gercek CloseButton tiklamasi + Escape ile kapatir;
        // olmazsa FORCED_CLOSE_FAIL StreetMiniTable kaydiyla Hide() eder.
        private IEnumerator CloseStreetTableCo(StreetPlayPanel panel, Action<bool> onDone)
        {
            bool wasOpen = IsStreetTableOpen(panel);
            if (!wasOpen)
            {
                if (onDone != null) onDone(false);
                yield break;
            }
            StreetMiniTableView tableView = panel.GetComponentInChildren<StreetMiniTableView>(true);
            Transform tablePanel = UiLookup.FindChild(panel.transform, "TablePanel");
            yield return ClosePanelWithFallbackCo(tablePanel, "CloseButton", "StreetMiniTable",
                delegate { return IsStreetTableOpen(panel); },
                delegate { if (tableView != null) tableView.Hide(); });
            if (onDone != null) onDone(!IsStreetTableOpen(panel));
        }

        // r18 fix: Rapor NET PROFIT/LOSS kutusu JuiceCountUp ile 0'dan nihai
        // degere ~0.5 sn sayar (NightReportPanel.NetCountDurationSeconds). Kare
        // sayim bitmeden alinirsa kutu govde/grafikle tutarsiz (or. +$382 vs
        // +$393) gorunur; bu veri hatasi degil capture timing'idir. Sayim
        // tamamlanana (ve son kare nihai metni yazana) kadar bekle.
        private IEnumerator WaitForReportCountUpCo()
        {
            var rp = FindInScene<NightReportPanel>();
            Transform net = rp != null ? UiLookup.FindChild(rp.transform, "NetProfitCard/NetProfitText") : null;
            JuiceCountUp countUp = net != null ? net.GetComponent<JuiceCountUp>() : null;
            float waited = 0f;
            float limit = NightReportPanel.NetCountDurationSeconds + 1.5f;
            if (countUp != null)
            {
                while (countUp.IsPlaying && waited < limit)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(NightReportPanel.NetCountDurationSeconds + 0.15f);
            }
            // Son karede metnin nihai degere yazilmasi icin bir kare daha.
            yield return null;
            FileLog("DIAG report count-up waited=" + waited.ToString("0.00") + "s found=" + (countUp != null)
                + " playing=" + (countUp != null && countUp.IsPlaying)
                + " resolved=" + (countUp != null && countUp.HasResolved)
                + " shown='" + (countUp != null ? countUp.ShownText : "?") + "'");
        }

        // r18: Acik masa/anlati modali raporu modal kuyrugunda geciktirebilir.
        // Rapor gorunene kadar bu modallari urun dugmeleriyle kapatir; rapor
        // gercekten acilmazsa adim FAIL olur (zaman asimi + retry hilesi yok).
        private IEnumerator WaitForReportWithModalCleanup(string stepName, string context,
            StreetPlayPanel streetPanel, float timeoutSeconds)
        {
            float waited = 0f;
            while (waited < timeoutSeconds)
            {
                if (ReportVisible()) break;
                if (IsStreetTableOpen(streetPanel))
                {
                    bool cleanupTableClosed = false;
                    yield return CloseStreetTableCo(streetPanel,
                        delegate (bool r) { cleanupTableClosed = r; });
                    if (cleanupTableClosed)
                    {
                        FileLog("DIAG " + context + ": acik street masa modali kapatildi");
                    }
                }
                if (HasOpenNarrativeModal())
                {
                    yield return DismissNarrative(context);
                    waited += 0.5f;
                }
                if (ReportVisible()) break;
                yield return new WaitForSecondsRealtime(0.25f);
                waited += 0.25f;
                if (Mathf.RoundToInt(waited * 4f) % 20 == 0)
                {
                    FileLog("wait " + stepName + " waited=" + waited + " scene=" + SceneManager.GetActiveScene().name
                        + " tableOpen=" + IsStreetTableOpen(streetPanel) + " reportVisible=" + ReportVisible());
                }
            }
            bool passed = ReportVisible();
            Step(stepName, passed, passed ? "" : "timeout " + timeoutSeconds + "s");
        }

        // r6: karar karti ilk cikinca karele, sonra ilk secenegi uygula.
        private IEnumerator HandleDecisionCardCo()
        {
            var card = FindInScene<DecisionEventCard>();
            if (card == null || !card.gameObject.activeInHierarchy) yield break;
            if (!_shotDecision)
            {
                _shotDecision = true;
                yield return Capture("19_decision_card.png");
            }
            TryHandleDecisionCard();
        }

        // r10 diag: rapor karesinden once uzerine binmis karar kartini secim+sonuc akisiyla kapat.
        private IEnumerator ClearDecisionOverReportCo()
        {
            for (int i = 0; i < 6; i++)
            {
                var card = FindInScene<DecisionEventCard>();
                if (card == null || !card.gameObject.activeInHierarchy) yield break;
                FileLog("DIAG decision-over-report temizleniyor iter=" + i + " showing=" + card.IsShowing);
                TryHandleDecisionCard();
                yield return new WaitForSecondsRealtime(0.7f);
                var card2 = FindInScene<DecisionEventCard>();
                if (card2 != null && card2.gameObject.activeInHierarchy)
                {
                    Button cont = FindButtonContaining(card2.transform, "CONTINUE");
                    if (cont != null) SafeInvoke(cont, "decision outcome continue");
                    yield return new WaitForSecondsRealtime(0.7f);
                }
            }
            var left = FindInScene<DecisionEventCard>();
            FileLog("DIAG decision-over-report sonrasi aktif=" + (left != null && left.gameObject.activeInHierarchy));
        }

        // r11 diag: elde gorunur As/yuzlu (A/J/Q/K) var mi?
        private static bool HasFaceOrAce(System.Collections.Generic.IReadOnlyList<CardState> hand)
        {
            if (hand == null) return false;
            for (int i = 0; i < hand.Count; i++) if (hand[i].Rank == 1 || hand[i].Rank >= 11) return true;
            return false;
        }

        // r10 diag: elde 10'luk (10/J/Q/K) var mi?
        private static bool HasTenValue(System.Collections.Generic.IReadOnlyList<CardState> hand)
        {
            if (hand == null) return false;
            for (int i = 0; i < hand.Count; i++) if (hand[i].Rank >= 10) return true;
            return false;
        }

        // r8 diag: hostun faz bazinda gorunurluk durumu (BUG-R8-01 kaniti).
        private void LogHostState(string context)
        {
            var host = FindInScene<MiniGamePlayerHost>();
            GameSession s = GameSession.Instance;
            string phase = s != null && s.State != null ? s.State.CurrentPhase.ToString() : "?";
            string mode = s != null && s.State != null ? s.State.CurrentMode.ToString() : "?";
            if (host == null)
            {
                FileLog("HOSTSTATE[" + context + "] host=yok phase=" + phase + " mode=" + mode);
                return;
            }
            FileLog("HOSTSTATE[" + context + "] activeSelf=" + host.gameObject.activeSelf
                + " activeInHierarchy=" + host.gameObject.activeInHierarchy
                + " isOpen=" + host.IsOpen + " lastClose=" + host.LastCloseReason
                + " sibling=" + (host.transform.parent != null ? host.transform.GetSiblingIndex().ToString() : "-")
                + " phase=" + phase + " mode=" + mode);
        }

        // r8 diag: secekli ilk tanimla karar kartini gercekten goster, kare cek, ilk secenegi uygula.
        private IEnumerator ForceDecisionCardCo(string captureName = "19_decision_card.png", int defIndex = 0)
        {
            var em = FindInScene<EventManager>();
            var card = FindInScene<DecisionEventCard>();
            if (em == null || card == null) { FileLog("DIAG decision force: EventManager/DecisionEventCard yok"); yield break; }
            ExtendedEventDefinitionData def = null;
            int seenDefs = 0;
            foreach (var d in em.Definitions)
            {
                if (d != null && d.Choices != null && d.Choices.Count >= 2)
                {
                    if (seenDefs == defIndex) { def = d; break; }
                    seenDefs++;
                }
            }
            if (def == null)
            {
                foreach (var d in em.Definitions)
                {
                    if (d != null && d.Choices != null && d.Choices.Count >= 2) { def = d; break; }
                }
            }
            if (def == null) { FileLog("DIAG decision force: secenekli tanim yok definitions=" + em.Definitions.Count); yield break; }
            FileLog("DIAG decision force id=" + def.Id + " title='" + def.TitleEn + "'");
            LogHostState("decision-oncesi");
            card.Show(def);
            yield return new WaitForSecondsRealtime(0.9f);
            var dc = FindInScene<DecisionEventCard>();
            FileLog("DIAG decision showing=" + (dc != null && dc.IsShowing)
                + " active=" + (dc != null && dc.gameObject.activeInHierarchy));
            LogHostState("decision-acik");
            _shotDecision = true;
            yield return Capture(captureName);
            TryHandleDecisionCard();
            yield return new WaitForSecondsRealtime(0.6f);
            // Zorla gosterilen kart instance'siz oldugu icin secim cozumu kapanmayabilir;
            // gece akisini kilitlememek icin karti dogrudan kapat.
            var dc2 = FindInScene<DecisionEventCard>();
            if (dc2 != null && dc2.IsShowing)
            {
                FileLog("DIAG decision cleanup: kart hala acik, Hide() cagriliyor");
                dc2.Hide();
                yield return new WaitForSecondsRealtime(0.6f);
            }
            LogHostState("decision-secim-sonrasi");
        }

        // r8 diag: katalog dugmesi + hucre taramasiyla masa yerlestir (slot yerlestirmesinin aynisi).
        private IEnumerator PlaceViaCatalogDiagCo(string catalogLabel, string context, int before)
        {
            var planPanelDiag = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            Button btn = FindButtonContaining(planPanelDiag != null ? planPanelDiag.transform : null, catalogLabel)
                ?? FindButtonWithAnyText(planPanelDiag != null ? planPanelDiag.transform : null, catalogLabel);
            bool clicked = btn != null && RealClickButton(btn, "diag catalog " + catalogLabel);
            yield return new WaitForSecondsRealtime(0.7f);
            var plc = FindInScene<PlacementModeController>();
            bool placed = false;
            if (plc != null)
            {
                for (int y = 0; y <= 5 && !placed; y++)
                {
                    for (int x = 0; x <= 5 && !placed; x++)
                    {
                        plc.HandleCellClick(x, y);
                        yield return new WaitForSecondsRealtime(0.15f);
                        placed = CountPlacements(GameSession.Instance) > before;
                    }
                }
            }
            FileLog("DIAG place[" + context + "] label=" + catalogLabel + " clicked=" + clicked
                + " placed=" + placed + " total=" + CountPlacements(GameSession.Instance));
        }

        // r8 diag / FIX-28: krupiye gerektiren tum masalara (rulet/blackjack dahil)
        // gercek aday listesinden krupiye kirala ve masaya ata. Boylece host
        // sekmeleri koltuk kapisina takilmaz; minigame kareleri dogru oyunu gosterir.
        private IEnumerator HireAssignDealerDiagCo(string context)
        {
            GameSession s = GameSession.Instance;
            var sm = FindInScene<StaffManager>();
            var nightCtrl = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            if (s == null || s.State == null || sm == null)
            {
                FileLog("DIAG dealer[" + context + "] session/staffmanager yok");
                yield break;
            }
            IContentCatalog catalog = s.Catalog;
            for (int round = 0; round < 6; round++)
            {
                VenueInstanceState av = s.GetActiveVenue();
                ItemPlacementState target = null;
                if (av != null && av.Rooms != null)
                {
                    foreach (var room in av.Rooms)
                    {
                        if (room.Placements == null) continue;
                        foreach (var pl in room.Placements)
                        {
                            if (pl == null) continue;
                            if (!VenueSnapshotCalculator.PlacementRequiresDealer(pl, catalog)) continue;
                            if (StaffManager.GetAssignedDealer(s.State, pl.PlacementId) != null) continue;
                            target = pl;
                            break;
                        }
                        if (target != null) break;
                    }
                }
                if (target == null)
                {
                    FileLog("DIAG dealer[" + context + "] tum masalarin krupiyesi hazir (round=" + round + ")");
                    yield break;
                }
                string cid = null;
                for (int attempt = 0; attempt < 6 && cid == null; attempt++)
                {
                    if (s.State.PendingCandidates != null)
                    {
                        foreach (var pc in s.State.PendingCandidates)
                        {
                            if (pc != null && pc.RoleKind == StaffRoleKind.Dealer)
                            {
                                cid = pc.CandidateId;
                                break;
                            }
                        }
                    }
                    if (cid != null) break;
                    if (sm != null && nightCtrl != null)
                    {
                        sm.RefreshCandidates(nightCtrl.CreateNightRng(), 3);
                    }
                    else
                    {
                        ClickButtonNamed("RefreshCandidatesButton");
                    }
                    yield return new WaitForSecondsRealtime(0.2f);
                }
                if (cid == null)
                {
                    FileLog("DIAG dealer[" + context + "] dealer adayi yok (refresh denendi)");
                    yield break;
                }
                string vid = av != null ? av.InstanceId : "";
                bool hired = sm.HireCandidate(cid, vid, target.PlacementId);
                bool assigned = StaffManager.GetAssignedDealer(s.State, target.PlacementId) != null;
                FileLog("DIAG dealer[" + context + "] round=" + round + " cand=" + cid
                    + " placement=" + target.PlacementId + " item=" + target.ItemDefinitionId
                    + " hired=" + hired + " assigned=" + assigned);
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }

        // r7: tier2/tier3 debug akislari icin yardimcilar.
        private static string CashTopUpTo(int target, string context)
        {
            GameSession s = GameSession.Instance;
            int cur = CashOf(s);
            if (s != null && s.State != null && cur < target && s.ResourceEffects != null)
            {
                s.ResourceEffects.ApplyDelta(s.State, ResourceKind.Cash, target - cur);
                FileLog("DEBUGCASH[" + context + "] top-up: cash " + cur + " -> " + CashOf(s));
                return "cash " + cur + " -> " + CashOf(s);
            }
            return "cash=" + cur + " (top-up gerekmedi)";
        }

        private IEnumerator PlaceHiLoViaModeCo(string context)
        {
            var planPanel = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            Button hiloButton = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Hi-Lo Table");
            if (hiloButton == null)
                hiloButton = FindButtonWithAnyText(planPanel != null ? planPanel.transform : null, "Hi-Lo Table");
            if (hiloButton == null)
            {
                FileLog("tierflow[" + context + "] Hi-Lo katalog dugmesi yok");
                yield break;
            }
            RealClickButton(hiloButton, "tierflow place Hi-Lo");
            yield return new WaitForSecondsRealtime(0.7f);
            var plc = FindInScene<PlacementModeController>();
            yield return MoveVirtualMouseToCenter();
            yield return new WaitForSecondsRealtime(0.4f);
            if (plc != null) plc.RotateByInput();
            int before = CountPlacements(GameSession.Instance);
            bool placed = false;
            if (plc != null)
            {
                for (int y = 0; y <= 5 && !placed; y++)
                {
                    for (int x = 0; x <= 5 && !placed; x++)
                    {
                        plc.HandleCellClick(x, y);
                        yield return new WaitForSecondsRealtime(0.15f);
                        placed = CountPlacements(GameSession.Instance) > before;
                    }
                }
            }
            FileLog("tierflow[" + context + "] place Hi-Lo via mode=" + placed + " placements=" + CountPlacements(GameSession.Instance));
            if (!placed)
            {
                var bm = FindInScene<BuildManager>();
                GameSession s = GameSession.Instance;
                VenueInstanceState av = s != null ? s.GetActiveVenue() : null;
                if (bm != null && av != null && av.Rooms != null && av.Rooms.Count > 0)
                {
                    var r = bm.TryBuyAndPlace(av.Rooms[0], "hilo_table", ItemQuality.Standard, 0, 0, 0);
                    FileLog("BUGCTX tierflow direct TryBuyAndPlace success=" + (r != null && r.Success) + " reason=" + (r != null ? r.ReasonCode : "null"));
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
        }

        // ---------------------------------------------------------------- QA18 D2 gece hazirlik

        public enum SmokeNightPrepAction
        {
            None,
            CleanTrash,
            HireDealer,
            RefreshCandidates,
            AssignDealer,
            BuyPower,
            Blocked
        }

        /// <summary>
        /// QA18 D2: aday listesindeki taze (henuz kadroda ayni StaffId ile
        /// olmayan) Dealer adayi mi? Sahne yeniden yuklenince deterministik RNG
        /// ayni aday kimliklerini uretebilir; bu filtre ayni kisi ikinci kez
        /// ise alinip eski atamayi bozmaz.
        /// </summary>
        public static bool IsFreshDealerCandidate(GameState state, StaffCandidateState candidate)
        {
            if (state == null || candidate == null || candidate.RoleKind != StaffRoleKind.Dealer)
                return false;
            if (string.IsNullOrEmpty(candidate.CandidateId)) return false;
            return StaffManager.FindStaff(state, "staff_" + candidate.CandidateId) == null;
        }

        public static int CountFreshDealerCandidates(GameState state)
        {
            if (state == null || state.PendingCandidates == null) return 0;
            int count = 0;
            for (int i = 0; i < state.PendingCandidates.Count; i++)
                if (IsFreshDealerCandidate(state, state.PendingCandidates[i])) count++;
            return count;
        }

        /// <summary>
        /// QA18 D3: aday yenileme denemelerinde teshis icin aday rollerini
        /// (ve kimliklerini) ozetler; "neden dealer yok" sorusunu logdan
        /// cevaplar, sahte PASS uretmez.
        /// </summary>
        public static string DescribePendingCandidates(GameState state)
        {
            if (state == null || state.PendingCandidates == null || state.PendingCandidates.Count == 0)
                return "none";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < state.PendingCandidates.Count; i++)
            {
                StaffCandidateState candidate = state.PendingCandidates[i];
                if (sb.Length > 0) sb.Append(",");
                if (candidate == null)
                {
                    sb.Append("null");
                    continue;
                }
                sb.Append(candidate.RoleKind);
                if (!string.IsNullOrEmpty(candidate.CandidateId))
                    sb.Append("[")
                        .Append(candidate.CandidateId)
                        .Append(IsFreshDealerCandidate(state, candidate) ? ":fresh" : "")
                        .Append("]");
            }
            return sb.ToString();
        }

        private static string FindFreshDealerCandidateId(GameState state)
        {
            if (state == null || state.PendingCandidates == null) return null;
            for (int i = 0; i < state.PendingCandidates.Count; i++)
            {
                StaffCandidateState c = state.PendingCandidates[i];
                if (IsFreshDealerCandidate(state, c)) return c.CandidateId;
            }
            return null;
        }

        /// <summary>Kadrodaki bos (izinli olmayan, masaya atanmamis) tekil krupIyeler.</summary>
        public static List<StaffMemberState> IdleDealers(GameState state)
        {
            var idle = new List<StaffMemberState>();
            if (state == null || state.Staff == null) return idle;
            var seen = new HashSet<string>();
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member == null || member.RoleKind != StaffRoleKind.Dealer) continue;
                if (StaffManager.IsOnLeaveTonight(state, member)) continue;
                if (!string.IsNullOrEmpty(member.AssignedPlacementId)) continue;
                if (!string.IsNullOrEmpty(member.StaffId) && !seen.Add(member.StaffId)) continue;
                idle.Add(member);
            }
            return idle;
        }

        public static int CountIdleDealers(GameState state)
        {
            return IdleDealers(state).Count;
        }

        /// <summary>
        /// QA18 D2: hazirlik sirasinda siradaki gercek UI adimi (saf karar).
        /// C2 OPEN NIGHT kilidi (PlanReadinessChecker) degismeden sadece engeli
        /// mevcut UI akislariyla kapatacak aksiyonu secer.
        /// </summary>
        public static SmokeNightPrepAction NextNightPrepAction(PlanReadinessResult readiness,
            int freshDealerCandidates, int idleDealers)
        {
            if (readiness == null) return SmokeNightPrepAction.Blocked;
            if (readiness.CanOpenNight) return SmokeNightPrepAction.None;
            if (!readiness.HasVenue || !readiness.HasPlacedTable) return SmokeNightPrepAction.Blocked;
            if (readiness.MissingDealerCount > 0)
            {
                if (idleDealers > 0) return SmokeNightPrepAction.AssignDealer;
                if (freshDealerCandidates > 0) return SmokeNightPrepAction.HireDealer;
                return SmokeNightPrepAction.RefreshCandidates;
            }
            if (readiness.TrashPileCount > 0) return SmokeNightPrepAction.CleanTrash;
            PlanReadinessItem power = FindReadinessItemById(readiness, "renovation");
            if (power != null && !power.IsOk) return SmokeNightPrepAction.BuyPower;
            return SmokeNightPrepAction.Blocked;
        }

        /// <summary>
        /// QA18 D3: aday yenileme siniri. StaffGenerator adaylari rastgele
        /// rollerle urettigi icin ust uste birkac yenilemede Dealer gelmeyebilir;
        /// RefreshCandidates hazirlik imzasini degistirmez, bu yuzden "ilerleme
        /// yok" sayaciyla degil kendi butcesiyle sinirlanir (varsayilan 20
        /// deneme ~60 aday; Dealer olasiligi tier3'te bile ihmal edilebilir
        /// duzeyde kalir). Diger aksiyonlar 2 ardil ilerlemesiz adimda durur.
        /// </summary>
        public const int NightPrepMaxCandidateRefreshes = 20;

        public static bool ShouldAbortNightPrepLoop(SmokeNightPrepAction action, int stuckCount,
            int refreshAttempts, int maxRefreshAttempts = NightPrepMaxCandidateRefreshes)
        {
            if (action == SmokeNightPrepAction.RefreshCandidates)
                return refreshAttempts >= Math.Max(1, maxRefreshAttempts);
            return stuckCount >= 2;
        }

        public static string DescribeNightPrepBlockers(PlanReadinessResult readiness)
        {
            if (readiness == null) return "readiness null";
            if (readiness.Items == null || readiness.Items.Count == 0)
                return readiness.CanOpenNight ? "" : "no readiness items";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < readiness.Items.Count; i++)
            {
                PlanReadinessItem item = readiness.Items[i];
                if (item == null || item.IsOk) continue;
                if (sb.Length > 0) sb.Append("; ");
                sb.Append(string.IsNullOrEmpty(item.Id) ? "item" : item.Id)
                    .Append(": ")
                    .Append(!string.IsNullOrEmpty(item.Detail) ? item.Detail
                        : (!string.IsNullOrEmpty(item.Label) ? item.Label : "blocked"));
            }
            if (sb.Length == 0 && !readiness.CanOpenNight) sb.Append("readiness incomplete");
            return sb.ToString();
        }

        public static string FormatNightPrepReadiness(PlanReadinessResult readiness,
            int freshDealerCandidates, int idleDealers)
        {
            if (readiness == null) return "canOpen=False readiness=null";
            return "canOpen=" + readiness.CanOpenNight
                + " venue=" + readiness.HasVenue
                + " placed=" + readiness.PlacedGameTableCount
                + " active=" + readiness.ActiveTableCount
                + " dealersRequired=" + readiness.DealerRequiredCount
                + " missingDealers=" + readiness.MissingDealerCount
                + " idleDealers=" + idleDealers
                + " freshDealerCandidates=" + freshDealerCandidates
                + " trash=" + readiness.TrashPileCount
                + " blockers=[" + DescribeNightPrepBlockers(readiness) + "]";
        }

        private static PlanReadinessItem FindReadinessItemById(PlanReadinessResult readiness, string id)
        {
            if (readiness == null || readiness.Items == null) return null;
            for (int i = 0; i < readiness.Items.Count; i++)
            {
                PlanReadinessItem item = readiness.Items[i];
                if (item != null && item.Id == id) return item;
            }
            return null;
        }

        private static string RenovationOkFlag(PlanReadinessResult readiness)
        {
            PlanReadinessItem item = FindReadinessItemById(readiness, "renovation");
            return item == null ? "?" : (item.IsOk ? "ok" : "fail");
        }

        private static string FindUnstaffedDealerPlacementId(GameState state, VenueInstanceState venue, IContentCatalog catalog)
        {
            if (state == null || venue == null || venue.Rooms == null) return null;
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null) continue;
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (placement == null || placement.IsBroken) continue;
                    if (!VenueSnapshotCalculator.PlacementRequiresDealer(placement, catalog)) continue;
                    if (StaffManager.GetAssignedDealer(state, placement.PlacementId) == null)
                        return placement.PlacementId;
                }
            }
            return null;
        }

        private static Button FindActiveButtonNamed(string objectName)
        {
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            {
                if (b.name == objectName && b.gameObject.activeInHierarchy) return b;
            }
            return null;
        }

        private static Button FindActiveButtonIn(Transform root, string objectName)
        {
            if (root == null) return null;
            foreach (Button b in root.GetComponentsInChildren<Button>(false))
            {
                if (b.name == objectName && b.gameObject.activeInHierarchy) return b;
            }
            return null;
        }

        /// <summary>
        /// QA18 D2: yalniz aktif ve interactable dugmeye tiklar; pasif/gizli
        /// dugmeye zorla onClick.Invoke yapmaz. Sonucu gunluge yazar.
        /// </summary>
        private static bool ClickActiveButton(Button button, string context)
        {
            if (button == null)
            {
                FileLog("UI click[" + context + "]: buton yok -> tiklanmadi");
                return false;
            }
            bool active = button.gameObject.activeInHierarchy;
            bool interactable = button.interactable;
            if (!active || !interactable)
            {
                FileLog("UI click[" + context + "]: '" + ButtonLabel(button) + "' active=" + active
                    + " interactable=" + interactable + " -> tiklanmadi");
                RecordClickSkip(HierarchyPath(button.transform), active ? "interactable_false" : "inactive");
                return false;
            }
            return RealClickButton(button, context);
        }

        /// <summary>PLAN paneli sekmesini gercek sekme dugmesiyle degistirir.</summary>
        private IEnumerator SelectPlanTabCo(Transform planRoot, string tabButtonName, string context)
        {
            if (planRoot == null)
            {
                FileLog("NIGHTPREP[" + context + "] PlanPanel yok; tab=" + tabButtonName);
                yield break;
            }
            Button tab = FindActiveButtonIn(planRoot, tabButtonName);
            if (!ClickActiveButton(tab, "plan tab " + tabButtonName + " [" + context + "]"))
                yield break;
            yield return new WaitForSecondsRealtime(0.25f);
        }

        private bool ClickOpenNightButton(string context)
        {
            Button openBtn = FindActiveButtonNamed("OpenNightButton");
            bool found = openBtn != null;
            bool active = openBtn != null && openBtn.gameObject.activeInHierarchy;
            bool interactable = openBtn != null && openBtn.interactable;
            FileLog("night open click[" + context + "]: found=" + found + " active=" + active
                + " interactable=" + interactable);
            if (!found || !active || !interactable) return false;
            return ClickActiveButton(openBtn, "open night [" + context + "]");
        }

        /// <summary>
        /// QA18 D2: OPEN NIGHT oncesi C2 hazirlik kosullarini (aktif masa,
        /// krupiye atama/gerekirse ise alma, cop temizleme, guc) mevcut UI
        /// akislariyla saglar: Rooms -> CleanTrashButton, Staff -> aday/atama
        /// kartlari + NEW CANDIDATES, Renovation -> Electrical karti. Idempotent:
        /// hazirsa tiklamaz, yalniz readiness + buton durumunu dogrular.
        /// </summary>
        private IEnumerator PrepareVenueNightCo(string context)
        {
            var actions = new System.Text.StringBuilder();
            int refreshCount = 0;
            int stuck = 0;
            bool loopReady = false;
            for (int guard = 0; guard < 40; guard++)
            {
                GameSession s = GameSession.Instance;
                GameState state = s != null ? s.State : null;
                VenueInstanceState venue = s != null ? s.GetActiveVenue() : null;
                IContentCatalog catalog = s != null ? s.Catalog : null;
                if (state == null || venue == null || catalog == null)
                {
                    FileLog("NIGHTPREP[" + context + "] state/venue/catalog yok");
                    break;
                }
                var planPanel = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
                PlanReadinessResult readiness = PlanReadinessChecker.Evaluate(state, venue, catalog);
                int fresh = CountFreshDealerCandidates(state);
                int idle = CountIdleDealers(state);
                SmokeNightPrepAction action = NextNightPrepAction(readiness, fresh, idle);
                string signature = readiness.CanOpenNight + "|" + readiness.MissingDealerCount
                    + "|" + readiness.TrashPileCount + "|" + readiness.PlacedGameTableCount
                    + "|" + readiness.ActiveTableCount + "|" + RenovationOkFlag(readiness) + "|" + fresh;
                FileLog("NIGHTPREP[" + context + "] step=" + guard + " action=" + action
                    + " pending=[" + DescribePendingCandidates(state) + "] "
                    + FormatNightPrepReadiness(readiness, fresh, idle));
                if (action == SmokeNightPrepAction.None)
                {
                    loopReady = true;
                    break;
                }
                if (action == SmokeNightPrepAction.Blocked)
                {
                    FileLog("NIGHTPREP[" + context + "] engel: " + DescribeNightPrepBlockers(readiness));
                    break;
                }
                Transform planRoot = planPanel != null ? planPanel.transform : null;
                if (action == SmokeNightPrepAction.CleanTrash)
                {
                    // FP-0b: cop temizligi bedava; debug nakit tamamlama yok,
                    // gercek CleanTrashButton tiklamasi korunur.
                    yield return SelectPlanTabCo(planRoot, "TabRoomsButton", context);
                    Button clean = FindActiveButtonIn(planRoot, "CleanTrashButton");
                    if (!ClickActiveButton(clean, "clean trash [" + context + "]")) break;
                    actions.Append("clean_trash ");
                }
                else if (action == SmokeNightPrepAction.HireDealer)
                {
                    string cid = FindFreshDealerCandidateId(state);
                    if (string.IsNullOrEmpty(cid))
                    {
                        FileLog("NIGHTPREP[" + context + "] taze dealer adayi yok");
                        break;
                    }
                    yield return SelectPlanTabCo(planRoot, "TabStaffButton", context);
                    Button card = FindActiveButtonIn(planRoot, "CandidateCard_" + cid);
                    if (!ClickActiveButton(card, "hire dealer [" + context + "] " + cid)) break;
                    actions.Append("hire_dealer(").Append(cid).Append(") ");
                }
                else if (action == SmokeNightPrepAction.RefreshCandidates)
                {
                    if (ShouldAbortNightPrepLoop(action, stuck, refreshCount))
                    {
                        FileLog("NIGHTPREP[" + context + "] aday yenileme siniri asildi ("
                            + refreshCount + "/" + NightPrepMaxCandidateRefreshes + ") fresh=" + fresh
                            + " idleDealers=" + idle + " pending=[" + DescribePendingCandidates(state) + "]");
                        break;
                    }
                    yield return SelectPlanTabCo(planRoot, "TabStaffButton", context);
                    Button refresh = FindActiveButtonIn(planRoot, "RefreshCandidatesButton");
                    if (!ClickActiveButton(refresh, "refresh candidates [" + context + "]")) break;
                    refreshCount++;
                    actions.Append("refresh_candidates ");
                }
                else if (action == SmokeNightPrepAction.AssignDealer)
                {
                    string placementId = FindUnstaffedDealerPlacementId(state, venue, catalog);
                    if (string.IsNullOrEmpty(placementId))
                    {
                        FileLog("NIGHTPREP[" + context + "] atanacak bos masa bulunamadi");
                        break;
                    }
                    yield return SelectPlanTabCo(planRoot, "TabStaffButton", context);
                    Button card = FindActiveButtonIn(planRoot, "DealerAssignCard_" + placementId);
                    if (!ClickActiveButton(card, "assign dealer [" + context + "] " + placementId)) break;
                    actions.Append("assign_dealer(").Append(placementId).Append(") ");
                }
                else if (action == SmokeNightPrepAction.BuyPower)
                {
                    yield return SelectPlanTabCo(planRoot, "TabRenovationButton", context);
                    Button card = FindActiveButtonIn(planRoot, "RenovationCard_electrical");
                    if (!ClickActiveButton(card, "buy power [" + context + "]")) break;
                    actions.Append("buy_power ");
                }
                // Durumun oturmasi icin kisa bekleme + bir kare.
                yield return new WaitForSecondsRealtime(0.35f);
                yield return null;
                GameSession sa = GameSession.Instance;
                GameState stateA = sa != null ? sa.State : null;
                VenueInstanceState venueA = sa != null ? sa.GetActiveVenue() : null;
                IContentCatalog catalogA = sa != null ? sa.Catalog : null;
                if (stateA != null && venueA != null && catalogA != null)
                {
                    PlanReadinessResult after = PlanReadinessChecker.Evaluate(stateA, venueA, catalogA);
                    int freshAfter = CountFreshDealerCandidates(stateA);
                    string afterSig = after.CanOpenNight + "|" + after.MissingDealerCount
                        + "|" + after.TrashPileCount + "|" + after.PlacedGameTableCount
                        + "|" + after.ActiveTableCount + "|" + RenovationOkFlag(after) + "|" + freshAfter;
                    if (action == SmokeNightPrepAction.RefreshCandidates)
                    {
                        // QA18 D3: yeni aday listesi rastgele roller icerebilir; Dealer
                        // gelmeden readiness imzasi degismez. Bu yuzden yenileme
                        // "ilerleme yok" sayacini artirmaz; kendi deneme butcesi vardir.
                        stuck = 0;
                        FileLog("NIGHTPREP[" + context + "] refresh=" + refreshCount + "/"
                            + NightPrepMaxCandidateRefreshes + " fresh=" + freshAfter
                            + " missingDealers=" + after.MissingDealerCount
                            + " pending=[" + DescribePendingCandidates(stateA) + "]");
                    }
                    else
                    {
                        if (afterSig == signature) stuck++; else stuck = 0;
                        if (ShouldAbortNightPrepLoop(action, stuck, refreshCount))
                        {
                            FileLog("NIGHTPREP[" + context + "] aksiyon ilerleme saglamadi (" + action
                                + ") sig=" + afterSig + " pending=[" + DescribePendingCandidates(stateA) + "]");
                            break;
                        }
                    }
                }
            }
            var panelNow = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            if (panelNow != null)
            {
                Button gamesTab = FindActiveButtonIn(panelNow.transform, "TabGamesButton");
                if (gamesTab != null && gamesTab.interactable)
                {
                    SafeInvoke(gamesTab, "restore games tab [" + context + "]");
                    yield return new WaitForSecondsRealtime(0.25f);
                }
            }
            Button openBtn = FindActiveButtonNamed("OpenNightButton");
            if (openBtn == null)
            {
                Button toggle = FindActiveButtonNamed("PlanToggleButton");
                if (toggle != null && toggle.interactable)
                {
                    SafeInvoke(toggle, "plan toggle open [" + context + "]");
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                openBtn = FindActiveButtonNamed("OpenNightButton");
            }
            yield return null;
            GameSession sf = GameSession.Instance;
            GameState finalState = sf != null ? sf.State : null;
            VenueInstanceState finalVenue = sf != null ? sf.GetActiveVenue() : null;
            IContentCatalog finalCatalog = sf != null ? sf.Catalog : null;
            PlanReadinessResult finalReadiness = finalState != null && finalVenue != null && finalCatalog != null
                ? PlanReadinessChecker.Evaluate(finalState, finalVenue, finalCatalog) : null;
            int finalFresh = CountFreshDealerCandidates(finalState);
            int finalIdle = CountIdleDealers(finalState);
            bool canOpen = finalReadiness != null && finalReadiness.CanOpenNight;
            bool openFound = openBtn != null;
            bool openActive = openBtn != null && openBtn.gameObject.activeInHierarchy;
            bool openInteractable = openBtn != null && openBtn.interactable;
            bool ok = loopReady && canOpen && openActive && openInteractable;
            string detail = "canOpen=" + canOpen + " openBtn=" + openFound + " active=" + openActive
                + " interactable=" + openInteractable
                + " actions=" + (actions.Length > 0 ? actions.ToString().Trim() : "none")
                + " " + FormatNightPrepReadiness(finalReadiness, finalFresh, finalIdle);
            if (!ok)
            {
                detail += " blockers=[" + DescribeNightPrepBlockers(finalReadiness) + "]"
                    + " pending=[" + DescribePendingCandidates(finalState) + "]";
                FileLog("BUGCTX night prep FAIL[" + context + "]: " + detail);
            }
            FileLog("NIGHTPREP[" + context + "] ready=" + ok + " " + detail);
            Step("night prep ready [" + context + "]", ok, detail);
        }

        private IEnumerator RelocateCo(string pinLabelContains, string confirmCapture, string context)
        {
            bool clicked = ClickButtonNamed("CityMapButton");
            FileLog("tierflow[" + context + "] CityMapButton=" + clicked);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 15f, "tierflow citymap " + context);
            yield return new WaitForSecondsRealtime(0.8f);
            var cityMapPanel = FindAnyObjectByType<CityMapPanel>(FindObjectsInactive.Include);
            Button pin = null;
            if (cityMapPanel != null)
            {
                Transform pinsRoot = UiLookup.FindChild(cityMapPanel.transform, "PinsRoot");
                if (pinsRoot != null)
                {
                    foreach (Button b in pinsRoot.GetComponentsInChildren<Button>(true))
                    {
                        string allText = "";
                        foreach (TextMeshProUGUI t in b.GetComponentsInChildren<TextMeshProUGUI>(true))
                            allText += " " + (t.text ?? "");
                        FileLog("tierflow[" + context + "] pin: " + ButtonLabel(b) + " | all:'" + allText.Trim() + "'");
                        if (pin == null && allText.IndexOf(pinLabelContains, StringComparison.OrdinalIgnoreCase) >= 0)
                            pin = b;
                    }
                }
            }
            if (pin != null) RealClickButton(pin, "tierflow citymap pin");
            yield return new WaitForSecondsRealtime(0.7f);
            FileLog("tierflow[" + context + "] pin clicked=" + (pin != null) + " detailBody='" + TextOfObjectNamed("DetailBodyText") + "' lock='" + TextOfObjectNamed("DetailLockText") + "'");
            // QA18: 08b (tier3) haritada hedef mekan pin'i + detay karti / Relocate
            // durumunu gosterir; 24 (tier2) ise relocation onay modalini gosterir.
            // Eskiden ikisi de ayni modal kompozisyonuydu (08b~24 lint duplicate).
            if (_diagMode && string.IsNullOrEmpty(confirmCapture))
                yield return Capture("08b_citymap_relocate.png");
            Transform confirmRoot = cityMapPanel != null ? UiLookup.FindChild(cityMapPanel.transform, "RelocationConfirmPanel") : null;
            bool confirmOpen = confirmRoot != null && confirmRoot.gameObject.activeInHierarchy;
            if (!confirmOpen)
            {
                // Aktif mekan varken Buy/Relocate onay panelini acar.
                bool buyClicked = ClickButtonNamed("BuyButton");
                FileLog("tierflow[" + context + "] BuyButton clicked=" + buyClicked);
                float waitedConfirm = 0f;
                while (waitedConfirm < 4f && !confirmOpen)
                {
                    yield return new WaitForSecondsRealtime(0.4f);
                    waitedConfirm += 0.4f;
                    confirmOpen = confirmRoot != null && confirmRoot.gameObject.activeInHierarchy;
                }
            }
            FileLog("tierflow[" + context + "] relocation confirm open=" + confirmOpen
                + " confirmBody='" + TextOfObjectNamed("BodyText") + "'");
            if (confirmOpen)
            {
                if (!string.IsNullOrEmpty(confirmCapture)) yield return Capture(confirmCapture);
                ClickButtonIn(confirmRoot, "ConfirmButton");
            }
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue", 20f, "tierflow venue " + context);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return DismissNarrative("tierflow-" + context);
        }

        private IEnumerator RunTierNightCo(string tag, string crowdCapture)
        {
            yield return PlaceHiLoViaModeCo(tag);
            var planPanel = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            // QA18 D2: tier2/tier3'te de ayni hazirlik yardimcisi (krupiye aday/atama
            // kartlari, cop temizleme, guc) idempotent calisir; pasif butona basilmaz.
            yield return PrepareVenueNightCo(tag);
            FileLog("tierflow[" + tag + "] readiness='" + TextOfObjectNamed("ReadinessText") + "' estimate='" + TextOfObjectNamed("TonightEstimateText") + "'");
            int cashBefore = CashOf(GameSession.Instance);
            {
                var hostPre2 = FindInScene<MiniGamePlayerHost>();
                if (hostPre2 != null && hostPre2.IsOpen)
                {
                    FileLog("tierflow[" + tag + "] host open before night; closing");
                    yield return ClosePanelWithFallbackCo(hostPre2.transform, "CloseButton", "MiniGamePlayerHost",
                        delegate { return hostPre2 != null && hostPre2.IsOpen; },
                        delegate { if (hostPre2 != null) hostPre2.Close(); });
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            // r10 diag: tier plani acikken kare (tier3'te DECOR sekmesinde dekor onizlemesi).
            if (_diagMode)
            {
                string planCapture = tag == "tier2" ? "25b_tier2_plan.png" : (tag == "tier3" ? "26b_tier3_plan.png" : null);
                if (planCapture != null)
                {
                    if (tag == "tier3") { ClickButtonNamed("TabDecorButton"); yield return new WaitForSecondsRealtime(0.7f); }
                    FileLog("DIAG tier plan capture " + planCapture);
                    yield return Capture(planCapture);
                    if (tag == "tier3")
                    {
                        // r11 diag: dekor kartini sec (secim halkasi + ipucu pili kaniti).
                        Button chBtn = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Chandelier")
                            ?? FindButtonWithAnyText(planPanel != null ? planPanel.transform : null, "Chandelier");
                        if (chBtn != null) { SafeInvoke(chBtn, "tier3 decor select Chandelier"); yield return new WaitForSecondsRealtime(0.7f); }
                        yield return Capture("26c_tier3_decor_selected.png");
                        // FIX-28: dekor secimi hayalet yerlestirme modunu acar; 26d
                        // temiz plan karesi icin gercek CANCEL dugmesiyle kapat (Esc
                        // enjeksiyonu pause acip yerlestirmeyi acik birakabiliyordu).
                        var plcTier3 = FindInScene<PlacementModeController>();
                        if (plcTier3 != null && plcTier3.Mode != PlacementInteractionMode.None)
                        {
                            if (!ClickButtonNamed("CancelPlacementButton")) plcTier3.CancelPlacement();
                            yield return new WaitForSecondsRealtime(0.4f);
                            for (int w = 0; w < 16 && plcTier3.Mode != PlacementInteractionMode.None; w++)
                                yield return new WaitForSecondsRealtime(0.1f);
                        }
                        var pauseP2 = FindInScene<PauseSettingsPanel>();
                        if (pauseP2 != null && pauseP2.gameObject.activeInHierarchy)
                        {
                            FileLog("DIAG tier3 pause open after cancel; closing");
                            yield return ClosePanelWithFallbackCo(pauseP2.transform, "ResumeButton", "PauseSettingsPanel",
                                delegate { return pauseP2 != null && pauseP2.IsOpen; },
                                delegate { if (pauseP2 != null) pauseP2.Close(); },
                                "HeaderCloseButton", "CloseButton");
                            yield return new WaitForSecondsRealtime(0.5f);
                        }
                        FileLog("DIAG tier3 26d oncesi placementMode=" + (plcTier3 != null ? plcTier3.Mode.ToString() : "?"));
                        ClickButtonNamed("TabGamesButton");
                        yield return new WaitForSecondsRealtime(0.5f);
                        yield return Capture("26d_tier3_plan_v3.png");
                    }
                }
            }
            ClickOpenNightButton("tierflow-" + tag);
            yield return new WaitForSecondsRealtime(1.2f);
            var nc = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            if (nc != null && !nc.IsNightOpen)
            {
                float tierOpenWait = 0f;
                while (tierOpenWait < 2f && !nc.IsNightOpen)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    tierOpenWait += 0.25f;
                }
            }
            yield return DismissNarrative("tierflow-night-" + tag);
            {
                var hostNight2 = FindInScene<MiniGamePlayerHost>();
                if (hostNight2 != null && hostNight2.IsOpen)
                {
                    FileLog("tierflow[" + tag + "] host open at night start; closing");
                    yield return ClosePanelWithFallbackCo(hostNight2.transform, "CloseButton", "MiniGamePlayerHost",
                        delegate { return hostNight2 != null && hostNight2.IsOpen; },
                        delegate { if (hostNight2 != null) hostNight2.Close(); });
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            FileLog("tierflow[" + tag + "] night opened=" + (nc != null && nc.IsNightOpen) + " cashBefore=" + cashBefore);
            ClickButtonNamed("Speed3Button");
            yield return new WaitForSecondsRealtime(5f);
            // r11 diag: organik karar karti kalabaligi kapatiyorsa once temizle (kanit karesi icin).
            if (_diagMode) yield return ClearDecisionOverReportCo();
            yield return Capture(crowdCapture);
            float waited = 0f;
            bool queueLogged = false;
            while (waited < 70f && !ReportVisible())
            {
                if (_diagMode && !queueLogged)
                {
                    var dcq = FindInScene<DecisionEventCard>();
                    if (dcq != null && dcq.gameObject.activeInHierarchy)
                    {
                        queueLogged = true;
                        FileLog("DIAG queue[" + tag + "]: karar acik, rapor kuyrukta bekleniyor");
                    }
                }
                yield return HandleDecisionCardCo();
                yield return DismissNarrative("tierflow-report-wait-" + tag);
                yield return new WaitForSecondsRealtime(0.5f);
                waited += 0.5f;
            }
            var rp = FindInScene<NightReportPanel>();
            FileLog("tierflow[" + tag + "] report shown=" + ReportVisible() + " bodyFirstLines='"
                + (rp != null ? FirstLines(rp.LastBodyText, 6) : "?") + "' cashAfter=" + CashOf(GameSession.Instance));
            if (ReportVisible())
            {
                // r18 fix: NET kutusu count-up bitmeden kare alinmasin.
                yield return WaitForReportCountUpCo();
                // r12 diag: tier2 raporundan Wages satiri kaniti (12d).
                if (_diagMode && tag == "tier2") yield return Capture("12d_report_wages.png");
                // r15 diag: tier3 raporundan milestone yildizlari kaniti (12e).
                if (_diagMode && tag == "tier3") yield return Capture("12e_report_milestones.png");
                ClickButtonIn(rp.transform, "ContinueButton");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue"
                    && GameSession.Instance != null && GameSession.Instance.State != null
                    && GameSession.Instance.State.CurrentPhase == NightPhase.Plan, 25f, "tierflow next plan " + tag);
            }
        }

        private static string FirstLines(string text, int count)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var parts = text.Split('\n');
            int n = Math.Min(count, parts.Length);
            return string.Join(" / ", parts, 0, n);
        }

        // r5 demo elleri: barbut (Over/Under + Roll) ve uc kagit (kupa tikla).
        private IEnumerator PlayStreetDemoHand(string spotButtonName, string captureName, string context)
        {
            var panel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            // DRIVER_ORDER: acik masa modali (DimImage/MiniTableRoot) arkadaki spot tiklamasini
            // engellemesin; once masa modalini urun dugmesiyle kapat.
            yield return CloseStreetTableCo(panel, null);
            yield return new WaitForSecondsRealtime(0.2f);
            bool spotClicked = ClickButtonNamed(spotButtonName);
            yield return new WaitForSecondsRealtime(0.6f);
            panel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            // HCI18-13: Shell el öncesi karesi (05d_shell) START HAND'den ÖNCE alınır;
            // böylece "Choose a bet and press START HAND." + kilitli kupalar kanıtlanır.
            // Eskiden kare el başladıktan sonra alınıyor, "Pick a cup to lift." görünüyordu.
            if (context == "shell")
            {
                yield return Capture(captureName);
            }
            ClickButtonNamed("StartHandButton");
            yield return new WaitForSecondsRealtime(1.2f);
            bool started = panel != null && panel.ActiveSession != null;
            FileLog("demo hand " + context + ": spot=" + spotClicked + " started=" + started
                + " cash=" + CashOf(GameSession.Instance));
            if (context != "shell") yield return Capture(captureName);
            if (!started) yield break;
            if (context == "craps")
            {
                bool overClicked = ClickButtonNamed("OverButton");
                FileLog("demo craps OverButton clicked=" + overClicked);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture("05h_craps_new.png");
                Transform actionsRoot0 = panel != null ? UiLookup.FindChild(panel.transform, "TablePanel/ActionsRoot") : null;
                Button roll = FindButtonContaining(actionsRoot0, "Roll");
                if (roll == null && panel != null) roll = FindButtonContaining(panel.transform, "Roll");
                if (roll == null && panel != null)
                {
                    var dbg2 = new System.Text.StringBuilder("demo craps panel buttons:");
                    foreach (Button b in panel.GetComponentsInChildren<Button>(true))
                        if (b.gameObject.activeInHierarchy) dbg2.Append(" |").Append(ButtonLabel(b));
                    FileLog(dbg2.ToString());
                }
                bool rollOk = roll != null && SafeInvoke(roll, "craps roll " + ButtonLabel(roll));
                FileLog("demo craps Roll clicked=" + rollOk + " label=" + (roll != null ? ButtonLabel(roll) : "yok"));
            }
            else if (context == "shell")
            {
                // Karistirma animasyonu surerken kupalar kilitli olabilir; bekle.
                yield return new WaitForSecondsRealtime(1.5f);
                bool cupClicked = ClickButtonNamed("CupButton1");
                FileLog("demo shell CupButton1 clicked=" + cupClicked);
                if (!cupClicked) cupClicked = ClickButtonNamed("CupButton0");
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Capture("05e_shell_pick.png");
                yield return new WaitForSecondsRealtime(1.4f);
                yield return Capture("05f_shell_result.png");
            }
            yield return new WaitForSecondsRealtime(0.8f);
            FileLog("demo hand done " + context + ": session=" + (panel != null && panel.ActiveSession != null)
                + " cash=" + CashOf(GameSession.Instance));
            Step("street demo hand " + context, started, "spot=" + spotButtonName);
            // Mini masayi kapat (varsa) ve sokak sahnesine don.
            yield return CloseStreetTableCo(panel, null);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // FIX-28: Gecenin 6+ el oynanmasi (Necmi ufak isleri odulü) icin gercek
        // dugmelerle minimum bahisli tek adimlik Yuksek Kart eli oynar. Boylece
        // organik kosu, oyuncunun fiilen yapabilecegi gece akisini izler.
        private IEnumerator PlayStreetFillerHandCo(string context)
        {
            var panel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            yield return CloseStreetTableCo(panel, null);
            yield return new WaitForSecondsRealtime(0.25f);
            var streetCtrl = FindInScene<StreetNightController>();
            if (streetCtrl == null || !streetCtrl.IsConfigured)
            {
                FileLog("street filler[" + context + "] controller hazir degil");
                yield break;
            }
            ClickButtonNamed("HighCardSpot");
            yield return new WaitForSecondsRealtime(0.35f);
            panel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            if (panel == null || !IsStreetTableOpen(panel) || panel.SelectedKind != GameKind.HighCard)
            {
                FileLog("street filler[" + context + "] HighCard masasi acilmadi kind="
                    + (panel != null ? panel.SelectedKind.ToString() : "?"));
                yield break;
            }
            for (int step = 0; step < 40 && panel.SelectedBet > StreetGameRules.MinBet; step++)
                ClickButtonNamed("BetMinusButton");
            int bet = panel.SelectedBet;
            ClickButtonNamed("StartHandButton");
            yield return new WaitForSecondsRealtime(0.6f);
            if (panel.ActiveSession == null)
            {
                FileLog("street filler[" + context + "] el baslamadi bet=" + bet + " cash=" + CashOf(GameSession.Instance));
                yield return CloseStreetTableCo(panel, null);
                yield return new WaitForSecondsRealtime(0.2f);
                yield break;
            }
            var high = panel.ActiveSession as HighCardSession;
            string choice = high != null && high.PlayerRank >= 8 ? "Lower" : "Higher";
            Transform actionsRoot = UiLookup.FindChild(panel.transform, "ActionsRoot");
            Button action = FindButtonContaining(actionsRoot, choice)
                ?? FindFirstActionButton(panel.transform, null);
            bool acted = action != null && SafeInvoke(action, "street filler action " + (action != null ? ButtonLabel(action) : context));
            yield return new WaitForSecondsRealtime(0.5f);
            FileLog("street filler[" + context + "] bet=" + bet + " choice=" + choice + " acted=" + acted
                + " cash=" + CashOf(GameSession.Instance));
            // QA18: 03_street_hand opsiyonel karesi artik yeni bir sokak elinin
            // sonucu (High Card, iki acik kart + sonuc satiri, aksiyon dugmeleri
            // temiz). Eskiden ilk Hi-Lo elinin aktif haliydi ve 05b/05g ile
            // neredeyse ayni kareyi uretiyordu (03~05b, 03~05g lint ERROR).
            if (!_shotStreetHand && panel != null && IsStreetTableOpen(panel) && panel.ActiveSession == null)
            {
                _shotStreetHand = true;
                yield return Capture("03_street_hand.png");
            }
            yield return CloseStreetTableCo(panel, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        // Sokak Hi-Lo elini gercek aksiyon dugmeleriyle oynar: gorunen karta
        // gore olasiligi yuksek yona basar; BAL18-01 ile 2. dogru tahmin
        // oturumu otomatik Cash Out ile kapatir (zorunlu 2 adim tavani).
        private static IEnumerator PlayStreetHandSmart(StreetPlayPanel streetPanel, string context)
        {
            for (int i = 0; i < 16; i++)
            {
                if (streetPanel == null || streetPanel.ActiveSession == null) yield break;
                Transform caughtNow = UiLookup.FindChild(streetPanel.transform, "CaughtPanel");
                if (caughtNow != null && caughtNow.gameObject.activeInHierarchy)
                {
                    ClickButtonNamed("CaughtContinueButton");
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield break;
                }
                Transform actionsRoot = UiLookup.FindChild(streetPanel.transform, "ActionsRoot");
                // r4: sokak oturumu StreetHiLoSession sarmalayicisidir; olasiliklar
                // ic oturumdan okunur (dogrudan cast null donup akilli secimi kapatirdi).
                var streetHilo = streetPanel.ActiveSession as StreetHiLoSession;
                var hilo = streetHilo != null ? streetHilo.Inner as HiLoSession
                    : streetPanel.ActiveSession as HiLoSession;
                Button chosen = null;
                if (hilo != null)
                {
                    var probs = hilo.CurrentProbabilities;
                    if (hilo.CorrectGuesses >= 2)
                    {
                        chosen = FindButtonContaining(actionsRoot, "Cash Out");
                    }
                    else if (probs.PHigh >= probs.PLow)
                    {
                        chosen = FindButtonContaining(actionsRoot, "Higher");
                    }
                    else
                    {
                        chosen = FindButtonContaining(actionsRoot, "Lower");
                    }
                }
                if (chosen == null) chosen = FindFirstActionButton(streetPanel.transform, null);
                if (chosen == null)
                {
                    // r5 tani: aksiyon kokunde aktif dugme yoksa panel genelinde ara + gunlukle.
                    chosen = FindButtonContaining(streetPanel.transform, "Higher")
                        ?? FindButtonContaining(streetPanel.transform, "Lower")
                        ?? FindButtonContaining(streetPanel.transform, "Cash out");
                    var dbg = new System.Text.StringBuilder();
                    dbg.Append("actionsRoot=").Append(actionsRoot != null ? actionsRoot.name + "(active=" + actionsRoot.gameObject.activeInHierarchy + ")" : "null");
                    int activeBtns = 0;
                    foreach (Button b in streetPanel.GetComponentsInChildren<Button>(true))
                    {
                        if (!b.gameObject.activeInHierarchy) continue;
                        activeBtns++;
                        if (activeBtns <= 8) dbg.Append(" |btn:").Append(ButtonLabel(b));
                    }
                    FileLog("smartplay[" + context + "] iter=" + i + " chosen=null activeButtons=" + activeBtns + " " + dbg);
                    if (chosen == null) yield break;
                }
                if (!SafeInvoke(chosen, context + " " + ButtonLabel(chosen))) yield break;
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        // Gercek tus yolunu (Keyboard.current) beslemek icin InputSystem'e
        // enjekte Space durumu kuyruga alinir; bir kare sonra birakilir.
        // r11 diag: sanal Escape (yerlestirme modunu iptal etmek icin; gercek tus YOK).
        private static IEnumerator PressEscapeKey()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
                FileLog("ESC: sanal klavye cihazi eklendi");
            }
            if (keyboard == null) { FileLog("ESC: klavye cihazi yok"); yield break; }
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator PressSpaceKey()
        {
            // Gercek donanim girdisi YOK: InputSystem test cihazi ile enjeksiyon.
            // Editor arka planda kosarken Keyboard.current null olabilir;
            // bu durumda sanal klavye cihazi eklenir.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
                FileLog("SPACE: Keyboard.current null -> sanal klavye cihazi eklendi");
            }
            if (keyboard == null)
            {
                FileLog("SPACE: klavye cihazi yok");
                yield break;
            }
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,
                new KeyboardState(Key.Space));
            // Basili durumu birkac kare tut: baski+birakma ayni karede kuyruga
            // girerse InputSystem net durumu uygulayip wasPressedThisFrame'i
            // hic uretmeyebilir (tur 3 kosu 1'de gozlendi).
            yield return null;
            yield return null;
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        // r6: hayalet onizleme icin sanal fareyi ekran merkezine al (gercek fare YOK).
        private static IEnumerator MoveVirtualMouseToCenter()
        {
            Mouse mouse = null;
            try
            {
                mouse = Mouse.current;
                if (mouse == null)
                {
                    mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
                    FileLog("MOUSE: Mouse.current null -> sanal fare cihazi eklendi");
                }
            }
            catch (Exception ex)
            {
                FileLog("MOUSE exception: " + ex.Message);
            }
            if (mouse == null) { FileLog("MOUSE: cihaz yok"); yield break; }
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var mouseState = new MouseState();
            mouseState.position = center;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, mouseState);
            yield return null;
            yield return null;
        }

        // r9 diag: sanal fareyi oransal konuma al (hayalet hucre kaydirmasi icin).
        private static IEnumerator MoveVirtualMouseToFraction(float fx, float fy)
        {
            Mouse mouse = null;
            try
            {
                mouse = Mouse.current;
                if (mouse == null) mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            }
            catch (Exception ex) { FileLog("MOUSE exception: " + ex.Message); }
            if (mouse == null) { FileLog("MOUSE: cihaz yok"); yield break; }
            var state = new MouseState();
            state.position = new Vector2(Screen.width * fx, Screen.height * fy);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            yield return null;
        }

        private static int CountPreviewSprites()
        {
            var view = FindInScene<LayeredCharacterView>();
            if (view == null) return 0;
            int count = 0;
            foreach (Image img in view.GetComponentsInChildren<Image>(true))
            {
                if (img.sprite != null && img.enabled && img.gameObject.activeInHierarchy) count++;
            }
            FileLog("preview images with sprite=" + count);
            return count;
        }

        private static bool OpenHostViaHud(MiniGamePlayerHost host)
        {
            bool clicked = ClickButtonNamed("MiniGameButton");
            if (clicked) return true;
            FileLog("BUGCTX MiniGameButton bulunamadi; host.Open() kestirmesi");
            if (host != null) host.Open();
            return host != null && host.IsOpen;
        }

        private static bool TryHandleDecisionCard()
        {
            var card = FindInScene<DecisionEventCard>();
            if (card == null || !card.gameObject.activeInHierarchy) return false;
            Button choice = card.GetComponentInChildren<Button>(true);
            // Ilk aktif secenek dugmesini bul.
            foreach (Button b in card.GetComponentsInChildren<Button>(true))
            {
                if (b.gameObject.activeInHierarchy && b.interactable) { choice = b; break; }
            }
            if (choice == null) return false;
            FileLog("decision event card: secenek tiklandi (" + ButtonLabel(choice) + ")");
            return SafeInvoke(choice, "decision card choice");
        }

        private static void DeleteStaleSaves()
        {
            List<string> files = ListSaveFiles();
            int deleted = 0;
            foreach (string rel in files)
            {
                string path = Application.persistentDataPath + rel;
                try { if (File.Exists(path)) { File.Delete(path); deleted++; } }
                catch (Exception ex) { FileLog("stale save delete err: " + ex.Message); }
            }
            FileLog("stale saves deleted=" + deleted + " (once: " + string.Join(", ", files) + ")");
        }

        private static Transform FindSlotCard(Transform slotsRoot, string cardName)
        {
            if (slotsRoot == null || string.IsNullOrEmpty(cardName)) return null;
            foreach (Transform t in slotsRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == cardName) return t;
            }
            return null;
        }

        private static Button FindSlotCardButton(Transform slotsRoot, string cardName, string buttonName)
        {
            Transform card = FindSlotCard(slotsRoot, cardName);
            return card != null ? UiLookup.FindComponent<Button>(card, buttonName) : null;
        }

        private static Button FindButtonContaining(Transform root, string text)
        {
            if (root == null) return null;
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                if (ButtonLabel(b).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) return b;
            }
            return null;
        }

        // PLAN v3 kartlari: ilk TMP rozet (TABLE vb.) oldugu icin ButtonLabel
        // kart adini vermez; tum TMP metinlerinde ara.
        private static Button FindButtonWithAnyText(Transform root, string text)
        {
            if (root == null) return null;
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                foreach (var tmp in b.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp.text != null && tmp.text.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                        return b;
                }
            }
            return null;
        }

        private static Button FindFirstChildButton(Transform root, string path)
        {
            if (root == null) return null;
            Transform child = UiLookup.FindChild(root, path);
            return child != null ? child.GetComponentInChildren<Button>(true) : null;
        }

        private static Button FindFirstActionButton(Transform root, string ignored)
        {
            if (root == null) return null;
            Transform actionsRoot = UiLookup.FindChild(root, "ActionsRoot");
            if (actionsRoot == null) return null;
            Button fallback = null;
            foreach (Button b in actionsRoot.GetComponentsInChildren<Button>(true))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                string label = ButtonLabel(b);
                if (label.IndexOf("[keyboard]", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (label.IndexOf("cash", StringComparison.OrdinalIgnoreCase) >= 0
                    || label.IndexOf("higher", StringComparison.OrdinalIgnoreCase) >= 0
                    || label.IndexOf("lower", StringComparison.OrdinalIgnoreCase) >= 0
                    || label.IndexOf("stand", StringComparison.OrdinalIgnoreCase) >= 0
                    || label.IndexOf("spin", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return b;
                }
                if (fallback == null) fallback = b;
            }
            return fallback;
        }
    }
}
#endif
