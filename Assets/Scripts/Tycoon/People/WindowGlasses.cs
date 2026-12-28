using UnityEngine;

namespace Casino.Tycoon
{
    /// Barın servis penceresinde garsonu bekleyen bardaklar (#1002): garson varınca tek tek tepsisine geçer. Yalnız görüntüdür.
    public class WindowGlasses : MonoBehaviour
    {
        const float Apart = .13f, Back = .12f;
        /// Garsonun pencerede geçirdiği süre, saniye. Tezgâhtakiyle aynıdır.
        public const float Seconds = 1;

        static readonly System.Collections.Generic.List<WindowGlasses> all = new();
        /// Garsonun penceredeki bardakları, yoksa null.
        public static WindowGlasses Of(Agent waiter) => all.Find(g => g && g.waiter == waiter);

        Agent waiter;
        Vector2 spot;
        readonly Transform[] glasses = new Transform[PersonBody.FullTray];
        readonly Vector3[] from = new Vector3[PersonBody.FullTray];
        int count;
        float t;

        /// Pencerede duran ya da tepsiye giden bardaklar.
        public int Left { get { int n = 0; foreach (var g in glasses) if (g && g.gameObject.activeSelf) n++; return n; } }

        /// Tepsisinde eksik olan bardaklar garson yola çıkınca pencerede belirir.
        public static WindowGlasses Put(Agent waiter, Vector2 spot, RoomZone bar)
        {
            if (Of(waiter) is { } old) old.End(); // yoldan çevrilip yeniden geliyor
            var o = new GameObject("WindowGlasses");
            o.transform.SetParent(World.I.transform, false);
            var me = o.AddComponent<WindowGlasses>();
            (me.waiter, me.spot) = (waiter, spot);
            all.Add(me);
            for (int i = 0; i < PersonBody.FullTray; i++)
            {
                if (waiter.body.OnTray(i)) continue;
                var p = RoomFixtures.AtWindow(bar, 0, -Back + .06f * (me.count % 2)); // tezgâhın salon yanı
                var q = RoomFixtures.AtWindow(bar, 1, -Back + .06f * (me.count % 2));
                p += (q - p) * RoomFixtures.Along(bar, spot) + (q - p) * ((me.count - 1) * Apart);
                me.from[i] = new Vector3(p.x, Shapes.HatchCounter + .05f, p.y);
                me.glasses[i] = PersonBody.SpareGlass(i, o.transform).transform;
                me.glasses[i].position = me.from[i];
                me.count++;
            }
            return me;
        }

        void Update() => Step(Sim.Dt);

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            if (!waiter || waiter.wantsOut || !StaffFloor.AtWindow(waiter)) { End(); return; }
            if (dt <= 0 || waiter.StateName != "Think" || (waiter.Pos - spot).sqrMagnitude > .09f) return;
            t += dt;
            int turn = 0;
            for (int i = 0; i < glasses.Length; i++)
            {
                if (!glasses[i]) continue;
                float each = Seconds * .9f / count, k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / each - turn));
                var p = Vector3.Lerp(from[i], waiter.body.TraySlot(i), k) + Vector3.up * (.08f * Mathf.Sin(k * Mathf.PI));
                glasses[i].position = p;
                if (t >= turn * each && t < (turn + 1) * each) waiter.body.Fetch(p);
                turn++;
            }
        }

        void OnDestroy() => all.Remove(this);
        void End()
        {
            all.Remove(this);
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }
}
