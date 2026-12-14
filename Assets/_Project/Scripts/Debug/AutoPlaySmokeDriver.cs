#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HouseEdge.SmokeTest
{
    /// <summary>
    /// Editoryal Play duman surucusu (yalniz UNITY_EDITOR): menuden baslatilir,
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

        private readonly List<string> _results = new List<string>();
        private int _failures;
        private bool _started;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (!UnityEditor.EditorPrefs.GetBool(PrefsKey, false)) return;
            UnityEditor.EditorPrefs.SetBool(PrefsKey, false);
            // Editor arka planda/odaksizken PlayerLoop'un duraklamamasi icin:
            // pencere odaklama/simülasyon YOK, akis kendi Update/coroutine
            // dongusuyle surulur (runInBackground = arka planda kare uret).
            Application.runInBackground = true;
            var obj = new GameObject("AutoPlaySmokeDriver");
            UnityEngine.Object.DontDestroyOnLoad(obj);
            obj.AddComponent<AutoPlaySmokeDriver>();
            FileLog("spawned");
        }

        private void OnEnable()
        {
            Application.runInBackground = true;
            if (_started) return;
            _started = true;
            FileLog("onenable, starting coroutine");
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
            yield return Capture("01_mainmenu.png");
            bool newGameOk = ClickButtonNamed("NewGameButton");
            Step("mainmenu NewGame click", newGameOk, "");

            // --- 2. Karakter yaratma ---
            yield return WaitFor(() => FindInScene<CharacterCreationPanel>() != null
                && FindInScene<CharacterCreationPanel>().gameObject.activeInHierarchy, 15f, "character panel open");
            var creationController = FindInScene<CharacterCreationController>();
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
            ClickButtonNamed("NextButton"); // Gorunum -> Kimlik
            yield return new WaitForSecondsRealtime(0.4f);
            bool idOk = SetInputNamedWithNotify("NameInput", "Smoke Tester")
                && SetInputNamedWithNotify("NicknameInput", "Smoke")
                && SetInputNamedWithNotify("VenueNameInput", "Smoke Club");
            if (!idOk && creationController != null)
            {
                FileLog("BUGCTX identity inputlari bulunamadi; controller kestirmesi");
                creationController.SetDisplayName("Smoke Tester");
                creationController.SetNickname("Smoke");
                creationController.SetVenueName("Smoke Club");
            }
            ClickButtonNamed("NextButton"); // Kimlik -> Ozellik
            yield return new WaitForSecondsRealtime(0.4f);
            // Ozellik adimi: gercek arti dugmeleri (2 puan Charisma'ya).
            bool plusOk = ClickButtonNamed("CharismaPlusButton") && ClickButtonNamed("CharismaPlusButton");
            if (!plusOk && creationController != null)
            {
                FileLog("BUGCTX CharismaPlusButton bulunamadi; TrySpendPoint kestirmesi");
                creationController.TrySpendPoint(PlayerAttributeKind.Charisma);
                creationController.TrySpendPoint(PlayerAttributeKind.Charisma);
            }
            ClickButtonNamed("NextButton"); // Ozellik -> Onay
            yield return new WaitForSecondsRealtime(0.4f);
            ClickButtonNamed("ConfirmButton");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Street", 20f, "street scene after confirm");

            // --- 3. Street: Hi-Lo eli + hile denemesi (+ gerekirse debug nakit) ---
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("03_street.png");
            // Gercek akis: sokak gecesini GameBootstrap.Start acar (F1). Burada
            // yalniz durumu gunlukleriz; OpenNight/BeginStreetNight cagrisi YOK.
            var nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            var streetCtrl = FindInScene<StreetNightController>();
            FileLog("street state: phase=" + (nightController != null && nightController.Flow != null && nightController.Flow.State != null
                ? nightController.Flow.State.CurrentPhase.ToString() : "?")
                + " mode=" + (nightController != null && nightController.Flow != null && nightController.Flow.State != null
                ? nightController.Flow.State.CurrentMode.ToString() : "?")
                + " isNightOpen=" + (nightController != null && nightController.IsNightOpen)
                + " streetConfigured=" + (streetCtrl != null && streetCtrl.IsConfigured));
            ClickButtonNamed("GameHiLoButton");
            SetInputNamed("BetInput", "50");
            ClickButtonNamed("StartHandButton");
            yield return new WaitForSecondsRealtime(0.8f);
            var streetPanel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            bool handStarted = streetPanel != null && streetPanel.ActiveSession != null;
            Step("street Hi-Lo hand started", handStarted, handStarted ? "" : "session null");
            // Hile dene (D-08): Cheat dugmesi + enjekte Space (zamanlama cubugu).
            if (handStarted)
            {
                bool cheatClicked = ClickButtonNamed("CheatButton");
                yield return new WaitForSecondsRealtime(0.7f);
                yield return PressSpaceKey();
                yield return new WaitForSecondsRealtime(0.8f);
                bool caughtPanel = false;
                if (streetPanel != null)
                {
                    Transform caught = UiLookup.FindChild(streetPanel.transform, "CaughtPanel");
                    caughtPanel = caught != null && caught.gameObject.activeInHierarchy;
                }
                if (caughtPanel)
                {
                    FileLog("street cheat outcome: CAUGHT panel gosterildi");
                    ClickButtonNamed("CaughtContinueButton");
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                else if (streetPanel.ActiveSession == null)
                {
                    FileLog("street cheat outcome: el hile ile cozuldu (session null)");
                }
                else
                {
                    FileLog("street cheat outcome: Space enjeksiyonu refleksi bitirmedi, normal aksiyonlarla devam");
                }
                Step("street cheat attempt", cheatClicked, "caught=" + caughtPanel);
            }
            for (int i = 0; i < 12 && handStarted; i++)
            {
                if (streetPanel == null || streetPanel.ActiveSession == null) break;
                // Yakalanma bandi aciksa once onu kapat.
                Transform caughtNow = UiLookup.FindChild(streetPanel.transform, "CaughtPanel");
                if (caughtNow != null && caughtNow.gameObject.activeInHierarchy)
                {
                    ClickButtonNamed("CaughtContinueButton");
                    yield return new WaitForSecondsRealtime(0.4f);
                    break;
                }
                Button action = FindFirstActionButton(streetPanel.transform, null);
                if (action == null) break;
                if (!SafeInvoke(action, "street action " + ButtonLabel(action))) break;
                yield return new WaitForSecondsRealtime(0.6f);
                if (streetPanel.ActiveSession == null) break;
            }
            if (!handStarted && streetCtrl != null)
            {
                // Shortcut: dogrudan oturum dene ve nedeni gunluge dusur.
                bool ok = streetCtrl.TryStartSession(GameKind.HiLo, 50, out IMiniGameSession directSession, out string reason);
                FileLog("BUGCTX direct TryStartSession ok=" + ok + " reason=" + reason);
                if (ok && directSession != null)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        MiniGameAction chosen = null;
                        var actions = directSession.AvailableActions;
                        if (actions != null)
                        {
                            for (int a = 0; a < actions.Count; a++)
                            {
                                if (actions[a] != null && actions[a].Enabled && !actions[a].RequiresKeyboard)
                                {
                                    chosen = new MiniGameAction { ActionId = actions[a].ActionId };
                                    break;
                                }
                            }
                        }
                        if (chosen == null) break;
                        var res = streetCtrl.ResolveStreetHand(GameKind.HiLo, directSession, chosen);
                        FileLog("BUGCTX direct hand action=" + chosen.ActionId + " result=" + (res != null ? res.Outcome.ToString() : "null"));
                        yield return new WaitForSecondsRealtime(0.4f);
                        if (directSession.State == MiniGameSessionState.Resolved) break;
                    }
                }
            }
            // Gorev izni: yalniz gerekirse debug nakit. Baslangic nakdi $200 ve
            // tek Hi-Lo eli, CityMap acma baraji ($500) + ilk mekan ($1,500) +
            // Hi-Lo masasi ($400) icin yetmez; nakit yetersizse EndNight'tan
            // ONCE tamamlanir (acma hesabi CompleteStreetNight'ta yapilir).
            GameSession session0 = GameSession.Instance;
            int cashBeforeCheat = CashOf(session0);
            if (cashBeforeCheat < 2500)
            {
                if (session0 != null && session0.State != null && session0.ResourceEffects != null)
                {
                    session0.ResourceEffects.ApplyDelta(session0.State, ResourceKind.Cash, 3000);
                }
                FileLog("DEBUGCASH applied: cash " + cashBeforeCheat + " -> " + CashOf(session0)
                    + " (CityMap baraji + mekan + masa icin gorev izinli tamamlama)");
                Step("debug cash cheat (needed)", CashOf(session0) >= cashBeforeCheat + 3000,
                    "cash " + cashBeforeCheat + " -> " + CashOf(session0));
            }
            else
            {
                FileLog("DEBUGCASH not needed: cash=" + cashBeforeCheat);
                Step("debug cash cheat (needed)", true, "cash sufficient: " + cashBeforeCheat);
            }
            ClickButtonNamed("EndNightButton");
            yield return WaitFor(() => ReportVisible(), 8f, "street night report");
            if (!ReportVisible() && streetCtrl != null)
            {
                // Shortcut: dogrudan geciyi kapat.
                var directReport = streetCtrl.CompleteNight();
                FileLog("BUGCTX direct CompleteNight=" + (directReport != null));
                if (directReport != null && nightController != null) nightController.CompleteStreetNight(directReport);
                yield return WaitFor(() => ReportVisible(), 5f, "street night report (direct)");
            }
            if (ReportVisible())
            {
                yield return Capture("03b_street_report.png");
                List<string> streetSaves = ListSaveFiles();
                Step("street autosave after street night", streetSaves.Count > 0,
                    string.Join(", ", streetSaves));
                ClickButtonIn(FindInScene<NightReportPanel>() != null
                    ? FindInScene<NightReportPanel>().transform : null, "ContinueButton");
            }
            else
            {
                FileLog("BUGCTX street report panel gosterilmedi; SceneFlow.LoadCityMap kestirmesi");
                SceneFlow.LoadCityMap();
            }
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 12f, "citymap scene");
            if (SceneManager.GetActiveScene().name != "CityMap")
            {
                FileLog("BUGCTX CityMap'e gidilemedi; kestirme tekrar");
                SceneFlow.LoadCityMap();
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap", 8f, "citymap scene (shortcut)");
            }

            // --- 4. CityMap: ilk mekânı al ---
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("04_citymap.png");
            var cityMapPanel = FindAnyObjectByType<CityMapPanel>(FindObjectsInactive.Include);
            Button venueButton = null;
            if (cityMapPanel != null)
            {
                Transform venuesRoot = UiLookup.FindChild(cityMapPanel.transform, "VenuesRoot");
                if (venuesRoot != null) venueButton = venuesRoot.GetComponentInChildren<Button>(true);
            }
            bool venueClicked = venueButton != null;
            if (venueClicked) venueButton.onClick.Invoke();
            Step("citymap first venue click", venueClicked, venueClicked ? ButtonLabel(venueButton) : "no venue button");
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

            // --- 5. Venue Plan: eşya + personel + tadilat ---
            var planPanel = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            Button hiloButton = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Hi-Lo Table");
            bool hiloClicked = hiloButton != null;
            if (hiloClicked) hiloButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
            GameSession session1 = GameSession.Instance;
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

            ClickButtonNamed("RefreshCandidatesButton");
            yield return new WaitForSecondsRealtime(0.8f);
            Button candidate = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Dealer")
                ?? FindFirstChildButton(planPanel != null ? planPanel.transform : null, "StaffSection/CandidateButtonsRoot");
            bool hired = candidate != null;
            if (hired) candidate.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            int staffCount = session1 != null && session1.State != null && session1.State.Staff != null
                ? session1.State.Staff.Count : -1;
            Step("venue hire staff", hired && staffCount > 0, "staff=" + staffCount);
            if (staffCount == 0)
            {
                var sm = FindInScene<StaffManager>();
                if (sm != null && session1 != null && session1.State != null && session1.State.PendingCandidates.Count > 0)
                {
                    string cid = session1.State.PendingCandidates[0].CandidateId;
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

            Button renovation = FindButtonContaining(planPanel != null ? planPanel.transform : null, "Trash")
                ?? FindFirstChildButton(planPanel != null ? planPanel.transform : null, "BuildSection/RenovationButtonsRoot");
            bool renovated = renovation != null;
            if (renovated) renovation.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Step("venue renovation click", renovated, renovated ? ButtonLabel(renovation) : "no renovation button");
            yield return Capture("05_venue_plan.png");

            // --- 6. Geceyi ac (gercek dugme), HUD hiz/duraklatma + Space, mini oyunlar ---
            ClickButtonNamed("OpenNightButton");
            yield return new WaitForSecondsRealtime(1f);
            var nc = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            bool nightOpened = nc != null && nc.IsNightOpen;
            FileLog("venue night opened=" + nightOpened + " phase="
                + (nc != null && nc.Flow != null && nc.Flow.State != null ? nc.Flow.State.CurrentPhase.ToString() : "?"));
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
            var instantBar = FindInScene<InstantEventBar>();
            FileLog("instant event bar active="
                + (instantBar != null && instantBar.gameObject.activeInHierarchy));

            // --- 6b. Mini oyun: HUD "masaya otur" dugmesiyle ac (gercek akis) ---
            var host = FindInScene<MiniGamePlayerHost>();
            bool hostOpened = OpenHostViaHud(host);
            yield return new WaitForSecondsRealtime(0.6f);
            if (host != null) hostOpened = hostOpened || host.IsOpen;
            bool hiloOk = false;
            if (host != null && host.IsOpen)
            {
                ClickButtonIn(host.transform, "KindHiLoButton");
                SetInputIn(host.transform, "BetInput", "25");
                ClickButtonIn(host.transform, "StartButton");
                yield return new WaitForSecondsRealtime(0.8f);
                hiloOk = host.ActiveSession != null;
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
                "hostOpen=" + hostOpened + " session=" + (host != null && host.ActiveSession != null));
            if (host != null) yield return Capture("08_minigame_hilo.png");
            if (host != null)
            {
                if (!ClickButtonIn(host.transform, "CloseButton")) host.Close();
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // --- 6c. Mini oyun: rulet ---
            bool rouletteOk = false;
            bool hostReopened = false;
            if (host != null)
            {
                hostReopened = OpenHostViaHud(host);
                yield return new WaitForSecondsRealtime(0.6f);
                if (host.IsOpen) hostReopened = true;
                if (host.IsOpen)
                {
                    ClickButtonIn(host.transform, "KindRouletteButton");
                    SetInputIn(host.transform, "BetInput", "25");
                    SetInputIn(host.transform, "RouletteBetInput", "red");
                    ClickButtonIn(host.transform, "StartButton");
                    yield return new WaitForSecondsRealtime(0.8f);
                    rouletteOk = host.ActiveSession != null;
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
            Step("venue minigame Roulette opened", hostReopened && rouletteOk,
                "hostOpen=" + hostReopened + " session=" + (host != null && host.ActiveSession != null));
            if (host != null) yield return Capture("08b_minigame_roulette.png");
            if (host != null)
            {
                if (!ClickButtonIn(host.transform, "CloseButton")) host.Close();
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // --- 7. Gece raporu ---
            bool reportShown = false;
            float waited = 0f;
            while (waited < 90f)
            {
                if (ReportVisible()) { reportShown = true; break; }
                // Karar karti acilirsa ilk secenegi gercek dugmeyle uygula.
                TryHandleDecisionCard();
                yield return new WaitForSecondsRealtime(0.5f);
                waited += 0.5f;
            }
            Step("venue night report shown", reportShown, "waited=" + waited + "s");
            if (!reportShown)
            {
                // Shortcut: uydurma raporla paneli goster (screenshot icin), sonra devam et.
                FileLog("BUGCTX gece raporu organik gosterilmedi; uydurma rapor kestirmesi");
                var rp2 = FindInScene<NightReportPanel>();
                var fake = new NightReport();
                fake.NightNumber = session1 != null && session1.State != null ? session1.State.NightNumber : 1;
                fake.CustomersServed = 12;
                fake.TotalBet = 600;
                fake.GrossGamingRevenue = 480;
                fake.DrinkRevenue = 35;
                fake.NetProfit = 120;
                fake.CashAfter = CashOf(session1);
                if (rp2 != null) rp2.Show(fake);
                yield return new WaitForSecondsRealtime(0.6f);
                reportShown = ReportVisible();
                Step("venue night report shown (shortcut)", reportShown, "");
            }
            if (reportShown)
            {
                var rp = FindInScene<NightReportPanel>();
                Step("report body present", rp != null && !string.IsNullOrEmpty(rp.LastBodyText),
                    rp != null ? FirstLine(rp.LastBodyText) : "no panel");
                yield return Capture("07_night_report.png");
                ClickButtonIn(rp != null ? rp.transform : null, "ContinueButton");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue"
                    && GameSession.Instance != null && GameSession.Instance.State != null
                    && GameSession.Instance.State.CurrentPhase == NightPhase.Plan, 25f, "next night plan phase");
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
            yield return Capture("09_continue.png");
            var menu = FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            Button continueButton = FindButtonNamed("ContinueButton");
            bool continueOk = menu != null && menu.HasSave && continueButton != null && continueButton.interactable;
            Step("main menu Continue available", continueOk,
                continueButton != null ? "interactable=" + continueButton.interactable : "button missing");
            if (continueOk) continueButton.onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name != "MainMenu", 20f, "continue loads game scene");
            Step("continue loaded scene", SceneManager.GetActiveScene().name != "MainMenu",
                "scene=" + SceneManager.GetActiveScene().name);

            // --- Özet ---
            UnityEngine.Debug.Log("[AutoPlaySmoke] ===== OZET: " + _results.Count + " adim, hata=" + _failures + " =====");
            for (int i = 0; i < _results.Count; i++) UnityEngine.Debug.Log("[AutoPlaySmoke] " + _results[i]);
            yield return new WaitForSecondsRealtime(1f);
            UnityEditor.EditorApplication.isPlaying = false;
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
            Canvas canvas = FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            Camera cam = Camera.main;
            if (canvas == null || cam == null)
            {
                FileLog("capture skip (canvas/camera yok): " + fileName);
                yield break;
            }

            RenderMode prevMode = canvas.renderMode;
            Camera prevCanvasCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;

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
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCanvasCam;
            canvas.planeDistance = prevPlane;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            rt.Release();
            Destroy(rt);
            Step("screenshot " + fileName, File.Exists(path), path);
        }

        private void Step(string name, bool passed, string detail)
        {
            if (!passed) _failures++;
            string line = (passed ? "PASS " : "FAIL ") + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail);
            _results.Add(line);
            UnityEngine.Debug.Log("[AutoPlaySmoke] " + line);
            FileLog(line);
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

        private static bool ClickButtonNamed(string objectName)
        {
            Button b = FindButtonNamed(objectName);
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
        }

        // Aksiyon dugmesi tiklari oyun kodunda istisna firlatirsa surucunun
        // coroutine'i olmesin (RAPORLA-VE-GEC): istisna gunluklenir, false donulur.
        private static bool SafeInvoke(Button button, string context)
        {
            if (button == null) return false;
            try
            {
                button.onClick.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                FileLog("BUGCTX action invoke exception [" + context + "]: " + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }

        private static bool ClickButtonIn(Transform root, string objectName)
        {
            if (root == null) return false;
            Button b = UiLookup.FindComponent<Button>(root, objectName);
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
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

        // Gercek tus yolunu (Keyboard.current) beslemek icin InputSystem'e
        // enjekte Space durumu kuyruga alinir; bir kare sonra birakilir.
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
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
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
