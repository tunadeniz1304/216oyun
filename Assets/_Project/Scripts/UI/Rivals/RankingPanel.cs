using System;
using System.Collections.Generic;
using System.Text;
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
        // FIX-16 (r10): bos durum basligi + gercek rakip adlari iceren 4 satir
        // onizleme; gri isim barlari kaldirildi, tum metinler >= 16 px.
        public const string EmptyTitleText = "First ranking table opens on Night 7";
        // V64: tek siralama metrigi = mekan degeri; formül tek satirda, iki panelde de ayni.
        public const string EmptyTipFormulaText = RivalLeaderboard.FormulaLine;
        public const string EmptyTipClimbText = "Raise venue value with better tables, rooms and stronger venues to climb.";
        public const string EmptyTipRankBadgeText = "Your city rank stays live in the top-right badge.";
        public static readonly string[] EmptyTipTexts =
        {
            EmptyTipFormulaText, EmptyTipClimbText, EmptyTipRankBadgeText
        };
        public static readonly string[] EmptyColumnHeaders = { "RANK", "VENUE", "VENUE VALUE", "WEEKLY" };
        public const string LiveTableTitleText = "CITY LEADERBOARD · LIVE STANDINGS";
        public const string WeeklyTableTitleText = "CITY LEADERBOARD · WEEKLY TABLE";
        public const float EmptyMinFontSize = 16f;
        public const float EmptyVenueNameFontSize = 17f;
        public const float EmptyVenueNameLeft = 82f;
        public const float EmptyVenueNameWidth = 322f;
        public const string BackgroundLeaderboardNodeName = "CityLeaderboardCard";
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
        // HCI18-30: tek başlık (modal başlığı) + tek birincil CTA (CLOSE); iç başlık/tablo
        // başlığı ve altın LIVE rozeti kaldırıldı — rozet ikincil bilgi çipidir.
        public const string PrimaryCtaLabel = "CLOSE";
        public const bool ShowDuplicateInnerHeading = false;
        public const bool ShowTableHeading = false;
        public static readonly Color BadgeInfoBackground = UiTheme.Navy700;
        public static readonly Color BadgeInfoBorder = UiTheme.GoldBorder;
        public static readonly Color BadgeInfoTextColor = UiTheme.Gold400;

        public static readonly Color EmptyTableSurface = UiTheme.Hex("111A28");
        public static readonly Color EmptyTableRowSurface = UiTheme.Hex("1C2D3F");
        public static readonly Color EmptyTablePlayerRowSurface = new Color(0.96f, 0.76f, 0.31f, 0.16f);
        public static readonly Color EmptyTableBarColor = UiTheme.Hex("3B4B60");
        public static readonly Color EmptyTitleColor = UiTheme.Gold400;
        public static readonly Color EmptyBodyColor = UiTheme.ModalBodyText;
        public static readonly Color EmptyVenueNameColor = UiTheme.Light100;
        // A11Y18-05: seçili oyuncu satırı metni krem (#F4F1E8; ölçülen satır zemini
        // #6C572D üzerinde 6.12:1 — eski altın 4.22:1 kalıyordu).
        public static readonly Color EmptyPlayerNameColor = UiTheme.Cream100;
        /// <summary>Ölçülen seçili oyuncu satırı zemini (ekran karesi #6C572D) — kontrast testi.</summary>
        public static readonly Color SelectedPlayerRowComposedSurface = UiTheme.Hex("6C572D");

        /// <summary>Bos durum onizleme satiri (saf veri; EditMode testleri).</summary>
        public struct RankingPreviewRow
        {
            public int Rank;
            public string RankText;
            public string Name;
            public string Value;
            public string Weekly;
            public bool IsPlayer;
            public bool HasData;
        }

        /// <summary>
        /// Bos durum onizleme tablosu: resmi haftalik snapshot yoksa canli
        /// liderlik tablosu (gercek rakip adlari + degerler); veri yoksa "—".
        /// </summary>
        public static List<RankingPreviewRow> BuildPreviewRows(GameState state, IContentCatalog catalog, int maxRows)
        {
            var rows = new List<RankingPreviewRow>();
            int count = maxRows > 0 ? maxRows : EmptyTableRowCount;
            List<RivalLeaderboardRow> live = state != null
                ? RivalLeaderboard.Build(state, catalog, count)
                : new List<RivalLeaderboardRow>();
            for (int i = 0; i < count; i++)
            {
                var row = new RankingPreviewRow();
                row.Rank = i + 1;
                row.RankText = "#" + (i + 1);
                if (i < live.Count && live[i] != null)
                {
                    RivalLeaderboardRow source = live[i];
                    row.HasData = true;
                    row.IsPlayer = source.IsPlayer;
                    string name = string.IsNullOrEmpty(source.Name) ? "—" : source.Name;
                    row.Name = source.IsPlayer ? name + " (YOU)" : name;
                    row.Value = HudTextFormatter.FormatCash(source.VenueValue);
                    row.Weekly = HudTextFormatter.FormatCash(source.WeeklyValue) + "/wk";
                }
                else
                {
                    row.HasData = false;
                    row.Name = "—";
                    row.Value = "—";
                    row.Weekly = "—";
                }
                rows.Add(row);
            }
            return rows;
        }

        public static int NormalizeInterval(int intervalNights)
        {
            return intervalNights > 0 ? intervalNights : 7;
        }

        /// <summary>Gece numarasindan hafta (1 tabanli, yukari yuvarlanir): 1-7 -> 1, 8-14 -> 2.</summary>
        public static int WeekNumberFor(int nightNumber, int intervalNights)
        {
            int interval = NormalizeInterval(intervalNights);
            if (nightNumber <= 0) return 1;
            return (nightNumber + interval - 1) / interval;
        }

        /// <summary>
        /// FIX-26 (BUG-R11-08): siralama panelinin tum baslik/alt baslik/tablo
        /// etiketi/rozet metinleri TEK durum kaynagindan (gece, aralik, snapshot
        /// ve yayin gecesi) uretilir; hicbir alan digerinin soyledigi durumu
        /// yalanlamaz.
        /// </summary>
        public struct RankingHeaderModel
        {
            public int Week;
            public int PostedNight;
            public bool HasSnapshot;
            public bool BeforeFirstTable;
            public string ModalTitle;
            public string EmptyTitle;
            public string Subtitle;
            public string TableTitle;
            public string PostedLabel;
            public string BadgeText;
        }

        /// <summary>
        /// Tek durum kaynagi: snapshot varsa "Week N standings · posted Night M"
        /// (tablo + rozet + alt baslik ayni hafta/geceyi soyler); yoksa gece <
        /// aralikken kalan gece dogru yazilir ("opens on Night 7" yalniz burada),
        /// gece >= aralikken "Week N live standings" / "LIVE · WEEK N" kullanilir
        /// ve "Posts/Posted night 7" gibi yaniltici etiket basilmaz.
        /// </summary>
        public static RankingHeaderModel BuildHeader(int nightNumber, int intervalNights,
            int snapshotNight, bool hasSnapshot)
        {
            int interval = NormalizeInterval(intervalNights);
            int night = nightNumber > 0 ? nightNumber : 0;
            var model = new RankingHeaderModel();
            model.HasSnapshot = hasSnapshot;
            if (hasSnapshot)
            {
                int posted = snapshotNight > 0 ? snapshotNight : night;
                if (posted <= 0) posted = interval;
                model.Week = WeekNumberFor(posted, interval);
                model.PostedNight = posted;
                model.BeforeFirstTable = false;
                model.ModalTitle = "Week " + model.Week + " standings · posted Night " + posted;
                model.EmptyTitle = model.ModalTitle;
                model.Subtitle = "Posted Night " + posted + " · updates every " + interval + " nights";
                model.TableTitle = WeeklyTableTitleText;
                model.PostedLabel = "Posted night " + posted;
                model.BadgeText = "WEEK " + model.Week + " · POSTED NIGHT " + posted;
                return model;
            }
            model.PostedNight = 0;
            model.Week = WeekNumberFor(night, interval);
            if (night < interval)
            {
                model.BeforeFirstTable = true;
                model.ModalTitle = "City rankings";
                model.EmptyTitle = "First ranking table opens on Night " + interval;
                int remaining = interval - night;
                string remainingText = remaining == 1 ? "1 night" : remaining + " nights";
                model.Subtitle = "First table opens on night " + interval + " — " + remainingText
                    + " to go; live preview below.";
                model.TableTitle = LiveTableTitleText;
                model.PostedLabel = "Live · night " + night;
                model.BadgeText = "FIRST TABLE · NIGHT " + interval;
                return model;
            }
            model.BeforeFirstTable = false;
            model.ModalTitle = "Week " + model.Week + " live standings";
            model.EmptyTitle = "Week " + model.Week + " live standings";
            model.Subtitle = "Live standings shown below — weekly tables post every " + interval + " nights.";
            model.TableTitle = LiveTableTitleText;
            model.PostedLabel = "Live · night " + night;
            model.BadgeText = "LIVE · WEEK " + model.Week;
            return model;
        }

        public static RankingHeaderModel BuildHeader(int nightNumber, int intervalNights, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, hasSnapshot ? nightNumber : 0, hasSnapshot);
        }

        /// <summary>
        /// Bos durum (onizleme) basligi: snapshot varsa "Week N standings · posted
        /// Night M"; yoksa gece < aralikken "First ranking table opens on Night N",
        /// aksi halde "Week N live standings". Sabit metin canli degerlerle celismez.
        /// </summary>
        public static string EmptyTitleFor(int nightNumber, int intervalNights, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, hasSnapshot ? nightNumber : 0, hasSnapshot).EmptyTitle;
        }

        public static string EmptyTitleFor(int nightNumber, int intervalNights, int snapshotNight, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, snapshotNight, hasSnapshot).EmptyTitle;
        }

        /// <summary>Ust modal basligi: snapshot varsa gercek hafta + yayin gecesi, yoksa canli durum.</summary>
        public static string RankingTitleFor(int nightNumber, int intervalNights, int snapshotNight, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, snapshotNight, hasSnapshot).ModalTitle;
        }

        /// <summary>
        /// Bos durum alt basligi: snapshot varsa yayin gecesi/aciklama, yoksa
        /// kalan gece sayisi dogru. Gece araligi gecmis ama snapshot yoksa canli
        /// onizleme aciklamasi verir (yanlis "night 7" baskisi yok).
        /// </summary>
        public static string EmptySubtitleFor(int nightNumber, int intervalNights, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, hasSnapshot ? nightNumber : 0, hasSnapshot).Subtitle;
        }

        public static string EmptySubtitleFor(int nightNumber, int intervalNights, int snapshotNight, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, snapshotNight, hasSnapshot).Subtitle;
        }

        /// <summary>Onizleme tablosu sag ust etiketi: yayinlandi / canli.</summary>
        public static string PostedLabelFor(int nightNumber, int intervalNights, int snapshotNight, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, snapshotNight, hasSnapshot).PostedLabel;
        }

        /// <summary>Altin rozet: yayinlanmis hafta, canli hafta veya ilk tablo gecesi.</summary>
        public static string BadgeTextFor(int nightNumber, int intervalNights)
        {
            return BuildHeader(nightNumber, intervalNights, 0, false).BadgeText;
        }

        public static string BadgeTextFor(int nightNumber, int intervalNights, int snapshotNight, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, snapshotNight, hasSnapshot).BadgeText;
        }

        public static string TableTitleFor(int nightNumber, int intervalNights, int snapshotNight, bool hasSnapshot)
        {
            return BuildHeader(nightNumber, intervalNights, snapshotNight, hasSnapshot).TableTitle;
        }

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
        private Transform _tablePreview;
        private TextMeshProUGUI _emptyTitleText;
        private TextMeshProUGUI _emptySubtitleText;
        private TextMeshProUGUI _tableTitleText;
        private TextMeshProUGUI _tablePostedText;
        private TextMeshProUGUI _badgeText;
        private readonly List<GameObject> _hiddenBackgroundNodes = new List<GameObject>();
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
            PrepareEmptyStateChrome();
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
            RestoreBackgroundNodes();
            DetachManager();
        }

        /// <summary>
        /// FIX-16: prefab eski ad barlariyla kurulmus olsa bile bos durum
        /// kompozisyonu tek yerde guclendirilir: gri NameBar'lar kapatilir,
        /// yerine gercek rakip adi icin TMP metin eklenir; baslik/alt baslik
        /// ve font alt siniri (>=16 px) ayarlanir.
        /// </summary>
        private void PrepareEmptyStateChrome()
        {
            if (_emptyStateRoot == null)
                _emptyStateRoot = UiLookup.FindObject(transform, "RankingPanelRoot/EmptyStateRoot");
            if (_emptyStateRoot == null) return;
            Transform emptyRoot = _emptyStateRoot.transform;
            _emptyTitleText = UiLookup.FindText(emptyRoot, "EmptyTitle");
            _emptySubtitleText = UiLookup.FindText(emptyRoot, "EmptySubtitle");
            if (_emptyTitleText != null)
            {
                _emptyTitleText.text = EmptyTitleText;
                _emptyTitleText.characterSpacing = 1f;
                _emptyTitleText.color = EmptyTitleColor;
                // HCI18-30: modal başlığı tek net başlık; aynı metni tekrar eden iç başlık gizlenir.
                if (_emptyTitleText.gameObject.activeSelf) _emptyTitleText.gameObject.SetActive(false);
            }
            Transform table = UiLookup.FindChild(emptyRoot, "TablePreview");
            _tablePreview = table;
            _tableTitleText = table != null ? UiLookup.FindText(table, "TableTitle") : null;
            _tablePostedText = table != null ? UiLookup.FindText(table, "TablePostedText") : null;
            if (_tableTitleText != null && _tableTitleText.gameObject.activeSelf)
                _tableTitleText.gameObject.SetActive(false);
            _badgeText = UiLookup.FindText(emptyRoot, "FirstTableBadge/FirstTableBadgeText");
            if (_badgeText != null)
            {
                // FIX-26: snapshot rozeti ("WEEK 1 · POSTED NIGHT 7") 330 px kapsüle sigsin.
                // HCI18-30: altin buton gorunumu yerine ikincil bilgi cipi (lacivert zemin,
                // altin cerceve, altin metin); tek birincil CTA CLOSE kalir.
                _badgeText.enableAutoSizing = true;
                _badgeText.fontSizeMax = BadgeFontSize;
                _badgeText.fontSizeMin = 15f;
                _badgeText.color = BadgeInfoTextColor;
                Transform badgeRoot = _badgeText.transform.parent;
                Image badgeImage = badgeRoot != null ? badgeRoot.GetComponent<Image>() : null;
                if (badgeImage != null)
                {
                    badgeImage.color = BadgeInfoBackground;
                    Outline badgeOutline = badgeRoot.GetComponent<Outline>();
                    if (badgeOutline == null) badgeOutline = badgeRoot.gameObject.AddComponent<Outline>();
                    badgeOutline.effectColor = BadgeInfoBorder;
                    badgeOutline.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }
            if (_tableTitleText != null) _tableTitleText.text = LiveTableTitleText;
            // V64: eski prefab'daki 5. REP kolonu/kolon hucresi calisma aninda da gizlenir.
            for (int c = 0; c < EmptyColumnHeaders.Length; c++)
            {
                TextMeshProUGUI header = _tablePreview != null
                    ? UiLookup.FindText(_tablePreview, "ColumnHeader" + c) : null;
                if (header != null) header.text = EmptyColumnHeaders[c];
            }
            if (_tablePreview != null)
            {
                Transform legacyHeader = _tablePreview.Find("ColumnHeader" + EmptyColumnHeaders.Length);
                if (legacyHeader != null) legacyHeader.gameObject.SetActive(false);
                for (int r = 0; r < EmptyTableRowCount; r++)
                {
                    Transform row = _tablePreview.Find("PreviewRow" + (r + 1));
                    if (row == null) continue;
                    Transform nameBar = row.Find("NameBar");
                    if (nameBar != null) nameBar.gameObject.SetActive(false);
                    Transform legacyValue = row.Find("Value2");
                    if (legacyValue != null) legacyValue.gameObject.SetActive(false);
                    if (row.Find("VenueNameText") != null) continue;
                    Transform rankTransform = row.Find("RankText");
                    TextMeshProUGUI rankText = rankTransform != null
                        ? rankTransform.GetComponent<TextMeshProUGUI>() : null;
                    var nameObj = new GameObject("VenueNameText", typeof(RectTransform));
                    nameObj.transform.SetParent(row, false);
                    var nameText = nameObj.AddComponent<TextMeshProUGUI>();
                    if (rankText != null && rankText.font != null)
                    {
                        nameText.font = rankText.font;
                        nameText.fontSharedMaterial = rankText.fontSharedMaterial;
                    }
                    else
                    {
                        UiFontRegistry.ApplySemiBold(nameText);
                    }
                    nameText.fontSize = EmptyVenueNameFontSize;
                    nameText.color = EmptyVenueNameColor;
                    nameText.alignment = TextAlignmentOptions.Left;
                    nameText.verticalAlignment = VerticalAlignmentOptions.Middle;
                    nameText.textWrappingMode = TextWrappingModes.NoWrap;
                    nameText.overflowMode = TextOverflowModes.Ellipsis;
                    nameText.raycastTarget = false;
                    var rect = nameObj.GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(EmptyVenueNameLeft, 0f);
                    rect.sizeDelta = new Vector2(EmptyVenueNameWidth, EmptyTableRowHeight);
                }
            }
            for (int i = 0; i < EmptyTipTexts.Length; i++)
            {
                TextMeshProUGUI tip = UiLookup.FindText(emptyRoot, "TipText" + i);
                if (tip != null) tip.text = EmptyTipTexts[i];
            }
            TextMeshProUGUI[] texts = _emptyStateRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                TextMeshProUGUI t = texts[i];
                if (t == null) continue;
                if (t.enableAutoSizing && t.fontSizeMin < EmptyMinFontSize) t.fontSizeMin = EmptyMinFontSize;
                if (t.fontSize < EmptyMinFontSize) t.fontSize = EmptyMinFontSize;
                if (t.enableAutoSizing && t.fontSizeMax < EmptyMinFontSize) t.fontSizeMax = EmptyMinFontSize;
            }
        }

        private void RefreshEmptyStateContent(GameState state)
        {
            if (_emptyStateRoot == null) return;
            if (_tablePreview == null)
            {
                Transform table = _emptyStateRoot.transform.Find("TablePreview");
                if (table != null) _tablePreview = table;
            }
            int night = state != null ? state.NightNumber : 0;
            int interval = RivalSimulator.GetRankInterval(_session != null ? _session.Catalog : null);
            WeeklyRankSnapshotState snapshot = state != null ? state.LatestRankSnapshot : null;
            bool hasSnapshot = snapshot != null && snapshot.Entries != null && snapshot.Entries.Count > 0;
            int snapshotNight = hasSnapshot ? snapshot.NightNumber : 0;
            RankingHeaderModel header = BuildHeader(night, interval, snapshotNight, hasSnapshot);
            if (_emptyTitleText != null)
            {
                _emptyTitleText.text = header.EmptyTitle;
            }
            if (_emptySubtitleText != null)
            {
                _emptySubtitleText.text = header.Subtitle;
            }
            if (_tableTitleText != null) _tableTitleText.text = header.TableTitle;
            if (_tablePostedText != null)
            {
                _tablePostedText.text = header.PostedLabel;
            }
            if (_badgeText != null) _badgeText.text = header.BadgeText;
            if (_tablePreview == null) return;
            List<RankingPreviewRow> rows = BuildPreviewRows(
                state, _session != null ? _session.Catalog : null, EmptyTableRowCount);
            for (int r = 0; r < EmptyTableRowCount; r++)
            {
                Transform row = _tablePreview.Find("PreviewRow" + (r + 1));
                if (row == null) continue;
                RankingPreviewRow data = r < rows.Count ? rows[r] : new RankingPreviewRow
                {
                    Rank = r + 1, RankText = "#" + (r + 1), Name = "—", Value = "—", Weekly = "—"
                };
                SetChildText(row, "RankText", data.RankText);
                SetChildText(row, "VenueNameText", data.Name);
                TextMeshProUGUI nameText = UiLookup.FindText(row, "VenueNameText");
                if (nameText != null)
                {
                    nameText.color = data.IsPlayer ? EmptyPlayerNameColor : EmptyVenueNameColor;
                }
                SetChildText(row, "Value0", data.Value);
                SetChildText(row, "Value1", data.Weekly);
                var rowImage = row.GetComponent<UnityEngine.UI.Image>();
                if (rowImage != null)
                {
                    rowImage.color = data.IsPlayer ? EmptyTablePlayerRowSurface : EmptyTableRowSurface;
                }
            }
        }

        private static void SetChildText(Transform parent, string childName, string value)
        {
            if (parent == null) return;
            Transform child = parent.Find(childName);
            if (child == null) return;
            TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
            if (text != null) text.text = value ?? "";
        }

        /// <summary>
        /// FIX-16: modal acikken arkadaki sehir leaderboard karti gizlenir;
        /// boylece ekranda tek leaderboard olur (harita paneli sizintisi yok).
        /// </summary>
        private void HideBackgroundNodes()
        {
            if (_hiddenBackgroundNodes.Count > 0) return;
            GameObject leaderboard = GameObject.Find(BackgroundLeaderboardNodeName);
            if (leaderboard == null) return;
            if (leaderboard.activeSelf)
            {
                leaderboard.SetActive(false);
                _hiddenBackgroundNodes.Add(leaderboard);
            }
        }

        private void RestoreBackgroundNodes()
        {
            for (int i = 0; i < _hiddenBackgroundNodes.Count; i++)
            {
                GameObject node = _hiddenBackgroundNodes[i];
                if (node != null) node.SetActive(true);
            }
            _hiddenBackgroundNodes.Clear();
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
            HideBackgroundNodes();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            SetVisualsVisible(true);
            IsVisible = true;
            // A11Y18-01: sıralama modalı ilk odak + odak tuzağı + Esc ile kapatma.
            FocusNavigator.OpenPanel(this, gameObject, null, delegate { Hide(); });
        }

        public void Hide()
        {
            FocusNavigator.CloseScope(this);
            _pendingSnapshot = null;
            RestoreBackgroundNodes();
            SetVisualsVisible(false);
            if (gameObject.activeSelf) gameObject.SetActive(false);
            IsVisible = false;
        }

        private void FillSnapshotTexts(WeeklyRankSnapshotState snapshot)
        {
            GameState state = _session != null ? _session.State : null;
            int currentNight = state != null ? state.NightNumber : 0;
            int snapshotNight = snapshot != null ? snapshot.NightNumber : currentNight;
            int interval = RivalSimulator.GetRankInterval(_session != null ? _session.Catalog : null);
            RankingHeaderModel header = BuildHeader(currentNight > 0 ? currentNight : snapshotNight,
                interval, snapshotNight, true);
            UiLookup.SetText(_titleText, header.ModalTitle);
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
                int night = state != null ? state.NightNumber : 0;
                int interval = RivalSimulator.GetRankInterval(_session != null ? _session.Catalog : null);
                RankingHeaderModel header = BuildHeader(night, interval, 0, false);
                UiLookup.SetText(_titleText, header.ModalTitle);
                string body = night < interval
                    ? "No weekly ranking yet — the first table is taken on night " + interval + "."
                    : "No weekly ranking posted yet — live standings shown below.";
                LastBodyText = body;
                UiLookup.SetText(_bodyText, "");
                SetEmptyState(true);
                RefreshEmptyStateContent(state);
                if (activate)
                {
                    _pendingSnapshot = null;
                    HideBackgroundNodes();
                    if (!gameObject.activeSelf) gameObject.SetActive(true);
                    SetVisualsVisible(true);
                    IsVisible = true;
                    FocusNavigator.OpenPanel(this, gameObject, null, delegate { Hide(); });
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

        /// <summary>Tek satır: "#1 Velvet Club (you) ^1 · $15,000 · $840/wk" (tek metrik: mekan degeri).</summary>
        public static string FormatRankLine(RankEntryState entry)
        {
            if (entry == null) return "";
            string name = string.IsNullOrEmpty(entry.Name) ? "?" : entry.Name;
            if (entry.IsPlayer) name += " (you)";
            return "#" + entry.Rank + " " + name + " " + FormatRankArrow(entry)
                + " · " + HudTextFormatter.FormatCash(entry.Value)
                + " · " + HudTextFormatter.FormatCash(entry.WeeklyIncome) + "/wk";
        }

        public static string FormatSnapshot(WeeklyRankSnapshotState snapshot)
        {
            if (snapshot == null || snapshot.Entries == null || snapshot.Entries.Count == 0)
                return "No weekly ranking yet.";
            var builder = new StringBuilder();
            builder.AppendLine(RivalLeaderboard.FormulaLine);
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
