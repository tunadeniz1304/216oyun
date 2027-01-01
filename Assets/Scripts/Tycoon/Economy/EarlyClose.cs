using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Gece boyunca duran "Close early" düğmesi (#432): kapıları şimdi kapatır, o gece mekânın ısısı eklenmez ve ısı düşer (Heat).
    /// İlk tık sorar, ikincisi kapatır. İlk gecede yoktur.
    public class EarlyClose : GameSystem
    {
        /// Soru kaç saniye bekler (duraklatınca da akar).
        const float AskSeconds = 5;

        /// Düğme görünür mü?
        public bool Offered => G.Phase == Phase.Night && G.Night > 1 && !G.OnBoat;

        /// Şimdi neden kapatılamıyor? Kapatılabiliyorsa null. Kapanan gecede baskın ve soygun cezasız kalkardı.
        public string WhyNot()
        {
            if (!Offered) return "Not now";
            if (G.Find<Police>() is { } p && (p.Raiding || p.Coming && !p.Raided)) return "The police are here";
            if (G.Find<Events>()?.Lives.Any(e => e.what is RobberyEvent) == true) return "Stop the robber first";
            if (G.Clock < Tuning.EarlyFrom) return $"Opens at {FirstCall(G.Venue?.tier ?? 1)}";
            return G.Clock >= Tuning.EarlyUntil ? "Too late for tonight" : null;
        }

        public bool Close()
        {
            if (WhyNot() != null) return false;
            G.Find<Events>()?.DropQueue(); // kapanan gecede sıradaki kart gelmez
            G.CloseEarly();
            return true;
        }

        // ---------- düğme ----------
        /// Tuning.EarlyFrom'un o mekânın saatindeki karşılığı, onar dakika.
        public static string FirstCall(int tier) => Game.Hour(Tuning.Opens + Mathf.FloorToInt(Tuning.MinutesOpen(tier) * Tuning.EarlyFrom / Tuning.NightLength / 10 + .001f) * 10);
        /// Tuning.EarlyUntil'in o mekânın saatindeki karşılığı, onar dakika: ilk mekânda 02:00, sonrakilerde 04:00.
        public static string LastCall(int tier) => Game.Hour(Tuning.Opens + Mathf.FloorToInt(Tuning.MinutesOpen(tier) * Tuning.EarlyUntil / Tuning.NightLength / 10 + .001f) * 10);
        /// Düğmede yazan kısa cümle; kural ipucunda durur (#902).
        public const string ShortText = "Less money, less heat";
        public static string CalmText(int tier) => $"Before {LastCall(tier)}: Heat −{PoliceNumbers.CalmNight}, no venue Heat";
        VisualElement panel, button;
        Label sub;
        float askedAt = -1;
        bool Asked => askedAt >= 0 && Time.unscaledTime - askedAt < AskSeconds;

        public override void NightStart() => askedAt = -1;

        public override void BuildUI(TycoonHud hud)
        {
            panel = hud.Panel("Close early", Slot.Bottom, When.Night, "EarlyClose");
            panel.AddToClassList("early");
            button = TycoonHud.Box("rig early-btn", panel, true);
            button.Add(new Icon(Ico.Door, 28));
            var text = TycoonHud.Box("rig-text", button);
            text.Add(Hud.Text("Close early", "rig-name"));
            text.Add(sub = Hud.Text("", "rig-state"));
            button.RegisterCallback<ClickEvent>(_ => Press());
            panel.schedule.Execute(() => { if (G.Phase == Phase.Night) Draw(); }).Every(100);
            G.PhaseChanged += Draw;
            Draw();
        }

        void Press()
        {
            if (WhyNot() is { } why)
            {
                Sfx.Play("no");
                Hud.I.Toast(why);
            }
            else if (!Asked)
            {
                Sfx.Play("click");
                askedAt = Time.unscaledTime;
            }
            else
            {
                askedAt = -1;
                Close();
            }
            Draw();
        }

        void Draw()
        {
            if (panel == null || Game.I != G) return;
            // panelin display değerini TycoonHud yazar, burada içi gizlenir
            panel.EnableInClassList("early-none", !Offered);
            if (!Offered) return;
            string why = WhyNot();
            button.EnableInClassList("early-shut", why != null);
            button.EnableInClassList("early-ask", why == null && Asked);
            sub.text = why ?? (Asked ? "Click again to close" : ShortText);
            button.tooltip = CalmText(G.Venue.tier);
        }

        // ---------- deneme ----------
        /// F1'den hızlı geçilen gece bu saniyede kapanır; kapalıysa -1.
        float skipAt = -1;
        public override void Tick(float dt) { if (skipAt >= 0 && G.Skipping && G.Clock >= skipAt) Close(); }
        /// Geceyi hızlı geçer ve ortasında erken kapatır.
        public void SkipHalf()
        {
            skipAt = Tuning.NightLength / 2;
            try { G.SkipNight(); } finally { skipAt = -1; }
        }
        public override void Dev(DevMenu m) => m.Button("Skip this night, close halfway", () =>
        {
            if (G.Phase == Phase.Report) G.NextDay();
            if (G.Phase is Phase.Day or Phase.Night && G.Night > 1) SkipHalf(); else Hud.I.Toast("Not on the first night");
        });
    }
}
