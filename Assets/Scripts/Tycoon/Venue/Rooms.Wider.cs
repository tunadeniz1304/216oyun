using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salonu genişletme (#449): kumarhanede bir kez. Salon sokaktan uzak uçtan uzar; kapı, sokak, eşyalar ve odalar birbirine göre yerinde kalır.
    /// Dünyanın sıfırı salonun ortasıdır. O yüzden uzayan salonda her şey yarım boy sola yazılır, ekranda ise yalnız sağdaki duvar uzaklaşmış görünür.
    public partial class Rooms
    {
        /// Fiyat #650'de indirildi: ortanca oyuncunun son kasası da yetsin; kaç metre uzar (tam sayı: zemin kareleri kaymasın).
        public const int WiderPrice = 60000, WiderVenue = 3;
        public const float WiderBy = 6;
        /// LayoutData.works'teki adı. Kasadan çıkan paranın adı ve kartın başlığı da budur.
        const string WiderKey = "Wider";
        public const string WiderName = "Wider hall";

        public static bool SellsWider => Hall != null && Tier == WiderVenue;
        public static bool IsWide => Hall != null && Hall.works.Contains(WiderKey);

        bool askedWider;
        public bool AskedWider => askedWider;

        /// Salon neden genişletilemiyor? Genişletilebiliyorsa null.
        public string WhyNotWider()
        {
            if (!SellsWider) return "Not for sale here";
            if (IsWide) return "Already yours";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (G.Cash < WiderPrice) return $"{Lang.Money(WiderPrice - G.Cash)} short";
            return FarWallFree(Hall) ? null : "Take down what hangs on the far wall of the last room";
        }

        /// Uçtaki oda dış duvarını kaybeder: orada asılı bir şey varsa havada kalırdı.
        static bool FarWallFree(LayoutData l) => !l.items.Exists(i => i.host == -2 && i.u > l.room.d / 2);

        /// İlk basış sorar, ikincisi alır. true: alındı.
        public bool PressWider()
        {
            bool sure = askedWider;
            Forget();
            if (WhyNotWider() != null) return false;
            if (sure) return BuyWider();
            askedWider = true;
            return false;
        }

        public bool BuyWider()
        {
            if (WhyNotWider() != null) return false;
            Data.Add(WiderKey, WiderPrice);
            G.Add(Stat.Cash, -WiderPrice, WiderName);
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            if (World.I && World.I.data == Hall)
            {
                Litter.Clear();
                World.I.Extend(Widen, FarWallFree);
                if (Crowd.I) Crowd.I.Clear(); // gündüz salonda gezen personel eski yerinde kalmasın, hemen yeniden gelir
                if (IsoCamera.I) IsoCamera.I.Frame();
            }
            else Widen(Hall);
            G.Find<Goals>()?.Look();
            return true;
        }

        static void Widen(LayoutData l)
        {
            const float half = WiderBy / 2;
            var h = HallPlan.Hall(l);

            // boyalı parçalar yerlerinde kalsın: uzayan duvarın parçaları yeniden bölünür, herkes altındaki eski rengi alır
            static bool Long(string room, int wall) => room == "" && wall is 0 or 2;
            var old = new List<(int wall, float x, float width, int color)>();
            foreach (var s in Decor.Walls(l))
                if (Long(s.room, s.wall) && l.paints.Find(p => p.room == "" && p.wall == s.wall && p.i == s.i) is { } p) old.Add((s.wall, s.at.x - half, s.width, p.color));
            l.paints.RemoveAll(p => p.room == "" && p.wall is 0 or 2);

            foreach (var z in l.rooms)
            {
                // uçtaki odanın dış duvarı iç duvar olur, boyasının adresi de değişir (Decor.Walls, RoomOrder.Apply ile aynı)
                if (HallPlan.Of(z).xMax > h.xMax - .01f)
                    foreach (var p in l.paints) if (p.room == z.room && p.wall == 1) { p.wall = 11; p.i = Mathf.RoundToInt(z.d / 2) - 1 - p.i; }
                z.x -= half;
                z.door -= half;
            }
            foreach (var d in l.items)
            {
                if (Catalog.Get(d.type) is not { wall: true }) d.x -= half;
                else if (d.host == -1) d.u -= half;
                else if (d.host == -3) d.u += half; // ön duvarın ekseni ters
            }

            l.room.w += WiderBy;
            l.works.Add(WiderKey);
            foreach (var s in Decor.Walls(l))
                if (Long(s.room, s.wall) && old.Any(o => o.wall == s.wall && Mathf.Abs(o.x - s.at.x) <= o.width / 2))
                    l.paints.Add(new WallPaint { wall = s.wall, i = s.i, color = old.First(o => o.wall == s.wall && Mathf.Abs(o.x - s.at.x) <= o.width / 2).color });
        }
    }
}
