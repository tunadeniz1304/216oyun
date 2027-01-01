using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Balina'nın Uğurlu Sayısı (#1264): kısa ve gerilimli rulet bırakma anı.
    /// Saat durur (Sim.Scene), oyuncu topu bırakır ya da kısa bir an sonra top düşer; sonuç gerçek hasılata yansır.
    [DefaultExecutionOrder(60)]
    public class WhaleLuckyMoment : MonoBehaviour
    {
        public static Func<WhaleLuckyNumber, bool> Stage;

        static WhaleLuckyMoment I;
        public static bool On => I && I.sys != null;

        const float AutoDropSeconds = 2.2f, SpinSeconds = 2.8f, ResultHoldSeconds = 1.4f;

        enum Phase { Ready, Spinning, Result }

        WhaleLuckyNumber sys;
        VisualElement layer, card, wheelBar, marker;
        Label status, sub, outcome, dropLabel;
        VisualElement dropBtn;
        Phase phase;
        float timer, wheelPos;
        bool houseWins;

        public static bool Play(TycoonHud hud, WhaleLuckyNumber sys)
        {
            if (!hud || sys == null) return false;
            if (I) I.Finish();
            I = new GameObject("WhaleLuckyMoment").AddComponent<WhaleLuckyMoment>();
            I.Begin(hud, sys);
            return true;
        }

        void Begin(TycoonHud hud, WhaleLuckyNumber target)
        {
            sys = target;
            Sim.Scene = true;
            phase = Phase.Ready;
            timer = 0;
            wheelPos = 0;

            layer = TycoonHud.Box("root wl-stage", hud.GetComponent<UIDocument>().rootVisualElement, true);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Core"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/WhaleLucky"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            layer.BringToFront();

            int winPct = Mathf.RoundToInt(WhaleLuckyTuning.HouseWinChance * 100f);
            card = TycoonHud.Box("wl-card", layer);
            card.Add(Hud.Text("HIGH-STAKES ROULETTE", "wl-kicker"));
            card.Add(Hud.Text($"Lucky Number: {sys.NumberLabel}", "wl-title"));
            card.Add(Hud.Text($"House {winPct}% (+{Lang.Money(sys.WinAmount)})  •  Whale {100 - winPct}% (-{Lang.Money(sys.LossAmount)})", "wl-stakes"));

            var track = TycoonHud.Box("wl-track", card);
            wheelBar = TycoonHud.Box("wl-wheel", track);
            var targetZone = TycoonHud.Box("wl-target", wheelBar);
            targetZone.Add(Hud.Text(sys.LuckyNumber.ToString(), "wl-target-num"));
            marker = TycoonHud.Box("wl-ball", wheelBar);

            status = Hud.Text("Ball in hand. Drop when ready.", "wl-status");
            sub = Hud.Text("Auto-drop in 2.2s", "wl-sub");
            outcome = Hud.Text("", "wl-outcome");
            outcome.style.display = DisplayStyle.None;
            card.Add(status);
            card.Add(sub);
            card.Add(outcome);

            dropBtn = Hud.Btn(null, "Drop the ball", Drop, null, "btn wl-btn");
            dropLabel = dropBtn.Q<Label>();
            card.Add(dropBtn);
        }

        void Drop()
        {
            if (phase == Phase.Result) { Finish(); return; }
            if (phase != Phase.Ready) return;
            phase = Phase.Spinning;
            timer = 0;
            Sfx.Play("click");
            status.text = "Wheel spinning…";
            sub.text = $"Watching {sys.NumberLabel}";
            dropBtn.SetEnabled(false);
            if (dropLabel != null) dropLabel.text = "Spinning…";
        }

        int lastTenths = -1;

        void Update()
        {
            if (sys == null) return;
            Sim.Scene = true;
            // Duraklatma menüsü açıksa sahne sayacı ve topun otomatik düşüşü bekler.
            if (PauseMenu.On) return;
            float dt = Time.unscaledDeltaTime;
            timer += dt;

            if (Keyboard.current is { } kb)
            {
                if (phase == Phase.Result && kb.escapeKey.wasPressedThisFrame) { Finish(); return; }
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Drop();
            }

            if (phase == Phase.Ready)
            {
                float left = Mathf.Max(0, AutoDropSeconds - timer);
                int tenths = Mathf.RoundToInt(left * 10f);
                if (tenths != lastTenths)
                {
                    lastTenths = tenths;
                    sub.text = $"Auto-drop in {tenths / 10f:0.0}s";
                }
                wheelPos = Mathf.Repeat(wheelPos + dt * .45f, 1f);
                PlaceBall(wheelPos);
                if (timer >= AutoDropSeconds) Drop();
            }
            else if (phase == Phase.Spinning)
            {
                float k = Mathf.Clamp01(timer / SpinSeconds);
                float speed = Mathf.Lerp(2.4f, .08f, k * k);
                wheelPos = Mathf.Repeat(wheelPos + dt * speed, 1f);
                if (k > .82f)
                {
                    // Son anda hedefe ya da yan göze yaklaşır
                    float targetPos = houseWins ? .18f : .5f;
                    wheelPos = Mathf.Lerp(wheelPos, targetPos, (k - .82f) / .18f);
                }
                PlaceBall(wheelPos);
                if (timer >= SpinSeconds) Land();
            }
            else if (phase == Phase.Result && timer >= ResultHoldSeconds)
            {
                Finish();
            }
        }

        void PlaceBall(float norm)
        {
            if (marker == null) return;
            marker.style.left = Length.Percent(Mathf.Clamp(norm * 88f + 4f, 4f, 92f));
        }

        void Land()
        {
            houseWins = sys.ResolveSpin();
            phase = Phase.Result;
            timer = 0;
            PlaceBall(houseWins ? .18f : .5f);
            status.text = houseWins ? "The ball misses the whale's number!" : $"The ball drops into {sys.NumberLabel}!";
            sub.text = "Added to tonight's register.";
            outcome.text = houseWins
                ? $"HOUSE WINS +{Lang.Money(sys.WinAmount)}"
                : $"WHALE HITS -{Lang.Money(sys.LossAmount)}";
            outcome.RemoveFromClassList("wl-good");
            outcome.RemoveFromClassList("wl-alarm");
            outcome.AddToClassList(houseWins ? "wl-good" : "wl-alarm");
            outcome.style.display = DisplayStyle.Flex;
            dropBtn.SetEnabled(true);
            if (dropLabel != null) dropLabel.text = "Continue";
            Sfx.Play(houseWins ? "win" : "click");
        }

        void Finish()
        {
            if (sys == null) return;
            if (!sys.Resolved) sys.ResolveSpin();
            sys = null;
            Sim.Scene = false;
            layer?.RemoveFromHierarchy();
            if (I == this) I = null;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Sim.Scene = false;
        }
    }
}
