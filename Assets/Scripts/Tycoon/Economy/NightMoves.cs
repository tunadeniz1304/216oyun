using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    public static class NightMoveNumbers
    {
        public const int Mood = 12, Seconds = 15, Heat = -4, RaiseHeat = 1;
        public const float Raise = 1.5f, Quiet = .6f, RoundStay = 10f;
        public static int Round(int tier) => tier switch { 1 => 2, 2 => 4, _ => 6 };
        public static int RaiseHeatOf(int tier) => tier switch { 1 => 1, 2 => 2, _ => 4 };
    }

    public enum NightMove { Round, Raise, Quiet }

    /// Gece başında haklar geri gelir. Süre salonun değil gece saatinin süresidir.
    public class NightMoves : GameSystem
    {
        public const string Raised = "Raised limit";
        readonly HashSet<NightMove> used = new();
        NightSim sim;
        float normal, until;
        NightMove? running;
        public float Remaining { get; private set; }
        public override int Order => 1;
        public int Cost => (sim?.Inside.Count ?? 0) * NightMoveNumbers.Round(G.Venue.tier);
        public int RaiseHeatNow => NightMoveNumbers.RaiseHeatOf(G.Venue?.tier ?? 1);
        public bool TooLateForQuiet => G.Clock + NightMoveNumbers.Seconds > Tuning.NightLength + .0001f;
        public override void NightStart()
        {
            sim = G.Find<NightShift>()?.Sim;
            normal = sim?.BetMultiplier ?? 1;
            Reset();
        }

        void Reset() { used.Clear(); Stop(); }
        void Stop()
        {
            if (sim != null) sim.BetMultiplier = normal;
            running = null;
            Remaining = 0;
        }

        public string WhyNot(NightMove move)
        {
            if (G.Phase != Phase.Night || G.Skipping || sim == null) return "Only at night";
            if (G.Night < 2) return "Not on the first night";
            if (G.Clock >= Tuning.NightLength || G.Find<SecretExit>()?.Running == true) return "Doors are closing";
            if (G.LightsOff) return "Turn on the lights first";
            if (G.Find<Police>()?.Raiding == true) return "The police are here";
            if (G.Find<Events>()?.Card != null) return "Answer the card first";
            if (used.Contains(move)) return "Used tonight";
            if (move != NightMove.Round)
            {
                if (running != null) return "Wait for the current bet limit to end";
                if (move == NightMove.Quiet && TooLateForQuiet) return "Too late for full quiet hour";
                return null;
            }
            if (sim.Inside.Count == 0) return "No guests inside";
            return G.Cash < Cost ? "Not enough cash" : null;
        }

        public bool Use(NightMove move)
        {
            if (WhyNot(move) != null) return false;
            used.Add(move);
            if (move == NightMove.Round)
            {
                G.Add(Stat.Cash, -Cost, "Round on the house");
                foreach (var g in sim.Inside)
                {
                    g.mood = Mathf.Min(100, g.mood + NightMoveNumbers.Mood);
                    g.stay += NightMoveNumbers.RoundStay;
                }
            }
            else
            {
                running = move;
                Remaining = NightMoveNumbers.Seconds;
                until = G.Clock + Remaining;
                if (move == NightMove.Raise) G.Add(Stat.Heat, RaiseHeatNow, Raised);
                sim.BetMultiplier = normal * (move == NightMove.Raise ? NightMoveNumbers.Raise : NightMoveNumbers.Quiet);
            }
            return true;
        }

        public override void Tick(float dt)
        {
            if (running == null) return;
            Remaining = until - G.Clock;
            if (Remaining > .0001f) return;
            if (running == NightMove.Quiet && until <= Tuning.NightLength + .0001f) G.Add(Stat.Heat, NightMoveNumbers.Heat, "Quiet hour");
            Stop();
        }
        public override void NightEnd(NightReport report) => Stop();
        public override void Dev(DevMenu m)
        {
            m.Button("Give back tonight's moves", Reset);
            m.Button("Last 10s of night", () =>
            {
                if (G.Phase != Phase.Night) { Hud.I.Toast("Only at night"); return; }
                float left = Tuning.NightLength - 10f - G.Clock;
                for (float t = 0; t < left && G.Phase == Phase.Night; t += .25f) G.Tick(Mathf.Min(.25f, left - t));
            });
        }

        public override void BuildUI(TycoonHud hud)
        {
            var panel = hud.Panel("Night moves", Slot.Bottom, When.Night, "EarlyClose");
            panel.AddToClassList("early");
            var poster = Hud.Text("", "night-poster");
            panel.Add(poster);
            var box = TycoonHud.Box("night-moves", panel); // alt ortada, Close early ile yan yana (#839)
            var rows = new List<Action>();
            void Row(NightMove move, Ico icon, string name, Func<string> detail)
            {
                var button = TycoonHud.Box("rig night-move-row", box, true);
                button.Add(new Icon(icon, 26));
                var text = TycoonHud.Box("rig-text", button);
                var title = Hud.Text(name, "rig-name");
                var line = Hud.Text("", "rig-state");
                text.Add(title);
                text.Add(line);
                var bar = TycoonHud.Box("meter-fill move-time", button);
                int shown = 0;
                rows.Add(() =>
                {
                    bool active = running == move, done = !active && used.Contains(move);
                    bool noGuests = !active && !done && move == NightMove.Round && (sim == null || sim.Inside.Count == 0);
                    bool tooLate = !active && !done && move == NightMove.Quiet && TooLateForQuiet;
                    bool off = noGuests || tooLate;
                    shown = Cost;
                    button.EnableInClassList("move-used", done);
                    button.EnableInClassList("move-off", off);
                    title.text = active ? $"{name} {Mathf.CeilToInt(Remaining)}s" : name;
                    line.text = done ? "Used tonight" : noGuests ? "No guests inside" : tooLate ? "Too late for full quiet hour" : detail();
                    bar.style.width = Length.Percent(active ? 100 * Remaining / NightMoveNumbers.Seconds : 0);
                });
                button.RegisterCallback<ClickEvent>(_ =>
                {
                    string why = WhyNot(move);
                    if (why == null && move == NightMove.Round && Cost > shown) why = $"Now {Lang.Money(Cost)}. Click again";
                    if (why != null) { Sfx.Play("no"); Hud.I.Toast(why); }
                    else if (Use(move)) Sfx.Play("click");
                    Draw();
                });
            }
            Row(NightMove.Round, Ico.Glass, "A round on the house", () => FormattableString.Invariant($"{Lang.Money(Cost)}, mood +{NightMoveNumbers.Mood}, stay +{NightMoveNumbers.RoundStay:0}s"));
            Row(NightMove.Raise, Ico.Coin, "Raise the limit", () => FormattableString.Invariant($"{NightMoveNumbers.Seconds}s bets x{NightMoveNumbers.Raise}, wins too, Heat +{RaiseHeatNow}"));
            Row(NightMove.Quiet, Ico.Moon, "Quiet hour", () => FormattableString.Invariant($"{NightMoveNumbers.Seconds}s bets x{NightMoveNumbers.Quiet}, then Heat {NightMoveNumbers.Heat}"));
            void Draw()
            {
                bool show = G.Phase == Phase.Night && G.Night > 1;
                panel.EnableInClassList("early-none", !show);
                if (!show) return;
                var sign = G.Find<NightPoster>();
                poster.text = sign?.Label;
                poster.style.display = sign == null || sign.Data.tonight == Poster.None ? DisplayStyle.None : DisplayStyle.Flex;
                foreach (var row in rows) row();
            }
            panel.schedule.Execute(Draw).Every(100);
            G.PhaseChanged += Draw;
            Draw();
        }
    }
}
