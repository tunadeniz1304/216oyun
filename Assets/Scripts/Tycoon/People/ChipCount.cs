using UnityEngine;

namespace Casino.Tycoon
{
    /// Gece biterken muhasebeci kasa odasındaki masanın başına geçer, dökülmüş fişleri sayıp dizer (#1002). Muhasebeci yoksa kapılar kapanınca kasiyer gelir.
    /// Sayım odası varsa orada fiş yerine kasalardaki para sayılır (#1004, CashCount).
    /// Yalnız görüntüdür: kimsenin işi ve hesabı değişmez. Sabah masa boştur.
    public class ChipCount : MonoBehaviour
    {
        /// Kapanıştan kaç saniye önce başlar; F1 denemesi ne kadar sürer.
        public const float Early = 14, TrialSeconds = 18;
        public const int Stacks = 14;
        const float PerStack = .85f, Tall = .11f, Radius = .026f, Apart = .064f, Front = -.433f, Hurry = 1.6f;
        /// Taburenin üstü ve yeri (Shapes.CountingTable), masanın üstü.
        static readonly Vector3 Stool = new(.02f, .49f, -.44f);
        const float Top = .741f;
        static readonly Pal[] colours = { Pal.Red, Pal.Blue, Pal.GreenDark, Pal.Black };

        static ChipCount now;
        /// Şu an sayan kişi, yoksa null.
        public static Agent Who => now ? now.who : null;
        /// Dizilmiş yığınlar.
        public static int Done => now ? Mathf.Clamp((int)(now.counted / PerStack), 0, Stacks) : 0;
        /// Masanın başında, saymaya başladı mı?
        public static bool Counting => now && now.There;

        /// Sayım odasındaki para, yoksa null.
        public static CashCount Money => now ? now.money : null;

        Agent who;
        CashCount money;
        Vector2 spot;
        Vector3 table;
        Transform heap;
        readonly Transform[] stacks = new Transform[Stacks];
        float counted, trial = float.MaxValue;
        int night;

        /// Sayacak kişiyi masaya çağırır. Oda, masa ya da kişi yoksa false.
        public static bool Begin(bool trial = false)
        {
            if (now) return true;
            var g = Game.I; var w = World.I;
            if (g == null || g.Phase is not (Phase.Night or Phase.Closing) || g.Skipping || !w || !w.room || !Crowd.I) return false;
            bool cash = CountRoom.Works; var kind = cash ? RoomKind.CountRoom : RoomKind.Vault;
            if (w.data.rooms.Find(z => z.Is(kind)) is not { } zone || Rooms.Unfinished(zone) || Building.IsFlooded(kind) || (cash ? RoomFixtures.CountDesk(zone) : RoomFixtures.CountingTable(zone)) is not { } t) return false;
            var at = new Vector2(t.xMax + .25f, t.center.y);
            if (!w.nav.Nearest(at, 1, out var spot, Mathf.Max(1, w.nav.Region(Crowd.I.DoorInside))) || !HallPlan.Of(zone).Contains(spot)) return false;
            var a = StaffFloor.Nearest(Role.Accountant, spot);
            if (!a && g.Phase == Phase.Closing) a = StaffFloor.Nearest(Role.Cashier, spot); // gece boyunca bankosunda çalışır
            if (!a) return false;

            var o = new GameObject("ChipCount");
            o.transform.SetParent(w.room.transform, false);
            o.transform.SetPositionAndRotation(new Vector3(t.xMin, 0, t.center.y), Quaternion.Euler(0, 270, 0));
            now = o.AddComponent<ChipCount>();
            now.Set(a, spot, new Vector3(t.center.x, 0, t.center.y), cash ? RoomFixtures.CashBelt(zone) : null);
            (now.night, now.trial) = (g.Night, trial ? TrialSeconds : float.MaxValue);
            return true;
        }

