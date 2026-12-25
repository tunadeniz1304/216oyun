using System;
using System.Globalization;
using System.Linq;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    public enum Poster { None, Neighbours, High, Two }

    public static class PosterNumbers
    {
        public const float Pull = 1.5f, Half = .5f, Quarter = .25f;
        public static readonly (Mod mod, string tag, float value)[][] Effects =
        {
            Array.Empty<(Mod, string, float)>(),
            new[] { (Guests.PullOf(GuestType.Local), "Locals", Pull), (Mod.Demand, "Demand", 1.15f), (NightPoster.Bets, "Bets", .9f) },
            new[] { (Guests.PullOf(GuestType.Gambler), "Gamblers", Pull), (Mod.Demand, "Demand", .85f), (NightPoster.Bets, "Bets", 1.2f), (Mod.HeatGain, "Heat gain", 1.15f) },
            new[] { (Mod.Demand, "Demand", 1.1f), (Mod.Comfort, "Comfort", 2f), (Mod.DrinkIncome, "Drink income", .6f) }
        };
    }

    public class NightPoster : GameSystem<NightPoster.Save>
    {
        public static readonly Mod Bets = new("Bets", 1);
        static readonly string[] Names = { "Just a night", "Neighbours' night", "High table", "Two for one" };
        [Serializable] public class Save { public Poster tonight, last; public int streak; }
        public string Label => "Poster: " + Names[(int)Data.tonight];
        bool Offered => G.Phase == Phase.Day && G.Night >= 2 && G.Find<FirstNight>()?.Guiding != true;

        public override void MovedIn() { Data.tonight = Data.last = Poster.None; Data.streak = 0; }
        public override void DayStart() => Data.tonight = Poster.None;
        public override void NightDone(NightReport report)
        {
            Data.streak = Data.tonight == Poster.None ? 0 : Data.last == Data.tonight ? Data.streak + 1 : 1;
            Data.last = Data.tonight;
        }

        public bool Pick(Poster poster)
        {
            if (!Offered) return false;
            Data.tonight = poster;
            G.Save();
            return true;
        }

        public float Strength(Poster p) => p == Poster.None || p != Data.last || Data.streak == 0 ? 1 :
            Data.streak == 1 ? PosterNumbers.Half : PosterNumbers.Quarter;

        // Aynı satır hem düğmeye hem hesaba gider.
        float Value(Poster p, Mod mod, float full) => mod.Base + (full - mod.Base) * Strength(p);
        public override void Mods(ModSheet m)
        {
            var p = Data.tonight;
            if (p == Poster.None || G.Night < 2) return;
            foreach (var (mod, _, full) in PosterNumbers.Effects[(int)p])
            {
                float value = Value(p, mod, full);
                if (mod == Mod.Comfort) m.Add(mod, value, Names[(int)p]);
                else m.Times(mod, value, Names[(int)p]);
            }
        }

        public string Tags(Poster p) => p == Poster.None ? "No changes" :
            string.Join(" · ", PosterNumbers.Effects[(int)p].Select(e => e.tag + (e.mod == Mod.Comfort ? " +" : " x") +
                Value(p, e.mod, e.value).ToString("0.####", CultureInfo.InvariantCulture)));

        public string Forecast(Poster p)
        {
            var (a, b) = G.Find<NightShift>().Compare(ref Data.tonight, Poster.None, p);
            if (a.Total != b.Total) return $"About {b.Total} guests instead of {a.Total}";
            if (p != Poster.None && a.capacity > 0 && a.guests == a.capacity) return "Your room is full either way";
            return $"About {b.Total} guests" + (p == Poster.None ? "" : " either way");
        }

        public override void BuildUI(TycoonHud hud)
        {
            var row = TycoonHud.Box("rig", hud.DoorActions, true);
            row.PlaceBehind(hud.DoorActions.Q(className: "open"));
            row.style.marginBottom = 5;
            row.Add(new Icon(Ico.Note, 18));
            var label = Hud.Text("", "rig-name");
            label.style.marginLeft = 8;
            row.Add(label);
            void Draw()
            {
                row.style.display = Offered ? DisplayStyle.Flex : DisplayStyle.None;
                label.text = Label;
            }
            row.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                hud.Window("Tonight's poster", panel =>
                {
                    foreach (Poster p in Enum.GetValues(typeof(Poster)))
                    {
                        var card = TycoonHud.Box("rig", panel, true);
                        card.style.marginTop = 5;
                        card.Add(new Icon(p == Data.tonight ? Ico.Check : Ico.Note, 24));
                        var text = TycoonHud.Box("rig-text", card);
                        text.Add(Hud.Text(Names[(int)p], "rig-name"));
                        void Line(string words)
                        {
                            var line = Hud.Text(words, "rig-state");
                            line.style.opacity = 1;
                            line.style.color = (UnityEngine.Color)new UnityEngine.Color32(72, 89, 104, 255);
                            text.Add(line);
                        }
                        Line(Tags(p));
                        Line(Forecast(p));
                        if (Strength(p) < 1) Line(Strength(p) == PosterNumbers.Half ?
                            "Second night in a row: half effect" : "Third night or more: quarter effect");
                        card.RegisterCallback<ClickEvent>(_ =>
                        {
                            if (!Pick(p)) return;
                            Sfx.Play("click");
                            Draw();
                            hud.CloseWindow();
                        });
                    }
                });
            });
            G.PhaseChanged += Draw;
            row.schedule.Execute(Draw).Every(200);
            Draw();
        }

        public override void Dev(DevMenu m) => m.Button("Next poster", () =>
        {
            if (Pick((Poster)(((int)Data.tonight + 1) % Names.Length))) Hud.I.Toast(Label);
            else Hud.I.Toast("Choose by day after the first night");
        });
    }
}
