using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino
{
    public enum Ico { Hammer, Room, People, Undo, Redo, Walls, Left, Right, Move, Copy, Trash, Pause, Play, Sound, Mute, Help, Close, Sample, Clear, CamL, CamR, Fit, Seat, Box, Guest, Coin, Heart, Glass, Magnet, Note, Fist, Shield, Moon, Door, Seven, Sad, Out, Check, Bang, Next, Bulb, BulbOff, Tea, Bottle, Lock, Ring, Eye, Heat, Wrench, Drop, Litter, Punch, Badge, Star, Queue, Alarm, Grid, Book,
        Map, Bank, Cup, Cap, Venue, Tables, Machines, Seating, Till, Stage, Plant, Frame, Camera, Floor, Paint, Carton, Chart, SirenOff, SirenAmber }

    /// Arayüz simgeleri: 3D PNG'si bulunanlar doku, kalanlar 24x24'lük vektör çizim.
    public class Icon : VisualElement
    {
        // 3D PNG olarak yüklenen ikonlar (Assets/Resources/Icons/<Ad>.png). Ortak dil: durum, kişi ve olay resimlidir; yalnız düğme işaretleri düz çizgidir (#777).
        static readonly HashSet<Ico> Icons3D = new HashSet<Ico>
        {
            Ico.Coin, Ico.Star, Ico.Heat, Ico.Heart, Ico.Shield, Ico.Moon, Ico.Guest, Ico.Sad,
            Ico.Hammer, Ico.Room, Ico.People, Ico.Door, Ico.Book, Ico.Bulb, Ico.BulbOff, Ico.Lock, Ico.Note,
            Ico.Wrench, Ico.Drop, Ico.Litter, Ico.Bottle, Ico.Punch, Ico.Queue, Ico.Eye, Ico.Alarm, Ico.Badge, Ico.Bang, Ico.Fist,
            Ico.Glass, Ico.Tea, Ico.Seven, Ico.Ring, Ico.Magnet,
            // yeni arayüz (#818): sol ray ve inşa grupları
            Ico.Map, Ico.Bank, Ico.Cup, Ico.Cap, Ico.Venue,
            Ico.Tables, Ico.Machines, Ico.Seating, Ico.Till, Ico.Stage, Ico.Plant, Ico.Frame, Ico.Camera, Ico.Floor, Ico.Paint,
            Ico.Carton, // göstergelerin yanındaki karton kutu (#974)
            Ico.Chart, Ico.SirenOff, Ico.SirenAmber // "Stats" düğmesi ve ısıya göre yanan siren (#1156), Casino > Arayüz Simgelerini Yaz
        };

        static readonly Dictionary<Ico, Texture2D> TextureCache = new Dictionary<Ico, Texture2D>();

        public static IReadOnlyCollection<Ico> Set3D => Icons3D;
        public static bool Is3D(Ico kind) => Icons3D.Contains(kind);

        public static Texture2D TextureOf(Ico kind)
        {
            if (!Is3D(kind)) return null;
            if (TextureCache.TryGetValue(kind, out var tex) && tex != null) return tex;
            tex = Resources.Load<Texture2D>($"Icons/{kind}");
            if (tex != null) TextureCache[kind] = tex;
            return tex;
        }

        /// İnşa bölümünün simgesi (Catalog.Categories).
        public static Ico OfCategory(string cat) => cat switch
        {
            "Masalar" => Ico.Tables, "Makineler" => Ico.Machines, "Oturma" => Ico.Seating, "Bar ve Kasa" => Ico.Till, "Sahne" => Ico.Stage,
            "Dekor" => Ico.Plant, "Duvar Süsü" => Ico.Frame, "Bölmeler" => Ico.Walls, "Donanım" => Ico.Camera, _ => Ico.Box
        };

        public static void ClearCache() => TextureCache.Clear();

        Ico kind;
        readonly bool forceLine;
        public Ico Kind { get => kind; set { kind = value; ApplyVisual(); } }
        public bool Uses3D { get; private set; }

        public Icon(Ico k, float size = 26, bool line = false)
        {
            kind = k;
            forceLine = line;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            ApplyVisual();
        }

        public void ApplyVisual()
        {
            var tex = forceLine ? null : TextureOf(kind);
            Uses3D = tex != null;
            EnableInClassList("ico-3d", Uses3D);
            EnableInClassList("ico-line", !Uses3D);
            if (Uses3D)
            {
                style.backgroundImage = new StyleBackground(tex);
                style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            }
            else
            {
                style.backgroundImage = StyleKeyword.None;
            }
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext c)
        {
            if (Uses3D) return;
            var p = c.painter2D; float s = contentRect.width / 24f; var col = resolvedStyle.color; p.strokeColor = col; p.fillColor = col; p.lineWidth = 2.3f * s; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            Vector2 V(float x, float y) => new(x * s, y * s);
            void L(params float[] a) { p.BeginPath(); p.MoveTo(V(a[0], a[1])); for (int i = 2; i < a.Length; i += 2) p.LineTo(V(a[i], a[i + 1])); p.Stroke(); }
            void F(params float[] a) { p.BeginPath(); p.MoveTo(V(a[0], a[1])); for (int i = 2; i < a.Length; i += 2) p.LineTo(V(a[i], a[i + 1])); p.ClosePath(); p.Fill(); }
            void C(float x, float y, float r, bool fill = true) { p.BeginPath(); p.Arc(V(x, y), r * s, 0, 360); if (fill) p.Fill(); else p.Stroke(); }
            void A(float x, float y, float r, float a, float b, bool ccw = false) { p.BeginPath(); p.Arc(V(x, y), r * s, a, b, ccw ? ArcDirection.CounterClockwise : ArcDirection.Clockwise); p.Stroke(); }
            void Body(float x, float y, float r) { p.BeginPath(); p.Arc(V(x, y), r * s, 180, 360); p.ClosePath(); p.Fill(); }
            switch (kind)
            {
                case Ico.Hammer: p.lineWidth = 3.4f * s; L(5, 20, 13, 11); F(9, 6, 14, 3, 19, 6, 21, 10, 18, 13, 15.5f, 10.5f, 13.5f, 12, 10.5f, 9); break;
                case Ico.Book: L(12, 6, 12, 20); L(12, 6, 9, 4.5f, 3, 4.5f, 3, 18, 9, 18, 12, 20, 15, 18, 21, 18, 21, 4.5f, 15, 4.5f, 12, 6); L(6, 9, 9, 9); L(15, 9, 18, 9); break;
                case Ico.Grid: L(4, 4, 20, 4, 20, 20, 4, 20, 4, 4); L(4, 12, 20, 12); L(12, 4, 12, 20); break;
                case Ico.Room: L(3, 10, 12, 5, 21, 10, 21, 15, 12, 20, 3, 15, 3, 10); L(3, 10, 12, 15, 21, 10); L(12, 15, 12, 20); break;
                case Ico.People: C(9, 8, 3.6f); Body(9, 20, 6.4f); C(17, 9, 2.8f); Body(18, 19.5f, 4.4f); break;
                case Ico.Guest: C(12, 7.5f, 4); Body(12, 21, 7.4f); break;
                case Ico.Undo: A(12, 14, 6.5f, 200, 400); F(3, 5, 4.4f, 13.5f, 11.5f, 10); break;
                case Ico.Redo: A(12, 14, 6.5f, 140, 340); F(21, 5, 19.6f, 13.5f, 12.5f, 10); break;
                case Ico.Left: A(12, 13, 7, 215, 500); F(2.5f, 4.5f, 4, 13, 12, 8.6f); break;
                case Ico.Right: A(12, 13, 7, 40, 325); F(21.5f, 4.5f, 20, 13, 12, 8.6f); break;
                case Ico.Walls: L(4, 20, 4, 9, 13, 4, 13, 15, 4, 20); L(16.5f, 17, 20, 15); L(16.5f, 20, 20, 18); L(8.5f, 6.5f, 8.5f, 17.5f); break;
                case Ico.Move: L(12, 4, 12, 20); L(4, 12, 20, 12); F(12, 1, 8.6f, 6, 15.4f, 6); F(12, 23, 8.6f, 18, 15.4f, 18); F(1, 12, 6, 8.6f, 6, 15.4f); F(23, 12, 18, 8.6f, 18, 15.4f); break;
                case Ico.Copy: L(8, 8, 20, 8, 20, 20, 8, 20, 8, 8); L(4, 15, 4, 4, 15, 4); break;
                case Ico.Trash: L(4, 7, 20, 7); L(9, 7, 9.5f, 4, 14.5f, 4, 15, 7); L(6, 7, 7, 20.5f, 17, 20.5f, 18, 7); L(10.3f, 11, 10.5f, 17); L(13.7f, 11, 13.5f, 17); break;
                case Ico.Pause: p.lineWidth = 4 * s; L(8, 6, 8, 18); L(16, 6, 16, 18); break;
                case Ico.Play: F(7, 4, 20, 12, 7, 20); break;
                case Ico.Sound: case Ico.Mute: F(3, 9, 7, 9, 12, 4.5f, 12, 19.5f, 7, 15, 3, 15); if (kind == Ico.Sound) { A(12, 12, 4.5f, -48, 48); A(12, 12, 8.5f, -45, 45); } else { L(16, 9.5f, 21, 14.5f); L(21, 9.5f, 16, 14.5f); } break;
                case Ico.Help: A(12, 8.5f, 4, 180, 400); L(15, 11, 12, 13.4f, 12, 15); C(12, 19.4f, 1.5f); break;
                case Ico.Close: L(6, 6, 18, 18); L(18, 6, 6, 18); break;
                case Ico.Sample: F(12, 2.5f, 14.8f, 9, 21.8f, 9.6f, 16.5f, 14.2f, 18.2f, 21, 12, 17.3f, 5.8f, 21, 7.5f, 14.2f, 2.2f, 9.6f, 9.2f, 9); break;
                case Ico.Clear: L(4, 4, 20, 4, 20, 20, 4, 20, 4, 4); L(9, 9, 15, 15); L(15, 9, 9, 15); break;
                case Ico.CamL: L(12, 20, 4, 15.5f, 4, 12); L(12, 20, 20, 15.5f); A(12, 11, 6.5f, 190, 350); F(2.5f, 5.5f, 5, 13, 10.5f, 8.4f); break;
                case Ico.CamR: L(12, 20, 20, 15.5f, 20, 12); L(12, 20, 4, 15.5f); A(12, 11, 6.5f, 190, 350); F(21.5f, 5.5f, 19, 13, 13.5f, 8.4f); break;
                case Ico.Fit: L(4, 9, 4, 4, 9, 4); L(15, 4, 20, 4, 20, 9); L(20, 15, 20, 20, 15, 20); L(9, 20, 4, 20, 4, 15); break;
                case Ico.Seat: p.lineWidth = 3 * s; L(7, 4, 7, 13, 17, 13); L(7, 13, 7, 20); L(17, 13, 17, 20); break;
                case Ico.Coin: C(12, 12, 9, false); L(15, 8.6f, 12.6f, 7.4f, 9.6f, 8.6f, 9.6f, 11, 14.6f, 13, 14.6f, 15.6f, 11.6f, 16.6f, 9, 15.4f); L(12, 5.8f, 12, 18.2f); break;
                case Ico.Heart: p.BeginPath(); p.MoveTo(V(12, 21)); p.BezierCurveTo(V(-3, 11), V(5, 0), V(12, 7)); p.BezierCurveTo(V(19, 0), V(27, 11), V(12, 21)); p.ClosePath(); p.Fill(); break;
                case Ico.Glass: L(5, 4, 19, 4, 12, 13, 5, 4); L(12, 13, 12, 20); L(7.5f, 20, 16.5f, 20); break;
                case Ico.Magnet: p.lineWidth = 4.6f * s; p.lineCap = LineCap.Butt; p.BeginPath(); p.MoveTo(V(6, 4)); p.LineTo(V(6, 12)); p.Arc(V(12, 12), 6 * s, 180, 0, ArcDirection.CounterClockwise); p.LineTo(V(18, 4)); p.Stroke(); p.strokeColor = new Color(1, 1, 1, .85f); p.lineWidth = 1.6f * s; L(3.4f, 8, 8.6f, 8); L(15.4f, 8, 20.6f, 8); break;
                case Ico.Note: L(6, 3, 18, 3, 18, 21, 6, 21, 6, 3); L(9, 8, 15, 8); L(9, 12, 15, 12); L(9, 16, 13, 16); break;
                case Ico.Fist: case Ico.Bang: p.lineWidth = 4 * s; L(12, 4, 12, 13.5f); C(12, 19.4f, 2.3f); break;
                case Ico.Shield: p.BeginPath(); p.MoveTo(V(12, 2.5f)); p.LineTo(V(20, 5.5f)); p.BezierCurveTo(V(20.5f, 14), V(17, 19), V(12, 21.5f)); p.BezierCurveTo(V(7, 19), V(3.5f, 14), V(4, 5.5f)); p.ClosePath(); p.Fill(); break;
                case Ico.Moon: p.BeginPath(); p.Arc(V(11, 12), 9 * s, 300, 60, ArcDirection.CounterClockwise); p.BezierCurveTo(V(9.5f, 16.5f), V(9.5f, 7.5f), V(15.5f, 4.2f)); p.ClosePath(); p.Fill(); break;
                case Ico.Door: L(5, 21, 5, 3, 15, 3, 15, 21); L(2.5f, 21, 21.5f, 21); C(12, 12.5f, 1.4f); L(15, 6, 19, 6, 19, 21); break;
                case Ico.Out: L(10, 4, 4, 4, 4, 20, 10, 20); L(9, 12, 20, 12); L(16, 7.5f, 20.5f, 12, 16, 16.5f); break;
                case Ico.Seven: p.lineWidth = 3.4f * s; L(6, 5, 18, 5, 11, 20); break;
                case Ico.Sad: C(12, 12, 9, false); C(9, 10, 1.4f); C(15, 10, 1.4f); A(12, 18.4f, 4, 215, 325); break;
                case Ico.Check: p.lineWidth = 3.4f * s; L(4.5f, 12.5f, 10, 18, 20, 6.5f); break;
                case Ico.Next: F(8, 5, 18, 12, 8, 19); break;
                case Ico.Bulb: case Ico.BulbOff: A(12, 9.5f, 6.4f, 130, 410); L(8.6f, 15, 9.2f, 17.5f, 14.8f, 17.5f, 15.4f, 15); L(10, 21, 14, 21); if (kind == Ico.Bulb) { C(12, 9.5f, 2.6f); } else { p.lineWidth = 2.8f * s; L(3.5f, 3, 20.5f, 20); } break;
                case Ico.Tea: L(7.5f, 4, 8.6f, 10, 7.6f, 14, 9.4f, 18.5f, 14.6f, 18.5f, 16.4f, 14, 15.4f, 10, 16.5f, 4); F(8.4f, 9, 15.6f, 9, 15.4f, 10, 16, 14, 14.4f, 18, 9.6f, 18, 8, 14, 8.6f, 10); L(5.5f, 21.2f, 18.5f, 21.2f); break;
                case Ico.Bottle: F(9.6f, 2, 14.4f, 2, 14.4f, 7.5f, 17, 11, 17, 22, 7, 22, 7, 11, 9.6f, 7.5f); break;
                case Ico.Lock: L(8, 11, 8, 7.5f); L(16, 11, 16, 7.5f); A(12, 7.5f, 4, 180, 360); F(5.5f, 11, 18.5f, 11, 18.5f, 21, 5.5f, 21); break;
                case Ico.Ring: p.lineWidth = 2.8f * s; C(12, 15, 6.4f, false); F(12, 2, 15.4f, 5, 12, 8.8f, 8.6f, 5); break;
                case Ico.Eye: p.BeginPath(); p.MoveTo(V(2, 12)); p.BezierCurveTo(V(7, 4), V(17, 4), V(22, 12)); p.BezierCurveTo(V(17, 20), V(7, 20), V(2, 12)); p.ClosePath(); p.Stroke(); C(12, 12, 3.4f); break;
                case Ico.Heat: p.BeginPath(); p.MoveTo(V(12, 2)); p.BezierCurveTo(V(13, 8), V(19, 9), V(19, 15)); p.BezierCurveTo(V(19, 24), V(5, 24), V(5, 15)); p.BezierCurveTo(V(5, 11), V(8, 10), V(8.5f, 7)); p.BezierCurveTo(V(10, 9), V(12, 6), V(12, 2)); p.ClosePath(); p.Fill(); break;
                case Ico.Box: L(4, 8, 12, 4, 20, 8, 20, 16, 12, 20, 4, 16, 4, 8); L(4, 8, 12, 12, 20, 8); L(12, 12, 12, 20); break;

                // olay ikonları
                case Ico.Wrench: p.lineWidth = 4.2f * s; L(5, 19, 13, 11); p.lineWidth = 3.4f * s; A(15.8f, 8.2f, 4.6f, 0, 270); break;
                case Ico.Drop: p.BeginPath(); p.MoveTo(V(12, 2.5f)); p.BezierCurveTo(V(14, 7), V(19, 10.5f), V(19, 15)); p.Arc(V(12, 15), 7 * s, 0, 180); p.BezierCurveTo(V(5, 10.5f), V(10, 7), V(12, 2.5f)); p.ClosePath(); p.Fill(); break;
                case Ico.Litter: F(6, 13, 10, 9, 14.5f, 11, 18, 10, 19, 16, 15.5f, 20, 9, 19.5f); F(3, 4, 9, 5.5f, 5, 9.5f); F(14, 3, 20.5f, 4, 16.5f, 7.5f); L(2.5f, 22, 21.5f, 22); break;
                case Ico.Punch: C(7, 8.5f, 2.3f); C(11, 7.5f, 2.3f); C(15, 7.5f, 2.3f); C(19, 8.5f, 2.1f); F(4.7f, 8.5f, 21.1f, 8.5f, 20.5f, 14, 17, 17, 8, 17, 4.7f, 14); F(8, 18.5f, 17, 18.5f, 17, 22, 8, 22); break;
                case Ico.Badge: p.BeginPath(); p.MoveTo(V(12, 2.5f)); p.LineTo(V(20, 5.5f)); p.BezierCurveTo(V(20.5f, 14), V(17, 19), V(12, 21.5f)); p.BezierCurveTo(V(7, 19), V(3.5f, 14), V(4, 5.5f)); p.ClosePath(); p.Stroke(); F(12, 6.5f, 13.4f, 10, 17, 10.3f, 14.3f, 12.6f, 15.2f, 16.2f, 12, 14.3f, 8.8f, 16.2f, 9.7f, 12.6f, 7, 10.3f, 10.6f, 10); break;
                case Ico.Star: F(11, 4, 13.6f, 10.2f, 20.3f, 10.7f, 15.2f, 15.1f, 16.8f, 21.6f, 11, 18.1f, 5.2f, 21.6f, 6.8f, 15.1f, 1.7f, 10.7f, 8.4f, 10.2f); L(19.5f, 2, 19.5f, 7); L(17, 4.5f, 22, 4.5f); break;
                case Ico.Queue: C(4.5f, 8, 2.6f); Body(4.5f, 18, 3.4f); C(12, 8, 2.6f); Body(12, 18, 3.4f); C(19.5f, 8, 2.6f); Body(19.5f, 18, 3.4f); L(2, 21.5f, 22, 21.5f); break;
                case Ico.Alarm: case Ico.SirenOff: case Ico.SirenAmber: Body(12, 17, 6.5f); F(4, 18.5f, 20, 18.5f, 20, 21.5f, 4, 21.5f); L(12, 3, 12, 6.5f); L(3.5f, 8, 6, 10); L(20.5f, 8, 18, 10); break;
                case Ico.Map: L(3, 5, 9, 3, 15, 5, 21, 3, 21, 19, 15, 21, 9, 19, 3, 21, 3, 5); L(9, 3, 9, 19); L(15, 5, 15, 21); break;
                case Ico.Bank: L(3, 9, 12, 3, 21, 9, 3, 9); L(5, 9, 5, 18); L(9.5f, 9, 9.5f, 18); L(14.5f, 9, 14.5f, 18); L(19, 9, 19, 18); L(3, 18, 21, 18); L(2, 21, 22, 21); break;
                case Ico.Cup: L(7, 4, 17, 4, 15.5f, 13, 8.5f, 13, 7, 4); L(7, 6, 4, 6, 4, 10, 7.5f, 10.5f); L(17, 6, 20, 6, 20, 10, 16.5f, 10.5f); L(12, 13, 12, 18); L(8, 20, 16, 20); break;
                case Ico.Cap: L(5, 14, 19, 14, 19, 19, 5, 19, 5, 14); L(7, 14, 8, 7, 16, 7, 17, 14); break;
                case Ico.Venue: L(4, 10, 12, 4, 20, 10, 20, 20, 4, 20, 4, 10); L(9.5f, 20, 9.5f, 14, 14.5f, 14, 14.5f, 20); break;
                case Ico.Chart: L(4, 4, 4, 20, 20, 20); L(7, 16, 11, 11, 15, 13.5f, 19.5f, 7); break;
                case Ico.Tables: L(4, 10, 20, 10, 20, 14, 4, 14, 4, 10); L(7, 14, 7, 20); L(17, 14, 17, 20); break;
                case Ico.Machines: L(6, 4, 18, 4, 18, 20, 6, 20, 6, 4); L(9, 8, 15, 8, 15, 12, 9, 12, 9, 8); L(18, 9, 21, 9, 21, 6); break;
                case Ico.Seating: L(6, 4, 6, 13, 18, 13, 18, 4); L(6, 13, 6, 20); L(18, 13, 18, 20); L(4, 11, 6, 11); L(18, 11, 20, 11); break;
                case Ico.Till: L(4, 13, 20, 13, 20, 20, 4, 20, 4, 13); L(6, 13, 7, 6, 17, 6, 18, 13); L(10, 9.5f, 14, 9.5f); break;
                case Ico.Stage: L(3, 17, 21, 17, 21, 20, 3, 20, 3, 17); L(12, 6, 12, 17); C(12, 5, 2); break;
                case Ico.Plant: L(8, 14, 16, 14, 15, 20, 9, 20, 8, 14); L(12, 14, 12, 6); L(12, 10, 7, 7); L(12, 9, 17, 6); break;
                case Ico.Frame: L(4, 5, 20, 5, 20, 19, 4, 19, 4, 5); L(7, 16, 11, 11, 14, 14, 17, 10, 17, 16); break;
                case Ico.Camera: L(3, 8, 15, 8, 15, 16, 3, 16, 3, 8); L(15, 11, 21, 8, 21, 16, 15, 13); break;
                case Ico.Floor: L(3, 12, 12, 6, 21, 12, 12, 18, 3, 12); L(7.5f, 9, 16.5f, 15); L(16.5f, 9, 7.5f, 15); break;
                case Ico.Paint: L(5, 5, 15, 5, 15, 10, 5, 10, 5, 5); L(15, 7.5f, 19, 7.5f, 19, 13, 12, 13, 12, 20); break;
                case Ico.Carton: L(4, 8, 12, 4, 20, 8, 20, 16, 12, 20, 4, 16, 4, 8); L(4, 8, 12, 12, 20, 8); L(12, 12, 12, 20); break;
            }
        }
    }
}
