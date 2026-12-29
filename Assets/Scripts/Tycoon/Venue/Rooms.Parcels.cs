using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Binanın büyüdüğü üç yer (#684). Sırası kartların sırasıdır. Shop salonu uzatır (Rooms.Wider.cs), öbür ikisi bütün odaları 2'şer metre derinleştirir.
    public enum Parcel { Deeper, Yard, Shop }

    public class ParcelDef
    {
        public Parcel kind;
        /// name: kartın başlığı ve kasadan çıkan paranın adı. key: LayoutData.works'teki adı.
        public string name, key;
        /// 1., 2. ve 3. mekânda bedeli ve gecelik kirası.
        public int[] price, rent;
    }

    public partial class Rooms
    {
        /// Öneri: bedeller gecelik kârın birkaç katı, bir odanınkine yakın (docs/DENGE.md). Komşu dükkânın kumarhanedeki bedeli #650'nin sayısıdır.
        public static readonly ParcelDef[] Parcels =
        {
            new() { kind = Parcel.Deeper, name = "Deeper rooms", key = HallPlan.DeeperKey, price = new[] { 1200, 6000, 24000 }, rent = new[] { 15, 90, 300 } },
            new() { kind = Parcel.Yard, name = "Back yard", key = HallPlan.YardKey, price = new[] { 2000, 10000, 40000 }, rent = new[] { 25, 150, 500 } },
            new() { kind = Parcel.Shop, name = WiderName, key = WiderKey, price = new[] { 2500, 14000, WiderPrice }, rent = new[] { 30, 180, 600 } },
        };
        public static ParcelDef ParcelOf(Parcel p) => Array.Find(Parcels, x => x.kind == p);
        static int At(int[] byTier, int tier) => byTier[Mathf.Clamp(tier, 1, byTier.Length) - 1];
        public static int PriceOf(ParcelDef p, int tier) => At(p.price, tier);
        public static int RentOf(ParcelDef p, int tier) => At(p.rent, tier);
        public static bool Owns(Parcel p) => Hall != null && Hall.works.Contains(ParcelOf(p).key);

        /// Parsellerin gecelik kirası; eski mekân için de sorulur. Kirası olmadan genişletilmiş eski salon kira ödemez.
        public static int ParcelRent(LayoutData l, int tier)
        {
            int sum = 0;
            foreach (var p in Parcels) if (l.works.Contains(p.kind == Parcel.Shop ? WiderRentKey : p.key)) sum += RentOf(p, tier);
            return sum;
        }

        Parcel? askedParcel;
        public bool Asked(Parcel p) => p == Parcel.Shop ? askedWider : askedParcel == p;

        /// Parsel neden alınamıyor? Alınabiliyorsa null.
        public string WhyNot(Parcel p)
        {
            if (p == Parcel.Shop) return WhyNotWider();
            if (Hall == null || Tier == 0) return "Not for sale here";
            if (Owns(p)) return "Already yours";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (Hall.rooms.Count == 0) return "Buy a room first";
            if (p == Parcel.Yard && !Owns(Parcel.Deeper)) return "Buy deeper rooms first";
            int price = PriceOf(ParcelOf(p), Tier);
            if (G.Cash < price) return $"{Lang.Money(price - G.Cash)} short";
            return Blocked(Hall) is { } room ? $"Clear the outer wall of the {InText(room)}" : null;
        }

        /// İlk basış sorar, ikincisi alır. true: alındı.
        public bool Press(Parcel p)
        {
            if (p == Parcel.Shop) return PressWider();
            bool sure = Asked(p);
            Forget();
            if (WhyNot(p) != null) return false;
            if (sure) return Buy(p);
            askedParcel = p;
            return false;
        }

        public bool Buy(Parcel p)
        {
            if (p == Parcel.Shop) return BuyWider();
            if (WhyNot(p) != null) return false;
            var def = ParcelOf(p);
            int price = PriceOf(def, Tier);
            Data.Add(def.key, price);
            G.Add(Stat.Cash, -price, def.name);
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            if (World.I && World.I.data == Hall)
            {
                World.I.Extend(l => Deepen(l, def.key), l => Blocked(l, false) == null);
                if (IsoCamera.I) IsoCamera.I.Frame();
            }
            else Deepen(Hall, def.key);
            G.Find<Goals>()?.Look();
            return true;
        }

        /// Odalar bu kadar derinleşir, metre. Çift sayı: zemin kareleri ve duvar parçaları kaymaz.
        public const int DeeperBy = 2;

        /// Bütün odaların dış duvarı uzaklaşır. Kapılar, eşyalar ve salon yerinde kalır; dış duvarda asılı olan duvarla gider.
        static void Deepen(LayoutData l, string key)
        {
            l.works.Add(key);
            var h = HallPlan.Hall(l);
            foreach (var zone in l.rooms)
            {
                if (HallPlan.Spread(l) && HallPlan.HasShop(zone)) continue; // kahvehane hep küçüktür
                var z = HallPlan.Plain(zone); // kareler ve boya odanın kendi yönünden sayılır (#986)
                bool inner = !HallPlan.Spread(l) && HallPlan.Of(z).xMin > h.xMin + .01f;
                // Kareler ve dış duvardan sayılan parçalar bir ileri kayar, yeni açılan yer en dıştakinin rengini alır (Decor.Grid, Decor.Walls).
                foreach (var t in l.tiles.FindAll(t => t.room == z.room))
                {
                    int was = t.z;
                    t.z += DeeperBy;
                    if (was == 0) for (int i = 0; i < DeeperBy; i++) l.tiles.Add(new FloorTile { room = t.room, x = t.x, z = i, floor = t.floor });
                }
                int last = Mathf.RoundToInt(z.d / 2) - 1;
                foreach (var p in l.paints.FindAll(p => p.room == z.room))
                {
                    if (p.wall is 11 or 13 || p.wall == 3 && !inner && !HallPlan.HasShop(z))
                    {
                        if (p.i++ == 0) l.paints.Add(new WallPaint { room = p.room, wall = p.wall, i = 0, color = p.color });
                    }
                    else if (p.wall == 1 && p.i == last) l.paints.Add(new WallPaint { room = p.room, wall = 1, i = last + 1, color = p.color }); // bu duvar salondan dışarı sayılır
                }
                z.d += DeeperBy;
                z.z -= DeeperBy / 2f;
                if (zone.edge == HallPlan.AtFront) continue;
                var turned = HallPlan.Turned(z, zone.edge);
                (zone.x, zone.z, zone.w, zone.d) = (turned.x, turned.z, turned.w, turned.d);
            }
        }

        /// Dış duvarla birlikte kayan sabit parçaların ya da vitrinin üstüne eşyası düşecek ilk oda; yoksa null. before: l daha derinleşmedi.
        static RoomKind? Blocked(LayoutData l, bool before = true)
        {
            if (before)
            {
                l = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(l));
                Deepen(l, "");
            }
            foreach (var i in l.items)
            {
                if (Catalog.Get(i.type) is not { } def) continue;
                if (def.wall)
                {
                    float half = World.WallHalf(i).x - .02f;
                    if (i.host == -4 && i.u < -l.room.d / 2 && !HallPlan.Spans(l, 3).Exists(s => i.u - half >= s.a && i.u + half <= s.b)) return RoomKind.Front;
                    continue;
                }
                if (!HallPlan.OnFixture(l, PlacedItem.FootprintOf(i, Catalog.Build(i)))) continue;
                foreach (var z in l.rooms) if (HallPlan.Of(z).Contains(new Vector2(i.x, i.z)) && RoomDefs.Of(z) is { } r) return r.kind;
            }
            return null;
        }
    }
}
