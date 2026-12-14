using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// İnşa fiyat hesapları. Kalite çarpanları BalanceConfigData'dan okunur
    /// (ucuz x0,6 / standart x1 / lüks x2). Eşya satış oranı MASTER'da %50'dir;
    /// BalanceConfigData'da karşılığı alan olmadığı için burada sabitlenir ve
    /// WP0 sözleşmesine alan eklenmesi PR notunda önerilir.
    /// </summary>
    public static class BuildPricing
    {
        public const float ItemSellRatio = 0.5f;

        public static int GetBuyPrice(ItemDefinitionData definition, ItemQuality quality, BalanceConfigData balance)
        {
            if (definition == null)
            {
                return 0;
            }

            float multiplier = 1.0f;
            if (balance != null)
            {
                switch (quality)
                {
                    case ItemQuality.Cheap:
                        multiplier = balance.QualityPriceMultiplierCheap;
                        break;
                    case ItemQuality.Luxury:
                        multiplier = balance.QualityPriceMultiplierLuxury;
                        break;
                    default:
                        multiplier = balance.QualityPriceMultiplierStandard;
                        break;
                }
            }

            return (int)Math.Round(definition.PriceStandard * multiplier);
        }

        /// <summary>Yerleştirilmiş bir eşyanın kalite ayarlı "bugünkü" değeri.</summary>
        public static int GetPlacementValue(ItemPlacementState placement, IContentCatalog catalog, BalanceConfigData balance)
        {
            if (placement == null || catalog == null)
            {
                return 0;
            }

            ItemDefinitionData definition;
            if (!catalog.TryGetItem(placement.ItemDefinitionId, out definition))
            {
                return 0;
            }

            return GetBuyPrice(definition, placement.Quality, balance);
        }

        /// <summary>Eşya satış geliri: değerin %50'si (MASTER).</summary>
        public static int GetSellValue(ItemPlacementState placement, IContentCatalog catalog, BalanceConfigData balance)
        {
            return (int)Math.Round(GetPlacementValue(placement, catalog, balance) * ItemSellRatio);
        }
    }
}
