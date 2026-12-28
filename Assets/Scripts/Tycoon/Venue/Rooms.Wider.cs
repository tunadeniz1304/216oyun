using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salonu yandaki dükkâna uzatma (#449, her mekânda #684): mekân başına bir kez. Salon sokaktan uzak uçtan uzar; kapı, sokak, eşyalar ve odalar birbirine göre yerinde kalır.
    /// Dünyanın sıfırı salonun ortasıdır. O yüzden uzayan salonda her şey yarım boy sola yazılır, ekranda ise yalnız sağdaki duvar uzaklaşmış görünür.
    public partial class Rooms
    {
        /// Kumarhanedeki bedel ve uzunluk. Fiyat #650'de indirildi: ortanca oyuncunun son kasası da yetsin. Öteki mekânların bedeli Parcels'ta.
        public const int WiderPrice = 60000;
        public const float WiderBy = 6;
        /// Kaç metre uzar. Çift sayı: yarısı da tam olsun, zemin kareleri kaymasın. Arka oda 9 m, 6 m eklemek onu kulüpten geniş gösterirdi.
        public static float WiderByOf(int tier) => tier == 1 ? 4 : WiderBy;
        /// LayoutData.works'teki adı. Kasadan çıkan paranın adı ve kartın başlığı da budur.
        const string WiderKey = "Wider";
        public const string WiderName = "Shop next door", OldWiderName = "Wider hall";
        /// #684'ten beri alınan genişlemenin kirası vardır. Önce alınmış olanda bu ad yoktur, kirasız kalır.
        const string WiderRentKey = "WiderRent";

        public static bool SellsWider => Hall != null && Tier > 0;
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
            int price = PriceOf(ParcelOf(Parcel.Shop), Tier);
            if (G.Cash < price) return $"{Lang.Money(price - G.Cash)} short";
            return FarWallFree(Hall) ? null : "Take down what hangs on the far wall of the last room";
        }

        /// Uçtaki oda dış duvarını kaybeder: orada asılı bir şey varsa havada kalırdı. 1. mekânda oda kendi duvarını korur (#986).
        static bool FarWallFree(LayoutData l) => HallPlan.Spread(l) || !l.items.Exists(i => i.host == -2 && i.u > l.room.d / 2);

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
            int price = PriceOf(ParcelOf(Parcel.Shop), Tier);
            float by = WiderByOf(Tier);
            Data.Add(WiderKey, price);
            G.Add(Stat.Cash, -price, WiderName);
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            if (World.I && World.I.data == Hall)
            {
                Litter.Clear();
                World.I.Extend(l => Widen(l, by), FarWallFree);
                if (Crowd.I) Crowd.I.Clear(); // gündüz salonda gezen personel eski yerinde kalmasın, hemen yeniden gelir
                if (IsoCamera.I) IsoCamera.I.Frame();
            }
            else Widen(Hall, by);
            G.Find<Goals>()?.Look();
            return true;
        }

        static void Widen(LayoutData l, float by)
        {
            float half = by / 2;
            var h = HallPlan.Hall(l);

            // boyalı parçalar yerlerinde kalsın: uzayan duvarın parçaları yeniden bölünür, herkes altındaki eski rengi alır
            bool Long(string room, int wall) => room == "" && wall is 0 or 2;
            var old = new List<(int wall, float x, float width, int color)>();
            foreach (var s in Decor.Walls(l))
                if (Long(s.room, s.wall) && l.paints.Find(p => p.room == "" && p.wall == s.wall && p.i == s.i) is { } p) old.Add((s.wall, s.at.x - half, s.width, p.color));
            l.paints.RemoveAll(p => p.room == "" && p.wall is 0 or 2);

            foreach (var z in l.rooms)
            {
                if (z.edge == HallPlan.AtRight) { z.x += half; continue; } // uzaklaşan duvarla gider
                // uçtaki odanın dış duvarı iç duvar olur, boyasının adresi de değişir (Decor.Walls, RoomOrder.Apply ile aynı)
                if (!HallPlan.Spread(l) && HallPlan.Of(z).xMax > h.xMax - .01f)
                    foreach (var p in l.paints) if (p.room == z.room && p.wall == 1) { p.wall = 11; p.i = Mathf.RoundToInt(z.d / 2) - 1 - p.i; }
                z.x -= half;
                if (z.edge != HallPlan.AtLeft) z.door -= half;
            }
            foreach (var d in l.items)
            {
                bool wall = Catalog.Get(d.type) is { wall: true };
                // sağ kenardaki odanın içi duvarla birlikte uzaklaşır
                float by2 = (wall ? d.host == -1 ? d.u : d.host == -3 ? -d.u : 0 : d.x) > h.xMax ? half : -half;
                if (!wall) d.x += by2;
                else if (d.host == -1) d.u += by2;
                else if (d.host == -3) d.u -= by2; // ön duvarın ekseni ters
            }

            l.room.w += by;
            l.works.Add(WiderKey);
            l.works.Add(WiderRentKey);
            foreach (var s in Decor.Walls(l))
                if (Long(s.room, s.wall) && old.Any(o => o.wall == s.wall && Mathf.Abs(o.x - s.at.x) <= o.width / 2))
                    l.paints.Add(new WallPaint { wall = s.wall, i = s.i, color = old.First(o => o.wall == s.wall && Mathf.Abs(o.x - s.at.x) <= o.width / 2).color });
        }
    }
}
