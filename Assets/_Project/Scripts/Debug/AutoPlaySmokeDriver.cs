#if UNITY_EDITOR
using System;
using System.Collections;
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
            StreetPlayPanel streetPanel = null;
            bool reached500 = false;
            int nightsUsed = 0;
            string economyTrail = "";
            const int organicTargetCash = 1500;
            const int maxOrganicNights = 8;
            for (int night = 1; night <= maxOrganicNights && !reached500; night++)
            {
                nightsUsed = night;
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Street", 15f, "street scene night " + night);
                yield return new WaitForSecondsRealtime(1f);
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
                    if (streetCtrl != null && streetCtrl.Flow != null
                        && GameSession.Instance != null && GameSession.Instance.State != null)
                    {
                        int cap = streetCtrl.Flow.GetMaxBet(GameSession.Instance.State);
                        if (cap > 0 && bet > cap) bet = cap;
                        string why;
                        if (!streetCtrl.Flow.CanPlayGame(GameSession.Instance.State, GameKind.HiLo, bet, out why))
                            FileLog("street CanPlayGame night=" + night + " hand=" + hand + " bet=" + bet + " cap=" + cap + " why=" + why);
                    }
                    // UX-B: noktaya tıklanır, bahis serbest kutu yerine fiş rayıyla ayarlanır (H-08).
                    ClickButtonNamed("HiLoSpot");
                    streetPanel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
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
                    ClickButtonNamed("StartHandButton");
                    yield return new WaitForSecondsRealtime(0.8f);
                    bool handStarted = streetPanel != null && streetPanel.ActiveSession != null;
                    if (night == 1 && hand == 1)
                    {
                        Step("street Hi-Lo hand started", handStarted, handStarted ? "" : "session null");
                        yield return Capture("03_street_hand.png");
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
                    yield return PlayStreetHandSmart(streetPanel, "street night" + night + " hand" + hand);
                    FileLog("street hand done night=" + night + " hand=" + hand + " cash=" + CashOf(GameSession.Instance));
                }
                int cashAfterHands = CashOf(GameSession.Instance);
                economyTrail += " night" + night + "(start=" + cashAtNightStart + ",hands=" + handsThisNight + ",after=" + cashAfterHands + ");";
                FileLog("ECONOMY street night " + night + " hands done: startCash=" + cashAtNightStart
                    + " afterHandsCash=" + cashAfterHands + " hands=" + handsThisNight
                    + " " + DebtSummary(GameSession.Instance));
                ClickButtonNamed("EndNightButton");
                yield return WaitFor(() => ReportVisible(), 8f, "street night report night " + night);
                if (!ReportVisible() && streetCtrl != null)
                {
                    // Shortcut: dogrudan geciyi kapat.
                    var directReport = streetCtrl.CompleteNight();
                    FileLog("BUGCTX direct CompleteNight=" + (directReport != null));
                    if (directReport != null && nightController != null) nightController.CompleteStreetNight(directReport);
                    yield return WaitFor(() => ReportVisible(), 5f, "street night report night " + night + " (direct)");
                }
                if (ReportVisible())
                {
                    if (night == 1)
                    {
                        yield return Capture("03b_street_report.png");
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
                if (SceneManager.GetActiveScene().name == "CityMap" || cashAfterNight >= organicTargetCash)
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
            Step("street organic reach $1500", reached500,
                "nights=" + nightsUsed + " cash=" + CashOf(GameSession.Instance) + " trail:" + economyTrail);
            FileLog("ECONOMY street organic summary: reached500=" + reached500 + " nightsUsed=" + nightsUsed
                + " finalCash=" + CashOf(GameSession.Instance) + " trail:" + economyTrail);
            // Bloklanma kestirmesi (yalnizca gerekliyse): 8 gecede $1,500'e
            // ulasilamadiysa ya da ilk mekan ($1,500) + Hi-Lo masasi ($400) icin
            // kasa yetersizse debug nakitle $3,000'a tamamla ve devam et.
            {
                GameSession sTop = GameSession.Instance;
                int cashTop = CashOf(sTop);
                if (sTop != null && sTop.State != null && cashTop < 3000
                    && SceneManager.GetActiveScene().name != "CareerSummary")
                {
                    int delta = 3000 - cashTop;
                    if (sTop.ResourceEffects != null)
                    {
                        sTop.ResourceEffects.ApplyDelta(sTop.State, ResourceKind.Cash, delta);
                    }
                    FileLog("DEBUGCASH top-up: cash " + cashTop + " -> " + CashOf(sTop)
                        + " (ekonomi/bloklanma kestirmesi; organik kosu ustte gunluklu)");
                    Step("debug cash top-up (blocked/economy)", CashOf(sTop) >= 3000,
                        "cash " + cashTop + " -> " + CashOf(sTop));
                    if (SceneManager.GetActiveScene().name == "Street")
                    {
                        // Esik bayragi gece kapanisinda islenir: top-up sonrasi bir
                        // gece kapatip Continue ile CityMap'e gec.
                        streetCtrl = FindInScene<StreetNightController>();
                        if (streetCtrl != null && !streetCtrl.IsNightBegun)
                        {
                            FileLog("BUGCTX street night begun degil; BeginStreetNight kestirmesi (top-up sonrasi kapanis icin)");
                            streetCtrl.BeginStreetNight();
                        }
                        ClickButtonNamed("EndNightButton");
                        yield return WaitFor(() => ReportVisible(), 8f, "street night report after top-up");
                        if (ReportVisible())
                        {
                            ClickButtonIn(FindInScene<NightReportPanel>() != null
                                ? FindInScene<NightReportPanel>().transform : null, "ContinueButton");
                        }
                        yield return WaitFor(() => SceneManager.GetActiveScene().name == "CityMap" || SceneManager.GetActiveScene().name == "Street", 15f, "citymap after top-up night");
                    }
                }
                else
                {
                    FileLog("DEBUGCASH top-up gerekmedi: cash=" + cashTop);
                }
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

            // Krupiye (Dealer) adayi bulana kadar en fazla 3 kez tazele; yoksa
            // ilk adayi ise al ve bunu gunluge dusur.
            Button candidate = null;
            for (int attempt = 0; attempt < 5 && candidate == null; attempt++)
            {
                ClickButtonNamed("RefreshCandidatesButton");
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
            if (hired) candidate.onClick.Invoke();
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

            bool trashClicked = ClickButtonNamed("CleanTrashButton");
            yield return new WaitForSecondsRealtime(0.6f);
            Step("venue clean trash click", trashClicked, "placements=" + CountPlacements(session1));

            // Tadilat dugmesi yalnizca RenovationButtonsRoot icinde aranir;
            // tum panelde "Trash" aramak sabit CleanTrashButton'a isabet eder.
            Transform renovationRoot = planPanel != null
                ? UiLookup.FindChild(planPanel.transform, "BuildSection/RenovationButtonsRoot") : null;
            Button renovation = renovationRoot != null ? renovationRoot.GetComponentInChildren<Button>(true) : null;
            bool renovated = renovation != null;
            if (renovated) renovation.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Step("venue renovation click", renovated, renovated ? ButtonLabel(renovation) : "no renovation button");
            yield return Capture("05_venue_plan_placed.png");

            // --- 6. Geceyi ac (gercek dugme), HUD hiz/duraklatma + Space, mini oyunlar ---
            int cashBeforeVenueNight = CashOf(session1);
            FileLog("ECONOMY venue night1 start cash=" + cashBeforeVenueNight);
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

            // --- 6a. Anlik olay ikonu: gece akarken ikonu bekle, once ekran
            // goruntusu al, sonra gercek ikon dugmesine tikla. Ikon spawn'i
            // zarla (%35/roll) oldugu icin sinirlari vardir; cikmazsa RAPORLA-VE-GEC.
            bool instantOk = false;
            string instantLabel = "";
            float instantWaited = 0f;
            int instantIconsSeen = 0;
            while (instantWaited < 35f)
            {
                instantBar = FindInScene<InstantEventBar>();
                TryHandleDecisionCard();
                if (instantBar != null)
                {
                    instantIconsSeen = instantBar.VisibleIconCount;
                    if (instantIconsSeen > 0)
                    {
                        yield return Capture("06b_instant_event.png");
                        Transform iconsRoot = UiLookup.FindChild(instantBar.transform, "IconsRoot");
                        Button icon = iconsRoot != null ? iconsRoot.GetComponentInChildren<Button>(true) : null;
                        instantLabel = icon != null ? ButtonLabel(icon) : "";
                        instantOk = icon != null && SafeInvoke(icon, "instant event icon");
                        yield return new WaitForSecondsRealtime(0.6f);
                        break;
                    }
                }
                if (ReportVisible()) break;
                yield return new WaitForSecondsRealtime(0.25f);
                instantWaited += 0.25f;
            }
            Step("instant event icon clicked", instantOk,
                "label=" + instantLabel + " waited=" + instantWaited + "s icons=" + instantIconsSeen);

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
            if (host != null) yield return Capture("08_minigame.png");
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
                yield return Capture("07_night_report.png");
                ClickButtonIn(rp != null ? rp.transform : null, "ContinueButton");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "Venue"
                    && GameSession.Instance != null && GameSession.Instance.State != null
                    && GameSession.Instance.State.CurrentPhase == NightPhase.Plan, 25f, "next night plan phase");
                FileLog("second night reached: nightNumber="
                    + (GameSession.Instance != null && GameSession.Instance.State != null
                        ? GameSession.Instance.State.NightNumber.ToString() : "?")
                    + " cash=" + CashOf(GameSession.Instance));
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

        // Sokak Hi-Lo elini gercek aksiyon dugmeleriyle oynar: gorunen karta
        // gore olasiligi yuksek yona basar, 2 dogru tahmin sonrasi Cash Out yapar
        // (debug nakit/kestirme degil; oyuncunun karti goren dugme secimi).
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
                if (chosen == null) yield break;
                if (!SafeInvoke(chosen, context + " " + ButtonLabel(chosen))) yield break;
                yield return new WaitForSecondsRealtime(0.5f);
            }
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
            // Basili durumu birkac kare tut: baski+birakma ayni karede kuyruga
            // girerse InputSystem net durumu uygulayip wasPressedThisFrame'i
            // hic uretmeyebilir (tur 3 kosu 1'de gozlendi).
            yield return null;
            yield return null;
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
