using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Dans eden müşteri ve kabindeki DJ (#606). Pozu PersonBody kurar, bu ondan sonra çalışıp kendi pozuna götürür; bitince beden eski hâline döner.
    /// Hazır çizilmiş kişide (#767) basan ayak pistin üstünde yerinden kaymaz, DJ'in elleri pikaplara oturur; eski parçalı gövdede yalnız açılar çalışır.
    /// Yalnız görüntüdür, sesini PeopleSounds dinleyip çalar. Zaman duruyorsa son kare olduğu gibi kalır.
    [DefaultExecutionOrder(55)]
    public class DanceMove : MonoBehaviour
    {
        /// Bir vuruş saniyede kaç kez, bir figür kaç saniye sürer, dansa girip çıkmak ne kadar sürer?
        const float Beat = 1.9f, Figure = 5, Blend = .45f;
        /// Figür sayısı: adım, eller havada, twist, işaret.
        public const int Figures = 4;

        struct Pose { public float down; public Vector3 hips, torso, head, shL, shR, elL, elR, legL, legR, knL, knR; }

        Transform hips, torso, head, shL, shR, elL, elR, legL, legR, knL, knR;
        Pose cur; Func<bool> on; float t, share; int first; bool dj, drawn;
        /// Ayak ucunun yere değdiği nokta, dizin kendi ölçüsünde.
        Vector3 toeL, toeR; PersonBody person;

        /// Dansın bedende ne kadar göründüğü, 0-1.
        public float Share => share;

        /// Son karede duyulabilecek bir hareket oldu mu: dansçının ayağı yere bastı, DJ'in eli plağı itti (#649).
        public bool Tapped { get; private set; }

        /// Beden dans etsin. on yanlış dönünce bırakır ve kendini kaldırır.
        public static DanceMove Of(Component body, Func<bool> on, int first = 0, bool dj = false)
        {
            if (!body.TryGetComponent(out DanceMove d))
            {
                d = body.gameObject.AddComponent<DanceMove>();
                var h = d.hips = body.transform.Find("Rig/Hips"); d.torso = h.Find("Torso"); d.head = d.torso.Find("Head");
                d.shL = d.torso.Find("ShL"); d.shR = d.torso.Find("ShR"); d.elL = d.shL.Find("ElL"); d.elR = d.shR.Find("ElR");
                d.legL = h.Find("LegL"); d.legR = h.Find("LegR"); d.knL = d.legL.Find("KnL"); d.knR = d.legR.Find("KnR");
                if (body.GetComponentInChildren<SkinnedMeshRenderer>() is { } skin && skin) { d.drawn = true; d.person = body as PersonBody; (d.toeL, d.toeR) = Toes(skin.sharedMesh); }
                d.first = first; d.dj = dj; d.t = first * 1.7f; // yan yanalar aynı figürü aynı anda yapmasın, vuruşu paylaşsın
                d.cur = d.Target();
            }
            d.on = on;
            return d;
        }

        void OnDestroy() { if (person) person.dancing = false; }
        void LateUpdate() => Step(Sim.Dt);

        public void Step(float dt)
        {
            Tapped = false;
            if (dt <= 0) return;
            int was = Moves;
            t += dt;
            share = MoveTowards(share, on != null && on() ? 1 : 0, dt / Blend);
            if (person) person.dancing = share > 0 && !dj;
            if (share <= 0) { on = null; if (Application.isPlaying) Destroy(this); return; }
            Tapped = Moves != was && share > .5f && (!dj || Push > .5f && Raise < .5f);
            var g = Target(); float k = 1 - Exp(-10 * dt);
            void L(ref Vector3 a, Vector3 b) => a = Vector3.Lerp(a, b, k);
            cur.down = Lerp(cur.down, g.down, k);
            L(ref cur.hips, g.hips); L(ref cur.torso, g.torso); L(ref cur.head, g.head); L(ref cur.shL, g.shL); L(ref cur.shR, g.shR); L(ref cur.elL, g.elL); L(ref cur.elR, g.elR);
            L(ref cur.legL, g.legL); L(ref cur.legR, g.legR); L(ref cur.knL, g.knL); L(ref cur.knR, g.knR);

            float s = SmoothStep(0, 1, share);
            void R(Transform j, Vector3 e) => j.localRotation = Quaternion.Slerp(j.localRotation, Quaternion.Euler(e), s);
            hips.localPosition += Vector3.down * (cur.down * s);
            R(hips, cur.hips); R(torso, cur.torso); R(head, cur.head); R(shL, cur.shL); R(shR, cur.shR); R(elL, cur.elL); R(elR, cur.elR);
            if (drawn && !dj) { float out1 = 16 * Sin(share * PI); shL.localRotation = Quaternion.Euler(0, 0, -out1) * shL.localRotation; shR.localRotation = Quaternion.Euler(0, 0, out1) * shR.localRotation; } // dansa girerken kollar göbeğin yanından dolaşır
            R(legL, cur.legL); R(legR, cur.legR); R(knL, cur.knL); R(knR, cur.knR);
            if (dj) Decks(s); else if (drawn) { Plant(s); person.HoldGlass(); }
        }

        // ---------- ayaklar ----------
        /// Ayağın yerden kesildiği yükseklik, ayakların kalçadan ne kadar açık bastığı, ağırlığın basan ayağa kayması (metre).
        const float FootLift = .045f, Stance = .035f, Weight = .02f;

        /// Kalça pistin üstüne çıkar ve basan ayağa kayar; ayak uçları yerinde kalır, bacak ona göre bükülür.
        void Plant(float s)
        {
            float side = Sin(t * Beat * PI);
            hips.localPosition += new Vector3(side * Weight, Shapes.DancePadTop, 0) * s;
            Foot(legL, knL, toeL, -Stance, Max(0, side)); Foot(legR, knR, toeR, Stance, Max(0, -side));
            void Foot(Transform leg, Transform knee, Vector3 toe, float open, float lift)
            {
                var at = new Vector3(leg.localPosition.x + knee.localPosition.x + toe.x + open, Shapes.DancePadTop + lift * FootLift, toe.z);
                Solve(leg, knee, toe, transform.TransformPoint(at), hips.forward, s);
            }
        }

        static readonly Dictionary<string, (Vector3 left, Vector3 right)> toes = new();
        /// Ayakkabının yere değen yerinin en önü; her kişide bir kez modelden okunur.
        static (Vector3 left, Vector3 right) Toes(Mesh m)
        {
            if (toes.TryGetValue(m.name, out var known)) return known;
            var v = m.vertices; var w = m.boneWeights; var bind = m.bindposes;
            Vector3 Toe(int bone)
            {
                var foot = new List<Vector3>(); float low = float.MaxValue;
                for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == bone && w[i].weight0 > .5f) { var p = bind[bone].MultiplyPoint3x4(v[i]); foot.Add(p); low = Min(low, p.y); }
                if (foot.Count == 0) return new Vector3(0, -.2f, .05f);
                float front = float.MinValue, x = 0; int n = 0;
                foreach (var p in foot) if (p.y < low + .01f) { front = Max(front, p.z); x += p.x; n++; }
                return new Vector3(x / n, low, front - .012f);
            }
            return toes[m.name] = (Toe(9), Toe(10));
        }

        // ---------- DJ'in elleri ----------
        /// Avucun dirsekten uzaklığı; el eşyanın bu kadar üstünde durur.
        static readonly Vector3 Palm = new(0, -.175f, .012f); const float HandUp = .028f;

        /// Sol el pikabın kenarında, ara ara mikserde; sağ el plağı ileri geri iter. Kolunu kaldırırken sağ el serbesttir. Yerler kabinin ölçüsünde, DJ salona baktığı için sağı -x.
        void Decks(float s)
        {
            var booth = transform.parent; if (!booth) return;
            Vector3 Rim(float x, float turn) { var c = Shapes.Platter; float a = turn * Deg2Rad; return new Vector3(x * (c.x + Sin(a) * RimAt), c.y + HandUp, c.z + Cos(a) * RimAt); }
            var left = Vector3.Lerp(Rim(1, -40), Shapes.MixerKnob + Vector3.up * HandUp, SmoothStep(0, 1, Bump(Repeat(t + first, 7), 3, 3.6f, 5.6f, 6.2f)));
            var right = Rim(-1, -40 + Sin(t * Scratch) * Push * 16);
            Solve(shL, elL, Palm, booth.TransformPoint(left), -transform.right - transform.up * .5f, s);
            Solve(shR, elR, Palm, booth.TransformPoint(right), transform.right - transform.up * .5f, s * SmoothStep(0, 1, 1 - Raise));
        }
        /// Elin plağın ortasından uzaklığı.
        const float RimAt = .135f;

        /// İki kemik: alt kemiğin end noktası at'e varır, dirsek ya da diz bend yönüne bükülür.
        static void Solve(Transform upper, Transform lower, Vector3 end, Vector3 at, Vector3 bend, float share)
        {
            Vector3 from = upper.position, mid = lower.position, tip = lower.TransformPoint(end), to = at - from;
            float a = (mid - from).magnitude, b = (tip - mid).magnitude, d = Clamp(to.magnitude, Abs(a - b) + .001f, (a + b) * .999f);
            if (a < 1e-4f || b < 1e-4f || to.sqrMagnitude < 1e-8f) return;
            var way = to.normalized; var out1 = Vector3.ProjectOnPlane(bend, way).normalized;
            float cos = Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1);
            var elbow = way * (cos * a) + out1 * (Sqrt(1 - cos * cos) * a);
            Quaternion u0 = upper.localRotation, l0 = lower.localRotation;
            upper.rotation = Quaternion.FromToRotation(mid - from, elbow) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(lower.TransformPoint(end) - lower.position, way * d - elbow) * lower.rotation;
            if (share < 1) { upper.localRotation = Quaternion.Slerp(u0, upper.localRotation, share); lower.localRotation = Quaternion.Slerp(l0, lower.localRotation, share); }
        }

        static float Bump(float x, float a, float b, float c, float d) => Clamp01(Min((x - a) / (b - a), (d - x) / (d - c)));

        /// DJ'in plak itişi: gidip gelme hızı. Eli plakta mı ve kolu havada mı, 0-1.
        const float Scratch = 9;
        float Push => Bump(Repeat(t, 4), .5f, .8f, 2.2f, 2.6f);
        float Raise => Bump(Repeat(t + first, 11), 5, 5.5f, 8.4f, 9);
        /// Baştan beri kaç hareket: ağırlık her vuruşta öteki ayağa geçer, el her yarım salınışta yön değiştirir.
        int Moves => (int)(dj ? t * Scratch / PI : t * Beat);

        Pose Target()
        {
            float w = t * Beat * PI, side = Sin(w), bob = Abs(Cos(w)); // bir yana bir vuruş
            var o = new Pose();
            if (dj)
            {
                // sol el pikapta, sağ el plağı oynatır; ara ara kolunu kaldırıp salonu coşturur
                float up = Raise, scratch = Sin(t * Scratch) * Push;
                float turn = drawn ? 2 : 5; // elleri plaktayken omuzu geri kaçmasın
                o.down = bob * .015f; o.hips = new Vector3(0, side * turn, side * 2);
                o.torso = new Vector3(Lerp(drawn ? 19 : 13, 3, up), side * turn, side * 3); o.head = new Vector3(4 + bob * 13 - up * 8, side * 14, 0);
                o.shL = new Vector3(-58, 4, -14); o.elL = new Vector3(-22 + bob * 5, 0, 0);
                o.shR = new Vector3(Lerp(-58, -158 + bob * 20, up), scratch * 10 * (1 - up), 14); o.elR = new Vector3(Lerp(-22 + scratch * 9, -16 - bob * 22, up), 0, 0);
                return o;
            }
            // dizler vuruşta kırılır: kalça iner, ayaklar yerde kalır; ağırlık bir ayaktan ötekine geçer
            float bend = 12 + bob * 16, liftL = Max(0, side) * 20, liftR = Max(0, -side) * 20;
            o.down = .4f * (1 - Cos(bend * Deg2Rad)); o.hips = new Vector3(0, side * 8, side * 5);
            o.legL = new Vector3(-bend - liftL, 0, -7); o.legR = new Vector3(-bend - liftR, 0, 7); o.knL = new Vector3(bend * 2 + liftL * 2, 0, 0); o.knR = new Vector3(bend * 2 + liftR * 2, 0, 0);
            o.torso = new Vector3(4, -side * 8, -side * 6); o.head = new Vector3(bob * 9 - 3, side * 10, side * 5);
            float open = drawn ? 12 : 0; // iri gövdeye ve geniş şapkaya değmesin
            switch ((first + (int)(t / Figure)) % Figures)
            {
                case 0: // adım: dirsekler bükük, kollar ters yönde sallanır
                    o.shL = new Vector3(-22 + side * 26, 0, -20 - open); o.shR = new Vector3(-22 - side * 26, 0, 20 + open); o.elL.x = o.elR.x = -82; break;
                case 1: // eller havada
                    o.shL = new Vector3(-150 + bob * 16, 0, -20 - open + side * 12); o.shR = new Vector3(-150 + bob * 16, 0, 20 + open + side * 12); o.elL.x = o.elR.x = -22 - bob * 26; o.head.x -= 9; break;
                case 2: // twist: kalça bir yana, omuzlar öteki yana
                    o.hips.y = side * 26; o.torso.y = -side * 40; o.shL = new Vector3(-36, 0, -30); o.shR = new Vector3(-36, 0, 30); o.elL.x = o.elR.x = -74; break;
                default: // bir kol yukarıyı gösterir, öteki belde; dört vuruşta bir değişir
                    bool right = Repeat(t * Beat, 8) < 4; var high = new Vector3(-138 + bob * 22, 0, 30); var rest = new Vector3(14, 0, 38);
                    (o.shR, o.elR) = right ? (high, new Vector3(-8, 0, 0)) : (rest, new Vector3(-88, 0, 0));
                    var (a, e) = right ? (rest, -88f) : (high, -8f); (o.shL, o.elL) = (new Vector3(a.x, 0, -a.z), new Vector3(e, 0, 0));
                    o.torso.z += right ? -6 : 6; break;
            }
            return o;
        }
    }
}
