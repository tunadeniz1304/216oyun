using System;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// M13-F: tek "dünya ölçeği" kaynağı. Karakter (müşteri, personel, ambient misafir) ve eşya
    /// görsel boyutları bu faktörle çarpılır; zemin ızgarası ve duvar parçaları (128x64 hücre,
    /// 1.85/1.9, 1.15 sabitleri) DEĞİŞMEZ. Ölçek ayak noktası (pivot) etrafında uygulanır:
    /// eşya hücresinde yerinde kalır, karakter ayak çapasından büyür/küçülür; sıralama formülleri
    /// ölçekten bağımsızdır. Varsayılan <see cref="DefaultFactor"/> = 0,85 (D-30 Ek 13; proje sahibi onaylı).
    /// QA için <see cref="Override"/> çalışma zamanında ayarlanır (null = varsayılan);
    /// domain reload kapalı olduğundan Play girişinde sıfırlanır.
    /// </summary>
    public static class VenueWorldScale
    {
        /// <summary>Varsayılan faktör: 0,85 (D-30 Ek 13). 1 = eski boyutlar (QA için Override = 1f).</summary>
        public const float DefaultFactor = 0.85f;
        public const float MinFactor = 0.25f;
        public const float MaxFactor = 2f;

        /// <summary>Müşteri/personel sprite tuvalinde görünür (alfa bbox) boy oranı.</summary>
        public const float CharacterVisibleHeightFraction = 0.75f;
        /// <summary>Ayak tabanının tuval altından içeride durduğu oran.</summary>
        public const float CharacterFootBottomFraction = 0.10f;

        private static float? _override;

        /// <summary>Override değişince (QA ayarı, sıfırlama) tetiklenir; yerleşim görünümleri kendini tazeler.</summary>
        public static event Action Changed;

        /// <summary>
        /// Çalışma zamanı QA ayarı; null = <see cref="DefaultFactor"/>. Örnek: <c>VenueWorldScale.Override = 0.85f;</c>
        /// Eşyalar (VenuePlacementSync) anında tazelenir; karakterler bir sonraki spawn'da (gece başı) uygulanır.
        /// </summary>
        public static float? Override
        {
            get { return _override; }
            set
            {
                float? next = value.HasValue ? (float?)Clamp(value.Value) : null;
                if (_override == next) return;
                _override = next;
                Action handler = Changed;
                if (handler != null) handler();
            }
        }

        /// <summary>Etkin ölçek faktörü (Override ?? DefaultFactor, güvenli aralığa kelepçeli).</summary>
        public static float Factor
        {
            get { return _override.HasValue ? _override.Value : DefaultFactor; }
        }

        /// <summary>Override'ı temizler (Factor = DefaultFactor).</summary>
        public static void ResetOverride()
        {
            Override = null;
        }

        public static float Clamp(float factor)
        {
            if (float.IsNaN(factor) || float.IsInfinity(factor)) return DefaultFactor;
            if (factor < MinFactor) return MinFactor;
            if (factor > MaxFactor) return MaxFactor;
            return factor;
        }

        /// <summary>Dünya birimi uzunluğu/ofseti faktörle çarpar.</summary>
        public static float Scaled(float worldUnits)
        {
            return worldUnits * Factor;
        }

        /// <summary>
        /// Karakter tek-biçimli sprite ölçeği: görünür boy (taban hedefi x faktör) / görünür tuval boyu.
        /// Geçersiz tuval yüksekliğinde 0 döner (çağıran mevcut ölçeği korur).
        /// </summary>
        public static float CharacterUniformScale(float spriteHeightWorld, float baseTargetHeight)
        {
            if (spriteHeightWorld <= 0f) return 0f;
            float visibleWorld = spriteHeightWorld * CharacterVisibleHeightFraction;
            return baseTargetHeight * Factor / visibleWorld;
        }

        /// <summary>
        /// Sprite pivotu merkezde olduğundan ayak tabanını çapaya oturtmak için gövdeyi yukarı kaldırma
        /// (ölçeklenmiş birim). Ölçekle orantılıdır; ayak noktası ölçekten bağımsız sabit kalır.
        /// </summary>
        public static float CharacterFootLift(float spriteHeightWorld, float scale)
        {
            return (0.5f - CharacterFootBottomFraction) * spriteHeightWorld * scale;
        }

        // Domain reload kapalıyken statik Override Play'ler arasında sızmasın.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlayEnter()
        {
            _override = null;
            Changed = null;
        }
    }
}
