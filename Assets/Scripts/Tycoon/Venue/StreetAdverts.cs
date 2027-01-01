using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Reklam verilen gecenin sokağı (#928): yol boyundaki direklerde amblemli flamalar, karşı duvarlarda mekânın adını taşıyan bez afiş.
    /// Rivals.Advertised sürdükçe asılıdır, ertesi gün kendiliğinden kalkar. Yalnız görüntüdür, kayda yazılmaz.
    public class StreetAdverts : MonoBehaviour
    {
        /// Amblem seçilmemişse flamada yıldız durur.
        const int Star = 5;
        Site site;
        Transform[] tall;
        System.Action<Renderer> dress;
        readonly List<GameObject> hung = new();
        bool shownOn;
        string shownName = "";
        int shownEmblem = -1;

        /// Yoldaki yansıma yerleri: asılı flamaların altı. Afiş yokken boş.
        public readonly List<Vector3> Spots = new();
        public int Count => hung.Count;

        internal static StreetAdverts Of(GameObject root, Site site, Transform[] tall, System.Action<Renderer> dress)
        {
            var a = root.AddComponent<StreetAdverts>();
            (a.site, a.tall, a.dress) = (site, tall, dress);
            a.Sync();
            return a;
        }

        /// Afişteki ad: oyuncunun tabelası, yoksa kapıda ne yazıyorsa o.
        public static string Name(VenueData v) => v.style is { sign: { Length: > 0 } own } ? own : v.tier switch { 1 => "TEA HOUSE", 2 => "CLUB", _ => "CASINO" };

        void Update() => Sync();
        public void Sync()
        {
            var g = Game.I;
            bool on = g?.Venue != null && g.Phase is not (Phase.Map or Phase.Over) && g.Find<Rivals>()?.Advertised == true;
            var s = on ? Branding.Current : null;
            string wantName = on ? Name(g.Venue) : "";
            int wantEmblem = on ? s.emblem : -1;
            if (on == shownOn && wantEmblem == shownEmblem && wantName == shownName) return;
            shownOn = on; shownName = wantName; shownEmblem = wantEmblem;
            foreach (var o in hung) if (o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
            hung.Clear();
            Spots.Clear();
            if (!on) return;
            int mark = s.emblem > 0 ? s.emblem : Star;
            foreach (var (at, side) in site.posts)
            {
                var k = new MeshKit();
                Shapes.PostBanner(k, side, mark);
                Hang(k, transform, at);
                float road = site.road?.x ?? site.harborRoad;
                Spots.Add(new Vector3(Mathf.Lerp(at.x, road, .45f), 0, at.z));
            }
            foreach (var (wall, at, yaw) in site.adverts)
            {
                var k = new MeshKit();
                k.Push(Vector3.zero, yaw);
                Shapes.WallBanner(k, Name(g.Venue), mark);
                k.Pop();
                Hang(k, tall[wall] ? tall[wall] : transform, at); // durduğu yapıyla birlikte gizlenir
            }
        }
        void Hang(MeshKit k, Transform parent, Vector3 at)
        {
            var o = Mats.Spawn("Advert", k, parent, at, false);
            dress(o.GetComponent<MeshRenderer>());
            hung.Add(o);
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        /// Direğin kolundan sarkan flama: yüzleri ±z, direk x = 0'da, side: kolun yönü. Altı otobüsün üstünde kalır.
        internal static void PostBanner(MeshKit k, int side, int mark)
        {
            const float top = 2.78f, h = 1, w = .52f; float x = side * .33f;
            foreach (float y in new[] { top + .02f, top - h - .02f }) k.Rod(V(0, y, 0), V(side * .62f, y, 0), .014f, Pal.Iron, 6);
            k.Box(V(x, top - h / 2, 0), V(w, h, .02f), Pal.RedDark, 0);
            for (int e = 0; e < 2; e++)
            {
                k.Push(V(x, top - h / 2, 0), e * 180);
                Print(k, w, h);
                Mark(k, V(0, .02f, -.013f), .17f, mark);
                k.Pop();
            }
        }
        /// Duvara gerilen bez afiş: ortası (0,0,0), yüzü -z. Adın iki yanında amblem.
        internal static void WallBanner(MeshKit k, string name, int mark)
        {
            const float w = 4.6f, h = 1.15f;
            k.Box(Vector3.zero, V(w, h, .03f), Pal.RedDark, 0);
            Print(k, w, h);
            Letters(k, name, V(0, 0, -.045f), w - 1.9f, .5f, 0, Pal.GlowWarm);
            foreach (int e in new[] { -1, 1 })
            {
                Mark(k, V(e * (w / 2 - .52f), 0, -.018f), .3f, mark);
                foreach (int t in new[] { -1, 1 }) k.Rod(V(e * w / 2, t * h / 2, 0), V(e * (w / 2 + .22f), t * (h / 2 + .12f), .12f), .012f, Pal.Beige, 5);
            }
        }
        static void Print(MeshKit k, float w, float h)
        {
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(V(0, e * (h / 2 - .05f), -.014f), V(w - .06f, .025f, .008f), Pal.Gold, 0);
                k.Box(V(e * (w / 2 - .05f), 0, -.014f), V(.025f, h - .1f, .008f), Pal.Gold, 0);
            }
        }
        static void Mark(MeshKit k, Vector3 at, float size, int mark)
        {
            k.Push(at, Quaternion.Euler(-90, 0, 0));
            k.S = Sub.Glow;
            EmblemPart(k, mark, size, .012f, Pal.GlowWarm, 14);
            k.S = Sub.Palette;
            k.Pop();
        }
    }
}
