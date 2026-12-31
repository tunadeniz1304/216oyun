using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// 2. mekâna özel paravan çamaşırcı işletmesi (#1266):
    /// Gece sonunda kasa elverirse sabit bir bedel karşılığında ısıyı düşürür.
    /// 1. mekân için fazla şaşalı, 3. mekân zaten legal olduğu için yalnız 2. mekânda çalışır.
    public class Launderer : GameSystem<Launderer.Save>
    {
        public const int VenueTier = 2;
        public const int NightlyFee = 250;
        public const int HeatDrop = 2;

        [Serializable]
        public class Save
        {
            public bool active = true;
            public int totalNights;
            public int totalWashed;
        }

        VisualElement panel, toggleBtn;
        Label statusText;

        /// Debt (Order 38) ve Costs (Order 40)'tan sonra çalışır: önce taksit ve giderler ödenir, kalan parayla çamaşırcı işler.
        public override int Order => 41;

        /// Yalnız 2. mekânda (gece kulübü) kullanılabilir.
        public bool Available => G?.Venue?.tier == VenueTier;

        public override void NewGame() => RefreshUI();
        public override void Loaded() => RefreshUI();
        public override void MovedIn() => RefreshUI();
        public override void DayStart() => RefreshUI();

        public override void NightEnd(NightReport report)
        {
            if (!Available || !Data.active) return;
            WashOnce();
            RefreshUI();
        }

        /// Isı > 0 ve kasa yeterliyse bir kerelik para aklayıp ısıyı düşürür.
        public bool WashOnce()
        {
            if (!Available) return false;
            float heat = G.Get(Stat.Heat);
            if (heat <= 0 || G.Cash < NightlyFee) return false;
            int drop = Mathf.Min(HeatDrop, Mathf.CeilToInt(heat));
            G.Add(Stat.Cash, -NightlyFee, "Laundromat");
            G.Add(Stat.Heat, -drop, "Laundromat");
            Data.totalNights++;
            Data.totalWashed += NightlyFee;
            return true;
        }

        void Toggle()
        {
            Data.active = !Data.active;
            RefreshUI();
        }

        void RefreshUI()
        {
            if (panel == null) return;
            panel.style.display = Available && G?.Phase == Phase.Day ? DisplayStyle.Flex : DisplayStyle.None;
            if (!Available) return;
            if (statusText != null)
                statusText.text = Data.active
                    ? $"Active · -{Lang.Money(NightlyFee)} / -{HeatDrop} Heat"
                    : "Paused · No nightly wash";
            if (toggleBtn?.Q<Label>() is { } lbl)
                lbl.text = Data.active ? "Pause front" : "Open front";
        }

        public override void BuildUI(TycoonHud hud)
        {
            panel = hud.Panel("Laundromat", Slot.Right, When.Day, "Laundromat", () => Available);
            panel.Add(Hud.Text("LAUNDROMAT", "stat-name"));
            panel.Add(statusText = Hud.Text("", "laundry-status"));
            toggleBtn = Hud.Btn(Ico.Heat, "Pause front", Toggle, "Front laundry cools Heat at night end.", "laundry-btn");
            panel.Add(toggleBtn);
            RefreshUI();
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Laundromat (Venue 2)", () => !Available ? "Locked (Venue 2)" : Data.active ? "Active" : "Paused",
                ("Toggle", Toggle));
            m.Button($"Wash cash now (-{HeatDrop} Heat, -{Lang.Money(NightlyFee)})", () =>
            {
                if (!Available) return;
                if (G.Get(Stat.Heat) <= 0) G.Set(Stat.Heat, 10, "Dev menu");
                WashOnce();
                RefreshUI();
            });
        }
    }
}
