using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Salondaki olay ikonlarının işaret dili: çerçeve biçimi, süre halkası, yakın ikon birleştirme ve uzaktan boyutlama.
    public static class FloorSigns
    {
        public enum PinKind { Work, Danger, Vip }

        public const float MergeRadius = 56f, NearZoom = 9f, FarZoom = 22f;

        // ---------- olağan akış (#738) ----------
        /// Bundan küçük kazanç ve kayıp olağandır: yazısı çıkmaz, büyür mü diye masada daha uzun birikir (#897).
        public const float RoutineGain = 250, LongestService = 4;
        public static bool IsRoutine(float gain) => Mathf.Abs(gain) < RoutineGain;
        /// Para yazısının stili: kazanç "up", kayıp "down". Olağan tutarda null, yazı çıkmaz.
        public static string GainLook(float gain) => IsRoutine(gain) ? null : gain > 0 ? "up" : "down";
        /// Yalnız içki servisi: ağlayan, kızan, kazanan müşterinin balonu kendi başına kalır.
        public static bool IsRoutine(Ico icon) => icon == Ico.Glass;
        /// Masanın birikmiş parasına kaç saniye sonra bakılır? Büyüyünce beklemez.
        public static float GainWait(float sum) => IsRoutine(sum) ? 2.5f : 1.1f;
        /// Odadaki servis balonu yeni servisi içine alır mı? Süresi dolan balon yenisine yer bırakır, sayı bütün gece büyümez.
        public static bool Joins(float born, float now) => now - born < LongestService;
        public static string RoomKey(Vector3 at) => (Rooms.At(new Vector2(at.x, at.z)) ?? RoomKind.Hall).ToString();

        // ---------- işaret türü ----------
        public static PinKind KindOf(InstantEvent e) => e == null ? PinKind.Work : KindOf(e.Id, e.Icon);

        public static PinKind KindOf(string eventId, Ico icon)
        {
            if (eventId is "1.2" or "2.2" or "4.1" or "4.3" or "5.2" ||
                icon is Ico.Punch or Ico.Alarm or Ico.Badge or Ico.Eye or Ico.Bang or Ico.Fist)
                return PinKind.Danger;
            if (eventId is "6.2" or "6.3" || icon is Ico.Star or Ico.Coin or Ico.Ring)
                return PinKind.Vip;
            return PinKind.Work;
        }

        public static string ClassOf(PinKind kind) => kind switch
        {
            PinKind.Danger => "pin-danger",
            PinKind.Vip => "pin-vip",
            _ => "pin-work",
        };

        public static int Priority(PinKind kind) => kind switch
        {
            PinKind.Danger => 3,
            PinKind.Vip => 2,
            _ => 1,
        };

        // ---------- süre ----------
        public static bool HasTimer(InstantEvent e) => e != null && e.Seconds > 0f && e.Seconds < 1e6f;

        public static float RemainingRatio(float left, float total) => total > 0f && total < 1e6f ? Mathf.Clamp01(left / total) : 1f;

        public static float ScaleFor(PinKind kind, float orthoSize)
        {
            float t = Mathf.InverseLerp(NearZoom, FarZoom, orthoSize);
            return kind switch
            {
                PinKind.Danger => Mathf.Lerp(1f, 1.12f, t),
                PinKind.Vip => Mathf.Lerp(1f, 0.86f, t),
                _ => Mathf.Lerp(1f, 0.68f, t),
            };
        }

        public static float WearScaleFor(bool broken, float orthoSize)
        {
            float t = Mathf.InverseLerp(NearZoom, FarZoom, orthoSize);
            return broken ? Mathf.Lerp(1f, 0.92f, t) : Mathf.Lerp(1f, 0.68f, t);
        }

        // ---------- yakın ikon birleştirme ----------
        public struct PinEntry
        {
            public int index;
            public Vector2 pos;
            public PinKind kind;
            public float left;
            public string title;
            public string hint;
        }

        public class PinCluster
        {
            public PinEntry lead;
            public readonly List<PinEntry> items = new();
            public Vector2 pos;
            public int Count => items.Count;

            public string HintText()
            {
                if (items.Count <= 1) return lead.hint ?? "";
                string head = string.IsNullOrEmpty(lead.hint) ? lead.title : lead.hint;
                return (head ?? "") + $" (+{items.Count - 1} more nearby)";
            }
        }

        public static List<PinCluster> Cluster(IReadOnlyList<PinEntry> entries, float mergeRadius = MergeRadius)
        {
            var clusters = new List<PinCluster>();
            if (entries == null || entries.Count == 0) return clusters;

            // Sıralama girdiyi değiştirmez: öncelik büyükten küçüğe, kalan süre azdan çoğa, sonra giriş sırası.
            var order = new List<(PinEntry entry, int order)>(entries.Count);
            for (int i = 0; i < entries.Count; i++) order.Add((entries[i], i));
            order.Sort((a, b) =>
            {
                int byPriority = Priority(b.entry.kind).CompareTo(Priority(a.entry.kind));
                if (byPriority != 0) return byPriority;
                int byLeft = a.entry.left.CompareTo(b.entry.left);
                if (byLeft != 0) return byLeft;
                int byIndex = a.entry.index.CompareTo(b.entry.index);
                if (byIndex != 0) return byIndex;
                return a.order.CompareTo(b.order);
            });

            foreach (var (entry, _) in order)
            {
                PinCluster home = null;
                if (mergeRadius > 0f)
                    foreach (var c in clusters)
                        if (Vector2.Distance(c.pos, entry.pos) <= mergeRadius)
                        {
                            home = c;
                            break;
                        }
                if (home == null)
                {
                    home = new PinCluster { lead = entry, pos = entry.pos };
                    clusters.Add(home);
                }
                home.items.Add(entry);
            }
            return clusters;
        }

        // ---------- çizim ----------
        static readonly Color Slate = new(0.133f, 0.188f, 0.247f);        // #22303F
        static readonly Color Gold = new Color32(0xD9, 0x9E, 0x2B, 0xFF);
        static readonly Color UrgentRed = new Color32(0xC7, 0x33, 0x3D, 0xFF);
        static readonly Color DangerFrame = new Color32(0xB8, 0x29, 0x36, 0xFF);
        static readonly Color DangerTraceUrgent = new Color32(0xFF, 0x3B, 0x30, 0xFF);
        static readonly Color DangerTrace = new Color32(0xE8, 0x96, 0x24, 0xFF);
        static readonly Color VipOutline = new Color32(0x9C, 0x6B, 0x14, 0xFF);
        static readonly Color VipTrace = new Color32(0xF2, 0xB5, 0x2E, 0xFF);
        static readonly Color VipTraceUrgent = new Color32(0xFF, 0x6B, 0x4A, 0xFF);
        static readonly Color WornAmber = new Color32(0xB8, 0x73, 0x14, 0xFF);

        public static void DrawFrame(MeshGenerationContext c, Rect rect, PinKind kind, float timerRatio, bool urgent, bool hasTimer, bool busy)
        {
            var p = c.painter2D;
            var center = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f);
            float r = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (r <= 0f) return;

            float ratio = Mathf.Clamp01(timerRatio);
            if (kind == PinKind.Danger) DrawDanger(c, p, center, r, ratio, urgent, hasTimer, busy);
            else if (kind == PinKind.Vip) DrawVip(p, center, r, ratio, urgent, hasTimer, busy);
            else DrawWork(p, center, r, ratio, urgent, hasTimer, busy);
        }

        static void DrawWork(Painter2D p, Vector2 center, float r, float ratio, bool urgent, bool hasTimer, bool busy)
        {
            Color fill = busy ? new Color(0.80f, 0.83f, 0.86f) : new Color(0.98f, 0.97f, 0.94f);
            FillCircle(p, center, r - 1f, fill);
            StrokeCircle(p, center, r - 2.25f, Slate, 2.5f);
            if (!hasTimer || ratio <= 0f) return;

            p.strokeColor = urgent ? UrgentRed : Gold;
            p.lineWidth = 4.5f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.Arc(center, r - 2.25f, -90f, -90f + 360f * ratio);
            p.Stroke();
        }

        static void DrawDanger(MeshGenerationContext c, Painter2D p, Vector2 center, float r, float ratio, bool urgent, bool hasTimer, bool busy)
        {
            Color fill = busy ? new Color(0.86f, 0.78f, 0.79f) : new Color(1.0f, 0.95f, 0.95f);
            var frame = OctagonPoints(center, r);
            FillPolygon(p, frame, fill);
            StrokePolygon(p, frame, DangerFrame, 4f);
            if (hasTimer && ratio > 0f)
                StrokePolylineProgress(c, frame, ratio, urgent ? DangerTraceUrgent : DangerTrace, 4.5f);

            // Sağ üst köşede kırmızı ünlem rozeti: uzaktan ve renk körlüğünde de tehlike seçilsin.
            DrawBadge(p, center + new Vector2(r * 0.64f, -r * 0.64f), r * 0.30f);
        }

        static void DrawVip(Painter2D p, Vector2 center, float r, float ratio, bool urgent, bool hasTimer, bool busy)
        {
            float outer = r - 0.5f;
            var star = StarPoints(center, outer, outer * 0.64f);
            FillPolygon(p, star, Gold);
            StrokePolygon(p, star, VipOutline, 2.2f);

            float medallion = r * 0.66f;
            Color fill = busy ? new Color(0.88f, 0.85f, 0.76f) : new Color(1.0f, 0.98f, 0.91f);
            FillCircle(p, center, medallion, fill);
            StrokeCircle(p, center, medallion, VipOutline, 1.8f);
            if (!hasTimer || ratio <= 0f) return;

            p.strokeColor = urgent ? VipTraceUrgent : VipTrace;
            p.lineWidth = 4.2f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.Arc(center, medallion + 2.2f, -90f, -90f + 360f * ratio);
            p.Stroke();
        }

        public static void DrawWearFrame(MeshGenerationContext c, Rect rect, bool broken)
        {
            var p = c.painter2D;
            var center = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f);
            float r = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (r <= 0f) return;

            if (broken)
            {
                var frame = OctagonPoints(center, r);
                FillPolygon(p, frame, new Color(1.0f, 0.95f, 0.95f));
                StrokePolygon(p, frame, UrgentRed, 4f);
            }
            else
            {
                FillCircle(p, center, r - 1f, new Color(0.98f, 0.97f, 0.94f));
                StrokeCircle(p, center, r - 2.25f, WornAmber, 3f);
            }
        }

        /// Çoklu çizginin ilk noktasından başlayıp toplam uzunluğun oranı kadarını kalın bir izle çizer.
        public static void StrokePolylineProgress(MeshGenerationContext c, IReadOnlyList<Vector2> points, float progress, Color color, float width)
        {
            if (points == null || points.Count < 2) return;
            progress = Mathf.Clamp01(progress);
            if (progress <= 0f) return;

            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += Vector2.Distance(points[i - 1], points[i]);
            if (total <= 0f) return;

            var p = c.painter2D;
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            float left = total * progress;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Count && left > 0f; i++)
            {
                float segment = Vector2.Distance(points[i - 1], points[i]);
                if (segment <= 0f) continue;
                if (left >= segment)
                {
                    p.LineTo(points[i]);
                    left -= segment;
                }
                else
                {
                    p.LineTo(Vector2.Lerp(points[i - 1], points[i], left / segment));
                    left = 0f;
                }
            }
            p.Stroke();
        }

        static Vector2[] OctagonPoints(Vector2 center, float radius)
        {
            // Kesik kare: üst ortadan başlar, saat yönünde dolaşıp yine üst ortada kapanır.
            float half = radius * 0.84f, cut = radius * 0.30f;
            return new[]
            {
                center + new Vector2(0f, -half),
                center + new Vector2(half - cut, -half),
                center + new Vector2(half, -half + cut),
                center + new Vector2(half, half - cut),
                center + new Vector2(half - cut, half),
                center + new Vector2(-half + cut, half),
                center + new Vector2(-half, half - cut),
                center + new Vector2(-half, -half + cut),
                center + new Vector2(-half + cut, -half),
                center + new Vector2(0f, -half),
            };
        }

        static Vector2[] StarPoints(Vector2 center, float outer, float inner)
        {
            var points = new Vector2[16];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (-90f + i * 22.5f) * Mathf.Deg2Rad;
                float radius = (i & 1) == 0 ? outer : inner;
                points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        static void FillCircle(Painter2D p, Vector2 center, float radius, Color color)
        {
            if (radius <= 0f) return;
            p.fillColor = color;
            p.BeginPath();
            p.Arc(center, radius, 0f, 360f);
            p.Fill();
        }

        static void StrokeCircle(Painter2D p, Vector2 center, float radius, Color color, float width)
        {
            if (radius <= 0f) return;
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.Arc(center, radius, 0f, 360f);
            p.Stroke();
        }

        static void FillPolygon(Painter2D p, IReadOnlyList<Vector2> points, Color color)
        {
            if (points == null || points.Count < 3) return;
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Count; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Fill();
        }

        static void StrokePolygon(Painter2D p, IReadOnlyList<Vector2> points, Color color, float width)
        {
            if (points == null || points.Count < 2) return;
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Count; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Stroke();
        }

        static void DrawBadge(Painter2D p, Vector2 center, float radius)
        {
            FillCircle(p, center, radius + 1.5f, Color.white);
            FillCircle(p, center, radius, UrgentRed);
            p.strokeColor = Color.white;
            p.fillColor = Color.white;
            p.lineWidth = Mathf.Max(2f, radius * 0.38f);
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(center + new Vector2(0f, -radius * 0.52f));
            p.LineTo(center + new Vector2(0f, radius * 0.12f));
            p.Stroke();
            FillCircle(p, center + new Vector2(0f, radius * 0.54f), Mathf.Max(1.4f, radius * 0.19f), Color.white);
        }
    }
}
