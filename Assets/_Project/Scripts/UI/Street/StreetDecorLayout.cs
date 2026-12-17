using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// P11B sokak dolgu dekoru: 1980'ler dükkân tabelaları ve sokak propları
    /// (tablo hücrelerinden ayrı 512×512 sprite'lar) için tek kaynak yerleşim.
    /// Dikdörtgenler 1920×1080 referans ekranında sol-üst orijinlidir; dekor
    /// katmanı oyun noktalarının/NPC'lerin/HUD kartlarının arkasında çizilir.
    /// Koordinatlar diorama zeminine oturacak, tıklama alanlarına ve her zaman
    /// görünen HUD bölgelerine binmeyecek şekilde seçilmiştir (test:
    /// IntStreetArtIntegrationTests).
    /// </summary>
    public struct StreetDecorEntry
    {
        public string SpriteKey;
        public Rect Rect;
        public Color Tint;

        public StreetDecorEntry(string spriteKey, float x, float y, float width, float height, Color tint)
        {
            SpriteKey = spriteKey;
            Rect = new Rect(x, y, width, height);
            Tint = tint;
        }
    }

    public static class StreetDecorLayout
    {
        public const float ReferenceWidth = StreetLayout.ReferenceWidth;
        public const float ReferenceHeight = StreetLayout.ReferenceHeight;

        // Gece paletine oturan hafif soğuk/yağmurlu ton çarpanı (alfa 0.94).
        private static readonly Color SignTint = new Color(0.80f, 0.84f, 0.92f, 0.94f);
        private static readonly Color PropTint = new Color(0.74f, 0.78f, 0.88f, 0.94f);
        private static readonly Color DecalTint = new Color(0.76f, 0.80f, 0.88f, 0.94f);

        public static readonly StreetDecorEntry[] Entries =
        {
            // Dükkân tabelaları: cephe/yan duvar ve saçak hizasına asılı.
            new StreetDecorEntry("itm_street_sign_liquor_a", 434f, 340f, 104f, 104f, SignTint),
            new StreetDecorEntry("itm_street_sign_pawn_a", 1012f, 205f, 98f, 98f, SignTint),
            new StreetDecorEntry("itm_street_sign_diner_a", 1188f, 425f, 102f, 102f, SignTint),
            new StreetDecorEntry("itm_street_sign_motel_a", 1390f, 222f, 104f, 104f, SignTint),
            new StreetDecorEntry("itm_street_sign_harbor_coffee_a", 626f, 206f, 102f, 102f, SignTint),
            new StreetDecorEntry("itm_street_sign_bar_a", 868f, 245f, 98f, 98f, SignTint),

            // Kaldırım/duvar dolgusu: çöp kutusu, gazete kutusu, yangın musluğu, bank,
            // ankesörlü telefon (duvar dibi), parkmetre, duvar afişi, çatı tabelası,
            // su birikimi, koli, sandık, kâğıt/yaprak decal'ı.
            new StreetDecorEntry("itm_street_prop_trashcan_a", 322f, 622f, 56f, 74f, PropTint),
            new StreetDecorEntry("itm_street_prop_newsbox_a", 580f, 686f, 54f, 72f, PropTint),
            new StreetDecorEntry("itm_street_prop_hydrant_a", 392f, 604f, 40f, 58f, PropTint),
            new StreetDecorEntry("itm_street_prop_bench_a", 884f, 790f, 124f, 84f, PropTint),
            new StreetDecorEntry("itm_street_prop_payphone_a", 428f, 486f, 44f, 84f, PropTint),
            new StreetDecorEntry("itm_street_prop_meter_a", 286f, 590f, 30f, 80f, PropTint),
            new StreetDecorEntry("itm_street_prop_poster_a", 862f, 180f, 62f, 76f, new Color(0.78f, 0.80f, 0.86f, 0.94f)),
            new StreetDecorEntry("itm_street_prop_roof_sign_a", 436f, 146f, 104f, 80f, PropTint),
            new StreetDecorEntry("itm_street_prop_puddle_a", 1365f, 596f, 130f, 60f, new Color(0.76f, 0.82f, 0.92f, 0.94f)),
            new StreetDecorEntry("itm_street_prop_boxes_a", 720f, 500f, 62f, 62f, PropTint),
            new StreetDecorEntry("itm_street_prop_crate_a", 1132f, 806f, 68f, 68f, PropTint),
            new StreetDecorEntry("itm_street_prop_paper_decal_a", 1060f, 908f, 96f, 58f, DecalTint),
        };
    }
}
