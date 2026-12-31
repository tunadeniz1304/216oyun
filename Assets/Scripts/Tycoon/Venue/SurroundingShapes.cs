using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Binanın kurulduğu yer. Bütün ölçüler salondan gelir (#449 salonu büyütünce çevre de açılır).
    public class Site
    {
        /// Dış yüzler: kapı duvarı (-x), karşısı, odaların bittiği ön kenar (-z) ve arka.
        public readonly float left, right, front, back, harborRoad;
        /// Salonun kendi kenarları; 1. mekânda right ve back oda yerlerini de içerir (#986).
        public readonly float hallRight, hallBack;
        /// Zemin ve alçak eşyalar hep durur.
        public readonly MeshKit ground = new(), props = new();
        /// Çevreyi dört yandan saran su (#692): kamera dönünce kaldırımın bittiği yerde arka planın çıplak rengi görünmesin. Kendi malzemesi vardır, gece kararan arka plana karışmaz.
        public readonly MeshKit water = new();
        /// Yüksek yapılar duvar sırasıyla (0: +z, 1: +x, 2: -z, 3: -x). Kameranın önünde kalan yan gizlenir, duvarların alçalması gibi.
        public readonly MeshKit[] tall = { new(), new(), new(), new() };
        /// Gece yanan gerçek ışıklar.
        public readonly List<Vector3> lamps = new();
        /// Islak yol yansımaları için sokak lambalarının zemin noktaları.
        public readonly List<Vector3> lampSpots = new();
        /// Reklam gecesi (#928) flama asılan yol direkleri (dibi, kolunun yönü) ve bez afiş gerilen duvarlar (tall sırası, ortası, yönü).
        public readonly List<(Vector3 at, int side)> posts = new();
        public readonly List<(int wall, Vector3 at, float yaw)> adverts = new();
        /// İtibar basamağına (1-3) göre açılan ek ışıklı pencere katmanları (duvar, basamak-1).
        public readonly MeshKit[,] windows = { { new(), new(), new() }, { new(), new(), new() }, { new(), new(), new() }, { new(), new(), new() } };
        /// İtibar basamağına (1-3) göre açılan mekâna özel çevre canlılığı katmanları (#1265).
        public readonly MeshKit[] steps = { new(), new(), new() };
        /// 1. mekândaki Sabahçı İşkembeci konumu (#1265); diğer mekânlarda null.
        public Vector3? iskembeci;
        /// 2. ve 3. mekândaki taksi durağı kulübesi ve durağın yanındaki taksi (#1266); 1. mekânda null.
        public Vector3? taxiStand, taxiCab;
        /// Yalnız 2. mekâna özel paravan çamaşırcı binası konumu (#1266); diğer mekânlarda null.
        public Vector3? laundromat;
        /// Yalnız 3. mekânda taksi durağının yanındaki VIP araç filosu (#1266).
        public bool hasVipFleet;
        /// Kış/karlı havada kartopu oynayan gençlerin iki durma noktası (#1265).
        public (Vector3 a, Vector3 b)? snowFight;
        internal int darkPane;
        /// Arkadaki mahalle (#1203): salondan uzaktır, önündeki sıra (tall) gizlenince de yerinde kalır. Yalnız çarşıda dolu.
        public readonly MeshKit town = new();
        /// Yapılar salondan yeterince uzaktır: kamera nereye dönerse dönsün hepsi yerinde kalır (#1170, liman).
        public bool open;

        // ---------- hareketli parçalar (StreetLife, #560) ----------
        /// Arabaların geçtiği yol. turns: ön kenara gelince döner, gezinti yoluna çıkmaz. Limanda null: orada sokağı da arabayı da Street çizer.
        public class Lane { public float x, wide, z0, z1; public bool turns; }
        public Lane road;
        internal BoatLanding.Pier landing;
        /// Yolun karşısındaki otopark (#922). edge: yola bakan kenarı, curb: yolun bina tarafındaki kenarı, x: arabaların ortası, bays: her yerin z'si. 1. mekânda null.
        public class Park { public float edge, curb, x; public Vector3 valet; public readonly List<float> bays = new(); }
        public Park park;
        /// Yükleme kapısının (#1007) dışı: kamyonet buraya geri yanaşır, eşya konmaz. Kapı yoksa null.
        public float? dock;
        internal bool Docks(float x, float half) => dock is { } d && Mathf.Abs(x - d) < half + .8f;
        /// 1. mekânın durağı (#925): araçların şeridi (lane) ve durduğu yer (z), kaldırımın kenarı, yolun iki ucu. Öteki mekânlarda null.
        public class BusStop { public float lane, curb, z, z0, z1; }
        public BusStop stop;
        internal Plaza plaza;
        internal class Plaza
        {
            public Vector3 kiosk, musician;
            public (Vector3 at, float yaw)[] friends;
        }
        /// Yayaların gidip geldiği çizgiler (x, z).
        public readonly List<(Vector2 a, Vector2 b)> walks = new();
        /// Ayrı ayrı salınan dalgalar, kıyıya vuran köpük ve gece denizdeki ışık.
        public readonly MeshKit[] waves = { new(), new(), new() };
        public readonly MeshKit foam = new(), shine = new();
        /// Suda sallanan tekneler: model kendi ortasında durur.
        public readonly List<(MeshKit kit, Vector3 at, float yaw)> boats = new();
        /// Martıların döndüğü yerler: ortası ve yarıçapı. Yalnız gündüz uçarlar.
        public readonly List<(Vector3 at, float r)> gulls = new();
        /// Tabelaların sırayla yanan iki ampul takımı. İlk sayı tall ile aynı: tabela durduğu yapıyla birlikte gizlenir.
        public readonly MeshKit[,] signs = { { new(), new() }, { new(), new() }, { new(), new() }, { new(), new() } };
        /// Çarşıdaki dikey tabelaların ve komşu bina birleşimlerinin yerleri.
        public readonly List<(int wall, Vector3 at)> bladeSigns = new();
        public readonly List<(int wall, Vector3 at)> buildingSeams = new();

        public Site(RoomData r, float deep = HallPlan.Depth)
        {
            const float t = RoomView.T;
            harborRoad = Street.RoadAt(r, true);
            left = -r.w / 2 - t; right = r.w / 2 + t; back = r.d / 2 + t;
            (hallRight, hallBack) = (right, back);
            if (r.look == 1) { right += HallPlan.Wall + deep; back += HallPlan.Wall + deep; } // 1. mekânda arkada ve sağda da oda yeri vardır (#986)
            front = -r.d / 2 - HallPlan.Wall - deep - t; // oda alınmasa da yeri ayrılır, sonra çevre kaymasın
        }
        public float Mid => (front + back) / 2;
    }

    /// Üç çevre (#419): liman, çarşı, sahil. Haritadaki yerleriyle aynı (CityDrawing).
    /// Alçak eşya binaya boyundan yakın durmaz, yoksa salonun önünü kapatır; SurroundingsTests bakar.
    public static class SurroundingShapes
    {
        const float Pave = -.05f, RoadTop = -.16f, Deep = -1.1f;
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// Liman rıhtımının ön kenarı (-z), yol ucundaki taş dudak ve yolun rıhtım içindeki z sınırları (#778).
        public const float HarborRoadLip = .35f, HarborRoadMinEnd = 23;
        /// Arkadaki depoların ön yüzünün ve yük sahasının binaya uzaklığı. Depolar geridedir: kamera dönünce çatıları ekranın köşesini kapatmaz (#1239).
        const float Sheds = 9.5f, Basin = Sheds + 7.9f;
        public static float HarborEdge(RoomData r, float deep) => -r.d / 2 - HallPlan.Wall - deep - RoomView.T - 1.6f;
        public static float HarborEdge(LayoutData l) => HarborEdge(l.room, HallPlan.DepthOf(l));
        public static float HarborRoadMinZ(LayoutData l) => HarborEdge(l) + HarborRoadLip;
        public static float HarborRoadMaxZ(LayoutData l) => Mathf.Max(HarborRoadMinEnd, l.room.d / 2 + RoomView.T + (HallPlan.Spread(l) ? HallPlan.Wall + HallPlan.DepthOf(l) : 0) + Basin + 6);

        public static void Build(District d, Site s)
        {
            if (d == District.Harbor) Harbor(s);
            else if (d == District.Market) Market(s);
            else Coast(s);
        }

        // ---------- 1. mekân: liman ----------
        /// Bina rıhtımın köşesinde. Sokağı ve arabaları Street çizer, burası onun iki yanını kurar.
        static void Harbor(Site s)
        {
            float road = s.harborRoad, near = road + 1.82f, far = road - 1.82f; // Street.RoadX ile aynı yer
            float edge = s.front - 1.6f, quay = far - 2.6f;
            float east = s.right + 17, west = quay - 11.6f, basin = s.back + Basin, shore = near + 1.5f, end = Mathf.Max(HarborRoadMinEnd, basin + 6); // deniz yalnız ön kenarda, öbür üç yan şehre bağlanır (#1170)
            s.open = true;
            foreach (float z in new[] { -7.2f, 7.2f }) if (z >= edge + HarborRoadLip + .5f && z <= end - .5f) { s.lampSpots.Add(V(road + .9f, RoadTop, z)); s.posts.Add((V(road + 1.68f, 0, z), -1)); } // direkler Street'indir
            s.adverts.Add((0, V(s.left - 2.42f, 1.95f, s.back + Sheds + 2.5f), 90)); // ilk deponun yola bakan boş yanı
            // durak kapının yanında: sıra bekleyenler (FrontQueue) öbür yandadır. Araç yakın şeritte durur, devriye uzak şeritten geçer
            s.stop = new Site.BusStop { lane = road + .74f, curb = near, z = -4.9f, z0 = edge + HarborRoadLip, z1 = end };
            var g = s.ground;
            Water(s, -.62f, Pal.FeltBlue, edge - 2);
            Plate(g, near, east, edge, end, Pave, Pal.PlasterDark);
            Plate(g, west, quay, edge, end, Pave, Pal.PlasterDark);
            Plate(g, quay, far, edge, end, Pave, Pal.PlasterDark);
            Plate(g, far, near, edge, edge + HarborRoadLip, Pave, Pal.PlasterDark);
            Seams(g, near, east, edge, basin, 2.2f, Pal.BeigeDark);
            Seams(g, quay, far, edge, end, 2.2f, Pal.BeigeDark);
            Lip(g, west, east, edge, true);
            Kerb(g, shore, east, basin);
            // alınacak odaların yeri: üstüne oda kurulur, eşya konmaz; taşı ayrı döşenir ki boş beton durmasın
            void Plot(float x0, float x1, float lotOut, float lotIn)
            {
                Flat(g, x0, x1, lotOut, lotIn, OverPave, Pal.SlabBrown);
                for (int i = 0; i * .9f < lotIn - lotOut - .1f; i++)
                    for (float x = x0 + .06f + (i % 2 == 0 ? 0 : -.75f); x < x1 - .1f; x += 1.5f)
                    {
                        float a = Mathf.Max(x, x0 + .06f), c = Mathf.Min(x + 1.42f, x1 - .06f), z = lotOut + .06f + i * .9f, far2 = Mathf.Min(z + .82f, lotIn - .04f);
                        if (c - a > .1f && far2 - z > .1f) g.Box(V((a + c) / 2, OverPave + .003f, (z + far2) / 2), V(c - a, .01f, far2 - z), Mathf.Abs((int)(x * 3 + i * 5)) % 4 == 0 ? Pal.Beige : Pal.BeigeDark, 0);
                    }
            }
            Plot(s.left, s.right, s.front - .1f, -s.hallBack - .1f);
            if (s.back > s.hallBack) Plot(s.left, s.right, s.hallBack + .1f, s.back + .1f);
            if (s.right > s.hallRight) Plot(s.hallRight + .1f, s.right, -s.hallBack - .1f, s.hallBack + .1f);
            for (int i = 0; i < 3; i++) // rıhtımların önü sık
            {
                Waves(s.waves[i], west - 6, near, edge - 14, edge - 1.5f, -.612f, 6, 1 + i);
                Waves(s.waves[i], near + 1, s.right + 13, edge - 14, edge - 1.5f, -.612f, 6, 11 + i);
            }
            s.walks.Add((new Vector2(far - .4f, edge + 3), new Vector2(far - .4f, 17)));
            s.walks.Add((new Vector2(shore + 1, basin - .85f), new Vector2(east - 1, basin - .85f)));
            s.walks.Add((new Vector2(far - .9f, 18), new Vector2(far - .9f, edge + 4)));
            Glints(s, west, s.left, edge - 9, edge - .8f, -.6f, 16); Glints(s, s.left, s.right + 10, edge - 7, edge - .8f, -.6f, 20); // fenerin ve lambaların ışığı
            s.gulls.Add((V(quay - 4.5f, 5.2f, edge - 5), 3.6f)); s.gulls.Add((V(s.right + 9, 6.4f, edge - 6), 4.4f)); s.gulls.Add((V(s.left + 3, 4.6f, edge - 7), 3));

            var k = s.props;
            StopSign(k, V(near + .16f, Pave, s.stop.z - .45f));
            for (int i = 0; i < 5; i++) g.Box(V(near - .47f, RoadTop + .004f, s.stop.z + 3.4f - i * 1.1f), V(.09f, .01f, .8f), Pal.Yellow, .002f); // durağın yerdeki çizgisi
            // ön kenar: iskele ucu, balıkçı teknesi, sandal
            SurroundingModels.Pier(k, s.left + 5.2f, edge, 180, 5.6f);
            Afloat(s, V(s.left + 8.3f, -.62f, edge - 3.2f), 176, 4.6f, Pal.White, Pal.Red, true);
            Afloat(s, V(s.left + 2.4f, -.62f, edge - 4.6f), 24, 2.5f, Pal.Teal, Pal.WoodLight, false);
            Buoy(s, V(s.left + 13, -.62f, edge - 8)); Buoy(s, V(quay - 8.5f, -.62f, edge - 11));
            // yolun karşısında ve fenerin yanında birer iskele daha
            SurroundingModels.Pier(k, quay - 3, edge, 180, 5);
            Afloat(s, V(quay - .4f, -.62f, edge - 3.2f), 178, 4.2f, Pal.Navy, Pal.Cream, true, 1);
            SurroundingModels.Pier(k, s.right + 6, edge, 180, 4.6f);
            Afloat(s, V(s.right + 3, -.62f, edge - 3), 184, 4.4f, Pal.White, Pal.Teal, true, 2); Afloat(s, V(s.right + 8.6f, -.62f, edge - 2.4f), 12, 2.6f, Pal.RedDark, Pal.WoodLight, false);
            Afloat(s, V(s.right + 14, -.62f, edge - 3.6f), 174, 3.8f, Pal.Navy, Pal.Cream, true, 3);

            Crate(k, V(s.right + .6f, Pave, edge + 1.1f), 8, .8f); Crate(k, V(s.right + 1.55f, Pave, edge + 1), -6, .8f); Crate(k, V(s.right + 1.1f, Pave + .76f, edge + 1.05f), 14, .7f);
            Barrel(k, V(s.right + 2.6f, Pave, edge + 1.2f), Pal.WoodMid); Barrel(k, V(s.right + 3.2f, Pave, edge + 1.7f), Pal.Navy);
            Crate(k, V(quay + 1, Pave, edge + 3.4f), 4, .75f); Crate(k, V(quay + 1.1f, Pave, edge + 4.4f), -9, .7f); Barrel(k, V(quay + .8f, Pave, edge + 10.4f), Pal.WoodMid);
            Rope(k, V(s.left + 7, Pave, edge + .9f)); Rope(k, V(quay + .9f, Pave, edge + 7.6f));
            for (float x = near + .8f; x < s.right + 14; x += 3.4f) Bollard(k, V(x, Pave, edge + .35f));
            for (int i = 0; i < 3; i++) Bollard(k, V(Mathf.Lerp(road - 1.2f, road + 1.2f, i / 2f), Pave, edge + .18f));
            for (float x = west + .8f; x < quay; x += 3.4f) Bollard(k, V(x, Pave, edge + .35f));

            // arkada depolar, vinç ve deniz feneri. Hiçbiri gizlenmez: salona boyunun gölgesinden uzaktırlar
            float z0 = s.back + Sheds, x0 = s.right + 5.5f;
            Pal[] brick = { Pal.Brick, Pal.BrickDark };
            int n = Mathf.Max(2, Mathf.RoundToInt((s.right - s.left) / 7.2f));
            for (int i = 0; i < n; i++) SurroundingModels.Warehouse(s, 0, V(s.left + 1 + i * 7.2f, Pave, z0 + 2.5f), 0, 6.4f, 5, 3, brick[i % 2], 3 + i);
            SurroundingModels.Warehouse(s, 0, V(s.right + 12, Pave, z0 + 2.5f), 0, 6.4f, 5, 3, Pal.PlasterDark, 11);
            var b = s.tall[1];
            SurroundingModels.Warehouse(s, 1, V(x0 + 4, Pave, s.back + 2.8f), 90, 4.4f, 5, 3, Pal.BrickDark, 6); SurroundingModels.Warehouse(s, 1, V(x0 + 4, Pave, s.back - 3), 90, 6.8f, 5, 3.6f, Pal.PlasterDark, 8);
            Lighthouse(b, V(x0 + 5, Pave, edge + 2.6f), 90);
            // deponun yanında balıkçı dükkânları
            float shops = s.back - edge - 10.6f; int m = Mathf.Max(1, Mathf.RoundToInt(shops / 3.9f)); var dice = new System.Random(5);
            Pal[] walls = { Pal.WallCream, Pal.WallTeal, Pal.WallBlush }, cloth = { Pal.Navy, Pal.Red, Pal.Teal };
            for (int i = 0; i < m; i++)
            {
                float w = shops / m; var at = V(x0 + 3.7f, Pave, s.back - 6.6f - (i + .5f) * w);
                b.Push(at, 90); SurroundingModels.House(s, 1, b, Vector3.zero, w - .06f, 4.4f, 1, walls[i % 3], cloth[i % 3], dice, i, true); b.Pop();
            }

            Yard(s, V(s.left, 0, s.back), 0, s.right - s.left, 5.5f, 5.5f);
            Yard(s, V(s.right, 0, s.back), 90, s.back - edge - 3.2f, 5.5f, 5.5f);
            Docks(s, edge, east);
            Freight(s, road, west, quay, edge, basin, end, shore, east);
            Town(s, road, west, east, edge, end);
            // 1. mekân Sabahçı İşkembeci (#1265): yolun karşısında, kaldırım ve yayaların hemen yanında
            var iskembeAt = V(quay + .25f, Pave, -1.6f);
            k.Push(iskembeAt, 90);
            Built(k, "iskembeci");
            k.Pop();
            s.iskembeci = iskembeAt;
            s.snowFight = (V(s.right + 3f, Pave, edge + 5f), V(s.right + 3f, Pave, edge + 9.2f));
            HarborSteps(s, quay, edge);
        }

        static void HarborSteps(Site s, float quay, float edge)
        {
            // Basamak 1 (itibar 30+): rıhtım fenerleri ve yük sandıkları
            var s0 = s.steps[0];
            Crate(s0, V(s.right + 2.6f, Pave, edge + 2.6f), 12, .72f);
            Barrel(s0, V(s.right + 3.4f, Pave, edge + 2.4f), Pal.WoodMid);
            StepLantern(s0, V(quay + 1.4f, Pave, 6.2f));
            StepLantern(s0, V(s.right + 3f, Pave, edge + 3.6f));
            // Basamak 2 (itibar 55+): işkembeci çevresinde sokak masaları ve çiçeklikler
            var s1 = s.steps[1];
            CafeSet(s1, V(quay + 1.25f, Pave, -4.4f), Pal.Red);
            CafeSet(s1, V(quay + 1.25f, Pave, 1.4f), Pal.Teal);
            Planter(s1, V(quay + 1.3f, Pave, 8.5f), 0);
            Planter(s1, V(s.right + 3f, Pave, edge + 11.5f), 1);
            // Basamak 3 (itibar 80+): rıhtım boyunca sıcak ışıklı şenlik kemeri
            var s2 = s.steps[2];
            GarlandArch(s2, V(quay + 1.3f, Pave, -6.5f), V(quay + 1.3f, Pave, 3.5f), 2.75f, Pal.GlowWarm);
        }

        /// Durak direği (#925): iki yüzlü yuvarlak levha ve altında sefer çizelgesi. Yazı yok. Alçaktır: salonun önünü kapatmaz.
        static void StopSign(MeshKit k, Vector3 at)
        {
            k.Push(at);
            k.Lathe(new[] { new Vector2(0, 0), new(.13f, 0), new(.13f, .04f), new(.03f, .06f), new(0, .06f) }, 14, Pal.Iron);
            k.Rod(V(0, .04f, 0), V(0, 1.14f, 0), .022f, Pal.Iron, 8);
            k.Box(V(0, 1.03f, 0), V(.34f, .3f, .035f), Pal.Navy, .012f);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(V(0, 1.045f, e * .02f), V(.22f, .13f, .012f), Pal.Cream, .02f); // otobüsün yandan görünüşü
                k.Box(V(0, 1.065f, e * .026f), V(.17f, .05f, .01f), Pal.Navy, .004f);
                foreach (float x in new[] { -.06f, .06f }) k.Box(V(x, .975f, e * .022f), V(.04f, .035f, .012f), Pal.Cream, .008f);
            }
            k.Box(V(0, .68f, 0), V(.2f, .22f, .03f), Pal.Cream, .008f);
            k.Pop();
        }

        /// Limanın bir parseli: servis yolu, binanın dibinde alçak yükler. Yerel eksen Lot'unki gibi.
        static void Yard(Site s, Vector3 at, float yaw, float length, float gap, float other)
        {
            var k = s.props;
            Service(s, at, yaw, length, gap, other, Pal.SlabBrown); // asfalt puslu havada deniz gibi görünüyor
            k.Push(at, yaw);
            int i = 0;
            for (float x = 1.4f; x < length - .5f; x += 2.6f, i++)
            {
                if (i % 3 == 1) Rope(k, V(x, Pave, .86f));
                else { Pallet(k, V(x, Pave, .86f), 0); for (int e = -1; e <= 1; e++) k.Box(V(x + e * .24f, e == 0 ? .3f : .14f, .86f), V(.44f, .17f, .62f), i % 3 == 0 ? Pal.BeigeDark : Pal.WoodLight, .07f); }
            }
            k.Pop();
        }

        /// Limanın yük sahaları: konteynerler yalnız burada durur, kamera dönünce yerleri değişmez (#1170). Yolun karşısında bir, arkada bir saha.
        static void Freight(Site s, float road, float west, float quay, float edge, float basin, float end, float shore, float east)
        {
            var g = s.ground; var k = s.props; var dice = new System.Random(17);
            void Stack(float x, float z, float yaw)
            {
                SurroundingModels.Container(k, V(x, Pave, z), yaw + dice.Next(-1, 2), Loads[dice.Next(Loads.Length)]);
                if (dice.Next(2) > 0) SurroundingModels.Container(k, V(x, Pave + 1.02f, z), yaw + dice.Next(-2, 3), Loads[dice.Next(Loads.Length)]);
            }
            Flat(g, west + 5.4f, quay - .1f, edge + 1.6f, end - .4f, OverPave, Pal.SlabBrown);
            for (float z = edge + 4; z < end - 3; z += 6.4f)
            {
                g.Box(V(quay - 3.2f, OverPave + .003f, z - 1.6f), V(5.6f, .01f, .08f), Pal.RoadLine, 0);
                Stack(quay - 4.6f, z, 90); if (dice.Next(2) > 0) Stack(quay - 3.4f, z, 90);
                if (Mathf.Abs(z - (-1.6f)) > 3.2f)
                {
                    Pallet(k, V(quay - 1.5f, Pave, z + 1.9f), 4); Boxed(k, V(quay - 1.5f, Pave + .13f, z + 1.9f), 7, .8f); Drum(k, V(quay - .8f, Pave, z + .6f), Pal.Navy);
                }
            }
            Parked(k, V(quay - 1.5f, Pave, edge + 8.2f), 2, CarKind.Van, Pal.Cream);
            for (float z = edge + 6; z < end - 4; z += 7.2f) // sahanın arkasındaki depolar yola bakar
                SurroundingModels.Warehouse(s, 3, V(west + 2.7f, Pave, z), 270, 6.4f, 4.8f, 3.2f, (int)(z / 7.2f) % 2 == 0 ? Pal.BrickDark : Pal.Brick, 20 + (int)(z / 7.2f));

            Flat(g, shore + .4f, east - .4f, basin + .4f, end - .4f, OverPave, Pal.SlabBrown);
            float crane = s.right + 5.5f; // sahanın içinde: kolu salonun önüne gelmez
            for (float x = shore + 3; x < east - 2; x += 5.8f) foreach (float c in new[] { x, x + 2.6f })
                {
                    if (Mathf.Abs(c - crane) < 2.8f) continue; // vincin ayakları
                    Stack(c, basin + 2, 0); if (dice.Next(4) == 0) Stack(c, basin + 3.3f, 0);
                }
            Crane(s.tall[0], V(crane, Pave, basin + 3), 200);

            // depoları yolun üstünden bağlayan kapalı yük köprüsü: arabalar altından çıkıp gelir
            float mid = end - 4.2f, deck = 2.8f, reach = 2.5f;
            var b = s.tall[0];
            b.Box(V(road, deck + .9f, mid), V(reach * 2 + 2.4f, 1.7f, 3.6f), Pal.BrickDark, 0);
            b.Box(V(road, deck, mid), V(reach * 2 + 2.7f, .22f, 3.9f), Pal.Iron, 0);
            b.Box(V(road, deck + 1.82f, mid), V(reach * 2 + 2.8f, .16f, 4), Pal.Gray, 0);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int f in new[] { -1, 1 }) b.Box(V(road + e * (reach + .95f), (deck + Pave) / 2, mid + f * 1.5f), V(.26f, deck - Pave, .26f), Pal.Iron, 0);
                b.Push(V(road, 0, mid), e < 0 ? 0 : 180);
                for (int i = -2; i <= 2; i++) Pane(s, 0, b, V(i * 1.3f, deck + 1, -1.82f), .8f, .7f, i % 2 == 0, 0);
                b.Pop();
            }

            // yolun ayrıntıları: kapının önünde yaya geçidi, kenar çizgileri, rögarlar ve ızgaralar
            const float On = RoadTop + .007f;
            for (int i = 0; i < 6; i++) g.Box(V(road - 1.25f + i * .5f, On, .2f), V(.27f, .008f, 2), Pal.White, 0);
            foreach (int e in new[] { -1, 1 })
            {
                g.Box(V(road + e * 1.36f, On - .003f, (edge + end) / 2), V(.05f, .008f, end - edge - 1), Pal.RoadLine, 0);
                for (float z = edge + 3; z < end - 1; z += 8.4f) g.Box(V(road + e * 1.44f, On, z), V(.1f, .008f, .5f), Pal.Iron, 0);
            }
            foreach (float z in new[] { edge + 5.5f, 5.2f, end - 9 }) { g.Cylinder(V(road + .62f, RoadTop, z), .26f, .009f, Pal.Iron, 14, 0); g.Cylinder(V(road + .62f, RoadTop, z), .19f, .012f, Pal.SteelDark, 12, 0); }
        }

        // ---------- limanın arkasındaki şehir (#1170) ----------
        /// Şehrin çizildiği uzaklık. En uzak bakışta ekranın köşesi 95 metreye varır.
        const float TownEnd = 104, StreetHalf = 1.8f;

        /// Denizin dışındaki üç yan: ızgara sokaklar ve ev adaları. Uzaktır, tıklanmaz; az noktayla kurulur.
        static void Town(Site s, float road, float west, float east, float edge, float end)
        {
            var g = s.ground; float north = end + 2;
            // asfalt rengi puslu havada deniz gibi görünüyor
            Flat(g, -TownEnd, west, edge, TownEnd, RoadTop, Pal.SlabBrown);
            Flat(g, west, east, end, TownEnd, RoadTop, Pal.SlabBrown);
            Flat(g, east, TownEnd, edge, TownEnd, RoadTop, Pal.SlabBrown);
            foreach (var (a, b) in new[] { (-TownEnd, west), (east, TownEnd) }) g.Box(V((a + b) / 2, Pave - .02f, edge + .1f), V(b - a, .16f, .5f), Pal.Curb, 0);

            List<float> left = new(), right = new(), rows = new(), sides = new();
            for (float x = west - 2; x > -TownEnd - 19; x -= 19) left.Insert(0, x);
            for (float x = east + 2; x < TownEnd + 19; x += 19) right.Add(x);
            for (float z = north; z < TownEnd + 17; z += 17) rows.Add(z);
            int n = Mathf.Max(1, Mathf.RoundToInt((north - edge) / 17)); for (int i = 0; i <= n; i++) sides.Add(Mathf.Lerp(edge, north, i / (float)n));
            var across = new List<float>(left) { road };
            int m = Mathf.Max(1, Mathf.RoundToInt((right[0] - road) / 18)); for (int i = 1; i < m; i++) across.Add(Mathf.Lerp(road, right[0], i / (float)m));
            across.AddRange(right);

            foreach (float z in rows) Dashes(g, -TownEnd, TownEnd, z, true);
            foreach (float x in across) Dashes(g, x < west || x > east ? edge + 2 : north + 2, TownEnd, x, false);
            var dice = new System.Random(1170);
            void Grid(int wall, List<float> xs, List<float> zs, bool coast)
            {
                for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < zs.Count; j++)
                    Quarter(s, wall, xs[i] + StreetHalf, xs[i + 1] - StreetHalf, zs[j] + (coast && j == 0 ? 0 : StreetHalf), zs[j + 1] - StreetHalf, coast && j == 0, dice);
            }
            Grid(0, across, rows, false); Grid(3, left, sides, true); Grid(1, right, sides, true);
        }

        /// Yolun kesik orta çizgisi: her çizgi tek yüzdür.
        static void Dashes(MeshKit g, float a, float b, float at, bool along)
        {
            var uv = Palette.UV(Pal.RoadLine);
            for (float p = a; p < b; p += 3)
            {
                float x = along ? p : at, z = along ? at : p;
                if (x * x + z * z > 70 * 70) continue;
                float w = along ? .5f : .045f, d = along ? .045f : .5f;
                g.Raw(new List<Vector3> { V(x - w, RoadTop + .01f, z - d), V(x - w, RoadTop + .01f, z + d), V(x + w, RoadTop + .01f, z + d), V(x + w, RoadTop + .01f, z - d) }, new List<Vector2> { uv, uv, uv, uv }, new List<int> { 0, 1, 2, 0, 2, 3 }, Vector3.up);
            }
        }

        /// Bir ev adası: kaldırım, sokağa bakan iki sıra yapı, ortada avlu. coast: önü rıhtımdır, depolar geride durur.
        static void Quarter(Site s, int wall, float x0, float x1, float z0, float z1, bool coast, System.Random dice)
        {
            float cx = Mathf.Clamp(0, x0, x1), cz = Mathf.Clamp(0, z0, z1), far = Mathf.Sqrt(cx * cx + cz * cz);
            if (far > 98) return;
            var g = s.ground; var k = s.tall[wall];
            Flat(g, x0, x1, z0, z1, Pave - .02f, Pal.Curb);
            Flat(g, x0 + .16f, x1 - .16f, z0 + (coast ? .4f : .16f), z1 - .16f, Pave, Pal.PlasterDark);
            const float Deepness = 4.8f;
            Pal[] walls = { Pal.WallCream, Pal.Brick, Pal.WallBlush, Pal.PlasterDark, Pal.BrickDark, Pal.Beige };
            foreach (bool back in new[] { false, true })
            {
                bool sheds = coast && !back;
                float z = back ? z1 - .9f - Deepness / 2 : z0 + (sheds ? 3.4f : .9f) + Deepness / 2, x = x0 + .7f;
                while (x1 - .7f - x > 3.6f)
                {
                    float w = Mathf.Min(x1 - .7f - x, (sheds ? 6 : 4.2f) + (float)dice.NextDouble() * 2.2f);
                    if (x1 - .7f - x - w < 3.6f) w = x1 - .7f - x;
                    var at = V(x + w / 2, Pave, z); x += w;
                    if (dice.Next(9) == 0) { if (far < 45) { Tree(k, at, dice); Tree(k, at + V(w * .28f, 0, .8f), dice); } continue; } // boş arsa
                    Block(k, at, back ? 180 : 0, w - .06f, Deepness, sheds ? 3.4f : 3 + dice.Next(1, 3) * 1.9f, walls[dice.Next(walls.Length)], sheds ? Pal.Brick : dice.Next(2) == 0 ? Pal.BrickDark : Pal.DarkGray, sheds || dice.Next(3) > 0, far < 60, dice);
                }
            }
            if (far < 45 && z1 - z0 > 13) for (float x = x0 + 3; x < x1 - 2; x += 5) Tree(k, V(x, Pave, (z0 + z1) / 2 + (coast ? 1.2f : 0)), dice);
        }

        /// Green'in uzakta duran sadesi.
        static void Tree(MeshKit k, Vector3 at, System.Random dice)
        {
            float r = .9f + (float)dice.NextDouble() * .4f;
            k.Box(at + V(0, .7f, 0), V(.18f, 1.4f, .18f), Pal.WoodDark, 0);
            k.Ellipsoid(at + V(0, 1.2f + r, 0), V(r, r, r), dice.Next(2) == 0 ? Pal.Leaf : Pal.LeafDark, 8, 5);
        }

        /// Uzaktaki sade yapı: gövde, beşik ya da düz çatı, iki yüzünde camlar. Kapısı yerel -z'de.
        static void Block(MeshKit k, Vector3 at, float yaw, float w, float d, float h, Pal wall, Pal roof, bool gable, bool near, System.Random dice)
        {
            k.Push(at, yaw);
            k.Box(V(0, h / 2, 0), V(w, h, d), wall, 0);
            float rise = gable ? 1.3f : 0;
            if (!gable) { k.Box(V(0, h + .12f, 0), V(w, .26f, d), Pal.Cream, 0); k.Box(V(w * .22f, h + .6f, .4f), V(1.1f, .8f, 1.1f), Pal.SteelDark, 0); }
            else if (near) k.Box(V(-w * .3f, h + .9f, .5f), V(.5f, 1.4f, .5f), Pal.BrickDark, 0);
            if (near) k.Box(V(0, 1, -d / 2), V(1, 2, .12f), Pal.WoodDark, 0);
            Vector2 wuv = Palette.UV(wall), ruv = Palette.UV(roof);
            foreach (int turn in new[] { 0, 180 })
            {
                k.Push(Vector3.zero, turn);
                if (gable)
                {
                    float eave = d / 2 + .25f, drop = h - .25f * rise / (d / 2);
                    k.Raw(new List<Vector3> { V(-w / 2, drop, -eave), V(-w / 2, h + rise, 0), V(w / 2, h + rise, 0), V(w / 2, drop, -eave) }, new List<Vector2> { ruv, ruv, ruv, ruv }, new List<int> { 0, 1, 2, 0, 2, 3 }, V(0, d / 2, -rise));
                    k.Raw(new List<Vector3> { V(w / 2, h, -d / 2), V(w / 2, h + rise, 0), V(w / 2, h, d / 2) }, new List<Vector2> { wuv, wuv, wuv }, new List<int> { 0, 1, 2 }, Vector3.right);
                }
                int n = Mathf.Max(2, Mathf.RoundToInt(w / 1.7f)); float z = -d / 2 - .02f;
                for (float y = 1.4f; y < h - .8f; y += 1.9f)
                    for (int i = 0; i < n; i++)
                    {
                        float x = (i + .5f) * w / n - w / 2; bool lit = dice.Next(4) == 0;
                        if (near && turn == 0 && y < 2 && Mathf.Abs(x) < 1) continue; // kapının yeri
                        var uv = Palette.UV(lit ? Pal.GlowWarm : Pal.FeltBlue); var old = k.S; if (lit) k.S = Sub.Glow;
                        k.Raw(new List<Vector3> { V(x - .36f, y - .5f, z), V(x - .36f, y + .5f, z), V(x + .36f, y + .5f, z), V(x + .36f, y - .5f, z) }, new List<Vector2> { uv, uv, uv, uv }, new List<int> { 0, 1, 2, 0, 2, 3 }, Vector3.back);
                        k.S = old;
                    }
                k.Pop();
            }
            k.Pop();
        }

        /// Yapıların ötesi: tahta çit, yanda karaya çekilmiş sandallar.
        static void Docks(Site s, float edge, float east)
        {
            var k = s.props; float back = s.back + Sheds + 5.5f, side = s.right + 12.6f, front = edge + 5;
            Fence(k, V(s.left, Pave, back), 0, east - .4f - s.left);
            Fence(k, V(side, Pave, s.back + 5), 90, s.back + 5 - front);
            foreach (float x in new[] { s.left + 4.6f, s.right + 1.5f }) Lamp(k, s, V(x, Pave, s.back + 5), 1, false);
            Lamp(k, s, V(s.right + 5, Pave, s.Mid + 1), -1, false);

            // servis yolunun köşeleri
            Pallet(k, V(s.right + .95f, Pave, s.back + .95f), 45); Boxed(k, V(s.right + .95f, Pave + .13f, s.back + .95f), 40, .4f);
            Pallet(k, V(s.right + 4.75f, Pave, s.back + 4.75f), 0); Boxed(k, V(s.right + 4.75f, Pave + .13f, s.back + 4.75f), 8, .7f);

            // yük boşaltan iki kamyonet, vincin yanında bekleyen yük
            Parked(k, V(s.left + 3.2f, Pave, s.back + 3), 90, CarKind.Van, Pal.Cream);
            Parked(k, V(s.right + 3, Pave, s.Mid + 3), 2, CarKind.Van, Pal.Teal);
            var sedan = CarShapes.Pick(District.Harbor, 3, parked: true);
            Parked(k, V(s.right + 3, Pave, s.Mid - 3), 178, sedan.kind, sedan.paint);
            Pallet(k, V(s.right + 5.5f, Pave, s.back + 8.5f), 0); Boxed(k, V(s.right + 5.5f, Pave + .13f, s.back + 8.5f), 5, .8f);
            Drum(k, V(s.right + 3.6f, Pave, s.back + 7), Pal.RedDark); Drum(k, V(s.right + 3.9f, Pave, s.back + 7.6f), Pal.Navy); Timber(k, V(s.right + 5.6f, Pave, s.back + 6.3f), 0);

            // depoların önündeki yükleme yeri
            for (float x = s.left + 4.6f; x < s.right; x += 5.6f)
            {
                float z = s.back + Sheds - 1.6f;
                Pallet(k, V(x, Pave, z), 3); Boxed(k, V(x - .2f, Pave + .13f, z), -4, .6f); Pallet(k, V(x + .1f, Pave, z - 1.4f), -5); Drum(k, V(x + 1.1f, Pave, z + .3f), Pal.RedDark); Drum(k, V(x + 1.2f, Pave, z - .4f), Pal.Navy);
            }

            // iki deponun arasındaki boşluk
            Timber(k, V(s.right + 3.4f, Pave, s.back + Sheds + 2.6f), 90); Pallet(k, V(s.right + 4.6f, Pave, s.back + Sheds + 1.6f), 4); Boxed(k, V(s.right + 4.6f, Pave + .13f, s.back + Sheds + 1.6f), 8, .7f); Drum(k, V(s.right + 4.7f, Pave, s.back + Sheds + 3), Pal.Navy);
            int n = 0;
            for (float x = s.left + 1.8f; x < s.right; x += 4.4f, n++) if (n % 2 == 0) Rope(k, V(x, Pave, s.back + 5.4f)); else { Drum(k, V(x, Pave, s.back + 5.3f), Pal.Teal); Boxed(k, V(x + .8f, Pave, s.back + 5.4f), 11, .55f); }

            for (float x = s.left + .8f; x < east - 3; x += 5.2f) { Timber(k, V(x, Pave, back + .75f), 0); Drum(k, V(x + 2.3f, Pave, back + .6f), Pal.Navy); Boxed(k, V(x + 3, Pave, back + .75f), 9, .6f); }

            // yanda sandallar, ağlar ve kereste
            int i = 0;
            for (float z = front + 1; z < s.back + 4.6f; z += 3.1f, i++)
                if (i % 3 == 0) Hauled(k, V(side + 1.9f, Pave, z), 84, i % 2 == 0 ? Pal.Teal : Pal.RedDark);
                else if (i % 3 == 1) { Timber(k, V(side + 1.4f, Pave, z), 90); Drum(k, V(side + 2.7f, Pave, z + .4f), Pal.RedDark); Drum(k, V(side + 3.2f, Pave, z - .1f), Pal.Navy); }
                else { Net(k, V(side + 1.1f, Pave, z), 90); Boxed(k, V(side + 2.6f, Pave, z), 12, .75f); }
            // fenerin çevresi
            Timber(k, V(s.right + 6.6f, Pave, edge + 1.6f), 0); Net(k, V(s.right + 13.3f, Pave, edge + 3), 90);
            Drum(k, V(s.right + 8.6f, Pave, edge + 1.4f), Pal.Navy); Drum(k, V(s.right + 9, Pave, edge + 1.9f), Pal.RedDark);
        }

        static readonly Pal[] Loads = { Pal.RedDark, Pal.Navy, Pal.Teal, Pal.GreenDark, Pal.Orange };

        static void Pallet(MeshKit k, Vector3 at, float yaw)
        {
            k.Push(at, yaw);
            foreach (float x in new[] { -.42f, 0, .42f }) k.Box(V(x, .04f, 0), V(.09f, .08f, .8f), Pal.WoodMid, 0);
            for (int i = 0; i < 5; i++) k.Box(V(0, .1f, (i - 2) * .175f), V(1, .035f, .13f), Pal.WoodLight, 0);
            k.Pop();
        }

        /// Sac varil: Barrel'in sadesi.
        static void Drum(MeshKit k, Vector3 at, Pal p) { k.Push(at); k.Lathe(new[] { new Vector2(.25f, 0), new(.25f, .27f), new(.27f, .3f), new(.25f, .33f), new(.25f, .72f), new(.22f, .72f), new(.22f, .69f), new(0, .69f) }, 10, p); k.Pop(); }

        /// İstiflenmiş kereste, iki takozun üstünde.
        static void Timber(MeshKit k, Vector3 at, float yaw)
        {
            k.Push(at, yaw);
            foreach (float x in new[] { -.7f, .7f }) k.Box(V(x, .06f, 0), V(.12f, .12f, .9f), Pal.WoodDark, 0);
            for (int y = 0; y < 3; y++) for (int i = 0; i < 4 - y; i++) k.Box(V((y * 7 + i * 5) % 4 * .05f - .08f, .21f + y * .185f, (i - (3 - y) / 2f) * .23f), V(2.3f, .17f, .21f), (y + i) % 2 == 0 ? Pal.WoodLight : Pal.WoodMid, 0);
            k.Pop();
        }

        /// Kurumaya asılmış balık ağı: iki direk, bir sırık, sarkan ağ ve mantarları.
        static void Net(MeshKit k, Vector3 at, float yaw)
        {
            k.Push(at, yaw);
            foreach (float x in new[] { -.95f, .95f }) k.Rod(V(x, 0, 0), V(x, 1.15f, 0), .04f, Pal.WoodDark, 5);
            k.Rod(V(-1.1f, 1.1f, 0), V(1.1f, 1.1f, 0), .03f, Pal.WoodMid, 5);
            float Hem(float x) => .32f + .16f * Mathf.Cos(x * 3.3f);
            for (int i = 0; i <= 8; i++) { float x = (i - 4) * .22f; k.Rod(V(x, 1.1f, 0), V(x, Hem(x), .03f), .012f, Pal.Teal, 3); }
            for (int r = 1; r <= 4; r++)
            {
                var row = new Vector3[9];
                for (int i = 0; i <= 8; i++) { float x = (i - 4) * .22f; row[i] = V(x, Mathf.Lerp(1.1f, Hem(x), r / 4f), .03f); }
                k.Tube(row, r == 4 ? .02f : .012f, r == 4 ? Pal.BeigeDark : Pal.Teal, 3, false);
            }
            for (int i = 0; i < 4; i++) { float x = -.66f + i * .44f; k.Ellipsoid(V(x, Hem(x), .03f), Vector3.one * .055f, Pal.Orange, 6, 4); }
            k.Pop();
        }

        /// Karaya çekilmiş sandal, iki sehpanın üstünde.
        static void Hauled(MeshKit k, Vector3 at, float yaw, Pal hull)
        {
            k.Push(at, yaw);
            foreach (float z in new[] { -.6f, .55f }) { k.Box(V(0, .2f, z), V(.8f, .1f, .12f), Pal.WoodDark, 0); foreach (float x in new[] { -.32f, .32f }) k.Box(V(x, .08f, z), V(.1f, .16f, .12f), Pal.WoodDark, 0); }
            Boat(k, V(0, .44f, 0), 0, 2.4f, hull, Pal.WoodLight, false);
            k.Pop();
        }

        /// Alçak tahta çit; at'tan yerel x boyunca uzar.
        static void Fence(MeshKit k, Vector3 at, float yaw, float length)
        {
            k.Push(at, yaw);
            foreach (float y in new[] { .3f, .75f }) k.Box(V(length / 2, y, .04f), V(length, .07f, .04f), Pal.WoodDark, 0);
            int n = Mathf.CeilToInt(length / 2.4f); for (int i = 0; i <= n; i++) k.Box(V(i * length / n, .52f, .07f), V(.12f, 1.04f, .12f), Pal.WoodDark, 0);
            int p = Mathf.FloorToInt(length / .32f); for (int i = 0; i < p; i++) k.Box(V((i + .5f) * length / p, .5f + i % 3 * .015f, 0), V(.2f, .86f, .035f), i % 4 == 1 ? Pal.WoodLight : Pal.WoodMid, 0);
            k.Pop();
        }

        // ---------- otopark (#922) ----------
        /// Yolun karşısındaki park yerleri. Yola boydan boya açıktır: araba doğrudan girer, geri geri çıkar. Ortası yaya geçidinin devamıdır.
        public const float ParkDeep = 3.5f, BayWide = 1.7f, BayFirst = 1.3f, LotRise = RoadToPave;
        const float RoadToPave = Pave - RoadTop;
        const int BaysPerSide = 4;
        static void ParkingRow(Site s, float edge, float curb)
        {
            var g = s.ground; var k = s.props;
            s.park = new Site.Park { edge = edge, curb = curb, x = edge - 1.85f, valet = V(edge - 1.75f, Pave, .98f) };
            float far = edge - ParkDeep, top = Pave + .012f;
            foreach (int side in new[] { -1, 1 })
            {
                float z0 = side * BayFirst, z1 = side * (BayFirst + BaysPerSide * BayWide);
                Flat(g, far, edge, Mathf.Min(z0, z1), Mathf.Max(z0, z1), top, Pal.Asphalt);
                for (int i = 0; i <= BaysPerSide; i++) g.Box(V((far + edge) / 2 - .05f, top + .003f, z0 + side * i * BayWide), V(ParkDeep - .3f, .01f, .08f), Pal.White, 0);
                for (int i = 0; i < BaysPerSide; i++)
                {
                    float z = z0 + side * (i + .5f) * BayWide;
                    s.park.bays.Add(z);
                    k.Box(V(far + .1f, Pave + .06f, z), V(.14f, .1f, 1.05f), Pal.Curb, 0); // tekerin dayandığı taş
                }
            }
            // valenin kürsüsü ve P tabelası
            var at = V(edge - 1.15f, Pave, .98f);
            k.Box(at + V(0, .42f, 0), V(.34f, .84f, .5f), Pal.WoodDark, .02f);
            k.Box(at + V(0, .87f, 0), V(.42f, .06f, .58f), Pal.Gold, .01f);
            var pole = V(edge - 3.1f, Pave, -.98f);
            k.Rod(pole, pole + V(0, 1.75f, 0), .035f, Pal.Iron, 8);
            k.Push(pole + V(0, 1.95f, 0), 45); // yazı varsayılan kameraya bakar
            k.Box(V(0, 0, 0), V(.62f, .62f, .07f), Pal.Blue, .02f);
            foreach (int e in new[] { -1, 1 })
            {
                float z = e * .045f;
                void Bar(float x, float y, float w, float h) => k.Box(V(-e * x, y, z), V(w, h, .02f), Pal.White, 0);
                Bar(-.12f, 0, .08f, .44f); Bar(.02f, .18f, .24f, .08f); Bar(.02f, -.02f, .24f, .08f); Bar(.12f, .08f, .08f, .2f);
            }
            k.Pop();
        }

        // ---------- 2. mekân: çarşı ----------
        static void Market(Site s)
        {
            const float walk = 4.2f, wide = 3.4f;
            float curb = s.left - walk, road = curb - .3f - wide / 2, other = road - wide / 2 - .3f;
            float x0 = other - 14, x1 = s.right + 17, z0 = s.front - 18, z1 = s.back + 17;
            var g = s.ground;
            Plate(g, curb, x1, z0, z1, Pave, Pal.PlasterDark); Seams(g, curb, x1, z0, z1, 1.8f, Pal.BeigeDark);
            Plate(g, x0, other, z0, z1, Pave, Pal.PlasterDark); Seams(g, x0, other, z0, z1, 1.8f, Pal.BeigeDark);
            Road(g, road, wide, z0, z1);
            Bazaar(s, road, x0, x1, z0, z1);
            s.road = new Site.Lane { x = road, wide = wide, z0 = z0 - 16, z1 = z1 + 16 };
            s.walks.Add((new Vector2(curb + 1.05f, z0 + 1), new Vector2(curb + 1.05f, z1 - 1)));
            s.walks.Add((new Vector2(other - ParkDeep - .45f, z0 + 1), new Vector2(other - ParkDeep - .45f, z1 - 1)));

            var k = s.props;
            foreach (float z in new[] { -11, -4.6f, 4.6f, 11 }) Lamp(k, s, V(curb + .35f, Pave, z), -1, Mathf.Abs(z) < 5);
            foreach (float z in new[] { -8.4f, 8.4f }) Lamp(k, s, V(other - .35f, Pave, z), 1, false);
            ParkingRow(s, other, curb);
            // 3. mekân taksi durağı ve lüks VIP araç filosu (#1266)
            float standX = s.left - 1.85f;
            s.taxiStand = V(standX, Pave, deck + 2.1f);
            s.taxiCab = V(standX, Pave, deck + 4.3f);
            s.hasVipFleet = true;
            k.Push(s.taxiStand.Value, -90); Built(k, "taxistand"); k.Pop();
            k.Push(s.taxiCab.Value, 0); Built(k, "taxi_parked"); k.Pop();
            k.Push(V(standX, Pave, deck + 7.5f), 0); Built(k, "vip_sedan"); k.Pop();
            k.Push(V(standX, Pave, deck + 11.4f), 0); Built(k, "vip_limo"); k.Pop();
            // Yaya çizgisinin iç tarafı, kapıya gelenlerin bittiği yerden sonra.
            ClubBay(g, s.left);
            ClubCars(k, s.left);
            s.taxiStand = V(s.left - 1.65f, Pave, -9.45f);
            s.taxiCab = V(s.left - 1.55f, Pave, -7.8f);
            // 2. mekâna özel paravan çamaşırcı (#1266): kulübün sağ ön köşesinde
            var laundryAt = V(s.right + 2.6f, Pave, s.front - 1.5f);
            k.Push(laundryAt, 180);
            Built(k, "laundromat");
            k.Pop();
            s.laundromat = laundryAt;
            s.plaza = new Site.Plaza
            {
                kiosk = V(s.left - .8f, Pave, s.front - 7.1f),
                musician = V(s.left + 2, Pave, s.front - 9.2f),
                friends = new[]
                {
                    (V(s.left + 1, Pave, s.front - 8.9f), 107f),
                    (V(s.left + 2.7f, Pave, s.front - 10.3f), -34f),
                    (V(s.left + 4.1f, Pave, s.front - 9.7f), -76f)
                }
            };
            // ön meydan: tezgâhlar, ağaçlar, banklar
            Pal[] cloth = { Pal.Red, Pal.Teal, Pal.Orange, Pal.FeltGreen, Pal.Purple };
            for (int i = 0; i < 5; i++) SurroundingModels.Stall(k, V(s.left + 2.6f + i * 4.3f, Pave, s.front - 6.4f - i % 2 * .5f), 0, cloth[i], i);
            for (int i = 0; i < 6; i++) Planter(k, V(s.left + .5f + i * 4.3f, Pave, s.front - 3.6f), i);
            for (int i = 0; i < 3; i++) Bench(k, V(s.left + 4.8f + i * 7, Pave, s.front - 3.5f), 180);
            for (int i = 0; i < 3; i++) SurroundingModels.Stall(k, V(other - 5.2f, Pave, i == 2 ? 10.6f : -12.8f + i * 2.7f), 90, cloth[(i + 2) % 5], i + 7);
            Barrel(k, V(other - 5.4f, Pave, 8.6f), Pal.WoodMid); Crate(k, V(other - 5.3f, Pave, -8.4f), 12, .7f);

            // arkada iki sıra dükkân
            Pal[] walls = { Pal.WallCream, Pal.WallBlush, Pal.Plaster, Pal.WallTeal, Pal.Brick, Pal.Beige, Pal.WallIvory };
            var r0 = V(s.left - 2, Pave, s.back + 5);
            var r1 = V(s.right + 5, Pave, s.back + 2);
            var r3 = V(other - 7.6f, Pave, s.front - 11);
            var s0 = Row(s, 0, r0, 0, s.right - s.left + 12, walls, cloth, 11);
            var s1 = Row(s, 1, r1, 90, s.back - s.front + 6, walls, cloth, 23);
            Row(s, 2, V(s.right + 2, Pave, s.front - 9.4f), 180, s.right - s.left + 6, walls, cloth, 31);
            var s3 = Row(s, 3, r3, 270, s.back - s.front + 18, walls, cloth, 47);
            float seam0a = NearestSeam(s0, 5), seam0b = NearestSeam(s0, 14, seam0a);
            s.adverts.Add((0, V(s.left - 1.5f + (seam0a + seam0b) / 2, 4.6f, s.back + 4.7f), 0)); s.adverts.Add((3, V(other - 7.3f, 4.6f, -3.5f), 270)); // ışıklı tabelaların arasında
            BladeSign(s, 0, SeamAt(r0, 0, seam0a), 0);
            BladeSign(s, 0, SeamAt(r0, 0, seam0b), 0);
            Lots(s, 5, 5, 4.4f, s.front, false);
            BladeSign(s, 1, SeamAt(r1, 90, NearestSeam(s1, s.back + 2 - s.Mid)), 90);
            BladeSign(s, 3, SeamAt(r3, 270, NearestSeam(s3, 3 - (s.front - 11))), 270);
            s.snowFight = (V(other - 3.2f, Pave, -2f), V(other - 3.2f, Pave, 2.5f));
            MarketSteps(s, curb, other);
        }

        static void MarketSteps(Site s, float curb, float other)
        {
            // Basamak 1 (itibar 30+): kulüp kaldırımında pirinç babalar ve kadife kordonlar
            var s0 = s.steps[0];
            for (int i = 0; i < 4; i++)
            {
                float z = -3f + i * 2f;
                s0.Lathe2(curb + .48f, Pave, z);
                s0.Rod(V(curb + .48f, Pave, z), V(curb + .48f, Pave + .86f, z), .032f, Pal.Gold, 8);
                s0.Ellipsoid(V(curb + .48f, Pave + .9f, z), Vector3.one * .055f, Pal.Gold, 8, 6);
                if (i < 3) s0.Rod(V(curb + .48f, Pave + .74f, z), V(curb + .48f, Pave + .74f, z + 2f), .022f, Pal.Red, 6);
            }
            // Basamak 2 (itibar 55+): karşı kaldırımda bistro masaları ve fenerler
            var s1 = s.steps[1];
            CafeSet(s1, V(other - 3.8f, Pave, -5.5f), Pal.Purple);
            CafeSet(s1, V(other - 3.8f, Pave, 5.5f), Pal.Teal);
            StepLantern(s1, V(other - 3.8f, Pave, -7.2f));
            StepLantern(s1, V(other - 3.8f, Pave, 7.2f));
            // Basamak 3 (itibar 80+): VIP kırmızı halı ve sıcak şenlik ışıkları
            var s2 = s.steps[2];
            Flat(s2, curb + .55f, s.left - .15f, -1.2f, 1.2f, Pave + .004f, Pal.Red);
            GarlandArch(s2, V(other - 3.8f, Pave, -6.8f), V(other - 3.8f, Pave, 6.8f), 2.85f, Pal.GlowPink);
        }

        /// Taksinin ve arabaların durduğu cep: koyu zemin, bölme çizgileri.
        static void ClubBay(MeshKit g, float left)
        {
            float x = left - 1.55f, top = Pave + .012f;
            Flat(g, x - .92f, x + .92f, -15.7f, -6.2f, top, Pal.Asphalt);
            foreach (float z in new[] { -6.28f, -9.45f, -12.6f, -15.62f }) g.Box(V(x, top + .003f, z), V(1.76f, .01f, .08f), Pal.White, 0);
            g.Box(V(x + .86f, top + .003f, -10.95f), V(.08f, .01f, 9.4f), Pal.White, 0);
        }

        internal static void ClubCars(MeshKit k, float left)
        {
            float x = left - 1.55f;
            k.Push(V(x, Pave, -7.8f), 0); Built(k, "taxi_parked"); k.Pop();
            k.Push(V(left - 1.65f, Pave, -9.45f), -90); Built(k, "taxistand"); k.Pop();
            Parked(k, V(x, Pave, -11.15f), 0, CarKind.Compact, Pal.Teal);
            Parked(k, V(x, Pave, -14.1f), 0, CarKind.Coupe, Pal.RedDark);
        }

        internal static void Kiosk(MeshKit k)
        {
            SurroundingModels.Stall(k, Vector3.zero, 0, Pal.RedDark, 3);
            k.S = Sub.Glow;
            for (int i = 0; i < 7; i++) k.Ellipsoid(V((i - 3) * .35f, 1.62f, -.76f), Vector3.one * .055f, Pal.GlowWarm, 8, 6); // saçağın ucundaki ampuller
            k.Box(V(0, .9f, -.5f), V(2.1f, .03f, .03f), Pal.GlowWarm, 0);
            k.S = Sub.Palette;
        }

        internal static void Guitar(MeshKit k)
        {
            k.Ellipsoid(V(.06f, 0, 0), V(.105f, .115f, .047f), Pal.WoodLight, 12, 6);
            k.Ellipsoid(V(-.055f, 0, 0), V(.085f, .09f, .045f), Pal.WoodLight, 12, 6);
            k.Ellipsoid(V(-.018f, 0, .04f), V(.034f, .034f, .009f), Pal.WoodDark, 10, 4);
            k.Box(V(-.24f, 0, .018f), V(.32f, .038f, .035f), Pal.WoodDark, .004f);
            k.Box(V(-.43f, 0, .018f), V(.08f, .057f, .038f), Pal.WoodMid, .006f);
            k.Box(V(.08f, 0, .047f), V(.018f, .072f, .012f), Pal.WoodDark, 0);
            for (int i = -1; i <= 1; i++)
                k.Rod(V(.08f, i * .009f, .053f), V(-.4f, i * .009f, .038f), .002f, Pal.Cream, 4);
        }

        /// Yan yana dükkânlar. at: sıranın başı; yaw 0 iken +x'e uzar ve yüzü -z'ye (binaya) bakar. Komşu bina birleşimlerini (yerel x) döndürür.
        static List<float> Row(Site s, int wall, Vector3 at, float yaw, float length, Pal[] walls, Pal[] cloth, int seed)
        {
            var dice = new System.Random(seed);
            var k = s.tall[wall];
            var seams = new List<float>();
            var style = new System.Random(seed + 1077);
            int offset = style.Next(5), previous = -1;
            k.Push(at, yaw);
            for (float x = 0; x < length;)
            {
                float w = 3.4f + (float)dice.NextDouble() * 1.4f;
                int floors = 2 + dice.Next(2), paint = dice.Next(walls.Length);
                if (paint == previous) paint = (paint + 1 + style.Next(walls.Length - 1)) % walls.Length;
                previous = paint;
                SurroundingModels.House(s, wall, k, V(x + w / 2, 0, 2.2f), w - .06f, 4.4f, floors, walls[paint], cloth[dice.Next(cloth.Length)], dice, offset + seams.Count, false);
                x += w;
                if (x < length) { seams.Add(x); s.buildingSeams.Add((wall, SeamAt(at, yaw, x))); }
            }
            k.Pop();
            return seams;
        }
        static Vector3 SeamAt(Vector3 rowAt, float yaw, float seam) => rowAt + Quaternion.Euler(0, yaw, 0) * V(seam, 0, 0);
        static float NearestSeam(List<float> seams, float target, float avoid = float.NaN)
        {
            float best = target, dist = float.MaxValue;
            foreach (float x in seams)
            {
                if (!float.IsNaN(avoid) && Mathf.Abs(x - avoid) < 1f) continue;
                float d = Mathf.Abs(x - target);
                if (d < dist) { dist = d; best = x; }
            }
            return best;
        }

        /// Ön yüzden dik çıkan ışıklı tabela: bina yan kenarına askı kollarıyla bağlanır, ortasında yıldız, kenarında sırayla yanan ampuller. at: ön yüzün dibi.
        static void BladeSign(Site s, int wall, Vector3 at, float yaw)
        {
            const float y0 = 3.1f, y1 = 6.1f, z = -.78f;
            s.bladeSigns.Add((wall, at));
            var k = s.tall[wall];
            k.Push(at, yaw);
            k.Box(V(0, (y0 + y1) / 2, z), V(.18f, y1 - y0, .9f), Pal.WallViolet, .04f);
            k.Box(V(0, y0 + .04f, z), V(.21f, .08f, .94f), Pal.GoldDark, 0);
            k.Box(V(0, y1 - .04f, z), V(.21f, .08f, .94f), Pal.GoldDark, 0);
            foreach (float y in new[] { y0 + .45f, y1 - .45f })
            {
                k.Box(V(0, y, -.02f), V(.16f, .24f, .04f), Pal.SteelDark, 0);
                k.Rod(V(0, y, 0), V(0, y, -.36f), .045f, Pal.Iron, 6);
            }
            k.Rod(V(0, y0 + .12f, -.02f), V(0, y0 + .45f, -.34f), .028f, Pal.Iron, 5);
            k.Rod(V(0, y1 - .12f, -.02f), V(0, y1 - .45f, -.34f), .028f, Pal.Iron, 5);
            k.Pop();
            for (int b = 0; b < 2; b++)
            {
                var g = s.signs[wall, b]; var old = g.S; g.S = Sub.Glow;
                g.Push(at, yaw);
                foreach (float x in new[] { -.11f, .11f })
                {
                    for (int i = b; i < 10; i += 2) foreach (float e in new[] { -.36f, .36f }) g.Ellipsoid(V(x, y0 + .16f + i * (y1 - y0 - .32f) / 9, z + e), V(.05f, .075f, .075f), Pal.GlowWarm, 8, 6);
                    for (int i = b; i < 4; i += 2) { g.Push(V(x, y0 + .6f + i * .6f, z), Quaternion.Euler(45, 0, 0)); g.Box(Vector3.zero, V(.04f, .28f, .28f), i % 4 < 2 ? Pal.GlowPink : Pal.GlowPurple, .01f); g.Pop(); }
                }
                g.Pop(); g.S = old;
            }
        }

        internal static void House(Site s, int wall, MeshKit k, Vector3 at, float w, float d, int floors, Pal wallPal, Pal cloth, System.Random dice)
        {
            const float shop = 2.7f, floor = 2.1f; float h = shop + floors * floor - .3f, z = -d / 2;
            k.Push(at);
            k.Box(V(0, h / 2, 0), V(w, h, d), wallPal, .03f);
            k.Box(V(0, h + .05f, 0), V(w + .16f, .16f, d + .16f), Pal.Cream, .03f);
            k.Box(V(0, shop - .12f, z - .03f), V(w, .12f, .1f), Pal.Cream, .02f);
            // vitrin, kapı ve tente
            Pane(s, wall, k, V(-.45f, 1.15f, z - .03f), w - 1.7f, 1.5f, dice.Next(4) > 0);
            k.Box(V(w / 2 - .62f, 1.05f, z - .03f), V(.8f, 2.1f, .06f), Pal.WoodDark, .02f);
            Awning(k, V(0, shop - .25f, z), w - .3f, 1, cloth);
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 1.35f));
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + .5f - n / 2f) * w / n, y = shop + .95f + f * floor;
                    k.Box(V(x, y, z - .01f), V(.78f, 1.22f, .05f), Pal.Cream, .015f);
                    Pane(s, wall, k, V(x, y, z - .04f), .6f, 1.04f, dice.Next(3) == 0);
                    k.Box(V(x, y - .66f, z - .07f), V(.88f, .07f, .16f), Pal.Cream, .02f);
                }
            if (dice.Next(2) == 0) k.Box(V(-w * .25f, h + .5f, .6f), V(.5f, .9f, .5f), Pal.BrickDark, .02f);
            else { k.Cylinder(V(w * .2f, h + .1f, .4f), .5f, .9f, Pal.SteelDark, 12); }
            k.Pop();
        }

        /// Cam: gece yanan ya da karanlık. Karanlık camlar itibar basamağı arttıkça sırayla yanar.
        internal static void Pane(Site s, int wall, MeshKit k, Vector3 c, float w, float h, bool lit, float bevel = .01f)
        {
            var old = k.S;
            if (lit) k.S = Sub.Glow;
            k.Box(c, V(w, h, .04f), lit ? Pal.GlowWarm : Pal.FeltBlue, bevel);
            k.S = old;
            if (lit) return;
            int from = s.darkPane++ % 3;
            var uv = Palette.UV(Pal.GlowWarm);
            float hw = w * .5f, hh = h * .5f, z = c.z - .022f;
            var pts = new List<Vector3> { V(c.x - hw, c.y - hh, z), V(c.x - hw, c.y + hh, z), V(c.x + hw, c.y + hh, z), V(c.x + hw, c.y - hh, z) };
            var uvs = new List<Vector2> { uv, uv, uv, uv };
            var tris = new List<int> { 0, 1, 2, 0, 2, 3 };
            for (int t = from; t < 3; t++)
            {
                var g = s.windows[wall, t];
                var prev = g.S; g.S = Sub.Glow;
                g.Push(k.M);
                g.Raw(pts, uvs, tris, Vector3.back);
                g.Pop();
                g.S = prev;
            }
        }

        /// Çizgili tente: duvardan (-z'ye) aşağı iner.
        internal static void Awning(MeshKit k, Vector3 at, float w, float d, Pal cloth, float bevel = .01f)
        {
            k.Push(at, Quaternion.Euler(-24, 0, 0));
            int n = Mathf.Max(4, Mathf.RoundToInt(w / .42f));
            for (int i = 0; i < n; i++) k.Box(V((i + .5f - n / 2f) * w / n, 0, -d / 2), V(w / n + .004f, .05f, d), i % 2 == 0 ? cloth : Pal.White, bevel);
            k.Pop();
        }

        // ---------- 3. mekân: sahil ----------
        // ---------- çarşının arkasındaki mahalle (#1203) ----------
        const float AlleyHalf = 1.25f;

        /// Dört yan da karadır: dar sokaklar, tenteli ve ışıklı dükkânlar. Ortadaki meydan (west-east, south-north) boş bırakılır.
        static void Bazaar(Site s, float road, float west, float east, float south, float north)
        {
            var g = s.ground;
            foreach (var (a, b) in new[] { (-TownEnd, west), (east, TownEnd) }) Flat(g, a, b, -TownEnd, TownEnd, RoadTop, Pal.SlabBrown);
            foreach (var (a, b) in new[] { (-TownEnd, south), (north, TownEnd) })
            {
                Flat(g, west, east, a, b, RoadTop, Pal.SlabBrown);
                Flat(g, road - StreetHalf, road + StreetHalf, a, b, RoadTop + .006f, Pal.Asphalt); // mekânın sokağı renk değiştirmeden sürer
                Dashes(g, a, b, road, false);
            }

            /// Meydanın iki yanından dışarı doğru eşit aralı sokaklar; mid: meydanın içinden geçenler.
            static List<float> Streets(float lo, float hi, float step, float[] mid)
            {
                var l = new List<float>();
                for (float p = lo - AlleyHalf; p > -TownEnd - step; p -= step) l.Insert(0, p);
                l.AddRange(mid);
                for (float p = hi + AlleyHalf; p < TownEnd + step; p += step) l.Add(p);
                return l;
            }
            float third = (east + AlleyHalf - road) / 3, half = (south + north) / 2;
            var xs = Streets(west, east, 17, new[] { road, road + third, road + third * 2 });
            var zs = Streets(south, north, 16, new[] { half });
            var dice = new System.Random(1203);
            for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < zs.Count; j++)
            {
                bool inside = xs[i] > west - 2 && xs[i + 1] < east + 2 && zs[j] > south - 2 && zs[j + 1] < north + 2;
                if (inside) continue;
                float a = xs[i] == road ? StreetHalf : AlleyHalf, b = xs[i + 1] == road ? StreetHalf : AlleyHalf;
                Shops(s, xs[i] + a, xs[i + 1] - b, zs[j] + AlleyHalf, zs[j + 1] - AlleyHalf, dice);
            }
        }

        /// Çarşı mahallesinin bir adası: bitişik dükkânlı evler, yakındakiler tenteli; ortada dar avlu.
        static void Shops(Site s, float x0, float x1, float z0, float z1, System.Random dice)
        {
            float cx = Mathf.Clamp(0, x0, x1), cz = Mathf.Clamp(0, z0, z1), far = Mathf.Sqrt(cx * cx + cz * cz);
            if (far > 98) return;
            var g = s.ground; var k = s.town;
            Flat(g, x0, x1, z0, z1, Pave - .02f, Pal.Curb);
            Flat(g, x0 + .14f, x1 - .14f, z0 + .14f, z1 - .14f, Pave, Pal.PlasterDark);
            const float Deepness = 4.4f;
            Pal[] walls = { Pal.WallCream, Pal.WallBlush, Pal.WallTeal, Pal.Brick, Pal.Beige, Pal.WallPurple, Pal.WallIvory }, cloth = { Pal.Red, Pal.Teal, Pal.Orange, Pal.FeltGreen, Pal.Purple };
            foreach (bool back in new[] { false, true })
            {
                float z = back ? z1 - .8f - Deepness / 2 : z0 + .8f + Deepness / 2, x = x0 + .5f;
                while (x1 - .5f - x > 3.6f)
                {
                    float w = Mathf.Min(x1 - .5f - x, (far < 60 ? 4.4f : 7.8f) + (float)dice.NextDouble() * 1.6f);
                    if (x1 - .5f - x - w < 3.6f) w = x1 - .5f - x;
                    var at = V(x + w / 2, Pave, z); x += w;
                    Block(k, at, back ? 180 : 0, w - .04f, Deepness, 3 + dice.Next(1, 3) * 1.9f, walls[dice.Next(walls.Length)], dice.Next(2) == 0 ? Pal.BrickDark : Pal.DarkGray, dice.Next(2) == 0, far < 60, dice);
                    if (far < 60) Awning(k, at, back ? 180 : 0, w - .3f, Deepness, cloth[dice.Next(cloth.Length)]);
                }
            }
            if (far < 45 && z1 - z0 > 11.5f) Tree(k, V((x0 + x1) / 2, Pave, (z0 + z1) / 2), dice);
        }

        /// Dükkânın önündeki eğik tente; altında vitrin ışığı. Kapı yerel -z'de.
        static void Awning(MeshKit k, Vector3 at, float yaw, float w, float d, Pal cloth)
        {
            k.Push(at, yaw);
            var old = k.S;
            foreach (int half in new[] { -1, 1 })
            {
                float a = half < 0 ? -w / 2 : 0, b = half < 0 ? 0 : w / 2; var uv = Palette.UV(half < 0 ? cloth : Pal.Cream);
                k.Raw(new List<Vector3> { V(a, 2.1f, -d / 2 - .95f), V(a, 2.6f, -d / 2), V(b, 2.6f, -d / 2), V(b, 2.1f, -d / 2 - .95f) }, new List<Vector2> { uv, uv, uv, uv }, new List<int> { 0, 1, 2, 0, 2, 3 }, V(0, 1, -.5f));
                k.Raw(new List<Vector3> { V(a, 1.9f, -d / 2 - .95f), V(a, 2.1f, -d / 2 - .95f), V(b, 2.1f, -d / 2 - .95f), V(b, 1.9f, -d / 2 - .95f) }, new List<Vector2> { uv, uv, uv, uv }, new List<int> { 0, 1, 2, 0, 2, 3 }, Vector3.back);
            }
            // vitrin: kapının iki yanında, gece yanar
            var warm = Palette.UV(Pal.GlowWarm); float f = -d / 2 - .03f; k.S = Sub.Glow;
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? -w / 2 + .15f : .7f, b = e < 0 ? -.7f : w / 2 - .15f;
                k.Raw(new List<Vector3> { V(a, .6f, f), V(a, 1.95f, f), V(b, 1.95f, f), V(b, .6f, f) }, new List<Vector2> { warm, warm, warm, warm }, new List<int> { 0, 1, 2, 0, 2, 3 }, Vector3.back);
            }
            k.S = old; k.Pop();
        }

        /// Otelin bodrumu: arkada ve yanda otoparkın ardında otel, ön kenarda kumsal ve deniz, öbür üç yanda sahil semti (#1202).
        static void Coast(Site s)
        {
            const float walk = 4.6f, wide = 3.6f;
            float curb = s.left - walk, road = curb - .3f - wide / 2, other = road - wide / 2 - .3f;
            float x0 = other - 18, x1 = s.right + 27, z1 = s.back + 26, deck = s.front - 1.4f, sand = deck - 2.2f, sea = sand - 5.2f, z0 = sea - 20;
            float inn = s.back + 18, wing = s.right + 19; // otellerin ön yüzü: salonu hiçbir açıda kapatmayacak kadar geride, kamera dönünce de yerinde
            s.open = true;
            var g = s.ground;
            Plate(g, curb, x1, deck, z1, Pave, Pal.Plaster); Seams(g, curb, x1, deck, z1, 2, Pal.PlasterDark);
            Plate(g, x0, other, deck, z1, Pave, Pal.Plaster); Seams(g, x0, other, deck, z1, 2, Pal.PlasterDark);
            Road(g, road, wide, deck, z1);
            s.road = new Site.Lane { x = road, wide = wide, z0 = deck, z1 = z1 + 20, turns = true };
            s.walks.Add((new Vector2(curb + 1.05f, deck + .6f), new Vector2(curb + 1.05f, z1 - 1)));
            s.walks.Add((new Vector2(x0 - 8, (sand + deck) / 2), new Vector2(x1, (sand + deck) / 2)));
            s.walks.Add((new Vector2(other - ParkDeep - .35f, deck + .6f), new Vector2(other - ParkDeep - .35f, z1 - 1)));
            Resort(s, road, x0, x1, deck, z1);
            // tahta gezinti yolu, kumsal, deniz
            Flat(g, -TownEnd, TownEnd, sand, deck, -.03f, Pal.WoodLight);
            for (float x = x0 + .6f; x < x1; x += .6f) g.Box(V(x, -.029f, (sand + deck) / 2), V(.03f, .006f, deck - sand), Pal.WoodMid, .001f);
            foreach (var (a, b) in new[] { (-Stroll, x0), (x1, Stroll) }) for (float x = a + .6f; x < b; x += 1.2f) g.Box(V(x, -.029f, (sand + deck) / 2), V(.04f, .006f, deck - sand), Pal.WoodMid, 0);
            Flat(g, -TownEnd, TownEnd, sea, sand, -.12f, Pal.Beige);
            Water(s, -.3f, Pal.Teal, sea - 2);
            g.Box(V(0, -.2f, sea), V(TownEnd * 2, .06f, .5f), Pal.White, .02f);
            for (int i = 0; i < 3; i++) Waves(s.waves[i], x0 + 1, x1 - 1, z0 + 1, sea - 1.2f, -.285f, 18, 3 + i, Pal.White, .11f);
            s.foam.Box(V(0, -.112f, sea + .2f), V(TownEnd * 2, .012f, .5f), Pal.White, .004f);
            Glints(s, s.left, s.right, sea - 9.4f, sea - 1.4f, -.27f, 40); // otelin ışığı denize vurur

            var k = s.props; var dice = new System.Random(3);
            foreach (float z in new[] { -5.4f, 5.4f }) Lamp(k, s, V(curb + .35f, Pave, z), -1, true);
            foreach (float z in new[] { deck + 2.4f, s.back + 3.2f }) Bench(k, V(curb + .42f, Pave, z), 270);
            ParkingRow(s, other, curb);
            // 3. mekân taksi durağı ve lüks VIP araç filosu (#1266)
            float standX = s.left - 1.85f;
            s.taxiStand = V(standX, Pave, deck + 2.1f);
            s.taxiCab = V(standX, Pave, deck + 4.3f);
            s.hasVipFleet = true;
            k.Push(s.taxiStand.Value, -90); Built(k, "taxistand"); k.Pop();
            k.Push(s.taxiCab.Value, 0); Built(k, "taxi_parked"); k.Pop();
            k.Push(V(standX, Pave, deck + 7.5f), 0); Built(k, "vip_sedan"); k.Pop();
            k.Push(V(standX, Pave, deck + 11.4f), 0); Built(k, "vip_limo"); k.Pop();
            Palm(k, V(other - 1.6f, Pave, -9.5f), 4.4f, -28); Palm(k, V(other - 1.6f, Pave, 13), 4.4f, 39); // otoparkın iki ucu
            Palm(k, V(other - 9.5f, Pave, -7), 4.4f, -5); Palm(k, V(other - 6.5f, Pave, 10.5f), 4.4f, 20);
            for (float z = deck + 1; z < s.back + 8; z += 2.2f) Hedge(k, V(other - ParkDeep - .95f, Pave, z), 90, 1.9f);
            // tahta gezinti yolu: deniz kenarında ahşap korkuluk/babalar, kara kenarında banklar ve lambalar (#734)
            float pier = s.left - 2.6f;
            s.landing = new BoatLanding.Pier(pier, sand, deck);
            SurroundingModels.Pier(k, pier, sand, 180, BoatLanding.Pier.Length);
            BoardwalkRail(k, -Stroll, Stroll, sand + .16f, pier);
            for (int i = 0; i < 4; i++) TimberBollard(k, V(Mathf.Lerp(road - wide / 2 - .1f, road + wide / 2 + .1f, i / 3f), Pave, deck + .22f));
            int bi = 0;
            for (float x = other - 13f; x < s.right + 14f; x += 9.2f, bi++)
            {
                if (Mathf.Abs(x - pier) > 2 && x >= x0 + 2f && Mathf.Abs(x - road) > wide / 2 + 1.5f && !s.Docks(x, .8f)) Bench(k, V(x, -.03f, deck - .42f), 0);
                float lx = x + 4.6f;
                if (Mathf.Abs(lx - pier) > 1.3f && bi % 2 == 0 && lx >= x0 + 2f && lx < s.right + 13f && Mathf.Abs(lx - road) > wide / 2 + 1.4f && !s.Docks(lx, .2f)) Lamp(k, s, V(lx, -.03f, deck - .22f), 1, false);
            }
            // yolun karşısındaki geniş kaldırım: arka kamera açısından (turn2) görünen sahil parkı (#734)
            float px0 = x0 + 2.2f, px1 = other - 4.4f, pm = (px0 + px1) / 2;
            Flat(g, px0, px1, deck + 1.8f, -1.6f, OverPave, Pal.Leaf);
            Flat(g, px0, px1, 1.6f, z1 - 2, OverPave, Pal.Leaf);
            for (int i = 0; i < 3; i++) FarPalm(k, V(i % 2 == 0 ? px0 + 2.6f : px1 - 2.2f, Pave, s.back + 11 + i * 5), dice);
            Flat(g, px0, other - 3.6f, -1.6f, 1.6f, OverPave + .005f, Pal.Beige);
            Palm(k, V(px0 + 3.4f, Pave, deck + 4.6f), 3.9f, 17);
            Palm(k, V(px1 - 2.8f, Pave, s.back + 5.8f), 4.1f, 211);
            Bench(k, V(pm - 1.8f, Pave, -2.1f), 180); Bench(k, V(pm + 1.8f, Pave, 2.1f), 0);
            Bench(k, V(pm, Pave, deck + 2.3f), 0);
            Planter(k, V(px1 - .9f, Pave, -2.1f), 1); Planter(k, V(px1 - .9f, Pave, 2.1f), 2);
            SurroundingModels.Umbrella(k, V(pm, Pave, deck + 5.8f), Pal.Teal);
            Lamp(k, s, V(px1 - .4f, Pave, -4.5f), -1, false);
            // kumsal: batı şeridi dâhil şemsiyeler, şezlonglar, palmiyeler
            Pal[] cloth = { Pal.Red, Pal.Yellow, Pal.Teal, Pal.Orange };
            for (int i = -2; i < 7; i++)
            {
                float x = s.left + 1.5f + i * 4.3f;
                if (Mathf.Abs(x - pier) < 2.5f || x < x0 + 2.5f) continue;
                float z = sand - 2.6f - ((i % 2 + 2) % 2) * .7f;
                Pal c = cloth[((i % 4) + 4) % 4];
                SurroundingModels.Umbrella(k, V(x, -.12f, z), c); SurroundingModels.Lounger(k, V(x - .8f, -.12f, z - .2f), 176, c); SurroundingModels.Lounger(k, V(x + .8f, -.12f, z - .1f), 184, c);
            }
            for (int i = -2; i < 6; i++)
            {
                float x = s.left - 1 + i * 5.7f;
                if (Mathf.Abs(x - pier) < 2 || x < x0 + 2f) continue;
                int m = (i % 3 + 3) % 3;
                Palm(k, V(x, -.12f, sand - 4.4f - m * .3f), 3.6f + m * .3f, (i + 5) * 67);
            }
            SurroundingModels.Beach(k, s.left, sand);
            Strand(k, x0, x1, sand);
            // kumsalın önü boş: gemi buraya yanaşır (#1205). Yelkenli ve şamandıra doğu uçta durur
            Afloat(s, V(s.right + 9, -.3f, sea - 5), 70, 3.4f, Pal.White, Pal.Blue, false, -1); Buoy(s, V(s.right + 16, -.3f, sea - 9));
            s.gulls.Add((V(s.left + 2, 5, sea - 5), 4)); s.gulls.Add((V(s.right + 6, 6, sea - 8), 4.6f));

            // arkada otel, yanında kanadı
            s.adverts.Add((0, V((s.left + s.right) / 2, 5.1f, inn - .8f), 0));
            SurroundingModels.Hotel(s, 0, s.tall[0], V((s.left + s.right) / 2, Pave, inn), 0, s.right - s.left + 4, 3, true);
            for (int b = 0; b < 2; b++) // çatıdaki yazının altı ve üstü
            {
                var bulbs = s.signs[0, b]; bulbs.S = Sub.Glow;
                for (int i = b; i < 16; i += 2) foreach (float y in new[] { .45f, 2.1f }) bulbs.Ellipsoid(V((s.left + s.right) / 2 - 3.6f + i * .48f, Pave + 3 * 2.3f + .5f + y, inn + .4f), Vector3.one * .1f, Pal.GlowWarm, 8, 6);
            }
            SurroundingModels.Hotel(s, 1, s.tall[1], V(wing, Pave, s.Mid + 3), 90, s.back - s.front - 4, 2, false);
            // iki otelin arasındaki köşe bahçesi
            Flat(g, wing + .6f, x1 - .8f, inn + .6f, z1 - .8f, OverPave, Pal.Leaf);
            for (int i = 0; i < 4; i++) FarPalm(k, V(i % 2 == 0 ? wing + 2.2f : x1 - 2.4f, Pave, i < 2 ? inn + 2 : z1 - 2.2f), dice);
            Lots(s, 5, 6, 6, deck + .2f, true);
            s.snowFight = (V(pm - 2.2f, Pave, 0f), V(pm + 2.2f, Pave, 0f));
            CoastSteps(s, other, pm, sand);
        }

        static void CoastSteps(Site s, float other, float pm, float sand)
        {
            // Basamak 1 (itibar 30+): sahil yolunda pirinç babalar ve çiçeklikler
            var s0 = s.steps[0];
            foreach (float z in new[] { -6f, 6f })
            {
                Planter(s0, V(other - 3.8f, Pave, z), z < 0 ? 0 : 2);
                s0.Rod(V(other - 3.4f, Pave, z + 1.2f), V(other - 3.4f, Pave + .88f, z + 1.2f), .04f, Pal.Gold, 8);
            }
            // Basamak 2 (itibar 55+): doğu kumsalında ek şemsiye ve şezlonglar
            var s1 = s.steps[1];
            foreach (var (x, z, c) in new[] { (s.right + 7.5f, sand - 2.8f, Pal.Gold), (s.right + 11.8f, sand - 3.2f, Pal.Purple) })
            {
                SurroundingModels.Umbrella(s1, V(x, -.12f, z), c);
                SurroundingModels.Lounger(s1, V(x - .8f, -.12f, z - .2f), 178, c);
            }
            // Basamak 3 (itibar 80+): sahil parkında altın süslü ışıklı kemer
            var s2 = s.steps[2];
            GarlandArch(s2, V(pm - 3.2f, Pave, -2.1f), V(pm + 3.2f, Pave, 2.1f), 2.9f, Pal.GlowWarm);
        }

        static void StepLantern(MeshKit k, Vector3 at)
        {
            k.Rod(at, at + V(0, 2.3f, 0), .032f, Pal.Iron, 8);
            k.Box(at + V(0, 2.38f, 0), V(.26f, .05f, .26f), Pal.Iron, .01f);
            var old = k.S; k.S = Sub.Glow;
            k.Box(at + V(0, 2.24f, 0), V(.18f, .22f, .18f), Pal.GlowWarm, .02f);
            k.S = old;
        }

        static void CafeSet(MeshKit k, Vector3 at, Pal cloth)
        {
            k.Rod(at, at + V(0, .72f, 0), .03f, Pal.Iron, 8);
            k.Cylinder(at + V(0, .74f, 0), .42f, .04f, Pal.WoodLight, 12, .008f);
            k.Cylinder(at + V(0, .76f, 0), .28f, .015f, cloth, 12, .004f);
            foreach (float dz in new[] { -.58f, .58f })
            {
                k.Rod(at + V(0, 0, dz), at + V(0, .44f, dz), .024f, Pal.Iron, 6);
                k.Cylinder(at + V(0, .46f, dz), .16f, .04f, Pal.WoodMid, 10, .008f);
            }
        }

        static void GarlandArch(MeshKit k, Vector3 a, Vector3 b, float h, Pal bulb)
        {
            foreach (var p in new[] { a, b })
            {
                k.Rod(p, p + V(0, h, 0), .04f, Pal.Iron, 8);
                k.Ellipsoid(p + V(0, h + .05f, 0), Vector3.one * .07f, Pal.Gold, 8, 6);
            }
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                float s0 = Mathf.Sin(t0 * Mathf.PI) * .28f, s1 = Mathf.Sin(t1 * Mathf.PI) * .28f;
                var p0 = Vector3.Lerp(a, b, t0) + V(0, h - s0, 0);
                var p1 = Vector3.Lerp(a, b, t1) + V(0, h - s1, 0);
                k.Rod(p0, p1, .014f, Pal.Iron, 5);
                var old = k.S; k.S = Sub.Glow;
                k.Ellipsoid((p0 + p1) * .5f - V(0, .05f, 0), Vector3.one * .065f, bulb, 8, 6);
                k.S = old;
            }
        }

        // ---------- sahilin arkasındaki semt (#1202) ----------
        /// Tahta yolun ve plajın eşyaları ortadan bu kadar uzağa sürer; ötesinde yalnız zemin vardır.
        const float Stroll = 66;

        /// Denizin dışındaki üç yan: kıyı boyunca giden sahil yolu, ızgara sokaklar, oteller, evler ve parklar. Town'ın sahildeki karşılığı.
        static void Resort(Site s, float road, float west, float east, float deck, float end)
        {
            var g = s.ground; float north = end + 2, shore = deck + 2.6f + StreetHalf, first = shore + StreetHalf;
            Flat(g, -TownEnd, west, deck, TownEnd, RoadTop, Pal.SlabBrown);
            Flat(g, west, east, end, TownEnd, RoadTop, Pal.SlabBrown);
            Flat(g, east, TownEnd, deck, TownEnd, RoadTop, Pal.SlabBrown);
            Flat(g, road - StreetHalf, road + StreetHalf, end, TownEnd, RoadTop + .006f, Pal.Asphalt); // mekânın sokağı renk değiştirmeden sürer

            List<float> left = new(), right = new(), rows = new(), sides = new() { shore };
            for (float x = west - 2; x > -TownEnd - 20; x -= 20) left.Insert(0, x);
            for (float x = east + 2; x < TownEnd + 20; x += 20) right.Add(x);
            for (float z = north; z < TownEnd + 18; z += 18) rows.Add(z);
            int n = Mathf.Max(1, Mathf.RoundToInt((north - shore) / 18)); for (int i = 1; i <= n; i++) sides.Add(Mathf.Lerp(shore, north, i / (float)n));
            var across = new List<float>(left) { road };
            int m = Mathf.Max(1, Mathf.RoundToInt((right[0] - road) / 20)); for (int i = 1; i < m; i++) across.Add(Mathf.Lerp(road, right[0], i / (float)m));
            across.AddRange(right);

            foreach (float z in rows) Dashes(g, -TownEnd, TownEnd, z, true);
            foreach (float x in across) Dashes(g, x < west || x > east ? first + 1 : north + 2, TownEnd, x, false);
            // sahil yolu iki yanda ilk sokağa bağlanır; deniz tarafında palmiyeli kaldırım
            foreach (var (a, b) in new[] { (-TownEnd, left[^1]), (right[0], TownEnd) }) Dashes(g, a, b, shore, true);
            foreach (var (a, b) in new[] { (-TownEnd, west), (east, TownEnd) })
            {
                Flat(g, a, b, deck, shore - StreetHalf, Pave - .02f, Pal.Curb);
                Flat(g, a, b, deck, shore - StreetHalf - .16f, Pave, Pal.Plaster);
            }
            var dice = new System.Random(1202);
            for (float x = 5; x < Stroll; x += 6.4f) foreach (float at in new[] { west - x, east + x }) if (Mathf.Abs(at) < Stroll) FarPalm(s.props, V(at, Pave, deck + 1.7f), dice);

            void Grid(int wall, List<float> xs, List<float> zs, bool front)
            {
                for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < zs.Count; j++)
                    Villas(s, wall, xs[i] + StreetHalf, xs[i + 1] - StreetHalf, zs[j] + StreetHalf, zs[j + 1] - StreetHalf, front && j == 0, (i * 2 + j * 3) % 7 == 5, dice);
            }
            Grid(0, across, rows, false); Grid(3, left, sides, true); Grid(1, right, sides, true);
        }

        /// Sahil semtinin bir adası: sokağa bakan iki sıra yapı, ortada avlu. front: denize bakan sıra otellerdir, avlusunda havuz olur. park: yapı yok, çimen ve palmiye.
        static void Villas(Site s, int wall, float x0, float x1, float z0, float z1, bool front, bool park, System.Random dice)
        {
            float cx = Mathf.Clamp(0, x0, x1), cz = Mathf.Clamp(0, z0, z1), far = Mathf.Sqrt(cx * cx + cz * cz);
            if (far > 98) return;
            var g = s.ground; var k = s.tall[wall]; float mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
            Flat(g, x0, x1, z0, z1, Pave - .02f, Pal.Curb);
            Flat(g, x0 + .16f, x1 - .16f, z0 + .16f, z1 - .16f, Pave, Pal.Plaster);
            if (park)
            {
                Flat(g, x0 + 1.2f, x1 - 1.2f, z0 + 1.2f, z1 - 1.2f, OverPave, Pal.Leaf);
                Flat(g, mx - .7f, mx + .7f, z0 + .3f, z1 - .3f, OverPave + .01f, Pal.Beige); Flat(g, x0 + .3f, x1 - .3f, mz - .7f, mz + .7f, OverPave + .01f, Pal.Beige);
                for (int i = 0; i < 8; i++) { var at = V(mx + (i % 2 * 2 - 1) * (x1 - x0) * (i < 4 ? .18f : .36f), Pave, Mathf.Lerp(z0 + 2.4f, z1 - 2.4f, i % 4 / 2 + (i < 4 ? .12f : -.12f) * (i % 4 < 2 ? 1 : -1))); if (i % 3 == 0) Tree(k, at, dice); else FarPalm(k, at, dice); }
                return;
            }
            const float Deepness = 5;
            Pal[] walls = { Pal.WallIvory, Pal.WallCream, Pal.WallBlush, Pal.WoodWhite, Pal.Plaster, Pal.Cream };
            foreach (bool back in new[] { false, true })
            {
                bool hotels = front && !back;
                float z = back ? z1 - .9f - Deepness / 2 : z0 + (hotels ? 2.2f : .9f) + Deepness / 2, x = x0 + .7f;
                while (x1 - .7f - x > 3.8f)
                {
                    float w = Mathf.Min(x1 - .7f - x, (hotels ? 7 : 4.6f) + (float)dice.NextDouble() * 2.4f);
                    if (x1 - .7f - x - w < 3.8f) w = x1 - .7f - x;
                    var at = V(x + w / 2, Pave, z); x += w;
                    if (dice.Next(8) == 0) { if (far < 60) for (int i = -1; i < 2; i += 2) FarPalm(k, at + V(w * .24f * i, 0, i * .7f), dice); continue; } // bahçe
                    Block(k, at, back ? 180 : 0, w - (hotels ? .9f : .06f), Deepness, 3 + (hotels ? dice.Next(2, 4) : dice.Next(0, 3)) * 1.9f, walls[dice.Next(walls.Length)], dice.Next(2) == 0 ? Pal.BrickDark : Pal.Brick, !hotels && dice.Next(5) < 2, far < 60, dice);
                }
            }
            if (z1 - z0 < 13) return;
            if (front) { Flat(g, mx - 3, mx + 3, mz + .1f, mz + 2.7f, OverPave, Pal.White); Flat(g, mx - 2.7f, mx + 2.7f, mz + .4f, mz + 2.4f, OverPave + .01f, Pal.Teal); }
            if (far < 60) foreach (float x in new[] { x0 + 2.6f, x1 - 2.6f }) FarPalm(k, V(x, Pave, mz + (front ? 1.4f : 0)), dice);
        }

        /// Palm'ın uzakta duran sadesi: düz gövde, yedi yaprak, her yaprak iki yüz.
        static void FarPalm(MeshKit k, Vector3 at, System.Random dice)
        {
            float h = 3.4f + (float)dice.NextDouble() * .9f, turn = dice.Next(51);
            k.Box(at + V(0, h / 2, 0), V(.17f, h, .17f), Pal.WoodMid, 0);
            Vector2 light = Palette.UV(Pal.Leaf), dark = Palette.UV(Pal.LeafDark);
            for (int i = 0; i < 7; i++)
            {
                k.Push(at + V(0, h, 0), turn + i * 360f / 7);
                var uv = i % 2 == 0 ? light : dark;
                k.Raw(new List<Vector3> { V(-.06f, 0, 0), V(-.3f, .22f, .75f), V(.3f, .22f, .75f), V(.06f, 0, 0), V(0, -.4f, 1.75f) }, new List<Vector2> { uv, uv, uv, uv, uv }, new List<int> { 0, 1, 2, 0, 2, 3, 1, 4, 2 }, V(0, 1, .15f));
                k.Pop();
            }
        }

        /// Plajın iki yana uzayan yanı: mekânın önündekinden seyrek şemsiye, şezlong ve palmiye.
        static void Strand(MeshKit k, float x0, float x1, float sand)
        {
            var dice = new System.Random(77);
            Pal[] cloth = { Pal.Red, Pal.Yellow, Pal.Teal, Pal.Orange };
            foreach (int e in new[] { -1, 1 })
                for (int i = 0; i < 12; i++)
                {
                    float x = (e < 0 ? x0 - 1 : x1 - 9) + e * i * 5.2f;
                    if (Mathf.Abs(x) > Stroll) break;
                    if (i % 3 == 2) { FarPalm(k, V(x, -.12f, sand - 4.2f), dice); continue; }
                    float z = sand - 2.4f - i % 2 * .8f;
                    SurroundingModels.Umbrella(k, V(x, -.12f, z), cloth[i % 4]);
                    SurroundingModels.Lounger(k, V(x + .8f, -.12f, z - .1f), 184, cloth[i % 4]);
                }
        }

        /// Sahil tahta gezinti yolunun deniz kenarındaki ahşap korkuluk ve babalar; aralıklarla sahile iniş boşluğu bırakır.
        static void BoardwalkRail(MeshKit k, float x0, float x1, float z, float pier)
        {
            const float step = 3.2f, top = -.03f;
            int seg = 0;
            for (float x = x0; x <= x1 + .05f; x += step, seg++)
            {
                if (Mathf.Abs(x - pier) < 1) continue;
                k.Box(V(x, top + .36f, z), V(.12f, .72f, .12f), Pal.WoodDark, 0);
                k.Box(V(x, top + .74f, z), V(.16f, .06f, .16f), Pal.WoodMid, 0);
                if (seg % 5 == 2 || x + step > x1 + .05f || x < pier + 1 && x + step > pier - 1) continue;
                k.Box(V(x + step / 2, top + .56f, z), V(step - .08f, .07f, .07f), Pal.WoodMid, 0);
                k.Box(V(x + step / 2, top + .32f, z), V(step - .08f, .05f, .05f), Pal.BeigeDark, 0);
            }
        }

        /// Yolun sahile bakan ucundaki alçak ahşap baba.
        static void TimberBollard(MeshKit k, Vector3 at)
        {
            k.Box(at + V(0, .31f, 0), V(.18f, .62f, .18f), Pal.WoodDark, 0);
            k.Box(at + V(0, .54f, 0), V(.2f, .07f, .2f), Pal.BeigeDark, 0);
            k.Box(at + V(0, .64f, 0), V(.21f, .05f, .21f), Pal.WoodMid, 0);
        }

        // ---------- arka ve yan parseller (#607) ----------
        const float LaneIn = 1.3f, OverPave = Pave + .01f;

        /// Kamera dönünce binanın arkası ve yanı öne gelir, oradaki yüksek yapılar gizlenir ve boş zemin kalırdı.
        /// Binayı bir servis yolu sarar; otopark yapıların tam altındadır, onlar görünürken içlerinde kalır. Ötesinde duvar ya da çit ve ağaçlı bahçe var.
        /// gapBack ve gapSide: yapıların binaya uzaklığı, deep: derinlikleri, front: yan parselin bittiği z.
        static void Lots(Site s, float gapBack, float gapSide, float deep, float front, bool coast)
        {
            float w = s.right - s.left, l = s.back - front;
            Lot(s, V(s.left, 0, s.back), 0, w, gapBack, deep, gapSide, coast, 5);
            Lot(s, V(s.right, 0, s.back), 90, l, gapSide, deep, gapBack, coast, 8);
            // köşe: iki parselin arasında küçük park
            float x0 = s.right + gapSide + .3f, z0 = s.back + gapBack + .3f, x1 = s.right + gapSide + deep + 6, z1 = s.back + gapBack + deep + 6, x = (x0 + x1) / 2, z = (z0 + z1) / 2;
            Flat(s.ground, x0, x1, z0, z1, OverPave, Pal.Leaf);
            Flat(s.ground, x - .7f, x + .7f, z0, z1, OverPave + .01f, Pal.Beige);
            Flat(s.ground, x0, x1, z - .7f, z + .7f, OverPave + .01f, Pal.Beige);
            var dice = new System.Random(4);
            for (int i = 0; i < 4; i++)
            {
                var at = V(x + (i % 2 == 0 ? -2.6f : 2.6f), Pave, z + (i < 2 ? -2.6f : 2.6f));
                if (coast) FarPalm(s.props, at, dice); else Green(s.props, at, i, false);
            }
            Bench(s.props, V(x + 1.6f, Pave, z + 1.15f), 0);
            Planter(s.props, V(x, Pave, z), 1);
        }

        /// Bir parsel. Yerel eksen: x binanın kenarı boyunca, z binadan dışarı. other: köşedeki öbür parselin yapı uzaklığı.
        static void Lot(Site s, Vector3 at, float yaw, float length, float gap, float deep, float other, bool coast, int seed)
        {
            var dice = new System.Random(seed);
            MeshKit g = s.ground, k = s.props;
            bool back = yaw == 0;
            float end = gap + deep;
            Service(s, at, yaw, length, gap, other);
            g.Push(at, yaw); k.Push(at, yaw);

            // binanın dibinde alçak çalılar
            for (float x = 1.6f; x < length - 1; x += 4.2f) { k.Box(V(x, .06f, .84f), V(1.7f, .22f, .46f), coast ? Pal.WoodWhite : Pal.Brick, 0); k.Box(V(x, .24f, .86f), V(1.54f, .22f, .36f), Pal.LeafDark, .08f); }

            // otopark
            float z0 = gap + .3f, z1 = end - .3f, bay = 1.85f;
            float room = back ? length : length - (coast ? 6 : .5f); // sahilde yandaki kanat salonun önüne kadar uzanmaz
            int bays = Mathf.FloorToInt((room - .6f) / bay);
            Flat(g, .1f, .5f + bays * bay, z0, z1, OverPave, Pal.Asphalt);
            for (int i = 0; i <= bays; i++) g.Box(V(.3f + i * bay, OverPave + .003f, (z0 + z1) / 2), V(.08f, .01f, z1 - z0 - .5f), Pal.White, 0);
            int parked = seed;
            for (int i = 0; i < bays; i++)
            {
                var p = V(.3f + (i + .5f) * bay, Pave, (z0 + z1) / 2);
                if (i == bays / 3) { Dumpster(k, p + V(-.05f, 0, .5f), Pal.GreenDark); Dumpster(k, p + V(0, 0, -.75f), Pal.Navy); }
                else if (i == bays - 1) { Boxed(k, p + V(-.3f, 0, .3f), 9, .8f); Boxed(k, p + V(.45f, 0, .5f), -7, .7f); Boxed(k, p + V(-.2f, .8f, .3f), 20, .6f); k.Cylinder(p + V(.2f, 0, -.6f), .3f, .84f, Pal.Navy, 10, .03f); }
                else if (dice.Next(100) < 58)
                {
                    var car = CarShapes.Pick(coast ? District.Coast : District.Market, parked++, parked: true);
                    Parked(k, p, dice.Next(2) * 180 + dice.Next(-3, 4), car.kind, car.paint);
                    dice.Next(7); dice.Next(5); // diğer çevre parçalarının sırası aynı kalsın
                }
            }

            // arkasında duvar ya da çit, onun ardında ağaçlı şerit
            for (float x = 0; x < length - .2f; x += 3.2f)
            {
                float wide = Mathf.Min(3.2f, length - x);
                if (coast) Hedge(k, V(x + wide / 2, Pave, end + .5f), 0, wide - .15f);
                else Wall(k, V(x + wide / 2, Pave, end + .5f), wide);
            }
            Flat(g, 0, length, end + 1.1f, end + 6, OverPave, Pal.Leaf);
            int n = 0;
            for (float x = 1.4f; x < length - .6f; x += coast ? 3.9f : 3.3f, n++) Green(k, V(x, Pave, end + (coast ? 2.9f : 2.3f) + n % 2 * 1.8f), n + seed, coast);
            if (coast && !back) // kanadın bittiği yerde yapı yok, otopark da yok: küçük bahçe
                { Green(k, V(length - 3, Pave, gap + 3), 2, true); for (int i = 0; i < 2; i++) { Planter(k, V(length - 1.2f, Pave, gap + 2.6f + i * 2.4f), i); Planter(k, V(length - 4.7f, Pave, gap + 2.6f + i * 2.4f), i + 1); } }
            g.Pop(); k.Pop();
        }

        /// Parselin servis yolu ve kaldırım taşları; yol köşede öbür parselinkine bağlanır.
        static void Service(Site s, Vector3 at, float yaw, float length, float gap, float other, Pal road = Pal.Asphalt)
        {
            var g = s.ground; bool back = yaw == 0;
            float lane = gap - 1.5f, turn = other - 1.5f, x0 = back ? 0 : -turn, x1 = back ? length + LaneIn : length;
            g.Push(at, yaw);
            Flat(g, x0, x1, LaneIn, lane, OverPave, road);
            Kerb(g, back ? 0 : -LaneIn, x1, LaneIn);
            Kerb(g, x0, back ? length + turn : length, lane);
            for (float x = 1; x < length - .5f; x += 2.2f) g.Box(V(x, OverPave + .003f, (LaneIn + lane) / 2), V(1, .01f, .08f), Pal.RoadLine, 0);
            g.Pop();
        }

        /// Plate'in kenarı pahsız olanı: bu kadar yerde çok daha az nokta.
        static void Flat(MeshKit k, float x0, float x1, float z0, float z1, float top, Pal p) => k.Box(V((x0 + x1) / 2, (top + Deep) / 2, (z0 + z1) / 2), V(x1 - x0, top - Deep, z1 - z0), p, 0);

        /// Yolun kenar taşı, x boyunca.
        static void Kerb(MeshKit k, float x0, float x1, float z)
        {
            for (float x = x0; x < x1 - .05f; x += 3) { float l = Mathf.Min(3, x1 - x); k.Box(V(x + l / 2, Pave + .02f, z), V(l - .03f, .08f, .16f), Pal.Curb, 0); }
        }

        static void Parked(MeshKit k, Vector3 at, float yaw, CarKind kind, Pal paint)
        {
            k.Push(at, yaw);
            CarShapes.Parked(k, kind, paint);
            k.Pop();
        }

        /// Tekerlekli çöp konteyneri.
        static void Dumpster(MeshKit k, Vector3 at, Pal p)
        {
            k.Push(at);
            k.Box(V(0, .55f, 0), V(1.36f, .78f, .8f), p, .04f); k.Box(V(0, .97f, 0), V(1.44f, .08f, .88f), Pal.Charcoal, .03f);
            foreach (float x in new[] { -.4f, 0, .4f }) k.Box(V(x, .55f, -.41f), V(.06f, .7f, .04f), p, 0);
            foreach (float x in new[] { -.55f, .55f }) foreach (float z in new[] { -.28f, .28f }) k.Box(V(x, .08f, z), V(.08f, .16f, .16f), Pal.Black, 0);
            k.Pop();
        }

        /// Karton koli, bandıyla.
        static void Boxed(MeshKit k, Vector3 at, float yaw, float w)
        {
            k.Push(at, yaw); k.Box(V(0, w / 2, 0), V(w, w, w), Pal.WoodLight, 0); k.Box(V(0, w / 2, 0), V(w * .16f, w + .02f, w + .02f), Pal.WoodMid, 0); k.Pop();
        }

        /// Alçak tuğla bahçe duvarı, üstünde demir korkuluk.
        static void Wall(MeshKit k, Vector3 at, float w)
        {
            k.Push(at);
            k.Box(V(0, .3f, 0), V(w, .6f, .24f), Pal.Brick, 0); k.Box(V(0, .63f, 0), V(w, .07f, .32f), Pal.Cream, 0);
            k.Box(V(-w / 2 + .15f, .55f, 0), V(.32f, 1.1f, .34f), Pal.BrickDark, 0); k.Box(V(-w / 2 + .15f, 1.12f, 0), V(.4f, .08f, .42f), Pal.Cream, 0);
            k.Box(V(.15f, 1.02f, 0), V(w - .3f, .04f, .04f), Pal.Iron, 0);
            for (float x = -w / 2 + .5f; x < w / 2; x += .42f) k.Tube(new[] { V(x, .65f, 0), V(x, 1.02f, 0) }, .015f, Pal.Iron, 3, false);
            k.Pop();
        }

        /// Çarşıda yuvarlak ağaç, sahilde palmiye.
        internal static void Green(MeshKit k, Vector3 at, int seed, bool coast)
        {
            if (coast) { Palm(k, at, 3.2f + seed % 3 * .3f, seed * 67); return; }
            k.Push(at, seed * 50);
            k.Rod(Vector3.zero, V(0, 1.3f, 0), .1f, Pal.WoodDark, 5);
            k.Ellipsoid(V(0, 1.85f, 0), V(.95f, .85f, .95f), seed % 2 == 0 ? Pal.Leaf : Pal.LeafDark, 9, 5);
            k.Ellipsoid(V(.35f, 2.4f, .15f), V(.6f, .55f, .6f), seed % 2 == 0 ? Pal.LeafDark : Pal.Leaf, 7, 4);
            k.Pop();
        }

        // ---------- zemin ----------
        static void Plate(MeshKit k, float x0, float x1, float z0, float z1, float top, Pal p) =>
            k.Box(V((x0 + x1) / 2, (top + Deep) / 2, (z0 + z1) / 2), V(x1 - x0, top - Deep, z1 - z0), p, .04f);

        /// Taş döşemenin derzleri.
        static void Seams(MeshKit k, float x0, float x1, float z0, float z1, float step, Pal p)
        {
            for (float x = x0 + step; x < x1 - .2f; x += step) k.Box(V(x, Pave, (z0 + z1) / 2), V(.035f, .008f, z1 - z0 - .1f), p, .001f);
            for (float z = z0 + step; z < z1 - .2f; z += step) k.Box(V((x0 + x1) / 2, Pave, z), V(x1 - x0 - .1f, .008f, .035f), p, .001f);
        }

        /// Rıhtımın taş kenarı. along: x boyunca mı?
        static void Lip(MeshKit k, float a, float b, float at, bool along)
        {
            for (float p = a; p < b; p += 1.5f)
            {
                float l = Mathf.Min(1.5f, b - p), c = p + l / 2;
                k.Box(along ? V(c, Pave - .02f, at + .1f) : V(at + .1f, Pave - .02f, c), along ? V(l - .03f, .16f, .5f) : V(.5f, .16f, l - .03f), Pal.Curb, .03f);
            }
        }

        static void Road(MeshKit k, float x, float wide, float z0, float z1)
        {
            Plate(k, x - wide / 2 - .3f, x + wide / 2 + .3f, z0, z1, RoadTop, Pal.Asphalt);
            for (int e = -1; e <= 1; e += 2)
                for (float z = z0; z < z1 - .1f; z += 1.2f) k.Box(V(x + e * (wide / 2 + .15f), -.2f, z + .6f), V(.3f, .32f, 1.17f), Pal.Curb, .03f);
            for (float z = z0 + .6f; z < z1; z += 1.9f) if (Mathf.Abs(z) > 2.2f) k.Box(V(x, RoadTop + .003f, z), V(.09f, .01f, .95f), Pal.RoadLine, .002f);
            for (int i = 0; i < 6; i++) k.Box(V(x - wide / 2 + (i + .5f) * wide / 6, RoadTop + .003f, 0), V(wide / 6 - .24f, .01f, 2.4f), Pal.White, .002f); // kapının önünde yaya geçidi
        }

        static void Waves(MeshKit k, float x0, float x1, float z0, float z1, float y, int n, int seed, Pal color = Pal.MirrorBlue, float thick = .07f)
        {
            var dice = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)dice.NextDouble()), z = Mathf.Lerp(z0, z1, (i + (float)dice.NextDouble()) / n), l = .8f + (float)dice.NextDouble() * 1.6f;
                Crest(k, V(x, y, z), l, thick, color);
                Crest(k, V(x + l * .4f, y, z - .22f), l * .6f, thick * .7f, color);
            }
        }

        /// Çevrenin dışında kalan her yer sudur; en uzak bakışta bile kenarı görünmez. Uzaktaki dalgalar seyrektir.
        static void Water(Site s, float top, Pal p, float shore = Seen)
        {
            s.water.Box(V(0, (top + Deep) / 2, 0), V(Sea * 2, top - Deep, Sea * 2), p, 0);
            for (int i = 0; i < 3; i++) Waves(s.waves[i], -Seen, Seen, -Seen, shore, top + .008f, 70, 31 + i, p == Pal.Teal ? Pal.White : Pal.MirrorBlue, .09f);
        }
        /// Suyun ve dalgaların ortadan uzaklığı, metre. Kamera en uzaktayken köşeler 95 metreye varır.
        public const float Sea = 120;
        const float Seen = 62;

        /// Gece suya vuran ışık: x0-x1, z0-z1 arasında n çizgi.
        static void Glints(Site s, float x0, float x1, float z0, float z1, float y, int n)
        {
            var dice = new System.Random(9);
            s.shine.S = Sub.Glow;
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)dice.NextDouble()), z = Mathf.Lerp(z1, z0, (float)dice.NextDouble());
                s.shine.Box(V(x, y, z), V(.4f + (float)dice.NextDouble() * .9f, .008f, .09f), Pal.GlowWarm, .002f);
            }
        }

        static void Afloat(Site s, Vector3 at, float yaw, float l, Pal hull, Pal trim, bool cabin, int rig = 0)
        {
            var k = new MeshKit();
            Boat(k, Vector3.zero, 0, l, hull, trim, cabin);
            SurroundingModels.Rig(k, l, cabin, rig, trim);
            s.boats.Add((k, at, yaw));
        }
        /// Açıkta sallanan, tepesi yanan şamandıra.
        static void Buoy(Site s, Vector3 at)
        {
            var k = new MeshKit();
            Built(k, "buoy");
            s.boats.Add((k, at, 0));
        }

        /// Dalganın sırtı: ortası kalın, uçları incelip geriye kıvrılan ince şerit.
        internal static void Crest(MeshKit k, Vector3 at, float l, float thick, Pal p)
        {
            const int n = 6;
            var pts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * 2 - 1, half = thick * .8f * (1 - t * t);
                foreach (float e in new[] { -1f, 1 }) { pts.Add(at + V(t * l / 2, .006f, e * half - t * t * l * .09f)); uvs.Add(Palette.UV(p)); }
                if (i < n) tris.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 3, i * 2, i * 2 + 3, i * 2 + 2 });
            }
            k.Raw(pts, uvs, tris, Vector3.up);
        }

        // ---------- küçük eşyalar ----------
        static void Lamp(MeshKit k, Site s, Vector3 at, int side, bool light)
        {
            const float h = 3; float x = at.x;
            k.Lathe2(x, at.y, at.z);
            k.Rod(at, V(x, h, at.z), .04f, Pal.Iron, 8);
            k.Rod(V(x, h - .05f, at.z), V(x + side * .55f, h + .1f, at.z), .03f, Pal.Iron, 8);
            k.Box(V(x + side * .62f, h + .09f, at.z), V(.3f, .06f, .17f), Pal.Iron, .02f);
            var old = k.S; k.S = Sub.Glow;
            k.Box(V(x + side * .62f, h + .05f, at.z), V(.22f, .03f, .12f), Pal.GlowWarm, .008f);
            k.S = old;
            float hx = x + side * .62f;
            if (light) s.lamps.Add(V(hx, h - .4f, at.z));
            if (s.road != null && Mathf.Abs(hx - s.road.x) <= s.road.wide * .5f + .35f)
            {
                s.lampSpots.Add(V(s.road.x + Mathf.Sign(hx - s.road.x) * s.road.wide * .3f, RoadTop, at.z));
                s.posts.Add((V(x, 0, at.z), side));
            }
            else
                s.lampSpots.Add(V(hx, at.y, at.z));
        }

        /// Teknenin burnu +z'dedir, y = 0 suyun yüzü. Modeller Blender'da kurulur (Tools/make_harbor_exterior.py): kaptan köşklüsü 4,4 metre, sandal 2,6; boya burada seçilir.
        internal static void Boat(MeshKit k, Vector3 at, float yaw, float l, Pal hull, Pal trim, bool cabin)
        {
            k.Push(at, yaw, l / (cabin ? 4.4f : 2.6f));
            Built(k, cabin ? "trawler" : "skiff", hull, trim);
            k.Pop();
        }
        /// Blender modeli; A ve B dışındaki adlar doğrudan Palette rengidir.
        internal static void Built(MeshKit k, string model, Pal a = default, Pal b = default) =>
            k.Model(ModelFile.Get(model), n => n == "A" ? a : n == "B" ? b : Enum.Parse<Pal>(n));

        /// Martının gövdesi, +z'ye uçar. Kanatları ayrı parçadır (StreetLife çırpar).
        public static void Gull(MeshKit k)
        {
            k.Ellipsoid(Vector3.zero, V(.07f, .06f, .2f), Pal.White, 10, 7);
            k.Ellipsoid(V(0, .045f, .2f), V(.05f, .05f, .06f), Pal.White, 9, 6);
            k.Box(V(0, .035f, .28f), V(.02f, .02f, .07f), Pal.Orange, .006f);
            k.Box(V(0, .01f, -.23f), V(.09f, .012f, .12f), Pal.Charcoal, .004f);
        }
        /// Tek kanat, gövdeye değdiği yerden dışa doğru. side: 1 sağ, -1 sol.
        public static void GullWing(MeshKit k, int side)
        {
            Vector2[] o = { new(0, .08f), new(.26f, .12f), new(.56f, -.02f), new(.3f, -.05f), new(0, -.08f) };
            if (side < 0) { for (int i = 0; i < o.Length; i++) o[i].x *= -1; System.Array.Reverse(o); }
            k.Slab(o, 0, .012f, Pal.LightGray, .003f);
            k.Box(V(side * .47f, .006f, .01f), V(.12f, .016f, .05f), Pal.Charcoal, .003f);
        }

        internal static void Crate(MeshKit k, Vector3 at, float yaw, float w)
        {
            k.Push(at, yaw);
            k.Box(V(0, w * .47f, 0), V(w - .05f, w * .94f, w - .05f), Pal.WoodLight, .01f);
            foreach (float y in new[] { .08f, .47f, .86f }) k.Box(V(0, w * y, 0), V(w, w * .13f, w), Pal.WoodMid, .012f);
            k.Pop();
        }
        static void Barrel(MeshKit k, Vector3 at, Pal p)
        {
            k.Push(at);
            k.Lathe(new[] { new Vector2(0, 0), new(.24f, 0), new(.29f, .2f), new(.31f, .42f), new(.29f, .64f), new(.24f, .84f), new(.2f, .84f), new(0, .8f) }, 14, p);
            foreach (float y in new[] { .16f, .62f }) k.Lathe(new[] { new Vector2(.28f, y), new(.305f, y), new(.31f, y + .06f), new(.28f, y + .06f) }, 14, Pal.Iron);
            k.Pop();
        }
        static void Bollard(MeshKit k, Vector3 at) { k.Cylinder(at, .12f, .34f, Pal.Iron, 10); k.Ellipsoid(at + V(0, .38f, 0), V(.17f, .09f, .17f), Pal.Iron, 10, 6); }
        static void Rope(MeshKit k, Vector3 at)
        {
            var pts = new Vector3[34];
            for (int i = 0; i < pts.Length; i++) { float a = i * .56f, r = .42f - i * .004f; pts[i] = at + V(Mathf.Cos(a) * r, .05f + i * .006f, Mathf.Sin(a) * r); }
            k.Tube(pts, .045f, Pal.BeigeDark, 6);
        }

        internal static void Warehouse(Site s, int wallIdx, MeshKit k, Vector3 at, float yaw, float w, float d, float h, Pal wall)
        {
            float rise = w * .24f, z = -d / 2;
            k.Push(at, yaw);
            k.Box(V(0, h / 2, 0), V(w, h, d), wall, .03f);
            foreach (float e in new[] { -1f, 1 })
            {
                Gable(k, w, h, rise, e * d / 2, wall);
                k.Push(V(e * w / 4, h + rise / 2, 0), Quaternion.Euler(0, 0, -e * Mathf.Atan2(rise, w / 2) * Mathf.Rad2Deg));
                k.Box(V(e * .1f, .05f, 0), V(Mathf.Sqrt(w * w / 4 + rise * rise) + .3f, .12f, d + .5f), Pal.Zinc, .02f);
                k.Pop();
            }
            k.Box(V(0, 1.2f, z - .03f), V(2.3f, 2.4f, .08f), Pal.WoodDark, .02f);
            foreach (float x in new[] { -.55f, .55f }) k.Box(V(x, 1.2f, z - .07f), V(1, 2.2f, .05f), Pal.GreenDark, .015f);
            foreach (float x in new[] { -w * .34f, w * .34f }) Pane(s, wallIdx, k, V(x, 2, z - .02f), .9f, .7f, x < 0);
            k.Pop();
        }
        /// Çatının üçgen yüzü.
        internal static void Gable(MeshKit k, float w, float h, float rise, float z, Pal p)
        {
            var uv = Palette.UV(p);
            k.Raw(new List<Vector3> { V(-w / 2, h, z), V(0, h + rise, z), V(w / 2, h, z) }, new List<Vector2> { uv, uv, uv }, z < 0 ? new List<int> { 0, 1, 2 } : new List<int> { 0, 2, 1 }, V(0, 0, Mathf.Sign(z)));
        }

        /// Kolu yerel +z'ye uzanır.
        internal static void Crane(MeshKit k, Vector3 at, float yaw) { k.Push(at, yaw); Built(k, "crane"); k.Pop(); }
        /// Kapısı yerel -z'de.
        internal static void Lighthouse(MeshKit k, Vector3 at, float yaw) { k.Push(at, yaw); Built(k, "lighthouse"); k.Pop(); }

        static void Planter(MeshKit k, Vector3 at, int seed)
        {
            k.Push(at, seed * 40);
            k.Box(V(0, .2f, 0), V(.8f, .4f, .8f), Pal.Brick, .04f);
            k.Rod(V(0, .3f, 0), V(0, .85f, 0), .05f, Pal.WoodDark, 6);
            k.Ellipsoid(V(0, 1.1f, 0), V(.42f, .4f, .42f), seed % 2 == 0 ? Pal.Leaf : Pal.LeafDark, 10, 8);
            k.Pop();
        }

        internal static void Bench(MeshKit k, Vector3 at, float yaw)
        {
            k.Push(at, yaw);
            for (int i = 0; i < 3; i++) k.Box(V(0, .44f, (i - 1) * .15f), V(1.6f, .05f, .12f), Pal.WoodLight, .012f);
            for (int i = 0; i < 2; i++) k.Box(V(0, .62f + i * .17f, .25f), V(1.6f, .12f, .05f), Pal.WoodLight, .012f);
            foreach (float x in new[] { -.65f, .65f }) k.Box(V(x, .3f, .06f), V(.06f, .6f, .44f), Pal.Iron, .015f);
            k.Pop();
        }

        static void Hedge(MeshKit k, Vector3 at, float yaw, float l) { k.Push(at, yaw); k.Box(V(0, .35f, 0), V(l, .7f, .6f), Pal.LeafDark, .12f); k.Box(V(0, .66f, 0), V(l - .1f, .12f, .5f), Pal.Leaf, .06f); k.Pop(); }

        static void Palm(MeshKit k, Vector3 at, float h, float yaw)
        {
            k.Push(at, yaw);
            var pts = new Vector3[6];
            for (int i = 0; i < 6; i++) { float t = i / 5f; pts[i] = V(t * t * .5f, t * h, 0); }
            k.Tube(pts, .11f, Pal.WoodMid, 8);
            k.Ellipsoid(V(0, .06f, 0), V(.22f, .14f, .22f), Pal.WoodMid, 8, 6);
            var top = pts[5];
            for (int i = 0; i < 9; i++) k.Leaf(top, i * 40 + 11, 1.65f + i % 3 * .15f, .24f, .5f, 1.15f, Pal.Leaf, Pal.LeafDark);
            for (int i = 0; i < 3; i++) k.Ellipsoid(top + Quaternion.Euler(0, i * 120, 0) * V(.13f, -.1f, 0), Vector3.one * .09f, Pal.WoodDark, 8, 6);
            k.Pop();
        }
    }
}
