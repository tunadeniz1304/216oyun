using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Anlık olay ikon çubuğu (MASTER "anlık olaylar (ikonla)"): EventManager
    /// ikon spawn ettiğinde buton çıkar; tıklama hazırlıklı aksiyonu uygular
    /// (teknisyen/fedai varsa otomatik çözülmüş olur, yoksa varsayılan çözüm).
    /// Oyun durmaz — gece gerçek zamanlı akmaya devam eder.
    /// </summary>
    public class InstantEventBar : MonoBehaviour
    {
        private GameSession _session;
        private EventManager _eventManager;
        private Transform _iconsRoot;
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
            _iconsRoot = UiLookup.FindChild(transform, "IconsRoot");
            if (_session == null) _session = GameSession.Instance;
            Subscribe();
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

        /// <summary>State.ActiveInstantEvents'i ikonlarla eşitler (pull modeli, ARCH §7).</summary>
        public void Refresh()
        {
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
            }

            var stale = new List<string>();
            foreach (var pair in _iconByInstance)
            {
                if (!wanted.Contains(pair.Key)) stale.Add(pair.Key);
            }
            for (int i = 0; i < stale.Count; i++)
            {
                Destroy(_iconByInstance[stale[i]]);
                _iconByInstance.Remove(stale[i]);
            }
        }

        // BUG-R3-03: ikon artik liste satiri degil; her olay sabit 112x144'luk
        // bir kapsayicida 96x96 kare dugme + altinda en fazla 2 satirlik kisa
        // etiket tasir. Boylece etiket dikey ezilmez, dugme her zaman tiklanabilir.
        private const float ItemWidth = 112f;
        private const float ItemHeight = 144f;
        private const float IconButtonSize = 96f;

        private void CreateIcon(EventInstanceState instance)
        {
            string instanceId = instance.InstanceId;
            string label = LabelFor(instance);

            var itemObj = new GameObject("InstantIcon", typeof(RectTransform));
            itemObj.transform.SetParent(_iconsRoot, false);
            var itemRect = itemObj.GetComponent<RectTransform>();
            itemRect.sizeDelta = new Vector2(ItemWidth, ItemHeight);
            var element = itemObj.AddComponent<LayoutElement>();
            element.preferredWidth = ItemWidth;
            element.minWidth = ItemWidth;
            element.preferredHeight = ItemHeight;
            element.minHeight = ItemHeight;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;

            var buttonObj = new GameObject("IconButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObj.transform.SetParent(itemObj.transform, false);
            var buttonRect = buttonObj.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 1f);
            buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = Vector2.zero;
            buttonRect.sizeDelta = new Vector2(IconButtonSize, IconButtonSize);
            var image = buttonObj.GetComponent<Image>();
            image.color = new Color(0.55f, 0.42f, 0.20f, 1f);
            var button = buttonObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                if (_eventManager != null) _eventManager.ResolveInstantAction(instanceId);
                if (_session != null) _session.RaiseStateChanged();
                Refresh();
            });

            var markObj = new GameObject("Label", typeof(RectTransform));
            markObj.transform.SetParent(buttonObj.transform, false);
            var markRect = markObj.GetComponent<RectTransform>();
            markRect.anchorMin = Vector2.zero;
            markRect.anchorMax = Vector2.one;
            markRect.offsetMin = new Vector2(4f, 2f);
            markRect.offsetMax = new Vector2(-4f, -2f);
            var mark = markObj.AddComponent<TextMeshProUGUI>();
            mark.text = "!";
            mark.fontSize = 56f;
            mark.fontSizeMax = 56f;
            mark.fontSizeMin = 18f;
            mark.enableAutoSizing = true;
            mark.alignment = TextAlignmentOptions.Center;
            mark.verticalAlignment = VerticalAlignmentOptions.Middle;
            mark.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            UiFontRegistry.ApplyBody(mark);

            // Olay ikonu (EventCard.IconSprite): varsa kare butonda goster,
            // "!" metin yedegini gizle; yoksa metin yedegi kalir.
            Sprite iconSprite = ResolveIconSprite(instance);
            if (iconSprite != null)
            {
                markObj.SetActive(false);
                var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(buttonObj.transform, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = Vector2.zero;
                iconRect.anchorMax = Vector2.one;
                iconRect.offsetMin = new Vector2(8f, 8f);
                iconRect.offsetMax = new Vector2(-8f, -8f);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = iconSprite;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                iconImage.color = Color.white;
            }

            var captionObj = new GameObject("Caption", typeof(RectTransform));
            captionObj.transform.SetParent(itemObj.transform, false);
            var captionRect = captionObj.GetComponent<RectTransform>();
            captionRect.anchorMin = new Vector2(0f, 1f);
            captionRect.anchorMax = new Vector2(1f, 1f);
            captionRect.offsetMin = new Vector2(4f, -(IconButtonSize + 44f));
            captionRect.offsetMax = new Vector2(-4f, -(IconButtonSize + 4f));
            var caption = captionObj.AddComponent<TextMeshProUGUI>();
            caption.text = label;
            caption.fontSize = 20f;
            caption.fontSizeMax = 20f;
            caption.fontSizeMin = 12f;
            caption.enableAutoSizing = true;
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            caption.maxVisibleLines = 2;
            caption.alignment = TextAlignmentOptions.Center;
            caption.verticalAlignment = VerticalAlignmentOptions.Top;
            caption.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            UiFontRegistry.ApplyBody(caption);

            _iconByInstance[instanceId] = itemObj;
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
