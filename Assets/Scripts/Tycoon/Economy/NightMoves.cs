using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    public static class NightMoveNumbers
    {
        public const int Mood = 12, Seconds = 15, Heat = -4;
        /// İlk tıktan sonra düğme bu kadar gerçek saniye onay bekler (#1233).
        public const float SureSeconds = 5;
        public const float Raise = 1.5f, Quiet = .6f, RoundStay = 3f;
        /// Müşteri başına bedel. Mutlu ve dolu salonda ikram bedelini az geçer: her gece basılacak düğme olmasın (#1128).
        public static int Round(int tier) => tier switch { 1 => 4, 2 => 6, _ => 8 };
        /// "Raise the limit"in ısısı, mekâna göre: büyük mekânda bahis de büyüktür (#1128).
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
        /// Süren hamle; ışık ve ses buna bakar (MoveFeel, #919).
        public NightMove? Running => running;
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

        void Reset() { used.Clear(); sure = null; Stop(); }
        void Stop()
        {
            if (sim != null) sim.BetMultiplier = normal;
            running = null;
            Remaining = 0;
        }

        // ---------- iki adımlı onay (#1233) ----------
        NightMove? sure; float sureUntil;
        /// Para ya da ısı götüren hamle tek tıkla olmaz.
        static bool Asks(NightMove move) => move != NightMove.Quiet;
        public bool Sure(NightMove move, float now) => sure == move && now < sureUntil && WhyNot(move) == null;
        /// Düğmeye basıldı; now gerçek saniyedir. true: hamle yapıldı. false: onay bekliyor ya da yapılamaz.
        public bool Press(NightMove move, float now)
        {
            if (WhyNot(move) != null) return false;
            if (Asks(move) && !Sure(move, now)) { sure = move; sureUntil = now + NightMoveNumbers.SureSeconds; return false; }
            sure = null;
            return Use(move);
        }
        public string SureText(NightMove move) => move == NightMove.Round ? $"Sure? {Lang.Money(Cost)}" : $"Sure? Heat +{RaiseHeatNow}";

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

        /// Düğmede yazan kısa cümle; sayılar ipucunda durur (#902).
        public static string ShortText(NightMove move, int cost) => move switch
        {
            NightMove.Round => $"Happier guests, {Lang.Money(cost)}",
            NightMove.Raise => "Bigger bets, bigger risk",
            NightMove.Quiet => "Smaller bets, calmer police",
            _ => ""
        };
        /// Düğmenin ipucu: etkinin sayıları (#908 yazımıyla).
        public static string HoverText(NightMove move, int raiseHeat) => move switch
        {
            NightMove.Round => FormattableString.Invariant($"Mood +{NightMoveNumbers.Mood}, stay +{NightMoveNumbers.RoundStay:0} s"),
            NightMove.Raise => $"Bets +{Mathf.RoundToInt((NightMoveNumbers.Raise - 1) * 100)}% for {NightMoveNumbers.Seconds} s, wins too. Heat +{raiseHeat}",
            NightMove.Quiet => $"Bets −{Mathf.RoundToInt((1 - NightMoveNumbers.Quiet) * 100)}% for {NightMoveNumbers.Seconds} s, then Heat −{Mathf.Abs(NightMoveNumbers.Heat)}",
            _ => ""
        };
        public string ShortText(NightMove move) => ShortText(move, Cost);
        public string HoverText(NightMove move) => HoverText(move, RaiseHeatNow);

        public bool Use(NightMove move)
        {
            if (WhyNot(move) != null) return false;
            used.Add(move);
            if (move == NightMove.Round)
            {
                G.Add(Stat.Cash, -Cost, "Round on the house");
                Serve(sim);
                G.Find<NightFloor>()?.Round(); // yalnız görüntü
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

        internal static void Serve(NightSim sim)
        {
            foreach (var g in sim.Inside)
            {
                g.mood = Mathf.Min(100, g.mood + NightMoveNumbers.Mood);
                g.stay += NightMoveNumbers.RoundStay;
            }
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
            m.Row("Move feel", () => FormattableString.Invariant($"raise {MoveFeel.Raise:0.00}, quiet {MoveFeel.Quiet:0.00}, tables lit {TablePools.Count}"));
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
            void Row(NightMove move, Ico icon, string name)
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
                    line.text = done ? "Used tonight" : noGuests ? "No guests inside" : tooLate ? "Too late for full quiet hour" : Sure(move, Time.unscaledTime) ? SureText(move) : ShortText(move);
                    button.tooltip = HoverText(move);
                    bar.style.width = Length.Percent(active ? 100 * Remaining / NightMoveNumbers.Seconds : 0);
                });
                button.RegisterCallback<ClickEvent>(_ =>
                {
                    string why = WhyNot(move);
                    if (why == null && move == NightMove.Round && Sure(move, Time.unscaledTime) && Cost > shown) why = $"Now {Lang.Money(Cost)}. Click again";
                    if (why != null) { Sfx.Play("no"); Hud.I.Toast(why); }
                    else { Press(move, Time.unscaledTime); Sfx.Play("click"); }
                    Draw();
                });
            }
            Row(NightMove.Round, Ico.Glass, "A round on the house");
            Row(NightMove.Raise, Ico.Coin, "Raise the limit");
            Row(NightMove.Quiet, Ico.Moon, "Quiet hour");
            void Draw()
            {
                bool show = G.Phase == Phase.Night && G.Night > 1;
                if (!show)
                {
                    if (!panel.ClassListContains("early-none")) panel.EnableInClassList("early-none", true);
                    return;
                }
                panel.EnableInClassList("early-none", false);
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
