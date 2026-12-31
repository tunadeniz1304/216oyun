using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Şehir Karanlıkta Kalır, Tek Işık Sende (#1264): sayılar.
    public static class BlackoutTuning
    {
        public const int MinNight = 4, Cooldown = 12;
        public const float Chance = .06f;
        public const float DemandMultiplier = 1.85f;
        /// Jeneratörün başlangıç mazotu (gecenin ~%65'ine yeter) ve tam depo süresi (saniye).
        public const float StartFuel = .65f, TankSeconds = 72f, RefuelAmount = .5f;
        public static readonly int[] RefuelCost = { 150, 350, 700 };
        public const int SurvivedRep = 2;
    }

    /// Şehir elektrik kesintisi (#1264): yalnız çalışan bir jeneratör varken tetiklenebilir.
    /// Cadde ve çevre kararır, yalnız oyuncunun tabelası ve salonu yanar; karanlık sokaktan kalabalık salona akar,
    /// jeneratör mazotu tükenmeden yakıt eklenmezse salon da kararır.
    public class CityBlackout : GameSystem<CityBlackout.Save>
    {
        [Serializable] public class Save { public int lastNight; }

        public const string Why = "City blackout", FuelWhy = "Generator fuel";

        /// NightShift'ten (0) önce: talep çarpanı gecenin planına girsin.
        public override int Order => -5;

        public bool Active { get; private set; }
        public bool OutOfFuel { get; private set; }
        public float Fuel { get; private set; }
        public int RefillsTonight { get; private set; }

        bool forced;
        VisualElement panel, fuelFill, refuelBtn;
        Label fuelText, stateText;

        /// Çevre ve sokak şu an elektrik kesintisinde mi?
        public static bool StreetDark => Game.I?.Find<CityBlackout>() is { Active: true } && Game.I.Phase is Phase.Night or Phase.Closing;
        /// Mazot bittiği için salon da karardı mı?
        public static bool SalonDark => Game.I?.Find<CityBlackout>() is { Active: true, OutOfFuel: true } && Game.I.Phase is Phase.Night or Phase.Closing;

        public bool HasWorkingGenerator =>
            G.Venue != null && G.Venue.hall.items.Exists(d => d.type == GeneratorPack.KeyName && !d.broken && G.OutOfUse(d) == null);

        public int RefuelCost => StaffEventTuning.ByTier(BlackoutTuning.RefuelCost, G.Venue?.tier ?? 1);

        bool WillTriggerTonight()
        {
            if (forced) return HasWorkingGenerator;
            if (!HasWorkingGenerator) return false;
            if (G.Night < BlackoutTuning.MinNight) return false;
            if (Data.lastNight > 0 && G.Night - Data.lastNight < BlackoutTuning.Cooldown) return false;
            return G.Dice("city blackout").NextDouble() < BlackoutTuning.Chance;
        }

        public override void Mods(ModSheet m)
        {
            bool on = G.Phase == Phase.Night ? Active && !OutOfFuel : WillTriggerTonight();
            if (on) m.Times(Mod.Demand, BlackoutTuning.DemandMultiplier, "Only lit house in blackout");
        }

        public override void NightStart()
        {
            Active = OutOfFuel = false;
            Fuel = 0;
            RefillsTonight = 0;
            if (WillTriggerTonight()) BeginBlackout();
            forced = false;
            RefreshUI();
        }

        public void BeginBlackout()
        {
            if (!HasWorkingGenerator) return;
            Active = true;
            OutOfFuel = false;
            Fuel = BlackoutTuning.StartFuel;
            RefillsTonight = 0;
            Data.lastNight = G.Night;
            if (!G.Skipping && Hud.I) Hud.I.Toast("City blackout! Only your sign is lit — watch the generator fuel!");
            RefreshUI();
        }

        public override void Tick(float dt)
        {
            if (G.Phase != Phase.Night || !Active) return;
            if (!OutOfFuel && dt > 0)
            {
                Fuel = Mathf.Max(0, Fuel - dt / BlackoutTuning.TankSeconds);
                if (Fuel <= 0)
                {
                    OutOfFuel = true;
                    if (!G.Skipping && Hud.I) Hud.I.Toast("The generator ran dry! The hall goes dark.");
                }
            }
            RefreshUI();
        }

        public bool Refuel()
        {
            if (!Active || OutOfFuel) return false;
            int cost = RefuelCost;
            if (G.Cash < cost) return false;
            G.Add(Stat.Cash, -cost, FuelWhy);
            Fuel = Mathf.Min(1f, Fuel + BlackoutTuning.RefuelAmount);
            RefillsTonight++;
            RefreshUI();
            return true;
        }

        public override void NightEnd(NightReport report)
        {
            if (Active && !OutOfFuel)
                G.Add(Stat.Reputation, BlackoutTuning.SurvivedRep, Why);
            Active = OutOfFuel = forced = false;
            RefreshUI();
        }

        public override void MovedIn()
        {
            Active = OutOfFuel = forced = false;
            RefreshUI();
        }

        public override void BuildUI(TycoonHud hud)
        {
            panel = hud.Panel("Blackout", Slot.Right, When.Night, "Blackout");
            panel.Add(Hud.Text("CITY BLACKOUT", "bo-title"));
            panel.Add(stateText = Hud.Text("Only your sign is lit", "bo-sub"));
            var bar = TycoonHud.Box("bo-bar", panel);
            fuelFill = TycoonHud.Box("bo-fill", bar);
            panel.Add(fuelText = Hud.Text("Fuel 65%", "bo-fuel"));
            refuelBtn = Hud.Btn(null, $"Refuel ({Lang.Money(RefuelCost)})", () =>
            {
                if (!Refuel() && Hud.I) Hud.I.Toast("Not enough cash for fuel");
                else Sfx.Play("click");
            }, null, "btn bo-btn");
            panel.Add(refuelBtn);
            RefreshUI();
        }

        void RefreshUI()
        {
            if (panel == null) return;
            panel.style.display = Active && G.Phase == Phase.Night ? DisplayStyle.Flex : DisplayStyle.None;
            if (!Active) return;
            int pct = Mathf.RoundToInt(Fuel * 100f);
            fuelText.text = OutOfFuel ? "Generator empty!" : $"Generator fuel: {pct}%";
            stateText.text = OutOfFuel ? "Hall is dark" : "Street crowd flowing in";
            fuelFill.style.width = Length.Percent(pct);
            fuelFill.EnableInClassList("bo-low", Fuel < .28f);
            if (refuelBtn != null)
            {
                refuelBtn.SetEnabled(!OutOfFuel && G.Cash >= RefuelCost);
                var lbl = refuelBtn.Q<Label>();
                if (lbl != null) lbl.text = $"Refuel ({Lang.Money(RefuelCost)})";
            }
        }

        public override void Dev(DevMenu m)
        {
            m.Button("City blackout tonight", () =>
            {
                if (G.Venue == null) return;
                if (!HasWorkingGenerator)
                {
                    var broken = G.Venue.hall.items.Find(d => d.type == GeneratorPack.KeyName && d.broken);
                    if (broken != null) broken.broken = false;
                    else
                    {
                        var gen = Catalog.Get(GeneratorPack.KeyName).NewData();
                        if (World.I && World.I.data == G.Venue.hall) World.I.Extend(l => l.items.Add(gen));
                        else G.Venue.hall.items.Add(gen);
                    }
                }
                if (G.Phase == Phase.Night) BeginBlackout();
                else { forced = true; Hud.I?.Toast("City blackout queued for tonight."); }
            });
        }
    }
}
