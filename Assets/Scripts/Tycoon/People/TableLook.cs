using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Balina büyük kazanınca kamera masanın hizasına iner, kısa bir an bakar, geri çıkar (#832). O sırada gece durur, arayüz çekilir;
    /// masadakiler sevinmeyi sürdürür. Fedai hileciyi yakalayınca da kısaca iner (#929): o zaman yalnız ikisi yürür. Herhangi bir tuş ya da tıklama geçer: kamera o zaman da kayarak döner. Ne zaman ineceğini Whales söyler.
    [DefaultExecutionOrder(62)] // salon ve arayüz tuşlarından sonra: geçen tuş başka iş yapmasın
    public class TableLook : MonoBehaviour
    {
        /// İniş, bakış ve çıkış, saniye. Tuşla geçilince çıkış kısalır.
        public const float Down = 1.5f, Stay = 1.8f, Up = 1.5f, Fast = .6f;
        /// Yakalamada iniş ve çıkış kısadır, kamera masada 1,8 saniye kalır.
        public const float CatchDown = .7f, CatchUp = .6f;
        /// Yakalamada bakılan genişlik ve yükseklik: ayakta iki kişi ve kapıya doğru birkaç adım.
        const float CatchSize = 1.5f, CatchHigh = .82f, CatchSteps = 1.7f;
        /// Yakınlık ve bakılan yükseklik: masanın üstü ile oturanın başı birlikte görünür.
        const float Size = 1.35f, High = .98f;
        /// Denenen eğimler (alçaktan yükseğe) ve kameranın durduğu yönden sapma. Bundan çok dönerse arka duvarların alçalması gerekirdi.
        public static readonly float[] Pitches = { 15, 18, 22, 26 }, Turns = { 0, 10, -10, 20, -20, 30, -30, 40, -40 };

        static TableLook now;
        /// Kamera masada mı? Oyun durur, salona ve düğmelere dokunulmaz.
        public static bool On => now;
        /// Altınların ve masadaki ışığın saati: gece dururken de akar.
        public static float Dt => On ? Mathf.Min(Time.unscaledDeltaTime, .05f) : Sim.Dt;

        Game game; Phase phase; Seat seat;
        /// Yakalamada yürüyenler: hileci ve fedai. Balinada boş.
        Agent cheat, guard;
        float down = Down;
        float t, left = -1, from, back; int started; bool landed;
        VisualElement root, layer;
        readonly List<PersonBody> live = new();
        Task<CloseView> search;
        ViewPick job;

        /// a'nın masasına iner. Ekran doluysa (kart, pencere, duraklatma, fotoğraf) inmez.
        public static bool Go(Agent a)
        {
            if (!a || !a.Using || !a.seat.item || !Free) return false;
            new GameObject("TableLook").AddComponent<TableLook>().Begin(Game.I, a.seat, a);
            return true;
        }

        /// Fedai cheat'i masadan (s) kaldırmış kapıya götürüyor: kamera kısaca iner, gece dururken yalnız ikisi yürür.
        public static bool Go(Seat s, Agent cheat, Agent guard)
        {
            if (s == null || !s.item || !cheat || !guard || !Free) return false;
            var look = new GameObject("TableLook").AddComponent<TableLook>();
            (look.cheat, look.guard, look.down) = (cheat, guard, CatchDown);
            look.Begin(Game.I, s, null);
            return true;
        }

        /// Kamera inebilir mi? Ekran doluysa ya da oyun duruyorsa inmez.
        static bool Free { get {
            var g = Game.I;
            if (On || g == null || g.Phase != Phase.Night || g.Skipping || !IsoCamera.I || !TycoonHud.I) return false;
            if (Sim.Dt <= 0 || PauseMenu.On || Narrator.Busy || VenueIntro.Playing || PhotoMode.On || TycoonHud.I.Blocks || g.Find<Events>()?.Card != null || g.LightsOff) return false;
            if (BuildController.I.mode != BuildController.Mode.Idle || Hud.I.Typing) return false;
            return true;
        } }

        void Begin(Game g, Seat s, Agent a)
        {
            (now, game, phase, seat, started) = (this, g, g.Phase, s, Time.frameCount);
            BuildController.I.Select(null);
            Sim.Scene = true;
            WinSpark.HideAll(); // altınlar ve ışık kamera inince başlar
            if (a) a.body.act = Act.Cheer;
            foreach (var x in seat.item.seats) if (x.user && x.user.Using) Move(x.user);
            if (Catching) { Move(cheat); Move(guard); }
            search = Catching ? BestCatch() : Best(seat);

            root = TycoonHud.I.GetComponent<UIDocument>().rootVisualElement;
            layer = TycoonHud.Box("root sc-stage", root, true);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Scene"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            layer.RegisterCallback<ClickEvent>(_ => Skip());
            TycoonHud.Box("sc-keys", layer).Add(Hud.Text("Any key to skip", "sc-key"));
            Draw();
        }

        /// Gece dururken de kımıldar.
        void Move(Agent a) { if (!a.body.real) { a.body.real = true; live.Add(a.body); } }

        /// Altın ışık ve zafer sesinin kamera inişiyle senkron başladığı an (#1280).
        public const float LightDelay = Down * .85f;
        /// Kamera bu anda inebilir mi?
        public static bool CanGo => Free;
        /// Kamera balinaya değil, hilecinin çıkarılışına mı bakıyor?
        public static bool Catching => now && now.cheat is not null;

        // ---------- hareket ----------
        /// Kameranın masaya yakınlığı, 0-1: yumuşak iner, durur. left: çıkışın başından beri geçen süre (eksi: çıkmıyor), from: çıkarken bırakılan yer.
        public static float Near(float t, float left, float from, float back, float down = Down) =>
            left < 0 ? Mathf.SmoothStep(0, 1, t / down) : from * (1 - Mathf.SmoothStep(0, 1, left / back));

        float Now => Near(t, left, from, back, down);

        /// Kamera masaya vardı mı?
        public static bool Landed => On && now.left < 0 && now.t >= now.down;
        /// Kamera masaya ne kadar yakın, 0-1. Salonun sesi buna göre çekilir (#923).
        public static float Focus => On ? now.Now : 0;
        /// Bakılan yer. Kamera masada değilse null.
        public static Seat At => On ? now.seat : null;
        /// Bir tuşla geçilir: kamera olduğu yerden çabucak geri çıkar.
        public static void Pass() { if (On) now.Skip(); }
        void Skip() { if (left < 0) Leave(Fast); else back = Mathf.Min(back, Mathf.Max(left + .01f, Fast)); }
        void Leave(float seconds) => (from, back, left) = (Now, seconds, 0);

        void Update()
        {
            if (Game.I != game || game.Phase != phase || !seat.item || !IsoCamera.I) { End(); return; }
            var (kb, m) = (DevMenu.Keys, Mouse.current);
            if (left < 0 && Time.frameCount > started && (kb != null && kb.anyKey.wasPressedThisFrame || m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame))) Skip();
            float dt = Dt;
            if (search != null)
            {
                if (!search.IsCompleted) return;
                if (search.IsFaulted) { Debug.LogException(search.Exception); End(); return; }
                IsoCamera.I.close = search.Result; search = null;
            }
            else if (job != null)
            {
                if (!job.Step()) return;
                IsoCamera.I.close = job.Result; job = null;
            }
            t += dt;
            if (Catching) { if (guard) guard.Step(dt); if (cheat) cheat.Step(dt); }
            if (left >= 0) { left += dt; if (left >= back) { End(); return; } }
            else if (t >= down + Stay) Leave(Catching ? CatchUp : Up);
            if (!landed && !Catching && left < 0 && t >= LightDelay) { landed = true; HallCheer.Light(seat, game.Find<NightFloor>()?.Cheer.Tier ?? WinTier.Big); Sfx.Play("win"); }
            Draw();
        }

        void Draw()
        {
            float k = IsoCamera.I.closer = Now;
            for (int i = 0; i < root.childCount; i++) { var e = root[i]; if (e != layer) e.style.opacity = 1 - Mathf.Clamp01(k * 5); }
            layer.style.opacity = Mathf.Clamp01(k * 2 - 1);
            layer.BringToFront();
        }

        void End() { Close(); Destroy(gameObject); }
        void OnDestroy() => Close();
        /// Kamerayı, saati ve arayüzü geri verir.
        void Close()
        {
            if (now != this) return;
            if (!landed && !Catching && game != null && !game.Skipping) Sfx.Play("win");
            now = null;
            search = null; job = null;
            Sim.Scene = false;
            if (IsoCamera.I) IsoCamera.I.closer = 0;
            foreach (var b in live) if (b) b.real = false;
            for (int i = 0; i < root.childCount; i++) { var e = root[i]; if (e != layer) e.style.opacity = StyleKeyword.Null; }
            layer.RemoveFromHierarchy();
        }

        // ---------- nereden bakılır ----------
        /// Balina ile masanın arasına bakan en alçak açı. Önünde duran biri, eşya, kapı, direk ya da palmiye görüntüyü kapatıyorsa yana döner ya da biraz yükselir.
        /// Parçaları burada toplar, açıları arka planda dener: oyun takılmaz, kamera sonuç gelince inmeye başlar.
        Task<CloseView> Best(Seat s)
        {
            var item = s.item; Vector3 who = s.Pos, table = item.transform.position, at = Vector3.Lerp(who, table, .5f);
            if ((table - who).magnitude > 1.6f) at = who + (table - who).normalized * .8f; // uzun masada balina kadrajda kalsın
            at.y = High;
            // görünmesi gerekenler ve ağırlıkları: balinanın yüzü ve gövdesi, masanın üstü
            var points = new List<(Vector3 at, float weight)> { (who + Vector3.up * 1.3f, 3), (who + Vector3.up * 1.05f, 2) };
            float top = Mathf.Min(item.built.height * item.data.scale + .05f, 1.1f); var wide = item.built.mesh.bounds.size;
            for (int i = 0; i < 15; i++) points.Add((new Vector3(table.x, top, table.z) + item.transform.rotation * new Vector3((i % 5 - 2) * .5f * wide.x, 0, (i / 5 - 1) * wide.z) * (.35f * item.data.scale), .4f));

            return Search(at, Size, points, item, s.user);
        }

        /// Hilecinin kalktığı yerle kapıya doğru atacağı ilk adımların ortasına bakar.
        Task<CloseView> BestCatch()
        {
            Vector2 from = Agent.Approach(seat), to = from; float left = CatchSteps;
            var way = new List<Vector2>();
            if (World.I.nav.FindPath(from, Crowd.I.DoorInside, way))
                foreach (var p in way) { float d = (p - to).magnitude; to = Vector2.MoveTowards(to, p, left); if ((left -= d) <= 0) break; }
            var points = new List<(Vector3 at, float weight)>();
            for (int i = 0; i <= 4; i++)
            {
                var p = Vector2.Lerp(from, to, i / 4f);
                points.Add((new Vector3(p.x, 1.25f, p.y), 1.5f)); points.Add((new Vector3(p.x, .8f, p.y), 1));
            }
            var mid = Vector2.Lerp(from, to, .45f);
            return Search(new Vector3(mid.x, CatchHigh, mid.y), CatchSize, points, null, cheat, guard);
        }

        /// Açıları dener. free, own: önde durması sayılmayan eşya ve insanlar.
        Task<CloseView> Search(Vector3 at, float size, List<(Vector3 at, float weight)> points, PlacedItem free, params Agent[] own)
        {
            var views = new List<(CloseView view, bool[] hidden)>();
            foreach (float pitch in Pitches)
                foreach (float turn in Turns)
                {
                    var v = new CloseView { at = at, yaw = IsoCamera.I.Yaw + turn, pitch = pitch, size = size }; var ahead = Quaternion.Euler(pitch, v.yaw, 0) * Vector3.forward;
                    var hidden = new bool[points.Count];
                    for (int i = 0; i < hidden.Length; i++) hidden[i] = Behind(points[i].at, ahead, free, own);
                    views.Add((v, hidden));
                }
            var parts = Fixed(at, IsoCamera.I.Yaw);
            // WebGL'de iş parçacığı yok: açılar kareye yayılarak sırayla denenir, iş bitince sonuç gelir
            if (WebGLCompat.On) { job = new ViewPick(views, points, parts); return null; }
            return Task.Run(() => Pick(views, points, parts));
        }

        /// p'nin önünde başka bir eşya ya da insan var mı?
        static bool Behind(Vector3 p, Vector3 ahead, PlacedItem free, Agent[] own)
        {
            foreach (var h in Physics.RaycastAll(p - ahead * Far, ahead, Far - .1f, ~0, QueryTriggerInteraction.Collide))
            {
                var item = h.collider.GetComponentInParent<PlacedItem>();
                if (item ? item != free : !System.Array.Exists(own, a => a && h.collider.transform.IsChildOf(a.transform))) return true;
            }
            return false;
        }

        /// Bir açının puanı: alçak ve az dönen ile önü en az kapalı olan iyidir.
        static float Score(List<(CloseView view, bool[] hidden)> views, List<(Vector3 at, float weight)> points, Vector3[] parts, int i)
        {
            var (v, hidden) = views[i];
            return (v.pitch - Pitches[0]) * .06f + Mathf.Abs(Mathf.DeltaAngle(views[0].view.yaw, v.yaw)) * .012f + Blocked(points, hidden, parts, v);
        }

        static int BestIndex(float[] bad)
        {
            int best = 0;
            for (int i = 1; i < bad.Length; i++) if (bad[i] < bad[best]) best = i;
            return best;
        }

        /// En az şeyin kapandığı açı. Eşitlikte alçak ve az dönen kazanır.
        static CloseView Pick(List<(CloseView view, bool[] hidden)> views, List<(Vector3 at, float weight)> points, Vector3[] parts)
        {
            var bad = new float[views.Count];
            if (WebGLCompat.On) for (int i = 0; i < bad.Length; i++) bad[i] = Score(views, points, parts, i);
            else Parallel.For(0, bad.Length, i => bad[i] = Score(views, points, parts, i));
            return views[BestIndex(bad)].view;
        }

        /// WebGL: açıların puanı her karede en çok ~6 ms süreyle hesaplanır; Update bunu bekler.
        sealed class ViewPick
        {
            readonly List<(CloseView view, bool[] hidden)> views;
            readonly List<(Vector3 at, float weight)> points;
            readonly Vector3[] parts;
            readonly float[] bad;
            readonly System.Diagnostics.Stopwatch watch = new();
            int next;
            public CloseView Result { get; private set; }

            public ViewPick(List<(CloseView view, bool[] hidden)> views, List<(Vector3 at, float weight)> points, Vector3[] parts)
            {
                (this.views, this.points, this.parts) = (views, points, parts);
                bad = new float[views.Count];
            }

            public bool Step(float budgetMs = 6f)
            {
                watch.Restart();
                do
                {
                    int i = next++;
                    bad[i] = Score(views, points, parts, i);
                }
                while (next < bad.Length && watch.Elapsed.TotalMilliseconds < budgetMs);
                if (next < bad.Length) return false;
                Result = views[BestIndex(bad)].view;
                return true;
            }
        }

        const int Wide = 11, Tall = 4;
        /// Görünmesi gerekenlerin ne kadarının önünde bir şey var? Kadrajın geri kalanını kapatanlar (palmiye, direk, kapı) az sayılır.
        /// parts: üçgenler, üçer köşe. Hepsi kameranın düzlemine düşürülür, yalnız altına nokta gelenlere bakılır.
        public static float Blocked(List<(Vector3 at, float weight)> points, bool[] hidden, Vector3[] parts, CloseView v)
        {
            var look = Quaternion.Euler(v.pitch, v.yaw, 0); Vector3 x = look * Vector3.right, y = look * Vector3.up, z = look * Vector3.forward;
            int n = points.Count + Wide * Tall; var spot = new Vector3[n]; var cut = new bool[n];
            Vector3 Flat(Vector3 p) { p -= v.at; return new Vector3(Vector3.Dot(p, x), Vector3.Dot(p, y), Vector3.Dot(p, z)); }
            for (int i = 0; i < n; i++)
            {
                int k = i - points.Count;
                spot[i] = k < 0 ? Flat(points[i].at) : new Vector3((k % Wide - Wide / 2) * .3f, (k / Wide - (Tall - 1) / 2f) * .55f, 0) * v.size;
                cut[i] = k < 0 && hidden[i];
            }
            float side = v.size * 1.8f, up = v.size;
            for (int i = 0; i < parts.Length; i += 3)
            {
                Vector3 a = Flat(parts[i]), b = Flat(parts[i + 1]), c = Flat(parts[i + 2]);
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x)); if (x0 > side || x1 < -side) continue;
                float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y)); if (y0 > up || y1 < -up) continue;
                for (int j = 0; j < n; j++)
                {
                    var p = spot[j];
                    if (cut[j] || p.x < x0 || p.x > x1 || p.y < y0 || p.y > y1) continue;
                    float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y); if (Mathf.Abs(area) < 1e-7f) continue;
                    float s = ((p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y)) / area, t = ((b.x - a.x) * (p.y - a.y) - (p.x - a.x) * (b.y - a.y)) / area;
                    if (s >= 0 && t >= 0 && s + t <= 1 && a.z + s * (b.z - a.z) + t * (c.z - a.z) < p.z - .05f) cut[j] = true;
                }
            }
            float bad = 0;
            for (int i = 0; i < n; i++) if (cut[i]) bad += i < points.Count ? points[i].weight : .12f;
            return bad;
        }
        const float Far = 20;

        /// Çarpışması olmayan sabit parçaların (duvar, kapı, tabela, direk, palmiye) denenen açılarda masanın önüne düşebilecek üçgenleri.
        static Vector3[] Fixed(Vector3 at, float yaw)
        {
            var list = new List<Vector3>(); var turn = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0));
            var near = new Bounds(at + Vector3.up * 3, new Vector3(Far * 2, 7.2f, Far * 2)); // yerden .4 m yukarısı
            // yer: x yana, y yerden, z kameraya doğru. Işınlar uzaklaştıkça yükselir ve açılır.
            static bool Out(Vector3 a, Vector3 b, Vector3 c)
            {
                float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z)); if (z1 < -1.6f || z0 > Far) return true;
                float high = Mathf.Max(a.y, Mathf.Max(b.y, c.y)), low = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), far = Mathf.Max(0, z1 + 1.6f);
                if (high < Mathf.Max(.35f, Mathf.Max(0, z0) * .2f - .15f) || low > 2.6f + far * .65f) return true;
                float side = 2.6f + far * .84f;
                return Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > side || Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < -side;
            }
            void Take(Component root)
            {
                if (!root) return;
                foreach (var f in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (!f.sharedMesh || !f.sharedMesh.isReadable || f.GetComponentInParent<PlacedItem>() || !f.TryGetComponent(out MeshRenderer r) || !r.enabled || !r.bounds.Intersects(near)) continue;
                    var own = f.sharedMesh.vertices; var seen = new Vector3[own.Length]; var m = f.transform.localToWorldMatrix;
                    for (int i = 0; i < own.Length; i++) { own[i] = m.MultiplyPoint3x4(own[i]); var p = turn * (own[i] - at); seen[i] = new Vector3(p.x, own[i].y, -p.z); }
                    var tri = f.sharedMesh.triangles;
                    for (int i = 0; i < tri.Length; i += 3)
                        if (!Out(seen[tri[i]], seen[tri[i + 1]], seen[tri[i + 2]])) { list.Add(own[tri[i]]); list.Add(own[tri[i + 1]]); list.Add(own[tri[i + 2]]); }
                }
            }
            Take(World.I.room); Take(Surroundings.I);
            return list.ToArray();
        }
    }
}
