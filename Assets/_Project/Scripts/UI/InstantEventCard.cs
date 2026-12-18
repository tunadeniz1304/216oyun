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
        /// <summary>ART18-12: olay madalyonu için mevcut icon_ai_event_* anahtarı.</summary>
        public string IconKey = InstantEventCard.DefaultIconKey;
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

        // ART18-12 / B3: olay kartı diğer modal ailesinin diliyle giydirilir —
        // altın köşe süsleri, karanlık kadife panel, altın madalyon içinde olay
        // ikonu, ayrı efekt kartı ve tek birincil altın CTA. Sprite'lar mevcut
        // Generated anahtarlarındandır; eksikse prosedürel madalyon/glif fallback.
        public const string DefaultIconKey = "icon_ai_event_alarm_a";
        public const string ArtGlowKey = "dec_gold_glow";
        public const string ArtVignetteKey = "dec_gold_vignette";
        public const string ArtMedallionKey = "ui_g_medallion_gold";
        public const string ArtCardTextureKey = "ui_card_cream_a";
        public const string ArtCornerKey = "ui_plan_corner";
        public static readonly string[] ArtSpriteKeys =
        {
            "icon_ai_event_alarm_a", "icon_ai_event_badge_a", "icon_ai_event_bottle_a",
            "icon_ai_event_eye_a", "icon_ai_event_glove_a", "icon_ai_event_pipe_a",
            "icon_ai_event_power_a", "icon_ai_event_queue_a", "icon_ai_event_roulette_a",
            "icon_ai_event_trash_a", "icon_ai_event_trophy_a", "icon_ai_event_vipstar_a",
            "icon_ai_event_wrench_a",
            ArtGlowKey, ArtVignetteKey, ArtMedallionKey, ArtCardTextureKey, ArtCornerKey
        };
        public const float MedallionSize = 112f;
        public const float MedallionLeft = 40f;
        public const float MedallionTop = 48f;
        public const float MedallionIconSize = 72f;
        public const float ContentLeft = 184f;
        public const float ContentRight = 40f;
        public const float EffectsCardTop = 258f;
        public const float EffectsCardHeight = 140f;
        public const float CornerOrnamentLength = 30f;
        public const float CornerOrnamentThickness = 3f;
        public static readonly Color MedallionBackdropColor = UiTheme.Navy700;
        public static readonly Color EffectsCardColor = UiTheme.Hex("142132");
        public static readonly Color CornerOrnamentColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.75f);

        [System.Serializable]
        public class EventArtSpriteEntry
        {
            public string key = "";
            public Sprite sprite;
        }

        public bool IsShowing { get; private set; }
        public bool IsPreview { get; private set; }
        public string CurrentInstanceId { get; private set; }
        public string CurrentIconKey { get; private set; }

        private bool _built;
        private TextMeshProUGUI _categoryText;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _descriptionText;
        private TextMeshProUGUI _effectsText;
        private TextMeshProUGUI _actionLabel;
        private TextMeshProUGUI _medallionGlyph;
        private Image _accentImage;
        private Image _medallionGlow;
        private Outline _medallionRing;
        private Image _medallionIcon;
        private Image _medallionSurface;
        private Button _actionButton;
        private readonly List<EventArtSpriteEntry> _artSprites = new List<EventArtSpriteEntry>();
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

        /// <summary>
        /// ART18-12: olay için mevcut icon_ai_event_* madalyon anahtarı. Önce
        /// tanımdaki IconId (InstantEventBar.IconSpriteNameFor), yoksa IncidentKind
        /// eşlemesi; bilinmeyen olayda alarm ikonu güvenli fallback'tir.
        /// </summary>
        public static string IconKeyFor(ExtendedEventDefinitionData definition, EventInstanceState instance)
        {
            if (definition != null && !string.IsNullOrEmpty(definition.IconId))
            {
                string mapped = InstantEventBar.IconSpriteNameFor(definition.IconId);
                if (!string.IsNullOrEmpty(mapped)) return mapped;
            }
            IncidentKind incident = definition != null && definition.Incident != IncidentKind.None
                ? definition.Incident
                : (instance != null ? instance.Incident : IncidentKind.None);
            switch (incident)
            {
                case IncidentKind.MachineBreakdown: return "icon_ai_event_wrench_a";
                case IncidentKind.RouletteCalibration: return "icon_ai_event_roulette_a";
                case IncidentKind.ElectricOutage: return "icon_ai_event_power_a";
                case IncidentKind.PlumbingBurst: return "icon_ai_event_pipe_a";
                case IncidentKind.Dirtiness: return "icon_ai_event_trash_a";
                case IncidentKind.DoorQueue: return "icon_ai_event_queue_a";
                case IncidentKind.DrunkCustomer: return "icon_ai_event_bottle_a";
                case IncidentKind.FightStarting: return "icon_ai_event_glove_a";
                case IncidentKind.CheatSuspect: return "icon_ai_event_eye_a";
                case IncidentKind.UndercoverSpotted: return "icon_ai_event_eye_a";
                case IncidentKind.VipArrived: return "icon_ai_event_vipstar_a";
                case IncidentKind.Jackpot: return "icon_ai_event_trophy_a";
                case IncidentKind.RobberyAttempt: return "icon_ai_event_alarm_a";
                default: return DefaultIconKey;
            }
        }

        public static InstantEventCardView BuildPreview(EventInstanceState instance, ExtendedEventDefinitionData definition)
        {
            var view = new InstantEventCardView();
            view.Category = EventCategoryLabel;
            view.Title = TitleFor(definition, instance);
            view.Description = DescriptionFor(definition);
            view.ActionLabel = ActionLabelFor(definition);
            view.IsResolved = false;
            view.IconKey = IconKeyFor(definition, instance);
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
            view.IconKey = IconKeyFor(definition, instance);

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

            // QA18 / COPY18-04: skaler etkiler karar kartiyla ayni ortak
            // formatter'dan gecer (Reputation 0-5 puan, Trust/Heat yuzde).
            lines.AddRange(DecisionEffectPreview.FormatScalarEffectLines(bundle));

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
                    lines.Add("Cool " + SignedInt(attr.ComposureDelta));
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
            Sprite cardTexture = ResolveArtSprite(ArtCardTextureKey);
            if (cardTexture != null)
            {
                // Kadife panel: mevcut krem kart dokusu koyu lacivertle çarpılır.
                panelImage.sprite = cardTexture;
                panelImage.type = Image.Type.Sliced;
                panelImage.color = new Color(0.16f, 0.22f, 0.31f, 1f);
            }
            else
            {
                UiRoundedStyle.ApplySurface(panelImage, UiTheme.Navy800);
            }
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

            AddCornerOrnaments(panelObj.transform);

            // Madalyon: altın hale + yuvarlak zemin + altın halka + olay ikonu.
            Sprite glowSprite = ResolveArtSprite(ArtGlowKey);
            var glowObj = new GameObject("MedallionGlow", typeof(RectTransform), typeof(Image));
            glowObj.transform.SetParent(panelObj.transform, false);
            _medallionGlow = glowObj.GetComponent<Image>();
            _medallionGlow.sprite = glowSprite != null ? glowSprite : UiGameBits.Circle();
            _medallionGlow.color = glowSprite != null
                ? new Color(1f, 1f, 1f, 0.55f)
                : UiTheme.WithAlpha(UiTheme.Gold400, 0.14f);
            _medallionGlow.preserveAspect = true;
            _medallionGlow.raycastTarget = false;
            PlaceTopLeft(glowObj.GetComponent<RectTransform>(), MedallionLeft - 26f, MedallionTop - 26f,
                MedallionSize + 52f, MedallionSize + 52f);

            var medallionObj = new GameObject("Medallion", typeof(RectTransform), typeof(Image), typeof(Outline));
            medallionObj.transform.SetParent(panelObj.transform, false);
            var medallionRect = medallionObj.GetComponent<RectTransform>();
            PlaceTopLeft(medallionRect, MedallionLeft, MedallionTop, MedallionSize, MedallionSize);
            _medallionSurface = medallionObj.GetComponent<Image>();
            Sprite medallionSprite = ResolveArtSprite(ArtMedallionKey);
            if (medallionSprite != null)
            {
                _medallionSurface.sprite = medallionSprite;
                _medallionSurface.type = Image.Type.Simple;
                _medallionSurface.preserveAspect = true;
                _medallionSurface.color = Color.white;
            }
            else
            {
                _medallionSurface.sprite = UiGameBits.Circle();
                _medallionSurface.color = MedallionBackdropColor;
            }
            _medallionSurface.raycastTarget = false;
            _medallionRing = medallionObj.GetComponent<Outline>();
            _medallionRing.effectColor = UiTheme.Gold400;
            _medallionRing.effectDistance = new Vector2(2.5f, -2.5f);
            _medallionRing.useGraphicAlpha = false;

            var iconObj = new GameObject("MedallionIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(medallionObj.transform, false);
            _medallionIcon = iconObj.GetComponent<Image>();
            _medallionIcon.preserveAspect = true;
            _medallionIcon.raycastTarget = false;
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(MedallionIconSize, MedallionIconSize);
            iconObj.SetActive(false);

            _medallionGlyph = CreateText(medallionObj.transform, "MedallionGlyph", 46f, UiTheme.Gold400,
                TextAlignmentOptions.Center, FontStyles.Bold);
            _medallionGlyph.text = "!";
            _medallionGlyph.rectTransform.anchorMin = Vector2.zero;
            _medallionGlyph.rectTransform.anchorMax = Vector2.one;
            _medallionGlyph.rectTransform.offsetMin = Vector2.zero;
            _medallionGlyph.rectTransform.offsetMax = Vector2.zero;

            _categoryText = CreateText(panelObj.transform, "CategoryText", 14f, UiTheme.Gold400,
                TextAlignmentOptions.Left, FontStyles.Bold);
            _categoryText.characterSpacing = 2f;
            _categoryText.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTopLeft(_categoryText.rectTransform, ContentLeft, 44f, 360f, 24f);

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

            _titleText = CreateText(panelObj.transform, "TitleText", 30f, UiTheme.Light100,
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            _titleText.enableAutoSizing = true;
            _titleText.fontSizeMax = 30f;
            _titleText.fontSizeMin = 22f;
            _titleText.textWrappingMode = TextWrappingModes.Normal;
            _titleText.overflowMode = TextOverflowModes.Ellipsis;
            _titleText.lineSpacing = 0f;
            PlaceTopLeft(_titleText.rectTransform, ContentLeft, 70f,
                CardWidth - ContentLeft - 64f, 66f);

            var dividerObj = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            dividerObj.transform.SetParent(panelObj.transform, false);
            var dividerImage = dividerObj.GetComponent<Image>();
            dividerImage.color = UiTheme.GoldBorder;
            dividerImage.raycastTarget = false;
            var dividerRect = dividerObj.GetComponent<RectTransform>();
            PlaceTopLeft(dividerRect, ContentLeft, 140f, CardWidth - ContentLeft - ContentRight, 2f);

            _descriptionText = CreateText(panelObj.transform, "DescriptionText", 19f, UiTheme.ModalBodyText,
                TextAlignmentOptions.TopLeft, FontStyles.Normal);
            _descriptionText.enableAutoSizing = true;
            _descriptionText.fontSizeMax = 19f;
            _descriptionText.fontSizeMin = 14f;
            _descriptionText.textWrappingMode = TextWrappingModes.Normal;
            _descriptionText.overflowMode = TextOverflowModes.Ellipsis;
            _descriptionText.lineSpacing = 6f;
            PlaceTopLeft(_descriptionText.rectTransform, ContentLeft, 152f,
                CardWidth - ContentLeft - ContentRight, 96f);

            // Efekt kartı: koyu kadife alt kart + ince altın çerçeve, başlık ve satırlar.
            var effectsCardObj = new GameObject("EffectsCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            effectsCardObj.transform.SetParent(panelObj.transform, false);
            var effectsCardRect = effectsCardObj.GetComponent<RectTransform>();
            PlaceTopLeft(effectsCardRect, 40f, EffectsCardTop, CardWidth - 80f, EffectsCardHeight);
            var effectsCardImage = effectsCardObj.GetComponent<Image>();
            UiRoundedStyle.ApplySurface(effectsCardImage, EffectsCardColor);
            effectsCardImage.raycastTarget = false;
            var effectsCardOutline = effectsCardObj.GetComponent<Outline>();
            effectsCardOutline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.45f);
            effectsCardOutline.effectDistance = new Vector2(1.5f, -1.5f);
            effectsCardOutline.useGraphicAlpha = false;

            var effectsLabel = CreateText(effectsCardObj.transform, "EffectsLabel", 14f, UiTheme.Gold400,
                TextAlignmentOptions.Left, FontStyles.Bold);
            effectsLabel.text = "EFFECTS";
            effectsLabel.characterSpacing = 2f;
            effectsLabel.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTopLeft(effectsLabel.rectTransform, 20f, 12f, 300f, 22f);

            _effectsText = CreateText(effectsCardObj.transform, "EffectsText", 18f, UiTheme.Light100,
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            _effectsText.enableAutoSizing = true;
            _effectsText.fontSizeMax = 18f;
            _effectsText.fontSizeMin = 12f;
            _effectsText.textWrappingMode = TextWrappingModes.Normal;
            _effectsText.overflowMode = TextOverflowModes.Ellipsis;
            _effectsText.lineSpacing = 6f;
            PlaceTopLeft(_effectsText.rectTransform, 20f, 40f,
                CardWidth - 80f - 40f, EffectsCardHeight - 52f);

            // Altın birincil CTA; alt çerçeveden 30 px payla tek eylem.
            var actionObj = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
            actionObj.transform.SetParent(panelObj.transform, false);
            var actionRect = actionObj.GetComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(0f, 0f);
            actionRect.anchorMax = new Vector2(1f, 0f);
            actionRect.pivot = new Vector2(0.5f, 0f);
            actionRect.offsetMin = new Vector2(40f, 30f);
            actionRect.offsetMax = new Vector2(-40f, 88f);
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

        private void AddCornerOrnaments(Transform panel)
        {
            AddCorner(panel, "CornerTL", 14f, 14f, 1f, 1f);
            AddCorner(panel, "CornerTR", CardWidth - 14f, 14f, -1f, 1f);
            AddCorner(panel, "CornerBL", 14f, CardHeight - 14f, 1f, -1f);
            AddCorner(panel, "CornerBR", CardWidth - 14f, CardHeight - 14f, -1f, -1f);
        }

        private void AddCorner(Transform panel, string name, float x, float y, float dirX, float dirY)
        {
            Sprite corner = ResolveArtSprite(ArtCornerKey);
            if (corner != null)
            {
                var cornerObj = new GameObject(name, typeof(RectTransform), typeof(Image));
                cornerObj.transform.SetParent(panel, false);
                var img = cornerObj.GetComponent<Image>();
                img.sprite = corner;
                img.preserveAspect = true;
                img.color = CornerOrnamentColor;
                img.raycastTarget = false;
                PlaceTopLeft(cornerObj.GetComponent<RectTransform>(),
                    dirX > 0f ? x : x - CornerOrnamentLength * 1.6f,
                    dirY > 0f ? y : y - CornerOrnamentLength * 1.6f,
                    CornerOrnamentLength * 1.6f, CornerOrnamentLength * 1.6f);
                return;
            }
            float hx = dirX > 0f ? x : x - CornerOrnamentLength;
            float vy = dirY > 0f ? y : y - CornerOrnamentThickness;
            var hObj = new GameObject(name + "_H", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(panel, false);
            var hImage = hObj.GetComponent<Image>();
            hImage.color = CornerOrnamentColor;
            hImage.raycastTarget = false;
            PlaceTopLeft(hObj.GetComponent<RectTransform>(), hx, vy, CornerOrnamentLength, CornerOrnamentThickness);
            float vx = dirX > 0f ? x : x - CornerOrnamentThickness;
            float hy = dirY > 0f ? y : y - CornerOrnamentLength;
            var vObj = new GameObject(name + "_V", typeof(RectTransform), typeof(Image));
            vObj.transform.SetParent(panel, false);
            var vImage = vObj.GetComponent<Image>();
            vImage.color = CornerOrnamentColor;
            vImage.raycastTarget = false;
            PlaceTopLeft(vObj.GetComponent<RectTransform>(), vx, hy, CornerOrnamentThickness, CornerOrnamentLength);
        }

        public void SetArtSprites(List<EventArtSpriteEntry> entries)
        {
            _artSprites.Clear();
            if (entries == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                EventArtSpriteEntry e = entries[i];
                if (e == null || string.IsNullOrEmpty(e.key) || e.sprite == null) continue;
                _artSprites.Add(new EventArtSpriteEntry { key = e.key, sprite = e.sprite });
            }
        }

        private Sprite ResolveArtSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < _artSprites.Count; i++)
            {
                EventArtSpriteEntry e = _artSprites[i];
                if (e != null && e.sprite != null && string.Equals(e.key, key, System.StringComparison.OrdinalIgnoreCase))
                    return e.sprite;
            }
            // Rebuild öncesi prefab'da referans yoksa Resources yedeği (madalyon halesi).
            if (key == ArtGlowKey || key == ArtVignetteKey)
                return Resources.Load<Sprite>("DecisionArt/" + key);
            return null;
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
            ApplyMedallion(view.IconKey, view.IsResolved, view.Title);
            IsShowing = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            // A11Y18-01: anlık olay kartı ilk odak + odak tuzağı + Esc ile kapatma.
            FocusNavigator.OpenPanel(this, gameObject, null, delegate
            {
                if (IsShowing) Hide();
            });
        }

        private void ApplyMedallion(string iconKey, bool resolved, string title)
        {
            CurrentIconKey = string.IsNullOrEmpty(iconKey) ? DefaultIconKey : iconKey;
            Sprite icon = ResolveArtSprite(CurrentIconKey);
            if (_medallionIcon != null)
            {
                _medallionIcon.sprite = icon;
                _medallionIcon.enabled = icon != null;
                _medallionIcon.gameObject.SetActive(icon != null);
                _medallionIcon.color = Color.white;
            }
            if (_medallionGlyph != null)
            {
                bool showGlyph = icon == null;
                _medallionGlyph.gameObject.SetActive(showGlyph);
                if (showGlyph)
                {
                    string letter = !string.IsNullOrEmpty(title) ? title.Substring(0, 1).ToUpperInvariant() : "!";
                    _medallionGlyph.text = string.IsNullOrEmpty(letter) ? "!" : letter;
                    _medallionGlyph.color = UiTheme.Gold400;
                }
            }
            if (_medallionRing != null)
                _medallionRing.effectColor = resolved ? UiTheme.Green500 : UiTheme.Gold400;
            if (_medallionGlow != null && _medallionGlow.sprite != null)
            {
                bool resourceGlow = _medallionGlow.sprite.name.IndexOf("Circle", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || _medallionGlow.sprite.name.IndexOf("circle", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (resourceGlow)
                    _medallionGlow.color = UiTheme.WithAlpha(resolved ? UiTheme.Green500 : UiTheme.Gold400, 0.14f);
            }
        }

        public void Hide()
        {
            FocusNavigator.CloseScope(this);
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
