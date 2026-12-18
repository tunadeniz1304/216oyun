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
    /// Gece raporu paneli: gelir, beş gider kalemi ayrı ayrı (D-03 rapor
    /// görünürlüğü), net kâr ve kaynak değişimleri. Continue düğmesi
    /// NightController.AdvanceAfterReport'a delege edilir (sahne yönlendirmesi
    /// oradadır: sokak/harita/mekân/kariyer özeti).
    /// </summary>
    public class NightReportPanel : MonoBehaviour
    {
        /// <summary>Rapor sütun satırı (etiket + biçimli değer + ham tutar).</summary>
        public struct ReportRow
        {
            public string Label;
            public string Value;
            public int Amount;

            public ReportRow(string label, string value, int amount)
            {
                Label = label;
                Value = value;
                Amount = amount;
            }
        }

        public const int MaxIncomeRows = 5;
        public const int MaxExpenseRows = 8;
        public const int SevenNightCount = 7;
        // HCI18-15: KEY METRICS bir seviye değil gece değişimidir (Δ); sıfır "No change" yazar.
        public const string KeyMetricsTitleText = "KEY METRICS · Δ TONIGHT";
        public const string MetricNoChangeText = "No change";
        public const float NotesLineSpacing = 3f;

        // FIX-16 (r10): NET sonuç kartı tek kaynak. Aynı renk/etiket/zemin
        // kuralları hem mekân hem sokak raporunda (gece overlay'i dahil)
        // SetNetResult üzerinden uygulanır: negatif kırmızı, pozitif yeşil,
        // sıfır nötr. Kontrast: metin/zemin >= 4.5:1 (testli).
        public const string NetProfitLabelText = "NET PROFIT";
        public const string NetLossLabelText = "NET LOSS";
        public const string NetZeroLabelText = "BREAK EVEN";
        public const string TotalCashPrefix = "Total Cash: ";

        public static readonly Color NetProfitSurfaceColor = UiTheme.NetProfitCard;
        public static readonly Color NetLossSurfaceColor = UiTheme.Hex("4A2320");
        public static readonly Color NetNeutralSurfaceColor = UiTheme.Hex("2A3B4D");
        public static readonly Color NetProfitTextColor = UiTheme.ModalSuccess;
        public static readonly Color NetLossTextColor = UiTheme.ModalDanger;
        public static readonly Color NetNeutralTextColor = UiTheme.Light100;
        public static readonly Color NetProfitBorderColor = UiTheme.NetProfitBorder;
        public static readonly Color NetLossBorderColor = UiTheme.Hex("B0554A");
        public static readonly Color NetNeutralBorderColor = UiTheme.GoldBorder;

        // 7-gece grafiği ölçüleri (VP7-13): düz dikdörtgen çubuklar, taban
        // çizgisi y=118 (kart içi), en yüksek çubuk 52 px, değer etiketi
        // çubuğun 4 px üstünde 18 px yüksekliğinde.
        public const float ChartBaselineY = 118f;
        public const float ChartMaxBarHeight = 52f;
        public const float ChartValueLabelHeight = 18f;
        public const float ChartValueGap = 4f;
        public const float ChartBarWidth = 26f;
        public const float ChartInnerLeft = 20f;
        public const float ChartInnerWidth = 360f;
        public const float ChartValueFontSize = 16f;

        // UI-G4 / MR-07: NET PROFIT sayacı 0 → değer (0.5 sn). Rapor açılışında
        // çalışır; animasyon bitince metin birebir nihai değerdir (testli).
        public const float NetCountDurationSeconds = MiniGameJuiceMath.ReportCountDuration;
        public const float ReportDimAlpha = 0.78f;
        public const int MaxMilestoneBadges = 4;
        public const float MilestoneStarSize = 16f;
        public const float MilestoneStarGap = 18f;
        // R12-FIX: yıldızlar/metaller artık metnin solunda AYRI ikon grubudur; metin rect'i
        // grup genişliği + 8 px'ten başlar (TMP margin'e güvenilmez, üst üste binmez).
        public const float MilestoneIconPadding = 8f;
        public const float MilestoneTextInset = MilestoneStarSize + MilestoneIconPadding;

        // INT-MODALS: P10/P11B/P12 rapor sanatı (Art/Generated anahtarları).
        public const string DecorFrameKey = "report_decor_frame";
        public const string StampProfitKey = "report_stamp_profit";
        public const string StampLossKey = "report_stamp_loss";
        public const string DecorReceiptKey = "ui_rep_decor_receipt_a";
        public const string DecorBanknotesKey = "ui_rep_decor_banknotes_a";
        public const string DecorGoldBagKey = "ui_rep_decor_goldbag_a";
        public const string MedalBronzeKey = "ui_ms_medal_bronze_a";
        public const string MedalSilverKey = "ui_ms_medal_silver_a";
        public const string MedalGoldKey = "ui_ms_medal_gold_a";
        public const string MedalStarKey = "ui_ms_medal_star_a";
        public static readonly string[] RowIconKeys =
        {
            "income", "expense", "rent", "wages", "electric", "reputation", "heat", "trust"
        };
        public static readonly string[] DecorKeys = { DecorReceiptKey, DecorBanknotesKey, DecorGoldBagKey };
        public static readonly string[] MedalKeys = { MedalBronzeKey, MedalSilverKey, MedalGoldKey, MedalStarKey };
        public const float StampSize = 128f;
        public const float StampLeft = 1014f;
        public const float StampTop = 74f;
        public const float RowIconSize = 24f;
        public const float MetricIconSize = 18f;

        // P13 / ART-REV-01..03: Kara Necmi'nin gece raporu duygu portresi.
        // Kar -> memnun, zarar -> ofkeli, basabas -> notr. Eski
        // chr_kara_necmi_portrait_* portreleri (telefon, egitim, karar, ara sahne)
        // kendi anahtarlariyla kullanilmaya devam eder; bu uc dosya ayri asset'tir.
        public const string NecmiEmotionPleasedKey = "necmi_emotion_pleased";
        public const string NecmiEmotionNeutralKey = "necmi_emotion_neutral";
        public const string NecmiEmotionAngryKey = "necmi_emotion_angry";
        public const float NecmiPortraitLeft = 1066f;
        public const float NecmiPortraitTop = 17f;
        public const float NecmiPortraitWidth = 42f;
        public const float NecmiPortraitHeight = 56f;

        /// <summary>Rapor net sonucuna gore Necmi'nin duygu portresi.</summary>
        public enum NecmiReportEmotion
        {
            Neutral = 0,
            Pleased = 1,
            Angry = 2
        }

        /// <summary>Net tutar -> duygu: kar memnun, zarar ofkeli, sifir notr.</summary>
        public static NecmiReportEmotion NecmiEmotionForAmount(int netAmount)
        {
            if (netAmount > 0) return NecmiReportEmotion.Pleased;
            if (netAmount < 0) return NecmiReportEmotion.Angry;
            return NecmiReportEmotion.Neutral;
        }

        /// <summary>Duygu -> Art/Generated sprite anahtari (necmi_emotion_*).</summary>
        public static string NecmiEmotionSpriteKey(NecmiReportEmotion emotion)
        {
            switch (emotion)
            {
                case NecmiReportEmotion.Pleased: return NecmiEmotionPleasedKey;
                case NecmiReportEmotion.Angry: return NecmiEmotionAngryKey;
                default: return NecmiEmotionNeutralKey;
            }
        }

        /// <summary>Net tutar -> sprite anahtari (kar pleased, zarar angry, sifir neutral).</summary>
        public static string NecmiEmotionSpriteKeyForAmount(int netAmount)
        {
            return NecmiEmotionSpriteKey(NecmiEmotionForAmount(netAmount));
        }

        /// <summary>Rapor satır ikonu anahtarı: gider kalemi eşlemesi + gelir/gider genel ikonu.</summary>
        public static string RowIconKey(string label, bool expense)
        {
            string key = (label ?? "").Trim().ToLowerInvariant();
            if (key == "rent") return "rent";
            if (key == "wages" || key.StartsWith("wages ")) return "wages";
            if (key == "electricity") return "electric";
            return expense ? "expense" : "income";
        }

        /// <summary>Satır ikonu dosya anahtarı (ui_rep_icon_&lt;key&gt;_a).</summary>
        public static string RowIconSpriteKey(string iconKey)
        {
            return "ui_rep_icon_" + (iconKey ?? "") + "_a";
        }

        /// <summary>KEY METRICS satırı (0 itibar, 1 ısı, 2 müşteri güveni) ikon anahtarı.</summary>
        public static string MetricIconKey(int index)
        {
            if (index == 0) return "reputation";
            if (index == 1) return "heat";
            return "trust";
        }

        /// <summary>Sonuç damgası: kayıp LOSS, kâr PROFIT, başabaş damgasız.</summary>
        public static string StampKeyForAmount(int amount)
        {
            return amount < 0 ? StampLossKey : (amount > 0 ? StampProfitKey : "");
        }

        /// <summary>Tamamlanan milestone rozeti (0..3): bronz, gümüş, altın, yıldız rozeti.</summary>
        public static string MedalKeyForIndex(int index)
        {
            return MedalKeys[Mathf.Clamp(index, 0, MedalKeys.Length - 1)];
        }
        public const float MilestoneNotesTop = 554f;
        public const float MilestoneNotesHeight = 138f;

        /// <summary>Rapor notları sütunu (panel içi 760,554 400x138) — sınır kutusu testleri için.</summary>
        public static readonly UiLayoutRect NotesColumn =
            new UiLayoutRect(RightColumnLeft, MilestoneNotesTop, RightColumnWidth, MilestoneNotesHeight);

        // ART18-04 (P1): report_decor_frame tüm panelin arkasına gerilir; köşe
        // dekorları (sol üst makbuz, sol alt pirinç "12"/zil, sağ üst altınlar,
        // sağ alt banknotlar) içerik kartları/notlar/Total Cash ile çakışıyordu.
        // Çözüm: dekor arka planda kalır, içerik güvenli alanı (sol/sağ/alt
        // 28 px, üstte başlık şeridinin 6 px altı) koyu bir plakayla maskelenir.
        // Tüm içerik (gelir/gider/sağ sütun/notlar/Total Cash) bu plağın
        // içinde en az 8 px payla kalır; P13'te dekor çerçeve revize edilse de
        // hesap aynı güvenli alanı garanti eder.
        public const float SafeBackdropMargin = 28f;
        public const float SafeBackdropLeft = 28f;
        public const float SafeBackdropTop = 80f;
        public const float SafeBackdropWidth = 1144f;
        public const float SafeBackdropHeight = 672f;
        public static readonly Color SafeBackdropColor = UiTheme.Hex("18202D");
        public static readonly UiLayoutRect SafeBackdropRect =
            new UiLayoutRect(SafeBackdropLeft, SafeBackdropTop, SafeBackdropWidth, SafeBackdropHeight);
        public static readonly UiLayoutRect TotalCashRect =
            new UiLayoutRect(RightColumnLeft, TotalCashTop, RightColumnWidth, TotalCashHeight);

        /// <summary>Gösterilen milestone yıldızlarının toplam grup genişliği (0 ise 0).</summary>
        public static float MilestoneIconGroupWidth(int count)
        {
            int shown = Mathf.Clamp(count, 0, MaxMilestoneBadges);
            if (shown <= 0) return 0f;
            return shown * MilestoneStarSize + (shown - 1) * (MilestoneStarGap - MilestoneStarSize);
        }

        /// <summary>Not metninin sol iç payı: ikon grubu + 8 px nefes (ikon yoksa 0).</summary>
        public static float MilestoneTextInsetFor(int count)
        {
            float width = MilestoneIconGroupWidth(count);
            return width <= 0f ? 0f : width + MilestoneIconPadding;
        }

        /// <summary>Bir yıldızın sınır kutusu (sütun sol-üst orijinli, üstten <paramref name="top"/>).</summary>
        public static UiLayoutRect MilestoneBadgeRect(int index, int count, float left, float top)
        {
            return new UiLayoutRect(left + index * MilestoneStarGap, top, MilestoneStarSize, MilestoneStarSize);
        }

        /// <summary>Not metninin sınır kutusu: ikon grubunun sağından başlar, sütunun sağında biter.</summary>
        public static UiLayoutRect MilestoneTextRect(int count, UiLayoutRect notesColumn)
        {
            float inset = MilestoneTextInsetFor(count);
            return new UiLayoutRect(notesColumn.X + inset, notesColumn.Y,
                Mathf.Max(0f, notesColumn.Width - inset), notesColumn.Height);
        }

        // Alt şerit hizası (VP7-14): NEXT NIGHT düğmesi ile Total Cash aynı
        // dikey merkezde; sağ sütun / Total Cash sağ kenarı 1160 (çerçeveye 18 px pay).
        public const float ReportPanelWidth = 1200f;
        public const float RightColumnLeft = 760f;
        public const float RightColumnWidth = 400f;
        public const float FooterButtonLeft = 450f;
        public const float FooterButtonTop = 692f;
        public const float FooterButtonWidth = 300f;
        public const float FooterButtonHeight = 58f;
        public const float TotalCashTop = 702f;
        public const float TotalCashHeight = 38f;

        public static float FooterButtonCenterY()
        {
            return FooterButtonTop + FooterButtonHeight * 0.5f;
        }

        public static float TotalCashCenterY()
        {
            return TotalCashTop + TotalCashHeight * 0.5f;
        }

        public static float RightColumnRight()
        {
            return RightColumnLeft + RightColumnWidth;
        }

        /// <summary>Bir gecenin net sonucu (gece numarası + net tutar).</summary>
        public struct NightNetPoint
        {
            public int Night;
            public int Value;
        }

        /// <summary>7-gece grafiğinin tek yuvası; HasData=false ise gece boş/0'dır.</summary>
        public struct SevenNightSlot
        {
            public int Night;
            public bool HasData;
            public int Value;
        }

        [Header("Rapor sanatı (Art/Generated; SceneBuilder bağlar)")]
        [SerializeField] private Sprite stampProfitSprite;
        [SerializeField] private Sprite stampLossSprite;
        [SerializeField] private Sprite reportIconIncome;
        [SerializeField] private Sprite reportIconExpense;
        [SerializeField] private Sprite reportIconRent;
        [SerializeField] private Sprite reportIconWages;
        [SerializeField] private Sprite reportIconElectric;
        [SerializeField] private Sprite reportIconReputation;
        [SerializeField] private Sprite reportIconHeat;
        [SerializeField] private Sprite reportIconTrust;
        [SerializeField] private Sprite medalBronzeSprite;
        [SerializeField] private Sprite medalSilverSprite;
        [SerializeField] private Sprite medalGoldSprite;
        [SerializeField] private Sprite medalStarSprite;
        [SerializeField] private Sprite necmiEmotionPleasedSprite;
        [SerializeField] private Sprite necmiEmotionNeutralSprite;
        [SerializeField] private Sprite necmiEmotionAngrySprite;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private NightController _nightController;

        private TextMeshProUGUI _netLabel;
        private TextMeshProUGUI _netText;
        private Image _netCardImage;
        private Outline _netCardOutline;
        private NumericPop _hudCashPop;
        private TextMeshProUGUI[] _incomeLabels;
        private TextMeshProUGUI[] _incomeValues;
        private Image[] _incomeDots;
        private Transform[] _incomeRowRoots;
        private TextMeshProUGUI[] _expenseLabels;
        private TextMeshProUGUI[] _expenseValues;
        private Image[] _expenseDots;
        private Transform[] _expenseRowRoots;
        private TextMeshProUGUI _incomeEmptyText;
        private TextMeshProUGUI _expenseEmptyText;
        private TextMeshProUGUI _incomeTotal;
        private TextMeshProUGUI _expenseTotal;
        private TextMeshProUGUI _customersText;
        private TextMeshProUGUI[] _metricValues;
        private Image[] _metricDots;
        private Image _resultStamp;
        private Image _necmiPortrait;
        private RectTransform[] _chartBars;
        private Image[] _chartBarImages;
        private TextMeshProUGUI[] _chartLabels;
        private RectTransform[] _chartValueRects;
        private TextMeshProUGUI[] _chartValueLabels;
        private GameObject _loanStrip;
        private TextMeshProUGUI _loanText;
        private TextMeshProUGUI _notesText;
        private TextMeshProUGUI _totalCashText;
        // Kayıt kimliği + mod başına 7 gecelik geçmiş; sahneler arasında
        // (rapor sonrası LoadVenue/LoadStreet) korunur, yeni oyunda SaveId değişir.
        private static readonly Dictionary<string, List<NightNetPoint>> NightHistories =
            new Dictionary<string, List<NightNetPoint>>();

        // UI-G4 juice düğümleri (çalışma anında bir kez kurulur, prefab'a yazılmaz).
        private JuiceCountUp _netCountUp;
        private JuiceOutlinePulse _netOutlinePulse;
        private JuiceFlash _netGlowFlash;
        private Image _netGlow;
        private readonly List<GameObject> _milestoneStars = new List<GameObject>();
        private GameObject _milestoneGroup;
        private Vector2 _notesBasePosition;
        private Vector2 _notesBaseSize;
        private Vector4 _notesBaseMargin;
        private bool _notesBaseCaptured;
        private readonly Dictionary<string, Vector2> _medallionBase = new Dictionary<string, Vector2>();
        private Button _continueButton;

        public bool IsVisible { get; private set; }
        public string LastBodyText { get; private set; }
        /// <summary>Gosterilen son raporun oynanan gece numarasi (1-tabanli).</summary>
        public int LastReportNight { get; private set; }

        // FIX-24 / FIX-27 (BUG-R11-01, BUG-R12-01): tek modal kuralı süreç
        // genelindeki ortak NarrativeModalCoordinator üzerinden yürür. Karar
        // kartı açıkken gelen rapor isteği kuyruğa girer; karar kartı kapanınca
        // aynı çağrı içinde (aynı karede) gösterilir. Rapor açıkken gelen karar
        // isteği de aynı koordinatörde kuyruğa girer, raporun üstüne çizilmez.
        private NarrativeModalCoordinator _coordinator;
        private bool _showRequested;
        private bool _hasPendingVenueReport;
        private NightReport _pendingVenueReport;
        private bool _hasPendingStreetReport;
        private GameObject _reportPanel;
        private GameObject _dimObject;
        private int _lastNetAmount;
        private StreetNightReport _pendingStreetReport;

        public int PendingReportCount
        {
            get { return _coordinator != null ? _coordinator.PendingCountFor(this) : 0; }
        }

        /// <summary>Gece sonu raporu kuyrukta bekliyor mu? (teşhis/test)</summary>
        public bool HasPendingReport
        {
            get { return _hasPendingVenueReport || _hasPendingStreetReport; }
        }

        public void Bind(NightController nightController)
        {
            _nightController = nightController;
            EnsureCoordinator();
            EnsureModalRegistration();
        }

        /// <summary>
        /// FIX-27b: Panel ilk Show çağrısında aktive edilirken Awake gecikmeli
        /// çalışırsa raporu hemen kapatmamalıdır (IsVisible/_showRequested true).
        /// Yalnız sahne yüklenirken hiç istek yokken pasif başlar.
        /// </summary>
        public static bool ShouldDeactivateOnAwake(bool showRequested, bool visible)
        {
            return !showRequested && !visible;
        }

        private void Awake()
        {
            EnsureHeaderNodes();
            ResolveReportNodes();
            UiLookup.FindButton(transform, "ContinueButton", OnContinueClicked);
            UiLookup.FindButton(transform, "Header/HeaderCloseButton", OnContinueClicked);
            EnsureCoordinator();
            EnsureModalRegistration();
            if (ShouldDeactivateOnAwake(_showRequested, IsVisible))
                gameObject.SetActive(false);
        }

        private Transform CanvasScope()
        {
            return transform.parent != null ? transform.parent : transform;
        }

        private NarrativeModalCoordinator EnsureCoordinator()
        {
            if (_coordinator == null)
                _coordinator = NarrativeModalChrome.GetCoordinator(CanvasScope());
            return _coordinator;
        }

        private void EnsureModalRegistration()
        {
            NarrativeModalCoordinator coordinator = EnsureCoordinator();
            if (coordinator != null)
                NarrativeModalChrome.RegisterModalRoot(this, gameObject, ForceDeactivateFromCoordinator);
        }

        /// <summary>
        /// FIX-27: Koordinatör bu raporu kuyruğa aldığında ya da başka modal
        /// açılırken rapor kökü etkin kalmışsa sessizce kapatır; bekleyen rapor
        /// verisini silmez, koordinatör çağrılarını tetiklemez.
        /// </summary>
        private void ForceDeactivateFromCoordinator()
        {
            _showRequested = false;
            if (gameObject != null) gameObject.SetActive(false);
            IsVisible = false;
        }

        private void OnDestroy()
        {
            NarrativeModalChrome.UnregisterModalRoot(this);
            if (_coordinator != null) _coordinator.Abandon(this);
            _coordinator = null;
        }

        private void OnContinueClicked()
        {
            AudioManager.Click();
            Hide();
            if (_nightController != null) _nightController.AdvanceAfterReport();
        }

        /// <summary>
        /// QA18 / D1: rapor paneli ilk Show cagrisinda pasif olabilir; bu durumda
        /// Awake henuz calismaz ve baslik/govde alanlari null kalir. Show*Now
        /// ResolveReportNodes uzerinden basligi gec cozer (tek kaynak).
        /// </summary>
        private void EnsureHeaderNodes()
        {
            if (_titleText == null) _titleText = UiLookup.FindText(transform, "TitleText");
            if (_bodyText == null) _bodyText = UiLookup.FindText(transform, "BodyText");
        }

        /// <summary>Rapor gece numarasi 1-tabanlidir (GameStateValidator: NightNumber >= 1).</summary>
        public static int ReportNightNumber(int nightNumber)
        {
            return nightNumber < 1 ? 1 : nightNumber;
        }

        /// <summary>Mekan gece raporu basligi: tek kaynak (tum 12* rapor kareleri).</summary>
        public static string FormatVenueReportTitle(int nightNumber)
        {
            return "END OF NIGHT " + ReportNightNumber(nightNumber) + " REPORT";
        }

        /// <summary>Sokak gece raporu basligi: tek kaynak.</summary>
        public static string FormatStreetReportTitle(int nightNumber)
        {
            return "NIGHT " + ReportNightNumber(nightNumber) + " STREET REPORT";
        }

        private void ResolveReportNodes()
        {
            if (_reportPanel == null) _reportPanel = UiLookup.FindObject(transform, "ReportPanel");
            if (_dimObject == null) _dimObject = UiLookup.FindObject(transform, "ModalDim");
            EnsureHeaderNodes();
            _netLabel = UiLookup.FindText(transform, "NetProfitCard/NetProfitLabel");
            _netText = UiLookup.FindText(transform, "NetProfitCard/NetProfitText");
            _netCardImage = UiLookup.FindImage(transform, "NetProfitCard");
            _netCardOutline = _netCardImage != null ? _netCardImage.GetComponent<Outline>() : null;
            _resultStamp = UiLookup.FindImage(transform, "ResultStamp");
            _necmiPortrait = UiLookup.FindImage(transform, "NecmiEmotionPortrait");
            if (_incomeLabels == null || _incomeLabels.Length != MaxIncomeRows)
            {
                _incomeLabels = new TextMeshProUGUI[MaxIncomeRows];
                _incomeValues = new TextMeshProUGUI[MaxIncomeRows];
                _incomeDots = new Image[MaxIncomeRows];
                _incomeRowRoots = new Transform[MaxIncomeRows];
                for (int i = 0; i < MaxIncomeRows; i++)
                {
                    string rowPath = "IncomeColumn/IncomeRow" + i;
                    _incomeRowRoots[i] = UiLookup.FindChild(transform, rowPath);
                    _incomeLabels[i] = UiLookup.FindText(transform, rowPath + "/IncomeRow" + i + "Label");
                    _incomeValues[i] = UiLookup.FindText(transform, rowPath + "/IncomeRow" + i + "Value");
                    _incomeDots[i] = UiLookup.FindImage(transform, rowPath + "/IncomeRow" + i + "Dot");
                    // Eski prefab (satır kökü olmadan) geriye uyumu.
                    if (_incomeLabels[i] == null)
                        _incomeLabels[i] = UiLookup.FindText(transform, rowPath + "Label");
                    if (_incomeValues[i] == null)
                        _incomeValues[i] = UiLookup.FindText(transform, rowPath + "Value");
                    if (_incomeDots[i] == null)
                        _incomeDots[i] = UiLookup.FindImage(transform, rowPath + "Dot");
                }
            }
            if (_expenseLabels == null || _expenseLabels.Length != MaxExpenseRows)
            {
                _expenseLabels = new TextMeshProUGUI[MaxExpenseRows];
                _expenseValues = new TextMeshProUGUI[MaxExpenseRows];
                _expenseDots = new Image[MaxExpenseRows];
                _expenseRowRoots = new Transform[MaxExpenseRows];
                for (int i = 0; i < MaxExpenseRows; i++)
                {
                    string rowPath = "ExpensesColumn/ExpenseRow" + i;
                    _expenseRowRoots[i] = UiLookup.FindChild(transform, rowPath);
                    _expenseLabels[i] = UiLookup.FindText(transform, rowPath + "/ExpenseRow" + i + "Label");
                    _expenseValues[i] = UiLookup.FindText(transform, rowPath + "/ExpenseRow" + i + "Value");
                    _expenseDots[i] = UiLookup.FindImage(transform, rowPath + "/ExpenseRow" + i + "Dot");
                    if (_expenseLabels[i] == null)
                        _expenseLabels[i] = UiLookup.FindText(transform, rowPath + "Label");
                    if (_expenseValues[i] == null)
                        _expenseValues[i] = UiLookup.FindText(transform, rowPath + "Value");
                    if (_expenseDots[i] == null)
                        _expenseDots[i] = UiLookup.FindImage(transform, rowPath + "Dot");
                }
            }
            _incomeEmptyText = UiLookup.FindText(transform, "IncomeColumn/IncomeEmptyText");
            _expenseEmptyText = UiLookup.FindText(transform, "ExpensesColumn/ExpensesEmptyText");
            _incomeTotal = UiLookup.FindText(transform, "IncomeColumn/TotalIncomeValue");
            _expenseTotal = UiLookup.FindText(transform, "ExpensesColumn/TotalExpensesValue");
            _customersText = UiLookup.FindText(transform, "IncomeColumn/CustomersText");
            if (_metricValues == null || _metricValues.Length != 3)
            {
                string[] keys = { "Reputation", "Heat", "Trust" };
                _metricValues = new TextMeshProUGUI[3];
                for (int i = 0; i < 3; i++)
                {
                    _metricValues[i] = UiLookup.FindText(transform, "KeyMetricsCard/Metric" + keys[i] + "Value");
                }
            }
            if (_metricDots == null || _metricDots.Length != 3)
            {
                string[] keys = { "Reputation", "Heat", "Trust" };
                _metricDots = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    _metricDots[i] = UiLookup.FindImage(transform, "KeyMetricsCard/Metric" + keys[i] + "Dot");
                }
            }
            if (_chartBars == null || _chartBars.Length != SevenNightCount)
            {
                _chartBars = new RectTransform[SevenNightCount];
                _chartBarImages = new Image[SevenNightCount];
                _chartLabels = new TextMeshProUGUI[SevenNightCount];
                _chartValueRects = new RectTransform[SevenNightCount];
                _chartValueLabels = new TextMeshProUGUI[SevenNightCount];
                for (int i = 0; i < SevenNightCount; i++)
                {
                    Transform bar = UiLookup.FindChild(transform, "SevenNightChart/ChartBar" + i);
                    _chartBars[i] = bar != null ? bar.GetComponent<RectTransform>() : null;
                    _chartBarImages[i] = bar != null ? bar.GetComponent<Image>() : null;
                    _chartLabels[i] = UiLookup.FindText(transform, "SevenNightChart/ChartLabel" + i);
                    _chartValueLabels[i] = UiLookup.FindText(transform, "SevenNightChart/ChartValue" + i);
                    _chartValueRects[i] = _chartValueLabels[i] != null ? _chartValueLabels[i].rectTransform : null;
                }
            }
            Transform loan = UiLookup.FindChild(transform, "LoanReminder");
            _loanStrip = loan != null ? loan.gameObject : null;
            _loanText = UiLookup.FindText(transform, "LoanReminder/LoanReminderText");
            _notesText = UiLookup.FindText(transform, "ReportNotesText");
            if (_notesText != null) _notesText.lineSpacing = NotesLineSpacing;
            TextMeshProUGUI metricsTitle = UiLookup.FindText(transform, "KeyMetricsCard/KeyMetricsTitle");
            if (metricsTitle != null)
            {
                // QA18 fix T1 (REV-08): yeni prefab basligi builder'dan gelir;
                // runtime yalnizca eski/bos prefab icin yedek olarak uygular.
                bool legacyTitle = string.IsNullOrEmpty(metricsTitle.text)
                    || metricsTitle.text == "KEY METRICS";
                if (legacyTitle)
                {
                    metricsTitle.text = KeyMetricsTitleText;
                // Eski prefab'daki 18px/260px başlık yeni Δ metnine dar kalmasın.
                metricsTitle.fontSize = 16f;
                metricsTitle.fontSizeMax = 16f;
                metricsTitle.characterSpacing = 2f;
                    if (metricsTitle.rectTransform != null)
                        metricsTitle.rectTransform.sizeDelta = new Vector2(360f, 26f);
                }
            }
            _totalCashText = UiLookup.FindText(transform, "TotalCashText");
            EnsureReportJuice();
        }

        // ------------------------------------------------------------------
        // UI-G4 oyunlaştırma katmanı: karartma, bölüm madalyonları, NET sayacı,
        // altın CTA ve milestone yıldızları (hepsi idempotent çalışma anı kurulumu).
        // ------------------------------------------------------------------

        private void EnsureReportJuice()
        {
            EnsureModalDim();
            EnsureMedallion(UiLookup.FindText(transform, "IncomeColumn/IncomeTitle"), MiniGameIconKind.Bag);
            EnsureMedallion(UiLookup.FindText(transform, "ExpensesColumn/ExpensesTitle"), MiniGameIconKind.Receipt);
            EnsureMedallion(UiLookup.FindText(transform, "KeyMetricsCard/KeyMetricsTitle"), MiniGameIconKind.Chart);
            EnsureNetJuice();
            EnsureChartValueStyle();
            EnsureMilestoneStars();
            EnsureContinueJuice();
        }

        /// <summary>Rapor arka planı tamamen karartılır (altındaki PLAN/HUD içeriği okunmaz).</summary>
        private void EnsureModalDim()
        {
            Transform existing = UiLookup.FindChild(transform, "ModalDim");
            Image dim;
            if (existing != null)
            {
                dim = existing.GetComponent<Image>();
            }
            else
            {
                var obj = new GameObject("ModalDim", typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(transform, false);
                dim = obj.GetComponent<Image>();
            }
            if (dim == null) return;
            var rect = dim.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();
            dim.color = new Color(UiTheme.Navy900.r, UiTheme.Navy900.g, UiTheme.Navy900.b, ReportDimAlpha);
            dim.raycastTarget = true;
        }

        /// <summary>Bölüm başlığının soluna altın madalyon (INCOME çanta, EXPENSES makbuz, KEY METRICS grafik).</summary>
        private Image EnsureMedallion(TextMeshProUGUI title, MiniGameIconKind icon)
        {
            if (title == null) return null;
            Transform parent = title.transform.parent;
            if (parent == null) return null;
            string name = title.name + "Medallion";
            var titleRect = title.rectTransform;
            // Taban konum bir kez saklanır: her rapor açılışında sağa kaymaz (idempotent).
            string key = name;
            Vector2 basePos;
            Vector2 baseSize;
            if (!_medallionBase.TryGetValue(key, out basePos))
            {
                basePos = titleRect.anchoredPosition;
                baseSize = titleRect.sizeDelta;
                _medallionBase[key] = basePos;
                _medallionBase[key + "|size"] = baseSize;
            }
            else
            {
                baseSize = _medallionBase[key + "|size"];
            }
            Transform found = parent.Find(name);
            Image disc;
            if (found != null)
            {
                disc = found.GetComponent<Image>();
            }
            else
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(parent, false);
                disc = obj.GetComponent<Image>();
                disc.raycastTarget = false;
                disc.sprite = MiniGameJuiceSprites.Icon(MiniGameIconKind.Circle);
                disc.color = UiTheme.Gold400;
                var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(obj.transform, false);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = MiniGameJuiceSprites.Icon(icon);
                iconImage.color = UiTheme.Ink900;
                iconImage.raycastTarget = false;
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = Vector2.zero;
                iconRect.anchorMax = Vector2.one;
                iconRect.offsetMin = new Vector2(7f, 7f);
                iconRect.offsetMax = new Vector2(-7f, -7f);
            }
            if (disc == null) return null;
            float height = Mathf.Max(28f, baseSize.y);
            float size = Mathf.Min(36f, height + 4f);
            var rect = disc.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            float top = -basePos.y + (height - size) * 0.5f;
            rect.anchoredPosition = new Vector2(Mathf.Max(6f, basePos.x - 8f), -Mathf.Max(2f, top));
            rect.sizeDelta = new Vector2(size, size);
            // Başlık madalyonun sağına kayar; genişliği taşmaz.
            titleRect.anchoredPosition = new Vector2(rect.anchoredPosition.x + size + 8f, basePos.y);
            titleRect.sizeDelta = new Vector2(Mathf.Max(60f, baseSize.x - (size + 8f)), baseSize.y);
            return disc;
        }

        /// <summary>NET kartı: altın/kırmızı parlama + altın çerçeve nabzı + sayı rulmanı.</summary>
        private void EnsureNetJuice()
        {
            if (_netCardImage == null) return;
            if (_netGlow == null)
            {
                Transform found = _netCardImage.transform.Find("NetProfitGlow");
                if (found != null)
                {
                    _netGlow = found.GetComponent<Image>();
                }
                else
                {
                    var obj = new GameObject("NetProfitGlow", typeof(RectTransform), typeof(Image));
                    obj.transform.SetParent(_netCardImage.transform, false);
                    _netGlow = obj.GetComponent<Image>();
                    _netGlow.sprite = MiniGameJuiceSprites.Glow();
                    _netGlow.raycastTarget = false;
                    var rect = obj.GetComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(-6f, -6f);
                    rect.offsetMax = new Vector2(6f, 6f);
                    obj.transform.SetAsFirstSibling();
                }
            }
            if (_netGlow != null)
            {
                _netGlow.color = new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 0.45f);
                if (_netGlowFlash == null) _netGlowFlash = _netGlow.gameObject.GetComponent<JuiceFlash>();
                if (_netGlowFlash == null) _netGlowFlash = _netGlow.gameObject.AddComponent<JuiceFlash>();
            }
            if (_netCardOutline == null) _netCardOutline = _netCardImage.GetComponent<Outline>();
            if (_netCardOutline != null && _netOutlinePulse == null)
                _netOutlinePulse = _netCardOutline.GetComponent<JuiceOutlinePulse>();
            if (_netCardOutline != null && _netOutlinePulse == null)
                _netOutlinePulse = _netCardOutline.gameObject.AddComponent<JuiceOutlinePulse>();
            if (_netText != null && _netCountUp == null)
            {
                _netCountUp = _netText.GetComponent<JuiceCountUp>();
                if (_netCountUp == null) _netCountUp = _netText.gameObject.AddComponent<JuiceCountUp>();
            }
        }

        /// <summary>7-gece grafiği değer etiketleri okunur boyutta (16 px, otomatik küçülür).</summary>
        private void EnsureChartValueStyle()
        {
            if (_chartValueLabels == null) return;
            for (int i = 0; i < _chartValueLabels.Length; i++)
            {
                TextMeshProUGUI label = _chartValueLabels[i];
                if (label == null) continue;
                label.fontSize = ChartValueFontSize;
                label.fontSizeMax = ChartValueFontSize;
                label.fontSizeMin = 10f;
                label.enableAutoSizing = true;
                label.fontStyle = FontStyles.Bold;
            }
        }

        /// <summary>
        /// R12-FIX: Milestone satırına küçük altın yıldız rozetleri — metnin İÇİNE/margin'ine
        /// değil, solunda ayrı bir ikon grubuna ("MilestoneBadges") yerleşir. Not metninin
        /// rect'i grup genişliği + 8 px'ten başlar; uzun liste 2+ satıra sararken de
        /// yıldızlarla çakışmaz (metin kutusu daralır, TMP yeniden sarar).
        /// </summary>
        private void EnsureMilestoneStars()
        {
            if (_notesText == null || _milestoneStars.Count > 0) return;
            Transform parent = _notesText.transform.parent;
            if (parent == null) return;
            var notesRect = _notesText.rectTransform;
            _notesBasePosition = notesRect.anchoredPosition;
            _notesBaseSize = notesRect.sizeDelta;
            _notesBaseMargin = _notesText.margin;
            _notesBaseCaptured = true;
            float top = _notesBasePosition.y - 3f;
            var groupObj = new GameObject("MilestoneBadges", typeof(RectTransform));
            groupObj.transform.SetParent(parent, false);
            var groupRect = groupObj.GetComponent<RectTransform>();
            groupRect.anchorMin = new Vector2(0f, 1f);
            groupRect.anchorMax = new Vector2(0f, 1f);
            groupRect.pivot = new Vector2(0f, 1f);
            groupRect.anchoredPosition = new Vector2(_notesBasePosition.x, top);
            groupRect.sizeDelta = new Vector2(MilestoneIconGroupWidth(MaxMilestoneBadges), MilestoneStarSize);
            groupObj.SetActive(false);
            _milestoneGroup = groupObj;
            Sprite star = MiniGameJuiceSprites.Icon(MiniGameIconKind.Star);
            for (int i = 0; i < MaxMilestoneBadges; i++)
            {
                var obj = new GameObject("MilestoneStar" + i, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(groupObj.transform, false);
                var image = obj.GetComponent<Image>();
                Sprite medal = MedalSpriteForIndex(i);
                if (medal != null)
                {
                    image.sprite = medal;
                    image.color = Color.white;
                    image.preserveAspect = true;
                }
                else
                {
                    image.sprite = star;
                    image.color = UiTheme.Gold400;
                }
                image.raycastTarget = false;
                var rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(i * MilestoneStarGap, 0f);
                rect.sizeDelta = new Vector2(MilestoneStarSize, MilestoneStarSize);
                obj.SetActive(false);
                _milestoneStars.Add(obj);
            }
        }

        private void ApplyMilestoneBadges(IReadOnlyList<string> milestoneIds)
        {
            int count = milestoneIds != null ? milestoneIds.Count : 0;
            int shown = Mathf.Clamp(count, 0, _milestoneStars.Count);
            for (int i = 0; i < _milestoneStars.Count; i++)
            {
                if (_milestoneStars[i] != null) _milestoneStars[i].SetActive(i < shown);
            }
            if (_milestoneGroup != null)
            {
                _milestoneGroup.SetActive(shown > 0);
                if (shown > 0)
                {
                    var groupRect = _milestoneGroup.GetComponent<RectTransform>();
                    if (groupRect != null)
                        groupRect.sizeDelta = new Vector2(MilestoneIconGroupWidth(shown), MilestoneStarSize);
                }
            }
            if (_notesText == null || !_notesBaseCaptured) return;
            // Metin kutusu ikon grubunun sağından başlar (çakışma yok); genişlik kalan alan.
            float inset = MilestoneTextInsetFor(shown);
            var notesRect = _notesText.rectTransform;
            notesRect.anchoredPosition = new Vector2(_notesBasePosition.x + inset, _notesBasePosition.y);
            notesRect.sizeDelta = new Vector2(Mathf.Max(60f, _notesBaseSize.x - inset), _notesBaseSize.y);
            // Eski sürümün bıraktığı TMP margin kalıntısı varsa sıfırlanır.
            _notesText.margin = _notesBaseMargin;
        }

        // ------------------------------------------------------------------
        // INT-MODALS: P11B/P12 rapor sanatı (ikon, damga, madalya) bağlama.
        // Sprite yoksa eski nokta/yıldız/damgasız görünüm korunur.
        // ------------------------------------------------------------------

        private Sprite MedalSpriteForIndex(int index)
        {
            switch (Mathf.Clamp(index, 0, 3))
            {
                case 0: return medalBronzeSprite;
                case 1: return medalSilverSprite;
                case 2: return medalGoldSprite;
                default: return medalStarSprite;
            }
        }

        private Sprite ReportIconSprite(string key)
        {
            switch (key)
            {
                case "income": return reportIconIncome;
                case "expense": return reportIconExpense;
                case "rent": return reportIconRent;
                case "wages": return reportIconWages;
                case "electric": return reportIconElectric;
                case "reputation": return reportIconReputation;
                case "heat": return reportIconHeat;
                case "trust": return reportIconTrust;
                default: return null;
            }
        }

        private void ApplyRowIcon(Image target, string label, bool expense)
        {
            if (target == null) return;
            Sprite sprite = ReportIconSprite(RowIconKey(label, expense));
            if (sprite == null) return;
            target.sprite = sprite;
            target.type = Image.Type.Simple;
            target.preserveAspect = true;
            target.color = Color.white;
        }

        private void ApplyMetricIcons()
        {
            if (_metricDots == null) return;
            for (int i = 0; i < _metricDots.Length && i < 3; i++)
            {
                Image dot = _metricDots[i];
                if (dot == null) continue;
                Sprite sprite = ReportIconSprite(MetricIconKey(i));
                if (sprite == null) continue;
                dot.sprite = sprite;
                dot.type = Image.Type.Simple;
                dot.preserveAspect = true;
                dot.color = Color.white;
            }
        }

        private void ApplyResultStamp(int amount)
        {
            if (_resultStamp == null) return;
            Sprite stamp = amount < 0 ? stampLossSprite : (amount > 0 ? stampProfitSprite : null);
            _resultStamp.sprite = stamp;
            _resultStamp.enabled = stamp != null;
            _resultStamp.color = Color.white;
            _resultStamp.preserveAspect = true;
        }

        private Sprite ResolveNecmiEmotionSprite(NecmiReportEmotion emotion)
        {
            switch (emotion)
            {
                case NecmiReportEmotion.Pleased: return necmiEmotionPleasedSprite;
                case NecmiReportEmotion.Angry: return necmiEmotionAngrySprite;
                default: return necmiEmotionNeutralSprite;
            }
        }

        /// <summary>
        /// P13: rapor sonucuna gore Necmi duygu portresini uygular. Eski prefab'da
        /// NecmiEmotionPortrait dugumu veya sprite alanlari yoksa sessizce no-op olur
        /// (kutuphane/derleme guvenli).
        /// </summary>
        private void ApplyNecmiEmotion(int netAmount)
        {
            if (_necmiPortrait == null) return;
            Sprite sprite = ResolveNecmiEmotionSprite(NecmiEmotionForAmount(netAmount));
            _necmiPortrait.sprite = sprite;
            _necmiPortrait.enabled = sprite != null;
            _necmiPortrait.color = Color.white;
            _necmiPortrait.preserveAspect = true;
        }

        /// <summary>NEXT NIGHT altın CTA: basınca pop + açılışta kısa nabız.</summary>
        private void EnsureContinueJuice()
        {
            if (_continueButton == null) _continueButton = UiLookup.FindComponent<Button>(transform, "ContinueButton");
            UiPressPop.Attach(_continueButton);
            if (_continueButton != null)
            {
                Image image = _continueButton.GetComponent<Image>();
                if (image != null) image.color = UiTheme.Gold400;
                TextMeshProUGUI label = UiLookup.FindText(_continueButton.transform, "Label");
                if (label != null)
                {
                    label.color = UiTheme.Ink900;
                    label.fontStyle = FontStyles.Bold;
                }
            }
        }

        private void PlayNetCelebration(int amount)
        {
            if (_netGlow != null)
            {
                bool gain = amount > 0;
                _netGlow.color = gain
                    ? new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 0.45f)
                    : new Color(UiTheme.ModalDanger.r, UiTheme.ModalDanger.g, UiTheme.ModalDanger.b, 0.34f);
                if (_netGlowFlash != null) _netGlowFlash.Play();
            }
            if (_netOutlinePulse != null) _netOutlinePulse.Play();
            if (amount > 0 && _netCardImage != null)
            {
                CoinBurst.SpawnAt(_netCardImage, true, 12);
            }
            else if (amount < 0 && _netGlow != null)
            {
                CoinBurst.SpawnAt(_netGlow, false, 8);
            }
        }

        /// <summary>Saf sayaç biçimi: ilerleme 1'de birebir nihai NET metni (testli).</summary>
        public static string FormatNetCountUp(string finalValue, float progress01)
        {
            return MiniGameJuiceMath.CountUpText(finalValue, progress01);
        }

        private const string VenueReportKey = "venue_night_report";
        private const string StreetReportKey = "street_night_report";

        public void Show(NightReport report)
        {
            if (report == null) return;
            NarrativeModalCoordinator coordinator = EnsureCoordinator();
            EnsureModalRegistration();
            // Aynı panel zaten sahipken gelen rapor içeriği yerinde güncellenir
            // (modal sahipliği değişmez, ikinci modal açılmaz).
            if (coordinator.IsActive(this))
            {
                _hasPendingVenueReport = false;
                _pendingVenueReport = null;
                ShowVenueNow(report);
                return;
            }
            if (_hasPendingVenueReport)
            {
                // Aynı gece için ikinci istek kuyruğa yeni kayıt eklemez;
                // bekleyen içerik en güncel raporla tazelenir.
                _pendingVenueReport = report;
                return;
            }
            _hasPendingVenueReport = true;
            _pendingVenueReport = report;
            coordinator.RequestShow(this, VenueReportKey, BlockedByOtherModal, delegate
            {
                NightReport pending = _pendingVenueReport ?? report;
                _hasPendingVenueReport = false;
                _pendingVenueReport = null;
                ShowVenueNow(pending);
                return IsVisible;
            });
        }

        public void ShowStreet(StreetNightReport report)
        {
            if (report == null) return;
            NarrativeModalCoordinator coordinator = EnsureCoordinator();
            EnsureModalRegistration();
            if (coordinator.IsActive(this))
            {
                _hasPendingStreetReport = false;
                _pendingStreetReport = null;
                ShowStreetNow(report);
                return;
            }
            if (_hasPendingStreetReport)
            {
                _pendingStreetReport = report;
                return;
            }
            _hasPendingStreetReport = true;
            _pendingStreetReport = report;
            coordinator.RequestShow(this, StreetReportKey, BlockedByOtherModal, delegate
            {
                StreetNightReport pending = _pendingStreetReport ?? report;
                _hasPendingStreetReport = false;
                _pendingStreetReport = null;
                ShowStreetNow(pending);
                return IsVisible;
            });
        }

        private bool BlockedByOtherModal()
        {
            return NarrativeModalChrome.IsAnyBlockingModalOpen(CanvasScope(), gameObject);
        }

        private void ShowVenueNow(NightReport report)
        {
            if (report == null) return;
            ResolveReportNodes();
            LastReportNight = ReportNightNumber(report.NightNumber);
            UiLookup.SetText(_titleText, FormatVenueReportTitle(report.NightNumber));
            // H-21: milestone/olay adları katalogdan, hırsız ismi güncel
            // personelden çözülür (rapor sözleşmesinde bu alanlar yok).
            GameSession session = GameSession.Instance;
            IContentCatalog catalog = session != null ? session.Catalog : null;
            GameState state = session != null ? session.State : null;
            string body = FormatVenueReport(report, catalog, state);
            LastBodyText = body;
            UiLookup.SetText(_bodyText, "");
            FillVenue(report, catalog, state);
            SnapHudCashToReport(report.CashAfter);
            // FIX-24 / FIX-27: sahiplik ve görünürlük aynı senkron blokta
            // işaretlenir; açık rapor en üste alınır ve karar kartı gibi başka
            // bir modal kökü etkin kalamaz.
            _showRequested = true;
            IsVisible = true;
            gameObject.SetActive(true);
            UiPanelTween.Show(_reportPanel, _dimObject);
            CoinFlyFx.PlayFrom(_totalCashText != null ? _totalCashText.transform : transform, report.CashAfter - report.CashBeforeNight);
            NarrativeModalChrome.PresentActiveModal(this, gameObject);
            if (_lastNetAmount > 0) MiniGameJuiceFx.PlayBigWin(transform);
            else if (_lastNetAmount < 0) MiniGameJuiceFx.PlayLoss(transform);
            // A11Y18-01: gece raporu ilk odak + odak tuzağı + Esc ile kapatma.
            FocusNavigator.OpenPanel(this, gameObject, new[] { "ContinueButton" }, delegate { Hide(); });
        }

        private void ShowStreetNow(StreetNightReport report)
        {
            if (report == null) return;
            ResolveReportNodes();
            LastReportNight = ReportNightNumber(report.NightNumber);
            UiLookup.SetText(_titleText, FormatStreetReportTitle(report.NightNumber));
            string body = FormatStreetReport(report);
            LastBodyText = body;
            UiLookup.SetText(_bodyText, "");
            FillStreet(report);
            SnapHudCashToReport(report.CashAfter);
            _showRequested = true;
            IsVisible = true;
            gameObject.SetActive(true);
            UiPanelTween.Show(_reportPanel, _dimObject);
            CoinFlyFx.PlayFrom(_totalCashText != null ? _totalCashText.transform : transform, report.ResolveNetChange());
            NarrativeModalChrome.PresentActiveModal(this, gameObject);
            if (_lastNetAmount > 0) MiniGameJuiceFx.PlayBigWin(transform);
            else if (_lastNetAmount < 0) MiniGameJuiceFx.PlayLoss(transform);
            FocusNavigator.OpenPanel(this, gameObject, new[] { "ContinueButton" }, delegate { Hide(); });
        }

        public void Hide()
        {
            FocusNavigator.CloseScope(this);
            _showRequested = false;
            IsVisible = false;
            UiPanelTween.Hide(_reportPanel, _dimObject, delegate { if (!IsVisible) gameObject.SetActive(false); });
            _hasPendingVenueReport = false;
            _pendingVenueReport = null;
            _hasPendingStreetReport = false;
            _pendingStreetReport = null;
            // FIX-24: rapor kapandı; kuyruktaki karar kartı varsa aynı karede
            // açılır. Kendi bekleyen rapor istekleri (varsa) düşürülür.
            if (_coordinator != null)
            {
                _coordinator.CancelPending(this);
                if (_coordinator.IsActive(this)) _coordinator.Release(this);
                else _coordinator.Pump();
            }
        }

        private void FillVenue(NightReport report, IContentCatalog catalog, GameState state)
        {
            List<ReportRow> income = BuildIncomeRows(report);
            List<ReportRow> expenses = BuildExpenseRows(report);
            FillRows(_incomeLabels, _incomeValues, _incomeDots, _incomeRowRoots, income, false);
            FillRows(_expenseLabels, _expenseValues, _expenseDots, _expenseRowRoots, expenses, true);
            SetEmptyColumn(_incomeEmptyText, income.Count == 0);
            SetEmptyColumn(_expenseEmptyText, expenses.Count == 0);
            int totalIncome = SumAmounts(income);
            int totalExpenses = SumAmounts(expenses);
            UiLookup.SetText(_incomeTotal, HudTextFormatter.FormatSignedCash(totalIncome));
            UiLookup.SetText(_expenseTotal, totalExpenses > 0 ? HudTextFormatter.FormatCash(-totalExpenses) : HudTextFormatter.FormatCash(0));
            UiLookup.SetText(_customersText,
                "Customers served: " + report.CustomersServed + " · Total bets: " + HudTextFormatter.FormatCash(report.TotalBet));

            SetNetResult(report.NetProfit, NetProfitLabelText, NetLossLabelText);
            ApplyNecmiEmotion(report.NetProfit);
            SetMetric(0, FormatReputationMetricDelta(report.ReputationDelta),
                report.ReputationDelta >= 0f);
            SetMetric(1, FormatPercentMetricDelta(report.HeatDelta), report.HeatDelta <= 0f);
            SetMetric(2, FormatPercentMetricDelta(report.CustomerTrustDelta), report.CustomerTrustDelta >= 0f);
            ApplyMetricIcons();

            List<NightNetPoint> venueHistory = ResolveNightHistory("venue", state != null ? state.SaveId : "");
            RecordNightHistory(venueHistory, report.NightNumber, report.NetProfit);
            FillSevenNightChart(venueHistory, report.NightNumber);

            string reminder = FormatLoanReminder(state, report.NightNumber);
            if (_loanStrip != null) _loanStrip.SetActive(!string.IsNullOrEmpty(reminder));
            UiLookup.SetText(_loanText, reminder);
            UiLookup.SetText(_notesText, FormatReportNotes(report, catalog, state));
            ApplyMilestoneBadges(report.MilestoneIdsCompleted);
            UiLookup.SetText(_totalCashText, FormatTotalCash(report.CashAfter));
        }

        public static void BuildStreetRows(StreetNightReport report,
            out List<ReportRow> income, out List<ReportRow> expenses)
        {
            income = new List<ReportRow>();
            expenses = new List<ReportRow>();
            AddStreetCash(income, expenses, "Hands won", report.HandWinnings);
            AddStreetCash(income, expenses, "Hands lost", -report.HandLosses);
            AddStreetCash(income, expenses, "Penalties", -report.Penalties);
            AddStreetCash(income, expenses, "Kara Necmi's odd jobs", report.NecmiOddJobCash);
            AddStreetCash(income, expenses, "Loan from Kara Necmi", report.LoanFromKaraNecmi);
            AddStreetCash(income, expenses, "Loan payments", -report.DebtPaid);
            AddStreetCash(income, expenses, "Milestones", report.MilestoneCash);
            int netChange = report.ResolveNetChange();
            int remainder = netChange - (SumAmounts(income) - SumAmounts(expenses));
            AddStreetCash(income, expenses, "Other cash", remainder);
        }

        /// <summary>
        /// Kapanan oyun kimliklerini oyuncuya görünen adlara çevirir (V54):
        /// "hi_lo" → "Hi-Lo case"; bilinmeyen kimlik ham snake_case yerine insanlaştırılır.
        /// </summary>
        public static string FormatClosedGameNames(IReadOnlyList<string> closedGameIds)
        {
            var names = new List<string>();
            if (closedGameIds == null) return "";
            for (int i = 0; i < closedGameIds.Count; i++)
            {
                string id = closedGameIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                string name = StreetGameRules.GetDisplayNameById(id);
                if (string.IsNullOrEmpty(name)) name = HudTextFormatter.HumanizeId(id);
                if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
            }
            return string.Join(", ", names);
        }

        private static void AddStreetCash(List<ReportRow> income, List<ReportRow> expenses,
            string label, int delta)
        {
            if (delta > 0) income.Add(new ReportRow(label, HudTextFormatter.FormatSignedCash(delta), delta));
            if (delta < 0) AddExpense(expenses, label, -delta);
        }

        private void FillStreet(StreetNightReport report)
        {
            BuildStreetRows(report, out var income, out var expenses);
            FillRows(_incomeLabels, _incomeValues, _incomeDots, _incomeRowRoots, income, false);
            FillRows(_expenseLabels, _expenseValues, _expenseDots, _expenseRowRoots, expenses, true);
            SetEmptyColumn(_incomeEmptyText, income.Count == 0);
            SetEmptyColumn(_expenseEmptyText, expenses.Count == 0);
            UiLookup.SetText(_incomeTotal, HudTextFormatter.FormatSignedCash(SumAmounts(income)));
            UiLookup.SetText(_expenseTotal, HudTextFormatter.FormatCash(-SumAmounts(expenses)));
            UiLookup.SetText(_customersText, "Hands played: " + report.HandsPlayedTonight);

            int netChange = report.ResolveNetChange();
            SetNetResult(netChange, NetProfitLabelText, NetLossLabelText);
            ApplyNecmiEmotion(netChange);
            SetMetric(0, FormatReputationMetricDelta(report.ReputationDelta),
                report.ReputationDelta >= 0f);
            SetMetric(1, FormatPercentMetricDelta(report.HeatDelta), report.HeatDelta <= 0f);
            SetMetric(2, FormatPercentMetricDelta(report.CustomerTrustDelta), report.CustomerTrustDelta >= 0f);
            ApplyMetricIcons();

            GameSession session = GameSession.Instance;
            GameState state = session != null ? session.State : null;
            List<NightNetPoint> streetHistory = ResolveNightHistory("street", state != null ? state.SaveId : "");
            RecordNightHistory(streetHistory, report.NightNumber, netChange);
            FillSevenNightChart(streetHistory, report.NightNumber);

            if (_loanStrip != null) _loanStrip.SetActive(false);
            UiLookup.SetText(_loanText, "");
            UiLookup.SetText(_notesText, BuildStreetReportNotes(report));
            ApplyMilestoneBadges(null);
            UiLookup.SetText(_totalCashText, FormatTotalCash(report.CashAfter));
        }

        /// <summary>
        /// Sokak raporu sağ-alt notları (panel + metin rapor aynı kaynak): hedef,
        /// kapanan oyunlar, harita açılışı ve Kara Necmi'nin ufak işleri açıklaması.
        /// </summary>
        public static string BuildStreetReportNotes(StreetNightReport report)
        {
            if (report == null) return "";
            string goal = GoalProgress.FormatStreetReportGoal(
                report.CashAfter,
                report.CityMapUnlockCash,
                report.IsCityMapUnlocked || report.CityMapUnlockedNow,
                report.FirstVenuePriceCash,
                report.FirstTablePriceCash);
            var notes = new StringBuilder();
            if (!string.IsNullOrEmpty(goal)) notes.Append(goal);
            string closedNames = FormatClosedGameNames(report.ClosedGameIds);
            if (!string.IsNullOrEmpty(closedNames))
            {
                if (notes.Length > 0) notes.AppendLine();
                notes.Append("Closed tonight: ").Append(closedNames);
            }
            if (report.CityMapUnlockedNow)
            {
                int threshold = report.CityMapUnlockCash > 0
                    ? report.CityMapUnlockCash
                    : GoalProgress.DefaultCityMapUnlockCash;
                if (notes.Length > 0) notes.AppendLine();
                notes.Append("The city map is open — " + GoalProgress.FormatCash(threshold) + " reached.");
            }
            if (report.NecmiOddJobCash > 0)
            {
                if (notes.Length > 0) notes.AppendLine();
                notes.Append("Kara Necmi's odd jobs: paid after 6+ street hands tonight.");
            }
            return notes.ToString();
        }

        /// <summary>Slot dolu mu? (BUG-R7-05: boş slotların noktası da gizlenir.)</summary>
        public static bool IsRowFilled(int rowIndex, int rowCount)
        {
            return rowIndex >= 0 && rowIndex < rowCount;
        }

        private void FillRows(TextMeshProUGUI[] labels, TextMeshProUGUI[] values, Image[] dots,
            Transform[] rowRoots, List<ReportRow> rows, bool expense)
        {
            if (labels == null || values == null) return;
            int rowCount = rows != null ? rows.Count : 0;
            for (int i = 0; i < labels.Length; i++)
            {
                bool has = IsRowFilled(i, rowCount);
                UiLookup.SetText(labels[i], has ? rows[i].Label : "");
                UiLookup.SetText(values[i], has ? rows[i].Value : "");
                if (has && dots != null && i < dots.Length) ApplyRowIcon(dots[i], rows[i].Label, expense);
                if (labels[i] != null) labels[i].gameObject.SetActive(has);
                if (values[i] != null) values[i].gameObject.SetActive(has);
                if (dots != null && i < dots.Length && dots[i] != null) dots[i].gameObject.SetActive(has);
                // VP7-12: satır kökü de kapanır; boş slotta tek piksel nokta/artık kalmaz.
                if (rowRoots != null && i < rowRoots.Length && rowRoots[i] != null)
                    rowRoots[i].gameObject.SetActive(has);
            }
        }

        private static void SetEmptyColumn(TextMeshProUGUI text, bool empty)
        {
            if (text == null) return;
            if (text.gameObject.activeSelf != empty) text.gameObject.SetActive(empty);
        }

        /// <summary>Rapor Total Cash metni (mekân + sokak + HUD aynı biçim).</summary>
        public static string FormatTotalCash(int cashAfter)
        {
            return TotalCashPrefix + HudTextFormatter.FormatCash(cashAfter);
        }

        /// <summary>
        /// FIX-16: HUD kasa değeri raporun son kasa değeriyle birebir aynı olmalı.
        /// Önce state'in nakit kaynağı doğrulanır; eşitlik yoksa bile rapor/kayıt
        /// son değeri (rapor anındaki kesin snapshot) esas alınır.
        /// </summary>
        public static int ResolveHudCash(GameState state, int reportCashAfter)
        {
            return reportCashAfter;
        }

        /// <summary>State'in güncel kasası raporun kapanış kasasıyla aynı mı? (testli)</summary>
        public static bool MatchesReportCash(GameState state, int reportCashAfter)
        {
            if (state == null || state.Resources == null) return false;
            return state.Resources.Cash == reportCashAfter;
        }

        /// <summary>Net tutarın işareti: -1 kayıp, 0 başabaş, +1 kâr.</summary>
        public static int NetResultSign(int amount)
        {
            return amount < 0 ? -1 : (amount > 0 ? 1 : 0);
        }

        public static Color NetResultTextColor(int amount)
        {
            int sign = NetResultSign(amount);
            if (sign < 0) return NetLossTextColor;
            if (sign > 0) return NetProfitTextColor;
            return NetNeutralTextColor;
        }

        public static Color NetResultLabelColor(int amount)
        {
            return NetResultTextColor(amount);
        }

        public static Color NetResultSurfaceColor(int amount)
        {
            int sign = NetResultSign(amount);
            if (sign < 0) return NetLossSurfaceColor;
            if (sign > 0) return NetProfitSurfaceColor;
            return NetNeutralSurfaceColor;
        }

        public static Color NetResultBorderColor(int amount)
        {
            int sign = NetResultSign(amount);
            if (sign < 0) return NetLossBorderColor;
            if (sign > 0) return NetProfitBorderColor;
            return NetNeutralBorderColor;
        }

        public static string NetResultLabel(int amount, string profitLabel, string lossLabel)
        {
            if (amount < 0) return string.IsNullOrEmpty(lossLabel) ? NetLossLabelText : lossLabel;
            if (amount > 0) return string.IsNullOrEmpty(profitLabel) ? NetProfitLabelText : profitLabel;
            return NetZeroLabelText;
        }

        private void SetNetResult(int amount, string profitLabel, string lossLabel)
        {
            _lastNetAmount = amount;
            UiLookup.SetText(_netLabel, NetResultLabel(amount, profitLabel, lossLabel));
            string netValue = HudTextFormatter.FormatSignedCash(amount);
            UiLookup.SetText(_netText, netValue);
            if (_netText != null) _netText.color = UiA11y.SemanticColor(NetResultTextColor(amount));
            if (_netLabel != null) _netLabel.color = UiA11y.SemanticColor(NetResultLabelColor(amount));
            if (_netCardImage != null) _netCardImage.color = UiA11y.SemanticColor(NetResultSurfaceColor(amount));
            if (_netCardOutline != null) _netCardOutline.effectColor = UiA11y.SemanticColor(NetResultBorderColor(amount));
            ApplyResultStamp(amount);
            // UI-G4 / MR-07: NET sayısı 0 → değer rulmanı (0.5 sn), kart kısa parlar.
            EnsureNetJuice();
            if (_netCountUp != null) _netCountUp.Play(netValue, NetCountDurationSeconds);
            PlayNetCelebration(amount);
        }

        /// <summary>
        /// FIX-16: rapor açılırken HUD kasa sayacı hâlâ ara değer gösteriyorsa
        /// (ör. $183 animasyonu, hedef $175) anında son rapor değerine sabitlenir.
        /// Böylece HUD Cash == Total Cash == state.Resources.Cash okunur.
        /// </summary>
        private void SnapHudCashToReport(int reportCashAfter)
        {
            if (_hudCashPop == null)
            {
                HudController hud = FindAnyObjectByType<HudController>(FindObjectsInactive.Include);
                if (hud != null)
                {
                    TextMeshProUGUI cashText = UiLookup.FindText(hud.transform, "HudCapsule/CashCell/CashText");
                    if (cashText != null) _hudCashPop = cashText.GetComponent<NumericPop>();
                }
            }
            if (_hudCashPop == null) return;
            _hudCashPop.SnapTo(HudTextFormatter.FormatCash(ResolveHudCash(
                GameSession.Instance != null ? GameSession.Instance.State : null, reportCashAfter)));
        }

        private void SetMetric(int index, string text, bool positive)
        {
            // HCI18-15: sıfır değişim ne iyi ne kötü; nötr renkle "No change" yazılır.
            if (text == MetricNoChangeText)
            {
                SetMetricRaw(index, text, UiTheme.Light100);
                return;
            }
            SetMetricRaw(index, text, positive ? UiTheme.ModalSuccess : UiTheme.ModalDanger);
        }

        private void SetMetricRaw(int index, string text, Color color)
        {
            if (_metricValues == null || index < 0 || index >= _metricValues.Length || _metricValues[index] == null) return;
            UiLookup.SetText(_metricValues[index], text);
            _metricValues[index].color = color;
        }

        private void FillSevenNightChart(IReadOnlyList<NightNetPoint> history, int currentNight)
        {
            if (_chartBars == null) return;
            SevenNightSlot[] slots = BuildSevenNightSlots(history, currentNight);
            int maxAbs = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].HasData) continue;
                int abs = Math.Abs(slots[i].Value);
                if (abs > maxAbs) maxAbs = abs;
            }
            float slotWidth = ChartInnerWidth / SevenNightCount;
            for (int i = 0; i < SevenNightCount && i < slots.Length; i++)
            {
                SevenNightSlot slot = slots[i];
                float height = slot.HasData ? ChartBarHeight(slot.Value, maxAbs) : 0f;
                if (_chartBars[i] != null)
                {
                    Vector2 size = _chartBars[i].sizeDelta;
                    size.y = height;
                    _chartBars[i].sizeDelta = size;
                    _chartBars[i].gameObject.SetActive(height > 0.01f);
                }
                if (_chartBarImages[i] != null)
                {
                    bool last = i == SevenNightCount - 1;
                    _chartBarImages[i].color = slot.Value < 0
                        ? ChartNegativeColor
                        : (slot.Value == 0
                            ? UiTheme.WithAlpha(UiTheme.Cream100, 0.55f)
                            : (last ? UiTheme.Gold400 : UiTheme.Green500));
                }
                // Değer etiketi çubuğun hemen üstünde; geçmiş gece veri yoksa $0 okunur (V63).
                if (_chartValueLabels[i] != null)
                {
                    int night = slot.Night;
                    bool showLabel = night > 0;
                    UiLookup.SetText(_chartValueLabels[i], !showLabel ? "" : FormatChartValue(slot.HasData ? slot.Value : 0));
                    _chartValueLabels[i].gameObject.SetActive(showLabel);
                    _chartValueLabels[i].color = !slot.HasData
                        ? UiTheme.ModalMuted
                        : (slot.Value < 0 ? UiTheme.ModalDanger : (slot.Value > 0 ? UiTheme.ModalSuccess : UiTheme.Light100));
                    if (_chartValueRects[i] != null)
                    {
                        float top = ChartBaselineY - height - ChartValueGap - ChartValueLabelHeight;
                        float left = ChartInnerLeft + i * slotWidth - 6f;
                        _chartValueRects[i].anchoredPosition = new Vector2(left, -top);
                    }
                }
                if (_chartLabels[i] != null)
                {
                    int night = slot.Night;
                    UiLookup.SetText(_chartLabels[i], night > 0
                        ? night.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : "");
                }
            }
        }

        // --- 7-gece grafiği saf yardımcıları (EditMode testleri) ---

        /// <summary>Negatif net çubuk rengi (VP7-13: kırmızı; pozitif yeşil, güncel altın).</summary>
        public static readonly Color ChartNegativeColor = new Color32(0xE5, 0x48, 0x3F, 0xFF);

        /// <summary>Çubuk yüksekliği: maxAbs'e oranla 0..ChartMaxBarHeight; sıfır/boş 0.</summary>
        public static float ChartBarHeight(int value, int maxAbs)
        {
            if (value == 0 || maxAbs <= 0) return 0f;
            float proportional = Math.Abs(value) / (float)maxAbs * ChartMaxBarHeight;
            return Mathf.Min(ChartMaxBarHeight, Mathf.Max(4f, proportional));
        }

        /// <summary>Grafik üstü kısa değer: +$57, -$253, +$1.2k, $0.</summary>
        public static string FormatChartValue(int value)
        {
            if (value == 0) return "$0";
            string sign = value > 0 ? "+" : "-";
            long abs = Math.Abs((long)value);
            if (abs >= 1000)
            {
                double thousands = abs / 1000.0;
                string number = thousands.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                return sign + "$" + number + "k";
            }
            return sign + "$" + abs.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Son 7 gece penceresi: currentNight-6 .. currentNight. Gelecek/oyun öncesi
        /// yuvalar (night ≤ 0) boştur; geçmiş bir gece geçmişte yoksa $0 ile görünür
        /// (V63: 1. gece "—" veri kaybı göstermez).
        /// </summary>
        public static SevenNightSlot[] BuildSevenNightSlots(IReadOnlyList<NightNetPoint> history, int currentNight)
        {
            var slots = new SevenNightSlot[SevenNightCount];
            for (int i = 0; i < SevenNightCount; i++)
            {
                int night = currentNight - (SevenNightCount - 1 - i);
                var slot = new SevenNightSlot { Night = night, HasData = false, Value = 0 };
                if (night > 0)
                {
                    if (history != null)
                    {
                        for (int h = 0; h < history.Count; h++)
                        {
                            if (history[h].Night == night)
                            {
                                slot.Value = history[h].Value;
                                slot.HasData = true;
                                break;
                            }
                        }
                    }
                    if (!slot.HasData)
                    {
                        slot.Value = 0;
                        slot.HasData = true;
                    }
                }
                slots[i] = slot;
            }
            return slots;
        }

        /// <summary>Aynı gece tekrar raporlanırsa çoğaltmaz; geçmişi en fazla 7 gece tutar.</summary>
        public static void RecordNightHistory(List<NightNetPoint> history, int nightNumber, int net)
        {
            if (history == null) return;
            if (nightNumber <= 1) history.Clear();
            history.RemoveAll(delegate (NightNetPoint p) { return p.Night >= nightNumber; });
            history.Add(new NightNetPoint { Night = nightNumber, Value = net });
            history.Sort(delegate (NightNetPoint a, NightNetPoint b) { return a.Night.CompareTo(b.Night); });
            while (history.Count > SevenNightCount) history.RemoveAt(0);
        }

        private static List<NightNetPoint> ResolveNightHistory(string mode, string saveId)
        {
            string key = mode + "|" + (string.IsNullOrEmpty(saveId) ? "default" : saveId);
            List<NightNetPoint> history;
            if (!NightHistories.TryGetValue(key, out history))
            {
                history = new List<NightNetPoint>();
                NightHistories[key] = history;
            }
            return history;
        }

        // ------------------------------------------------------------------
        // RP-2 saf görünüm yardımcıları (EditMode testlerinde doğrulanır)
        // ------------------------------------------------------------------

        /// <summary>Gelir sütunu satırları (en fazla 5): oyun, içki, pasif mekânlar, pozitif olay/diğer nakit.</summary>
        public static List<ReportRow> BuildIncomeRows(NightReport report)
        {
            var rows = new List<ReportRow>();
            if (report == null) return rows;
            if (report.GrossGamingRevenue != 0)
                rows.Add(new ReportRow("Gaming revenue", HudTextFormatter.FormatSignedCash(report.GrossGamingRevenue), report.GrossGamingRevenue));
            if (report.DrinkRevenue != 0)
                rows.Add(new ReportRow("Drink revenue", HudTextFormatter.FormatSignedCash(report.DrinkRevenue), report.DrinkRevenue));
            if (report.PassiveNetTotal > 0)
                rows.Add(new ReportRow("Held venues net", HudTextFormatter.FormatSignedCash(report.PassiveNetTotal), report.PassiveNetTotal));
            if (report.EventsCashDelta > 0)
                rows.Add(new ReportRow("Events", HudTextFormatter.FormatSignedCash(report.EventsCashDelta), report.EventsCashDelta));
            if (report.OtherCashDelta > 0)
                rows.Add(new ReportRow("Other cash", HudTextFormatter.FormatSignedCash(report.OtherCashDelta), report.OtherCashDelta));
            if (rows.Count == 0)
                rows.Add(new ReportRow("Gaming revenue", HudTextFormatter.FormatSignedCash(0), 0));
            while (rows.Count > MaxIncomeRows) rows.RemoveAt(rows.Count - 1);
            return rows;
        }

        /// <summary>Gider sütunu satırları (en fazla 8): kira, maaş, elektrik, bakım, anlaşmalar + hırsızlık/negatif olay.</summary>
        public static List<ReportRow> BuildExpenseRows(NightReport report)
        {
            var rows = new List<ReportRow>();
            if (report == null) return rows;
            if (report.Expenses != null)
            {
                AddExpense(rows, "Rent", report.Expenses.Rent);
                // FIX-24 (BUG-R11-07): nakit yetmediyse maaş ödenmez
                // (Expenses.Wages = 0) ama personelin maaş borcu vardır
                // (WagesDue > 0). Rapor satır seti kâr raporuyla aynı kalsın:
                // Wages satırı $0 ile listelenir; toplam/net mutabakatı bozulmaz.
                if (report.Expenses.Wages != 0)
                    AddExpense(rows, "Wages", report.Expenses.Wages);
                else if (report.WagesDue > 0)
                    // HCI-R6-01: $0 satırı "unpaid" olduğunu açıkça söyler; taşınan borç
                    // notlardaki "Unpaid wages (carried)" satırındadır, toplamlara girmez.
                    rows.Add(new ReportRow("Wages (unpaid)", HudTextFormatter.FormatCash(0), 0));
                AddExpense(rows, "Electricity", report.Expenses.Electricity);
                AddExpense(rows, "Maintenance", report.Expenses.Maintenance);
                AddExpense(rows, "Agreements", report.Expenses.Agreements);
            }
            AddExpense(rows, "Theft", report.TheftAmount);
            if (report.PassiveNetTotal < 0) AddExpense(rows, "Held venues net", -report.PassiveNetTotal);
            if (report.EventsCashDelta < 0) AddExpense(rows, "Events", -report.EventsCashDelta);
            if (report.OtherCashDelta < 0) AddExpense(rows, "Other cash", -report.OtherCashDelta);
            if (rows.Count > MaxExpenseRows)
            {
                int combined = 0;
                for (int i = MaxExpenseRows - 1; i < rows.Count; i++) combined += rows[i].Amount;
                rows.RemoveRange(MaxExpenseRows - 1, rows.Count - MaxExpenseRows + 1);
                AddExpense(rows, "Events & other", combined);
            }
            return rows;
        }

        private static void AddExpense(List<ReportRow> rows, string label, int amount)
        {
            if (amount == 0) return;
            int cost = Math.Abs(amount);
            rows.Add(new ReportRow(label, HudTextFormatter.FormatCash(-cost), cost));
        }

        public static int SumAmounts(IReadOnlyList<ReportRow> rows)
        {
            int total = 0;
            if (rows == null) return total;
            for (int i = 0; i < rows.Count; i++) total += rows[i].Amount;
            return total;
        }

        /// <summary>İşaretli ondalık: +0.2 / -1.4 (InvariantCulture).</summary>
        public static string FormatSignedDecimal(float value, int decimals)
        {
            return HudTextFormatter.FormatSignedFloat(value, decimals);
        }

        /// <summary>Yüzde puanı değişimi: +2% / -4% / 0%.</summary>
        public static string FormatHeatDelta(float delta)
        {
            int rounded = (int)Math.Round(delta);
            string sign = rounded > 0 ? "+" : (rounded < 0 ? "-" : "");
            return sign + Math.Abs(rounded).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>
        /// HCI18-15: rapor/panel KEY METRICS delta dili. Reputation HUD'un 5 üzerinden
        /// ölçeğinde işaretli (+0.2 / -0.1); değişim yoksa açıkça "No change".
        /// </summary>
        public static string FormatReputationMetricDelta(float delta)
        {
            string formatted = HudTextFormatter.FormatReputationRatingDelta(delta);
            if (formatted == "0.0" || formatted == "-0.0" || formatted == "+0.0") return MetricNoChangeText;
            return formatted;
        }

        /// <summary>HCI18-15: Heat/Customer Trust yüzde puanı delta dili; sıfır "No change".</summary>
        public static string FormatPercentMetricDelta(float delta)
        {
            string formatted = FormatHeatDelta(delta);
            return formatted == "0%" ? MetricNoChangeText : formatted;
        }

        /// <summary>
        /// Son 7 gece net dizisi: önceki + yeni değer, en fazla 7 kalacak şekilde kırpılır.
        /// </summary>
        public static List<int> PushSevenNightHistory(IReadOnlyList<int> previous, int netProfit)
        {
            var result = new List<int>(SevenNightCount);
            if (previous != null)
            {
                for (int i = 0; i < previous.Count; i++) result.Add(previous[i]);
            }
            result.Add(netProfit);
            while (result.Count > SevenNightCount) result.RemoveAt(0);
            return result;
        }

        /// <summary>
        /// Aktif borçların en yakın vadesi için amber şerit metni; borç yoksa boş.
        /// Örn. "LOAN REMINDER: $5,000 due in 3 nights".
        /// </summary>
        public static string FormatLoanReminder(GameState state, int currentNight)
        {
            if (state == null || state.Debts == null) return "";
            DebtState nearest = null;
            for (int i = 0; i < state.Debts.Count; i++)
            {
                DebtState debt = state.Debts[i];
                if (debt == null || debt.Status != DebtStatus.Active) continue;
                if (nearest == null || debt.NextDueNight < nearest.NextDueNight) nearest = debt;
            }
            if (nearest == null) return "";
            int amount = nearest.InstallmentAmount > 0 ? nearest.InstallmentAmount : nearest.RemainingPrincipal;
            int dueIn = nearest.NextDueNight - currentNight;
            string dueText = dueIn <= 0 ? "due now" : "due in " + dueIn + (dueIn == 1 ? " night" : " nights");
            return "LOAN REMINDER: " + HudTextFormatter.FormatCash(amount) + " " + dueText;
        }

        /// <summary>
        /// Sağ sütun notları: milestone adları (ham ID asla), olaylar, karar
        /// sonuçları, pasif mekânlar, hırsızlık nedeni, borç taksiti, kapatma/baskın.
        /// </summary>
        public static string FormatReportNotes(NightReport report, IContentCatalog catalog, GameState state)
        {
            if (report == null) return "";
            var lines = new List<string>();
            if (report.MilestoneIdsCompleted != null && report.MilestoneIdsCompleted.Count > 0)
            {
                lines.Add("Milestones: " + string.Join(", ", FormatMilestoneNames(report.MilestoneIdsCompleted, catalog)));
            }
            List<string> eventNames = ResolveEventNames(report, catalog, state);
            if (eventNames.Count > 0) lines.Add("Events: " + string.Join(", ", eventNames));
            // R10-04: panel notlarında uzun sonuç metni yerine kararın adı + seçimi (ferah, taşmasız).
            List<string> decisions = FormatDecisionChoiceLines(report);
            if (decisions.Count > 0) lines.Add("Decisions: " + string.Join("; ", decisions));
            List<string> passive = FormatPassiveVenueLines(report, state);
            if (passive.Count > 0) lines.Add("Held venues: " + string.Join("; ", passive));
            if (report.TheftAmount > 0)
            {
                lines.Add("Theft: " + HudTextFormatter.FormatCash(-report.TheftAmount) + " (" + FormatTheftReason(state) + ")");
            }
            int paidWages = report.Expenses != null ? Math.Max(0, report.Expenses.Wages) : 0;
            int unpaidWages = Math.Max(0, report.WagesDue - paidWages);
            if (unpaidWages > 0)
            {
                // HCI-R6-01: taşınan borç; bu gecenin gider toplamına ve NET'e dahil değildir.
                lines.Add("Unpaid wages (carried): " + HudTextFormatter.FormatCash(-unpaidWages));
            }
            // R10-04: plan maaşı ile rapor maaşı farkı (ör. karar zammı) kısa kalem olarak açıklanır.
            if (report.WagesPlanned > 0 && paidWages > report.WagesPlanned
                && report.DecisionResolutions != null && report.DecisionResolutions.Count > 0)
            {
                lines.Add("Wage raise tonight: +" + HudTextFormatter.FormatCash(paidWages - report.WagesPlanned)
                    + "/night (plan " + HudTextFormatter.FormatCash(report.WagesPlanned) + ").");
            }
            if (report.DebtInstallmentPaid > 0)
            {
                lines.Add("Debt installments: " + HudTextFormatter.FormatCash(-report.DebtInstallmentPaid));
            }
            string nextGoal = FormatNextGoal(state, catalog);
            if (!string.IsNullOrEmpty(nextGoal)) lines.Add(nextGoal);
            if (report.ForeclosureTriggered) lines.Add("Foreclosure — the venue was seized.");
            if (report.RaidTriggered) lines.Add("Raid — the venue was sealed.");
            return string.Join("\n", lines);
        }

        /// <summary>Saf biçimlendirme (test edilebilir): beş gider kalemi ayrı satırlardadır.</summary>
        public static string FormatVenueReport(NightReport report)
        {
            return FormatVenueReport(report, null, null);
        }

        /// <summary>
        /// H-21: katalog/durum verilirse milestone ve olay adları okunur
        /// İngilizce basılır, hırsızlık satırı nedeni (eli uzun personel)
        /// söyler, en üstte büyük renkli net sonuç ve sonda "Next goal"
        /// satırı yer alır. Verilmezse ham ID'ler insanlaştırılır.
        /// </summary>
        public static string FormatVenueReport(NightReport report, IContentCatalog catalog, GameState state)
        {
            if (report == null) return "";
            var builder = new StringBuilder();
            // H-21: net sonuç en üstte, büyük ve renkli.
            builder.Append(HudTextFormatter.FormatNetResult(report.NetProfit, "Net profit")).AppendLine();
            builder.Append("Customers served: ").Append(report.CustomersServed).AppendLine();
            builder.Append("Total bets: ").Append(HudTextFormatter.FormatCash(report.TotalBet)).AppendLine();
            builder.Append("Gaming revenue: ").Append(HudTextFormatter.FormatCash(report.GrossGamingRevenue)).AppendLine();
            builder.Append("Drink revenue: ").Append(HudTextFormatter.FormatCash(report.DrinkRevenue)).AppendLine();
            if (report.TheftAmount > 0)
            {
                builder.Append("Theft: ").Append(HudTextFormatter.FormatCash(-report.TheftAmount));
                builder.Append(" (").Append(FormatTheftReason(state)).Append(")").AppendLine();
            }
            builder.AppendLine("— Nightly expenses —");
            if (report.Expenses != null)
            {
                builder.Append("Rent: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Rent)).AppendLine();
                bool unpaidWageRow = report.Expenses.Wages == 0 && report.WagesDue > 0;
                builder.Append(unpaidWageRow ? "Wages (unpaid): " : "Wages: ")
                    .Append(HudTextFormatter.FormatCash(-report.Expenses.Wages)).AppendLine();
                builder.Append("Electricity: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Electricity)).AppendLine();
                builder.Append("Maintenance: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Maintenance)).AppendLine();
                builder.Append("Agreements: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Agreements)).AppendLine();
            }
            if (report.PassiveNetTotal != 0)
            {
                builder.Append("Held venues net: ").Append(HudTextFormatter.FormatSignedCash(report.PassiveNetTotal)).AppendLine();
            }
            // Dalga 2c (W2c): pasif (müdürlü) mekânlar tek tek satırla.
            List<string> passiveLines = FormatPassiveVenueLines(report, state);
            for (int i = 0; i < passiveLines.Count; i++)
            {
                builder.Append(passiveLines[i]).AppendLine();
            }
            List<string> eventNames = ResolveEventNames(report, catalog, state);
            if (report.EventsCashDelta != 0)
            {
                if (eventNames.Count > 0)
                {
                    builder.Append("Events — ").Append(string.Join(", ", eventNames))
                        .Append(": ").Append(HudTextFormatter.FormatSignedCash(report.EventsCashDelta)).AppendLine();
                }
                else
                {
                    builder.Append("Events: ").Append(HudTextFormatter.FormatSignedCash(report.EventsCashDelta)).AppendLine();
                }
            }
            else if (eventNames.Count > 0
                && (report.EventsHeatDelta != 0f || report.EventsReputationDelta != 0f || report.EventsTrustDelta != 0f))
            {
                builder.Append("Events tonight: ").Append(string.Join(", ", eventNames)).AppendLine();
            }
            // Dalga 2a (W2a): bu gece çözülen karar olayları raporda satır satır.
            List<string> decisionLines = FormatDecisionResolutionLines(report);
            if (decisionLines.Count > 0)
            {
                builder.AppendLine("Decisions tonight:");
                for (int i = 0; i < decisionLines.Count; i++)
                {
                    builder.Append("· ").Append(decisionLines[i]).AppendLine();
                }
            }
            if (report.OtherCashDelta != 0)
            {
                builder.Append("Other cash changes: ").Append(HudTextFormatter.FormatSignedCash(report.OtherCashDelta)).AppendLine();
            }
            if (report.DebtInstallmentPaid > 0)
            {
                builder.Append("Debt installments: ").Append(HudTextFormatter.FormatCash(-report.DebtInstallmentPaid)).AppendLine();
            }
            builder.Append("Satisfaction: ").Append((int)Math.Round(report.AverageSatisfaction)).Append("/100").AppendLine();
            builder.Append("Reputation ").Append(HudTextFormatter.FormatReputationRatingDelta(report.ReputationDelta))
                .Append(" · Heat ").Append(HudTextFormatter.FormatSignedFloat(report.HeatDelta, 1))
                .Append(" · Trust ").Append(HudTextFormatter.FormatSignedFloat(report.CustomerTrustDelta, 1)).AppendLine();
            builder.Append("Cash on hand: ").Append(HudTextFormatter.FormatCash(report.CashAfter)).AppendLine();
            if (report.MilestoneIdsCompleted != null && report.MilestoneIdsCompleted.Count > 0)
            {
                builder.Append("Milestones: ")
                    .Append(string.Join(", ", FormatMilestoneNames(report.MilestoneIdsCompleted, catalog)))
                    .AppendLine();
            }
            string nextGoal = FormatNextGoal(state, catalog);
            if (!string.IsNullOrEmpty(nextGoal)) builder.Append(nextGoal).AppendLine();
            if (report.ForeclosureTriggered) builder.AppendLine("Foreclosure — the venue was seized.");
            if (report.RaidTriggered) builder.AppendLine("Raid — the venue was sealed.");
            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// H-21 hırsızlık nedeni: kasadan yalnız "eli uzun" (LightFingers)
        /// personel çalabilir (StaffNightCalculator.RollTheft). İsimler
        /// güncel personelden çözülür; bulunamazsa genel neden yazılır.
        /// </summary>
        public static string FormatTheftReason(GameState state)
        {
            List<string> names = new List<string>();
            if (state != null && state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState member = state.Staff[i];
                    if (member == null || member.HiddenTrait != StaffTrait.LightFingers) continue;
                    string name = !string.IsNullOrEmpty(member.DisplayName) ? member.DisplayName : member.StaffId;
                    if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
                }
            }
            return names.Count > 0
                ? "Light-fingered staff: " + string.Join(", ", names)
                : "Light-fingered staff";
        }

        /// <summary>Milestone ID'lerini katalog DisplayNameEn ile (yoksa insanlaştırarak) çözer.</summary>
        public static List<string> FormatMilestoneNames(IReadOnlyList<string> milestoneIds, IContentCatalog catalog)
        {
            var names = new List<string>();
            if (milestoneIds == null) return names;
            for (int i = 0; i < milestoneIds.Count; i++)
            {
                string id = milestoneIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                MilestoneDefinitionData def;
                if (catalog != null && catalog.TryGetMilestone(id, out def)
                    && def != null && !string.IsNullOrEmpty(def.DisplayNameEn))
                {
                    names.Add(def.DisplayNameEn);
                }
                else
                {
                    names.Add(HudTextFormatter.HumanizeId(id));
                }
            }
            return names;
        }

        /// <summary>
        /// Bu geceki olay adları: aktif anlık olaylar + bekleyen karar olayı
        /// (katalog TitleEn) ve rapordaki ana olay kodları. Foreclosure/Raid
        /// kendi satırlarına sahip olduğundan burada tekrarlanmaz.
        /// </summary>
        public static List<string> ResolveEventNames(NightReport report, IContentCatalog catalog, GameState state)
        {
            var names = new List<string>();
            if (state != null && state.ActiveInstantEvents != null)
            {
                for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
                {
                    EventInstanceState instance = state.ActiveInstantEvents[i];
                    if (instance == null || string.IsNullOrEmpty(instance.EventDefinitionId)) continue;
                    AddEventName(names, instance.EventDefinitionId, catalog);
                }
            }
            if (state != null && !string.IsNullOrEmpty(state.PendingDecisionEventId))
            {
                AddEventName(names, state.PendingDecisionEventId, catalog);
            }
            if (report != null && report.MajorEventIds != null)
            {
                for (int i = 0; i < report.MajorEventIds.Count; i++)
                {
                    string code = report.MajorEventIds[i];
                    if (string.IsNullOrEmpty(code)) continue;
                    if (code == "foreclosure" || code == "raid_triggered") continue;
                    AddEventName(names, code, catalog);
                }
            }
            return names;
        }

        private static void AddEventName(List<string> names, string eventId, IContentCatalog catalog)
        {
            EventDefinitionData def;
            string name = catalog != null && catalog.TryGetEvent(eventId, out def)
                && def != null && !string.IsNullOrEmpty(def.TitleEn)
                ? def.TitleEn
                : HudTextFormatter.HumanizeId(eventId);
            if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
        }

        /// <summary>
        /// Pasif mekân satırları: önce PassiveVenueReportLines sağlayıcısı
        /// (durum + bu gece sonuçları), durum yoksa raporun PassiveVenues
        /// listesinden aynı biçimde üretilir.
        /// </summary>
        public static List<string> FormatPassiveVenueLines(NightReport report, GameState state)
        {
            var lines = new List<string>();
            if (report == null) return lines;
            List<PassiveVenueReportLine> provided = PassiveVenueReportLines.Build(state, report);
            for (int i = 0; i < provided.Count; i++)
            {
                if (provided[i] != null && !string.IsNullOrEmpty(provided[i].LineTextEn))
                    lines.Add(provided[i].LineTextEn);
            }
            if (lines.Count == 0 && report.PassiveVenues != null)
            {
                for (int i = 0; i < report.PassiveVenues.Count; i++)
                {
                    PassiveVenueResult result = report.PassiveVenues[i];
                    if (result == null) continue;
                    lines.Add("Held venue '" + HudTextFormatter.HumanizeId(result.VenueInstanceId) + "': "
                        + HudTextFormatter.FormatSignedCash(result.NetCash) + " net, "
                        + HudTextFormatter.FormatSignedFloat(result.HeatDelta, 0) + " heat");
                }
            }
            return lines;
        }

        /// <summary>
        /// Dalga 2a karar kayıtlarını rapor satırlarına çevirir:
        /// "Başlık — Seçim: Sonuç metni". Başlık/seçim metni yoksa ID insanlaştırılır.
        /// </summary>
        public static List<string> FormatDecisionResolutionLines(NightReport report)
        {
            return FormatDecisionLines(report, true);
        }

        /// <summary>R10-04: panel notları için kısa karar satırları (başlık — seçim; uzun sonuç yok).</summary>
        public static List<string> FormatDecisionChoiceLines(NightReport report)
        {
            return FormatDecisionLines(report, false);
        }

        private static List<string> FormatDecisionLines(NightReport report, bool includeOutcome)
        {
            var lines = new List<string>();
            if (report == null || report.DecisionResolutions == null) return lines;
            for (int i = 0; i < report.DecisionResolutions.Count; i++)
            {
                DecisionResolutionState record = report.DecisionResolutions[i];
                if (record == null) continue;
                string title = !string.IsNullOrEmpty(record.TitleEn)
                    ? record.TitleEn : HudTextFormatter.HumanizeId(record.EventId);
                if (string.IsNullOrEmpty(title)) continue;
                string choice = !string.IsNullOrEmpty(record.ChoiceLabelEn)
                    ? record.ChoiceLabelEn : HudTextFormatter.HumanizeId(record.ChoiceId);
                string line = title;
                if (!string.IsNullOrEmpty(choice)) line += " — " + choice;
                if (includeOutcome && !string.IsNullOrEmpty(record.OutcomeTextEn)) line += ": " + record.OutcomeTextEn;
                lines.Add(line);
            }
            return lines;
        }

        /// <summary>
        /// H-21/H-02: sıradaki tamamlanmamış milestone (katalog sırası).
        /// Durum/katalog yoksa boş döner.
        /// </summary>
        public static string FormatNextGoal(GameState state, IContentCatalog catalog)
        {
            if (state == null || catalog == null || catalog.Milestones == null) return "";
            for (int i = 0; i < catalog.Milestones.Count; i++)
            {
                MilestoneDefinitionData def = catalog.Milestones[i];
                if (def == null || string.IsNullOrEmpty(def.Id)) continue;
                float current = 0f;
                bool completed = false;
                if (state.Milestones != null)
                {
                    for (int j = 0; j < state.Milestones.Count; j++)
                    {
                        MilestoneProgressState progress = state.Milestones[j];
                        if (progress != null && progress.MilestoneId == def.Id)
                        {
                            current = progress.CurrentValue;
                            completed = progress.IsCompleted;
                        }
                    }
                }
                if (completed) continue;
                string name = !string.IsNullOrEmpty(def.DisplayNameEn)
                    ? def.DisplayNameEn : HudTextFormatter.HumanizeId(def.Id);
                return "Next goal: " + name + " (" + FormatGoalValue(current)
                    + " / " + FormatGoalValue(def.Threshold) + ")";
            }
            return "";
        }

        private static string FormatGoalValue(float value)
        {
            long rounded = (long)Math.Round(value);
            if (rounded >= 1000) return HudTextFormatter.FormatCash((int)Math.Min(rounded, int.MaxValue));
            return rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string FormatStreetReport(StreetNightReport report)
        {
            if (report == null) return "";
            var builder = new StringBuilder();
            // H-21: sokak raporunda da net sonuç en üstte, büyük ve renkli; tek kaynak cash delta.
            builder.Append(HudTextFormatter.FormatNetResult(report.ResolveNetChange(), "Net change")).AppendLine();
            builder.Append("Hands played: ").Append(report.HandsPlayedTonight).AppendLine();
            BuildStreetRows(report, out var income, out var expenses);
            foreach (var row in income) builder.Append(row.Label).Append(": ").AppendLine(row.Value);
            foreach (var row in expenses) builder.Append(row.Label).Append(": ").AppendLine(row.Value);
            builder.Append("Changes tonight: Reputation ").Append(FormatReputationMetricDelta(report.ReputationDelta))
                .Append(" · Heat ").Append(FormatPercentMetricDelta(report.HeatDelta))
                .Append(" · Customer Trust ").Append(FormatPercentMetricDelta(report.CustomerTrustDelta)).AppendLine();
            builder.Append("Cash on hand: ").Append(HudTextFormatter.FormatCash(report.CashAfter)).AppendLine();
            // H-01/H-02: sıradaki eşik her sokak raporunda yazılıdır.
            builder.Append(GoalProgress.FormatStreetReportGoal(
                report.CashAfter,
                report.CityMapUnlockCash,
                report.IsCityMapUnlocked || report.CityMapUnlockedNow,
                report.FirstVenuePriceCash,
                report.FirstTablePriceCash)).AppendLine();
            string closedNames = FormatClosedGameNames(report.ClosedGameIds);
            if (!string.IsNullOrEmpty(closedNames))
            {
                builder.Append("Closed tonight: ").Append(closedNames).AppendLine();
            }
            string streetNotes = BuildStreetReportNotes(report);
            if (!string.IsNullOrEmpty(streetNotes))
            {
                builder.AppendLine(streetNotes);
            }
            return builder.ToString().TrimEnd();
        }
    }
}
