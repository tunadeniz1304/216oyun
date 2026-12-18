using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Kara Necmi ogretici adimlarini ilerleten olaylar (UX-D / H-15).
    /// Metin anahtarlari content/tutorial/necmi_steps.json ile bire bir gider;
    /// varsayilan adimlar bu katalogda tutulur, JSON ayni semayla ezebilir.
    /// </summary>
    public enum TutorialTrigger
    {
        None = 0,
        StreetOpened = 1,
        GameSelected = 2,
        BetPlaced = 3,
        CheatAttempted = 4,
        NightEnded = 5,
        CityMapGoalReached = 6,
        CityMapOpened = 7,
        VenueOwned = 8,
        TableAndDealerReady = 9,
        VenueNightOpened = 10,
        ReportShown = 11,
        ManualNext = 12
    }

    [Serializable]
    public class NecmiTutorialStep
    {
        public string Id = "";
        public TutorialTrigger Trigger = TutorialTrigger.None;
        /// <summary>chr_kara_necmi_portrait_* sprite anahtari (neutral/teasing/serious).</summary>
        public string PortraitId = "chr_kara_necmi_portrait_neutral";
        public string TextEn = "";
        public string HintEn = "";
        /// <summary>"Got it" dugmesiyle gecilebiliyorsa true (welcome/read_report).</summary>
        public bool AllowManualNext = false;
    }

    /// <summary>
    /// Kara Necmi diyalog katalogu: varsayilan Ingilizce adimlar (D-18) ve
    /// content/tutorial/necmi_steps.json semasiyla ayni JSON ayristiricisi.
    /// Saf katman: Unity bagimliligi yok, EditMode'da dogrudan test edilir.
    /// </summary>
    public static class NecmiDialogueCatalog
    {
        public const string NeutralPortraitId = "chr_kara_necmi_portrait_neutral";
        public const string TeasingPortraitId = "chr_kara_necmi_portrait_teasing";
        public const string SeriousPortraitId = "chr_kara_necmi_portrait_serious";

        public static List<NecmiTutorialStep> CreateDefaultSteps()
        {
            return new List<NecmiTutorialStep>
            {
                Step("welcome", TutorialTrigger.ManualNext, NeutralPortraitId, true,
                    "Welcome to the wet end of the harbor, kid. I'm Kara Necmi. Around here, luck finds the brave — and the quick.",
                    "Press GOT IT, then pick a street game."),
                Step("pick_spot", TutorialTrigger.GameSelected, TeasingPortraitId, false,
                    "See those corners? High card, Hi-Lo, Barbut, shells. Pick one and step up like you own the pavement.",
                    "Click a street game, then set your bet."),
                Step("place_bet", TutorialTrigger.BetPlaced, NeutralPortraitId, false,
                    "Good. Now the part where money gets brave. Set a bet you can afford to lose — small bets keep you in tonight's story.",
                    "Type a bet and press Start hand."),
                Step("cheat_space", TutorialTrigger.CheatAttempted, SeriousPortraitId, false,
                    "Now the harbor trick: during a hand, hit Cheat and tap Space when the marker hits the zone. Clean hands pay less. Dirty hands pay rent — if you aren't caught.",
                    "Start a hand, press Cheat, then Space in the zone."),
                Step("end_night", TutorialTrigger.NightEnded, NeutralPortraitId, false,
                    "Enough for one lesson. End the night and see what the corner taught your wallet.",
                    "Press End night when you're done playing."),
                Step("chase_500", TutorialTrigger.CityMapGoalReached, SeriousPortraitId, false,
                    "Here's the ladder, kid: reach $500 and the city map cracks open. Not glory yet — a door. Doors matter.",
                    "Keep playing the street corners until your cash reaches $500."),
                Step("open_map", TutorialTrigger.CityMapOpened, TeasingPortraitId, false,
                    "There it is — the whole dirty city on one sheet. Harbor, Market, Seaside. Pick a neighborhood with room to dream.",
                    "Tap a neighborhood pin on the city map."),
                Step("get_venue", TutorialTrigger.VenueOwned, NeutralPortraitId, false,
                    "Buy a place and you're no longer a rumor on the corner. You're a landlord of bad decisions. Congratulations.",
                    "Select a for-sale venue, check the price, then press Buy."),
                Step("table_and_dealer", TutorialTrigger.TableAndDealerReady, SeriousPortraitId, false,
                    "A venue without a table is just a damp room with opinions. Place a game table, then put a dealer on it before you open.",
                    "In Plan: place a table and assign a dealer to it."),
                Step("open_night", TutorialTrigger.VenueNightOpened, TeasingPortraitId, false,
                    "Now we play landlord. Open the night, watch the money walk in... and try not to smile like a shark.",
                    "Press Open the night in the Plan panel."),
                Step("read_report", TutorialTrigger.ReportShown, NeutralPortraitId, true,
                    "Last lesson: read the report. Every dollar tells you who fed you and who nicked you. Now go make the harbor rich — starting with yourself.",
                    "Skim the night report, then press GOT IT.")
            };
        }

        private static NecmiTutorialStep Step(string id, TutorialTrigger trigger, string portraitId,
            bool allowManualNext, string textEn, string hintEn)
        {
            return new NecmiTutorialStep
            {
                Id = id,
                Trigger = trigger,
                PortraitId = portraitId,
                AllowManualNext = allowManualNext,
                TextEn = textEn,
                HintEn = hintEn
            };
        }

        public static TutorialTrigger ParseTrigger(string value)
        {
            switch ((value ?? "").Trim())
            {
                case "street_opened": return TutorialTrigger.StreetOpened;
                case "game_selected": return TutorialTrigger.GameSelected;
                case "bet_placed": return TutorialTrigger.BetPlaced;
                case "cheat_attempted": return TutorialTrigger.CheatAttempted;
                case "night_ended": return TutorialTrigger.NightEnded;
                case "city_map_goal": return TutorialTrigger.CityMapGoalReached;
                case "city_map_opened": return TutorialTrigger.CityMapOpened;
                case "venue_owned": return TutorialTrigger.VenueOwned;
                case "table_and_dealer_ready": return TutorialTrigger.TableAndDealerReady;
                case "venue_night_opened": return TutorialTrigger.VenueNightOpened;
                case "report_shown": return TutorialTrigger.ReportShown;
                case "manual_next": return TutorialTrigger.ManualNext;
                default: return TutorialTrigger.None;
            }
        }

        public static string TriggerKey(TutorialTrigger trigger)
        {
            switch (trigger)
            {
                case TutorialTrigger.StreetOpened: return "street_opened";
                case TutorialTrigger.GameSelected: return "game_selected";
                case TutorialTrigger.BetPlaced: return "bet_placed";
                case TutorialTrigger.CheatAttempted: return "cheat_attempted";
                case TutorialTrigger.NightEnded: return "night_ended";
                case TutorialTrigger.CityMapGoalReached: return "city_map_goal";
                case TutorialTrigger.CityMapOpened: return "city_map_opened";
                case TutorialTrigger.VenueOwned: return "venue_owned";
                case TutorialTrigger.TableAndDealerReady: return "table_and_dealer_ready";
                case TutorialTrigger.VenueNightOpened: return "venue_night_opened";
                case TutorialTrigger.ReportShown: return "report_shown";
                case TutorialTrigger.ManualNext: return "manual_next";
                default: return "none";
            }
        }

        /// <summary>
        /// {"steps":[{id,trigger,portrait_id,text_en,hint_en,allow_manual_next}]}
        /// semasini ayristirir (content/tutorial/necmi_steps.json). Bos/hatali
        /// girdi false doner; cagiran varsayilan adimlara duser.
        /// </summary>
        public static bool TryParseSteps(string json, out List<NecmiTutorialStep> steps, out string error)
        {
            steps = new List<NecmiTutorialStep>();
            error = "";
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "tutorial_json_empty";
                return false;
            }
            EventsJsonParseResult parsed = EventsJsonParser.Parse(json);
            if (!parsed.Success || parsed.Root == null)
            {
                error = parsed.Errors.Count > 0 ? parsed.Errors[0] : "tutorial_json_invalid";
                return false;
            }
            EventsJsonValue array = parsed.Root.Get("steps");
            if (array == null && parsed.Root.Kind == EventsJsonKind.Array)
            {
                array = parsed.Root;
            }
            if (array == null || array.Kind != EventsJsonKind.Array || array.ArrayValue.Count == 0)
            {
                error = "tutorial_steps_missing";
                return false;
            }
            for (int i = 0; i < array.ArrayValue.Count; i++)
            {
                EventsJsonValue item = array.ArrayValue[i];
                if (item == null || item.Kind != EventsJsonKind.Object)
                {
                    error = "tutorial_step_invalid";
                    steps = new List<NecmiTutorialStep>();
                    return false;
                }
                string id = item.Get("id") != null ? item.Get("id").AsString("") : "";
                string text = item.Get("text_en") != null ? item.Get("text_en").AsString("") : "";
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(text))
                {
                    error = "tutorial_step_incomplete";
                    steps = new List<NecmiTutorialStep>();
                    return false;
                }
                steps.Add(new NecmiTutorialStep
                {
                    Id = id,
                    Trigger = ParseTrigger(item.Get("trigger") != null ? item.Get("trigger").AsString("") : ""),
                    PortraitId = item.Get("portrait_id") != null
                        ? item.Get("portrait_id").AsString(NeutralPortraitId) : NeutralPortraitId,
                    TextEn = text,
                    HintEn = item.Get("hint_en") != null ? item.Get("hint_en").AsString("") : "",
                    AllowManualNext = item.Get("allow_manual_next") != null
                        && item.Get("allow_manual_next").AsBool(false)
                });
            }
            return steps.Count > 0;
        }
    }

    /// <summary>
    /// Kara Necmi ogretici durum makinesi (UX-D). Her adim yalniz kendi
    /// tetikleyicisiyle ilerler; ilerleme GameState bayraklarina yazilir
    /// (tutorial_done / tutorial_skipped / tutorial_disabled / tutorial_step)
    /// ve kayitta kalir. Panel bagimliligi yoktur: controller GameSession /
    /// NightFlow olaylarini ve GameState anlik goruntulerini buraya besler.
    /// </summary>
    public class NecmiTutorialSession
    {
        public const string DoneFlagKey = "tutorial_done";
        public const string SkippedFlagKey = "tutorial_skipped";
        public const string DisabledFlagKey = "tutorial_disabled";
        public const string StepFlagKey = "tutorial_step";

        private readonly List<NecmiTutorialStep> _steps;
        private int _index;
        private bool _skipped;
        private bool _baselineCaptured;
        private int _baselineCheats;
        private int _baselineCaught;
        private int _enteredNight;

        public event Action Changed;

        public NecmiTutorialSession(IReadOnlyList<NecmiTutorialStep> steps, int startIndex = 0)
        {
            _steps = steps != null ? new List<NecmiTutorialStep>(steps) : NecmiDialogueCatalog.CreateDefaultSteps();
            _index = startIndex < 0 ? 0 : (startIndex > _steps.Count ? _steps.Count : startIndex);
        }

        public IReadOnlyList<NecmiTutorialStep> Steps { get { return _steps; } }
        public int StepIndex { get { return _index; } }
        public bool IsSkipped { get { return _skipped; } }
        public bool IsComplete { get { return _skipped || _index >= _steps.Count; } }

        public NecmiTutorialStep CurrentStep
        {
            get { return IsComplete || _steps.Count == 0 ? null : _steps[_index]; }
        }

        /// <summary>Su anki adimin tetikleyicisi geldiyse bir adim ilerler.</summary>
        public bool TryAdvance(TutorialTrigger trigger)
        {
            if (IsComplete) return false;
            NecmiTutorialStep current = CurrentStep;
            if (current == null) return false;
            if (trigger == TutorialTrigger.ManualNext)
            {
                if (!current.AllowManualNext) return false;
            }
            else if (current.Trigger != trigger)
            {
                return false;
            }
            _index++;
            _baselineCaptured = false;
            RaiseChanged();
            return true;
        }

        public bool AdvanceManually()
        {
            return TryAdvance(TutorialTrigger.ManualNext);
        }

        /// <summary>"Skip tutorial": ogretici kalici olarak kapanir.</summary>
        public void Skip()
        {
            if (IsComplete) return;
            _skipped = true;
            _index = _steps.Count;
            RaiseChanged();
        }

        /// <summary>
        /// GameState anlik goruntusunden dogrudan kanitlanabilen gecisleri
        /// degerlendirir (el oynandi, $500 asildi, harita acildi, mekan/masa/
        /// krupiye hazir, gece acildi, rapor fazi). Tek cagrida en fazla bir
        /// adim ilerler; cagiran istenirse donguyle tekrar cagirir.
        /// </summary>
        public bool EvaluateState(GameState state, BalanceConfigData balance, string sceneName)
        {
            if (state == null || IsComplete) return false;
            NecmiTutorialStep current = CurrentStep;
            if (current == null) return false;
            CaptureBaselines(state);
            switch (current.Id)
            {
                case "pick_spot":
                    if (state.Street != null && state.Street.HandsPlayedTonight > 0)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.GameSelected, state);
                    }
                    return false;
                case "place_bet":
                    if (state.Street != null && state.Street.HandsPlayedTonight > 0)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.BetPlaced, state);
                    }
                    return false;
                case "cheat_space":
                    if (state.Career != null
                        && (state.Career.SuccessfulStreetCheats > _baselineCheats
                            || state.Career.StreetTimesCaught > _baselineCaught))
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.CheatAttempted, state);
                    }
                    return false;
                case "end_night":
                    if (state.CurrentPhase == NightPhase.Report || state.NightNumber > _enteredNight)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.NightEnded, state);
                    }
                    return false;
                case "chase_500":
                    if (BuildCityMapService.IsUnlocked(state, balance ?? new BalanceConfigData()))
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.CityMapGoalReached, state);
                    }
                    return false;
                case "open_map":
                    if (sceneName == SceneNames.CityMap)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.CityMapOpened, state);
                    }
                    return false;
                case "get_venue":
                    if (RelocationCalculator.FindActiveVenue(state) != null)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.VenueOwned, state);
                    }
                    return false;
                case "table_and_dealer":
                    if (HasTableWithDealer(state))
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.TableAndDealerReady, state);
                    }
                    return false;
                case "open_night":
                    if (state.CurrentMode == NightMode.Venue && state.CurrentPhase == NightPhase.Open)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.VenueNightOpened, state);
                    }
                    return false;
                case "read_report":
                    if (state.CurrentPhase == NightPhase.Report)
                    {
                        return AdvanceFromEvaluate(TutorialTrigger.ReportShown, state);
                    }
                    return false;
                default:
                    return false;
            }
        }

        // Yeni adimin baseline'lari gecis anindaki durumla yakalanir; aksi
        // halde ayni cagrida ilerleyen gece sayisi kacirilmis olurdu.
        private bool AdvanceFromEvaluate(TutorialTrigger trigger, GameState state)
        {
            if (!TryAdvance(trigger)) return false;
            _baselineCaptured = false;
            CaptureBaselines(state);
            return true;
        }

        public static bool HasTableWithDealer(GameState state)
        {
            VenueInstanceState venue = RelocationCalculator.FindActiveVenue(state);
            if (venue == null || venue.Rooms == null) return false;
            bool anyTable = false;
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null) continue;
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (placement == null) continue;
                    anyTable = true;
                    if (!string.IsNullOrEmpty(placement.AssignedDealerStaffId)) return true;
                }
            }
            if (!anyTable) return false;
            // Placement uzerinde dealer alani bos ama personel kaydi masa
            // gosteren eski kayitlar: staff.AssignedPlacementId uzerinden bak.
            if (state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState member = state.Staff[i];
                    if (member != null && !string.IsNullOrEmpty(member.AssignedPlacementId)) return true;
                }
            }
            return false;
        }

        private void CaptureBaselines(GameState state)
        {
            if (_baselineCaptured || IsComplete) return;
            NecmiTutorialStep current = CurrentStep;
            if (current == null) return;
            if (current.Id == "cheat_space" && state.Career != null)
            {
                _baselineCheats = state.Career.SuccessfulStreetCheats;
                _baselineCaught = state.Career.StreetTimesCaught;
            }
            if (current.Id == "end_night")
            {
                _enteredNight = state.NightNumber;
            }
            _baselineCaptured = true;
        }

        private void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }

        // --- GameState bayrak kaliciligi ---

        public static bool GetFlagBool(GameState state, string key)
        {
            if (state == null || state.Flags == null) return false;
            for (int i = 0; i < state.Flags.Count; i++)
            {
                FlagState flag = state.Flags[i];
                if (flag != null && flag.Key == key) return flag.BoolValue;
            }
            return false;
        }

        public static int GetFlagInt(GameState state, string key, int fallback)
        {
            if (state == null || state.Flags == null) return fallback;
            for (int i = 0; i < state.Flags.Count; i++)
            {
                FlagState flag = state.Flags[i];
                if (flag != null && flag.Key == key) return flag.IntValue;
            }
            return fallback;
        }

        public static void SetFlag(GameState state, string key, bool boolValue, int intValue)
        {
            if (state == null || string.IsNullOrEmpty(key)) return;
            if (state.Flags == null) state.Flags = new List<FlagState>();
            for (int i = 0; i < state.Flags.Count; i++)
            {
                FlagState flag = state.Flags[i];
                if (flag != null && flag.Key == key)
                {
                    flag.BoolValue = boolValue;
                    flag.IntValue = intValue;
                    return;
                }
            }
            state.Flags.Add(new FlagState { Key = key, BoolValue = boolValue, IntValue = intValue });
        }

        /// <summary>Done/skipped/disabled bayraklarindan herhangi biri ogreticiyi kapatir.</summary>
        public static bool IsEnabled(GameState state)
        {
            if (state == null) return true;
            return !GetFlagBool(state, DoneFlagKey)
                && !GetFlagBool(state, SkippedFlagKey)
                && !GetFlagBool(state, DisabledFlagKey);
        }

        public static void SetDisabled(GameState state, bool disabled)
        {
            SetFlag(state, DisabledFlagKey, disabled, 0);
        }

        public static NecmiTutorialSession Restore(GameState state, IReadOnlyList<NecmiTutorialStep> steps = null)
        {
            IReadOnlyList<NecmiTutorialStep> list = steps ?? NecmiDialogueCatalog.CreateDefaultSteps();
            if (state == null || !IsEnabled(state))
            {
                var closed = new NecmiTutorialSession(list, list.Count);
                closed._skipped = GetFlagBool(state, SkippedFlagKey);
                return closed;
            }
            int index = GetFlagInt(state, StepFlagKey, 0);
            if (index < 0) index = 0;
            if (index > list.Count) index = list.Count;
            return new NecmiTutorialSession(list, index);
        }

        public void SaveToState(GameState state)
        {
            if (state == null) return;
            bool done = IsComplete && !_skipped;
            SetFlag(state, DoneFlagKey, done, 0);
            SetFlag(state, SkippedFlagKey, _skipped, 0);
            SetFlag(state, StepFlagKey, false, _index);
        }
    }
}
