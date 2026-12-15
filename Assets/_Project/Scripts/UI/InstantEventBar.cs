using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Anlık olay günlüğü (RP-2, R-15): sol üstte OBJECTIVES altındaki krem
    /// EVENT LOG kartı. EventManager ikon spawn ettiğinde satır çıkar
    /// (ikon 28 px + olay metni 18 px + kalan süre); satıra tıklama hazırlıklı
    /// aksiyonu uygular (teknisyen/fedai varsa otomatik çözülmüş olur, yoksa
    /// varsayılan çözüm). Oyun durmaz — gece gerçek zamanlı akmaya devam eder.
    /// </summary>
    public class InstantEventBar : MonoBehaviour
    {
        // FIX-18 (VP9-12 / BUG-R10-03): ikon 26 px'te kayboluyordu; 40 px ikon,
        // 44 px lacivert+altin plaka, altin/krem cerceveli krem satir ve hover
        // altin halkasi ile tiklanabilir satir net ayirt edilir.
        public const float RowWidth = HudLayout.EventLogWidth - 24f;
        public const float RowHeight = 48f;
        public const float RowSpacing = HudLayout.EventLogRowSpacing;
        public const float CardBaseHeight = 56f;
        public const float IconSize = 40f;
        public const float IconSizeMin = 36f;
        public const float IconSizeMax = 44f;
        public const float IconPlateSize = 44f;
        public const float IconPlateX = 2f;
        public const float CaptionLeft = 54f;
        public const float RowFrameThickness = 2f;
        public const float HoverRingThickness = 3f;
        public const int MaxVisibleRows = HudLayout.EventLogVisibleRows;
        public const string FallbackGlyphText = "!";

        public static readonly Color RowSurfaceColor = UiTheme.Cream100;
        public static readonly Color RowFrameColor = UiTheme.GoldBorder;
        public static readonly Color RowHoverRingColor = UiTheme.Gold400;
        public static readonly Color IconPlateColor = UiTheme.Navy800;
        public static readonly Color IconFrameColor = UiTheme.Gold400;
        public static readonly Color CaptionColor = UiTheme.Ink900;
        public static readonly Color FallbackGlyphColor = UiTheme.Gold400;

        private GameSession _session;
        private EventManager _eventManager;
        private Transform _iconsRoot;
        private GameObject _cardObject;
        private readonly Dictionary<string, GameObject> _iconByInstance = new Dictionary<string, GameObject>();

        public int VisibleIconCount { get { return _iconByInstance.Count; } }

        /// <summary>Kart yuksekligi (HudLayout ile tek kaynak).</summary>
        public static float CardHeightForRows(int rows)
        {
            return HudLayout.EventLogCardRect(rows).height;
        }

        /// <summary>
        /// Anlik olay iconId -> Generated art dosya adi. ContentAssetGenerator'daki
        /// EventIconStems tablosuyla birebir ayni; testler tum anlik olaylarin
        /// ikon dosyasina ve EventCard.IconSprite guid'ine cozuldugunu dogrular.
        /// </summary>
        public static string IconSpriteNameFor(string iconId)
        {
            switch (iconId)
            {
                case "wrench_red": return "icon_ai_event_wrench_a";
                case "warning_yellow": return "icon_ai_event_roulette_a";
                case "power_dark": return "icon_ai_event_power_a";
                case "water_drop": return "icon_ai_event_pipe_a";
                case "trash_pile": return "icon_ai_event_trash_a";
                case "crowd_bubble": return "icon_ai_event_queue_a";
                case "bottle": return "icon_ai_event_bottle_a";
                case "fist": return "icon_ai_event_glove_a";
                case "eye": return "icon_ai_event_eye_a";
                case "badge": return "icon_ai_event_badge_a";
                case "star": return "icon_ai_event_vipstar_a";
                case "jackpot_burst": return "icon_ai_event_trophy_a";
                case "alarm": return "icon_ai_event_alarm_a";
                default: return "";
            }
        }

        public void Bind(GameSession session, EventManager eventManager)
        {
            Unsubscribe();
            _session = session;
            _eventManager = eventManager;
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            ResolveRoots();
            if (_session == null) _session = GameSession.Instance;
            Subscribe();
        }

        private void ResolveRoots()
        {
            if (_iconsRoot == null) _iconsRoot = UiLookup.FindChild(transform, "IconsRoot");
            if (_cardObject == null)
            {
                Transform card = UiLookup.FindChild(transform, "EventLogCard");
                if (card == null && _iconsRoot != null) card = _iconsRoot.parent;
                _cardObject = card != null ? card.gameObject : null;
            }
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (_eventManager == null) return;
            _eventManager.InstantSpawned -= OnSpawned;
            _eventManager.InstantSpawned += OnSpawned;
            _eventManager.InstantResolved -= OnResolved;
            _eventManager.InstantResolved += OnResolved;
            _eventManager.InstantEscalated -= OnEscalated;
            _eventManager.InstantEscalated += OnEscalated;
        }

        private void Unsubscribe()
        {
            if (_eventManager == null) return;
            _eventManager.InstantSpawned -= OnSpawned;
            _eventManager.InstantResolved -= OnResolved;
            _eventManager.InstantEscalated -= OnEscalated;
        }

        private void OnSpawned(EventInstanceState instance)
        {
            Refresh();
        }

        private void OnResolved(EventInstanceState instance)
        {
            Refresh();
        }

        private void OnEscalated(EventsTickResult result)
        {
            Refresh();
        }

        /// <summary>State.ActiveInstantEvents'i EVENT LOG satırlarıyla eşitler (pull modeli, ARCH §7).</summary>
        public void Refresh()
        {
            ResolveRoots();
            GameState state = _session != null ? _session.State : null;
            if (state == null || _iconsRoot == null) return;

            var wanted = new HashSet<string>();
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (instance == null || instance.IsResolved) continue;
                wanted.Add(instance.InstanceId);
                if (!_iconByInstance.ContainsKey(instance.InstanceId))
                {
                    if (_iconByInstance.Count >= MaxVisibleRows) continue;
                    CreateIcon(instance);
                }
                else
                {
                    // Kalan süre etiketi her yenilemede güncellenir.
                    UpdateCaption(_iconByInstance[instance.InstanceId], instance);
                }
            }

            var stale = new List<string>();
            foreach (var pair in _iconByInstance)
            {
                if (!wanted.Contains(pair.Key)) stale.Add(pair.Key);
            }
            for (int i = 0; i < stale.Count; i++)
            {
                if (_iconByInstance[stale[i]] != null) Destroy(_iconByInstance[stale[i]]);
                _iconByInstance.Remove(stale[i]);
            }

            if (_cardObject != null)
            {
                bool any = _iconByInstance.Count > 0;
                if (_cardObject.activeSelf != any) _cardObject.SetActive(any);
                if (any)
                {
                    int rows = Mathf.Min(_iconByInstance.Count, MaxVisibleRows);
                    var rect = _cardObject.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        rect.sizeDelta = new Vector2(HudLayout.EventLogWidth, CardHeightForRows(rows));
                    }
                }
            }
        }

        private void CreateIcon(EventInstanceState instance)
        {
            string instanceId = instance.InstanceId;
            string label = LabelFor(instance);

            // Satir: altin cerceveli krem kapsul + lacivert/altin ikon plakasi
            // + kisa olay metni; tamami tiklanabilir, hover'da altin halka yanar.
            var rowObj = new GameObject("InstantIcon", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            rowObj.transform.SetParent(_iconsRoot, false);
            var rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(RowWidth, RowHeight);
            var element = rowObj.GetComponent<LayoutElement>();
            element.preferredWidth = RowWidth;
            element.minWidth = RowWidth;
            element.preferredHeight = RowHeight;
            element.minHeight = RowHeight;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;

            var image = rowObj.GetComponent<Image>();
            image.color = RowSurfaceColor;
            var frame = rowObj.AddComponent<Outline>();
            frame.effectColor = RowFrameColor;
            frame.effectDistance = new Vector2(RowFrameThickness, -RowFrameThickness);
            frame.useGraphicAlpha = false;
            var button = rowObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.95f, 0.86f, 1f),
                pressedColor = new Color(0.90f, 0.84f, 0.72f, 1f),
                selectedColor = new Color(1f, 0.95f, 0.86f, 1f),
                disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                if (_eventManager != null) _eventManager.ResolveInstantAction(instanceId);
                if (_session != null) _session.RaiseStateChanged();
                Refresh();
            });
            rowObj.AddComponent<UiButtonHover>();

            // Ikon plakasi: 44 px lacivert kare + 2 px altin cerceve; icinde 40 px
            // ikon (veya sprite yoksa altin "!" yedegi). EVENT LOG basligiyla sol
            // kenar hizali: kart 26 + ic bosluk 12 + plaka 2 = baslik 26 + 14 = 40.
            Sprite iconSprite = ResolveIconSprite(instance);
            var plateObj = new GameObject("IconPlate", typeof(RectTransform), typeof(Image));
            plateObj.transform.SetParent(rowObj.transform, false);
            var plateRect = plateObj.GetComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(0f, 0.5f);
            plateRect.anchorMax = new Vector2(0f, 0.5f);
            plateRect.pivot = new Vector2(0f, 0.5f);
            plateRect.anchoredPosition = new Vector2(IconPlateX, 0f);
            plateRect.sizeDelta = new Vector2(IconPlateSize, IconPlateSize);
            var plateImage = plateObj.GetComponent<Image>();
            plateImage.color = IconPlateColor;
            plateImage.raycastTarget = false;
            var plateFrame = plateObj.AddComponent<Outline>();
            plateFrame.effectColor = IconFrameColor;
            plateFrame.effectDistance = new Vector2(RowFrameThickness, -RowFrameThickness);
            plateFrame.useGraphicAlpha = false;

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(plateObj.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);
            var iconImage = iconObj.GetComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            if (iconSprite != null)
            {
                iconImage.sprite = iconSprite;
                iconImage.color = Color.white;
            }
            else
            {
                iconImage.color = new Color(1f, 1f, 1f, 0f);
                var markObj = new GameObject("Mark", typeof(RectTransform));
                markObj.transform.SetParent(plateObj.transform, false);
                var markRect = markObj.GetComponent<RectTransform>();
                markRect.anchorMin = Vector2.zero;
                markRect.anchorMax = Vector2.one;
                markRect.offsetMin = Vector2.zero;
                markRect.offsetMax = Vector2.zero;
                var mark = markObj.AddComponent<TextMeshProUGUI>();
                mark.text = FallbackGlyphText;
                mark.fontSize = 30f;
                mark.alignment = TextAlignmentOptions.Center;
                mark.verticalAlignment = VerticalAlignmentOptions.Middle;
                mark.color = FallbackGlyphColor;
                mark.raycastTarget = false;
                UiFontRegistry.ApplyBold(mark);
            }

            var captionObj = new GameObject("Caption", typeof(RectTransform));
            captionObj.transform.SetParent(rowObj.transform, false);
            var captionRect = captionObj.GetComponent<RectTransform>();
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = new Vector2(CaptionLeft, 0f);
            captionRect.offsetMax = new Vector2(-8f, 0f);
            var caption = captionObj.AddComponent<TextMeshProUGUI>();
            caption.text = label;
            // BUG-R7: olay etiketi okunur ve kesilmez — 20 px SemiBold koyu
            // mürekkep, gerekirse 13 px'e kadar tek satırda kucultur.
            caption.fontSize = 20f;
            caption.fontSizeMax = 20f;
            caption.fontSizeMin = 13f;
            caption.enableAutoSizing = true;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            caption.alignment = TextAlignmentOptions.Left;
            caption.verticalAlignment = VerticalAlignmentOptions.Middle;
            caption.color = CaptionColor;
            caption.raycastTarget = false;
            UiFontRegistry.ApplySemiBold(caption);

            // Hover altin halkasi: 3 px parlak altin kenarlar; varsayilan gizli,
            // satira gelince gorunur (tiklanabilirlik affordu).
            var hoverRing = new GameObject("HoverRing", typeof(RectTransform));
            hoverRing.transform.SetParent(rowObj.transform, false);
            var ringRect = hoverRing.GetComponent<RectTransform>();
            ringRect.anchorMin = Vector2.zero;
            ringRect.anchorMax = Vector2.one;
            ringRect.offsetMin = Vector2.zero;
            ringRect.offsetMax = Vector2.zero;
            CreateRingBar(hoverRing.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, HoverRingThickness));
            CreateRingBar(hoverRing.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, HoverRingThickness));
            CreateRingBar(hoverRing.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(HoverRingThickness, 0f));
            CreateRingBar(hoverRing.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(1f, 0.5f), new Vector2(HoverRingThickness, 0f));
            hoverRing.SetActive(false);

            var trigger = rowObj.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(delegate { if (hoverRing != null) hoverRing.SetActive(true); });
            trigger.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(delegate { if (hoverRing != null) hoverRing.SetActive(false); });
            trigger.triggers.Add(exit);

            _iconByInstance[instanceId] = rowObj;
        }

        private static void CreateRingBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 sizeDelta)
        {
            var bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            var rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = sizeDelta;
            var img = bar.GetComponent<Image>();
            img.color = RowHoverRingColor;
            img.raycastTarget = false;
        }

        private void UpdateCaption(GameObject row, EventInstanceState instance)
        {
            if (row == null) return;
            Transform captionTransform = row.transform.Find("Caption");
            TextMeshProUGUI caption = captionTransform != null
                ? captionTransform.GetComponent<TextMeshProUGUI>()
                : row.GetComponentInChildren<TextMeshProUGUI>(true);
            if (caption != null) caption.text = LabelFor(instance);
        }

        // EventManager.EventCards SO listesinde olay kartini bulup baglanmis
        // ikonu doner: once kart Id eslesmesi, sonra tanim IconId eslesmesi.
        // Kart listesi yoksa / ikon baglanmamissa null (metin yedegi).
        private Sprite ResolveIconSprite(EventInstanceState instance)
        {
            if (_eventManager == null || _eventManager.EventCards == null || instance == null) return null;
            var cards = _eventManager.EventCards;
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card != null && card.IconSprite != null && card.Id == instance.EventDefinitionId)
                {
                    return card.IconSprite;
                }
            }
            ExtendedEventDefinitionData def = _eventManager.GetDefinition(instance.EventDefinitionId);
            if (def != null && !string.IsNullOrEmpty(def.IconId))
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    EventCard card = cards[i];
                    if (card != null && card.IconSprite != null && card.IconId == def.IconId)
                    {
                        return card.IconSprite;
                    }
                }
            }
            return null;
        }

        private string LabelFor(EventInstanceState instance)
        {
            string title = instance.Incident.ToString();
            if (_eventManager != null)
            {
                ExtendedEventDefinitionData def = _eventManager.GetDefinition(instance.EventDefinitionId);
                if (def != null && !string.IsNullOrEmpty(def.TitleEn)) title = def.TitleEn;
            }
            if (instance.SecondsToEscalate > 0f)
            {
                return title + " (" + Mathf.CeilToInt(instance.SecondsToEscalate) + "s)";
            }
            return title;
        }
    }
}
