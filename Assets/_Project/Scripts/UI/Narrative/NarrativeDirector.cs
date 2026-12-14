using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Anlatim yonetmeni (W3/D-20): NarrativeTriggers'i gece olaylarina
    /// baglar ve bulunan parcalari sirayla gosterir (oncesi: ara sahne,
    /// sonra gazete, en son telefon). Paneller kapalip Closed/Finished
    /// firlatinca kuyruktaki sonraki parca acilir; gosterilen parca
    /// GameState bayragiyle isaretlenir (MarkSeen) boylece ayni buyuk an
    /// ikinci kez oynatilmaz. Sahne girisinde de bir kez degerlendirir:
    /// ilk mekan acilisi gibi durumdan tureyen buyuk anlar, mekan
    /// sahnesine ilk giriste ara sahneyle karsilanir.
    /// </summary>
    public class NarrativeDirector : MonoBehaviour
    {
        private readonly List<NarrativeEvent> _queue = new List<NarrativeEvent>();
        private readonly HashSet<string> _queuedKeys = new HashSet<string>();
        private NarrativeContent _content;
        private GameSession _session;
        private NightController _nightController;
        private NewspaperPanel _newspaper;
        private PhoneCallPanel _phone;
        private CutscenePlayer _cutscene;
        private NightReport _pendingReport;
        private bool _wired;
        private bool _showing;
        // Baska modal (gece raporu / karar karti / siralama paneli) acikken
        // parca baslatilmaz; modal kapaninca Update kuyrugu surdurur (tek modal).
        private bool _waitingForModal;
        private NightReportPanel _reportPanel;
        private DecisionEventCard _decisionCard;
        private RankingPanel _rankingPanel;

        public int QueuedCount
        {
            get { return _queue.Count; }
        }

        public bool IsShowing
        {
            get { return _showing; }
        }

        public void Bind(GameSession session, NarrativeContent content)
        {
            Unwire();
            _session = session;
            _content = content ?? LoadContent();
            Wire();
        }

        private void Awake()
        {
            _content = LoadContent();
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Wire();
            EvaluateNow();
        }

        private void OnDisable()
        {
            Unwire();
        }

        private void Wire()
        {
            if (_wired) return;
            if (_session == null) _session = GameSession.Instance;
            if (_session != null)
            {
                _session.PhaseChanged += OnPhaseChanged;
            }

            if (_nightController == null)
            {
                _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            }
            if (_nightController != null)
            {
                _nightController.NightFinished += OnNightFinished;
            }

            if (_newspaper == null) _newspaper = FindAnyObjectByType<NewspaperPanel>(FindObjectsInactive.Include);
            if (_phone == null) _phone = FindAnyObjectByType<PhoneCallPanel>(FindObjectsInactive.Include);
            if (_cutscene == null) _cutscene = FindAnyObjectByType<CutscenePlayer>(FindObjectsInactive.Include);
            if (_newspaper != null) _newspaper.Closed += OnPanelClosed;
            if (_phone != null) _phone.Closed += OnPanelClosed;
            if (_cutscene != null) _cutscene.Finished += OnPanelClosed;

            _wired = true;
        }

        private void Unwire()
        {
            if (!_wired) return;
            if (_session != null) _session.PhaseChanged -= OnPhaseChanged;
            if (_nightController != null) _nightController.NightFinished -= OnNightFinished;
            if (_newspaper != null) _newspaper.Closed -= OnPanelClosed;
            if (_phone != null) _phone.Closed -= OnPanelClosed;
            if (_cutscene != null) _cutscene.Finished -= OnPanelClosed;
            _wired = false;
        }

        private void OnNightFinished(NightReport report)
        {
            _pendingReport = report;
            EvaluateNow(report);
        }

        private void OnPhaseChanged(NightPhase previous, NightPhase next)
        {
            if (next == NightPhase.Report || next == NightPhase.Plan)
            {
                EvaluateNow(_pendingReport);
                _pendingReport = null;
            }
        }

        /// <summary>Su anki durum + (varsa) gece raporuyla tetikleri degerlendirir.</summary>
        public void EvaluateNow()
        {
            EvaluateNow(null);
        }

        public void EvaluateNow(NightReport report)
        {
            if (_session == null) _session = GameSession.Instance;
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            if (_content == null) _content = LoadContent();

            List<NarrativeEvent> found = NarrativeTriggers.Evaluate(state, report, _content);
            for (int i = 0; i < found.Count; i++)
            {
                NarrativeEvent narrativeEvent = found[i];
                if (narrativeEvent == null || string.IsNullOrEmpty(narrativeEvent.SeenKey)) continue;
                if (_queuedKeys.Contains(narrativeEvent.SeenKey)) continue;
                _queuedKeys.Add(narrativeEvent.SeenKey);
                _queue.Add(narrativeEvent);
            }
            SortQueue();
            ShowNext();
        }

        private void SortQueue()
        {
            // Once ara sahne, sonra gazete, en son telefon; ayni turde gece sirasi.
            _queue.Sort(delegate (NarrativeEvent a, NarrativeEvent b)
            {
                int pa = KindPriority(a.Kind);
                int pb = KindPriority(b.Kind);
                if (pa != pb) return pa.CompareTo(pb);
                return a.NightNumber.CompareTo(b.NightNumber);
            });
        }

        private static int KindPriority(NarrativeKind kind)
        {
            switch (kind)
            {
                case NarrativeKind.Cutscene: return 0;
                case NarrativeKind.Newspaper: return 1;
                default: return 2;
            }
        }

        private void OnPanelClosed()
        {
            _showing = false;
            ShowNext();
        }

        private void Update()
        {
            if (_waitingForModal && !_showing && !AnyBlockingModalOpen())
            {
                _waitingForModal = false;
                ShowNext();
            }
        }

        /// <summary>Gece raporu, karar karti veya siralama paneli acikken anlatim parcasi baslatilmaz.</summary>
        private bool AnyBlockingModalOpen()
        {
            if (_reportPanel == null)
                _reportPanel = FindAnyObjectByType<NightReportPanel>(FindObjectsInactive.Include);
            if (_reportPanel != null && _reportPanel.IsVisible) return true;
            if (_decisionCard == null)
                _decisionCard = FindAnyObjectByType<DecisionEventCard>(FindObjectsInactive.Include);
            if (_decisionCard != null && _decisionCard.IsShowing) return true;
            if (_rankingPanel == null)
                _rankingPanel = FindAnyObjectByType<RankingPanel>(FindObjectsInactive.Include);
            return _rankingPanel != null && _rankingPanel.IsVisible;
        }

        private void ShowNext()
        {
            if (_showing) return;
            if (_queue.Count > 0 && AnyBlockingModalOpen())
            {
                // Kuyrukta parca beklerken engelleyici modal var: hicbir parcayi
                // baslatma (MarkSeen yalniz gercek gosterimde atilir), modal
                // kapaninca Update ayni kuyruktan surdurur.
                _waitingForModal = true;
                return;
            }
            if (_session == null) _session = GameSession.Instance;
            GameState state = _session != null ? _session.State : null;

            while (_queue.Count > 0)
            {
                NarrativeEvent narrativeEvent = _queue[0];
                _queue.RemoveAt(0);
                if (state == null)
                {
                    _queuedKeys.Remove(narrativeEvent.SeenKey);
                    return;
                }

                bool shown = ShowEvent(state, narrativeEvent);
                // Panel yoksa parca dusurulur ve bayrak isaretlenir: eski sahne
                // varliklarinda (panel henuz kurulmamis) her giriste tekrar denenmez.
                NarrativeTriggers.MarkSeen(state, narrativeEvent);
                if (shown)
                {
                    _showing = true;
                    return;
                }
            }
        }

        private bool ShowEvent(GameState state, NarrativeEvent narrativeEvent)
        {
            switch (narrativeEvent.Kind)
            {
                case NarrativeKind.Cutscene:
                {
                    CutsceneEntry entry = _content.FindCutscene(narrativeEvent.EntryId);
                    if (entry == null || _cutscene == null) return false;
                    if (entry.Frames == null || entry.Frames.Count == 0) return false;
                    _cutscene.Play(NarrativeTriggers.FormatCutscene(entry, narrativeEvent, state));
                    return _cutscene.IsPlaying;
                }
                case NarrativeKind.Newspaper:
                {
                    NewspaperEntry entry = _content.FindNewspaper(narrativeEvent.EntryId);
                    if (entry == null || _newspaper == null) return false;
                    _newspaper.Show(NarrativeTriggers.FormatNewspaper(entry, narrativeEvent, state));
                    return true;
                }
                case NarrativeKind.PhoneCall:
                {
                    PhoneCallEntry entry = _content.FindPhone(narrativeEvent.EntryId);
                    if (entry == null || _phone == null) return false;
                    _phone.Show(NarrativeTriggers.FormatPhone(entry, narrativeEvent, state));
                    return true;
                }
            }
            return false;
        }

        private static NarrativeContent LoadContent()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();
            TryOverlay(content, "narrative/newspapers", delegate (string json)
            {
                List<NewspaperEntry> entries;
                string error;
                if (NarrativeCatalog.TryParseNewspapers(json, out entries, out error) && entries.Count > 0)
                {
                    content.Newspapers = entries;
                }
            });
            TryOverlay(content, "narrative/phone_calls", delegate (string json)
            {
                List<PhoneCallEntry> entries;
                string error;
                if (NarrativeCatalog.TryParsePhoneCalls(json, out entries, out error) && entries.Count > 0)
                {
                    content.PhoneCalls = entries;
                }
            });
            TryOverlay(content, "narrative/cutscenes", delegate (string json)
            {
                List<CutsceneEntry> entries;
                string error;
                if (NarrativeCatalog.TryParseCutscenes(json, out entries, out error) && entries.Count > 0)
                {
                    content.Cutscenes = entries;
                }
            });
            return content;
        }

        private static void TryOverlay(NarrativeContent content, string resourcePath, Action<string> apply)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                apply(asset.text);
            }
        }
    }
}
