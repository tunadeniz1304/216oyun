using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    public enum Poster { None, Neighbours, High, Two }

    public static class PosterNumbers
    {
        public const float Pull = 1.5f, Quarter = .25f; // Quarter: aynı afiş ikinci gece bu kadar çeker (#743)
        public static readonly (Mod mod, string tag, float value)[][] Effects =
        {
            Array.Empty<(Mod, string, float)>(),
            new[] { (Guests.PullOf(GuestType.Local), "Shopkeepers", Pull), (Mod.Demand, "Demand", 1.15f), (NightPoster.Bets, "Bets", .9f) },
            new[] { (Guests.PullOf(GuestType.Gambler), "Gamblers", Pull), (Mod.Demand, "Demand", .85f), (NightPoster.Bets, "Bets", 1.1f), (Mod.HeatGain, "Heat gain", 1.15f) },
            new[] { (Mod.Demand, "Demand", 1.1f), (Mod.Comfort, "Comfort", 1f), (Mod.DrinkIncome, "Drink income", .6f) }
        };
    }

    public class NightPoster : GameSystem<NightPoster.Save>
    {
        public static readonly Mod Bets = new("Bets", 1);
        static readonly string[] Names = { "Just a night", "Neighbours' night", "High table", "Two for one" };
        [Serializable] public class Save { public Poster tonight, last; public int streak; }
        public string Label => "Poster: " + Names[(int)Data.tonight];
        bool Offered => G.Phase == Phase.Day && G.Night >= 2 && G.Find<FirstNight>()?.Guiding != true;
        public bool HasOpenBar => G.Venue != null && G.Venue.hall.items.Exists(d => Bars.Is(d.type) && G.OutOfUse(d) == null);

        public override void MovedIn() { Data.tonight = Data.last = Poster.None; Data.streak = 0; }
        public override void DayStart() => Data.tonight = Poster.None;
        public override void NightStart() { if (Data.tonight == Poster.Two && !HasOpenBar) Data.tonight = Poster.None; }
        public override void NightDone(NightReport report)
        {
            Data.streak = Data.tonight == Poster.None ? 0 : Data.last == Data.tonight ? Data.streak + 1 : 1;
            Data.last = Data.tonight;
        }

        public string WhyNot(Poster p)
        {
            if (!Offered) return "Choose by day after the first night";
            if (p == Poster.Two && !HasOpenBar) return "Needs an open bar";
            if (p != Poster.None && Strength(p) <= 0) return "Needs a night off";
            return null;
        }

        public bool Pick(Poster poster)
        {
            if (WhyNot(poster) != null) return false;
            Data.tonight = poster;
            G.Save();
            return true;
        }

        public float Strength(Poster p) => p == Poster.None || p != Data.last || Data.streak == 0 ? 1 :
            Data.streak == 1 ? PosterNumbers.Quarter : 0;

        // Aynı satır hem karttaki yazıya hem hesaba gider.
        float Value(Poster p, Mod mod, float full)
        {
            float s = Strength(p);
            if (mod == Mod.Comfort) return s >= 1 ? full : 0;
            return mod.Base + (full - mod.Base) * s;
        }

        public override void Mods(ModSheet m)
        {
            var p = Data.tonight;
            if (p == Poster.None || G.Night < 2) return;
            if (p == Poster.Two && !HasOpenBar) return;
            if (Strength(p) <= 0) return;
            foreach (var (mod, _, full) in PosterNumbers.Effects[(int)p])
            {
                float value = Value(p, mod, full);
                if (mod == Mod.Comfort) { if (value > 0) m.Add(mod, value, Names[(int)p]); }
                else m.Times(mod, value, Names[(int)p]);
            }
        }

        /// Çarpanı işaretli yüzdeye çevirir: 1,5 → +50%, 0,9 → −10%.
        static string Percent(float value) =>
            (value >= 1 ? "+" : "−") + Math.Round(Math.Abs(value - 1) * 100, MidpointRounding.AwayFromZero) + "%";

        public string Tags(Poster p) => p == Poster.None ? "No changes" :
            Strength(p) <= 0 ? "No effect tonight" :
            string.Join(" · ", PosterNumbers.Effects[(int)p]
                .Where(e => !(e.mod == Mod.Comfort && Value(p, e.mod, e.value) <= 0))
                .Select(e => e.mod == Mod.Comfort ? e.tag + " +" + Value(p, e.mod, e.value) : e.tag + " " + Percent(Value(p, e.mod, e.value))));

        public string Forecast(Poster p, NightPlan baseline = null)
        {
            var shift = G.Find<NightShift>();
            NightPlan a, b;
            if (baseline != null)
            {
                a = baseline;
                if (p == Poster.None) b = baseline;
                else { var was = Data.tonight; Data.tonight = p; b = shift.Plan(); Data.tonight = was; }
            }
            else (a, b) = shift.Compare(ref Data.tonight, Poster.None, p);
            if (a.Total != b.Total) return $"About {b.Total} guests instead of {a.Total}";
            if (p != Poster.None && a.capacity > 0 && a.guests == a.capacity) return "Your room is full either way";
            return $"About {b.Total} guests" + (p == Poster.None ? "" : " either way");
        }

        public override void BuildUI(TycoonHud hud)
        {
            var caps = hud.DoorActions.Q(className: "he-last-slot"); // Last night ile yan yana küçük simge (#839)
            var row = TycoonHud.Box("btn he-menu he-mini poster-trigger", caps, true);
            var tray = TycoonHud.Box("panel poster-tray", hud.DoorActions, true);
            tray.style.display = DisplayStyle.None;
            var sheet = UnityEngine.Resources.Load<StyleSheet>("UI/Tycoon/NightPoster");
            if (sheet != null) { tray.styleSheets.Add(sheet); row.styleSheets.Add(sheet); }
            row.Add(new Icon(Ico.Note));
            var label = Hud.Text("", "btn-text");
            row.Add(label);
            bool open = false;
            void PlaceTray()
            {
                float bottom = hud.DoorActions.layout.height - caps.layout.y + 6;
                tray.style.bottom = bottom > 20 ? bottom : 114;
                tray.BringToFront();
            }
            void FillTray()
            {
                tray.Clear();
                var top = TycoonHud.Box("poster-top", tray);
                top.Add(Hud.Text("Tonight's poster", "poster-title"));
                var close = TycoonHud.Box("x", top, true);
                close.Add(new Icon(Ico.Close, 18));
                close.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); open = false; Draw(); });
                var list = TycoonHud.Scroll("poster-scroll", tray);
                NightPlan baseline = null;
                foreach (Poster p in Enum.GetValues(typeof(Poster)))
                {
                    string why = WhyNot(p);
                    bool selected = p == Data.tonight, blocked = why != null;
                    var card = TycoonHud.Box("rig poster-card" + (selected ? " poster-on" : "") + (blocked ? " poster-off" : ""), list, true);
                    card.Add(new Icon(selected ? Ico.Check : blocked ? Ico.Lock : Ico.Note, 22));
                    var text = TycoonHud.Box("rig-text poster-body", card);
                    var head = TycoonHud.Box("poster-head", text);
                    head.Add(Hud.Text(Names[(int)p], "rig-name"));
                    if (Strength(p) == PosterNumbers.Quarter && !blocked)
                    {
                        var badge = TycoonHud.Box("poster-badge", head);
                        var ico = new Icon(Ico.Bang, 16);
                        ico.style.marginRight = 4;
                        badge.Add(ico);
                        badge.Add(Hud.Text("Weaker tonight", "poster-badge-text"));
                    }
                    if (why == "Needs a night off")
                    {
                        var badge = TycoonHud.Box("poster-badge poster-badge-off", head);
                        badge.Add(Hud.Text("Night off", "poster-badge-text"));
                    }
                    if (why == "Needs an open bar")
                    {
                        var badge = TycoonHud.Box("poster-badge poster-badge-off", head);
                        badge.Add(Hud.Text("Needs bar", "poster-badge-text"));
                    }
                    void Line(string words) => text.Add(Hud.Text(words, "rig-state poster-line"));
                    if (blocked) Line(why);
                    else
                    {
                        if (baseline == null)
                        {
                            var was = Data.tonight; Data.tonight = Poster.None;
                            baseline = G.Find<NightShift>().Plan();
                            Data.tonight = was;
                        }
                        Line(Tags(p)); Line(Forecast(p, baseline));
                    }
                    var choice = p;
                    card.RegisterCallback<ClickEvent>(_ =>
                    {
                        string reason = WhyNot(choice);
                        if (reason != null) { Sfx.Play("no"); Hud.I.Toast(reason); return; }
                        if (!Pick(choice)) return;
                        Sfx.Play("click");
                        open = false;
                        Draw();
                    });
                }
            }
            void Draw()
            {
                if (Data.tonight == Poster.Two && !HasOpenBar) Data.tonight = Poster.None;
                bool show = Offered;
                if (!show || hud.WindowOpen) open = false;
                row.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                tray.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                if (open) PlaceTray();
                label.text = Names[(int)Data.tonight]; // afiş seçilmediyse yalnız simge
                label.style.display = Data.tonight == Poster.None ? DisplayStyle.None : DisplayStyle.Flex;
                row.tooltip = Label;
            }
            row.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                open = !open;
                if (open) { FillTray(); PlaceTray(); }
                Draw();
            });
            G.PhaseChanged += () => { open = false; Draw(); };
            row.schedule.Execute(() => { if (G.Phase == Phase.Day) Draw(); }).Every(200);
            Draw();
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Next poster", () =>
            {
                for (int i = 1; i <= Names.Length; i++)
                {
                    var next = (Poster)(((int)Data.tonight + i) % Names.Length);
                    if (WhyNot(next) != null) continue;
                    if (Pick(next)) { Hud.I.Toast(Label); return; }
                }
                Hud.I.Toast("Choose by day after the first night");
            });
            m.Button("Repeat poster (half)", () =>
            {
                var p = Data.tonight != Poster.None ? Data.tonight : Poster.Neighbours;
                Data.last = p;
                Data.streak = 1;
                Hud.I.Toast(Names[(int)p] + ": weaker tonight");
            });
            m.Button("Poster night off", () =>
            {
                var p = Data.tonight != Poster.None ? Data.tonight : Poster.Neighbours;
                Data.last = p;
                Data.streak = 2;
                if (Data.tonight == p) Data.tonight = Poster.None;
                Hud.I.Toast(Names[(int)p] + ": needs a night off");
            });
        }
    }
}
