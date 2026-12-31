using System;
using UnityEngine;

namespace Casino.Tycoon
{
    public static class PotNumbers
    {
        public const int MinNights = 12, MaxNights = 15, Earliest = 25, Latest = 50;
        public const float Share = .1f, Demand = 1.25f;
        public const int Headline = 110, News = 60, DevAmount = 18000;
        public const float Width = 2.6f, Height = .64f, BadgeHeight = .28f, Gap = .06f, Digit = .32f;
        public const float Under = 1.6f, Depth = .1f, Rim = .04f, BadgeWidth = 1.16f, SmallDigit = .12f;
        public const float WallY = 2.28f, WallOut = .12f;
        public const float DollarHeight = .68f, DollarStroke = .05f, CommaStroke = .07f;

        /// İkramiye düşünce tabeladaki sayı bu kadar saniyede, bu kadar adımda sıfıra iner (#927).
        public const float FlowSeconds = .7f;
        public const int FlowSteps = 7;
        /// Slotların sesi bu kadar saniye yarıda kalır, sonra bu kadar saniyede geri gelir.
        public const float HushSeconds = 1.5f, HushBack = .8f;

        /// Düşüşten t saniye sonra tabelada yazan para.
        public static int Flow(int from, float t)
        {
            int step = t < 0 ? 0 : Mathf.Min(FlowSteps, Mathf.FloorToInt(t / FlowSeconds * FlowSteps + .001f) + 1);
            return (int)((long)from * (FlowSteps - step) / FlowSteps);
        }

        /// Düşüşten t saniye sonra slotların sesinin çarpanı.
        public static float HushAt(float t) => t < 0 ? 1 : Mathf.Lerp(HallCheer.BreathHum, 1, (t - HushSeconds) / HushBack);
    }

    public class BigPot : GameSystem<BigPot.Save>
    {
        [Serializable] public class Save
        {
            public int amount, nights, target, last;
            public bool tonight;
        }

        public const string Expense = "Jackpot pot";
        public override int Order => 5; // NightShift'ten sonra
        NightSim sim;
        bool open;
        int due;
        Guest lastPlayer, waiting;
        GameTable lastSlot;
        int fell;
        float fellAt = -1;

        /// İkramiye bu gece düştüyse üstünden geçen saniye, yoksa -1. Gece saatiyle akar: oyun durunca o da durur.
        float SinceFall => fellAt < 0 || G.Phase != Phase.Night || G.Skipping ? -1 : G.Clock - fellAt;
        /// Tabelada yazan para. Yalnız görüntüdür: Data.amount düştüğü anda sıfırdır.
        public int Shown => Data.amount == 0 && SinceFall >= 0 ? PotNumbers.Flow(fell, SinceFall) : Data.amount;
        /// Slotların sesinin çarpanı.
        public float Hush => PotNumbers.HushAt(SinceFall);

        public override void NewGame() => Draw();
        void Draw() => Data.target = G.Dice("big-pot").Next(PotNumbers.MinNights, PotNumbers.MaxNights + 1);

        public override void Mods(ModSheet m)
        {
            if (!Data.tonight || G.Venue == null || G.OnBoat) return;
            foreach (var d in G.Venue.hall.items)
                if (d.type == "slot" && G.OutOfUse(d) == null)
                {
                    m.Times(Mod.Demand, PotNumbers.Demand, Expense);
                    return;
                }
        }

        public override void NightStart()
        {
            sim = G.Find<NightShift>()?.Sim;
            open = sim != null && !G.OnBoat && sim.Plan.tables.Exists(t => t.open && t.type == "slot" && t.seats > 0);
            lastPlayer = waiting = null;
            fellAt = -1;
            lastSlot = null;
            if (!open || !Data.tonight) return;
            due = G.Dice("big-pot-time").Next(PotNumbers.Earliest, PotNumbers.Latest + 1);
            sim.Seated += Seated;
            sim.Played += Played;
        }

        void Seated(Guest guest)
        {
            if (Data.tonight && sim.Time >= due && guest.table.type == "slot") Drop(guest, guest.table);
        }

