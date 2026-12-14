using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Gece raporunda tek pasif (müdürlü) mekân satırı; rapor UI'sı (HC) bu veriyi çizer.</summary>
    public class PassiveVenueReportLine
    {
        public string VenueInstanceId = "";
        public string DisplayName = "";
        public VenueTier Tier = VenueTier.Tier1;
        public int NetCash = 0;
        public int HeatDelta = 0;

        /// <summary>İngilizce hazır satır (D-18): "Held venue 'Old Depot': +$120 net, +2 heat".</summary>
        public string LineTextEn = "";
    }

    /// <summary>
    /// Pasif mekânların gece raporu satır verisi. Kaynak: NightSimulator'ın mekânlara
    /// yazdığı LastPassiveNetCash / LastPassiveHeatDelta (son çalıştırılan gece).
    /// NightReport.PassiveVenues aynı gecenin sonuç listesini taşır; bu sağlayıcı
    /// durumdan okur, böylece rapor paneli yalnız GameState ile satırları kurabilir.
    /// </summary>
    public static class PassiveVenueReportLines
    {
        public static List<PassiveVenueReportLine> Build(GameState state)
        {
            var lines = new List<PassiveVenueReportLine>();
            if (state == null || state.Venues == null) return lines;
            foreach (VenueInstanceState venue in state.Venues)
            {
                if (venue == null || venue.Status != VenueStatus.Passive) continue;
                string name = !string.IsNullOrEmpty(venue.DisplayName) ? venue.DisplayName : venue.VenueDefinitionId;
                var line = new PassiveVenueReportLine();
                line.VenueInstanceId = venue.InstanceId ?? "";
                line.DisplayName = name ?? "";
                line.Tier = venue.Tier;
                line.NetCash = venue.LastPassiveNetCash;
                line.HeatDelta = venue.LastPassiveHeatDelta;
                line.LineTextEn = "Held venue '" + line.DisplayName + "' (tier " + (int)venue.Tier + "): "
                    + FormatSignedCash(line.NetCash) + " net, " + FormatSignedInt(line.HeatDelta) + " heat";
                lines.Add(line);
            }
            return lines;
        }

        /// <summary>NightReport.PassiveVenues (bu gece) ile durum satırlarını isimle birleştirir; isim yoksa kimlik yazılır.</summary>
        public static List<PassiveVenueReportLine> Build(GameState state, NightReport report)
        {
            List<PassiveVenueReportLine> lines = Build(state);
            if (report == null || report.PassiveVenues == null || lines.Count == 0) return lines;
            foreach (PassiveVenueResult result in report.PassiveVenues)
            {
                if (result == null) continue;
                foreach (PassiveVenueReportLine line in lines)
                {
                    if (line.VenueInstanceId == result.VenueInstanceId)
                    {
                        line.NetCash = result.NetCash;
                        line.HeatDelta = (int)System.Math.Round(result.HeatDelta);
                        line.LineTextEn = "Held venue '" + line.DisplayName + "' (tier " + (int)line.Tier + "): "
                            + FormatSignedCash(line.NetCash) + " net, " + FormatSignedInt(line.HeatDelta) + " heat";
                        break;
                    }
                }
            }
            return lines;
        }

        private static string FormatSignedCash(int amount)
        {
            if (amount > 0) return "+$" + amount;
            if (amount < 0) return "-$" + (-(long)amount);
            return "$0";
        }

        private static string FormatSignedInt(int value)
        {
            if (value > 0) return "+" + value;
            return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
