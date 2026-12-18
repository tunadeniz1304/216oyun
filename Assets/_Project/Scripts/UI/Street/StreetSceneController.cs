using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>Sokak noktasının 1920x1080 referans ekranındaki ölçülmüş yerleşimi (sol-üst orijin).</summary>
    public struct StreetSpotLayout
    {
        public GameKind Kind;
        public string PropSpriteKey;
        public string MainNpcSpriteKey;
        public string FallbackNpcSpriteKey;
        public Vector2 PropGround;
        public Vector2 NpcGround;
        public Rect ClickRect;
        public Rect PropShadowRect;
        public Rect PropContactRect;
        public Rect PropRect;
        public Rect PropVisibleRect;
        public Rect NpcShadowRect;
        public Rect NpcContactRect;
        public Rect NpcRect;
        public Rect NpcVisibleRect;
        public Rect LabelRect;
        public Rect PlayBalloonRect;
        public Rect TooltipRect;
    }

    /// <summary>
    /// Sokak sahnesi yerleşim sabitleri (BUG-R7-06/10/11). Tüm dikdörtgenler
    /// 1920x1080 referans ekranında sol-üst orijinlidir (x sağa, y aşağı).
    /// SceneBuilder.Street bu değerleri bire bir uygular; EditMode testleri
    /// etiket/tooltip/balon/HUD çakışmalarını ve ayak-zemin hizasını buradan doğrular.
    /// </summary>
    public static class StreetLayout
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        // P6 karakter tuvalleri: 768x1024, gövde merkezi x=384, nominal ayak çizgisi y=933.
        public const float CharacterCanvasWidth = 768f;
        public const float CharacterCanvasHeight = 1024f;
        public const float CharacterCenterX = 384f;
        public const float CharacterNominalFootLineY = 933f;
        public const float CharacterDisplayWidth = 96f;
        public const float CharacterDisplayHeight = 128f;

        // Sokak arka planı: bgd_street_corner 1920x1080; kamera ortho 6.6 (görünür
        // yükseklik 13.2 birim). Kenar rengi, kameranın düz zemin rengiyle eşleşir.
        public const float BackgroundSpritePixelWidth = 1920f;
        public const float BackgroundSpritePixelHeight = 1080f;
        public static readonly Color BackgroundClearColor = new Color(33f / 255f, 42f / 255f, 54f / 255f, 1f);

        // FIX-13: OBJECTIVES kartının hemen altında (8 px nefes) tek satırlık ipucu;
        // genişlik/konum kartla hizalı, başlık/ipucu çakışması yok. Kart yüksekliği
        // HudLayout'tan geldiği için üst HUD düzeni değişse de ipucu kartın altında kalır.
        public const float HintGapFromObjectives = 8f;
        public const float HintHeight = 40f;
        public const float HintFontSize = 20f;
        public static readonly Rect HintRect = BuildHintRect();

        // Öğretici balonu: sol alt, araç çubuğunun üstünde. Konum tek kaynaktan
        // (HudLayout.TutorialBubbleDefaultRect) gelir; FIX-11 balonu içerikle
        // sınırlarsa sokak yerleşimi ve testleri otomatik uyum sağlar.
        public static readonly Rect BubbleRect = HudLayout.TutorialBubbleDefaultRect();

        // FIX-13: gece paneli hız kapsülünün (y 1009..1065) ve duraklatma rozetinin
        // (y 977..1007) üstünde durur; alt sağ köşede çakışma/örtülme yoktur.
        public const float NightPanelWidth = 360f;
        public const float NightPanelHeight = 128f;
        public const float NightPanelGapAboveHud = 8f;
        public static readonly Rect NightPanelRect = BuildNightPanelRect();

        // Sokak etiket kapsülleri (VP8-26/37): kompakt 150..190 × 36..40, 18 px Bold.
        public const float SpotLabelFontSize = 18f;
        public const float SpotLabelHeight = 38f;
        public const float SpotLabelMinWidth = 150f;
        public const float SpotLabelMaxWidth = 190f;
        // Hover/seçili diegetic altın "PLAY" balonu (MR-13): balon + küçük altın kuyruk.
        public const float PlayBalloonWidth = 84f;
        public const float PlayBalloonHeight = 28f;
        public const float PlayBalloonGap = 4f;
        public const float PlayBalloonFontSize = 16f;

        // Sokak mini masa başlığı: 9-slice lacivert panelin 36 px'lik altın çerçevesi
        // başlık glyph'lerinin üstünden geçmesin diye başlık şeridi içeri alındı.
        public const float TableFrameBorder = 36f;
        public const float TableTitleTop = 36f;
        public const float TableTitleHeight = 42f;
        public const float TableInfoTop = 72f;
        public const float TableInfoHeight = 32f;

        public const float TooltipWidth = 360f;
        public const float TooltipHeight = 132f;
        // Etiketin üstündeki küçük krem "çivi" (etiketin prop tabanına bağlandığını gösterir).
        public const float LabelPinSize = 10f;
        // Sahneye oturan sokak plaketi: lacivert zemin + altın ince çerçeve + krem metin
        // (HUD krem kapsüllerinden farklı, sokak tabelası gibi okunur).
        public static readonly Color PlaqueFillColor = new Color(0.086f, 0.133f, 0.204f, 0.92f);
        public static readonly Color PlaqueTextColor = new Color(0.957f, 0.945f, 0.910f, 1f);
        public static readonly Color PlaqueBorderColor = new Color(0.741f, 0.627f, 0.408f, 0.92f);
        // HCI18-08: tıklanamayan NPC (Kara Necmi) plaketi, oyuncuya tıklanabilir
        // oyun noktalarından ayırt edilsin diye altın çerçevesiz/çivisiz, soğuk
        // çelik dolgulu ve soluk metinli ayrı bir stil kullanır.
        public static readonly Color NpcPlaqueFillColor = new Color(0.105f, 0.135f, 0.185f, 0.82f);
        public static readonly Color NpcPlaqueTextColor = new Color(0.80f, 0.84f, 0.88f, 1f);
        public static readonly Color NpcPlaqueBorderColor = new Color(0.46f, 0.52f, 0.59f, 0.60f);
        // Görsel düzeltme: Necmi'nin adı da diğer noktalar gibi ayak hizasının
        // hemen altında durur (havada asılı UI çipi görünümü yerine zemine basan plaket).
        public static readonly Rect NecmiLabelRect = new Rect(921f, 700f, 180f, SpotLabelHeight);
        public static readonly Rect NecmiShadowRect;
        public static readonly Rect NecmiContactRect;
        public static readonly Rect NecmiNpcRect;
        public static readonly Rect NecmiNpcVisibleRect;

        private static readonly StreetSpotLayout HiLoSpot;
        private static readonly StreetSpotLayout CrapsSpot;
        private static readonly StreetSpotLayout ShellSpot;
        private static readonly StreetSpotLayout HighCardSpot;

        static StreetLayout()
        {
            float foot;
            NecmiNpcRect = AnchoredCharacter("chr_kara_necmi_fullbody_teasing_a", 1011f, 690f,
                out NecmiNpcVisibleRect, out foot);
            NecmiShadowRect = Ellipse(1011f, 688f, 62f, 22f);
            NecmiContactRect = Ellipse(1011f, 690f, 34f, 10f);

            // Görsel düzeltme: tüm prop'lar karakter boyuyla uyumlu görünür
            // yüksekliklerden ölçeklenir (chibi ~87-106 px; masa/prop ~104-126 px,
            // sokak lambası ~156 px). Önceden 230 px tuval kutusu prop'ları
            // karakterlerin ~2 katı büyütüyordu (kapı/karakter ölçeğiyle uyumsuz).
            // NPC'ler prop'un hemen yanında, ayak çizgileri birbirine yakın durur.
            HiLoSpot = BuildSpot(GameKind.HiLo, "itm_street_hilo_case_a",
                "chr_staff_dealer_01", null,
                735f, 702f, 112f,
                822f, 692f,
                new Rect(675f, 712f, 150f, SpotLabelHeight),
                new Rect(750f, 370f, TooltipWidth, TooltipHeight),
                new Rect(670f, 580f, 180f, 180f));

            // Barbut duvarı sağ kaldırımda, operatörü hemen yanında; tooltip
            // kümenin üstünde, etiket ayağın altında.
            CrapsSpot = BuildSpot(GameKind.StreetCraps, "itm_street_craps_wall_a",
                "chr_operator_craps_01", "chr_staff_dealer_02",
                1570f, 690f, 126f,
                1668f, 698f,
                new Rect(1540f, 708f, 150f, SpotLabelHeight),
                new Rect(1430f, 350f, TooltipWidth, TooltipHeight),
                new Rect(1511f, 554f, 203f, 202f));

            ShellSpot = BuildSpot(GameKind.ShellGame, "itm_street_shell_box_a",
                "chr_operator_shell_01", "chr_customer_cheat_01",
                1290f, 830f, 104f,
                1378f, 838f,
                new Rect(1243f, 848f, 150f, SpotLabelHeight),
                new Rect(1120f, 560f, TooltipWidth, TooltipHeight),
                new Rect(1226f, 716f, 186f, 180f));

            HighCardSpot = BuildSpot(GameKind.HighCard, "itm_street_highcard_lamp_a",
                "chr_customer_gambler_01", null,
                500f, 612f, 156f,
                592f, 620f,
                new Rect(463f, 630f, 170f, SpotLabelHeight),
                new Rect(372f, 300f, TooltipWidth, TooltipHeight),
                new Rect(452f, 446f, 191f, 232f));
        }

        private static Rect BuildHintRect()
        {
            Rect objectives = HudLayout.ObjectivesCardRect();
            return new Rect(objectives.x, objectives.yMax + HintGapFromObjectives,
                objectives.width, HintHeight);
        }

        private static Rect BuildNightPanelRect()
        {
            float bottomLimit = HudLayout.PausedBadgeTopLeftRect().y;
            return new Rect(1539f, bottomLimit - NightPanelGapAboveHud - NightPanelHeight,
                NightPanelWidth, NightPanelHeight);
        }

        public static Rect PlayBalloonRectFor(Rect labelRect)
        {
            return new Rect(labelRect.center.x - PlayBalloonWidth * 0.5f,
                labelRect.y - PlayBalloonGap - PlayBalloonHeight,
                PlayBalloonWidth, PlayBalloonHeight);
        }

        public static StreetSpotLayout For(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return CrapsSpot;
                case GameKind.ShellGame: return ShellSpot;
                case GameKind.HighCard: return HighCardSpot;
                default: return HiLoSpot;
            }
        }

        /// <summary>
        /// Arka plan sprite'ını kamerayı tamamen kaplayacak şekilde ölçekler
        /// (16:9'da 1.0; ultra-genişte genişlikten, dikeyde yükseklikten büyütür).
        /// Böylece diorama çevresinde dikdörtgen çerçeve/boş slate bant kalmaz.
        /// </summary>
        public static float CoverScale(float spriteWidth, float spriteHeight, float viewWidth, float viewHeight)
        {
            if (spriteWidth <= 0.0001f || spriteHeight <= 0.0001f) return 1f;
            float sx = viewWidth / spriteWidth;
            float sy = viewHeight / spriteHeight;
            return sx > sy ? sx : sy;
        }

        /// <summary>Bir karakterin görünür ayak tabanı (alfa alt sınırı) oranı; 0..1 arası.</summary>
        public static float CharacterFootFraction(string spriteKey)
        {
            float xMin, xMax, yMin, yMax;
            CharacterBounds(spriteKey, out xMin, out xMax, out yMin, out yMax);
            return yMax / CharacterCanvasHeight;
        }

        private static StreetSpotLayout BuildSpot(GameKind kind, string propKey,
            string npcKey, string fallbackNpcKey,
            float propGroundX, float propGroundY, float propVisibleHeight,
            float npcGroundX, float npcGroundY,
            Rect labelRect, Rect tooltipRect, Rect clickRect)
        {
            Rect propVisible;
            Rect propRect = AnchoredProp(propKey, propGroundX, propGroundY, propVisibleHeight, out propVisible);
            Rect npcVisible;
            float foot;
            Rect npcRect = AnchoredCharacter(npcKey, npcGroundX, npcGroundY, out npcVisible, out foot);
            // HCI18-07: tooltip kuyruğu kendi prop'una baksın; kartı sabit x'e
            // koymak yerine prop görünür alanının yatay merkezine ortala.
            // Tooltip tutorial ipucu kapsülüyle dikeyde kesişiyorsa (High Card)
            // kapsülün sağına 8 px nefesle kaydır ki HUD örtülmesin.
            float tooltipX = propVisible.center.x - TooltipWidth * 0.5f;
            if (tooltipRect.y < HintRect.yMax && tooltipRect.y + TooltipHeight > HintRect.yMin
                && tooltipX < HintRect.xMax + 8f && tooltipX + TooltipWidth > HintRect.xMin)
            {
                tooltipX = HintRect.xMax + 8f;
            }
            tooltipX = Mathf.Clamp(tooltipX, 16f, ReferenceWidth - 16f - TooltipWidth);
            var anchoredTooltip = new Rect(tooltipX, tooltipRect.y, TooltipWidth, TooltipHeight);
            float shadowWidth = Mathf.Max(64f, propVisible.width * 1.18f + 22f);
            float contactWidth = Mathf.Max(34f, propVisible.width * 0.78f);
            return new StreetSpotLayout
            {
                Kind = kind,
                PropSpriteKey = propKey,
                MainNpcSpriteKey = npcKey,
                FallbackNpcSpriteKey = fallbackNpcKey,
                PropGround = new Vector2(propGroundX, propGroundY),
                NpcGround = new Vector2(npcGroundX, npcGroundY),
                ClickRect = clickRect,
                // İki katmanlı temas gölgesi: geniş yumuşak ortam gölgesi + tabanın
                // hemen altında dar/koyu temas çekirdeği (prop'u zemine oturtur).
                PropShadowRect = Ellipse(propGroundX, propGroundY - 1f, shadowWidth, 24f),
                PropContactRect = Ellipse(propGroundX, propGroundY, contactWidth, 11f),
                PropRect = propRect,
                PropVisibleRect = propVisible,
                NpcShadowRect = Ellipse(npcGroundX, npcGroundY - 2f, 62f, 22f),
                NpcContactRect = Ellipse(npcGroundX, npcGroundY, 34f, 10f),
                NpcRect = npcRect,
                NpcVisibleRect = npcVisible,
                LabelRect = labelRect,
                PlayBalloonRect = PlayBalloonRectFor(labelRect),
                TooltipRect = anchoredTooltip
            };
        }

        private static Rect AnchoredCharacter(string spriteKey, float groundX, float groundY,
            out Rect visible, out float footFraction)
        {
            float xMin, xMax, yMin, yMax;
            CharacterBounds(spriteKey, out xMin, out xMax, out yMin, out yMax);
            float width = CharacterDisplayWidth;
            float height = CharacterDisplayHeight;
            float left = groundX - width * 0.5f;
            float top = groundY - (yMax / CharacterCanvasHeight) * height;
            Rect full = new Rect(left, top, width, height);
            float vx0 = left + (xMin / CharacterCanvasWidth) * width;
            float vx1 = left + (xMax / CharacterCanvasWidth) * width;
            float vy0 = top + (yMin / CharacterCanvasHeight) * height;
            float vy1 = top + (yMax / CharacterCanvasHeight) * height;
            visible = new Rect(vx0, vy0, vx1 - vx0, vy1 - vy0);
            footFraction = yMax / CharacterCanvasHeight;
            return full;
        }

        private static Rect AnchoredProp(string spriteKey, float groundX, float groundY,
            float visibleHeight, out Rect visible)
        {
            float canvasW, canvasH, xMin, xMax, yMin, yMax;
            PropBounds(spriteKey, out canvasW, out canvasH, out xMin, out xMax, out yMin, out yMax);
            // Prop'u ham tuval kutusu yerine görünür içerik yüksekliğinden ölçekle:
            // farklı tuval boyutları (768x1024 lamba, 1024x1024 masalar) sahnede
            // aynı dünya ölçeğinde görünür.
            float contentFractionY = Mathf.Clamp((yMax - yMin) / canvasH, 0.05f, 1f);
            float displayHeight = visibleHeight / contentFractionY;
            float displayWidth = displayHeight * (canvasW / canvasH);
            float left = groundX - displayWidth * 0.5f;
            float top = groundY - (yMax / canvasH) * displayHeight;
            Rect full = new Rect(left, top, displayWidth, displayHeight);
            float vx0 = left + (xMin / canvasW) * displayWidth;
            float vx1 = left + (xMax / canvasW) * displayWidth;
            float vy0 = top + (yMin / canvasH) * displayHeight;
            float vy1 = top + (yMax / canvasH) * displayHeight;
            visible = new Rect(vx0, vy0, vx1 - vx0, vy1 - vy0);
            return full;
        }

        private static Rect Ellipse(float centerX, float centerY, float width, float height)
        {
            return new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
        }

        // Ölçülen alfa sınır kutuları (768x1024 tuvallerde piksel; P6 sprite ailesi).
        private static void CharacterBounds(string spriteKey, out float xMin, out float xMax,
            out float yMin, out float yMax)
        {
            switch (spriteKey)
            {
                case "chr_staff_dealer_01":
                    xMin = 215f; xMax = 553f; yMin = 237f; yMax = 935f; return;
                case "chr_operator_craps_01":
                case "chr_staff_dealer_02":
                    xMin = 197f; xMax = 670f; yMin = 89f; yMax = 935f; return;
                case "chr_operator_shell_01":
                    xMin = 201f; xMax = 566f; yMin = 88f; yMax = 935f; return;
                case "chr_customer_gambler_01":
                    xMin = 201f; xMax = 564f; yMin = 141f; yMax = 886f; return;
                case "chr_customer_cheat_01":
                    xMin = 182f; xMax = 565f; yMin = 129f; yMax = 901f; return;
                default: // chr_kara_necmi_fullbody_teasing_a ve tam boy P6 karakterleri
                    xMin = 181f; xMax = 581f; yMin = 89f; yMax = 935f; return;
            }
        }

        // Ölçülen alfa sınır kutuları (1024x1024 veya 768x1024 tuvallerde piksel).
        private static void PropBounds(string spriteKey, out float canvasW, out float canvasH,
            out float xMin, out float xMax, out float yMin, out float yMax)
        {
            switch (spriteKey)
            {
                case "itm_street_craps_wall_a":
                    canvasW = 1024f; canvasH = 1024f; xMin = 200f; xMax = 823f; yMin = 94f; yMax = 888f; return;
                case "itm_street_shell_box_a":
                    canvasW = 1024f; canvasH = 1024f; xMin = 115f; xMax = 909f; yMin = 129f; yMax = 888f; return;
                case "itm_street_highcard_lamp_a":
                    canvasW = 768f; canvasH = 1024f; xMin = 291f; xMax = 477f; yMin = 94f; yMax = 888f; return;
                default: // itm_street_hilo_case_a
                    canvasW = 1024f; canvasH = 1024f; xMin = 209f; xMax = 814f; yMin = 94f; yMax = 888f; return;
            }
        }
    }

    /// <summary>
    /// Sokak sahnesinin nokta katmanı (H-03): dört tıklanabilir oyun noktasının
    /// kapalı/açık durumu ve hover ipucu metinlerini (oyun adı, bahis aralığı,
    /// yakalanma riski, bu gece kalan el) tek yerden tazeler. Sayıların hesabı
    /// StreetNightFlow/BalanceConfig'tedir; burada yalnızca sunulur.
    /// </summary>
    public class StreetSceneController : UnityEngine.MonoBehaviour
    {
        public event Action<GameKind> SpotClicked;

        private StreetSpotView[] _spots;

        private void Awake()
        {
            _spots = GetComponentsInChildren<StreetSpotView>(true);
            SubscribeSpots();
        }

        private void OnEnable()
        {
            SubscribeSpots();
        }

        private void OnDisable()
        {
            UnsubscribeSpots();
        }

        private void SubscribeSpots()
        {
            if (_spots == null) _spots = GetComponentsInChildren<StreetSpotView>(true);
            if (_spots == null) return;
            for (int i = 0; i < _spots.Length; i++)
            {
                if (_spots[i] == null) continue;
                _spots[i].Clicked -= OnSpotClicked;
                _spots[i].Clicked += OnSpotClicked;
            }
        }

        private void UnsubscribeSpots()
        {
            if (_spots == null) return;
            for (int i = 0; i < _spots.Length; i++)
                if (_spots[i] != null) _spots[i].Clicked -= OnSpotClicked;
        }

        private void OnSpotClicked(GameKind kind)
        {
            if (SpotClicked != null) SpotClicked(kind);
        }

        /// <summary>Noktaların kapalı durumunu ve ipucu metinlerini güncel duruma göre tazeler.</summary>
        public void RefreshSpots(GameState state, StreetNightFlow flow, BalanceConfigData balance, int cheatSkill)
        {
            if (_spots == null) return;
            int minBet = balance != null && balance.StreetBetMin > 0
                ? balance.StreetBetMin : StreetGameRules.MinBet;
            int maxBet = flow != null && state != null ? flow.GetMaxBet(state) : 0;
            for (int i = 0; i < _spots.Length; i++)
            {
                StreetSpotView spot = _spots[i];
                if (spot == null) continue;
                GameKind kind = spot.SpotKind;
                bool closed = state != null && StreetNightCalculator.IsGameClosed(state, kind);
                spot.SetClosed(closed);
                int playedHere = flow != null ? flow.GetHandsPlayed(kind) : 0;
                int handsCap = StreetGameRules.MaxHandsPerGamePerNight;
                float risk;
                string band = CatchRiskBand(kind, minBet, cheatSkill, out risk);
                // VP7-10: 360×132 lacivert-altın kart; 22 px altın başlık + 18 px üç satır.
                string text = "<color=#F6C34E><size=22><b>" + GetDisplayName(kind) + "</b></size></color>\n"
                    + "$" + minBet + "–$" + maxBet + " · Catch risk: " + band
                    + "\nHands tonight: " + playedHere + "/" + handsCap
                    + (closed ? "\nClosed tonight — try another corner." : "\nClick to play.");
                spot.SetTooltipText(text);
            }
        }

        public static string GetDisplayName(GameKind kind)
        {
            return StreetGameRules.GetDisplayName(kind);
        }

        /// <summary>
        /// Yakalanma riski rozeti: mevcut hesaplayıcının (StreetNightCalculator)
        /// risk formülüyle, bahis minimumken ve iyi bir zamanlamayla tahmini.
        /// Risk tabanları BalanceConfig'den UC-A'ya aittir; bant burada sunulur.
        /// </summary>
        public static string CatchRiskBand(GameKind kind, int bet, int cheatSkill, out float risk)
        {
            var input = new StreetCheatInput();
            input.Kind = kind;
            input.Bet = bet;
            input.CheatSkill = cheatSkill;
            input.OpponentAttention = 0.5f;
            input.ReflexQuality = 0.85f;
            input.GameDifficulty = StreetGameRules.GetDifficulty(kind);
            risk = StreetNightCalculator.CalculateCatchRisk(input);
            if (risk < 0.08f) return "Low";
            if (risk < 0.20f) return "Medium";
            return "High";
        }
    }
}
