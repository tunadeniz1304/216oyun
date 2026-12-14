using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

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

        private void CreateIcon(EventInstanceState instance)
        {
            string instanceId = instance.InstanceId;
            string label = LabelFor(instance);
            var button = UiLookup.CreateListButton(_iconsRoot, label, delegate
            {
                AudioManager.Click();
                if (_eventManager != null) _eventManager.ResolveInstantAction(instanceId);
                if (_session != null) _session.RaiseStateChanged();
                Refresh();
            }, null);
            if (button != null)
            {
                _iconByInstance[instanceId] = button.gameObject;
            }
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
