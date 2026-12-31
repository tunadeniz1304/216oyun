using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// 1. mekânda ilk polis devriyesi geldiğinde kamerayı sokağa kaydırıp ışık kapatma/açma bölgelerini gösterir.
    public class PatrolTutorial : GameSystem<PatrolTutorial.Save>
    {
        [Serializable] public class Save { public bool done; }

        public const string HintTitle = "PATROL INCOMING";
        public const string HintText = "Turn lights OFF (L) in the door zone, then back ON once it passes.";
        public const string DoorZoneText = "Door zone — Lights OFF (L)";
        public const string SafeZoneText = "Past the door — Lights ON";

        public override int Order => 36;

        /// Şu an devriye tutorial'ı ekranda mı?
        public static bool On => Game.I?.Find<PatrolTutorial>()?.Active == true;

        /// Aktif tutorial durumu (testler ve UI için).
        public bool Active { get; private set; }

        PatrolTutorialView view;

        public override void Loaded()
        {
            // Eski kayıtlarda devriye çoktan görülmüşse tekrar gösterilmez.
            if (G.Night > PoliceNumbers.FirstPatrol || G.Venue?.tier > 1) Data.done = true;
        }

        public override void NightStart() => Dismiss();
        public override void NightEnd(NightReport report) => Dismiss();

        public override void Tick(float dt)
        {
            if (Active || !ShouldTrigger()) return;
            Begin();
        }

        /// 1. mekânda ilk kez devriye sokağa girdiğinde tetiklenir.
        public bool ShouldTrigger() =>
            !Data.done && G.Venue?.tier == 1 && !G.Skipping && Patrol.Outside
            && G.Find<Events>()?.Card == null && !PauseMenu.On && !VenueIntro.Playing && !Narrator.Busy;

        /// Tutorial'ı başlatır. force: F1 menüsünden yeniden oynatma için.
        public bool Begin(bool force = false)
        {
            if (!force && Data.done) return false;
            if (G.Venue?.tier != 1) return false;
            Data.done = true;
            Active = true;
            if (Sim.Speed > 1 && Hud.I) Hud.I.SetSpeed(1);
            view?.Begin();
            return true;
        }

        /// Tutorial'ı hemen kapatır (testler ve Esc/buton için).
        public void Dismiss()
        {
            if (!Active) return;
            Active = false;
            view?.EndNow();
        }

        internal void ClearActive() => Active = false;

        public override void BuildUI(TycoonHud hud) => view = PatrolTutorialView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            m.Button("Patrol light tutorial", () =>
            {
                if (G.Venue?.tier != 1) { Hud.I.Toast("Only in the first venue"); return; }
                if (G.Phase != Phase.Night) { Hud.I.Toast("Start the night first"); return; }
                if (!Patrol.Outside && Street.I) Street.I.Send(true, PoliceNumbers.PatrolSpeed);
                Begin(force: true);
            });
        }
    }

    /// 1. mekân devriye tutorial'ının kamera kaydırmasını, sokak bölge işaretlerini ve kartını çizer.
    public class PatrolTutorialView : MonoBehaviour
    {
        enum Step { Idle, PanIn, Show, PanOut }

        const float PanTime = .7f, ShowTime = 6.5f;

        PatrolTutorial sys;
        Game game;
        VisualElement root, layer, zones, card, doorTag, safeTag;
        Step step;
        float timer;
        bool holdsCamera;
        (Vector3 target, float size) before, focus;
        Rect doorRect, safeRect;

        public static PatrolTutorialView Attach(TycoonHud hud, PatrolTutorial sys, Game game)
        {
            var v = new GameObject("PatrolTutorialView").AddComponent<PatrolTutorialView>();
            v.sys = sys;
            v.game = game;
            v.Build(hud.GetComponent<UIDocument>().rootVisualElement);
            return v;
        }

        void Build(VisualElement doc)
        {
            root = doc;
            layer = TycoonHud.Box("root pt-layer", doc);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/PatrolTutorial"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            layer.pickingMode = PickingMode.Ignore;

            zones = TycoonHud.Box("pt-zones", layer);
            zones.pickingMode = PickingMode.Ignore;
            zones.generateVisualContent += DrawZones;

            doorTag = MakeTag("pt-tag pt-tag-door", PatrolTutorial.DoorZoneText);
            safeTag = MakeTag("pt-tag pt-tag-safe", PatrolTutorial.SafeZoneText);

            card = TycoonHud.Box("panel pt-card", layer, true);
            var body = TycoonHud.Box("pt-body", card);
            body.Add(Hud.Text(PatrolTutorial.HintTitle, "pt-title"));
            body.Add(Hud.Text(PatrolTutorial.HintText, "pt-text"));
            var ok = Hud.Btn(null, "Got it", () => StartPanOut(), null, "btn pt-ok");
            card.Add(ok);

            HideAll();
        }

        VisualElement MakeTag(string cls, string text)
        {
            var t = TycoonHud.Box(cls, layer);
            t.pickingMode = PickingMode.Ignore;
            t.Add(Hud.Text(text, "pt-tag-text"));
            return t;
        }

        void HideAll()
        {
            if (layer != null) layer.style.display = DisplayStyle.None;
        }

        public void Begin()
        {
            if (step != Step.Idle) return;
            step = Step.PanIn;
            timer = 0;
            if (IsoCamera.I)
            {
                before = (IsoCamera.I.target, IsoCamera.I.size);
                float z = Street.I ? Mathf.Clamp(Street.I.Z, -1f, 5.5f) : 2.5f;
                focus = (new Vector3(Street.RoadX + 1.2f, 0, z), Mathf.Min(7.8f, before.size));
                holdsCamera = true;
            }
            if (layer != null)
            {
                layer.style.display = DisplayStyle.Flex;
                layer.BringToFront();
            }
        }

        public void EndNow()
        {
            RestoreCamera();
            step = Step.Idle;
            timer = 0;
            HideAll();
            sys?.ClearActive();
        }

        void StartPanOut()
        {
            if (step is Step.Idle or Step.PanOut) return;
            step = Step.PanOut;
            timer = 0;
        }

        void RestoreCamera()
        {
            if (holdsCamera && IsoCamera.I)
            {
                IsoCamera.I.target = before.target;
                IsoCamera.I.size = before.size;
            }
            holdsCamera = false;
        }

        void OnDestroy()
        {
            RestoreCamera();
            if (layer != null) layer.RemoveFromHierarchy();
        }

        void LateUpdate()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (step == Step.Idle) return;

            bool hidden = PhotoMode.On || Hud.I.HelpOpen || PauseMenu.On;
            if (layer != null) layer.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (hidden) return;

            if (Keyboard.current is { } kb && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                StartPanOut();

            float dt = Time.unscaledDeltaTime;
            timer += dt;

            if (holdsCamera && IsoCamera.I && IsoCamera.I.Dragging) holdsCamera = false;

            if (step == Step.PanIn)
            {
                float k = Mathf.SmoothStep(0, 1, timer / PanTime);
                MoveCam(k);
                if (timer >= PanTime) { step = Step.Show; timer = 0; }
            }
            else if (step == Step.Show)
            {
                MoveCam(1);
                if (timer >= ShowTime) StartPanOut();
            }
            else if (step == Step.PanOut)
            {
                float k = Mathf.SmoothStep(1, 0, timer / PanTime);
                MoveCam(k);
                if (timer >= PanTime)
                {
                    EndNow();
                    return;
                }
            }

            UpdateZoneRects();
        }

        void MoveCam(float k)
        {
            if (!holdsCamera || !IsoCamera.I) return;
            IsoCamera.I.target = Vector3.Lerp(before.target, focus.target, k);
            IsoCamera.I.size = Mathf.Lerp(before.size, focus.size, k);
        }

        void UpdateZoneRects()
        {
            var cam = IsoCamera.I ? IsoCamera.I.cam : Camera.main;
            if (!cam || layer == null || layer.panel == null) return;

            float rx = Street.RoadX;
            doorRect = WorldBox(cam, new Vector3(rx, 0, 0), 3.0f, Street.Zone * 2f);
            safeRect = WorldBox(cam, new Vector3(rx, 0, -Street.Zone - 2.1f), 3.0f, 3.8f);

            PlaceTag(doorTag, new Vector2(doorRect.center.x, doorRect.yMin - 38));
            PlaceTag(safeTag, new Vector2(safeRect.center.x, safeRect.yMax + 8));
            zones?.MarkDirtyRepaint();
        }

        Rect WorldBox(Camera cam, Vector3 center, float width, float length)
        {
            float hx = width * .5f, hz = length * .5f;
            Vector2 lo = new(float.MaxValue, float.MaxValue), hi = new(float.MinValue, float.MinValue);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    var sp = cam.WorldToScreenPoint(center + new Vector3(ix * hx, .05f, iz * hz));
                    var pt = RuntimePanelUtils.ScreenToPanel(layer.panel, new Vector2(sp.x, Screen.height - sp.y));
                    lo = Vector2.Min(lo, pt);
                    hi = Vector2.Max(hi, pt);
                }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        static void PlaceTag(VisualElement tag, Vector2 topLeftCenter)
        {
            if (tag == null) return;
            float w = tag.resolvedStyle.width > 10 ? tag.resolvedStyle.width : 240;
            tag.style.left = topLeftCenter.x - w * .5f;
            tag.style.top = topLeftCenter.y;
        }

        void DrawZones(MeshGenerationContext ctx)
        {
            if (step == Step.Idle || doorRect.width < 4) return;
            var p = ctx.painter2D;
            DrawBox(p, doorRect, new Color(.94f, .54f, .27f, .95f), new Color(.94f, .54f, .27f, .16f));
            DrawBox(p, safeRect, new Color(.37f, .77f, .53f, .95f), new Color(.37f, .77f, .53f, .16f));
        }

        static void DrawBox(Painter2D p, Rect r, Color line, Color fill)
        {
            p.fillColor = fill;
            p.strokeColor = line;
            p.lineWidth = 3.5f;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMax));
            p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
