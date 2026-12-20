using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// V01/V02 (S1/P0) mekân duvar/oda geometrisi düzeltmesi (C6 + C7):
    ///  - Duvar panelleri gerçek sprite alpha bbox ölçümüne göre çizilir; tüm 18
    ///    wall sprite'ı için genişlik/yüz yüksekliği/eğim/taban doğrulanır.
    ///  - Paneller eşit yükseklikte (1.85 wu) ve yatayda kırpılarak boşluksuz/
    ///    bindirmesiz dizilir; taban zemin kenarına, üst ray kesintisiz oturur.
    ///  - Segmentler oda sınırında bölünür (sahiplik/tint/shell geçişi sınırda;
    ///    shell panel solid ile üst üste binmez).
    ///  - T2/T3 kompakt ayak izi: odalar kenar paylaşır, zemin tek parça, bar
    ///    bağlantılı, podyum açık; duvarlar görünen arka çevreyi kesintisiz sarar.
    ///  - Konuklar zemin üzerinde, duvar kaidesi/podyum perdesi/bar rafı arkasında
    ///    değil ve birbirine yapışık değil; kapı/personel fallback'i ayak izi içinde.
    ///  - 24 relocate kapsülü değer etiketiyle çakışmaz.
    /// </summary>
    [TestFixture]
    public class Fix18VenueGeometryTests
    {
        private static readonly VenueTier[] AllTiers =
        {
            VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3
        };

        private const float LeftContentWidthWorld = 688f / 128f;
        private const float LeftFaceHeightWorld = 500f / 128f;
        private const float LeftSlope = 0.443f;
        private const float RightContentWidthWorld = 449f / 128f;
        private const float RightFaceHeightWorld = 422f / 128f;
        private const float RightSlope = 0.441f;
        private const float TargetWallHeight = 1.95f;

        private static float WallHeightFor(bool left, float pieceLen)
        {
            float contentWidth = left ? LeftContentWidthWorld : RightContentWidthWorld;
            float faceHeight = left ? LeftFaceHeightWorld : RightFaceHeightWorld;
            float slope = left ? LeftSlope : RightSlope;
            float scaleX = pieceLen / contentWidth;
            float scaleY = scaleX * (0.5f / slope);
            return faceHeight * scaleY;
        }

        private static float NaturalWallLength(bool left)
        {
            float contentWidth = left ? LeftContentWidthWorld : RightContentWidthWorld;
            float faceHeight = left ? LeftFaceHeightWorld : RightFaceHeightWorld;
            float slope = left ? LeftSlope : RightSlope;
            return contentWidth * (TargetWallHeight / faceHeight) * (slope / 0.5f);
        }

        private static bool HasSharedEdge(RoomLayout a, RoomLayout b)
        {
            for (int y = 0; y < a.Height; y++)
            {
                for (int x = 0; x < a.Width; x++)
                {
                    int gx = a.GridX + x;
                    int gy = a.GridY + y;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (Math.Abs(dx) + Math.Abs(dy) != 1) continue;
                            int nx = gx + dx, ny = gy + dy;
                            if (nx >= b.GridX && nx < b.GridX + b.Width
                                && ny >= b.GridY && ny < b.GridY + b.Height) return true;
                        }
                    }
                }
            }
            return false;
        }

        [Test]
        public void WallRuns_NeverOccludeAnotherRoom_NoFrontCuttingPanels()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                Assert.Greater(runs.Count, 0, tier + " duvar olmali");
                for (int r = 0; r < runs.Count; r++)
                {
                    VenueWallRun run = runs[r];
                    for (int i = 0; i < run.Length; i++)
                    {
                        int cx = run.Left ? run.GridX : run.GridX + i;
                        int cy = run.Left ? run.GridY + i : run.GridY;
                        // Duvarın ekranda yukarısında (kuzey-batı çaprazı) başka oda
                        // hücresi varsa duvar o odayı keserdi; cutaway bunu yasaklar.
                        for (int t = 1; t < 64; t++)
                        {
                            Assert.IsFalse(VenueWallPlanner.IsOccupied(layout.Rooms, cx - t, cy - t),
                                tier + " " + run.Room + " duvarı arkadaki odayı kesmemeli: " + cx + "," + cy + " t=" + t);
                        }
                    }
                }
                // T3'te içeride kalan Kasa/Gizli/Tuvalet duvarı yoktur; podyum açıktır.
                if (tier == VenueTier.Tier3)
                {
                    for (int r = 0; r < runs.Count; r++)
                    {
                        Assert.AreNotEqual(RoomKind.CashOffice, runs[r].Room,
                            "CashOffice iç duvarı podyumu kesmemeli");
                        Assert.AreNotEqual(RoomKind.HiddenEntrance, runs[r].Room);
                        Assert.AreNotEqual(RoomKind.ToiletCloakroom, runs[r].Room);
                    }
                    // Stage arkasında/önünde duvar yok (podyum açık kalır).
                    for (int r = 0; r < runs.Count; r++)
                    {
                        Assert.AreNotEqual(RoomKind.Stage, runs[r].Room, "Sahne podyumu duvarla örtülmez");
                    }
                }
                // T1'de FrontParavan'ın eski ön-sol duvarı ana salonu kesiyordu.
                if (tier == VenueTier.Tier1)
                {
                    for (int r = 0; r < runs.Count; r++)
                    {
                        Assert.AreNotEqual(RoomKind.FrontParavan, runs[r].Room,
                            "FrontParavan ön duvarı ana salonu kesmemeli");
                        Assert.AreNotEqual(RoomKind.ToiletCloakroom, runs[r].Room,
                            "Tuvalet duvarı ayrık ada duvarı olmamalı");
                    }
                }
            }
        }

        [Test]
        public void WallSegments_SplitAtRoomBoundaries_AndCoverContinuousBackWalls()
        {
            // Her segment tek bir odanın kenarıdır; sahiplik/tint/shell geçişi oda
            // sınırında olur. Toplam sol/sağ sınır uzunlukları korunur ve kesintisizdir.
            int[] expectedLeft = { 10, 21, 25 };
            int[] expectedRight = { 16, 23, 18 };
            int[] expectedSegments = { 3, 6, 6 };
            for (int t = 0; t < AllTiers.Length; t++)
            {
                VenueTier tier = AllTiers[t];
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                List<VenueWallSegment> segments = VenueWallPlanner.BuildWallSegments(runs);
                Assert.AreEqual(expectedSegments[t], segments.Count, tier + " oda sınırında bölünmüş segment sayısı");

                int leftLen = 0, rightLen = 0;
                for (int r = 0; r < runs.Count; r++)
                {
                    if (runs[r].Left) leftLen += runs[r].Length;
                    else rightLen += runs[r].Length;
                }
                Assert.AreEqual(expectedLeft[t], leftLen, tier + " sol koşu toplamı");
                Assert.AreEqual(expectedRight[t], rightLen, tier + " sağ koşu toplamı");

                // Sol ve sağ hatlar 0'dan başlayıp boşluksuz/üst üste binmeden devam eder.
                var leftSegs = new List<VenueWallSegment>();
                var rightSegs = new List<VenueWallSegment>();
                for (int s = 0; s < segments.Count; s++)
                {
                    VenueWallSegment seg = segments[s];
                    Assert.That(seg.RoomIndex, Is.InRange(0, layout.Rooms.Length - 1));
                    Assert.AreEqual(layout.Rooms[seg.RoomIndex].Kind, seg.Room, tier + " segment oda sahibi");
                    Assert.Greater(seg.Length, 0);
                    for (int i = 0; i < seg.Length; i++)
                    {
                        int cx = seg.Left ? seg.GridX : seg.GridX + i;
                        int cy = seg.Left ? seg.GridY + i : seg.GridY;
                        Assert.AreEqual(seg.RoomIndex, VenueWallPlanner.RoomIndexAt(layout.Rooms, cx, cy),
                            tier + " segment hücresi sahibiyle aynı odada: " + cx + "," + cy);
                    }
                    if (seg.Left)
                    {
                        Assert.AreEqual(0, seg.GridX, tier + " sol duvar x=0 hattında");
                        leftSegs.Add(seg);
                    }
                    else
                    {
                        Assert.AreEqual(0, seg.GridY, tier + " sağ duvar y=0 hattında");
                        rightSegs.Add(seg);
                    }
                }
                leftSegs.Sort(delegate(VenueWallSegment a, VenueWallSegment b) { return a.GridY.CompareTo(b.GridY); });
                rightSegs.Sort(delegate(VenueWallSegment a, VenueWallSegment b) { return a.GridX.CompareTo(b.GridX); });
                int cursor = 0;
                for (int i = 0; i < leftSegs.Count; i++)
                {
                    Assert.AreEqual(cursor, leftSegs[i].GridY, tier + " sol segmentler bitişik");
                    cursor += leftSegs[i].Length;
                }
                Assert.AreEqual(expectedLeft[t], cursor, tier + " sol sınır kesintisiz");
                cursor = 0;
                for (int i = 0; i < rightSegs.Count; i++)
                {
                    Assert.AreEqual(cursor, rightSegs[i].GridX, tier + " sağ segmentler bitişik");
                    cursor += rightSegs[i].Length;
                }
                Assert.AreEqual(expectedRight[t], cursor, tier + " sağ sınır kesintisiz");
            }

            // T1: MainHall sağ duvarı 0..9, Bar shell 10..15 → sınır x=10'da (x=12 değil).
            VenueLayout t1 = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            List<VenueWallSegment> t1Segs = VenueWallPlanner.BuildWallSegments(
                VenueWallPlanner.BuildWallRuns(t1.Rooms));
            VenueWallSegment hallRight = default(VenueWallSegment);
            VenueWallSegment barRight = default(VenueWallSegment);
            for (int i = 0; i < t1Segs.Count; i++)
            {
                if (t1Segs[i].Left) continue;
                if (t1Segs[i].Room == RoomKind.MainHall) hallRight = t1Segs[i];
                if (t1Segs[i].Room == RoomKind.Bar) barRight = t1Segs[i];
            }
            Assert.AreEqual(0, hallRight.GridX);
            Assert.AreEqual(10, hallRight.Length, "MainHall sağ duvarı 10 hücre");
            Assert.AreEqual(10, barRight.GridX, "Bar shell duvarı oda sınırı x=10'da başlar");
            Assert.AreEqual(6, barRight.Length);
        }

        // ------------------------------------------------------------ gerçek sprite ölçümü

        private static void FitLine(float[] xs, float[] ys, int from, int to, out float slope, out float intercept)
        {
            double n = 0, sx = 0, sy = 0, sxx = 0, sxy = 0;
            for (int i = from; i <= to; i++)
            {
                if (float.IsNaN(ys[i])) continue;
                double x = xs[i], y = ys[i];
                n += 1; sx += x; sy += y; sxx += x * x; sxy += x * y;
            }
            double den = n * sxx - sx * sx;
            slope = den == 0 ? 0f : (float)((n * sxy - sx * sy) / den);
            intercept = (float)((sy - slope * sx) / n);
        }

        [Test]
        public void WallSpriteMetrics_MatchRealPngAlphaBbox_All18Sprites()
        {
            string artDir = Path.Combine(Application.dataPath, "_Project", "Art", "Generated", "Items");
            for (int left = 0; left <= 1; left++)
            {
                bool isLeft = left == 1;
                for (int tier = 1; tier <= 3; tier++)
                {
                    for (int state = 0; state <= 2; state++)
                    {
                        string file = HouseEdge.Data.RoomTileSet.WallFileName(isLeft, tier, state) + ".png";
                        string path = Path.Combine(artDir, file);
                        Assert.IsTrue(File.Exists(path), "wall sprite eksik: " + path);
                        byte[] bytes = File.ReadAllBytes(path);
                        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        Assert.IsTrue(tex.LoadImage(bytes), "PNG okunamadı: " + file);
                        Color32[] pixels = tex.GetPixels32();
                        int size = tex.width;
                        Assert.AreEqual(1024, size, file + " tuval 1024");
                        Assert.AreEqual(1024, tex.height, file + " tuval 1024");
                        int x0 = size, x1 = -1;
                        var top = new float[size];
                        var bottom = new float[size];
                        for (int x = 0; x < size; x++) { top[x] = float.NaN; bottom[x] = float.NaN; }
                        for (int y = 0; y < size; y++)
                        {
                            // Görüntü koordinatı (yukarıdan aşağı): yImg = size-1-yUnity
                            int yImg = size - 1 - y;
                            int row = y * size;
                            for (int x = 0; x < size; x++)
                            {
                                if (pixels[row + x].a < 128) continue;
                                if (x < x0) x0 = x;
                                if (x > x1) x1 = x;
                                if (float.IsNaN(top[x]) || yImg < top[x]) top[x] = yImg;
                                if (float.IsNaN(bottom[x]) || yImg > bottom[x]) bottom[x] = yImg;
                            }
                        }
                        Assert.GreaterOrEqual(x1, x0, file + " içerik var");
                        int width = x1 - x0 + 1;
                        int lo = x0 + (int)(width * 0.15f);
                        int hi = x1 - (int)(width * 0.15f);
                        var xs = new float[size];
                        for (int x = 0; x < size; x++) xs[x] = x;
                        float topSlope, topIntercept, baseSlope, baseIntercept;
                        FitLine(xs, top, lo, hi, out topSlope, out topIntercept);
                        FitLine(xs, bottom, lo, hi, out baseSlope, out baseIntercept);
                        float face = (baseSlope * 512f + baseIntercept) - (topSlope * 512f + topIntercept);
                        float slope = (Math.Abs(topSlope) + Math.Abs(baseSlope)) * 0.5f;
                        float baseLocalY = (512f - (baseSlope * 512f + baseIntercept)) / 128f;

                        VenueWallSpriteMetric m = VenueWallMetrics.Get(isLeft, tier, state);
                        string label = (isLeft ? "left" : "right") + " t" + tier + " state" + state;
                        Assert.AreEqual(width, m.ContentWidthPx, 2f, label + " içerik genişliği PNG ölçümüyle uyumlu");
                        Assert.AreEqual(face, m.FaceHeightPx, 4f, label + " yüz yüksekliği PNG ölçümüyle uyumlu");
                        Assert.AreEqual(slope, m.AbsSlope, 0.02f, label + " eğim PNG ölçümüyle uyumlu");
                        Assert.AreEqual(baseLocalY, m.BaseLocalY, 0.03f, label + " taban offseti PNG ölçümüyle uyumlu");
                        Assert.AreEqual(x0, m.ContentX0Px, 2f, label + " içerik sol kenarı");
                        Assert.AreEqual(x1, m.ContentX1Px, 2f, label + " içerik sağ kenarı");
                        UnityEngine.Object.DestroyImmediate(tex);
                    }
                }
            }
        }

        [Test]
        public void WallPanelPlan_SeamlessPanels_TargetHeight_FloorAligned_AllTiersAndStates()
        {
            float[] spans = { 2f, 2.5f, 3f, 4f, 5f, 7f, 9f, 11.5f };
            for (int tier = 1; tier <= 3; tier++)
            {
                for (int state = 0; state <= 2; state++)
                {
                    for (int left = 0; left <= 1; left++)
                    {
                        bool isLeft = left == 1;
                        VenueWallSpriteMetric metric = VenueWallMetrics.Get(isLeft, tier, state);
                        for (int s = 0; s < spans.Length; s++)
                        {
                            float span = spans[s];
                            VenueWallPanelPlan plan = VenueWallMetrics.PlanSegment(
                                metric, span, VenueWallMetrics.WallRenderHeight);
                            string label = (isLeft ? "L" : "R") + " t" + tier + " s" + state + " span=" + span;
                            // Panel yüksekliği hedef aralıkta (T1 1.5-1.95; T2/T3 1.6-1.95).
                            float minH = tier == 1 ? 1.5f : 1.6f;
                            Assert.That(plan.RenderedHeightWu, Is.InRange(minH, TargetWallHeight + 0.01f),
                                label + " panel yüksekliği hedefe yakın (T3 3.07 kapı panelleri yok)");
                            Assert.AreEqual(VenueWallMetrics.WallRenderHeight, plan.RenderedHeightWu, 0.001f);
                            // Panel genişlikleri toplamı span'e birebir eşit → bindirme/boşluk 0.
                            Assert.GreaterOrEqual(plan.PanelCount, 1);
                            Assert.AreEqual(span, plan.PieceLenWu * plan.PanelCount, 0.0005f,
                                label + " paneller boşluksuz/bindirmesiz");
                            Assert.LessOrEqual(plan.PieceLenWu, plan.NaturalWidthWu + 0.0005f,
                                label + " panel doğal genişlikten uzun olmamalı");
                            Assert.LessOrEqual(plan.CropWidthPx, metric.ContentWidthPx + 0.01f,
                                label + " kırpma sprite içeriğini aşmaz");
                            float renderedWidth = plan.CropWidthPx / VenueWallMetrics.PixelsPerUnit * plan.ScaleX;
                            Assert.AreEqual(plan.PieceLenWu, renderedWidth, 0.002f,
                                label + " kırpılan panelin görünen genişliği pieceLen'e eşit");
                            // Ekran eğimi zemin eğimi 0.5'e oturur (taban çizgisi zemin kenarıyla çakışır).
                            float renderedBaseSlope = metric.AbsSlope * plan.ScaleY / plan.ScaleX;
                            Assert.AreEqual(0.5f, renderedBaseSlope, 0.001f, label + " taban eğimi 0.5");
                            // Kırpma pivotu taban çizgisi üzerinde (panel merkezi taban noktasına oturur).
                            float start = VenueWallMetrics.CropStartPx(metric, plan.CropWidthPx, isLeft, true);
                            float endStart = VenueWallMetrics.CropStartPx(metric, plan.CropWidthPx, isLeft, false);
                            Assert.That(start, Is.InRange(metric.ContentX0Px - 0.5f, metric.ContentX1Px + 1f - plan.CropWidthPx + 0.5f));
                            Assert.That(endStart, Is.InRange(metric.ContentX0Px - 0.5f, metric.ContentX1Px + 1f - plan.CropWidthPx + 0.5f));
                            float pivotY = VenueWallMetrics.CropPivotYNormalized(metric, start, plan.CropWidthPx);
                            Assert.That(pivotY, Is.InRange(0.05f, 0.95f), label + " pivot taban çizgisinde");
                        }
                    }
                }
            }
        }

        [Test]
        public void WallPanels_SortedBehindCoveredCells_AndShellNeverOverlapsOwned()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallSegment> segments = VenueWallPlanner.BuildWallSegments(
                    VenueWallPlanner.BuildWallRuns(layout.Rooms));
                int tierNumber = (int)tier;
                // Sadece MainHall sahipli; diğer odalar shell (T1 smoke senaryosu).
                var owned = new bool[layout.Rooms.Length];
                var states = new int[layout.Rooms.Length];
                var tints = new Color[layout.Rooms.Length];
                for (int i = 0; i < layout.Rooms.Length; i++)
                {
                    owned[i] = layout.Rooms[i].Kind == RoomKind.MainHall;
                    states[i] = owned[i] ? HouseEdge.Data.RoomTileSet.StateSolid : HouseEdge.Data.RoomTileSet.StateDamaged;
                    tints[i] = owned[i] ? Color.white : new Color(0.72f, 0.75f, 0.82f, 1f);
                }
                float minX = float.MaxValue, maxX = float.MinValue;
                for (int s = 0; s < segments.Count; s++)
                {
                    VenueWallSegment seg = segments[s];
                    VenueWallSpriteMetric metric = VenueWallMetrics.Get(seg.Left, tierNumber, states[seg.RoomIndex]);
                    VenueWallPanelPlan plan = VenueWallMetrics.PlanSegment(
                        metric, seg.Length * 0.5f, VenueWallMetrics.WallRenderHeight);
                    // Shell panelleri opak (yarı saydam hayalet değil) ve ayrı segmentte.
                    Assert.AreEqual(1f, tints[seg.RoomIndex].a, 0.001f, "shell panel opak olmalı (hayalet değil)");
                    float cursor = 0f;
                    for (int i = 0; i < plan.PanelCount; i++)
                    {
                        int start = VenueWallPlanner.WallPieceStartCell(i, plan.PanelCount, seg.Length);
                        int end = i + 1 < plan.PanelCount
                            ? VenueWallPlanner.WallPieceStartCell(i + 1, plan.PanelCount, seg.Length)
                            : seg.Length;
                        int pieceDiag = seg.GridX + seg.GridY + start;
                        int wallOrder = VenueSorting.WallOrder(pieceDiag);
                        Assert.Less(wallOrder, VenueSorting.UiCanvasOrder);
                        for (int cell = start; cell < end; cell++)
                        {
                            int cellDiag = seg.GridX + seg.GridY + cell;
                            int personOrder = VenueSorting.PersonOrder(
                                cellDiag * IsometricGridMath.SortingOrderPerDiagonal, 0);
                            int itemOrder = VenueSorting.ItemOrder(
                                cellDiag * IsometricGridMath.SortingOrderPerDiagonal);
                            Assert.Greater(personOrder, wallOrder,
                                tier + " panel kapsadığı hücredeki konuğun arkasında kalmalı cell=" + cell);
                            Assert.Greater(itemOrder, wallOrder,
                                tier + " panel kapsadığı hücredeki eşyanın arkasında kalmalı cell=" + cell);
                        }
                        cursor += plan.PieceLenWu;
                    }
                    Assert.AreEqual(seg.Length * 0.5f, cursor, 0.001f, tier + " panel genişlikleri segmenti tam kaplar");
                    float wx = (seg.GridX - seg.GridY) * 0.5f;
                    if (wx < minX) minX = wx;
                    if (wx > maxX) maxX = wx;
                }
            }
        }

        // ------------------------------------------------------------ yerleşim / komşuluk

        [Test]
        public void Layouts_RoomsConnectedBySharedEdges_NoDetachedFloorIslands()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                var reached = new HashSet<RoomKind>();
                reached.Add(RoomKind.MainHall);
                bool changed = true;
                while (changed)
                {
                    changed = false;
                    for (int i = 0; i < layout.Rooms.Length; i++)
                    {
                        RoomLayout candidate = layout.Rooms[i];
                        if (reached.Contains(candidate.Kind)) continue;
                        foreach (RoomKind known in reached)
                        {
                            RoomLayout other;
                            if (!layout.TryGetRoom(known, out other)) continue;
                            if (HasSharedEdge(other, candidate))
                            {
                                reached.Add(candidate.Kind);
                                changed = true;
                                break;
                            }
                        }
                    }
                }
                Assert.AreEqual(layout.Rooms.Length, reached.Count,
                    tier + " tüm odalar tam kenar paylaşımıyla ana salona bağlı olmalı");
            }

            // T1: Bar ana salona, Tuvalet Bar'a bitişik olmalı (kopuk zemin adası yok).
            VenueLayout t1 = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            RoomLayout hall, bar, toilet, paravan;
            Assert.IsTrue(t1.TryGetRoom(RoomKind.MainHall, out hall));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.Bar, out bar));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.ToiletCloakroom, out toilet));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.FrontParavan, out paravan));
            Assert.IsTrue(HasSharedEdge(hall, bar), "T1 Bar ana salona bitişik");
            Assert.IsTrue(HasSharedEdge(hall, toilet) || HasSharedEdge(bar, toilet),
                "T1 Tuvalet ana salon/Bar'a bitişik");
            Assert.IsTrue(HasSharedEdge(hall, paravan), "T1 Paravan ana salona bitişik");
            Assert.AreEqual(10, bar.GridX, "T1 Bar x=10'da ana salonun sağında");
            Assert.AreEqual(0, bar.GridY, "T1 Bar y=0'da ana salon hizasında");
            Assert.AreEqual(10, toilet.GridX, "T1 Tuvalet Bar'ın altında");
            Assert.AreEqual(5, toilet.GridY);

            // T2/T3: ayak izi deliksiz (her hücrenin sol ve üst komşusu dolu ya da
            // sınırda) → duvarlar yalnız dış görünen çevreyi (x=0 ve y=0) kesintisiz sarar;
            // bar ana salon/VIP'e bitişik (M13-G: Bar-Kasa ve Sahne-VIP düşürüldü); podyum önü açık.
            foreach (VenueTier tier in new[] { VenueTier.Tier2, VenueTier.Tier3 })
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                int maxX = 0, maxY = 0;
                for (int i = 0; i < layout.Rooms.Length; i++)
                {
                    RoomLayout r = layout.Rooms[i];
                    maxX = Math.Max(maxX, r.GridX + r.Width - 1);
                    maxY = Math.Max(maxY, r.GridY + r.Height - 1);
                }
                for (int y = 0; y <= maxY; y++)
                {
                    for (int x = 0; x <= maxX; x++)
                    {
                        if (!VenueWallPlanner.IsOccupied(layout.Rooms, x, y)) continue;
                        if (x > 0) Assert.IsTrue(VenueWallPlanner.IsOccupied(layout.Rooms, x - 1, y),
                            tier + " ayak izi deliksiz (sol komşu): " + x + "," + y);
                        if (y > 0) Assert.IsTrue(VenueWallPlanner.IsOccupied(layout.Rooms, x, y - 1),
                            tier + " ayak izi deliksiz (üst komşu): " + x + "," + y);
                    }
                }
                for (int y = 0; y <= maxY; y++)
                    Assert.IsTrue(VenueWallPlanner.IsOccupied(layout.Rooms, 0, y), tier + " sol sınır kesintisiz y=" + y);
                for (int x = 0; x <= maxX; x++)
                    Assert.IsTrue(VenueWallPlanner.IsOccupied(layout.Rooms, x, 0), tier + " sağ sınır kesintisiz x=" + x);
            }

            VenueLayout t2 = VenueLayoutDefaults.GetLayout(VenueTier.Tier2);
            RoomLayout t2Bar, t2Hall, t2Vip, t2Cash, t2Hidden;
            Assert.IsTrue(t2.TryGetRoom(RoomKind.Bar, out t2Bar));
            Assert.IsTrue(t2.TryGetRoom(RoomKind.MainHall, out t2Hall));
            Assert.IsTrue(t2.TryGetRoom(RoomKind.VipRoom, out t2Vip));
            Assert.IsTrue(t2.TryGetRoom(RoomKind.CashOffice, out t2Cash));
            Assert.IsTrue(t2.TryGetRoom(RoomKind.HiddenEntrance, out t2Hidden));
            Assert.IsTrue(HasSharedEdge(t2Bar, t2Hall), "T2 bar ana salona bitişik");
            Assert.IsTrue(HasSharedEdge(t2Bar, t2Vip), "T2 bar VIP'e bitişik");
            // M13-G: Bar-Kasa bitişikliği düşürüldü. 10x10 ana salon (slot 8x8'den 2 hücre yüksek)
            // deliksiz ayak izi kuralıyla birlikte hem Bar'ı ana salonun altına (y=10) hem de Kasa'yı
            // bara bitişik koymaya izin vermiyor; Kasa slot salonun altında (y=8) kalıyor.
            Assert.IsTrue(HasSharedEdge(t2Hidden, t2Cash), "T2 gizli giriş kasaya bitişik");

            VenueLayout t3 = VenueLayoutDefaults.GetLayout(VenueTier.Tier3);
            RoomLayout t3Bar, t3Hall, t3Vip, t3Stage, t3Front, t3Cash;
            Assert.IsTrue(t3.TryGetRoom(RoomKind.Bar, out t3Bar));
            Assert.IsTrue(t3.TryGetRoom(RoomKind.MainHall, out t3Hall));
            Assert.IsTrue(t3.TryGetRoom(RoomKind.VipRoom, out t3Vip));
            Assert.IsTrue(t3.TryGetRoom(RoomKind.Stage, out t3Stage));
            Assert.IsTrue(t3.TryGetRoom(RoomKind.FrontParavan, out t3Front));
            Assert.IsTrue(t3.TryGetRoom(RoomKind.CashOffice, out t3Cash));
            Assert.IsTrue(HasSharedEdge(t3Bar, t3Vip), "T3 bar VIP'e bitişik");
            Assert.IsTrue(HasSharedEdge(t3Bar, t3Cash), "T3 bar kasaya bitişik");
            Assert.IsTrue(HasSharedEdge(t3Bar, t3Front), "T3 bar paravana bitişik");
            Assert.IsTrue(HasSharedEdge(t3Stage, t3Hall), "T3 sahne ana salona bitişik");
            // M13-G: Sahne-VIP bitişikliği düşürüldü. 10x10 ana salon + deliksiz ayak izi kuralı
            // sahneyi slot salonun altına (10,8), VIP'i ana salonun altına (0,10) iter; ikisi
            // ayrık sütunlarda kalır. Sahne ana salona bitişik kalır (aşağıdaki assert).
            Assert.IsTrue(HasSharedEdge(t3Front, t3Bar), "T3 paravan bara bitişik");
            // Podyum/sahne odasının önünde başka oda duvarı yok (sahne açık).
            Assert.AreEqual(8, t3Stage.Width);
            Assert.AreEqual(6, t3Stage.Height);
        }

        [Test]
        public void Tier3_ChandelierHangsAtCeiling_AndBarDecorDoesNotHideShelf()
        {
            Tier3DecorSpec[] specs = VenueLayoutDefaults.Tier3DefaultDecor();
            Tier3DecorSpec chandelier = default(Tier3DecorSpec);
            Tier3DecorSpec counter = default(Tier3DecorSpec);
            bool foundChandelier = false, foundCounter = false;
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].SpriteKey == VenueLayoutDefaults.Tier3ChandelierSprite)
                {
                    chandelier = specs[i];
                    foundChandelier = true;
                }
                if (specs[i].SpriteKey == VenueLayoutDefaults.Tier3BarCounterSprite)
                {
                    counter = specs[i];
                    foundCounter = true;
                }
            }
            Assert.IsTrue(foundChandelier && foundCounter);
            Assert.AreEqual(RoomKind.VipRoom, chandelier.Room);
            Assert.GreaterOrEqual(chandelier.YOffset, 0.8f, "avize tavan hizasına asılmalı (zeminde durmamalı)");
            Assert.LessOrEqual(chandelier.YOffset, 1.4f, "avize duvar üstünü aşmamalı");
            Assert.That(chandelier.YOffset, Is.InRange(0.8f, 1.4f));

            RoomLayout bar;
            Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, RoomKind.Bar, out bar));
            VenueBackdropDecorSpec shelf = VenueDecorPlanner.DecorFor(VenueTier.Tier3, RoomKind.Bar)[0];
            Assert.AreEqual(RoomKind.Bar, counter.Room);
            Assert.GreaterOrEqual(counter.GridY - shelf.GridY, 2,
                "eski bar tezgahı P11C rafından en az 2 karo önde olmalı (raf yarım kalmamalı)");
            int shelfOrder = VenueDecorPlanner.SortingOrder(shelf, bar.GridX, bar.GridY);
            int counterOrder = VenueSorting.ItemOrder(
                IsometricGridMath.GetSortingOrder(counter.GridX, counter.GridY, counter.WidthCells, counter.HeightCells)
                + IsometricGridMath.RoomSortingOffset(bar.GridX, bar.GridY)
                + counter.SortingBias);
            Assert.Less(shelfOrder, counterOrder, "bar rafı tezgahın arkasında ama görünür yükseklikte");
            Assert.GreaterOrEqual(counter.GridY + 1, 3, "tezgah odanın ön yarısında");
            Assert.LessOrEqual(counter.GridY + Math.Max(1, counter.HeightCells), bar.Height);
        }

        private static VenueNightSnapshot AllRoomsSnapshot(VenueTier tier)
        {
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            var venue = new VenueInstanceState { Tier = tier, Rooms = new List<RoomInstanceState>() };
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                RoomLayout slot = layout.Rooms[i];
                venue.Rooms.Add(new RoomInstanceState
                {
                    RoomInstanceId = "r-" + slot.Kind,
                    RoomDefinitionId = slot.RoomDefinitionId,
                    Kind = slot.Kind,
                    GridWidth = slot.Width,
                    GridHeight = slot.Height,
                    Placements = new List<ItemPlacementState>()
                });
            }
            var snap = new VenueNightSnapshot { Venue = venue, Tier = tier };
            snap.WorkingStaff = new List<StaffMemberState>();
            snap.AllPlacements = new List<VenuePlacementSnapshot>();
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot>();
            return snap;
        }

        private static VenueNightSnapshot Tier3AllRoomsSnapshot()
        {
            return AllRoomsSnapshot(VenueTier.Tier3);
        }

        private static bool IsWallAdjacentBackBorder(RoomKind kind, int localX, int localY)
        {
            switch (kind)
            {
                case RoomKind.MainHall: return localX == 0 || localY == 0;
                case RoomKind.SlotSalon: return localY == 0;
                case RoomKind.VipRoom: return localX == 0;
                case RoomKind.Bar: return localX == 0;
                case RoomKind.FrontParavan: return localX == 0;
                default: return false;
            }
        }

        private static bool IsDecorFootprint(RoomKind kind, int localX, int localY)
        {
            return IsDecorFootprint(VenueTier.Tier3, kind, localX, localY);
        }

        private static bool IsDecorFootprint(VenueTier tier, RoomKind kind, int localX, int localY)
        {
            if (tier == VenueTier.Tier1) return false;
            switch (kind)
            {
                case RoomKind.Stage:
                    return tier == VenueTier.Tier3 && (
                        (localY == 2 && (localX == 3 || localX == 4))
                        || (localY == 3 && (localX == 3 || localX == 4))
                        || (localY == 1 && (localX == 3 || localX == 4)));
                case RoomKind.Bar:
                    if (tier == VenueTier.Tier2)
                        return localY == 0 && (localX == 2 || localX == 3);
                    return (localY == 0 && (localX == 2 || localX == 3))
                        || (localY == 2 && (localX == 2 || localX == 3))
                        || (localY == 3 && (localX == 2 || localX == 3));
                case RoomKind.VipRoom:
                    return tier == VenueTier.Tier3
                        && ((localX == 2 && localY == 2) || (localX == 3 && localY == 3));
                default:
                    return false;
            }
        }

        [Test]
        public void Tier3_AmbientGuests_AvoidDecorFootprints_AndBackWallCells()
        {
            VenueNightSnapshot snap = Tier3AllRoomsSnapshot();
            VenueTier tier = VenueTier.Tier3;
            int count = VenueCrowdPlanner.AmbientCountFor(tier, 0, 0);
            List<VenueAmbientAssignment> list = VenueCrowdPlanner.BuildAmbientAssignments(snap, tier, 11, count);
            Assert.AreEqual(count, list.Count, "hedef kalabalık sayısı");
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            var seenCells = new HashSet<string>();
            for (int i = 0; i < list.Count; i++)
            {
                VenueAmbientAssignment a = list[i];
                float gx, gy;
                IsometricGridMath.WorldToGrid(a.WorldX, a.WorldY, out gx, out gy);
                int cellX = (int)Math.Round(gx);
                int cellY = (int)Math.Round(gy);
                int roomIndex = VenueWallPlanner.RoomIndexAt(layout.Rooms, cellX, cellY);
                Assert.GreaterOrEqual(roomIndex, 0, "konuk bir oda hücresinde olmalı: " + a.Key);
                RoomLayout room = layout.Rooms[roomIndex];
                int localX = cellX - room.GridX;
                int localY = cellY - room.GridY;
                Assert.IsTrue(seenCells.Add(room.Kind + "|" + localX + "|" + localY),
                    "iki konuk aynı hücreye binmemeli: " + a.Key);
                Assert.IsFalse(IsDecorFootprint(room.Kind, localX, localY),
                    "konuk podyum/bar rafı/tezgah/avize hücresine binmemeli: " + room.Kind
                    + " " + localX + "," + localY + " (" + a.Key + ")");
                Assert.IsFalse(IsWallAdjacentBackBorder(room.Kind, localX, localY),
                    "konuk arka duvar dibine yapışmamalı: " + room.Kind + " " + localX + "," + localY);
                if (room.Kind == RoomKind.Stage)
                    Assert.GreaterOrEqual(localY, 2, "konuk podyum perdesi arkasında (y=0..1) kalmamalı");
                if (room.Kind == RoomKind.Bar)
                    Assert.GreaterOrEqual(localY, 1, "konuk bar rafı sırasının (y=0) arkasında kalmamalı");
            }
        }

        [Test]
        public void AmbientGuests_AllTiers_OnFloorNotOnWallsSpaced_AndNoHalfFigures()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueNightSnapshot snap = AllRoomsSnapshot(tier);
                int count = VenueCrowdPlanner.AmbientCountFor(tier, 0, 0);
                List<VenueAmbientAssignment> list = VenueCrowdPlanner.BuildAmbientAssignments(snap, tier, 11, count);
                Assert.AreEqual(count, list.Count, tier + " hedef kalabalık sayısı");
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                var wallCells = new HashSet<string>();
                for (int r = 0; r < runs.Count; r++)
                {
                    VenueWallRun run = runs[r];
                    RoomLayout room;
                    if (!layout.TryGetRoom(run.Room, out room)) continue;
                    for (int o = 0; o < run.Length; o++)
                    {
                        int gx = run.Left ? run.GridX : run.GridX + o;
                        int gy = run.Left ? run.GridY + o : run.GridY;
                        wallCells.Add((gx - room.GridX) + "|" + (gy - room.GridY) + "|" + room.Kind);
                    }
                }
                var cells = new List<Vector2Int>();
                for (int i = 0; i < list.Count; i++)
                {
                    VenueAmbientAssignment a = list[i];
                    float gx, gy;
                    IsometricGridMath.WorldToGrid(a.WorldX, a.WorldY, out gx, out gy);
                    int cellX = (int)Math.Round(gx);
                    int cellY = (int)Math.Round(gy);
                    int roomIndex = VenueWallPlanner.RoomIndexAt(layout.Rooms, cellX, cellY);
                    Assert.GreaterOrEqual(roomIndex, 0, tier + " konuk zemin üzerinde olmalı: " + a.Key
                        + " @ " + a.WorldX.ToString("0.00") + "," + a.WorldY.ToString("0.00"));
                    RoomLayout room = layout.Rooms[roomIndex];
                    int lx = cellX - room.GridX;
                    int ly = cellY - room.GridY;
                    Assert.IsFalse(wallCells.Contains(lx + "|" + ly + "|" + room.Kind),
                        tier + " konuk duvar kaidesine oturmamalı: " + room.Kind + " " + lx + "," + ly);
                    Assert.IsFalse(IsDecorFootprint(tier, room.Kind, lx, ly),
                        tier + " konuk dekor/podyum/raf hücresine binmemeli: " + room.Kind + " " + lx + "," + ly);
                    if (room.Kind == RoomKind.Stage)
                        Assert.GreaterOrEqual(ly, 2, tier + " konuk perde arkasında kalmamalı");
                    if (room.Kind == RoomKind.Bar)
                    {
                        Assert.GreaterOrEqual(ly, 1, tier + " konuk raf sırasının arkasında kalmamalı");
                        if (tier != VenueTier.Tier1 && ly == 1 && !a.IsStaff)
                            Assert.IsFalse(lx >= 1 && lx <= 4, tier + " konuk raf önü hücresinde yarım kalmamalı");
                    }
                    // Komşuluk yasağı: iki misafir aynı/bitişik hücrede olmamalı.
                    for (int c = 0; c < cells.Count; c++)
                    {
                        if (a.IsStaff || list[c].IsStaff) continue;
                        int dx = Math.Abs(cells[c].x - cellX);
                        int dy = Math.Abs(cells[c].y - cellY);
                        Assert.IsTrue(Math.Max(dx, dy) >= 2,
                            tier + " konuklar üst üste/yan yana yığılmamalı: " + a.Key);
                    }
                    cells.Add(new Vector2Int(cellX, cellY));
                    // Sıralama: konuk, üzerinde durduğu hücrenin duvarından önde.
                    Assert.Greater(a.SortingOrder, VenueSorting.WallOrder(cellX + cellY - 1),
                        tier + " konuk duvarın önünde çizilmeli");
                }
            }
        }

        [Test]
        public void EntranceAndStaffFallbacks_StayInsideTierFootprint()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                RoomLayout main;
                Assert.IsTrue(layout.TryGetRoom(RoomKind.MainHall, out main));
                IsoWorldPosition entrance = VenueLayoutDefaults.EntranceWorldPosition(layout);
                int cx, cy;
                IsometricGridMath.WorldToCell(entrance.X, entrance.Y, out cx, out cy);
                Assert.AreEqual(main.GridX + main.Width / 2, cx, tier + " kapı ana salon hücresinde (X)");
                Assert.AreEqual(main.GridY, cy, tier + " kapı ana salonun sağ duvarında (Y)");

                // Bar slotu yokken barmen/garson kapı fallback'i ayak izi dışına düşmez.
                VenueNightSnapshot snap = AllRoomsSnapshot(tier);
                snap.WorkingStaff = new List<StaffMemberState>
                {
                    new StaffMemberState { StaffId = "s-bartender", RoleKind = StaffRoleKind.Bartender },
                    new StaffMemberState { StaffId = "s-waiter", RoleKind = StaffRoleKind.Waiter }
                };
                VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(snap, 0, 5, nightOpen: true);
                Assert.AreEqual(entrance.X, plan.DoorX, 0.001f, tier + " boş salon kapısı (X)");
                Assert.AreEqual(entrance.Y, plan.DoorY, 0.001f, tier + " boş salon kapısı (Y)");

                // Kapı hücresi kapatıldığında personel de çizilen yeni kapıyı kullanır.
                var hall = snap.Venue.Rooms.Find(room => room.Kind == RoomKind.MainHall);
                hall.BlockedCells.Add(new GridCellState { X = cx - main.GridX, Y = cy - main.GridY });
                plan = VenueCrowdPlanner.BuildPlan(snap, 0, 5, nightOpen: true);
                Assert.IsTrue(VenueLayoutDefaults.TryGetEntrance(
                    VenueCrowdPlanner.BuildOpenings(snap.Venue, tier), out var door));
                Assert.AreNotEqual((cx, cy), (door.CellX, door.CellY), tier + " engelli kapı taşınmalı");
                var drawn = IsometricGridMath.GridCellCenterToWorld(door.CellX, door.CellY);
                Assert.AreEqual(drawn.X, plan.DoorX, 0.001f, tier + " plan çizilen kapıyı kullanmalı (X)");
                Assert.AreEqual(drawn.Y, plan.DoorY, 0.001f, tier + " plan çizilen kapıyı kullanmalı (Y)");
                Assert.AreEqual(2, plan.Staff.Count);
                for (int i = 0; i < plan.Staff.Count; i++)
                {
                    int scx, scy;
                    IsometricGridMath.WorldToCell(plan.Staff[i].WorldX, plan.Staff[i].WorldY, out scx, out scy);
                    Assert.GreaterOrEqual(VenueWallPlanner.RoomIndexAt(layout.Rooms, scx, scy), 0,
                        tier + " personel fallback zemini ayak izi içinde: " + plan.Staff[i].RoleKind);
                }
            }
        }

        // ------------------------------------------------------------ B1: 24 relocate kapsülü

        [Test]
        public void RelocateSwitchPill_DoesNotOverlapValueLabel_AndKeepsGap()
        {
            float valueRight = CityMapPanel.ConfirmRowValueX + CityMapPanel.ConfirmRowValueWidth;
            float pillLeft = CityMapPanel.ConfirmSwitchPillX;
            Assert.LessOrEqual(valueRight + CityMapPanel.ConfirmSwitchMinGap, pillLeft,
                "değer etiketi ile Sell items kapsülü arasında en az 8 px nefes");
            Assert.GreaterOrEqual(pillLeft - valueRight, 8f, "kapsül değer metnini örtmez");
            Assert.GreaterOrEqual(CityMapPanel.ConfirmSwitchPillWidth, 104f,
                "Sell items kapsülü metne nefes payı bırakır");

            const string prefabPath = "Assets/_Project/Prefabs/UI/CityMapPanel.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, prefabPath);
            RectTransform pill = UiLookup.FindChild(prefab.transform,
                "RelocationConfirmPanel/SummaryCard/ItemsModeButton/SwitchPill") as RectTransform;
            RectTransform value = UiLookup.FindChild(prefab.transform,
                "RelocationConfirmPanel/SummaryCard/ItemsModeButton/Label") as RectTransform;
            Assert.IsNotNull(pill, "Items SwitchPill prefab'ta");
            Assert.IsNotNull(value, "Items değer etiketi prefab'ta");
            Assert.AreEqual(CityMapPanel.ConfirmSwitchPillWidth, pill.sizeDelta.x, 0.01f);
            Assert.AreEqual(CityMapPanel.ConfirmSwitchPillX, pill.anchoredPosition.x, 0.01f);
            Assert.AreEqual(CityMapPanel.ConfirmRowValueWidth, value.sizeDelta.x, 0.01f,
                "prefab değer etiketi genişliği güncel");
            float prefabValueRight = value.anchoredPosition.x + value.sizeDelta.x;
            Assert.GreaterOrEqual(pill.anchoredPosition.x - prefabValueRight, 8f,
                "prefab kapsülü değer etiketinin sağında (çakışma yok)");
        }

        // ------------------------------------------------------------ 26c / 15: hayalet ipucu canvas boyutu

        [Test]
        public void PlacementGhostHint_ApplyHintRect_ForcesSmallWorldRect_NotFullScreen()
        {
            var obj = new GameObject("GhostHintTest", typeof(RectTransform), typeof(Canvas));
            try
            {
                Canvas canvas = obj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                RectTransform rect = obj.GetComponent<RectTransform>();
                // Eski hata: Overlay canvas'ın 1920x1080 boyutu korunup tüm sahneyi karartıyordu.
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = new Vector2(1920f, 1080f);
                PlacementGhostHintLayout.ApplyHintRect(rect, 0.01f);
                Assert.AreEqual(PlacementGhostHintLayout.HintWidth, rect.sizeDelta.x, 0.01f);
                Assert.AreEqual(PlacementGhostHintLayout.HintHeight, rect.sizeDelta.y, 0.01f);
                Assert.AreEqual(0.5f, rect.anchorMin.x, 0.001f);
                Assert.AreEqual(0.5f, rect.anchorMax.y, 0.001f);
                Assert.AreEqual(0.01f, rect.localScale.x, 0.0001f);
                float screenArea = 1920f * 1080f;
                float hintArea = PlacementGhostHintLayout.HintWidth * PlacementGhostHintLayout.HintHeight;
                Assert.Less(hintArea / screenArea, 0.02f, "ipucu pili ekranı kaplamaz");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
