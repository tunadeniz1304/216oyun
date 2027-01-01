using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Şehir Karanlıkta Kalır, Tek Işık Sende (#1264, #1276): sayılar.
    public static class BlackoutTuning
    {
        public const int MinNight = 4, Cooldown = 12;
        public const float Chance = .06f;
        public const float DemandMultiplier = 1.55f;
        /// Jeneratörün başlangıç mazotu (gecenin bir kısmına yeter, tam gece için yakıt gerekir) ve tam depo süresi (saniye).
        public const float StartFuel = .35f, TankSeconds = 90f, RefuelAmount = .50f;
        /// İlk tıktan sonra düğmenin onay beklediği gerçek saniye süresi.
        public const float SureSeconds = 5f;
        public static readonly int[] RefuelCost = { 150, 350, 700 };
        public const int SurvivedRep = 1, OutOfFuelRepPenalty = 2, OutOfFuelTrustPenalty = 2, OutOfFuelMoodPenalty = 10;
    }

    /// Şehir elektrik kesintisi (#1264): yalnız çalışan bir jeneratör varken tetiklenebilir.
    /// Cadde ve çevre kararır, yalnız oyuncunun tabelası ve salonu yanar; karanlık sokaktan kalabalık salona akar,
    /// jeneratör mazotu tükenmeden yakıt eklenmezse salon da kararır ve ceza kesilir.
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
        public bool IsTankFull => Fuel >= .999f;

        bool forced;
        float sureUntil = -1f;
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
            sureUntil = -1f;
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
            sureUntil = -1f;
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
                    sureUntil = -1f;
                    if (G.Find<NightShift>()?.Sim is { } sim)
                    {
                        foreach (var g in sim.Inside)
                            g.mood = Mathf.Max(0, g.mood - BlackoutTuning.OutOfFuelMoodPenalty);
                    }
                    if (!G.Skipping && Hud.I) Hud.I.Toast("The generator ran dry! The hall goes dark.");
                }
            }
            RefreshUI();
        }

        public string WhyNotRefuel()
        {
            if (!Active || OutOfFuel) return "Generator offline";
            if (IsTankFull) return "Tank full";
            if (G.Cash < RefuelCost) return "Not enough cash";
            return null;
        }

        /// İki adımlı onay: ilk tık onay ister, ikinci tık yakıtı ekler ve onayı sıfırlar (çift tıkla iki kez kesmez).
        public bool IsSure(float now) => now < sureUntil && WhyNotRefuel() == null;

        public bool PressRefuel(float now)
        {
            if (WhyNotRefuel() != null)
            {
                sureUntil = -1f;
                RefreshUI();
                return false;
            }
            if (!IsSure(now))
            {
                sureUntil = now + BlackoutTuning.SureSeconds;
                RefreshUI();
                return false;
            }
            sureUntil = -1f;
            return Refuel();
        }

        public bool Refuel()
        {
            if (WhyNotRefuel() != null) return false;
            int cost = RefuelCost;
            G.Add(Stat.Cash, -cost, FuelWhy);
            Fuel = Mathf.Min(1f, Fuel + BlackoutTuning.RefuelAmount);
            RefillsTonight++;
            sureUntil = -1f;
            RefreshUI();
            return true;
        }

        public override void NightEnd(NightReport report)
        {
            if (Active)
            {
                if (!OutOfFuel)
                {
                    G.Add(Stat.Reputation, BlackoutTuning.SurvivedRep, Why);
                }
                else
                {
                    G.Add(Stat.Reputation, -BlackoutTuning.OutOfFuelRepPenalty, Why);
                    G.Add(Stat.Trust, -BlackoutTuning.OutOfFuelTrustPenalty, Why);
                    report?.notes.Add("The generator ran dry during the blackout.");
                }
            }
            Active = OutOfFuel = forced = false;
            sureUntil = -1f;
            RefreshUI();
        }

        public override void MovedIn()
        {
            Active = OutOfFuel = forced = false;
            sureUntil = -1f;
            RefreshUI();
        }

        public override void BuildUI(TycoonHud hud)
        {
            panel = hud.Panel("Blackout", Slot.Right, When.Night, "Blackout");
            panel.Add(Hud.Text("CITY BLACKOUT", "bo-title"));
            panel.Add(stateText = Hud.Text("Only your sign is lit", "bo-sub"));
            var bar = TycoonHud.Box("bo-bar", panel);
            fuelFill = TycoonHud.Box("bo-fill", bar);
            panel.Add(fuelText = Hud.Text("Fuel 35%", "bo-fuel"));
            refuelBtn = Hud.Btn(null, $"Refuel ({Lang.Money(RefuelCost)})", () =>
            {
                string why = WhyNotRefuel();
                if (why != null)
                {
                    if (Hud.I) Hud.I.Toast(why);
                    return;
                }
                if (PressRefuel(Time.unscaledTime)) Sfx.Play("click");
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
            stateText.text = OutOfFuel ? "Hall is dark (-Rep / -Trust)" : "Keep fuel above 0%";
            fuelFill.style.width = Length.Percent(pct);
            fuelFill.EnableInClassList("bo-low", Fuel < .28f);
            if (refuelBtn != null)
            {
                bool can = WhyNotRefuel() == null;
                bool sure = can && IsSure(Time.unscaledTime);
                refuelBtn.SetEnabled(can);
                refuelBtn.EnableInClassList("bo-sure", sure);
                var lbl = refuelBtn.Q<Label>();
                if (lbl != null)
                {
                    lbl.text = OutOfFuel ? "Empty"
                        : IsTankFull ? "Tank full"
                        : sure ? $"Sure? {Lang.Money(RefuelCost)}"
                        : $"Refuel ({Lang.Money(RefuelCost)})";
                }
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
            m.Button("Blackout: low fuel (10%)", () =>
            {
                if (!Active) { Hud.I?.Toast("Start a blackout first."); return; }
                Fuel = .10f;
                OutOfFuel = false;
                sureUntil = -1f;
                RefreshUI();
            });
        }
    }
}
