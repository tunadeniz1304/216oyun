using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masaların sesi (#695): kart dağıtılırken, açılırken, zar sekerken, top dönerken, tam o anda. Anları masa söyler (TableBets.Sounded), hesap değil.
    /// Kulak bir masadadır: kameraya en yakın masanın her küçük sesi, ötekilerin yalnız ana sesi duyulur. Yoksa kalabalıkta hepsi birbirine karışır.
    public sealed class TableSounds
    {
        /// Sesin yüksekliği. main: uzaktaki masadan da duyulur, oyun ondan tanınır.
        static readonly Dictionary<string, (float loud, bool main)> rules = new()
        {
            // kartlar: toplanır, dağıtılır, tek kart açılır, ortaya üç kart gelir, eller açılır
            ["gather"] = (.26f, false), ["deal"] = (.32f, false), ["flip"] = (.42f, true), ["card"] = (.46f, true), ["show"] = (.4f, false),
            // zarlar, rulet topu, çarkıfelek, fişler
            ["rattle"] = (.36f, false), ["dice"] = (.52f, true), ["wheel"] = (.48f, true), ["clack"] = (.5f, true), ["chips"] = (.34f, false),
        };
        public static IEnumerable<string> All => rules.Keys;
        public static bool Main(string sound) => rules.TryGetValue(sound, out var r) && r.main;

        /// Oyunun uzaktan da tanındığı ses. Masası olmayan oyunda null.
        public static string Of(string game) => game switch
        {
            "hilo" or "blackjack" => "flip", "poker" => "card", "barbut" => "dice", "roulette" => "wheel", "fortune" => "clack", _ => null
        };

        /// Kulak, yanındaki masa bu kadar daha yakın olmadan yer değiştirmez.
        const float Stay = .12f;

        public Func<Vector3, float> near = Sfx.Near;
        /// Kulağın masası: tam o anda çalar. Öteki masalar: sırası gelirse çalar (Sfx.At).
        public Action<string, Vector3, float, float> close = (sound, at, loud, pitch) => Sfx.Now(sound, at, loud, pitch);
        public Action<string, Vector3, float, float> far = (sound, at, loud, pitch) => Sfx.At(sound, at, loud, pitch);
        /// Atlanan gecede masalar susar.
        public Func<bool> quiet = () => false;

        /// Kulağın olduğu masa.
        public PlacedItem Ear { get; private set; }

        /// Her kare: yeni masaları dinlemeye başlar, kulağı en yakın masaya koyar.
        public void Step(IEnumerable<PlacedItem> items)
        {
            PlacedItem best = null;
            float most = 0, mine = 0;
            foreach (var p in items)
            {
                if (!p || p.Bets is not { } bets) continue;
                if (bets.Sounded == null) { var table = p; bets.Sounded = (sound, pitch) => Heard(table, sound, pitch); }
                float d = near(p.transform.position);
                if (p == Ear) mine = d;
                if (d > most) (best, most) = (p, d);
            }
            if (!Ear || mine <= 0 || most > mine + Stay) Ear = best;
        }

        void Heard(PlacedItem table, string sound, float pitch)
        {
            if (!table || quiet() || !rules.TryGetValue(sound, out var r)) return;
            if (table == Ear) close(sound, table.transform.position, r.loud, pitch);
            else if (r.main) far(sound, table.transform.position, r.loud, pitch);
        }
    }
}
