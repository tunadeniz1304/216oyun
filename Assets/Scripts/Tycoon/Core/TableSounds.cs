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
            ["rattle"] = (.36f, false), ["dice"] = (.52f, true), ["wheel"] = (.48f, true), ["hop"] = (.5f, false), ["clack"] = (.5f, true), ["chips"] = (.34f, false), ["peg"] = (.3f, false), ["derbybell"] = (.42f, true),
            // yeni oyunların imza sesleri (#1173)
            ["tombala"] = (.44f, true), ["bingo"] = (.46f, true), ["coinpusher"] = (.44f, true), ["crapsdice"] = (.52f, true), ["sicbodice"] = (.5f, true),
        };
        public static IEnumerable<string> All => rules.Keys;
        public static bool Main(string sound) => rules.TryGetValue(sound, out var r) && r.main;

        /// Oyunun uzaktan da tanındığı ses. Masası olmayan oyunda null.
        public static string Of(string game) => game switch
        {
            "hilo" or "blackjack" => "flip", "poker" => "card", "barbut" => "dice", "roulette" => "wheel", "fortune" => "clack", _ => GamePacks.Of(game) is { HasScreen: false } pack ? pack.HandSound : null
        };

        /// Bu yakınlık ve altındaki uzak masalar duyulmaz.
        public const float FarFloor = .10f;
        /// Odak dışı masalar en yakın komşuda bile odak masasının gerisinde kalır.
        public const float FarCap = .72f;
        /// Uzaktaki masanın sesi mesafeye göre ne kadar kısılır.
        public static float FarScale(float proximity) =>
            proximity <= FarFloor ? 0 : FarCap * Mathf.Lerp(.25f, 1f, Mathf.InverseLerp(FarFloor, 1f, Mathf.Clamp01(proximity)));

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
        /// Kulağın dinlediği rulet topu ve duyulan sıçrayışları.
        RouletteBall ball; int hops;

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
            // topun son sıçrayışı yalnız kulağın masasında duyulur (#820); yeni dinlenen masanın eskisi sayılmaz
            var heard = Ear ? Ear.Ball : null;
            if (heard != ball) (ball, hops) = (heard, heard?.Hops ?? 0);
            else if (ball != null && ball.Hops != hops) { hops = ball.Hops; Heard(Ear, "hop", 1); }
        }

        /// Yakın çekimde masanın sesi bu kadar öne çıkar (#923).
        public const float FrontLoud = 1.4f;
        /// Kamera balinanın masasına vardı: kazanılan fişler. Makinede fiş yoktur.
        public void Front(PlacedItem table)
        {
            if (table && table.Bets != null && !quiet()) close("chips", table.transform.position, rules["chips"].loud * FrontLoud, 1);
        }

        void Heard(PlacedItem table, string sound, float pitch)
        {
            if (!table || quiet()) return;
            bool known = rules.TryGetValue(sound, out var r);
            if (GamePacks.Of(table.data?.type) is { } pack && (r.main || sound == pack.HandSound))
            {
                sound = pack.HandSound;
                r = (.42f, true);
            }
            else if (!known) return;
            r.loud *= MoveFeel.Sound(ClosingSound.Tables) * MoveFeel.Body(sound); pitch *= MoveFeel.Pitch(sound); // sessiz saatte yumuşar, limit yükselince toklaşır (#919)
            r.loud *= ClosingLights.Sound(ClosingSound.Tables); // kapanışta masalar makinelerden sonra susar
            if (table == Ear) close(sound, table.transform.position, r.loud, pitch);
            else if (r.main) { float scale = FarScale(near(table.transform.position)); if (scale > 0) far(sound, table.transform.position, r.loud * scale, pitch); }
        }
    }
}
