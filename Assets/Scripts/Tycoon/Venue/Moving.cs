using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Taşınmanın sayıları. KARARLAR "Sıradaki mekânın şartları": itibar 10 düşer. MASTER "Isı": yeni adres ısıyı yarıya indirir.
    public static class MoveNumbers
    {
        public const int Reputation = 10;
        public const float HeatLeft = .5f;
        /// Kutudaki eşyanın nakliyesi (#985): fiyatının bu kadarı. Bot ölçümünde %25 kutulamakla kutulamamayı eşitliyor, %50 taşımayı zarar yapıyor.
        public const float Carry = .25f;
        public static int CarryCost(Game g)
        {
            float sum = 0;
            if (g.Venue is { } v) foreach (var d in v.hall.box) sum += Economy.Price(d);
            return Mathf.RoundToInt(sum * Carry);
        }
        /// Mekânın bedeli ve nakliye birlikte.
        public static int CostOf(Game g, VenueDef to) => to.price + CarryCost(g);
        /// Taşınınca itibar ve ısı kaç olur? Taşınma ekranı da bunu gösterir.
        public static float ReputationAfter(float now) => Mathf.Max(0, now - Reputation);
        public static float HeatAfter(float now) => now * HeatLeft;
        /// Taşınınca kasada kalan ve orada bir baskın rüşvetinin tutacağı (#742): kasasını boşaltan, ilk baskında oyunu kaybedebilir.
        /// sale: eski mekân satılıyorsa taşınınca gelecek para (#1140).
        public static string BribeLine(Game g, VenueDef to, int sale = 0)
        {
            int left = g.Cash - CostOf(g, to) + sale, bribe = PoliceNumbers.Bribe(to.tier, HeatAfter(g.Get(Stat.Heat)));
            return $"After moving you will have {Lang.Money(left)}. A raid bribe there costs {Lang.Money(bribe)}.";
        }
        public static bool BribeShort(Game g, VenueDef to, int sale = 0) => g.Cash - CostOf(g, to) + sale < PoliceNumbers.Bribe(to.tier, HeatAfter(g.Get(Stat.Heat)));
    }

    /// Bir mekândan ötekine geçiş, her mekân için ortak: itibar ve ısı, arkada kalan mekânların listesi, açılış gecesi.
    /// Şartları ve satın almayı CityMap, kimin geleceğini Staff, ara sahneyi VenueIntro bilir. Yeni mekân eklerken burası değişmez.
    public class Moving : GameSystem
    {
        /// Arkada kalan mekânlar, ilk alınandan başlayarak. Salonu olduğu gibi durur; OldVenues işletir ya da satar (#333).
        public static IReadOnlyList<VenueData> Past => Game.I?.Core.past ?? (IReadOnlyList<VenueData>)Array.Empty<VenueData>();
        /// Arkada kalan o mekân. Hiç alınmadıysa, içinde oturuluyorsa ya da eski kayıtta saklanmadıysa null.
        public static VenueData PastOf(int tier) { foreach (var v in Past) if (v.tier == tier) return v; return null; }

        /// Bu gece, bu mekânın ilk gecesi mi? Kapılar açılınca doğru olur, sabaha kadar öyle kalır (#340).
        public static bool OpeningNight => Game.I?.Venue is { } v && v.opened == Game.I.Night;

        // ---------- akış ----------
        public override void MovingOut(VenueData old)
        {
            G.Find<Rivals>()?.RefundCampaign();
            float rep = G.Get(Stat.Reputation), heat = G.Get(Stat.Heat);
            G.Set(Stat.Reputation, MoveNumbers.ReputationAfter(rep), "New in this part of town");
            G.Set(Stat.Heat, MoveNumbers.HeatAfter(heat), "New address");
        }

        /// Bu sistemden önceki kayıt: ne zaman girildiği bilinmiyor, açılış gecesi geçmiş sayılır.
        public override void Loaded()
        {
            if (G.Venue is not { } v) return;
            if (v.moved == 0) v.moved = v.opened = v.tier == 1 ? 1 : G.Night;
            ClubVenue.Upgrade(v);
            CasinoVenue.Upgrade(v);
        }

        public override void NightStart()
        {
            if (G.Venue is not { opened: 0 } v) return;
            v.opened = G.Night; // açılış sahnesi buna bakar (Moments)
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            if ((G.Venue?.tier ?? 0) < 2) m.Button("Move to the nightclub", () => { m.Toggle(); if (Jump(2) is { } why) Hud.I.Toast(why); });
            if (G.Venue?.tier == 2) m.Button("Furnish the club for 60 guests", () => { if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; } if (ClubVenue.Furnish(G) is var left && left > 0) Hud.I.Toast($"No room for {left} of them"); });
            if ((G.Venue?.tier ?? 0) < 3) m.Button("Move to the casino", () => { m.Toggle(); if (Jump(3) is { } why) Hud.I.Toast(why); });
            if (G.Venue?.tier == 3) m.Button("Furnish the casino", () => { if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; } if (CasinoVenue.Furnish(G) is var left && left > 0) Hud.I.Toast($"No room for {left} of them"); });
            foreach (var v in Past) m.Row("Old: " + v.name, () => $"{v.hall.items.Count} items, {v.people.Count} people");
            m.Row("Frame", () => $"{Lang.Dec(frame, "0.0")} ms, {(Crowd.I ? Crowd.I.all.Count : 0)} people");
        }
        float frame;
        /// F1'deki kare süresi: kalabalık gecede hız böyle okunur (#337).
        public override void Tick(float dt) => frame = Mathf.Lerp(frame, Time.unscaledDeltaTime * 1000, .05f);

        /// F1 menüsü: şartları tamamlaya tamamlaya o mekâna kadar taşınır, bütün personel gelir. Olmadıysa nedeni.
        public string Jump(int tier)
        {
            var map = G.Find<CityMap>();
            if (G.Phase == Phase.Report) G.NextDay();
            if (G.Phase is not (Phase.Day or Phase.Map)) return "Only by day";
            if (G.Phase == Phase.Day && !map.Open()) return "Answer the card first";
            G.Find<FirstNight>()?.Again(false);
            while ((G.Venue?.tier ?? 0) < tier)
            {
                if (G.Phase == Phase.Day) G.OpenMap();
                G.Find<Goals>()?.ReadyForNext();
                if (Demo.Locks((G.Venue?.tier ?? 0) + 1)) return Demo.EndTitle;
                if (!map.Buy(VenueDefs.Of((G.Venue?.tier ?? 0) + 1), G.Find<Staff>()?.All)) return "Not enough cash";
            }
            G.Find<HouseWay>()?.Skip();
            G.Find<FirstNight>()?.EndTour(); // rehberi isteyen onu FirstNight düğmesinden açar
            G.Add(Stat.Cash, 5000, "Dev menu");
            return null;
        }
    }
}
