using System;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Haftalık şehir sıralaması ekranı (D-14): oyuncu + 3 rakip; mekân değeri,
    /// haftalık gelir, itibar ve bir önceki haftaya göre sıra değişimi oku.
    /// Yeni haftalık snapshot RivalManager'dan gelince kendiliğinden açılır;
    /// şehir haritasından "Rankings" düğmesiyle de açılabilir. Saf biçimlendirme
    /// statik yöntemlerdedir (EditMode'da doğrulanır).
    /// </summary>
    public class RankingPanel : MonoBehaviour
    {
        private GameSession _session;
        private RivalManager _rivalManager;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;

        public bool IsVisible { get; private set; }
        public string LastBodyText { get; private set; }

        public void Bind(GameSession session, RivalManager rivalManager)
        {
            _session = session;
            AttachManager(rivalManager);
            RefreshLatest(false);
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _bodyText = UiLookup.FindText(transform, "BodyText");
            UiFontRegistry.ApplyTitle(_titleText);
            UiFontRegistry.ApplyBody(_bodyText);
            UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Hide();
            });
            if (_session == null) _session = GameSession.Instance;
            AttachManager(_rivalManager != null ? _rivalManager : FindAnyObjectByType<RivalManager>(FindObjectsInactive.Include));
            gameObject.SetActive(false);
            IsVisible = false;
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            AttachManager(_rivalManager != null ? _rivalManager : FindAnyObjectByType<RivalManager>(FindObjectsInactive.Include));
            IsVisible = true;
            RefreshLatest(false);
        }

        private void OnDisable()
        {
            IsVisible = false;
            DetachManager();
        }

        private void AttachManager(RivalManager manager)
        {
            if (manager == null || ReferenceEquals(manager, _rivalManager)) return;
            DetachManager();
            _rivalManager = manager;
            _rivalManager.WeeklySnapshotTaken += OnWeeklySnapshotTaken;
            _rivalManager.RivalReactionOccurred += OnRivalReaction;
        }

        private void DetachManager()
        {
            if (_rivalManager == null) return;
            _rivalManager.WeeklySnapshotTaken -= OnWeeklySnapshotTaken;
            _rivalManager.RivalReactionOccurred -= OnRivalReaction;
            _rivalManager = null;
        }

        private void OnWeeklySnapshotTaken(WeeklyRankSnapshotState snapshot)
        {
            Show(snapshot);
        }

        private void OnRivalReaction(RivalReaction reaction)
        {
            if (_session == null) _session = GameSession.Instance;
            string message = FormatReaction(reaction, ResolveRivalName(reaction));
            if (_session != null && !string.IsNullOrEmpty(message)) _session.ShowToast(message);
        }

        private string ResolveRivalName(RivalReaction reaction)
        {
            GameState state = _session != null ? _session.State : null;
            if (reaction == null || state == null || state.Rivals == null) return "";
            foreach (RivalState rival in state.Rivals)
            {
                if (rival != null && rival.RivalId == reaction.RivalId) return rival.DisplayName ?? "";
            }
            return reaction.RivalId ?? "";
        }

        public void ShowLatest()
        {
            if (_session == null) _session = GameSession.Instance;
            RefreshLatest(true);
        }

        public void Show(WeeklyRankSnapshotState snapshot)
        {
            UiLookup.SetText(_titleText, "City rankings — night " + (snapshot != null ? snapshot.NightNumber : 0));
            string body = FormatSnapshot(snapshot);
            LastBodyText = body;
            UiLookup.SetText(_bodyText, body);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            IsVisible = true;
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            IsVisible = false;
        }

        private void RefreshLatest(bool activate)
        {
            GameState state = _session != null ? _session.State : null;
            WeeklyRankSnapshotState snapshot = state != null ? state.LatestRankSnapshot : null;
            if (snapshot == null || snapshot.Entries == null || snapshot.Entries.Count == 0)
            {
                UiLookup.SetText(_titleText, "City rankings");
                string body = "No weekly ranking yet — the first table is taken on night 7.";
                LastBodyText = body;
                UiLookup.SetText(_bodyText, body);
                if (activate && !gameObject.activeSelf) gameObject.SetActive(true);
                return;
            }
            Show(snapshot);
        }

        /// <summary>Sıra değişimi oku: önceki hafta yoksa "new", yükseliş "^n", düşüş "vn", aynı "=".</summary>
        public static string FormatRankArrow(RankEntryState entry)
        {
            if (entry == null || entry.PreviousRank <= 0) return "new";
            int delta = entry.PreviousRank - entry.Rank;
            if (delta > 0) return "^" + delta;
            if (delta < 0) return "v" + (-delta);
            return "=";
        }

        /// <summary>Tek satır: "#1 Velvet Club (you) ^1 · $15,000 · $840/wk · Rep 45".</summary>
        public static string FormatRankLine(RankEntryState entry)
        {
            if (entry == null) return "";
            string name = string.IsNullOrEmpty(entry.Name) ? "?" : entry.Name;
            if (entry.IsPlayer) name += " (you)";
            return "#" + entry.Rank + " " + name + " " + FormatRankArrow(entry)
                + " · " + HudTextFormatter.FormatCash(entry.Value)
                + " · " + HudTextFormatter.FormatCash(entry.WeeklyIncome) + "/wk"
                + " · Rep " + (int)Math.Round(entry.Reputation);
        }

        public static string FormatSnapshot(WeeklyRankSnapshotState snapshot)
        {
            if (snapshot == null || snapshot.Entries == null || snapshot.Entries.Count == 0)
                return "No weekly ranking yet.";
            var builder = new StringBuilder();
            builder.AppendLine("Venue value · weekly income · reputation");
            foreach (RankEntryState entry in snapshot.Entries)
                builder.AppendLine(FormatRankLine(entry));
            return builder.ToString().TrimEnd();
        }

        /// <summary>Rakip tepkinin oyuncuya gösterilen kısa metni (olay kancası).</summary>
        public static string FormatReaction(RivalReaction reaction, string rivalName)
        {
            if (reaction == null) return "";
            string name = string.IsNullOrEmpty(rivalName) ? "A rival venue" : rivalName;
            switch (reaction.ReactionCode)
            {
                case "rival_price_war": return name + " cut its prices — customers will drift.";
                case "rival_staff_poaching": return name + " is courting your staff.";
                case "rival_raid_setback": return name + " was hit by a raid and fell back.";
                default: return name + " reacted to your growth.";
            }
        }
    }
}