        void Set(Agent a, Vector2 at, Vector3 face, Rect? belt)
        {
            (who, spot, table) = (a, at, face);
            if (belt is { } b) money = new CashCount(transform, b);
            else Chips();
            Pose(0);
            Release();
            if (who.worker.Role == Role.Cashier) who.hurry = Hurry;
        }

        void Chips()
        {
            for (int i = 0; i < Stacks; i++)
            {
                var k = new MeshKit();
                for (int n = 0; n < 5; n++) k.Cylinder(new Vector3(0, n * Tall / 5, 0), Radius, Tall / 5 - .002f, n == 2 ? Pal.White : colours[i % colours.Length], 12, .002f);
                stacks[i] = Mats.Spawn("Stack", k, transform, new Vector3((i - (Stacks - 1) / 2f) * Apart, Top, Front), false).transform;
            }
            heap = Mats.Spawn("Heap", Loose(), transform, Stool, false).transform;
        }

        /// Taburedeki kutuda sayılmayı bekleyen fişler.
        static MeshKit Loose()
        {
            var k = new MeshKit();
            for (int i = 0; i < 34; i++)
            {
                float turn = i * 2.4f, far = .1f * Mathf.Sqrt(1 - i / 34f);
                k.Push(new Vector3(Mathf.Cos(turn) * far, i * .0026f, Mathf.Sin(turn) * far), Quaternion.Euler(i * 7 % 24 - 12, 0, i * 11 % 24 - 12));
                k.Cylinder(Vector3.zero, Radius, .01f, i % 6 == 5 ? Pal.White : colours[i % colours.Length], 12, .002f);
                k.Pop();
            }
            return k;
        }

        /// Yerinden kalkıp yeniden karar versin.
        void Release()
        {
            if (who.seat != null) { who.seat.user = null; who.LoseSeat(); }
            else who.Halt(Act.Idle, 0);
        }

        /// a sayacaksa masaya gider ya da masada sayar. false: a'nın işi değil.
        internal static bool Decide(Agent a)
        {
            if (!now || now.who != a) return false;
            var face = now.table;
            if (!a.StandAt(now.spot, Act.Note, 2, face)) a.Halt(Act.Idle, 1);
            return true;
        }

        bool There => who && who.StateName == "Think" && who.body.act == Act.Note && (who.Pos - spot).sqrMagnitude < .04f;

        void Update() => Step(Sim.Dt);

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            var g = Game.I;
            if (g == null || g.Night != night || g.Phase is not (Phase.Night or Phase.Closing or Phase.Report) || !who || who.wantsOut) { End(); return; }
            if (dt <= 0) return;
            if (There) counted += dt;
            if ((trial -= dt) <= 0) { End(); return; }
            Pose(dt);
        }

        void Pose(float dt)
        {
            if (money != null) { money.Pose(dt, Mathf.Clamp01(counted / (Stacks * PerStack)), There); return; }
            for (int i = 0; i < Stacks; i++)
            {
                float k = Mathf.Clamp01(counted / PerStack - i) * (.55f + i * 5 % 4 * .15f);
                stacks[i].gameObject.SetActive(k > 0);
                stacks[i].localScale = new Vector3(1, Mathf.Max(.01f, k), 1);
            }
            float left = 1 - Mathf.Clamp01(counted / (Stacks * PerStack));
            heap.gameObject.SetActive(left > 0);
            heap.localScale = new Vector3(.4f + .6f * left, Mathf.Max(.05f, left), .4f + .6f * left);
        }

        void End()
        {
            if (now == this) now = null;
            if (who) { who.hurry = 1; if (!who.wantsOut) who.Halt(Act.Idle, 0); }
            who = null;
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        void OnDestroy()
        {
            if (now == this) now = null;
            foreach (var f in GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh) { if (Application.isPlaying) Destroy(f.sharedMesh); else DestroyImmediate(f.sharedMesh); }
        }
    }
}
