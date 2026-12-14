using System;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Karakter yaratma ekranı (WP10 denetleyicisine bağlanır): cinsiyet →
    /// görünüm → isim/mekân → attribute → onay adımları (D-11 Dalga 1 seti).
    /// Onayda GameSession.StartNewGame taslağı uygular, ardından WP10
    /// TryConfirm Player alanlarını yazar; tamamlanınca çağıran sahneye gider.
    /// </summary>
    public class CharacterCreationPanel : MonoBehaviour
    {
        private CharacterCreationController _controller;
        private GameSession _session;
        private Action<GameState> _onConfirmed;
        private bool _showRequested;

        /// <summary>Panel gizlendiginde (iptal/onay) yayinlanir; ana menu geri doner.</summary>
        public event Action Hidden;

        private TextMeshProUGUI _stepText;
        private TextMeshProUGUI _summaryText;
        private TextMeshProUGUI _validationText;
        private TextMeshProUGUI _pointsText;
        private TextMeshProUGUI _charismaText;
        private TextMeshProUGUI _streetSmartsText;
        private TextMeshProUGUI _coolText;

        public void Bind(CharacterCreationController controller, GameSession session)
        {
            _controller = controller;
            _session = session;
        }

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<CharacterCreationController>();
            if (_controller == null) _controller = GetComponentInChildren<CharacterCreationController>();
            _session = GameSession.Instance;

            _stepText = UiLookup.FindText(transform, "StepText");
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _validationText = UiLookup.FindText(transform, "ValidationText");
            _pointsText = UiLookup.FindText(transform, "AttributesSection/PointsText");
            _charismaText = UiLookup.FindText(transform, "AttributesSection/CharismaValueText");
            _streetSmartsText = UiLookup.FindText(transform, "AttributesSection/StreetSmartsValueText");
            _coolText = UiLookup.FindText(transform, "AttributesSection/CoolValueText");

            UiLookup.FindButton(transform, "GenderSection/GenderMaleButton", delegate { AudioManager.Click(); Controller().SelectGender(CharacterGender.Male); });
            UiLookup.FindButton(transform, "GenderSection/GenderFemaleButton", delegate { AudioManager.Click(); Controller().SelectGender(CharacterGender.Female); });

            WireCycle("AppearanceSection/HairPrevButton", "AppearanceSection/HairNextButton", CharacterOptionCatalog.HairOptionCount,
                delegate (int i) { Controller().SetHairIndex(i); }, delegate { return Controller().Draft.HairIndex; });
            WireCycle("AppearanceSection/FacePrevButton", "AppearanceSection/FaceNextButton", CharacterOptionCatalog.FaceOptionCount,
                delegate (int i) { Controller().SetFaceIndex(i); }, delegate { return Controller().Draft.FaceIndex; });
            WireCycle("AppearanceSection/SkinPrevButton", "AppearanceSection/SkinNextButton", CharacterOptionCatalog.SkinToneCount,
                delegate (int i) { Controller().SetSkinToneIndex(i); }, delegate { return Controller().Draft.SkinToneIndex; });
            WireCycle("AppearanceSection/OutfitPrevButton", "AppearanceSection/OutfitNextButton", CharacterOptionCatalog.StarterOutfitOptionCount,
                delegate (int i) { Controller().SetOutfitIndex(i); }, delegate { return Controller().Draft.OutfitIndex; });

            WireInput("IdentitySection/NameInput", delegate (string v) { Controller().SetDisplayName(v); });
            WireInput("IdentitySection/NicknameInput", delegate (string v) { Controller().SetNickname(v); });
            WireInput("IdentitySection/VenueNameInput", delegate (string v) { Controller().SetVenueName(v); });

            WireAttribute("AttributesSection/CharismaMinusButton", "AttributesSection/CharismaPlusButton", PlayerAttributeKind.Charisma);
            WireAttribute("AttributesSection/StreetSmartsMinusButton", "AttributesSection/StreetSmartsPlusButton", PlayerAttributeKind.StreetSmarts);
            WireAttribute("AttributesSection/CoolMinusButton", "AttributesSection/CoolPlusButton", PlayerAttributeKind.Cool);

            UiLookup.FindButton(transform, "BackButton", OnBackClicked);
            UiLookup.FindButton(transform, "NextButton", OnNextClicked);
            UiLookup.FindButton(transform, "ConfirmButton", OnConfirmClicked);
            UiLookup.FindButton(transform, "CancelButton", delegate { AudioManager.Click(); Hide(); });

            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            // Panel prefab'i inaktif kurulur; Awake ilk aktivasyonda calisir.
            // Show() bu bayragi onceden set ettiginden yalnizca dogrudan
            // (Show'suz) aktivasyonlarda kendini gizler.
            if (!_showRequested) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            CharacterCreationController controller = Controller();
            if (controller != null)
            {
                controller.StepChanged += Refresh;
                controller.DraftChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            CharacterCreationController controller = Controller();
            if (controller != null)
            {
                controller.StepChanged -= Refresh;
                controller.DraftChanged -= Refresh;
            }
        }

        /// <summary>Paneli açar; onayda onConfirmed yeni GameState ile çağrılır.</summary>
        public void Show(Action<GameState> onConfirmed)
        {
            _showRequested = true;
            _onConfirmed = onConfirmed;
            if (_session == null) _session = GameSession.Instance;
            int points = 2;
            if (_session != null && _session.Catalog != null && _session.Catalog.Balance != null)
            {
                points = _session.Catalog.Balance.AttributePointsAtStart;
            }
            Controller().StartNew(points);
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            _showRequested = false;
            gameObject.SetActive(false);
            if (Hidden != null) Hidden.Invoke();
        }

        private CharacterCreationController Controller()
        {
            if (_controller == null) _controller = GetComponentInChildren<CharacterCreationController>();
            return _controller;
        }

        private void OnBackClicked()
        {
            AudioManager.Click();
            Controller().GoBack();
            Refresh();
        }

        private void OnNextClicked()
        {
            AudioManager.Click();
            CharacterValidationResult result;
            if (!Controller().GoNext(out result))
            {
                ShowValidation(result);
                return;
            }
            UiLookup.SetText(_validationText, "");
            Refresh();
        }

        private void OnConfirmClicked()
        {
            AudioManager.Click();
            if (_session == null) _session = GameSession.Instance;
            if (_session == null) { UiLookup.SetText(_validationText, "No game session."); return; }

            // Once dogrula: gecersiz taslakta StartNewGame calismasin.
            CharacterCreationSession session = Controller().Session;
            if (session == null) { UiLookup.SetText(_validationText, "No creation session."); return; }
            CharacterValidationResult precheck = session.ValidateStep(CharacterCreationStep.Confirm);
            if (precheck == null || !precheck.IsValid) { ShowValidation(precheck); return; }

            CharacterCreationDraft draft = Controller().Draft;
            var options = new NewGameOptions();
            options.PlayerDisplayName = draft.DisplayName;
            options.PlayerNickname = draft.Nickname;
            options.Gender = draft.Gender;
            options.HairId = draft.ResolvedHairId;
            options.FaceId = draft.ResolvedFaceId;
            options.SkinToneId = draft.ResolvedSkinToneId;
            options.Charisma = draft.Charisma;
            options.StreetSmarts = draft.StreetSmarts;
            options.Cool = draft.Cool;
            if (!string.IsNullOrEmpty(draft.ResolvedStarterOutfitId))
            {
                options.StartingOutfitIds.Add(draft.ResolvedStarterOutfitId);
            }

            GameState state = _session.StartNewGame(options);
            CharacterValidationResult result;
            if (!Controller().TryConfirm(state, out result))
            {
                ShowValidation(result);
                return;
            }
            Hide();
            if (_onConfirmed != null) _onConfirmed(state);
        }

        private void ShowValidation(CharacterValidationResult result)
        {
            if (result == null || result.Errors.Count == 0) return;
            UiLookup.SetText(_validationText, "Check: " + string.Join(", ", result.Errors));
        }

        private void Refresh()
        {
            CharacterCreationController controller = Controller();
            if (controller == null || controller.Draft == null) return;
            CharacterCreationDraft draft = controller.Draft;
            CharacterCreationStep step = controller.CurrentStep;

            UiLookup.SetText(_stepText, "Create your character — " + step);
            UiLookup.SetActive(transform, "GenderSection", step == CharacterCreationStep.Gender);
            UiLookup.SetActive(transform, "AppearanceSection", step == CharacterCreationStep.Appearance);
            UiLookup.SetActive(transform, "IdentitySection", step == CharacterCreationStep.Identity);
            UiLookup.SetActive(transform, "AttributesSection", step == CharacterCreationStep.Attributes);
            UiLookup.SetActive(transform, "ConfirmSection", step == CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "NextButton", step != CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "ConfirmButton", step == CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "BackButton", controller.Session != null && controller.Session.CanGoBack);

            UiLookup.SetText(_charismaText, draft.Charisma.ToString());
            UiLookup.SetText(_streetSmartsText, draft.StreetSmarts.ToString());
            UiLookup.SetText(_coolText, draft.Cool.ToString());
            UiLookup.SetText(_pointsText, "Unspent points: " + draft.UnspentPoints);

            UiLookup.SetText(_summaryText,
                (string.IsNullOrEmpty(draft.DisplayName) ? "Unnamed" : draft.DisplayName)
                + " \"" + (string.IsNullOrEmpty(draft.Nickname) ? "?" : draft.Nickname) + "\""
                + " · " + draft.Gender
                + " · Hair " + (draft.HairIndex + 1) + "/4"
                + " · Face " + (draft.FaceIndex + 1) + "/3"
                + " · Skin " + (draft.SkinToneIndex + 1) + "/3"
                + " · Outfit " + (draft.OutfitIndex + 1) + "/2"
                + (string.IsNullOrEmpty(draft.VenueName) ? "" : " · Venue: " + draft.VenueName));
            controller.RefreshPreview();
        }

        private void WireCycle(string prevPath, string nextPath, int count, Action<int> set, Func<int> get)
        {
            UiLookup.FindButton(transform, prevPath, delegate
            {
                AudioManager.Click();
                int next = get() - 1;
                if (next < 0) next = count - 1;
                set(next);
            });
            UiLookup.FindButton(transform, nextPath, delegate
            {
                AudioManager.Click();
                int next = get() + 1;
                if (next >= count) next = 0;
                set(next);
            });
        }

        private void WireInput(string path, Action<string> onChange)
        {
            TMP_InputField input = UiLookup.FindInput(transform, path);
            if (input != null) input.onValueChanged.AddListener(delegate (string v) { onChange(v); });
        }

        private void WireAttribute(string minusPath, string plusPath, PlayerAttributeKind kind)
        {
            UiLookup.FindButton(transform, minusPath, delegate
            {
                AudioManager.Click();
                Controller().TryRefundPoint(kind);
            });
            UiLookup.FindButton(transform, plusPath, delegate
            {
                AudioManager.Click();
                Controller().TrySpendPoint(kind);
            });
        }
    }
}
