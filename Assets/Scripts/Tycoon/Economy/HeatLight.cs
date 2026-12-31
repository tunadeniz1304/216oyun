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
        public const float Most = .55f;

        /// 0: ışık yok, 1: ısı 100. Başlar başlamaz fark edilsin diye üçte birden başlar.
        public static float Strength(float heat) => heat < From ? 0 : Mathf.Lerp(.35f, 1, (heat - From) / (100 - From));
        /// Kırmızıdan maviye ve geri: saniye. Saniyede bir kereden sık yanıp sönmez.
        public static float Turn(float heat) => Mathf.Lerp(3, 1.8f, (heat - From) / (100 - From));

        public override void BuildUI(TycoonHud hud) => HeatLightView.Attach(hud, G);

        public override void Dev(DevMenu m) =>
            m.Row("Police light", () => $"{Strength(G.Get(Stat.Heat)) * 100:0}%", ("60", () => G.Set(Stat.Heat, 60, "Dev menu")), ("80", () => G.Set(Stat.Heat, 80, "Dev menu")), ("100", () => G.Set(Stat.Heat, 100, "Dev menu")));
    }

    /// Bu gece baskın gelirse ne olur? Kapı düğmesi ve ısı göstergesi buradan yazar (#539).
    public static class RaidRisk
    {
        /// Isı çubuğundaki baskın eşik çizgileri (30 / 60 / 80), tek kaynaktan gelir (#674).
        public static float[] Thresholds => PoliceNumbers.RaidThresholds;
        /// Bu gecenin baskın şansı, söylentinin çarpanıyla (5.3). İlk gecelerde ve bu gece baskın atlatıldıysa 0.
        public static float Chance(Game g) =>
            g.Venue == null || g.Night <= PoliceNumbers.SafeNights || g.Find<Police>()?.Raided == true ? 0 :
            Mathf.Min(1, PoliceNumbers.RaidChance(g.Get(Stat.Heat)) * (g.Find<Police>()?.Rumoured ?? 1));
        /// Rüşvetin bedeli, gözcünün indirimiyle: kart, kapı ve ısı ipucu aynı sayıyı yazar (#1161).
        public static int Bribe(Game g) => Mathf.RoundToInt(PoliceNumbers.Bribe(g.Venue.tier, g.Get(Stat.Heat)) * g.Value(Rooms.RaidBribe));
        public static int Lawyer(Game g) => StaffEventTuning.ByTier(PoliceNumbers.Lawyer, g.Venue.tier);
        /// Kasa rüşvete bile yetmiyor: baskın oyunu bitirebilir. Gizli giriş her zaman kurtarmaz, o yüzden varken de sayılır.
        public static bool Trapped(Game g) => g.Cash < Bribe(g);

        public static string Percent(Game g) => $"{Chance(g) * 100:0}%";
        /// Isı göstergesinin ipucuna eklenen sayılar. Tehlike yoksa boş.
        public static string Tip(Game g) => Chance(g) <= 0 ? "" :
            $" Raid risk tonight: {Percent(g)}. A bribe costs {Lang.Money(Bribe(g))}, a lawyer {Lang.Money(Lawyer(g))}." + (Trapped(g) ? " You cannot pay either." : "");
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

        /// Ekranın yarısı: dış kenarda güçlü, içeriye doğru yumuşakça söner; üst ve alt kenarda ortaya doğru da söner.
        static void Glow(MeshGenerationContext c, bool left)
        {
            const int Cols = 20, Rows = 20;
            var r = c.visualElement.contentRect;
            if (r.width < 1 || r.height < 1) return;
            float side = r.width * .24f, edge = r.height * .12f;
            static float Fall(float d, float wide) { float k = Mathf.Clamp01(1 - d / wide); return k * k; }

            var mesh = c.Allocate((Cols + 1) * (Rows + 1), Cols * Rows * 6);
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Cols; x++)
                {
                    // köşelere ve kenara yakın yerde nokta sık, içeride seyrek
                    float u = Mathf.Pow(x / (float)Cols, 1.8f), v = y / (float)Rows * 2 - 1;
                    float at = u * r.width, down = (1 + Mathf.Sign(v) * (1 - Mathf.Pow(1 - Mathf.Abs(v), 1.6f))) / 2 * r.height;
                    var colour = left ? Red : Blue;
                    float a = Fall(at, side), b = Fall(Mathf.Min(down, r.height - down), edge) * (1 - u) * (1 - u) * .7f;
                    colour.a = a + b - a * b;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(left ? at : r.width - at, down, Vertex.nearZ), tint = colour });
                }
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    int a = y * (Cols + 1) + x, b = a + 1, d = a + Cols + 2, e = a + Cols + 1;
                    // UI Toolkit saat yönünü ister; sağ yarı aynalanınca yön döner
                    foreach (int k in left ? new[] { a, b, d, a, d, e } : new[] { a, d, b, a, e, d }) mesh.SetNextIndex((ushort)k);
                }
        }

        bool shown;
        void Update()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            float heat = game.Get(Stat.Heat);
            bool show = !Settings.FewerFlashes && game.Phase is Phase.Day or Phase.Night or Phase.Closing && !VenueIntro.Playing;
            strength = Mathf.MoveTowards(strength, show ? HeatLight.Strength(heat) : 0, Time.unscaledDeltaTime * .8f);
            bool on = strength > 0;
            if (on != shown) { shown = on; layer.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; }
            if (!on) return;

            turn = Mathf.Repeat(turn + Time.unscaledDeltaTime / HeatLight.Turn(Mathf.Max(heat, HeatLight.From)), 1);
            float wave = Mathf.Sin(turn * 2 * Mathf.PI), most = strength * HeatLight.Most;
            left.style.opacity = most * Mathf.Lerp(.2f, 1, Mathf.Clamp01(wave));
            right.style.opacity = most * Mathf.Lerp(.2f, 1, Mathf.Clamp01(-wave));
        }
    }
}