        void Played(Guest guest, GameTable table, int gain)
        {
            if (!Data.tonight || table.type != "slot") return;
            lastPlayer = guest;
            lastSlot = table;
            if (sim.Time >= due) Drop(guest, table);
        }

        public override void Tick(float dt)
        {
            if (open && Data.tonight && sim.Time >= due) DropNow();
            if (waiting == null || G.Skipping) return;
            if (waiting.table?.type != "slot") { waiting = null; return; }
            var floor = G.Find<NightFloor>();
            var body = floor?.BodyOf(waiting);
            if (!body || !body.Using || body.seat.item.data.id != waiting.table.id) return;
            waiting = null;
            if (floor.Cheer.React(body, body.seat.item, G.Clock, WinTier.Record)) return;
            HallCheer.Light(body.seat, WinTier.Record);
        }

        void DropNow(bool dev = false)
        {
            if (G.Phase != Phase.Night || sim == null || Data.last == G.Night) return;
            foreach (var t in sim.Plan.tables)
                if (t.open && t.type == "slot" && t.players.Count > 0)
                {
                    if (dev && Data.amount == 0) Data.amount = PotNumbers.DevAmount;
                    Drop(t.players[0], t);
                    return;
                }
        }

        void Drop(Guest guest, GameTable table)
        {
            int prize = Data.amount;
            guest.wallet += prize;
            Data.last = G.Night;
            (fell, fellAt) = (prize, G.Clock);
            Data.amount = Data.nights = 0;
            Data.tonight = false;
            Draw();
            G.Find<Press>()?.Tell(NewsTexts.PotFell);

            if (G.Skipping || !Hud.I) return;
            Hud.I.Toast("The jackpot fell: " + Lang.Money(prize), true);
            Sfx.Play("jackpot");
            if (!World.I || !World.I.items.TryGetValue(table.id, out var item) || !item) return;
            if (!Effects.Fewer && !Settings.FewerFlashes) JackpotLamp.On(item, Machine(guest, item));
            // Hesapta oturan müşteri salonda hâlâ yürüyebilir.
            if (guest.table == table) waiting = guest;
            else WinSpark.Show(item.transform.position + Vector3.up * item.built.height * item.data.scale);
        }

        /// Sırada yalnız kazananın makinesi parlar: oturduğu ya da yürüdüğü makine, henüz seçmediyse boş olanlardan biri.
        Seat Machine(Guest guest, PlacedItem item)
        {
            var seat = G.Find<NightFloor>()?.BodyOf(guest) is { } body ? body.seat : null;
            return seat != null && seat.item == item ? seat : item.seats.Find(s => !s.user) ?? item.seats[0];
        }

        public override void NightEnd(NightReport report)
        {
            if (!open) return;
            // Yalnız erken saatlerde oynandıysa son eli kazandır.
            if (Data.tonight && lastPlayer != null) Drop(lastPlayer, lastSlot);

            int net = 0;
            foreach (var t in sim.Plan.tables) if (t.type == "slot") net += t.take;
            int share = Mathf.RoundToInt(net * PotNumbers.Share);
            if (share > 0)
            {
                Data.amount += share;
                G.Add(Stat.Cash, -share, Expense);
            }
            if (Data.tonight) return;
            Data.nights = Math.Min(Data.nights + 1, Data.target);
            if (Data.nights < Data.target) return;
            Data.tonight = true;
            G.Find<Press>()?.Tell(NewsTexts.PotFull);
        }

        public override void BuildUI(TycoonHud hud)
        {
            if (!hud.GetComponent<PotSign>()) hud.gameObject.AddComponent<PotSign>();
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Fill the jackpot", () =>
            {
                if (Data.tonight) return;
                Data.nights = Data.target - 1;
                if (Data.amount == 0) Data.amount = PotNumbers.DevAmount;
            });
            m.Button("Drop the jackpot now", () => DropNow(true));
            m.Row("Jackpot", () => $"{Lang.Money(Data.amount)} · {Data.target - Data.nights} nights");
        }
    }
}
