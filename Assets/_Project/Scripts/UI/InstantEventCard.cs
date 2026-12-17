using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
    /// V59: Anlık olay kartı görünüm modeli. Saf veri; EditMode testlerinde
    /// doğrudan doğrulanır (başlık, açıklama, seçenek, sonuç, etki satırları).
    /// </summary>
    public class InstantEventCardView
    {
        public string Category = InstantEventCard.EventCategoryLabel;
        public string Title = "";
        public string Description = "";
        public string ActionLabel = "CONTINUE";
        public List<string> EffectLines = new List<string>();
        public bool IsResolved = false;
    }

    /// <summary>
    /// V59 (C S1-1): Olay pinine/EVENT LOG satırına tıklayınca açılan olay
    /// kartı. Önizleme aşamasında başlık + açıklama + seçenek (eylem etiketi)
    /// + etki özeti gösterir; onaylanınca sonuç ve uygulanan etkiler gösterilir.
    /// Kart kapanmadan olay çözülmez; pin ancak onaydan sonra kalkar. UI
    /// mevcut UiTheme renk/dil ve InstantEventBar'ın runtime kurulum deseniyle
    /// Canvas kökü altında üretilir (prefab/sahne YAML değişikliği yok).
    /// </summary>
    public class InstantEventCard : MonoBehaviour
    {
        public const string EventCategoryLabel = "EVENT";
        public const string ResolvedCategoryLabel = "EVENT · RESOLVED";
        public const string AutoResolvedCategoryLabel = "EVENT · AUTO-RESOLVED";
        public const string IgnoredCategoryLabel = "EVENT · IGNORED";
        public const string EscalatedCategoryLabel = "EVENT · ESCALATED";
        public const string ResolvedSuffix = " · RESOLVED";
        public const string DefaultTitle = "Active event";
        public const string DefaultDescription = "An incident needs your attention.";
        public const string DefaultActionLabel = "Resolve";
        public const string ContinueLabel = "CONTINUE";
        public const string NoEffectLine = "No listed effect.";

        public const string RootName = "InstantEventCard";
        // FIX-28: iç panel adı generic "CardPanel" (ToastView.IsModalRootName)
        // ile çakışmamalı; aksi halde açık olay kartı, koordinatörde kayıtsız bir
        // engelleyici modal sanılıp gece raporu/karar kartı kuyruğunu kilitler.
        public const string PanelName = "EventCardPanel";
        public const float CardWidth = 760f;
        public const float CardHeight = 540f;
        public const float CloseSize = 44f;

        public bool IsShowing { get; private set; }
        public bool IsPreview { get; private set; }
        public string CurrentInstanceId { get; private set; }

        private bool _built;
        private TextMeshProUGUI _categoryText;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _descriptionText;
        private TextMeshProUGUI _effectsText;
        private TextMeshProUGUI _actionLabel;
        private Image _accentImage;
        private Button _actionButton;
        private System.Action _onAction;
        private System.Action _onClose;

        // ---- Saf içerik/tarif yardımcıları (test edilebilir) ----------------

        public static string ResolvedCaption(string title)
        {
            string clean = string.IsNullOrEmpty(title) ? DefaultTitle : title;
            return clean + ResolvedSuffix;
        }

        public static string TitleFor(ExtendedEventDefinitionData definition, EventInstanceState instance)
        {
            if (definition != null && !string.IsNullOrEmpty(definition.TitleEn))
            {
                return definition.TitleEn;
            }
            if (instance != null && instance.Incident != IncidentKind.None)
            {
                return Humanize(instance.Incident.ToString());
            }
            if (instance != null && !string.IsNullOrEmpty(instance.EventDefinitionId))
            {
                return Humanize(instance.EventDefinitionId);
            }
            return DefaultTitle;
        }

        public static string DescriptionFor(ExtendedEventDefinitionData definition)
        {
            if (definition != null)
            {
                if (!string.IsNullOrEmpty(definition.DescriptionEn)) return definition.DescriptionEn;
                if (!string.IsNullOrEmpty(definition.BodyEn)) return definition.BodyEn;
            }
            return DefaultDescription;
        }

        public static string ActionLabelFor(ExtendedEventDefinitionData definition)
        {
            if (definition != null && !string.IsNullOrEmpty(definition.ActionLabelEn))
            {
                return definition.ActionLabelEn;
            }
            return DefaultActionLabel;
        }

        public static InstantEventCardView BuildPreview(EventInstanceState instance, ExtendedEventDefinitionData definition)
        {
            var view = new InstantEventCardView();
            view.Category = EventCategoryLabel;
            view.Title = TitleFor(definition, instance);
            view.Description = DescriptionFor(definition);
            view.ActionLabel = ActionLabelFor(definition);
            view.IsResolved = false;
            view.EffectLines = FormatEffects(definition != null ? definition.ActionEffects : null);
            if (view.EffectLines.Count == 0) view.EffectLines.Add(NoEffectLine);
            return view;
        }

        public static InstantEventCardView BuildResolved(
            EventInstanceState instance,
            ExtendedEventDefinitionData definition,
            EventsResolutionResult result,
            bool autoHandled)
        {
            var view = new InstantEventCardView();
            view.Title = TitleFor(definition, instance);
            view.IsResolved = true;
            view.ActionLabel = ContinueLabel;

            EventsResolutionKind kind = result != null
                ? result.Kind
                : (autoHandled ? EventsResolutionKind.Auto : EventsResolutionKind.Ignored);

            if (result != null && !result.Success)
            {
                view.Category = EscalatedCategoryLabel;
                view.Description = FailureDescription(result.ReasonCode);
                view.EffectLines = new List<string>();
                return view;
            }

            EventEffectBundleData bundle = kind == EventsResolutionKind.Ignored
                ? (definition != null ? definition.IgnoredEffects : null)
                : kind == EventsResolutionKind.Auto
                    ? (definition != null ? definition.AutoEffects : null)
                    : (definition != null ? definition.ActionEffects : null);

            if (kind == EventsResolutionKind.Auto) view.Category = AutoResolvedCategoryLabel;
            else if (kind == EventsResolutionKind.Ignored) view.Category = IgnoredCategoryLabel;
            else view.Category = ResolvedCategoryLabel;

            view.EffectLines = FormatEffects(bundle);
            if (view.EffectLines.Count == 0) view.EffectLines.Add(NoEffectLine);

            if (result != null && !string.IsNullOrEmpty(result.OutcomeTextEn))
            {
                view.Description = result.OutcomeTextEn;
            }
            else if (kind == EventsResolutionKind.Action)
            {
                view.Description = "Action taken: " + ActionLabelFor(definition) + ".";
            }
            else if (kind == EventsResolutionKind.Auto)
            {
                string note = bundle != null ? bundle.NoteEn : "";
                if (!string.IsNullOrEmpty(note))
                {
                    view.Description = note;
                }
                else
                {
                    string who = instance != null && !string.IsNullOrEmpty(instance.AutoHandledBy)
                        ? Humanize(instance.AutoHandledBy)
                        : "staff on duty";
                    view.Description = "Handled automatically by " + who + ".";
                }
            }
            else if (kind == EventsResolutionKind.Ignored)
            {
                view.Description = "No action was taken; the event ran its course.";
            }
            else
            {
                view.Description = "Event resolved.";
            }
            return view;
        }

        private static string FailureDescription(string reasonCode)
        {
            switch (reasonCode ?? "")
            {
                case "jackpot_cannot_pay":
                    return "The safe cannot cover this payout. It escalates to a decision.";
                case "instance_not_found":
                    return "This event is no longer active.";
                case "definition_not_found":
                    return "Event details are unavailable.";
                case "already_resolved":
                    return "This event was already resolved.";
                default:
                    return "The event could not be resolved.";
            }
        }

        public static List<string> FormatEffects(EventEffectBundleData bundle)
        {
            var lines = new List<string>();
            if (bundle == null) return lines;

            if (bundle.HasCash && bundle.Cash != 0f)
                lines.Add("Cash " + SignedMoney(bundle.Cash));
            if (bundle.HasCashPercent && bundle.CashPercent != 0f)
                lines.Add("Cash " + SignedNumber(bundle.CashPercent) + "%");
            if (bundle.HasReputation && bundle.Reputation != 0f)
                lines.Add("Reputation " + SignedNumber(bundle.Reputation));
            if (bundle.HasHeat && bundle.Heat != 0f)
                lines.Add("Heat " + SignedNumber(bundle.Heat));
            if (bundle.HasSatisfaction && bundle.Satisfaction != 0f)
                lines.Add("Satisfaction " + SignedNumber(bundle.Satisfaction));
            if (bundle.HasTrust && bundle.Trust != 0f)
                lines.Add("Customer Trust " + SignedNumber(bundle.Trust));
            if (bundle.HasCommissionerRelation && bundle.CommissionerRelation != 0f)
                lines.Add("Commissioner Relation " + SignedNumber(bundle.CommissionerRelation));
            if (bundle.HasCreditScore && bundle.CreditScore != 0)
                lines.Add("Credit Score " + SignedInt(bundle.CreditScore));
            if (bundle.HasPrestige && bundle.Prestige != 0)
                lines.Add("Prestige " + SignedInt(bundle.Prestige));

            if (bundle.VenueEffects != null)
            {
                for (int i = 0; i < bundle.VenueEffects.Count; i++)
                {
                    EventVenueEffectData venue = bundle.VenueEffects[i];
                    if (venue == null) continue;
                    string label = VenueLabel(venue);
                    if (venue.HasAttractionDelta && venue.AttractionDelta != 0)
                        lines.Add(label + " attraction " + SignedInt(venue.AttractionDelta));
                    if (venue.HasComfortDelta && venue.ComfortDelta != 0)
                        lines.Add(label + " comfort " + SignedInt(venue.ComfortDelta));
                    if (venue.HasSecurityDelta && venue.SecurityDelta != 0)
                        lines.Add(label + " security " + SignedInt(venue.SecurityDelta));
                    if (venue.HasCleanlinessDelta && venue.CleanlinessDelta != 0)
                        lines.Add(label + " cleanliness " + SignedInt(venue.CleanlinessDelta));
                    if (venue.HasRentDeltaPerNight && venue.RentDeltaPerNight != 0)
                        lines.Add(label + " rent " + SignedInt(venue.RentDeltaPerNight) + "/night");
                    if (venue.HasRoomClosedTonight && venue.RoomClosedTonight)
                        lines.Add(label + " closed tonight");
                    if (venue.HasOwned && venue.Owned)
                        lines.Add(label + " owned");
                }
            }

            if (bundle.ItemEffects != null)
            {
                for (int i = 0; i < bundle.ItemEffects.Count; i++)
                {
                    EventItemEffectData item = bundle.ItemEffects[i];
                    if (item == null) continue;
                    string label = !string.IsNullOrEmpty(item.ItemKey)
                        ? Humanize(item.ItemKey)
                        : !string.IsNullOrEmpty(item.ItemTypeKey)
                            ? Humanize(item.ItemTypeKey)
                            : "Item";
                    if (item.HasBroken && item.Broken) lines.Add(label + " broken");
                    if (item.HasBroken && !item.Broken) lines.Add(label + " repaired");
                    if (item.HasDurabilityDelta && item.DurabilityDelta != 0)
                        lines.Add(label + " durability " + SignedInt(item.DurabilityDelta));
                    if (item.HasCalibrated && item.Calibrated) lines.Add(label + " calibrated");
                    if (item.HasSkewed && item.Skewed) lines.Add(label + " skewed");
                    if (item.HasCount && item.Count != 0) lines.Add(label + " ×" + item.Count);
                    if (item.HasAcquired && item.Acquired) lines.Add(label + " acquired");
                    if (item.HasStolenOrigin && item.StolenOrigin) lines.Add(label + " stolen origin");
                }
            }

            if (bundle.StaffEffects != null)
            {
                for (int i = 0; i < bundle.StaffEffects.Count; i++)
                {
                    EventStaffEffectData staff = bundle.StaffEffects[i];
                    if (staff == null) continue;
                    string label = !string.IsNullOrEmpty(staff.RoleKey) ? Humanize(staff.RoleKey) : "Staff";
                    if (!string.IsNullOrEmpty(staff.Employment)) lines.Add(label + " " + Humanize(staff.Employment));
                    if (staff.HasMoraleDelta && staff.MoraleDelta != 0)
                        lines.Add(label + " morale " + SignedInt(staff.MoraleDelta));
                    if (staff.HasLoyaltyDelta && staff.LoyaltyDelta != 0)
                        lines.Add(label + " loyalty " + SignedInt(staff.LoyaltyDelta));
                    if (staff.HasSkillDelta && staff.SkillDelta != 0)
                        lines.Add(label + " skill " + SignedInt(staff.SkillDelta));
                    if (staff.HasSalaryDeltaPerNight && staff.SalaryDeltaPerNight != 0)
                        lines.Add(label + " salary " + SignedInt(staff.SalaryDeltaPerNight) + "/night");
                    if (staff.HasFatigueDelta && staff.FatigueDelta != 0)
                        lines.Add(label + " fatigue " + SignedInt(staff.FatigueDelta));
                }
            }

            if (bundle.CustomerEffects != null)
            {
                for (int i = 0; i < bundle.CustomerEffects.Count; i++)
                {
                    EventCustomerEffectData customer = bundle.CustomerEffects[i];
                    if (customer == null) continue;
                    string label = !string.IsNullOrEmpty(customer.ArchetypeKey)
                        ? Humanize(customer.ArchetypeKey)
                        : !string.IsNullOrEmpty(customer.CustomerRef)
                            ? Humanize(customer.CustomerRef)
                            : "Customer";
                    if (customer.HasBanned) lines.Add(label + (customer.Banned ? " banned" : " unbanned"));
                    if (customer.HasBecomesRegular && customer.BecomesRegular) lines.Add(label + " becomes regular");
                    if (customer.HasVipStatus) lines.Add(label + (customer.VipStatus ? " VIP" : " no longer VIP"));
                    if (customer.HasDebtIouAmount && customer.DebtIouAmount != 0)
                        lines.Add(label + " debt " + SignedMoney(customer.DebtIouAmount));
                }
            }

            if (bundle.DebtEffects != null)
            {
                EventDebtEffectData debt = bundle.DebtEffects;
                string label = !string.IsNullOrEmpty(debt.LenderKey) ? Humanize(debt.LenderKey) : "Debt";
                if (debt.Amount != 0) lines.Add(label + " debt " + SignedMoney(debt.Amount));
                if (debt.InterestRatePercent != 0f)
                    lines.Add(label + " interest " + SignedNumber(debt.InterestRatePercent) + "%");
                if (debt.DurationNights != 0) lines.Add(label + " term " + debt.DurationNights + " nights");
            }

            if (bundle.AttributeEffects != null)
            {
                EventAttributeEffectData attr = bundle.AttributeEffects;
                if (attr.HasCharismaDelta && attr.CharismaDelta != 0)
                    lines.Add("Charisma " + SignedInt(attr.CharismaDelta));
                if (attr.HasStreetSmartsDelta && attr.StreetSmartsDelta != 0)
                    lines.Add("Street Smarts " + SignedInt(attr.StreetSmartsDelta));
                if (attr.HasComposureDelta && attr.ComposureDelta != 0)
                    lines.Add("Composure " + SignedInt(attr.ComposureDelta));
                if (attr.HasCheatSkillDelta && attr.CheatSkillDelta != 0)
                    lines.Add("Cheat Skill " + SignedInt(attr.CheatSkillDelta));
            }

            if (bundle.RivalEffects != null)
            {
                for (int i = 0; i < bundle.RivalEffects.Count; i++)
                {
                    EventRivalEffectData rival = bundle.RivalEffects[i];
                    if (rival == null) continue;
                    string label = !string.IsNullOrEmpty(rival.RivalKey) ? Humanize(rival.RivalKey) : "Rival";
                    if (rival.HasReputationDelta && rival.ReputationDelta != 0f)
                        lines.Add(label + " reputation " + SignedNumber(rival.ReputationDelta));
                    if (rival.HasAttractionDelta && rival.AttractionDelta != 0f)
                        lines.Add(label + " attraction " + SignedNumber(rival.AttractionDelta));
                    if (rival.HasRelationDelta && rival.RelationDelta != 0)
                        lines.Add(label + " relation " + SignedInt(rival.RelationDelta));
                }
            }

            if (bundle.HasRepairCostPercentOfItemPrice && bundle.RepairCostPercentOfItemPrice != 0f)
                lines.Add("Repair cost " + bundle.RepairCostPercentOfItemPrice.ToString("0.#", CultureInfo.InvariantCulture) + "% of item price");
            if (!string.IsNullOrEmpty(bundle.JackpotPayoutAmountKey))
                lines.Add("Pays the jackpot from the safe");
            return lines;
        }

        private static string VenueLabel(EventVenueEffectData venue)
        {
            if (!string.IsNullOrEmpty(venue.RoomKey)) return Humanize(venue.RoomKey);
            if (!string.IsNullOrEmpty(venue.VenueKey)) return Humanize(venue.VenueKey);
            return "Venue";
        }

        public static string Humanize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Replace('_', ' ').Trim();
            if (s.Length == 0) return "";
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        private static string SignedNumber(float value)
        {
            string magnitude = Mathf.Abs(value).ToString("0.#", CultureInfo.InvariantCulture);
            return (value >= 0f ? "+" : "-") + magnitude;
        }

        private static string SignedMoney(float value)
        {
            string magnitude = Mathf.Abs(value).ToString("0.#", CultureInfo.InvariantCulture);
            return (value >= 0f ? "+$" : "-$") + magnitude;
        }

        private static string SignedInt(int value)
        {
            return (value >= 0 ? "+" : "-") + Mathf.Abs(value).ToString(CultureInfo.InvariantCulture);
        }

        // ---- Runtime UI ------------------------------------------------------

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            var rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            var scrimObj = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
            scrimObj.transform.SetParent(transform, false);
            var scrimRect = scrimObj.GetComponent<RectTransform>();
            Stretch(scrimRect);
            var scrim = scrimObj.GetComponent<Image>();
            scrim.color = UiTheme.ModalDimColor;
            scrim.raycastTarget = true;

            var panelObj = new GameObject(PanelName, typeof(RectTransform), typeof(Image), typeof(Outline));
            panelObj.transform.SetParent(transform, false);
            var panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(CardWidth, CardHeight);
            var panelImage = panelObj.GetComponent<Image>();
            UiRoundedStyle.ApplySurface(panelImage, UiTheme.Navy800);
            panelImage.raycastTarget = true;
            var panelOutline = panelObj.GetComponent<Outline>();
            panelOutline.effectColor = UiTheme.GoldBorder;
            panelOutline.effectDistance = new Vector2(2f, -2f);
            panelOutline.useGraphicAlpha = false;

            var accentObj = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accentObj.transform.SetParent(panelObj.transform, false);
            _accentImage = accentObj.GetComponent<Image>();
            _accentImage.color = UiTheme.Gold400;
            _accentImage.raycastTarget = false;
            var accentRect = accentObj.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 1f);
            accentRect.anchorMax = new Vector2(1f, 1f);
            accentRect.pivot = new Vector2(0.5f, 1f);
            accentRect.offsetMin = new Vector2(36f, -28f);
            accentRect.offsetMax = new Vector2(-36f, -24f);

            _categoryText = CreateText(panelObj.transform, "CategoryText", 14f, UiTheme.Gold400,
                TextAlignmentOptions.Left, FontStyles.Bold);
            _categoryText.characterSpacing = 2f;
            _categoryText.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTopLeft(_categoryText.rectTransform, 36f, 36f, 420f, 24f);

            var closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(panelObj.transform, false);
            var closeRect = closeObj.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-16f, -16f);
            closeRect.sizeDelta = new Vector2(CloseSize, CloseSize);
            var closeButton = closeObj.GetComponent<Button>();
            var closeLabelProxy = CreateText(closeObj.transform, "CloseLabel", 24f, UiTheme.Navy900,
                TextAlignmentOptions.Center, FontStyles.Bold);
            closeLabelProxy.text = "×";
            closeLabelProxy.rectTransform.anchorMin = Vector2.zero;
            closeLabelProxy.rectTransform.anchorMax = Vector2.one;
            closeLabelProxy.rectTransform.offsetMin = Vector2.zero;
            closeLabelProxy.rectTransform.offsetMax = Vector2.zero;
            UiRoundedStyle.ApplyButton(closeButton, UiTheme.Cream100, UiTheme.Navy900, 24f, 18f);
            var closeOutline = closeObj.AddComponent<Outline>();
            closeOutline.effectColor = UiTheme.GoldBorder;
            closeOutline.effectDistance = new Vector2(2f, -2f);
            closeOutline.useGraphicAlpha = false;
            closeButton.onClick.AddListener(OnCloseClicked);

            _titleText = CreateText(panelObj.transform, "TitleText", 28f, UiTheme.Light100,
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            _titleText.enableAutoSizing = true;
            _titleText.fontSizeMax = 28f;
            _titleText.fontSizeMin = 20f;
            _titleText.textWrappingMode = TextWrappingModes.Normal;
            _titleText.overflowMode = TextOverflowModes.Ellipsis;
            _titleText.lineSpacing = 0f;
            PlaceTopLeft(_titleText.rectTransform, 36f, 64f, CardWidth - 72f, 58f);

            var dividerObj = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            dividerObj.transform.SetParent(panelObj.transform, false);
            var dividerImage = dividerObj.GetComponent<Image>();
            dividerImage.color = UiTheme.GoldBorder;
            dividerImage.raycastTarget = false;
            var dividerRect = dividerObj.GetComponent<RectTransform>();
            dividerRect.anchorMin = new Vector2(0f, 1f);
            dividerRect.anchorMax = new Vector2(1f, 1f);
            dividerRect.pivot = new Vector2(0.5f, 1f);
            dividerRect.offsetMin = new Vector2(36f, -128f);
            dividerRect.offsetMax = new Vector2(-36f, -126f);

            _descriptionText = CreateText(panelObj.transform, "DescriptionText", 19f, UiTheme.ModalBodyText,
                TextAlignmentOptions.TopLeft, FontStyles.Normal);
            _descriptionText.enableAutoSizing = true;
            _descriptionText.fontSizeMax = 19f;
            _descriptionText.fontSizeMin = 14f;
            _descriptionText.textWrappingMode = TextWrappingModes.Normal;
            _descriptionText.overflowMode = TextOverflowModes.Ellipsis;
            _descriptionText.lineSpacing = 6f;
            PlaceTopLeft(_descriptionText.rectTransform, 36f, 140f, CardWidth - 72f, 112f);

            var effectsLabel = CreateText(panelObj.transform, "EffectsLabel", 14f, UiTheme.Gold400,
                TextAlignmentOptions.Left, FontStyles.Bold);
            effectsLabel.text = "EFFECTS";
            effectsLabel.characterSpacing = 2f;
            effectsLabel.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTopLeft(effectsLabel.rectTransform, 36f, 266f, 300f, 22f);

            _effectsText = CreateText(panelObj.transform, "EffectsText", 18f, UiTheme.Light100,
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            _effectsText.enableAutoSizing = true;
            _effectsText.fontSizeMax = 18f;
            _effectsText.fontSizeMin = 12f;
            _effectsText.textWrappingMode = TextWrappingModes.Normal;
            _effectsText.overflowMode = TextOverflowModes.Ellipsis;
            _effectsText.lineSpacing = 6f;
            PlaceTopLeft(_effectsText.rectTransform, 36f, 292f, CardWidth - 72f, 132f);

            var actionObj = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
            actionObj.transform.SetParent(panelObj.transform, false);
            var actionRect = actionObj.GetComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(0f, 0f);
            actionRect.anchorMax = new Vector2(1f, 0f);
            actionRect.pivot = new Vector2(0.5f, 0f);
            actionRect.offsetMin = new Vector2(32f, 30f);
            actionRect.offsetMax = new Vector2(-32f, 86f);
            _actionLabel = CreateText(actionObj.transform, "ActionLabel", 20f, UiTheme.Ink900,
                TextAlignmentOptions.Center, FontStyles.Bold);
            _actionLabel.enableAutoSizing = true;
            _actionLabel.fontSizeMax = 20f;
            _actionLabel.fontSizeMin = 14f;
            _actionLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _actionLabel.overflowMode = TextOverflowModes.Ellipsis;
            _actionLabel.rectTransform.anchorMin = Vector2.zero;
            _actionLabel.rectTransform.anchorMax = Vector2.one;
            _actionLabel.rectTransform.offsetMin = new Vector2(16f, 4f);
            _actionLabel.rectTransform.offsetMax = new Vector2(-16f, -4f);
            _actionButton = actionObj.GetComponent<Button>();
            UiRoundedStyle.ApplyButton(_actionButton, UiTheme.Gold400, UiTheme.Ink900, 20f, 14f);
            _actionButton.onClick.AddListener(OnActionClicked);

            gameObject.SetActive(false);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, float fontSize, Color color,
            TextAlignmentOptions alignment, FontStyles style)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var text = obj.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.raycastTarget = false;
            text.richText = true;
            if ((style & FontStyles.Bold) == FontStyles.Bold) UiFontRegistry.ApplyBold(text);
            else UiFontRegistry.ApplyBody(text);
            return text;
        }

        public void ShowView(string instanceId, InstantEventCardView view, bool preview,
            System.Action onAction, System.Action onClose)
        {
            EnsureBuilt();
            if (view == null) view = new InstantEventCardView();
            CurrentInstanceId = instanceId ?? "";
            IsPreview = preview;
            _onAction = onAction;
            _onClose = onClose;
            if (_categoryText != null) _categoryText.text = view.Category ?? "";
            if (_titleText != null) _titleText.text = view.Title ?? "";
            if (_descriptionText != null) _descriptionText.text = view.Description ?? "";
            if (_effectsText != null)
            {
                var builder = new StringBuilder();
                List<string> lines = view.EffectLines ?? new List<string>();
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i > 0) builder.Append('\n');
                    builder.Append("• ").Append(lines[i]);
                }
                _effectsText.text = builder.ToString();
            }
            if (_actionLabel != null) _actionLabel.text = view.ActionLabel ?? ContinueLabel;
            if (_accentImage != null)
            {
                _accentImage.color = view.IsResolved ? UiTheme.Green500 : UiTheme.Gold400;
            }
            IsShowing = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            IsShowing = false;
            IsPreview = false;
            CurrentInstanceId = "";
            _onAction = null;
            _onClose = null;
            if (gameObject != null) gameObject.SetActive(false);
        }

        private void OnActionClicked()
        {
            AudioManager.Click();
            System.Action handler = _onAction;
            if (handler != null) handler();
        }

        private void OnCloseClicked()
        {
            AudioManager.Click();
            System.Action handler = _onClose;
            if (handler != null) handler();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
