using System;

namespace HouseEdge.UI
{
    /// <summary>1920x1080 referans çözünürlüğünde sol-üst orijinli sınır kutusu (saf).</summary>
    public struct UiLayoutRect
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;

        public UiLayoutRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float Right { get { return X + Width; } }
        public float Bottom { get { return Y + Height; } }
        public float Area { get { return Math.Max(0f, Width) * Math.Max(0f, Height); } }

        public bool Intersects(UiLayoutRect other)
        {
            return X < other.Right - 0.01f && other.X < Right - 0.01f
                && Y < other.Bottom - 0.01f && other.Y < Bottom - 0.01f;
        }

        public bool Inside(UiLayoutRect outer)
        {
            const float eps = 0.01f;
            return X >= outer.X - eps && Y >= outer.Y - eps
                && Right <= outer.Right + eps && Bottom <= outer.Bottom + eps;
        }

        public UiLayoutRect Offset(float dx, float dy)
        {
            return new UiLayoutRect(X + dx, Y + dy, Width, Height);
        }
    }
}
