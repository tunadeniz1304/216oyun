using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Isı yükselince ekranın kenarında dönüşümlü kırmızı ve mavi ışık: solda kırmızı, sağda mavi. Baskın şansıyla birlikte artar.
    /// Bütün panellerin arkasında ve yalnız kenarda durur, yazıların üstüne gelmez. Yavaş söner yanar, çakmaz.
    public class HeatLight : GameSystem
    {
        /// Işığın başladığı ısı: baskın şansının ikinci basamağı (%8).
        public const float From = 60;
        /// En güçlü hâlinde kenarın saydamlığı.
        public const float Most = .5f;

        /// 0: ışık yok, 1: ısı 100. Başlar başlamaz fark edilsin diye üçte birden başlar.
        public static float Strength(float heat) => heat < From ? 0 : Mathf.Lerp(.35f, 1, (heat - From) / (100 - From));
        /// Kırmızıdan maviye ve geri: saniye. Saniyede bir kereden sık yanıp sönmez.
        public static float Turn(float heat) => Mathf.Lerp(3, 1.8f, (heat - From) / (100 - From));

        public override void BuildUI(TycoonHud hud) => HeatLightView.Attach(hud, G);

        public override void Dev(DevMenu m) =>
            m.Row("Police light", () => $"{Strength(G.Get(Stat.Heat)) * 100:0}%", ("60", () => G.Set(Stat.Heat, 60, "Dev menu")), ("80", () => G.Set(Stat.Heat, 80, "Dev menu")), ("100", () => G.Set(Stat.Heat, 100, "Dev menu")));
    }

    public class HeatLightView : MonoBehaviour
    {
        static readonly Color Red = new(1, .12f, .16f), Blue = new(.16f, .36f, 1);
        Game game;
        VisualElement layer, left, right;
        float strength, turn;

        public static void Attach(TycoonHud hud, Game game)
        {
            var v = new GameObject("HeatLight").AddComponent<HeatLightView>();
            v.game = game;
            v.layer = new VisualElement { name = "heat-light", pickingMode = PickingMode.Ignore };
            Fill(v.layer, 0, 0);
            v.layer.Add(v.left = Side(true));
            v.layer.Add(v.right = Side(false));
            hud.GetComponent<UIDocument>().rootVisualElement.Insert(0, v.layer); // salonun üstünde, bütün arayüzün altında
        }

        static void Fill(VisualElement e, float left, float right)
        {
            e.style.position = Position.Absolute;
            e.style.top = e.style.bottom = 0;
            (e.style.left, e.style.right) = (Length.Percent(left), Length.Percent(right));
        }

        static VisualElement Side(bool left)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Fill(e, left ? 0 : 50, left ? 50 : 0);
            e.style.opacity = 0;
            e.generateVisualContent += c => Glow(c, left);
            return e;
        }

        /// Ekranın yarısı: dış kenarda güçlü, üstte ve altta ortaya doğru azalan, içeride sıfır.
        static void Glow(MeshGenerationContext c, bool left)
        {
            var r = c.visualElement.contentRect;
            if (r.width < 1 || r.height < 1) return;
            float side = r.width * .3f, edge = r.height * .13f;
            Color full = left ? Red : Blue, none = full;
            none.a = 0;
            float X(float x) => left ? x : r.width - x;

            var mesh = c.Allocate(12, 18);
            void Quad(int at, Vector2 a, Vector2 b, Vector2 d, Vector2 e, Color ca, Color cb, Color cd, Color ce)
            {
                foreach (var (p, colour) in new[] { (a, ca), (b, cb), (d, cd), (e, ce) }) mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = colour });
                // UI Toolkit saat yönünü ister; sağ yarı aynalanınca yön döner
                foreach (int i in left ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }) mesh.SetNextIndex((ushort)(at + i));
            }
            Quad(0, new(X(0), 0), new(X(side), 0), new(X(side), r.height), new(X(0), r.height), full, none, none, full);
            Color soft = full;
            soft.a = .6f;
            Quad(4, new(X(0), 0), new(X(r.width), 0), new(X(r.width), edge), new(X(0), edge), soft, none, none, none);
            Quad(8, new(X(0), r.height - edge), new(X(r.width), r.height - edge), new(X(r.width), r.height), new(X(0), r.height), none, none, none, soft);
        }

        void Update()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            float heat = game.Get(Stat.Heat);
            bool show = game.Phase is Phase.Day or Phase.Night or Phase.Closing && !VenueIntro.Playing;
            strength = Mathf.MoveTowards(strength, show ? HeatLight.Strength(heat) : 0, Time.unscaledDeltaTime * .8f);
            layer.style.display = strength > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (strength <= 0) return;

            turn = Mathf.Repeat(turn + Time.unscaledDeltaTime / HeatLight.Turn(Mathf.Max(heat, HeatLight.From)), 1);
            float wave = Mathf.Sin(turn * 2 * Mathf.PI), most = strength * HeatLight.Most;
            left.style.opacity = most * Mathf.Lerp(.2f, 1, Mathf.Clamp01(wave));
            right.style.opacity = most * Mathf.Lerp(.2f, 1, Mathf.Clamp01(-wave));
        }
    }
}
