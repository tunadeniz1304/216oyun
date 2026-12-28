using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Kasanın payı müşteriye fazla geldiği gece, rapor en çok kızdıran oyunun adını yazar (#1130).
    public class HarshTable : GameSystem
    {
        public const string Edge = "High house edge";
        /// Dönüş ekranı ilk notu gösterir: ödenmeyen maaş ve borç önce yazılsın diye en sonda çalışır.
        public override int Order => 90;

        /// Oyunun adı: "Street craps table" değil "Street craps".
        static string Name(string type) => Lang.T(Catalog.Get(type).name).Replace(" table", "");
        public static string Text(string type) => $"Guests found {Name(type)} too harsh.";

        /// Oynayanların keyfini toplamda en çok düşüren oyun. Hiçbiri düşürmediyse null. Kulübün kiraladığı masada müşteri oynamaz, sayılmaz.
        public static string Worst(IEnumerable<GameTable> tables)
        {
            var worst = tables.Where(t => t.hands > 0).GroupBy(t => t.type).Select(x => (type: x.Key, mood: x.Sum(t => t.edgeMood))).OrderBy(x => x.mood).FirstOrDefault();
            return worst.mood < 0 ? worst.type : null;
        }

        /// Salonun ortalaması müşterinin kabul ettiğinden sert mi? Güven zaten sıfırsa raporda satırı çıkmaz, o yüzden ellerden de bakılır.
        static bool Harsh(NightSim sim, NightReport report)
        {
            int hands = sim.Plan.tables.Sum(t => t.hands);
            return hands > 0 && Math.Round(sim.TrustSum / hands * NightNumbers.TrustPerPoint, 1) < 0 || report.lines.Exists(l => l.why == Edge);
        }

        public override void NightEnd(NightReport report)
        {
            if (G.Find<NightShift>()?.Sim is { } sim && Harsh(sim, report) && Worst(sim.Plan.tables) is { } type) report.notes.Add(Text(type));
        }

        public override void Dev(DevMenu m) => m.Row("Harshest game tonight", () => G.Find<NightShift>()?.Sim is { } sim && Worst(sim.Plan.tables) is { } type ? Name(type) : "-");
    }
}
