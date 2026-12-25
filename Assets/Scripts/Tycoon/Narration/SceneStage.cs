using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Ara sahnenin bir parçası: kamera bir yere bakar, biri tek cümle söyler ya da ortada başlık durur.
    public class Beat
    {
        public float seconds = 3.2f;
        /// Konuşan. null: başlık (small üstte küçük, line altında büyük).
        public string who;
        public Look face;
        public string small, line;
        /// Kameranın baktığı yer ve yakınlığı. size 0: bütün salon.
        public Vector2 at;
        public float size;
        /// Parça başlayınca bir kere.
        public Action<SceneStage> begin;
        /// Gazete için kare: haberin adı.
        public string photo;
    }

    /// Siyah bantlı kısa sahne. Yazıları ve oyuncuları Moments içinde.
    public class Scene
    {
        public string key;
        /// Oyuncuları sahneye koyar.
        public Action<SceneStage> cast;
        public List<Beat> beats = new();
        /// Yukarıdan konfeti yağar.
        public bool confetti;
        /// Kırmızı mavi polis ışığı.
        public bool police;
    }

    /// Sahnelerin köşesindeki yazı ve Skip düğmesi. Mekâna ilk giriş sahnesi de bunu kullanır, tuşlar iki sahnede de aynıdır.
    public class SceneKeys
    {
        public readonly VisualElement box;
        readonly Label pause;

        public SceneKeys(VisualElement layer, Action stop, Action skip)
        {
            box = TycoonHud.Box("sc-keys", layer);
            box.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Scene"));
            box.RegisterCallback<ClickEvent>(e => e.StopPropagation()); // düğmeye basmak sahneyi ayrıca ilerletmesin
            pause = Key("sc-pause", stop);
            Key("sc-skip", skip).text = "Skip (Enter)";
            Show(false, false);
        }
        Label Key(string cls, Action act)
        {
            var l = Hud.Text("", "sc-key"); // Hud.Text tek sınıf alır
            l.AddToClassList(cls);
            l.pickingMode = PickingMode.Position;
            l.RegisterCallback<ClickEvent>(_ => act());
            box.Add(l);
            return l;
        }
        /// byHand: sahne tıklamayı bekliyor, oyuncuya söylenir.
        public void Show(bool stopped, bool byHand) => pause.text = stopped ? "Paused. Go on (Space)" : byHand ? "Click for the next line" : "Pause (Space)";
    }

    /// Sahnedeki biri: müşteri hesabına girmez, sahne bitince gider.
    public class Actor
    {
        public PersonBody body;
        public GameObject carried;
        readonly List<Vector2> path = new();
        int next;
        float wait, speed, yaw;
        Act then;
        Vector2? face;

        public Vector2 Pos { get => new(body.transform.position.x, body.transform.position.z); set => body.transform.position = new Vector3(value.x, 0, value.y); }

        /// Yürüyüp varınca act yapar ve face'e döner.
        public void Walk(IEnumerable<Vector2> way, float speed, Act then, Vector2? face = null, float wait = 0)
        {
            path.Clear();
            path.AddRange(way);
            next = 0;
            (this.speed, this.then, this.face, this.wait) = (speed, then, face, wait);
        }
        public void Stand(Act act, Vector2 face)
        {
            path.Clear();
            next = 0;
            (then, this.face) = (act, face);
            body.act = act;
            yaw = Toward(face);
            Turn();
        }

        float Toward(Vector2 p) { var d = p - Pos; return d.sqrMagnitude < .0001f ? yaw : Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }
        void Turn() => body.transform.rotation = Quaternion.Euler(0, yaw, 0);

        internal void Step(float dt)
        {
            if ((wait -= dt) > 0) return;
            if (next >= path.Count)
            {
                body.act = then;
                if (face is { } f) yaw = Mathf.LerpAngle(yaw, Toward(f), 1 - Mathf.Exp(-7 * dt));
                Turn();
                return;
            }
            float go = speed * dt, walked = 0;
            while (go > 0 && next < path.Count)
            {
                var to = path[next] - Pos;
                float left = to.magnitude;
                if (left <= go) { Pos = path[next++]; go -= left; walked += left; continue; }
                yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-12 * dt));
                Pos += to / left * go;
                walked += go;
                go = 0;
            }
            body.act = Act.Walk;
            body.Step(walked, 0);
            Turn();
        }
    }

    /// Ara sahneyi oynatır: arayüz çekilir, oyun durur, kamera yaklaşır. Boşluk ya da Esc duraklatır, tıklamak sıradaki repliğe geçer,
    /// köşedeki Skip ya da Enter bütün sahneyi atlar (#670). Ayarlarda "Wait for me" seçiliyse replikler tıklamayı bekler;
    /// nerede kesilirse kesilsin kamera ve arayüz eski hâline döner. Mekâna ilk giriş sahnesi ayrıdır (IntroStage).
    [DefaultExecutionOrder(62)] // salon ve arayüz tuşlarından sonra: sahneyi geçen tuş başka iş yapmasın
    public class SceneStage : MonoBehaviour
    {
        public static SceneStage I;
        const float Enter = .5f, Out = .35f, Back = .45f, Move = .9f;
        const float TopBar = 90, BottomBar = 190, All = 1080;

        Game game;
        Moments moments;
        VisualElement root, layer, tint, top, bottom, talk, face, paperRain, veil;
        SceneKeys keys;
        Label who, line, small, big;
        readonly List<Actor> actors = new();
        readonly List<VisualElement> scraps = new();

        Scene scene;
        Phase phase; // sahnenin başladığı bölüm
        int beat, started; // başladığı kare: raporu kapatan Enter sahneyi de geçmesin
        float clock, since, leaving, back;
        bool shot, stopped;
        Vector3 fromAt, oldAt;
        float fromSize, oldSize;
        int oldQuarter;

        /// Sahne oynuyor mu? Bu sırada oyun durur, salona dokunulmaz.
        public bool Playing => scene != null;
        /// Oynayan sahnenin adı, yoksa null.
        public string Key => scene?.key;
        public int BeatNow => beat;
        /// Oyuncu sahneyi duraklattı mı?
        public bool Stopped => stopped;
        public IReadOnlyList<Actor> Actors => actors;

        static World W => World.I;
        static IsoCamera Cam => IsoCamera.I;

        // ---------- kurulum ----------
        public static SceneStage Attach(TycoonHud hud, Game game, Moments moments)
        {
            var s = new GameObject("SceneStage").AddComponent<SceneStage>();
            s.game = game;
            s.moments = moments;
            s.Build(hud.GetComponent<UIDocument>().rootVisualElement);
            return I = s;
        }

        void Build(VisualElement doc)
        {
            root = doc;
            layer = TycoonHud.Box("root sc-stage", doc, true);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Scene"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            layer.RegisterCallback<ClickEvent>(_ => Onward());
            tint = TycoonHud.Box("sc-fill", layer);
            paperRain = TycoonHud.Box("sc-fill", layer);
            top = TycoonHud.Box("sc-bar top", layer);
            bottom = TycoonHud.Box("sc-bar bottom", layer);
            bottom.Add(small = Hud.Text("", "sc-small"));
            bottom.Add(big = Hud.Text("", "sc-big"));
            talk = TycoonHud.Box("sc-talk", bottom);
            face = TycoonHud.Box("sc-face", talk);
            var words = TycoonHud.Box("sc-words", talk);
            words.Add(who = Hud.Text("", "sc-who"));
            words.Add(line = Hud.Text("", "sc-line"));
            keys = new SceneKeys(layer, Stop, Skip);
            veil = TycoonHud.Box("sc-fill sc-veil", layer);
            layer.style.display = DisplayStyle.None;
        }

        void OnDestroy()
        {
            Finish();
            if (I == this) I = null;
        }

        // ---------- başla, geç, bitir ----------
        public void Play(Scene s)
        {
            Finish();
            BuildController.I.Cancel();
            BuildController.I.Select(null);
            scene = s;
            phase = game.Phase;
            beat = -1;
            started = Time.frameCount;
            clock = leaving = back = 0;
            stopped = false;
            keys.Show(false, Settings.ScenesByHand);
            Sim.Scene = true;

            (oldAt, oldSize, oldQuarter) = (Cam.target, Cam.size, Cam.quarter);
            int turn = Cam.quarter % 4;
            if (turn != 0) Cam.Turn(-turn); // kapı ve arka duvarlar hep görünsün
            (Cam.target, Cam.size) = (oldAt, oldSize);

            s.cast?.Invoke(this);
            layer.BringToFront();
            layer.style.display = DisplayStyle.Flex;
            layer.pickingMode = PickingMode.Position;
            top.style.display = bottom.style.display = keys.box.style.display = DisplayStyle.Flex;
            Next();
            Draw(0);
        }

        /// Kararıp hemen biter.
        public void Skip()
        {
            if (!Playing || leaving > 0) return;
            Sfx.Play("click");
            leaving = .001f;
        }

        /// Duraklatır ya da sürdürür. Yazı ekranda kalır, kamera ve oyuncular durur.
        public void Stop()
        {
            if (!Playing || leaving > 0) return;
            Sfx.Play("click");
            stopped = !stopped;
            keys.Show(stopped, Settings.ScenesByHand);
        }

        /// Tıklama: duraklatılmışsa sürdürür, yoksa sıradaki repliğe geçer. Son replikte sahne biter.
        public void Onward()
        {
            if (!Playing || leaving > 0) return;
            if (stopped) { Stop(); return; }
            Sfx.Play("click");
            if (beat < scene.beats.Count - 1) Next(); else leaving = .001f;
        }

        /// Kararmadan, hemen biter (galeriler).
        public void End() => Finish();

        /// Salonu, kamerayı ve arayüzü geri verir. Karanlık sonra yavaşça açılır (back).
        void Finish()
        {
            if (!Playing) return;
            scene = null;
            Sim.Scene = false;
            foreach (var a in actors) if (a.body) Destroy(a.body.gameObject);
            actors.Clear();
            foreach (var e in scraps) e.RemoveFromHierarchy();
            scraps.Clear();
            foreach (var e in root.Children()) if (e != layer) e.style.opacity = StyleKeyword.Null;
            layer.style.display = DisplayStyle.None;
            if (!Cam) return;
            if (oldQuarter != Cam.quarter) Cam.Turn(oldQuarter - Cam.quarter);
            (Cam.target, Cam.size) = (oldAt, oldSize);
        }

        void Next()
        {
            beat++;
            since = 0;
            shot = false;
            (fromAt, fromSize) = (Cam.target, Cam.size);
            var b = scene.beats[beat];
            bool title = b.who == null;
            talk.style.display = title ? DisplayStyle.None : DisplayStyle.Flex;
            small.style.display = big.style.display = title ? DisplayStyle.Flex : DisplayStyle.None;
            if (title) (small.text, big.text) = (b.small, b.line);
            else
            {
                (who.text, line.text) = (b.who, b.line);
                face.style.backgroundImage = Portraits.Of("event " + b.face.Key, () => b.face);
                Sfx.Play("talk");
            }
            b.begin?.Invoke(this);
        }

        // ---------- her kare ----------
        void Update()
        {
            if (Game.I != game) { Finish(); layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (!Playing)
            {
                if (back > 0) Lift(dt);
                moments.Next();
                return;
            }
            if (game.Phase != phase) { Finish(); return; } // F1'den gece atlandı

            var kb = Keyboard.current;
            if (Time.frameCount > started && kb != null && kb.enterKey.wasPressedThisFrame) Skip();
            else if (Time.frameCount > started && kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) Stop();
            if (stopped && leaving <= 0) dt = 0;
            clock += dt;
            since += dt;
            if (leaving > 0) leaving += dt;
            else if (Settings.ScenesByHand) since = Mathf.Min(since, scene.beats[beat].seconds - .2f); // replik söner sönmez değil, tıklayınca geçer
            else if (since >= scene.beats[beat].seconds)
            {
                if (beat < scene.beats.Count - 1) Next();
                else leaving = .001f;
            }
            if (leaving >= Out) { Finish(); Dark(); return; }

            foreach (var a in actors) a.Step(dt);
            Draw(dt);
            var now = scene.beats[beat];
            if (now.photo != null && !shot && since > 1.2f) { shot = true; PressPhoto.Take(now.photo, new Vector3(now.at.x, 0, now.at.y), Mathf.Max(2.6f, now.size > 0 ? now.size * .9f : 4)); }
        }

        /// Sahne bitti: ekran karanlıkta açılır, oyun çoktan geri dönmüştür ve tıklamalar ona gider.
        void Dark()
        {
            back = Back;
            layer.style.display = DisplayStyle.Flex;
            layer.pickingMode = PickingMode.Ignore;
            top.style.display = bottom.style.display = keys.box.style.display = DisplayStyle.None;
            tint.style.opacity = 0;
            veil.style.opacity = 1;
        }
        void Lift(float dt)
        {
            back -= dt;
            veil.style.opacity = Mathf.Clamp01(back / Back);
            if (back <= 0) layer.style.display = DisplayStyle.None;
        }

        void Draw(float dt)
        {
            float open = Mathf.SmoothStep(0, 1, clock / Enter);
            foreach (var e in root.Children()) if (e != layer) e.style.opacity = 1 - Mathf.Clamp01(clock / .25f);
            top.style.translate = new Translate(0, new Length(-100 * (1 - open), LengthUnit.Percent));
            bottom.style.translate = new Translate(0, new Length(100 * (1 - open), LengthUnit.Percent));
            veil.style.opacity = Mathf.Clamp01(leaving / Out);

            var b = scene.beats[beat];
            float words = Mathf.Clamp01(Mathf.Min((since - (beat == 0 ? .3f : .1f)) / .25f, (b.seconds - since) / .2f));
            if (stopped) words = 1;
            talk.style.opacity = small.style.opacity = big.style.opacity = words;
            keys.box.style.opacity = stopped ? 1 : Mathf.Clamp01((clock - .4f) / .3f);

            if (scene.police)
            {
                float turn = Mathf.Repeat(clock * 1.6f, 1);
                tint.style.backgroundColor = turn < .5f ? new Color(.9f, .1f, .15f) : new Color(.1f, .25f, 1);
                tint.style.opacity = .16f * Mathf.Abs(Mathf.Sin(turn * 2 * Mathf.PI)) * open;
                if (Settings.FewerFlashes) (tint.style.backgroundColor, tint.style.opacity) = (new Color(.1f, .25f, 1), .08f * open); // çakmaz
            }
            else tint.style.opacity = 0;
            if (scene.confetti) Rain();
            Shoot(b);
        }

        /// Kamera parçanın yerine kayar, sonra çok yavaş yaklaşır. Bakılan nokta iki bandın arasında ortalanır.
        void Shoot(Beat b)
        {
            const float tilt = IsoCamera.Pitch * Mathf.Deg2Rad;
            var r = W.data.room;
            float high = .75f * Mathf.Cos(tilt), size = b.size;
            if (size <= 0)
            {
                float wide = (r.w + r.d) * .7071f, low = -wide * Mathf.Sin(tilt) / 2 - .7f, up = wide * Mathf.Sin(tilt) / 2 + World.WallH * Mathf.Cos(tilt);
                size = Mathf.Max((up - low) / 2 / ((All - TopBar - BottomBar) / All), wide / 2 / Cam.cam.aspect) * 1.1f;
                high = (up + low) / 2;
            }
            size *= 1 - .07f * Mathf.Clamp01(since / b.seconds);
            var at = new Vector3(b.at.x, 0, b.at.y) + Quaternion.Euler(0, Cam.Yaw, 0) * Vector3.forward * ((high + (TopBar - BottomBar) / All * size) / Mathf.Sin(tilt));
            float k = Mathf.SmoothStep(0, 1, since / Move);
            Cam.target = Vector3.Lerp(fromAt, at, k);
            Cam.size = Mathf.Lerp(fromSize, size, k);
        }

        // ---------- konfeti ----------
        static readonly Color[] colours = { new(.94f, .76f, .35f), new(.88f, .29f, .36f), new(.35f, .75f, .55f), new(.4f, .62f, .95f), new(.95f, .92f, .85f) };
        /// Sıra numarasından dağınık bir sayı, 0-1. Düzenli artan sayılar birkaç saniye sonra bütün kâğıtları tek sıraya dizerdi.
        static float Loose(int i, float turn) => Mathf.Repeat(Mathf.Sin((i + 1) * turn) * 4375.85f, 1);

        void Rain()
        {
            var size = layer.layout.size;
            if (!(size.x > 1)) return;
            while (scraps.Count < 70)
            {
                var e = TycoonHud.Box("sc-scrap", paperRain);
                e.style.backgroundColor = colours[scraps.Count % colours.Length];
                scraps.Add(e);
            }
            for (int i = 0; i < scraps.Count; i++)
            {
                // yer ve hız sıra numarasından çıkar: her kare aynı kâğıt aynı yolda
                float a = Loose(i, 12.99f), b = Loose(i, 78.23f), fall = Mathf.Repeat(clock * (.16f + .1f * b) + a, 1);
                scraps[i].style.left = (Mathf.Repeat(i * .271f, 1) + .015f * Mathf.Sin(clock * 2 + i)) * size.x;
                scraps[i].style.top = fall * size.y;
                scraps[i].style.rotate = new Rotate(clock * (90 + 160 * b) + i * 40);
                scraps[i].style.opacity = Mathf.Clamp01(clock) * (1 - fall * .3f);
            }
        }

        // ---------- sahneyi kuranların kullandığı ----------
        public Actor Add(Look look, Vector2 at, Act act = Act.Idle, Vector2? face = null)
        {
            var body = new GameObject("SceneActor").AddComponent<PersonBody>();
            body.Init(look);
            body.real = true;
            body.transform.localScale = Vector3.one * W.data.people.height;
            var a = new Actor { body = body, Pos = at };
            a.Stand(act, face ?? Vector2.zero);
            actors.Add(a);
            return a;
        }

        /// Adamın önüne eşya verir.
        public void Carry(Actor a, string type, float scale)
        {
            var built = Catalog.Build(Catalog.Get(type).NewData());
            var g = Mats.Spawn(type, built.mesh, built.subs, a.body.transform, new Vector3(0, .5f, .3f));
            g.transform.localScale = Vector3.one * scale;
            a.carried = g;
        }

        public static Vector2 DoorIn => Crowd.I.DoorInside;
        public static Vector2 DoorOut => Crowd.I.DoorOutside;

        /// İstenen noktaya en yakın, kapıdan yürünebilen boş yer.
        public static Vector2 Free(Vector2 p) => W.nav.Nearest(p, 6, out var q, Mathf.Max(1, W.nav.Region(DoorIn))) ? q : DoorIn;
        /// Eşyaların arasından yürünecek yol.
        public static List<Vector2> Way(Vector2 from, Vector2 to)
        {
            var path = new List<Vector2>();
            if (!W.nav.FindPath(from, to, path)) { path.Clear(); path.Add(to); }
            return path;
        }
        public static float Long(Vector2 from, List<Vector2> way)
        {
            float n = 0;
            foreach (var p in way) { n += (p - from).magnitude; from = p; }
            return n;
        }
    }
}
