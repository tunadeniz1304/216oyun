using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// M13-C: Mekân sahnesinde GridKit çizim dalının saf (Unity'siz) karar ve geometri mantığı.
    /// <c>VenueRoomRenderer</c> yalnız bu sınıfın sonuçlarını uygular; dal seçimi, imza anahtarı,
    /// etkin oda ve kamera çerçevesi burada test edilir.
    /// <para>
    /// Kapsam (Aşama 1): yalnız 1. basamak ve yalnız ana salonun sahip olunduğu durum (tek dikdörtgen
    /// oda). Başka bir oda satın alınmışsa ya da stil sprite'ları eksikse renderer eski yola düşer
    /// (boş/yarım oda göstermez). Ana salon kapısı, dışarıdan verilen hücrede kapı segmentiyle çizilir
    /// (hücre <c>VenueCrowdPlanner.BuildOpenings</c> + <c>TryGetEntrance</c> sonucundan gelir).
    /// Kabuk odalar, pencere ve başka oda türleri GridKit'te çizilmez.
    /// </para>
    /// </summary>
    public static class VenueGridKitScene
    {
        /// <summary>
        /// Aşama 1 hedefi: GridKit varsayılan açık. Eski yola dönüş: bu sabiti <c>false</c> yapıp
        /// "Rebuild All Scenes" çalıştırmak ya da <c>RoomsRoot</c> üzerindeki renderer'da
        /// <c>useGridKit</c> kutusunu kapatmak.
        /// </summary>
        public const bool DefaultEnabled = true;

        /// <summary>
        /// Tek oda çerçevesi için ortho tabanı. Eski 5,2 tabanı 10x10 odayı ekranın ~%55'ine hapseder;
        /// 10x10 odada uyum 16:9'da zaten ~4,0 (panel açıkken ~4,3; ölçüldü) verir, bu taban yalnız küçük odada aşırı yakınlaşmayı keser.
        /// </summary>
        public const float MinOrthoSize = 3.4f;

        /// <summary>
        /// M13-QA-02: iki yanda, duvar serbest uç kalınlığına ek rahat kenar payı (wu). Panel açıkken oda
        /// ekran/panel kenarına değmesin (1920 genişlikte kenarlarda ~22 px ek boşluk).
        /// </summary>
        public const float SidePadWu = 0.15f;

        /// <summary>GridKit imza eki öneki (yalnız GridKit aktifken imzaya eklenir).</summary>
        public const string SignaturePrefix = "gk:";

        /// <summary>GridKit bu mekânda çizilmeye uygun mu (bayrak + basamak + yalnız ana salon).</summary>
        public static bool IsEligible(bool flagEnabled, VenueInstanceState venue)
        {
            if (!flagEnabled || venue == null) return false;
            if (VenueLayoutDefaults.NormalizeTier(venue.Tier) != VenueTier.Tier1) return false;
            return OwnsOnlyMainHall(venue);
        }

        /// <summary>Sahip olunan (null olmayan) odaların tamamı ana salon mu (en az 1 oda).</summary>
        public static bool OwnsOnlyMainHall(VenueInstanceState venue)
        {
            if (venue == null || venue.Rooms == null) return false;
            bool hasMain = false;
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                RoomInstanceState room = venue.Rooms[i];
                if (room == null) continue;
                if (VenueLayoutDefaults.ResolveRoomKind(room) != RoomKind.MainHall) return false;
                hasMain = true;
            }
            return hasMain;
        }

        /// <summary>Stil parçalarının hepsi (8) sprite'a sahipse true; eksikse eski yola düşülür.</summary>
        public static bool SpritesReady(Func<VenueGridKitPieceKind, bool> hasSprite)
        {
            if (hasSprite == null) return false;
            foreach (VenueGridKitPieceKind kind in Enum.GetValues(typeof(VenueGridKitPieceKind)))
            {
                if (!hasSprite(kind)) return false;
            }
            return true;
        }

        /// <summary>
        /// Çizilecek ana salon (sahip olunan boyutlarıyla, slot kanonik boyutuna kelepçeli — eski yolun
        /// <c>Clamp(owned.Grid, 1, slot)</c> kuralıyla aynı). Slot yoksa false.
        /// </summary>
        public static bool TryGetMainHall(VenueInstanceState venue, out RoomLayout room)
        {
            room = default;
            if (venue == null) return false;
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueLayoutDefaults.NormalizeTier(venue.Tier));
            if (!layout.TryGetRoom(RoomKind.MainHall, out RoomLayout slot)) return false;
            int width = slot.Width;
            int height = slot.Height;
            if (venue.Rooms != null)
            {
                for (int i = 0; i < venue.Rooms.Count; i++)
                {
                    RoomInstanceState owned = venue.Rooms[i];
                    if (owned == null || VenueLayoutDefaults.ResolveRoomKind(owned) != RoomKind.MainHall) continue;
                    width = Clamp(owned.GridWidth, 1, slot.Width);
                    height = Clamp(owned.GridHeight, 1, slot.Height);
                    break;
                }
            }
            room = new RoomLayout(slot.Kind, slot.RoomDefinitionId, slot.GridX, slot.GridY, width, height);
            return true;
        }

        /// <summary>
        /// <c>VenueRoomRenderer.BuildSignature</c> eki: GridKit aktifken çözülmüş stil kimliği (stil
        /// değişince imza değişir, Rebuild koşar); pasifken boş (eski yol imzası bire bir aynı).
        /// </summary>
        public static string SignatureSuffix(string activeStyleId)
        {
            return string.IsNullOrEmpty(activeStyleId) ? "" : "|" + SignaturePrefix + VenueSurfaceStyles.Resolve(activeStyleId);
        }

        /// <summary>
        /// Sahip olunan odalardan (GridKit duvar yüksekliğiyle) kamera çerçevesi. Çerçeve kabuk
        /// odalarla değil yalnız verilen odalarla hesaplanır; yanlara duvar kalınlığı + SidePadWu eklenir; eski 5,2 taban yerine
        /// <see cref="MinOrthoSize"/> kullanılır.
        /// </summary>
        public static VenueCameraFraming ComputeFraming(VenueTier tier, RoomLayout[] ownedRooms, float aspect, bool panelOpen)
        {
            VenueLayout layout = VenueLayoutDefaults.BuildLayout(tier, ownedRooms, VenueGridKitMetrics.WallHeightWu);
            // M13-QA-02: serbest uç parçaları (WallThicknessWu) elmas sınırının dışına taşar; bu taşma ve
            // rahat kenar payı çerçeve genişliğine eklenir (merkez simetrik kaldığı için değişmez).
            if (layout.Rooms.Length > 0)
            {
                float pad = VenueGridKitMetrics.WallThicknessWu + SidePadWu;
                layout.MinX -= pad;
                layout.MaxX += pad;
                layout.WidthWorld += 2f * pad;
            }
            return VenueLayoutDefaults.ComputeCameraFraming(layout, aspect, panelOpen, MinOrthoSize);
        }

        /// <summary>Tek oda için çerçeve (GridKit tek ana salon).</summary>
        public static VenueCameraFraming ComputeFraming(VenueTier tier, RoomLayout room, float aspect, bool panelOpen)
        {
            return ComputeFraming(tier, new[] { room }, aspect, panelOpen);
        }

        /// <summary>Planlayıcı çıktısı: tek oda, çözülmüş stil; varsayılan ana salon kapısı.</summary>
        public static List<VenueGridKitPiece> PlanRoom(RoomLayout room, string styleId)
        {
            return VenueGridKitPlanner.Plan(room, styleId);
        }

        /// <summary>
        /// Planlayıcı çıktısı: tek oda, çözülmüş stil; kapı hücresi dışarıdan verilir
        /// (<c>VenueCrowdPlanner.BuildOpenings</c> + <c>VenueLayoutDefaults.TryGetEntrance</c>).
        /// <paramref name="door"/> null ise kapı segmenti çizilmez.
        /// </summary>
        public static List<VenueGridKitPiece> PlanRoom(RoomLayout room, string styleId, VenueOpeningPlan? door)
        {
            return VenueGridKitPlanner.Plan(room, styleId, door);
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (hi < lo) hi = lo;
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
