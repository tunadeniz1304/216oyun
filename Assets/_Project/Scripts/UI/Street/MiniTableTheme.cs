using System;
using HouseEdge.Core.Contracts;
using HouseEdge.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// GAMEART-1: sokak mini masaları (Üç kâğıt / Barbut / Hi-Lo) ortak görsel dili.
    /// Ahşap masa + koyu yeşil çuha iç panel + altın çerçeve + kadife modal zemin,
    /// gerçek kumar fişleri ve kupalar. Yerleşim/palet/politika kuralları saf
    /// statik üyelerdir (EditMode/net8 testleri doğrudan çağırır); çizim tarafı
    /// StreetMiniTableView tarafından kurulur.
    /// </summary>
    public static class MiniTableTheme
    {
        // ------------------------------------------------------------ palet
        public static readonly Color PanelNavy = new Color32(0x14, 0x1A, 0x2C, 0xFF);
        public static readonly Color GoldBright = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
        public static readonly Color GoldPale = new Color32(0xF2, 0xDD, 0xA8, 0xFF);
        public static readonly Color VelvetBurgundy = new Color32(0x5E, 0x1A, 0x24, 0xFF);
        public static readonly Color FeltDeep = new Color32(0x1D, 0x4A, 0x36, 0xFF);
        public static readonly Color InfoCardInk = UiTheme.Ink900;
        // A11Y18-04: krem kart etiketleri koyu kahve #4A3F32 (≥7.8:1) ve
        // "Pays 3.15×" değeri koyu yeşil #175E3A (≥5.4:1, eski Green700 sınırdaydı).
        public static readonly Color InfoCardLabelInk = UiTheme.Hex("4A3F32");
        public static readonly Color InfoCardPositiveInk = UiTheme.Hex("175E3A");
        public static readonly Color InfoCardValueGold = new Color32(0x7A, 0x4E, 0x0C, 0xFF);
        public static readonly Color SubtitleCream = new Color32(0xF2, 0xDD, 0xA8, 0xFF);
        public static readonly Color WineBand = new Color32(0x4A, 0x16, 0x1E, 0xFF);
        public static readonly Color WarmGlow = new Color32(0xFF, 0xD9, 0x8A, 0xFF);

        // ------------------------------------------------------------ kupa (Üç kâğıt)
        public const float CupWidth = 170f;
        public const float CupHeight = 190f;
        public const float CupSpacing = 252f;
        public const float CupRevealLift = 24f;
        public const float CupRevealTilt = 7f;
        public const float CupHoverLift = 2f;
        public const float CupRevealSpeed = 15f;
        public const float CupShakeDuration = 0.36f;
        public const float CupShakeAmplitude = 8f;
        public const int CupCount = 3;
        public static readonly float[] CupCenterX = { -CupSpacing, 0f, CupSpacing };
        // Kupa merkezi görsel kök merkezinin 4 px altındadır (kupa 59..249;
        // 24 px kalkınca üst kenar 35 > ipucu alt 33 — ipucu metnine binmez).
        public const float CupVisualCenterY = 154f;
        public const float CupCenterOffsetY = -4f;

        // Kupa kaldırıldığında altında görünen inci (VisualRoot merkezli anchored).
        public const float PearlSize = 40f;
        public const float PearlGlowSize = 96f;
        public const float PearlOffsetY = -74f;

        /// <summary>Kupa sprite kutusu (VisualRoot-yerel, sol-üst orijinli; 1120×300).</summary>
        public static UiLayoutRect CupVisualRect(int index)
        {
            int i = Mathf.Clamp(index, 0, CupCount - 1);
            return new UiLayoutRect(560f + CupCenterX[i] - CupWidth * 0.5f, CupVisualCenterY - CupHeight * 0.5f,
                CupWidth, CupHeight);
        }

        /// <summary>Kupa altındaki inci kutusu (VisualRoot-yerel, sol-üst orijinli).</summary>
        public static UiLayoutRect PearlVisualRect(int index)
        {
            int i = Mathf.Clamp(index, 0, CupCount - 1);
            return new UiLayoutRect(560f + CupCenterX[i] - PearlSize * 0.5f, 150f - PearlOffsetY - PearlSize * 0.5f,
                PearlSize, PearlSize);
        }

        public static float CupRevealTiltFor(int index)
        {
            // Sol kupa sola, sağ kupa sağa hafifçe yatar; ortadaki hafif sağa.
            if (index <= 0) return CupRevealTilt;
            if (index >= CupCount - 1) return -CupRevealTilt;
            return -CupRevealTilt * 0.75f;
        }

        // ------------------------------------------------------------ bahis fişleri
        public static readonly int[] BetChipValues = { 10, 25, 50, 100, 500 };
        public static readonly string[] BetChipLabels = { "$10", "$25", "$50", "$100", "$500" };
        public const int BetChipCount = 5;
        public const float BetChipSize = 56f;
        public const float BetChipRingSize = 66f;
        public const float BetChipGlowSize = 88f;
        public const float BetChipLift = 4f;
        public const float BetChipLabelFontSize = 16f;
        public const float BetChipLabelFontSizeMin = 16f;

        // Fişlerin düğme görüntüsü şeffaf (görsel çocuk Face/Label'da); Button
        // ColorTint yalnız onu boyadığından devre dışı fiş hiç sönmüyordu. Bahis
        // sınırını aşan ya da el sürerken basılamayan fiş ve −/+ düğmesi bu alfayla
        // çizilir.
        public const float BetControlDisabledAlpha = 0.4f;

        /// <summary>Fiş bahse eklenebilir mi: düzenlenebilir ve bahis + fiş ≤ üst sınır.</summary>
        public static bool IsBetChipAvailable(int bet, int amount, int maxBet, bool editable)
        {
            return editable && amount > 0 && bet + amount <= maxBet;
        }

        /// <summary>Fiş düğmesi kutusu (panel-yerel): 5 fiş 80×56, aralar 8 px.</summary>
        public static UiLayoutRect BetChipButtonRect(int index)
        {
            int i = Mathf.Clamp(index, 0, StreetMiniTableLayout.ChipCount - 1);
            return StreetMiniTableLayout.ChipRect(i);
        }

        /// <summary>Fişin yuvarlak yüzü (düğme içinde ortalanmış 56×56).</summary>
        public static UiLayoutRect BetChipVisualRect(int index)
        {
            UiLayoutRect button = BetChipButtonRect(index);
            return new UiLayoutRect(
                button.X + (button.Width - BetChipSize) * 0.5f,
                button.Y + (button.Height - BetChipSize) * 0.5f,
                BetChipSize, BetChipSize);
        }

        public static int SelectedBetChipIndex(int bet)
        {
            int best = 0;
            for (int i = 0; i < BetChipValues.Length; i++)
            {
                if (BetChipValues[i] == bet) return i;
                if (BetChipValues[i] <= bet) best = i;
            }
            return best;
        }

        public static Color BetChipColor(int index)
        {
            switch (index)
            {
                case 1: return new Color32(0xB9, 0x33, 0x2A, 0xFF);
                case 2: return new Color32(0x1F, 0x6B, 0x45, 0xFF);
                case 3: return new Color32(0x24, 0x26, 0x2F, 0xFF);
                case 4: return new Color32(0xD9, 0xA1, 0x3A, 0xFF);
                default: return new Color32(0x2F, 0x6F, 0xB5, 0xFF);
            }
        }

        public static Color BetChipTextColor(int index)
        {
            return index == 4 ? UiTheme.Ink900 : UiTheme.Cream100;
        }

        // ------------------------------------------------------------ bölge çerçeveleri (panel-yerel, sol-üst)
        public static readonly UiLayoutRect HeaderRibbon = new UiLayoutRect(320f, 34f, 540f, 40f);
        public static readonly UiLayoutRect TableWood = new UiLayoutRect(18f, 116f, 1144f, 316f);
        public static readonly UiLayoutRect FeltPanel = new UiLayoutRect(26f, 124f, 1128f, 304f);
        public static readonly UiLayoutRect Spotlight = new UiLayoutRect(230f, 130f, 720f, 264f);
        public static readonly UiLayoutRect BetRailBand = new UiLayoutRect(18f, 480f, 1144f, 128f);
        public static readonly UiLayoutRect MaxBetChip = new UiLayoutRect(30f, 554f, 420f, 30f);

        // Üç kâğıt bilgi kartları (ShellInfoStrip içinde 4 sütun: 3 krem kart + 1 ipucu).
        public const float InfoCardWidth = 264f;
        public const float InfoCardHeight = 80f;
        public const float InfoCardTop = 8f;
        public const float InfoCardGap = 16f;
        public const float InfoCardIconSize = 32f;
        public const float InfoIconSize = 32f;
        public const float InfoCardValueFontSize = 18f;
        public const float InfoCardLabelFontSize = 18f;
        public const float InfoCardTextLeft = 50f;

        /// <summary>Bilgi kartı dikdörtgeni (panel-yerel, ShellInfoStrip içinde): [0..2] krem kart, [3] ipucu alanı.</summary>
        public static UiLayoutRect InfoCardRect(int index)
        {
            int i = Mathf.Clamp(index, 0, StreetMiniTableLayout.ShellInfoColumnCount - 1);
            float cellX = StreetMiniTableLayout.ShellInfoStrip.X + i * StreetMiniTableLayout.ShellInfoCellWidth;
            return new UiLayoutRect(cellX + 2f, StreetMiniTableLayout.ShellInfoStrip.Y + InfoCardTop,
                InfoCardWidth, InfoCardHeight);
        }

        // Barbut: ahşap zar tepsisi + 64 px zarlar (merkezler ±44) + altın toplam.
        public const float DieSize = 64f;
        public const float DieSpacing = 44f;
        public const float DieCenterY = 34f;
        public const float DiceResultFontSize = 38f;
        public static readonly UiLayoutRect DiceTrayRect = new UiLayoutRect(340f, 32f, 440f, 150f);
        public static readonly UiLayoutRect Dice1Rect = new UiLayoutRect(560f - DieSpacing - DieSize * 0.5f,
            150f - DieCenterY - DieSize * 0.5f, DieSize, DieSize);
        public static readonly UiLayoutRect Dice2Rect = new UiLayoutRect(560f + DieSpacing - DieSize * 0.5f,
            150f - DieCenterY - DieSize * 0.5f, DieSize, DieSize);

        // ------------------------------------------------------------ kupalar / başlık metinleri
        public static string HeadingFor(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.ShellGame: return "SHELL GAME";
                case GameKind.HiLo: return "HI-LO";
                case GameKind.StreetCraps: return "BARBUT";
                case GameKind.HighCard: return "HIGH CARD";
                default: return "STREET GAME";
            }
        }

        public static string SubtitleFor(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.ShellGame: return "3 CUPS · ONE PEARL";
                case GameKind.HiLo: return "HIGHER OR LOWER · BEAT THE HOUSE";
                case GameKind.StreetCraps: return "UNDER OR OVER 7 · ROLL THE DICE";
                case GameKind.HighCard: return "ONE CARD · HIGHER WINS";
                default: return "";
            }
        }

        // ------------------------------------------------------------ kupa yedek politikası
        public const long CupPrimaryMinBytes = 64L * 1024L;
        // P6 teslimindeki boya kovası görünümlü geçici itm_shell_cup_a.png (115.997 bayt).
        // P8 gerçek kupa teslimi aynı adla gelir (>64 KB, farklı boyut); o an otomatik tercih edilir.
        public const long LegacyPaintCanCupBytes = 115997L;

        /// <summary>
        /// P8 kupa teslimi gelene kadar kendi üretimimiz ui_tbl_shell_cup_a kullanılır;
        /// gerçek kupa (64 KB üstü ve eski boya kovası olmayan dosya) gelince birincil döner.
        /// </summary>
        public static bool PreferPrimaryCupSprite(bool primaryExists, long primaryBytes)
        {
            if (!primaryExists) return false;
            if (primaryBytes < CupPrimaryMinBytes) return false;
            if (primaryBytes == LegacyPaintCanCupBytes) return false;
            return true;
        }

        // ------------------------------------------------------------ sonuç ayrıştırma
        /// <summary>"... net +$48" / "... net -$25" / "... net $0" metninden net tutarı çıkarır.</summary>
        public static bool TryParseNetAmount(string resultText, out int net)
        {
            net = 0;
            if (string.IsNullOrEmpty(resultText)) return false;
            string text = resultText;
            int idx = text.IndexOf("net ", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return false;
            int i = idx + 4;
            while (i < text.Length && text[i] == ' ') i++;
            if (i >= text.Length) return false;
            int sign = 1;
            if (text[i] == '+') { sign = 1; i++; }
            else if (text[i] == '-') { sign = -1; i++; }
            else if (text[i] == '\u2212') { sign = -1; i++; }
            if (i < text.Length && text[i] == '$') i++;
            int start = i;
            int value = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c >= '0' && c <= '9')
                {
                    value = value * 10 + (c - '0');
                    i++;
                }
                else if (c == ',' || c == '.')
                {
                    i++;
                }
                else break;
            }
            if (i == start) return false;
            net = sign * value;
            return true;
        }

        public static bool IsWinningResult(bool favourable, int net)
        {
            return favourable && net > 0;
        }

        public static bool IsLosingResult(int net)
        {
            return net < 0;
        }

        /// <summary>
        /// "+$22" yüzen etiketinin başladığı nokta (panel, sol-üst orijin). Varsayılan
        /// çuha ortası; üç kâğıtta tıklanan kupanın üstü. Barbutta orta nokta
        /// Under/Over sırasına denk geliyor ve yükselirken "Rolled 5" yazısının
        /// üstünden geçiyordu; zar tepsisinin sağındaki boş çuhadan başlar.
        /// </summary>
        public static Vector2 CashFloatPoint(GameKind kind, int clickedCup)
        {
            if (kind == GameKind.ShellGame && clickedCup >= 0 && clickedCup < CupCount)
                return new Vector2(590f + CupCenterX[clickedCup], 372f);
            if (kind == GameKind.StreetCraps)
            {
                UiLayoutRect root = StreetMiniTableLayout.VisualRoot;
                return new Vector2(root.X + DiceTrayRect.Right + CrapsFloatGapX,
                    root.Y + DiceTrayRect.Y + DiceTrayRect.Height * 0.5f);
            }
            return new Vector2(590f, 372f);
        }

        public const float CrapsFloatGapX = 110f;

        public static string SignedCashText(int net)
        {
            if (net > 0) return "+$" + net;
            if (net < 0) return "-$" + (-net);
            return "+$0";
        }
    }

    /// <summary>Kart/kupa hover bildirimi (kupa 2 px yukarı kalkar).</summary>
    public class TablePointerRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> HoverChanged;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (HoverChanged != null) HoverChanged(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (HoverChanged != null) HoverChanged(false);
        }

        private void OnDisable()
        {
            if (HoverChanged != null) HoverChanged(false);
        }
    }

    /// <summary>Altın buton hover parlaması: hedef Image'ın alfasını yumuşakça açar/kapar.</summary>
    public class TableHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image Glow;
        public float PeakAlpha = 0.55f;
        private float _value;
        private float _target;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _target = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _target = 0f;
        }

        private void OnDisable()
        {
            _target = 0f;
            _value = 0f;
            Apply();
        }

        private void Update()
        {
            if (Mathf.Approximately(_value, _target)) return;
            float blend = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            _value = Mathf.Lerp(_value, _target, blend);
            if (Mathf.Abs(_value - _target) < 0.004f) _value = _target;
            Apply();
        }

        private void Apply()
        {
            if (Glow == null) return;
            Color c = Glow.color;
            c.a = PeakAlpha * Mathf.Clamp01(_value);
            Glow.color = c;
        }
    }

    /// <summary>
    /// Altın kıvılcım parçacıkları: kazanç anında kupa/masa çevresinden saçılır.
    /// Tek havuz (22 Image), unscaled zaman; ek tahsis yoktur.
    /// </summary>
    public class TableParticleFx : MonoBehaviour
    {
        private const int MaxParticles = 22;
        private const float Gravity = 520f;
        private Image[] _images;
        private Vector2[] _pos;
        private Vector2[] _vel;
        private float[] _life;
        private float[] _maxLife;
        private float[] _size;
        private float[] _rot;
        private float[] _rotSpeed;
        private Color[] _tint;
        private int _cursor;
        private bool _built;

        public int ActiveCount
        {
            get
            {
                if (_images == null) return 0;
                int count = 0;
                for (int i = 0; i < _images.Length; i++)
                    if (_images[i] != null && _images[i].gameObject.activeSelf) count++;
                return count;
            }
        }

        public void EnsureBuilt(Sprite spark)
        {
            if (_built) return;
            _built = true;
            _images = new Image[MaxParticles];
            _pos = new Vector2[MaxParticles];
            _vel = new Vector2[MaxParticles];
            _life = new float[MaxParticles];
            _maxLife = new float[MaxParticles];
            _size = new float[MaxParticles];
            _rot = new float[MaxParticles];
            _rotSpeed = new float[MaxParticles];
            _tint = new Color[MaxParticles];
            for (int i = 0; i < MaxParticles; i++)
            {
                var obj = new GameObject("Spark" + i, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(transform, false);
                var rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(18f, 18f);
                var image = obj.GetComponent<Image>();
                image.sprite = spark != null ? spark : MiniGameJuiceSprites.Icon(MiniGameIconKind.Star);
                image.raycastTarget = false;
                obj.SetActive(false);
                _images[i] = image;
            }
        }

        public void Play(int count, Vector2 panelPoint, Color tint, float speed = 420f)
        {
            if (!_built || _images == null) return;
            int n = Mathf.Clamp(count, 1, MaxParticles);
            for (int k = 0; k < n; k++)
            {
                int i = _cursor;
                _cursor = (_cursor + 1) % MaxParticles;
                float ang = (Mathf.PI * 2f * k / n) + UnityEngine.Random.Range(-0.35f, 0.35f);
                if (k % 3 == 0) ang = Mathf.PI * 0.5f + UnityEngine.Random.Range(-0.9f, 0.9f);
                float sp = speed * UnityEngine.Random.Range(0.45f, 1.15f);
                _pos[i] = panelPoint + new Vector2(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(-10f, 10f));
                _vel[i] = new Vector2(Mathf.Cos(ang) * sp, -Mathf.Abs(Mathf.Sin(ang)) * sp - 60f);
                _maxLife[i] = UnityEngine.Random.Range(0.55f, 0.95f);
                _life[i] = _maxLife[i];
                _size[i] = UnityEngine.Random.Range(12f, 26f);
                _rot[i] = UnityEngine.Random.Range(0f, 360f);
                _rotSpeed[i] = UnityEngine.Random.Range(-260f, 260f);
                _tint[i] = (k % 4 == 0) ? UiTheme.Amber300 : (k % 4 == 1 ? UiTheme.Gold400 : tint);
                Image image = _images[i];
                if (image == null) continue;
                image.gameObject.SetActive(true);
                ApplyParticle(i, 1f);
            }
        }

        private void Update()
        {
            if (_images == null) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _images.Length; i++)
            {
                Image image = _images[i];
                if (image == null || !image.gameObject.activeSelf) continue;
                _life[i] -= dt;
                if (_life[i] <= 0f)
                {
                    image.gameObject.SetActive(false);
                    continue;
                }
                _vel[i].y += Gravity * dt;
                _pos[i] += _vel[i] * dt;
                _rot[i] += _rotSpeed[i] * dt;
                ApplyParticle(i, Mathf.Clamp01(_life[i] / Mathf.Max(0.01f, _maxLife[i])));
            }
        }

        private void ApplyParticle(int i, float lifeRatio)
        {
            Image image = _images[i];
            var rect = image.rectTransform;
            rect.anchoredPosition = new Vector2(_pos[i].x, -_pos[i].y);
            float s = _size[i] * (0.55f + 0.45f * lifeRatio);
            rect.sizeDelta = new Vector2(s, s);
            rect.localRotation = Quaternion.Euler(0f, 0f, _rot[i]);
            Color c = _tint[i];
            c.a = Mathf.Clamp01(lifeRatio) * 0.95f;
            image.color = c;
        }
    }
}
