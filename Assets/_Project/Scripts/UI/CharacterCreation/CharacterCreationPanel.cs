using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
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
        // R7: R-11 adim gostergesi — yuvarlak/kapsul noktalar (metin glif satiri yok).
        public const int StepCount = CharacterCreationCopy.StepCount;
        public const float StepPipSlot = 34f;
        public const float StepPipCurrentWidth = 32f;
        public const float StepPipDoneWidth = 20f;
        public const float StepPipUpcomingWidth = 16f;
        public const float StepPipHeight = 10f;
        public static readonly Color StepPipCurrentColor = UiTheme.Gold400;
        public static readonly Color StepPipDoneColor = UiTheme.GoldBorder;
        public static readonly Color StepPipUpcomingColor = UiTheme.Hex("4A5C70");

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
        private TextMeshProUGUI _stepIndicatorText;
        private TextMeshProUGUI _charismaDescText;
        private TextMeshProUGUI _streetSmartsDescText;
        private TextMeshProUGUI _coolDescText;
        private readonly Image[] _stepPipImages = new Image[StepCount];
        private readonly RectTransform[] _stepPipRects = new RectTransform[StepCount];
        private TextMeshProUGUI _hintCharismaValueText;
        private TextMeshProUGUI _hintStreetSmartsValueText;
        private TextMeshProUGUI _hintCoolValueText;
        private TextMeshProUGUI _hintPointsText;
        private TextMeshProUGUI _confirmSummaryText;
        private TMP_InputField _nameInput;
        private TMP_InputField _nicknameInput;
        private TMP_InputField _venueNameInput;
        private Image _genderMaleImage;
        private Image _genderFemaleImage;
        private Image[] _skinSwatchImages;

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
            _stepIndicatorText = UiLookup.FindText(transform, "StepIndicatorText");
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _validationText = UiLookup.FindText(transform, "ValidationText");
            _pointsText = UiLookup.FindText(transform, "AttributesSection/PointsText");
            _charismaText = UiLookup.FindText(transform, "AttributesSection/CharismaValueText");
            _streetSmartsText = UiLookup.FindText(transform, "AttributesSection/StreetSmartsValueText");
            _coolText = UiLookup.FindText(transform, "AttributesSection/CoolValueText");
            _charismaDescText = UiLookup.FindText(transform, "AttributesSection/CharismaDescText");
            _streetSmartsDescText = UiLookup.FindText(transform, "AttributesSection/StreetSmartsDescText");
            _coolDescText = UiLookup.FindText(transform, "AttributesSection/CoolDescText");
            UiLookup.SetText(_charismaDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Charisma));
            UiLookup.SetText(_streetSmartsDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.StreetSmarts));
            UiLookup.SetText(_coolDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Cool));
            for (int p = 0; p < StepCount; p++)
            {
                _stepPipImages[p] = UiLookup.FindComponent<Image>(transform, "StepPips/StepPip" + p);
                _stepPipRects[p] = _stepPipImages[p] != null ? _stepPipImages[p].rectTransform : null;
            }
            _hintCharismaValueText = UiLookup.FindText(transform, "StepHintSection/HintCharismaValueText");
            _hintStreetSmartsValueText = UiLookup.FindText(transform, "StepHintSection/HintStreetSmartsValueText");
            _hintCoolValueText = UiLookup.FindText(transform, "StepHintSection/HintCoolValueText");
            _hintPointsText = UiLookup.FindText(transform, "StepHintSection/HintPointsText");
            _confirmSummaryText = UiLookup.FindText(transform, "ConfirmSection/ConfirmSummaryText");

            _genderMaleImage = UiLookup.FindComponent<Image>(transform, "GenderSection/GenderMaleButton");
            _genderFemaleImage = UiLookup.FindComponent<Image>(transform, "GenderSection/GenderFemaleButton");
            UiLookup.FindButton(transform, "GenderSection/GenderMaleButton", delegate { AudioManager.Click(); Controller().SelectGender(CharacterGender.Male); });
            UiLookup.FindButton(transform, "GenderSection/GenderFemaleButton", delegate { AudioManager.Click(); Controller().SelectGender(CharacterGender.Female); });

            _skinSwatchImages = new Image[CharacterOptionCatalog.SkinToneCount];
            for (int i = 0; i < _skinSwatchImages.Length; i++)
            {
                int skinIndex = i;
                _skinSwatchImages[i] = UiLookup.FindComponent<Image>(transform, "AppearanceSection/SkinToneSwatch" + i);
                UiLookup.FindButton(transform, "AppearanceSection/SkinToneSwatch" + i, delegate
                {
                    AudioManager.Click();
                    Controller().SetSkinToneIndex(skinIndex);
                });
            }

            WireCycle("AppearanceSection/HairPrevButton", "AppearanceSection/HairNextButton", CharacterOptionCatalog.HairOptionCount,
                delegate (int i) { Controller().SetHairIndex(i); }, delegate { return Controller().Draft.HairIndex; });
            WireCycle("AppearanceSection/FacePrevButton", "AppearanceSection/FaceNextButton", CharacterOptionCatalog.FaceOptionCount,
                delegate (int i) { Controller().SetFaceIndex(i); }, delegate { return Controller().Draft.FaceIndex; });
            WireCycle("AppearanceSection/SkinPrevButton", "AppearanceSection/SkinNextButton", CharacterOptionCatalog.SkinToneCount,
                delegate (int i) { Controller().SetSkinToneIndex(i); }, delegate { return Controller().Draft.SkinToneIndex; });
            WireCycle("AppearanceSection/OutfitPrevButton", "AppearanceSection/OutfitNextButton", CharacterOptionCatalog.StarterOutfitOptionCount,
                delegate (int i) { Controller().SetOutfitIndex(i); }, delegate { return Controller().Draft.OutfitIndex; });

            _nameInput = UiLookup.FindInput(transform, "IdentitySection/NameInput");
            _nicknameInput = UiLookup.FindInput(transform, "IdentitySection/NicknameInput");
            _venueNameInput = UiLookup.FindInput(transform, "IdentitySection/VenueNameInput");
            WireInput("IdentitySection/NameInput", delegate (string v) { Controller().SetDisplayName(v); });
            WireInput("IdentitySection/NicknameInput", delegate (string v) { Controller().SetNickname(v); });
            WireInput("IdentitySection/VenueNameInput", delegate (string v) { Controller().SetVenueName(v); });

            WireAttribute("AttributesSection/CharismaMinusButton", "AttributesSection/CharismaPlusButton", PlayerAttributeKind.Charisma);
            WireAttribute("AttributesSection/StreetSmartsMinusButton", "AttributesSection/StreetSmartsPlusButton", PlayerAttributeKind.StreetSmarts);
            WireAttribute("AttributesSection/CoolMinusButton", "AttributesSection/CoolPlusButton", PlayerAttributeKind.Cool);

            UiLookup.FindButton(transform, "RandomizeButton", delegate
            {
                AudioManager.Click();
                Controller().Randomize();
            });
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

            // BUG-R5-04: adım metni iki kez yazılmasın — StepText yalnız adım
            // adını ("APPEARANCE"), StepPips + StepIndicatorText yalnız
            // "2 / 5" sayacını ve kapsül noktaları taşır (R7).
            UiLookup.SetText(_stepText, CharacterCreationCopy.StepNameEn(step).ToUpperInvariant());
            UiLookup.SetText(_stepIndicatorText, FormatStepCounter(step));
            RefreshStepPips(step);
            RefreshGenderAndSkinHighlights(draft);
            SyncIdentityInputs(draft);
            // R-11: sol APPEARANCE kartı (cinsiyet + görünüm) her adımda görünür;
            // sağ kart adıma göre kimlik / nitelik / onay / ipucu gösterir.
            UiLookup.SetActive(transform, "GenderSection", true);
            UiLookup.SetActive(transform, "AppearanceSection", true);
            UiLookup.SetActive(transform, "IdentitySection", step == CharacterCreationStep.Identity);
            UiLookup.SetActive(transform, "AttributesSection", step == CharacterCreationStep.Attributes);
            UiLookup.SetActive(transform, "ConfirmSection", step == CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "StepHintSection", step == CharacterCreationStep.Gender || step == CharacterCreationStep.Appearance);
            UiLookup.SetActive(transform, "NextButton", step != CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "ConfirmButton", step == CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "BackButton", controller.Session != null && controller.Session.CanGoBack);

            UiLookup.SetText(_charismaText, draft.Charisma.ToString());
            UiLookup.SetText(_streetSmartsText, draft.StreetSmarts.ToString());
            UiLookup.SetText(_coolText, draft.Cool.ToString());
            UiLookup.SetText(_charismaDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Charisma));
            UiLookup.SetText(_streetSmartsDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.StreetSmarts));
            UiLookup.SetText(_coolDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Cool));
            UiLookup.SetText(_pointsText, "Unspent points: " + draft.UnspentPoints);
            UiLookup.SetText(_hintCharismaValueText, draft.Charisma.ToString());
            UiLookup.SetText(_hintStreetSmartsValueText, draft.StreetSmarts.ToString());
            UiLookup.SetText(_hintCoolValueText, draft.Cool.ToString());
            UiLookup.SetText(_hintPointsText, "Unspent points: " + draft.UnspentPoints + " — spend on Attributes.");
            UiLookup.SetText(_confirmSummaryText, FormatConfirmSummary(draft));

            UiLookup.SetText(_summaryText, FormatSummaryLine(draft));
            controller.RefreshPreview();
        }

        /// <summary>Onay adımındaki BOSS PROFILE özeti (R7) — boş alan yerine boss kartı.</summary>
        public static string FormatConfirmSummary(CharacterCreationDraft draft)
        {
            if (draft == null) return "";
            string name = SanitizeVisibleName(draft.DisplayName, "No name yet", false);
            string nickname = string.IsNullOrWhiteSpace(draft.Nickname)
                ? "No nickname" : "\"" + SanitizeVisibleName(draft.Nickname, "Tony", false) + "\"";
            string venue = SanitizeVisibleName(draft.VenueName, "No sign yet", true);
            return "Name: " + name
                + "\nNickname: " + nickname
                + "\nVenue sign: " + venue
                + "\n\nCharisma " + draft.Charisma + " · Street Smarts " + draft.StreetSmarts + " · Cool " + draft.Cool
                + "\n" + draft.Gender + " · Hair " + (draft.HairIndex + 1) + "/" + CharacterOptionCatalog.HairOptionCount
                + " · Face " + (draft.FaceIndex + 1) + "/" + CharacterOptionCatalog.FaceOptionCount
                + " · Skin " + (draft.SkinToneIndex + 1) + "/" + CharacterOptionCatalog.SkinToneCount
                + " · Outfit " + (draft.OutfitIndex + 1) + "/" + CharacterOptionCatalog.StarterOutfitOptionCount;
        }

        /// <summary>Adım sayacı: "2 / 5" (R7; eski [x][>] glif satırı kaldırıldı).</summary>
        public static string FormatStepCounter(CharacterCreationStep step)
        {
            int current = (int)step;
            if (current < 0) current = 0;
            if (current >= StepCount) current = StepCount - 1;
            return (current + 1) + " / " + StepCount;
        }

        /// <summary>
        /// R7/VP7-49: QA/test profil adlari ("Smoke Tester", "Smoke", "Smoke Club",
        /// "Unnamed") arayuzde gorunmesin; yalniz gorsel fallback, veri degismez.
        /// </summary>
        public static string SanitizeVisibleName(string value, string fallback, bool venue)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            string trimmed = value.Trim();
            string lower = trimmed.ToLowerInvariant();
            if (lower == "unnamed" || lower == "smoke tester" || lower == "smoke")
                return venue ? "Back Room" : (lower == "smoke" && !venue ? "Tony" : "Lucky Tony");
            if (venue && (lower == "smoke club" || lower == "smoke")) return "Back Room";
            return trimmed;
        }

        /// <summary>
        /// R7 ozet satiri: isim yoksa "No name yet", lakap yoksa tirnak/"? "
        /// uretmez; tasmasiz tek satir. Saf C#, test edilebilir.
        /// </summary>
        public static string FormatSummaryLine(CharacterCreationDraft draft)
        {
            if (draft == null) return "";
            string name = SanitizeVisibleName(draft.DisplayName, "No name yet", false);
            string line = name;
            if (!string.IsNullOrWhiteSpace(draft.Nickname)) line += " \"" + SanitizeVisibleName(draft.Nickname, "Tony", false) + "\"";
            line += " · " + draft.Gender
                + " · Hair " + (draft.HairIndex + 1) + "/" + CharacterOptionCatalog.HairOptionCount
                + " · Face " + (draft.FaceIndex + 1) + "/" + CharacterOptionCatalog.FaceOptionCount
                + " · Skin " + (draft.SkinToneIndex + 1) + "/" + CharacterOptionCatalog.SkinToneCount
                + " · Outfit " + (draft.OutfitIndex + 1) + "/" + CharacterOptionCatalog.StarterOutfitOptionCount;
            if (!string.IsNullOrWhiteSpace(draft.VenueName)) line += " · Venue: " + SanitizeVisibleName(draft.VenueName, "Back Room", true);
            return line;
        }

        private void RefreshGenderAndSkinHighlights(CharacterCreationDraft draft)
        {
            bool male = draft.Gender == CharacterGender.Male;
            if (_genderMaleImage != null)
            {
                _genderMaleImage.color = male ? UiTheme.Gold400 : Color.white;
            }
            if (_genderFemaleImage != null)
            {
                _genderFemaleImage.color = male ? Color.white : UiTheme.Gold400;
            }
            if (_skinSwatchImages != null)
            {
                for (int i = 0; i < _skinSwatchImages.Length; i++)
                {
                    Image swatch = _skinSwatchImages[i];
                    if (swatch == null) continue;
                    Color baseColor = LayeredCharacterView.GetSkinToneSwatchColor(i);
                    bool selected = draft.SkinToneIndex == i;
                    swatch.color = selected
                        ? new Color(Mathf.Min(1f, baseColor.r * 1.15f), Mathf.Min(1f, baseColor.g * 1.15f), Mathf.Min(1f, baseColor.b * 1.15f))
                        : baseColor;
                    swatch.rectTransform.localScale = selected ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
                    // Açık ten tonunda koyu mürekkep, koyu ten tonunda krem etiket.
                    TextMeshProUGUI label = swatch.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null)
                    {
                        label.color = UiTheme.RelativeLuminance(baseColor) < 0.32f ? UiTheme.Cream100 : UiTheme.Ink900;
                    }
                }
            }
        }

        /// <summary>
        /// R7 adım noktaları: geçilen altın-çerçeve, mevcut geniş altın kapsül,
        /// sıradaki koyu çelik kapsül. Eski [x][>] metin satırı yerine görsel.
        /// </summary>
        private void RefreshStepPips(CharacterCreationStep step)
        {
            int current = (int)step;
            for (int i = 0; i < StepCount; i++)
            {
                Image pip = _stepPipImages[i];
                RectTransform rect = _stepPipRects[i];
                if (pip == null || rect == null) continue;
                bool done = i < current;
                bool now = i == current;
                float width = now ? StepPipCurrentWidth : (done ? StepPipDoneWidth : StepPipUpcomingWidth);
                pip.color = now ? StepPipCurrentColor : (done ? StepPipDoneColor : StepPipUpcomingColor);
                rect.sizeDelta = new Vector2(width, StepPipHeight);
                rect.anchoredPosition = new Vector2(i * StepPipSlot + 17f, -8f);
            }
        }

        // Randomize bos isimleri doldurunca input metinleri de guncellenir;
        // kullanicinin yazdigi metinle ayni degerdeyse dokunulmaz.
        private void SyncIdentityInputs(CharacterCreationDraft draft)
        {
            SetInputWithoutNotify(_nameInput, draft.DisplayName);
            SetInputWithoutNotify(_nicknameInput, draft.Nickname);
            SetInputWithoutNotify(_venueNameInput, draft.VenueName);
        }

        private static void SetInputWithoutNotify(TMP_InputField input, string value)
        {
            if (input == null) return;
            string wanted = value ?? "";
            if (input.text == wanted) return;
            input.SetTextWithoutNotify(wanted);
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
