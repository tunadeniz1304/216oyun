using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Odayla birlikte gelen, taşınamayan parçalar nerede duruyor? Kaydedilmez, odanın ölçüsünden ve kapısının yerinden hesaplanır.
    /// Yürüme, yerleştirme ve çizim (RoomParts) aynı yere bakar. solid false: üstünden yürünür ama üstüne eşya konmaz.
    public static class RoomFixtures
    {
        const float Leaf = 1.02f;

        public static bool Is(this RoomZone z, RoomKind kind) => z.room == kind.ToString();

        /// Tuvaletin zemini ve duvarı mekâna göre (#554): arka odada eski desenli karo, kulüpte damalı ve siyah, kumarhanede siyah mermer ve fildişi.
        static readonly RoomDef[] Washrooms =
        {
            new() { kind = RoomKind.Toilet, floor = 6, paint = Pal.WallCream, wood = Pal.WoodMid },
            new() { kind = RoomKind.Toilet, floor = 5, paint = Pal.WallMidnight, wood = Pal.WoodBlack },
            new() { kind = RoomKind.Toilet, floor = 9, paint = Pal.WallIvory, wood = Pal.WoodDark },
        };
        /// VIP odanın sabit mobilya, perde, direk ve lamba renkleri (#691).
        /// Kulüp: mor-siyah-çelik/neon; kumarhane: kırmızı-altın-fildişi/sıcak ışık.
        public readonly struct VipPalette
        {
            public readonly Pal fabric, fabricDark, body, accent, top, metal, metalBright, glow, pillow, tray;
            public VipPalette(Pal fabric, Pal fabricDark, Pal body, Pal accent, Pal top, Pal metal, Pal metalBright, Pal glow, Pal pillow, Pal tray) =>
                (this.fabric, this.fabricDark, this.body, this.accent, this.top, this.metal, this.metalBright, this.glow, this.pillow, this.tray) =
                (fabric, fabricDark, body, accent, top, metal, metalBright, glow, pillow, tray);
        }

        public static VipPalette VipLook(int look) => look == ClubVenue.Look
            ? new VipPalette(Pal.Purple, Pal.WallViolet, Pal.WoodBlack, Pal.WallMagenta, Pal.Black, Pal.Steel, Pal.SteelBright, Pal.GlowPurple, Pal.Pink, Pal.Steel)
            : new VipPalette(Pal.Red, Pal.RedDark, Pal.WoodRed, Pal.WallVelvet, Pal.WallIvory, Pal.Gold, Pal.Gold, Pal.GlowWarm, Pal.Gold, Pal.Gold);

        /// VIP odanın zemini ve duvarı mekâna göre (#691): kulüpte erik halı, mor duvar ve siyah ahşap; kumarhanede kumarhane halısı, fildişi duvar ve kızıl ahşap.
        static readonly RoomDef VipClub = new() { kind = RoomKind.Vip, floor = 0, paint = Pal.WallViolet, wood = Pal.WoodBlack };
        static readonly RoomDef VipCasino = new() { kind = RoomKind.Vip, floor = 11, paint = Pal.WallIvory, wood = Pal.WoodRed };

        /// Odanın o mekândaki görünüşü. Yalnız floor, paint ve wood okunur.
        public static RoomDef Dressed(RoomDef def, int look)
        {
            if (def?.kind == RoomKind.Toilet && look >= 1 && look <= Washrooms.Length) return Washrooms[look - 1];
            if (def?.kind == RoomKind.Vip) return look == ClubVenue.Look ? VipClub : look == CasinoVenue.Look ? VipCasino : def;
            return def;
        }

        public static Rect TeaCounter(RoomZone plain) => new(HallPlan.Of(plain).xMin + .03f, plain.z - .68f, .42f, 1.36f);
        public static IEnumerable<(Rect area, bool solid)> Of(RoomZone z)
        {
            if (z.edge == HallPlan.AtLeft) yield return (HallPlan.Out(z.edge, TeaCounter(HallPlan.Plain(z))), true);
            else if (z.Is(RoomKind.Vault))
            {
                yield return (Boxes(z), true);
                yield return (DoorLeaf(z, .16f), true);
                if (CountingTable(z) is { } table) yield return (table, true);
                yield return (Around(Camera(z), .1f), false);
            }
            else if (z.Is(RoomKind.SecretEntrance))
            {
                yield return (Hatch(z), false);
                yield return (Crates(z), true);
                yield return (DoorLeaf(z, .24f), true);
            }
            else if (z.Is(RoomKind.Vip))
            {
                foreach (int e in new[] { -1, 1 })
                {
                    yield return (Around(Post(z, e), .16f), true);
                    yield return (Around(Lamp(z, e), .3f), true);
                }
                if (Sofa(z) is { } sofa) yield return (sofa, true);
                if (Drinks(z) is { } drinks) yield return (drinks, true);
            }
            else if (z.Is(RoomKind.Office))
            {
                yield return (OfficeDesk(z), true);
                yield return (Around(OfficeChair(z), .6f), false); // müdür oturur, üstüne eşya konmaz
                yield return (OfficeCabinet(z), true);
                yield return (OfficeSafe(z), true);
            }
            else if (z.Is(RoomKind.Kitchen))
            {
                yield return (KitchenLine(z), true);
                yield return (KitchenBench(z), true);
                yield return (Around(KitchenCook(z), .5f), false); // aşçı durur, üstüne eşya konmaz
            }
            else if (z.Is(RoomKind.LoadingDoor))
            {
                yield return (Ramp(z), true);
                yield return (Pallet(z), true);
                yield return (HandTruck(z), true);
            }
            else if (z.Is(RoomKind.CountRoom))
            {
                yield return (CountDesk(z), true);
                yield return (CashBelt(z), true);
            }
            else if (z.Is(RoomKind.Terrace)) yield return (Viewer(z), true);
        }

        // ---------- odanın mobilyası (#554) ----------
        enum Piece { Table, Sofa, Drinks }
        /// Oyuncunun eşyası durduğu için konmayan mobilyalar: mobilyadan önceki kayıtta kimsenin masası kapanmasın.
        static readonly HashSet<(string room, Piece piece)> taken = new();

        /// Salon çizilirken bir kez bakılır, yürüme ve yerleştirme de aynı cevabı okur.
        public static void Settle(LayoutData l)
        {
            taken.Clear();
            foreach (var z in l.rooms)
            {
                void Look(Piece piece, Rect? area)
                {
                    if (area is not { } a) return;
                    var place = Obb.Of(a.center, 0, Vector2.zero, a.size);
                    foreach (var d in l.items)
                        if (Catalog.Get(d.type) is { wall: false } && HallPlan.Of(z).Contains(new Vector2(d.x, d.z)) && PlacedItem.FootprintOf(d, Catalog.Build(d)).Overlaps(place, .02f)) { taken.Add((z.room, piece)); return; }
                }
                if (z.Is(RoomKind.Vault)) Look(Piece.Table, CountingTable(z));
                if (z.Is(RoomKind.Vip)) { Look(Piece.Sofa, Sofa(z)); Look(Piece.Drinks, Drinks(z)); }
            }
        }
        static Rect? Free(RoomZone z, Piece piece, Rect area) => taken.Contains((z.room, piece)) ? null : area;

        /// Sayım masası ve taburesi, sol duvarda. Kiralık kasaların önü açık kalır.
        public static Rect? CountingTable(RoomZone z) { var r = HallPlan.Of(z); return Free(z, Piece.Table, new Rect(r.xMin + .03f, r.yMin + 1.35f, .58f, 1.1f)); }
        /// Güvenlik kamerasının duvar sütunu, kapının yanındaki sol köşede duvara yaslı (#733).
        public static Vector2 Camera(RoomZone z) { var r = HallPlan.Of(z); return new Vector2(r.xMin + .05f, r.yMax - .05f); }
        /// Sayım masasına tepeden bakan güvenlik kamerasının hedef noktası (#691).
        public static Vector2 OverheadCamera(RoomZone z) => CountingTable(z) is { } t ? t.center : HallPlan.Of(z).center;

        /// VIP odanın kapı duvarı: solda koltuk, sağda içki servisi. Kapının önü ve masalara giden yol açık kalır; dar odada sığmayan konmaz.
        const float DoorSide = .98f;
        public static Rect? Sofa(RoomZone z) { var r = HallPlan.Of(z); float w = Mathf.Min(1.55f, z.door - DoorSide - r.xMin - .06f); return w < .8f ? null : Free(z, Piece.Sofa, new Rect(r.xMin + .05f, r.yMax - .52f, w, .5f)); }
        public static Rect? Drinks(RoomZone z) { var r = HallPlan.Of(z); float w = Mathf.Min(1.1f, r.xMax - z.door - DoorSide - .06f); return w < .7f ? null : Free(z, Piece.Drinks, new Rect(r.xMax - .05f - w, r.yMax - .46f, w, .42f)); }

        // ---------- sayım odası (#1004) ----------
        /// Sayım masası sol duvarda, kasaların geldiği bant sağ duvarda; arası ve kapının önü açık kalır.
        public static Rect CountDesk(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .03f, r.yMin + .7f, .52f, 1.4f); }
        public static Rect CashBelt(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .4f, r.yMin + .12f, .38f, 2.55f); }

        // ---------- yükleme kapısı (#1007) ----------
        /// Rampa dış duvardaki kapıdan iner; palet sol duvarda, el arabası sağdadır.
        public static Rect Ramp(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.center.x - .5f, r.yMin, 1, Shapes.RampLong); }
        public static Rect Pallet(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .05f, r.yMin + 1.35f, .62f, .96f); }
        public static Rect HandTruck(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .4f, r.yMin + 1.5f, .36f, .56f); }

        // ---------- teras (#1006) ----------
        /// Seyir dürbünü, sokak tarafındaki sağ köşede.
        public static Rect Viewer(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .5f, r.yMin + .22f, .34f, .34f); }
        /// Korkuluğun önünde durulan yerler, soldan sağa; dürbünün önü sonuncusu.
        public static List<Vector2> RailSpots(RoomZone z)
        {
            var r = HallPlan.Of(z);
            var list = new List<Vector2>();
            for (float x = r.xMin + .4f; x < Viewer(z).xMin - .25f; x += .6f) list.Add(new Vector2(x, r.yMin + .4f));
            list.Add(new Vector2(Viewer(z).center.x, Viewer(z).yMax + .3f));
            return list;
        }

        // ---------- müdür odası (#845) ----------
        /// Masa pencereye yakın ve sola yakındır: sağından koltuğa geçilir, kapının önü açık kalır.
        public static Rect OfficeDesk(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .08f, r.yMin + 1.2f, 1.3f, .62f); }
        /// Deri koltuk masanın arkasında, yüzü kapıya.
        public static Vector2 OfficeChair(RoomZone z) { var r = HallPlan.Of(z); return new Vector2(OfficeDesk(z).center.x, r.yMin + .75f); }
        public const float OfficeSeatHeight = .45f;
        public static Rect OfficeCabinet(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .03f, r.yMin + 2.3f, .45f, .9f); }
        public static Rect OfficeSafe(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .53f, r.yMin + 2.35f, .5f, .5f); }

        // ---------- mutfak (#1005) ----------
        /// Buzdolabı ve ocak dış duvarda, hazırlık tezgâhı önlerinde; aşçı ikisinin arasında, yüzü salona.
        public static Rect KitchenLine(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .04f, r.yMin + .04f, r.width - .08f, .62f); }
        public static Rect KitchenBench(RoomZone z) { var r = HallPlan.Of(z); float w = r.width - .84f; return new Rect(r.xMin + .06f, r.yMin + 1.5f, w, .5f); }
        public static Vector2 KitchenCook(RoomZone z) { var b = KitchenBench(z); return new Vector2(b.center.x, b.yMin - .32f); }

        // ---------- salona bakan yüz (#990, #1002) ----------
        /// Alçak duvarın kapının iki yanında kalan parçaları. r ve door, oda ön kenardaymış gibi (HallPlan.Plain).
        public static ((float a, float b) left, (float a, float b) right) Sides(Rect r, float door)
        {
            const float jamb = HallPlan.Doorway / 2 + .1f;
            return ((r.xMin, door - jamb), (door + jamb, r.xMax));
        }
        /// Barın servis penceresinin durduğu parça: kapının geniş yanı.
        public static (float a, float b) WindowSide(Rect r, float door) { var (left, right) = Sides(r, door); return right.b - right.a > left.b - left.a ? right : left; }
        public static float WindowWidth((float a, float b) side) => Mathf.Min(side.b - side.a - .1f, 2.4f);
        /// Odanın ön duvarının ortasından ahead kadar salona doğru, duvar boyunca x'te bir nokta; dünyada.
        public static Vector2 FrontAt(RoomZone z, float x, float ahead) => HallPlan.Out(z.edge, new Vector2(x, HallPlan.Of(HallPlan.Plain(z)).yMax + HallPlan.Wall / 2 + ahead));
        /// Servis penceresinin ortasından duvar boyunca side metre yanda bir nokta.
        public static Vector2 AtWindow(RoomZone bar, float side, float ahead) { var p = HallPlan.Plain(bar); var (a, b) = WindowSide(HallPlan.Of(p), p.door); return FrontAt(bar, (a + b) / 2 + side, ahead); }
        /// p, pencerenin ortasından duvar boyunca kaç metre yanda? Bardaklar pencerenin içinde kalsın diye kısılır.
        public static float Along(RoomZone bar, Vector2 p)
        {
            var plain = HallPlan.Plain(bar); float most = Mathf.Max(0, WindowWidth(WindowSide(HallPlan.Of(plain), plain.door)) / 2 - .3f);
            Vector2 c = AtWindow(bar, 0, 0), way = AtWindow(bar, 1, 0) - c;
            return Mathf.Clamp(Vector2.Dot(p - c, way), -most, most);
        }

        static Rect Around(Vector2 c, float size) => new(c.x - size / 2, c.y - size / 2, size, size);

        /// Kasa odasının kiralık kasaları, sağ duvarda.
        public static Rect Boxes(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .42f, r.yMin + .1f, .42f, 2.7f); }
        /// Tünelin kapağı. Binanın kenarından uzakta: yakın olsaydı inenlerin ayakları zeminin altından görünürdü.
        public static Rect Hatch(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .1f, r.yMin + 1.5f, 1.05f, 1.05f); }
        public static Rect Crates(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .58f, r.yMin + .15f, .54f, 1.25f); }
        /// İçeri açık duran kapı kanadı, kapının sağında.
        public static Rect DoorLeaf(RoomZone z, float thick) { var r = HallPlan.Of(z); return new Rect(Mathf.Min(z.door + HallPlan.Doorway / 2 + .03f, r.xMax - thick - .01f), r.yMax - Leaf, thick, Leaf); }
        /// VIP odanın kapısındaki yaldızlı direkler ve sokak tarafındaki köşelerin lambaları. e: -1 sol, 1 sağ.
        public static Vector2 Post(RoomZone z, int e) => new(z.door + e * .8f, HallPlan.Of(z).yMax - .4f);
        public static Vector2 Lamp(RoomZone z, int e) { var r = HallPlan.Of(z); return new Vector2(r.center.x + e * (r.width / 2 - .22f), r.yMin + .22f); }
    }
}
