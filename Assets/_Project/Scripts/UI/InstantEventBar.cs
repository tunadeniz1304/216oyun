using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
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
        private const float RowWidth = HudLayout.EventLogWidth - 24f;
        private const float RowHeight = 38f;
        private const float RowSpacing = 4f;
        private const float CardBaseHeight = 56f;

        private GameSession _session;
        private EventManager _eventManager;
        private Transform _iconsRoot;
        private GameObject _cardObject;
        private readonly Dictionary<string, GameObject> _iconByInstance = new Dictionary<string, GameObject>();

        public int VisibleIconCount { get { return _iconByInstance.Count; } }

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
                    int rows = Mathf.Min(_iconByInstance.Count, 5);
                    var rect = _cardObject.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        rect.sizeDelta = new Vector2(HudLayout.EventLogWidth,
                            CardBaseHeight + rows * RowHeight + (rows - 1) * RowSpacing + 10f);
                    }
                }
            }
        }

        private void CreateIcon(EventInstanceState instance)
        {
            string instanceId = instance.InstanceId;
            string label = LabelFor(instance);

            // Satır: krem kapsül içinde ikon + kısa olay metni; tamamı tıklanabilir.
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
            image.color = UiTheme.Cream200;
            var button = rowObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.98f, 0.92f, 1f),
                pressedColor = new Color(0.90f, 0.87f, 0.80f, 1f),
                selectedColor = new Color(1f, 0.98f, 0.92f, 1f),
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

            // İkon (26 px, AI olay ikonu) veya "!" yedeği; metinle arasında 8 px.
            Sprite iconSprite = ResolveIconSprite(instance);
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(rowObj.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(4f, 0f);
            iconRect.sizeDelta = new Vector2(26f, 26f);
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
                iconImage.color = UiTheme.Gold400;
                var markObj = new GameObject("Mark", typeof(RectTransform));
                markObj.transform.SetParent(iconObj.transform, false);
                var markRect = markObj.GetComponent<RectTransform>();
                markRect.anchorMin = Vector2.zero;
                markRect.anchorMax = Vector2.one;
                markRect.offsetMin = Vector2.zero;
                markRect.offsetMax = Vector2.zero;
                var mark = markObj.AddComponent<TextMeshProUGUI>();
                mark.text = "!";
                mark.fontSize = 22f;
                mark.alignment = TextAlignmentOptions.Center;
                mark.verticalAlignment = VerticalAlignmentOptions.Middle;
                mark.color = UiTheme.Ink900;
                UiFontRegistry.ApplyBold(mark);
            }

            var captionObj = new GameObject("Caption", typeof(RectTransform));
            captionObj.transform.SetParent(rowObj.transform, false);
            var captionRect = captionObj.GetComponent<RectTransform>();
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = new Vector2(38f, 0f);
            captionRect.offsetMax = new Vector2(-6f, 0f);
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
            caption.color = UiTheme.Ink900;
            caption.raycastTarget = false;
            UiFontRegistry.ApplySemiBold(caption);

            _iconByInstance[instanceId] = rowObj;
        }

        private void UpdateCaption(GameObject row, EventInstanceState instance)
        {
            if (row == null) return;
            TextMeshProUGUI caption = row.GetComponentInChildren<TextMeshProUGUI>(true);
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
