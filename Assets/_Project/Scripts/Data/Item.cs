using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>Eşya tanımı SO'su (ARCH §3.2). Alanlar ItemDefinitionData ile bire bir aynıdır.</summary>
    [CreateAssetMenu(fileName = "NewItem", menuName = "House Edge/Item")]
    public class Item : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public ItemCategory Category = ItemCategory.Game;
        public GameKind GameKind = GameKind.None;
        public int PriceStandard = 0;
        public int NightlyUpkeep = 0;
        public int WidthCells = 1;
        public int HeightCells = 1;
        public int Capacity = 0;
        public int Attraction = 0;
        public int Comfort = 0;
        public int Security = 0;
        public int Concealment = 0;
        public bool CanBreak = false;
        public bool IsMachine = false;
        public bool RequiresDealer = false;
        public float DurabilityLossPerNight = 4f;
        public float HandleFactor = 1.0f;
        public int HandleCapPerCustomer = 0;
        public int JackpotAmount = 0;
        public int MinTier = 1;
        public int Wave = 1;
        public ThemeKind Theme = ThemeKind.None;

        // Sunum alanlari (DTO'ya gitmez): kalite bazli "A" yonu sprite'lari
        // (D-25: diger yon ayni sprite'in flipX'i). Dosyalar
        // Assets/_Project/Art/Generated/Items/ altinda itm_<id>_<kalite>_a.png.
        public Sprite SpriteCheap;
        public Sprite SpriteStandard;
        public Sprite SpriteLuxury;

        /// <summary>Kaliteye gore "A" sprite'i; yoksa diger kalitelere duser.</summary>
        public Sprite GetSprite(ItemQuality quality)
        {
            Sprite wanted = quality == ItemQuality.Cheap ? SpriteCheap
                : quality == ItemQuality.Luxury ? SpriteLuxury : SpriteStandard;
            if (wanted != null) return wanted;
            if (SpriteStandard != null) return SpriteStandard;
            if (SpriteCheap != null) return SpriteCheap;
            return SpriteLuxury;
        }

        public ItemDefinitionData ToData()
        {
            return new ItemDefinitionData
            {
                Id = Id,
                DisplayNameEn = DisplayNameEn,
                Category = Category,
                GameKind = GameKind,
                PriceStandard = PriceStandard,
                NightlyUpkeep = NightlyUpkeep,
                WidthCells = WidthCells,
                HeightCells = HeightCells,
                Capacity = Capacity,
                Attraction = Attraction,
                Comfort = Comfort,
                Security = Security,
                Concealment = Concealment,
                CanBreak = CanBreak,
                IsMachine = IsMachine,
                RequiresDealer = RequiresDealer,
                DurabilityLossPerNight = DurabilityLossPerNight,
                HandleFactor = HandleFactor,
                HandleCapPerCustomer = HandleCapPerCustomer,
                JackpotAmount = JackpotAmount,
                MinTier = MinTier,
                Wave = Wave,
                Theme = Theme
            };
        }

        private void OnValidate()
        {
            WidthCells = Mathf.Max(1, WidthCells);
            HeightCells = Mathf.Max(1, HeightCells);
            PriceStandard = Mathf.Max(0, PriceStandard);
            NightlyUpkeep = Mathf.Max(0, NightlyUpkeep);
        }
    }
}
