using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Gizli giriş: baskında gizli çıkış tutunca (5.4) içerideki müşterilerin hepsi tünelden kaçar. Hesaptan hemen çıkarlar;
    /// salon ekrandaysa kart kapanınca birkaç saniyelik görüntüsü oynar. Kapıya gelenler görüntü bitene kadar bekler (NightShift).
    public class SecretExit : GameSystem
    {
        const float Longest = 10, Least = 5.2f, PoliceAt = 3;  // görüntü en çok ve en az bu kadar saniye; polis ne zaman girer
        const float GlideAt = .7f, Glide = 1.4f, Close = 5.6f; // kamera ne zaman, kaç saniyede yaklaşır, ne kadar yakın durur
        const float Hurry = 2.7f;

        /// Polis'ten (30) sonra: baskın atlatıldığı karede başlamaz, kart kapanınca başlar.
        public override int Order => 31;

        /// Görüntü sürüyor.
        public bool Running { get; private set; }
        /// Son baskında kaçan müşteri. Salon ekrandaysa tünele koşan insanların sayısı.
        public int Escaped { get; private set; }

        bool started;
        float clock;
        (Vector3 target, float size) before, near;
        bool holdsCamera;
        VisualElement sign;
        GameObject siren;

        static Crowd C => Crowd.I;
        static HatchView Hatch => HatchView.I;

        // ---------- kaçış ----------
        /// İçerideki herkes gider. Salon ya da gizli giriş odası yoksa yalnız hesaptan çıkarlar ve kapıdan giderler.
        public void Flee()
        {
            if (G.Find<NightShift>()?.Sim is not { } sim) return;
            var inside = sim.Inside.ToArray();
            foreach (var g in inside) sim.SendAway(g);
            Escaped = inside.Length;
            if (!Hatch || !C) return;
            // hesabı bitmiş, çıkmadan önce bara ya da tuvalete uğrayan da koşar; daha kapıdan girmemiş olan sokağa döner
            foreach (var a in C.all)
                if (a.role == Role.Guest && a.worker == null && a.StateName is not ("Enter" or "Exit") && a.body.act != Act.Fight) Hatch.Call(a, Hurry);
            if (Hatch.Left == 0) return;
            Escaped = Hatch.Left;
            Running = true;
            started = false;
        }

        public override void Tick(float dt)
        {
            if (!Running) return;
            if (!started) Begin();
            clock += dt;
            if (holdsCamera) MoveCamera(Mathf.SmoothStep(0, 1, (clock - GlideAt) / Glide));
            if (clock - dt < PoliceAt && clock >= PoliceAt) Police();
            if (clock >= Longest || clock >= Least && (!Hatch || Hatch.Left == 0)) End();
        }

        // ---------- görüntü ----------
        void Begin()
        {
            started = true;
            clock = 0;
            if (Hud.I) Hud.I.SetSpeed(1);
            Sfx.Play("siren");
            siren = SirenLights.Make();
            if (IsoCamera.I && Hatch)
            {
                before = (IsoCamera.I.target, IsoCamera.I.size);
                var at = Hatch.At;
                near = (new Vector3(at.x - 1.6f, 0, at.y + 1.9f), Mathf.Min(Close, before.size));
                holdsCamera = true;
            }
            if (!TycoonHud.I) return;
            var doc = TycoonHud.I.GetComponent<UIDocument>().rootVisualElement;
            sign = TycoonHud.Box("root ex-stage", doc);
            sign.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            sign.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/SecretExit"));
            sign.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            TycoonHud.Box("ex-bar top", sign);
            TycoonHud.Box("ex-bar bottom", sign).Add(Hud.Text(Escaped == 1 ? "One guest slips out through the tunnel" : $"{Escaped} guests slip out through the tunnel", "ex-line"));
            var shown = sign;
            sign.schedule.Execute(() => shown.AddToClassList("show")).StartingIn(30);
        }

        /// k: 0 oyuncunun bıraktığı görüntü, 1 deliğin yakını. Oyuncu kamerayı kendisi tutarsa ona bırakılır.
        void MoveCamera(float k)
        {
            if (!IsoCamera.I || IsoCamera.I.Dragging) { holdsCamera = false; return; }
            IsoCamera.I.target = Vector3.Lerp(before.target, near.target, k);
            IsoCamera.I.size = Mathf.Lerp(before.size, near.size, k);
        }

        /// Komiser ve bir memur girer, boş sandalyelere bakar ve gider.
        void Police()
        {
            if (!C || !World.I) return;
            for (int i = 0; i < 2; i++)
            {
                var a = C.Send(Role.Visitor, i == 0 ? Look.Of(Who.Haydar) : Look.For(Role.Guard));
                a.hurry = 1.5f;
                var spot = C.DoorInside + new Vector2(2.6f + i * 1.1f, i == 0 ? .5f : -.9f);
                bool looked = false;
                a.brain = x =>
                {
                    if (looked || !x.GoNear(spot, Act.Look, 4)) { x.SendOut(); return; }
                    looked = true;
                };
            }
            Sfx.Play("whistle");
        }

        void End()
        {
            if (!Running) return;
            Running = started = false;
            if (holdsCamera) MoveCamera(0);
            holdsCamera = false;
            if (siren) Object.Destroy(siren);
            siren = null;
            if (sign == null) return;
            var gone = sign;
            sign = null;
            gone.RemoveFromClassList("show");
            gone.schedule.Execute(() => gone.RemoveFromHierarchy()).StartingIn(500);
        }

        // ---------- akış ----------
        public override void NightStart()
        {
            End();
            Escaped = 0;
        }
        public override void NightEnd(NightReport report) => End();
        public override void MovedIn() => End();
        /// Kapanışta sistemlerin zamanı durur: görüntü yarıda kaldıysa kamera ve yazı orada bırakılmaz.
        public override void BuildUI(TycoonHud hud) => G.PhaseChanged += () => { if (G.Phase != Phase.Night) End(); };

        public override void Dev(DevMenu m)
        {
            if (!Rooms.Has(RoomKind.SecretEntrance)) return;
            m.Button("Everybody out through the tunnel", () => { if (G.Phase != Phase.Night) { Hud.I.Toast("Open the doors first"); return; } m.Toggle(); Flee(); });
        }
    }

    /// Kapının önünde yanıp sönen kırmızı ve mavi ışık.
    class SirenLights : MonoBehaviour
    {
        Light red, blue;

        public static GameObject Make()
        {
            if (!World.I) return null;
            var g = new GameObject("Siren");
            g.transform.SetParent(World.I.transform, false);
            g.transform.localPosition = new Vector3(-World.I.data.room.w / 2 - .7f, 1.9f, 0);
            var s = g.AddComponent<SirenLights>();
            s.red = Lamp(g.transform, new Color(1, .2f, .18f), -.8f);
            s.blue = Lamp(g.transform, new Color(.25f, .5f, 1), .8f);
            return g;
        }
        static Light Lamp(Transform parent, Color c, float z)
        {
            var g = new GameObject("Lamp");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0, 0, z);
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = 9;
            l.shadows = LightShadows.None;
            return l;
        }

        void Update()
        {
            if (Settings.FewerFlashes) { red.intensity = blue.intensity = 6; return; } // çakmaz, sabit yanar
            bool first = Mathf.Repeat(Time.unscaledTime * 4, 2) < 1;
            red.intensity = first ? 14 : 0;
            blue.intensity = first ? 0 : 14;
        }
    }
}
