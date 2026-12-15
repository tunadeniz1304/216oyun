using System;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Haftalık şehir sıralaması ekranı (D-14): oyuncu + 3 rakip; mekân değeri,
    /// haftalık gelir, itibar ve bir önceki haftaya göre sıra değişimi oku.
    /// Yeni haftalık snapshot RivalManager'dan gelince kendiliğinden açılır;
    /// şehir haritasından "Rankings" düğmesiyle de açılabilir. Snapshot gece
    /// raporundan önce ateşlenir; rapor/karar kartı açıkken panel bekler ve
    /// ikisi de kapanınca açılır (tek modal sırası). Saf biçimlendirme
    /// statik yöntemlerdedir (EditMode'da doğrulanır).
    /// </summary>
    public class RankingPanel : MonoBehaviour
    {
        // FIX-9 (VP8-23): bos durum kompozisyonu + 1920x1080 sinir kutusu.
        // SceneBuilder.Modals ve EditMode testleri ayni sabitleri kullanir.
        public const float PanelWidth = 960f;
        public const float PanelHeight = 680f;
        public const float PanelScreenX = 480f;
        public const float PanelScreenY = 200f;
        public const float BodyCardX = 32f;
        public const float BodyCardTop = 88f;
        public const float BodyCardWidth = 896f;
        public const float BodyCardHeight = 502f;
        public const float EmptyIconPlateX = 438f;
        public const float EmptyIconPlateTop = 98f;
        public const float EmptyIconPlateSize = 84f;
        public const float EmptyIconSize = 56f;
        public const float EmptyTitleLeft = 36f;
        public const float EmptyTitleTop = 188f;
        public const float EmptyTitleWidth = 888f;
        public const float EmptyTitleHeight = 40f;
        public const float EmptyTitleFontSize = 32f;
        public const float EmptySubtitleTop = 232f;
        public const float EmptySubtitleHeight = 28f;
        public const float EmptySubtitleFontSize = 20f;
        public const float EmptyTableX = 60f;
        public const float EmptyTableTop = 268f;
        public const float EmptyTableWidth = 840f;
        public const float EmptyTableHeight = 206f;
        public const int EmptyTableRowCount = 4;
        public const float EmptyTableRowX = 10f;
        public const float EmptyTableRowTop = 66f;
        public const float EmptyTableRowWidth = 820f;
        public const float EmptyTableRowHeight = 30f;
        public const float EmptyTableRowPitch = 33f;
        public const float EmptyTableHeaderFontSize = 16f;
        public const float EmptyTableColumnFontSize = 16f;
        public const float EmptyTableRankFontSize = 18f;
        public const float EmptyTableValueFontSize = 17f;
        public const float EmptyTipX = 64f;
        public const float EmptyTipTop = 484f;
        public const float EmptyTipHeight = 26f;
        public const float EmptyTipPitch = 28f;
        public const float EmptyTipFontSize = 17f;
        public const float EmptyTipTextLeft = 88f;
        public const float EmptyTipWidth = 800f;
        public const int EmptyTipCount = 3;
        public const float BadgeX = 167f;
        public const float BadgeTop = 602f;
        public const float BadgeWidth = 330f;
        public const float BadgeHeight = 48f;
        public const float BadgeFontSize = 20f;
        public const float CloseX = 513f;
        public const float CloseTop = 598f;
        public const float CloseWidth = 280f;
        public const float CloseHeight = 56f;

        public static readonly Color EmptyTableSurface = UiTheme.Hex("111A28");
        public static readonly Color EmptyTableRowSurface = UiTheme.Hex("1C2D3F");
        public static readonly Color EmptyTablePlayerRowSurface = new Color(0.96f, 0.76f, 0.31f, 0.16f);
        public static readonly Color EmptyTableBarColor = UiTheme.Hex("3B4B60");
        public static readonly Color EmptyTitleColor = UiTheme.Gold400;
        public static readonly Color EmptyBodyColor = UiTheme.ModalBodyText;

        public static Rect PanelScreenRect()
        {
            return new Rect(PanelScreenX, PanelScreenY, PanelWidth, PanelHeight);
        }

        public static Rect BodyCardScreenRect()
        {
            return new Rect(PanelScreenX + BodyCardX, PanelScreenY + BodyCardTop,
                BodyCardWidth, BodyCardHeight);
        }

        public static Rect EmptyIconPlateScreenRect()
        {
            return new Rect(PanelScreenX + EmptyIconPlateX, PanelScreenY + EmptyIconPlateTop,
                EmptyIconPlateSize, EmptyIconPlateSize);
        }

        public static Rect EmptyTitleScreenRect()
        {
            return new Rect(PanelScreenX + EmptyTitleLeft, PanelScreenY + EmptyTitleTop,
                EmptyTitleWidth, EmptyTitleHeight);
        }

        public static Rect EmptySubtitleScreenRect()
        {
            return new Rect(PanelScreenX + EmptyTitleLeft, PanelScreenY + EmptySubtitleTop,
                EmptyTitleWidth, EmptySubtitleHeight);
        }

        public static Rect EmptyTableScreenRect()
        {
            return new Rect(PanelScreenX + EmptyTableX, PanelScreenY + EmptyTableTop,
                EmptyTableWidth, EmptyTableHeight);
        }

        public static Rect EmptyTableRowScreenRect(int rowIndex)
        {
            return new Rect(PanelScreenX + EmptyTableX + EmptyTableRowX,
                PanelScreenY + EmptyTableTop + EmptyTableRowTop + rowIndex * EmptyTableRowPitch,
                EmptyTableRowWidth, EmptyTableRowHeight);
        }

        public static Rect EmptyTipScreenRect(int index)
        {
            return new Rect(PanelScreenX + EmptyTipX,
                PanelScreenY + EmptyTipTop + index * EmptyTipPitch,
                EmptyTipWidth, EmptyTipHeight);
        }

        public static Rect EmptyBadgeScreenRect()
        {
            return new Rect(PanelScreenX + BadgeX, PanelScreenY + BadgeTop, BadgeWidth, BadgeHeight);
        }

        public static Rect CloseButtonScreenRect()
        {
            return new Rect(PanelScreenX + CloseX, PanelScreenY + CloseTop, CloseWidth, CloseHeight);
        }

        private GameSession _session;
        private RivalManager _rivalManager;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private GameObject _emptyStateRoot;
        private GameObject _panelRoot;
        private GameObject _modalDim;
        private WeeklyRankSnapshotState _pendingSnapshot;
        private NightReportPanel _reportPanel;
        private DecisionEventCard _decisionCard;
        private NarrativeDirector _narrativeDirector;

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
            _emptyStateRoot = UiLookup.FindObject(transform, "RankingPanelRoot/EmptyStateRoot");
            if (_emptyStateRoot == null) _emptyStateRoot = UiLookup.FindObject(transform, "EmptyStateRoot");
            UiFontRegistry.ApplyTitle(_titleText);
            UiFontRegistry.ApplyBody(_bodyText);
            UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Hide();
            });
            ResolveVisuals();
            if (_session == null) _session = GameSession.Instance;
            AttachManager(_rivalManager != null ? _rivalManager : FindAnyObjectByType<RivalManager>(FindObjectsInactive.Include));
            SetVisualsVisible(false);
            gameObject.SetActive(false);
            IsVisible = false;
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            AttachManager(_rivalManager != null ? _rivalManager : FindAnyObjectByType<RivalManager>(FindObjectsInactive.Include));
            IsVisible = AreVisualsVisible();
            RefreshLatest(false);
        }

        private void OnDisable()
        {
            IsVisible = false;
            _pendingSnapshot = null;
            DetachManager();
        }

        private void Update()
        {
            // Bekleyen snapshot, engelleyici modal (gece raporu / karar kartı)
            // kapanınca gösterilir. Kök bu sürede aktif ama görseli gizlidir,
            // böylece Update çalışmaya devam eder.
            if (_pendingSnapshot != null && !AnyBlockingModalOpen())
            {
                Show(_pendingSnapshot);
            }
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
            if (AnyBlockingModalOpen())
            {
                // Snapshot olayı gece raporundan önce ateşlenir: paneli şimdi
                // açmak raporla üst üste biner. Beklet, modal kapanınca aç.
                _pendingSnapshot = snapshot;
                ResolveVisuals();
                SetVisualsVisible(false);
                if (!gameObject.activeSelf) gameObject.SetActive(true);
                IsVisible = false;
                return;
            }
            Show(snapshot);
        }

        /// <summary>Gece raporu, karar kartı veya anlatım parçası açıkken sıralama paneli bekler (tek modal sırası).</summary>
        private bool AnyBlockingModalOpen()
        {
            if (_reportPanel == null)
                _reportPanel = FindAnyObjectByType<NightReportPanel>(FindObjectsInactive.Include);
            if (_reportPanel != null && _reportPanel.IsVisible) return true;
            if (_decisionCard == null)
                _decisionCard = FindAnyObjectByType<DecisionEventCard>(FindObjectsInactive.Include);
            if (_decisionCard != null && _decisionCard.IsShowing) return true;
            if (_narrativeDirector == null)
                _narrativeDirector = FindAnyObjectByType<NarrativeDirector>(FindObjectsInactive.Include);
            return _narrativeDirector != null && _narrativeDirector.IsShowing;
        }

        private void ResolveVisuals()
        {
            if (_panelRoot == null)
            {
                Transform root = UiLookup.FindChild(transform, "RankingPanelRoot");
                _panelRoot = root != null ? root.gameObject : null;
            }
            if (_modalDim == null)
            {
                Transform dim = UiLookup.FindChild(transform, "ModalDim");
                _modalDim = dim != null ? dim.gameObject : null;
            }
        }

        private bool AreVisualsVisible()
        {
            ResolveVisuals();
            if (_panelRoot == null) return gameObject.activeSelf;
            return _panelRoot.activeSelf;
        }

        private void SetVisualsVisible(bool visible)
        {
            ResolveVisuals();
            if (_panelRoot != null && _panelRoot.activeSelf != visible) _panelRoot.SetActive(visible);
            if (_modalDim != null && _modalDim.activeSelf != visible) _modalDim.SetActive(visible);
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
            _pendingSnapshot = null;
            FillSnapshotTexts(snapshot);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            SetVisualsVisible(true);
            IsVisible = true;
        }

        public void Hide()
        {
            _pendingSnapshot = null;
            SetVisualsVisible(false);
            if (gameObject.activeSelf) gameObject.SetActive(false);
            IsVisible = false;
        }

        private void FillSnapshotTexts(WeeklyRankSnapshotState snapshot)
        {
            UiLookup.SetText(_titleText, "City rankings — night " + (snapshot != null ? snapshot.NightNumber : 0));
            string body = FormatSnapshot(snapshot);
            LastBodyText = body;
            UiLookup.SetText(_bodyText, body);
            SetEmptyState(false);
        }

        private void SetEmptyState(bool empty)
        {
            if (_emptyStateRoot == null)
                _emptyStateRoot = UiLookup.FindObject(transform, "EmptyStateRoot");
            if (_emptyStateRoot != null && _emptyStateRoot.activeSelf != empty)
                _emptyStateRoot.SetActive(empty);
            if (_bodyText != null && _bodyText.gameObject.activeSelf == empty)
                _bodyText.gameObject.SetActive(!empty);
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
                UiLookup.SetText(_bodyText, "");
                SetEmptyState(true);
                if (activate)
                {
                    _pendingSnapshot = null;
                    if (!gameObject.activeSelf) gameObject.SetActive(true);
                    SetVisualsVisible(true);
                    IsVisible = true;
                }
                return;
            }
            // activate=false: yalnız metinleri tazele, paneli kendiliğinden açma
            // (Bind/OnEnable anında yüklü kayıt snapshot'ı sahne açılışında belirmesin).
            if (activate) Show(snapshot);
            else FillSnapshotTexts(snapshot);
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
