using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yaklaşan tehdidin türü: polis baskını ya da hileci (#1293).
    public enum ThreatKind { None, Police, Cheater }

    /// Polis baskını veya hileci yaklaşırken ekrana kocaman uyarı basmadan önce üç dolaylı atmosfer ipucu verir (#1293):
    /// kapıdaki neon tabela hafifçe titrer, barmen bardak silmeyi bırakıp kapıya/şüpheliye bakar ve ortam uğultusu kısa süreliğine ağırlaşır.
    public class ApproachCue : GameSystem
    {
        /// İpucu süreleri ve arka arkaya tekrarı önleyen bekleme (saniye).
        public const float FlickerSeconds = 2.4f, LookSeconds = 2.8f, HumSeconds = 3.2f, CooldownSeconds = 12f;

        /// NightFloor (10) ve HiddenGuests'ten (15) sonra: bedeni ve kapıcı kararı hazır olur.
        public override int Order => 20;

        /// Şu an süren ipucunun türü.
        public ThreatKind Active { get; private set; }
        /// İpucunun kalan süresi (saniye).
        public float Remaining => Mathf.Max(0, left);
        /// Bu gece kaç kez ipucu verildi (testler için).
        public int CuesTonight { get; private set; }

        bool policeWasApproaching;
        float left, lastCueAt = -999f;

        /// Yeni bir ipucu verilebilir mi?
        public static bool CanTrigger(float clock, float lastAt, float cooldown = CooldownSeconds) =>
            clock - lastAt >= cooldown;

        /// Yalnız yaklaşma yeni başladığında ve bekleme süresi dolduysa tetiklenir.
        public static bool ShouldTrigger(bool active, bool wasActive, float clock, float lastAt, float cooldown = CooldownSeconds) =>
            active && !wasActive && CanTrigger(clock, lastAt, cooldown);

        public override void NightStart()
        {
            Clear();
            if (G.Find<NightShift>()?.Sim is { } sim) sim.Arrived += OnArrived;
        }

        public override void NightEnd(NightReport report) => Clear();
        public override void MovedIn() => Clear();

        void Clear()
        {
            Active = ThreatKind.None;
            policeWasApproaching = false;
            left = 0;
            lastCueAt = -999f;
            CuesTonight = 0;
        }

        void OnArrived(Guest g)
        {
            if (G.Skipping || g == null || g.kind != GuestType.Cheat || g.why != Leave.None) return;
            if (!CanTrigger(G.Clock, lastCueAt, CooldownSeconds)) return;
            Trigger(ThreatKind.Cheater, SuspectTarget(g));
        }

        public override void Tick(float dt)
        {
            if (left > 0)
            {
                left = Mathf.Max(0, left - dt);
                if (left <= 0) Active = ThreatKind.None;
            }
            if (G.Skipping) return;
            bool policeNow = G.Find<Police>()?.Approaching == true;
            if (ShouldTrigger(policeNow, policeWasApproaching, G.Clock, lastCueAt, CooldownSeconds))
                Trigger(ThreatKind.Police, DoorTarget());
            policeWasApproaching = policeNow;
        }

        /// Üç dolaylı ipucunu (neon titremesi, barmen bakışı, ağır uğultu) başlatır.
        public void Trigger(ThreatKind kind, Vector3? target = null)
        {
            if (kind == ThreatKind.None) return;
            Active = kind;
            left = HumSeconds;
            lastCueAt = G != null ? G.Clock : 0;
            CuesTonight++;
            if (G != null && G.Skipping) return;

            ClubGlow.SubtleFlicker(FlickerSeconds);
            LookFromBar(target ?? DoorTarget());
            var hum = UnityEngine.Object.FindFirstObjectByType<HallHum>();
            if (hum) hum.CueHeavy(HumSeconds);
        }

        static void LookFromBar(Vector3 target)
        {
            var barman = StaffFloor.Barman();
            if (!barman || !barman.body || barman.body.Mixing) return;
            barman.body.barPause = LookSeconds;
            Glance.At(barman, target, 0, LookSeconds, casual: true);
        }

        static Vector3 DoorTarget() => Crowd.I ? new Vector3(Crowd.I.DoorInside.x, 1.3f, Crowd.I.DoorInside.y) : Vector3.zero;

        Vector3 SuspectTarget(Guest g)
        {
            var body = G.Find<NightFloor>()?.BodyOf(g);
            return body ? body.transform.position + Vector3.up * 1.3f : DoorTarget();
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Approach cue", () => Active == ThreatKind.None ? "Idle" : $"{Active} ({Remaining:0.0}s)");
            m.Button("Cue: Police approach", () =>
            {
                if (G.Phase != Phase.Night) { Hud.I?.Toast("Open the doors first"); return; }
                Trigger(ThreatKind.Police);
                m.Toggle();
            });
            m.Button("Cue: Cheater approach", () =>
            {
                if (G.Phase != Phase.Night) { Hud.I?.Toast("Open the doors first"); return; }
                Trigger(ThreatKind.Cheater);
                m.Toggle();
            });
        }
    }
}
