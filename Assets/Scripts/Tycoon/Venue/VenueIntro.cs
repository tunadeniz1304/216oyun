using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Mekân alınınca oynayan birkaç saniyelik sahne: harap oda, işçiler ve toz, sonra tertemiz salon ve unvan.
    /// Her mekânda kendiliğinden oynar: salonu World'den, yazıları VenueDef'ten alır. Tıklayınca geçilir.
    /// Kayda girmez: sahnenin ortasında kapatılan oyun, mekânı alınmış hâlde açılır.
    public class VenueIntro : GameSystem
    {
        VenueDef bought;
        IntroStage stage;

        /// Sahne oynuyor mu? Bu sırada salona dokunulmaz, yönlendirme beklenir.
        public static bool Playing => IntroStage.I && IntroStage.I.Venue != null;

        public override void MovedIn() => bought = VenueDefs.Of(G.Venue.tier);

        public override void BuildUI(TycoonHud hud)
        {
            stage = IntroStage.Attach(hud, G);
            G.PhaseChanged += PhaseChanged; // GameRunner'dan sonra bağlanır: salon kurulmuş olur
        }

        void PhaseChanged()
        {
            if (!stage) return;
            if (G.Phase != Phase.Day) { stage.End(); return; }
            if (bought == null) return;
            var v = bought;
            bought = null;
            stage.Play(v);
        }

        public override void Dev(DevMenu m) =>
            m.Button("Play the opening scene", () => { if (G.Phase != Phase.Day || !stage) { Hud.I.Toast("Only by day"); return; } m.Toggle(); stage.Play(VenueDefs.Of(G.Venue.tier)); });
    }

    /// Sahnenin kendisi. Zamanın her anı t'den hesaplanır; bitince ya da yarıda kalınca her şeyi eski yerine koyar.
    [DefaultExecutionOrder(67)]
    public class IntroStage : MonoBehaviour
    {
        public static IntroStage I;

        /// Saniyeler: işçiler girer, oda biter, sahne kapanır.
        public const float WorkAt = 1.9f, DoneAt = 5f, EndAt = 7.8f;
        const float FadeOut = .4f;
        /// Oda değişirken perde en çok bu kadar kapanır: eşyayı bulutlar saklar, dışarısı arkadan seçilir (#730).
        const float VeilMost = .5f, DustAround = .3f;
        /// Bir ekip dört işçidir. LongHall'dan (metre) uzun salona ikincisi de gelir, yoksa kumarhane boş görünürdü.
        const int MostMen = 8;
        const float LongHall = 20;

        /// Oynayan sahnenin mekânı, yoksa null.
        public VenueDef Venue { get; private set; }
        public float Clock { get; private set; }

        class Cloud { public VisualElement e; public Vector2 at, drift; public float size, phase, strength; }
        class Man { public PersonBody body; public Vector3 from, to, tool; public float yaw; public Act act; }

        Game game;
        VisualElement root, layer, dirt, dust, veil, top, bottom;
        SceneKeys keys;
        bool stopped;
        Label small, big;
        readonly List<Cloud> clouds = new(), puffs = new();
        readonly List<Man> men = new();
        GameObject mess, tools;
        bool clean, worked;
        float fixTimer, sweepTimer;
        int fixStep;

        static World W => World.I;

        // ---------- kurulum ----------
        public static IntroStage Attach(TycoonHud hud, Game game)
        {
            var s = new GameObject("IntroStage").AddComponent<IntroStage>();
            s.game = game;
            s.Build(hud.GetComponent<UIDocument>().rootVisualElement);
            return I = s;
        }

        void Build(VisualElement doc)
        {
            root = doc;
            layer = TycoonHud.Box("root in-stage", doc, true);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/VenueIntro"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            dirt = TycoonHud.Box("in-fill in-dirt", layer);
            dust = TycoonHud.Box("in-fill", layer);
            veil = TycoonHud.Box("in-fill in-veil", layer);
            top = TycoonHud.Box("in-bar top", layer);
            bottom = TycoonHud.Box("in-bar bottom", layer);
            bottom.Add(small = Hud.Text("", "in-small"));
            bottom.Add(big = Hud.Text("", "in-big"));
            keys = new SceneKeys(layer, Stop, Skip);

            var dice = new System.Random(5);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            // büyük bulutlar bütün ekranı kaplayacak kadar dağılır
            for (int i = 0; i < 28; i++)
                clouds.Add(new Cloud { e = Puff(), at = new Vector2((i % 7 + R(.1f, .9f)) / 7, (i / 7 + R(.1f, .9f)) / 4), drift = new Vector2(R(-.05f, .05f), R(-.07f, -.02f)), size = R(620, 1050), phase = R(0, 6), strength = R(.65f, 1) });
            for (int i = 0; i < MostMen * 4; i++) puffs.Add(new Cloud { e = Puff(), phase = i / MostMen / 4f + i % MostMen * .07f, size = R(.8f, 1.35f), drift = new Vector2(R(-90, 90), 0) });
            layer.style.display = DisplayStyle.None;
        }

        VisualElement Puff()
        {
            var e = TycoonHud.Box("in-puff", dust);
            e.style.backgroundImage = Soft;
            return e;
        }

        static Texture2D soft;
        /// Kenarı yumuşak, içi pütürlü toz bulutu.
        static Texture2D Soft
        {
            get
            {
                if (soft) return soft;
                const int n = 128;
                soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Dust", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1;
                        float lump = Mathf.PerlinNoise(x * .045f + 7, y * .045f) * .6f + Mathf.PerlinNoise(x * .11f, y * .11f + 3) * .4f;
                        float a = Mathf.SmoothStep(1, 0, Mathf.Sqrt(u * u + v * v) + (lump - .5f) * .55f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                    }
                soft.SetPixels32(px);
                soft.Apply();
                return soft;
            }
        }

        void OnDestroy() { End(); if (I == this) I = null; }

        // ---------- başla, geç, bitir ----------
        public void Play(VenueDef v)
        {
            End();
            if (W.WallsDown) W.ToggleWalls();
            BuildController.I.Cancel();
            BuildController.I.Select(null);
            Venue = v;
            Clock = fixTimer = sweepTimer = 0;
            fixStep = 0;
            clean = worked = false;
            Crowd.I.Clear();
            Crowd.I.enabled = false; // çırak, oda bitince gelir
            Items(false);
            mess = IntroProps.Mess(W.data);
            layer.style.display = DisplayStyle.Flex;
            layer.pickingMode = PickingMode.Position;
            layer.BringToFront();
            stopped = false;
            keys.Show(false, false);
            Sfx.Play("door");
            Draw();
        }

        /// Duraklatır ya da sürdürür: Boşluk, Esc ya da köşedeki yazı (#670).
        public void Stop()
        {
            if (Venue == null || Clock >= EndAt - FadeOut) return;
            Sfx.Play("click");
            stopped = !stopped;
            keys.Show(stopped, false);
            if (stopped) keys.box.style.opacity = 1;
        }

        /// Sahneyi hemen bitirir. Unvan yazısı görülmediyse kısa bir uyarıyla söylenir.
        public void Skip()
        {
            if (Venue == null || Clock >= EndAt - FadeOut) return;
            var title = Clock < DoneAt + .6f ? Venue.title : null;
            Sfx.Play("click");
            stopped = false;
            Clean();
            Clock = EndAt - FadeOut;
            if (title != null) Hud.I.Toast("New title: " + title, true);
        }

        /// Sahne nerede kesilirse kesilsin salonu ve arayüzü geri verir.
        public void End()
        {
            if (Venue == null) return;
            Venue = null;
            Clear();
            if (W) Items(true);
            if (Crowd.I) Crowd.I.enabled = true;
            for (int i = 0; i < root.childCount; i++) { var e = root[i]; if (e != layer) e.style.opacity = StyleKeyword.Null; }
            layer.style.display = DisplayStyle.None;
            if (IsoCamera.I) IsoCamera.I.Frame();
        }

        static void Items(bool on) { foreach (var p in W.items.Values) if (p) p.gameObject.SetActive(on); }

        void Clear()
        {
            if (mess) Destroy(mess);
            if (tools) Destroy(tools);
            foreach (var m in men) if (m.body) Destroy(m.body.gameObject);
            men.Clear();
        }

        /// Toz odayı kapatmışken döküntü gider, mekânın kendi eşyası ve çalışanı gelir.
        void Clean()
        {
            if (clean) return;
            clean = true;
            Clear();
            Items(true);
            foreach (var p in W.items.Values) p.Pop();
            Crowd.I.enabled = true;
        }

        // ---------- işçiler ----------
        void Workers()
        {
            worked = true;
            float w = W.data.room.w / 2, d = W.data.room.d / 2, ladder = w * .1f;
            tools = IntroProps.Tools(ladder, d);

            void Add(Role role, Act act, Vector3 from, Vector3 to, float yaw, Vector3 tool)
            {
                var body = new GameObject("Worker").AddComponent<PersonBody>();
                body.Init(Look.For(role));
                body.act = act;
                body.transform.SetPositionAndRotation(from, Quaternion.Euler(0, yaw, 0));
                men.Add(new Man { body = body, act = act, from = from, to = to, yaw = yaw, tool = tool });
            }
            var up = new Vector3(ladder, 1.02f, d - .78f);
            Add(Role.Technician, Act.Fix, up, up, 0, new Vector3(0, 1.1f, .4f));                                      // merdivende
            var east = new Vector3(w - .75f, 0, -d * .3f);
            Add(Role.Technician, Act.Fix, east, east, 90, new Vector3(0, .8f, .45f));                                 // doğu duvarında
            Add(Role.Janitor, Act.Sweep, new Vector3(-w * .5f, 0, -d * .3f), new Vector3(-w * .1f, 0, -d * .45f), 130, new Vector3(0, .1f, .5f)); // süpürerek ilerler
            Add(Role.Janitor, Act.Sweep, new Vector3(w * .35f, 0, d * .1f), new Vector3(w * .05f, 0, d * .3f), 215, new Vector3(0, .1f, .5f));
            if (W.data.room.w <= LongHall) return;

            float second = -w * .25f;
            IntroProps.Tools(second, d).transform.SetParent(tools.transform, true);
            up.x = second;
            Add(Role.Technician, Act.Fix, up, up, 0, new Vector3(0, 1.1f, .4f));
            east.z = d * .5f;
            Add(Role.Technician, Act.Fix, east, east, 90, new Vector3(0, .8f, .45f));
            Add(Role.Janitor, Act.Sweep, new Vector3(-w * .8f, 0, d * .15f), new Vector3(-w * .5f, 0, d * .35f), 45, new Vector3(0, .1f, .5f));
            Add(Role.Janitor, Act.Sweep, new Vector3(w * .75f, 0, -d * .6f), new Vector3(w * .5f, 0, -d * .35f), 300, new Vector3(0, .1f, .5f));
        }

        // ---------- her kare ----------
        void Update()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            if (Venue == null) return;
            var kb = DevMenu.Keys;
            if (kb != null && kb.enterKey.wasPressedThisFrame) Skip();
            else if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) Stop();
            if (stopped) return;
            Clock += Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (Clock >= EndAt) { End(); return; }

            if (Clock >= WorkAt && !worked && !clean) Workers();
            if (Clock >= DoneAt && !clean) { Clean(); Sfx.Play("win"); }
            if (worked && !clean) StepWorkSounds(Mathf.Min(Time.unscaledDeltaTime, .05f));
            Draw();
        }

        /// Temizlik ve tamir işçileri için ayrı ses dokuları (#1280).
        public static string FixSound(int step) => step % 2 == 0 ? "wrench" : "place";
        public const string SweepSound = "sweep";

        void StepWorkSounds(float dt)
        {
            if ((fixTimer -= dt) <= 0) { fixTimer = .48f; Sfx.Play(FixSound(fixStep++)); }
            if ((sweepTimer -= dt) <= 0) { sweepTimer = .72f; Sfx.Play(SweepSound); }
        }

        /// 0'dan 1'e çıkar, b ile c arasında kalır, d'de yine 0 olur.
        static float Bump(float x, float a, float b, float c, float d) => Mathf.SmoothStep(0, 1, Mathf.Min((x - a) / (b - a), (d - x) / (d - c)));

        void Draw()
        {
            float t = Clock, leave = Mathf.Clamp01((t - (EndAt - FadeOut)) / FadeOut), open = Mathf.SmoothStep(0, 1, t / .5f);
            layer.pickingMode = leave > 0 ? PickingMode.Ignore : PickingMode.Position;
            for (int i = 0; i < root.childCount; i++) { var e = root[i]; if (e != layer) e.style.opacity = leave; }
            layer.style.opacity = 1 - leave;

            // ışık: harap oda karanlık, çalışırken biraz açık, bitince tamamen açık
            dirt.style.opacity = clean ? Mathf.Clamp01(1 - (t - DoneAt) * 2) * .2f : Mathf.Lerp(.5f, .2f, Mathf.Clamp01((t - WorkAt) / .3f));
            veil.style.opacity = Mathf.Max(Bump(t, WorkAt - .35f, WorkAt - .04f, WorkAt + .06f, WorkAt + .5f) * .5f, Bump(t, DoneAt - .5f, DoneAt - .06f, DoneAt + .12f, DoneAt + .75f) * VeilMost);
            Dust(t);
            Move(t);

            // siyah şeritler ve yazı
            top.style.translate = new Translate(0, Percent(-100 * (1 - open)));
            bottom.style.translate = new Translate(0, Percent(100 * (1 - open)));
            string head = null, line;
            if (t < WorkAt) line = Venue.about;
            else if (t < DoneAt) line = "Two days of cleaning."; // yalnız temizlik: duvar, zemin ve boya tadilatı bekler (Renovation)
            else if (Venue.title != null) { head = "Your new title"; line = Venue.title; }
            else { head = "Open for business"; line = Venue.name; }
            small.text = head ?? "";
            small.style.display = head != null ? DisplayStyle.Flex : DisplayStyle.None;
            big.text = line;
            big.EnableInClassList("title", head != null);
            small.style.opacity = big.style.opacity = WordsAt(t);
            keys.box.style.opacity = Bump(t, .4f, .7f, EndAt - 1, EndAt - FadeOut);

            Frame(t);
        }
        /// Yazının görünürlüğü. Yalnız başta belirir: cümle değişirken sönseydi tozun en yoğun anında okunmazdı (#730).
        public static float WordsAt(float t) => Mathf.SmoothStep(0, 1, (t - .25f) / .35f);
        static Length Percent(float v) => new(v, LengthUnit.Percent);

        /// Kamera bütün odayı şeritlerin arasına sığdırır ve çok yavaş yaklaşır.
        void Frame(float t)
        {
            const float topBar = 90, bottomBar = 170, all = 1080, tilt = IsoCamera.Pitch * Mathf.Deg2Rad;
            var r = W.data.room;
            float wide = (r.w + r.d) * .7071f, low = -wide * Mathf.Sin(tilt) / 2 - .7f, high = wide * Mathf.Sin(tilt) / 2 + World.WallH * Mathf.Cos(tilt);
            float size = Mathf.Max((high - low) / 2 / ((all - topBar - bottomBar) / all), wide / 2 / IsoCamera.I.cam.aspect) * 1.06f;
            size *= Mathf.Lerp(1.08f, 1, Mathf.SmoothStep(0, 1, t / EndAt));
            float up = (high + low) / 2 + (topBar - bottomBar) / all * size;
            IsoCamera.I.size = size;
            IsoCamera.I.target = Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * (up / Mathf.Sin(tilt));
        }

        void Move(float t)
        {
            if (clean) return;
            float k = Mathf.Clamp01((t - WorkAt) / (DoneAt - WorkAt));
            foreach (var m in men) m.body.transform.position = Vector3.Lerp(m.from, m.to, k);
        }

        void Dust(float t)
        {
            var size = layer.layout.size;
            if (!(size.x > 1)) return;
            // iki büyük bulut: işçiler girerken ve oda biterken. Odadan çıkar, dışarısı yalnız değişim anında kapanır
            float room = Mathf.Max(Bump(t, WorkAt - .55f, WorkAt - .05f, WorkAt + .1f, WorkAt + 1), Bump(t, DoneAt - 1, DoneAt - .1f, DoneAt + .2f, DoneAt + 1.4f));
            float around = Mathf.Max(Bump(t, WorkAt - .3f, WorkAt - .05f, WorkAt + .05f, WorkAt + .4f) * .6f, Bump(t, DoneAt - .5f, DoneAt - .1f, DoneAt + .1f, DoneAt + .7f) * DustAround);
            foreach (var c in clouds)
            {
                float far = Mathf.SmoothStep(0, 1, ((c.at - new Vector2(.5f, .45f)).magnitude - .15f) / .2f), much = Mathf.Lerp(room, around, far);
                float s = c.size * (1 + .12f * Mathf.Sin(t * 1.3f + c.phase)) * size.y / 1080;
                Place(c.e, new Vector2((c.at.x + c.drift.x * t) * size.x, (c.at.y + c.drift.y * t) * size.y), s, much * c.strength);
            }

            // çalışan her elden çıkan küçük tozlar
            for (int i = 0; i < puffs.Count; i++)
            {
                var c = puffs[i];
                if (clean || i % MostMen >= men.Count) { c.e.style.opacity = 0; continue; }
                var m = men[i % MostMen];
                float age = Mathf.Repeat(t * .9f + c.phase, 1);
                var v = IsoCamera.I.cam.WorldToViewportPoint(m.body.transform.TransformPoint(m.tool));
                var at = new Vector2(v.x * size.x + c.drift.x * age, (1 - v.y) * size.y - 70 * age);
                Place(c.e, at, Mathf.Lerp(50, 190, age) * c.size, Mathf.Sin(Mathf.Min(age * 4, 1) * Mathf.PI / 2) * (1 - age) * .7f);
            }
        }

        static void Place(VisualElement e, Vector2 at, float size, float alpha)
        {
            e.style.opacity = alpha;
            if (alpha < .004f) return;
            e.style.width = e.style.height = size;
            e.style.left = at.x - size / 2;
            e.style.top = at.y - size / 2;
        }
    }
}
