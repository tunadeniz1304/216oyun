using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    public enum Act { Idle, Walk, Sit, PlayTable, PlaySlot, Drink, Deal, Tend, Piano, Sing, Cheer, Look, Serve, Note, Fight, Sad, Repair, Sweep, Door }

    /// Eklemli gövde ve prosedürel animasyon. Her kare hedef pozu hesaplar ve ona yumuşakça geçer.
    public class PersonBody : MonoBehaviour
    {
        public Look look; public Act act; public float walkSpeed; public Vector3? lookAt; public float seatHeight = .45f;
        Transform rig, hips, torso, head, shL, shR, elL, elR, legL, legR, knL, knR, tray, broom, wrench; float working; float phase, t, seed; float leanVel;
        struct Pose { public float y, z; public Vector3 hips, torso, head, shL, shR, elL, elR, legL, legR, knL, knR; }
        Pose cur;

        public void Init(Look l)
        {
            look = l; seed = Random.value * 100; string tone = $"{l.role}{l.skin}{l.hair}{l.style}{l.top}{l.bottom}{l.accent}{l.shoe}{l.jacket}{l.skirt}{l.sleeves}{l.beard}{l.glasses}{l.mustache}{l.hat}{(int)l.wear}{l.trim}";
            Transform J(string n, Transform p, Vector3 at) { var g = new GameObject(n).transform; g.SetParent(p, false); g.localPosition = at; return g; }
            void Skin(Transform j, string part, System.Action<MeshKit> make) { var (m, s) = PersonMesh.Get(part + tone, make); Mats.Spawn(part, m, s, j); }
            rig = J("Rig", transform, Vector3.zero); hips = J("Hips", rig, new Vector3(0, .42f, 0)); torso = J("Torso", hips, Vector3.zero); head = J("Head", torso, new Vector3(0, .4f, 0));
            shL = J("ShL", torso, new Vector3(-.158f, .3f, 0)); shR = J("ShR", torso, new Vector3(.158f, .3f, 0)); elL = J("ElL", shL, new Vector3(0, -.155f, 0)); elR = J("ElR", shR, new Vector3(0, -.155f, 0));
            legL = J("LegL", hips, new Vector3(-.07f, -.01f, 0)); legR = J("LegR", hips, new Vector3(.07f, -.01f, 0)); knL = J("KnL", legL, new Vector3(0, -.2f, 0)); knR = J("KnR", legR, new Vector3(0, -.2f, 0));
            Skin(torso, "torso", k => PersonMesh.Torso(k, l)); Skin(head, "head", k => PersonMesh.Head(k, l)); Skin(shL, "uarm", k => PersonMesh.UpperArm(k, l)); Skin(shR, "uarm", k => PersonMesh.UpperArm(k, l)); Skin(elL, "farm", k => PersonMesh.Forearm(k, l)); Skin(elR, "farm", k => PersonMesh.Forearm(k, l));
            Skin(legL, "thigh", k => PersonMesh.Thigh(k, l)); Skin(legR, "thigh", k => PersonMesh.Thigh(k, l)); Skin(knL, "shin", k => PersonMesh.Shin(k, l)); Skin(knR, "shin", k => PersonMesh.Shin(k, l));
            if (l.role == Role.Waiter) { var (m, s) = PersonMesh.Get("tray", PersonMesh.Tray); tray = Mats.Spawn("Tray", m, s, transform).transform; }
            if (l.role == Role.Inspector) { var (m, s) = PersonMesh.Get("notebook", PersonMesh.Notebook); tray = Mats.Spawn("Notebook", m, s, transform).transform; }
            if (l.Has(Wear.Card)) { var (m, s) = PersonMesh.Get("card", PersonMesh.SleeveCard); Mats.Spawn("Card", m, s, elR); }
            switch (l.held)
            {
                case Held.Broom: { var (m, s) = PersonMesh.Get("broom", PersonMesh.Broom); broom = Mats.Spawn("Broom", m, s, transform).transform; break; }
                case Held.Toolbox: { var (m, s) = PersonMesh.Get("toolbox", PersonMesh.Toolbox); tray = Mats.Spawn("Toolbox", m, s, transform).transform; (m, s) = PersonMesh.Get("wrench", PersonMesh.Wrench); wrench = Mats.Spawn("Wrench", m, s, elR, new Vector3(0, -.17f, .02f)).transform; wrench.gameObject.SetActive(false); break; }
                case Held.Ledger: { var (m, s) = PersonMesh.Get("notebook", PersonMesh.Notebook); tray = Mats.Spawn("Ledger", m, s, transform).transform; break; }
                case Held.Clipboard: { var (m, s) = PersonMesh.Get("clipboard", PersonMesh.Clipboard); tray = Mats.Spawn("Clipboard", m, s, transform).transform; break; }
            }
            cur = Target(); t = seed;
        }

        static float Bump(float x, float a, float b, float c, float d) => Clamp01(Min((x - a) / (b - a), (d - x) / (d - c)));

        Pose Target()
        {
            var o = new Pose(); var s = World.I.data.people; float br = Sin(t * 2.1f + seed), slow = Sin(t * .6f + seed * 3), cyc = Repeat(t + seed, 1000);
            o.torso = new Vector3(br * .8f, slow * 2, 0); o.head = new Vector3(-br * 1.2f, slow * 9, slow * 1.5f); o.shL = new Vector3(2 + br, 0, -7); o.shR = new Vector3(2 + br, 0, 7); o.elL = o.elR = new Vector3(-10, 0, 0);
            bool sit = act is Act.Sit or Act.PlaySlot or Act.Drink or Act.Piano || (act is Act.Cheer or Act.PlayTable && seated);
            if (sit) { o.y = seatHeight + .07f - .42f; o.legL = new Vector3(-84, -7, 0); o.legR = new Vector3(-84, 7, 0); o.knL = new Vector3(78 + slow * 4, 0, 0); o.knR = new Vector3(78 - slow * 5, 0, 0); o.z = -.02f; }
            switch (act)
            {
                case Act.Walk or Act.Serve:
                    {
                        float k = Clamp01(walkSpeed / 1.1f + .25f), sn = Sin(phase), cs = Cos(phase), A = 30 * k; o.legL.x = -sn * A; o.legR.x = sn * A; o.knL.x = 6 + Max(0, cs) * 46 * k; o.knR.x = 6 + Max(0, -cs) * 46 * k;
                        o.y = (Abs(cs) * .034f - .008f) * s.bounce * k; o.hips = new Vector3(0, sn * 5, cs * 2.2f * s.bounce); o.torso = new Vector3(4 + leanVel, -sn * 7 * s.arms, -cs * 2.4f * s.bounce); o.head = new Vector3(-3, sn * 3, cs * 1.2f);
                        o.shL = new Vector3(sn * 30 * s.arms * k, 0, -8); o.shR = new Vector3(-sn * 30 * s.arms * k, 0, 8); o.elL.x = -18 - Max(0, -sn) * 22 * s.arms; o.elR.x = -18 - Max(0, sn) * 22 * s.arms; break;
                    }
                case Act.Sit: { float g = Bump(Repeat(cyc, 9), 5, 5.6f, 7.6f, 8.2f); o.shL.x = -28; o.shR.x = -28 - g * 40; o.elL.x = -38; o.elR.x = -38 - g * 50; o.torso.x -= 3; o.head.y = Sin(t * .45f + seed) * 28; break; }
                case Act.PlayTable: { float g = Bump(Repeat(cyc, 6.5f), 0, .5f, 1.1f, 1.7f), h = Bump(Repeat(cyc + 3, 8), 0, .4f, 2, 2.6f); o.torso.x = 7 + g * 11; o.shL.x = -46; o.elL.x = -46; o.shR.x = Lerp(-46, -88, g); o.elR.x = Lerp(-46, -8, g); o.shR.y = -8 * g; o.head = new Vector3(10 + g * 4, slow * 12, 0); if (h > 0) { o.shL.x = Lerp(o.shL.x, -60, h); o.elL.x = Lerp(o.elL.x, -118, h); } break; }
                case Act.PlaySlot: { float g = Bump(Repeat(cyc, 4.6f), 0, .35f, .6f, 1.05f), b = Bump(Repeat(cyc, 4.6f), 1.8f, 2, 2.1f, 2.3f) + Bump(Repeat(cyc, 4.6f), 2.6f, 2.8f, 2.9f, 3.1f); o.torso = new Vector3(5 + g * 5, g * 12, 0); o.shR = new Vector3(Lerp(-42, -128 + 60 * Bump(Repeat(cyc, 4.6f), .35f, .6f, .6f, 1.1f), g), 0, 12 * g + 6); o.elR.x = Lerp(-40, -6, g); o.shL.x = -52 - b * 8; o.elL.x = -34 + b * 14; o.head = new Vector3(1 + slow * 3, 0, 0); break; }
                case Act.Drink: { float g = Bump(Repeat(cyc, 7), 0, .7f, 1.7f, 2.3f); o.torso.x = 6 - g * 6; o.shL.x = -42; o.elL.x = -56; o.shR.x = Lerp(-44, -66, g); o.elR.x = Lerp(-50, -122, g); o.head = new Vector3(4 - g * 16, slow * 24 * (1 - g), 0); break; }
                case Act.Deal: { float p = Repeat(cyc, 5.5f), g = Bump(p, 0, .25f, .4f, .7f) + Bump(p, .8f, 1.05f, 1.2f, 1.5f) + Bump(p, 1.6f, 1.85f, 2, 2.3f), side = p < .75f ? -1 : p < 1.55f ? 0 : 1; o.torso = new Vector3(9 + g * 6, side * 12 * g, 0); o.shL.x = -46; o.elL.x = -52; o.shR = new Vector3(Lerp(-44, -80, g), side * 18 * g, 5); o.elR.x = Lerp(-60, -10, g); o.head = new Vector3(12, side * 16 * g + slow * 6, 0); break; }
                case Act.Tend: { float g = Sin(t * 7) * Bump(Repeat(cyc, 8), 1, 1.5f, 4, 4.6f); o.torso.x = 6; o.shL.x = -48; o.elL.x = -60; o.shR = new Vector3(-46 + g * 5, g * 16, 5); o.elR.x = -58 + g * 10; o.head = new Vector3(9, slow * 16, 0); break; }
                case Act.Piano: { float a = Sin(t * 8.3f), b = Sin(t * 6.1f + 1); o.torso = new Vector3(6 + slow * 3, slow * 6, slow * 3); o.shL = new Vector3(-48 + a * 6, slow * -12, -6); o.shR = new Vector3(-48 + b * 6, slow * 12, 6); o.elL.x = -40 - a * 10; o.elR.x = -40 - b * 10; o.head = new Vector3(6 + Sin(t * 4) * 5, slow * 10, slow * 6); break; }
                case Act.Sing: { float g = .5f + .5f * Sin(t * .9f); o.torso = new Vector3(-2, Sin(t * 1.6f) * 8, Sin(t * 1.6f) * 4); o.shR = new Vector3(-78, -20, 0); o.elR.x = -92; o.shL = new Vector3(-40 * g, 0, -20 - 46 * g); o.elL.x = -20; o.head = new Vector3(-8 + Sin(t * 3.2f) * 4, Sin(t * .8f) * 14, 0); o.hips.y = Sin(t * 1.6f) * 7; o.y = Abs(Sin(t * 1.6f)) * -.012f; break; }
                case Act.Cheer: { float j = Abs(Sin(t * 9)); o.y += j * (seated ? .02f : .06f); o.shL = new Vector3(-162 + j * 16, 0, -14); o.shR = new Vector3(-162 + j * 16, 0, 14); o.elL.x = o.elR.x = -18; o.head.x = -12; break; }
                case Act.Look: { float g = Bump(Repeat(cyc, 8), 2, 2.6f, 5, 5.6f); o.head.y = Sin(t * .5f + seed) * 40; o.shR.x = Lerp(2, -58, g); o.elR.x = Lerp(-10, -112, g); break; }
            }
            if (act == Act.Repair)
            {
                float g = Sin(t * 6) * Bump(Repeat(cyc, 5), 0, .3f, 3.4f, 3.8f); o.y = -.165f; o.legL = new Vector3(-86, -8, 0); o.knL.x = 86; o.legR = new Vector3(4, 6, 0); o.knR.x = 88; o.torso = new Vector3(20, g * 3, 0); o.head = new Vector3(4 + slow * 4, slow * 8, slow * 6);
                o.shR = new Vector3(-58 + g * 12, -10, 4); o.elR.x = -34 - g * 12; o.shL = new Vector3(-62, 12, -4); o.elL.x = -26;
            }
            if (act == Act.Sweep) { float g = Sin(t * 3.4f); o.torso = new Vector3(13, g * 9, 0); o.hips.y = g * 4; o.head = new Vector3(14, g * -6 + slow * 6, 0); o.shR = new Vector3(-34, -35 + g * 6, 2); o.elR.x = -34; o.shL = new Vector3(-58, 42 - g * 4, 0); o.elL.x = -62; o.legL.x = -9; o.legR.x = 9; o.knR.x = 5; }
            else if (broom && act is not Act.Cheer) { o.shR = new Vector3(-14, 0, 24); o.elR.x = -34; }
            if (act == Act.Door || look.role == Role.Doorman && act is Act.Idle or Act.Look && look.role == Role.Doorman)
            {
                float g = Bump(Repeat(cyc, 11), 7, 7.6f, 8.8f, 9.4f); o.torso = new Vector3(br * .8f + g * 7, g * 10, 0); o.head = new Vector3(g * 8, (1 - g) * Sin(t * .5f + seed) * 26, 0); o.shL = new Vector3(-20, 26, 2); o.elL.x = -62; o.shR = new Vector3(Lerp(-20, -48, g), Lerp(-26, 34, g), Lerp(-2, 22, g)); o.elR.x = Lerp(-62, -22, g);
            }
            if (act == Act.Sad) { o.head = new Vector3(26, slow * 6, 0); o.torso.x = 12; o.shL.x = seated ? -30 : 4; o.shR.x = seated ? -30 : 4; }
            if (act == Act.Fight) { float a = Bump(Repeat(cyc, .9f), 0, .12f, .2f, .4f), b = Bump(Repeat(cyc + .45f, .9f), 0, .12f, .2f, .4f); o.torso = new Vector3(8 + a * 8 + b * 8, (b - a) * 16, 0); o.shL = new Vector3(Lerp(-58, -96, a), 8, 0); o.shR = new Vector3(Lerp(-58, -96, b), -8, 0); o.elL.x = Lerp(-104, -8, a); o.elR.x = Lerp(-104, -8, b); o.legL.x = -14; o.legR.x = 14; o.y = Abs(Sin(t * 7)) * .02f; }
            if (look.role == Role.Inspector) { o.shL = new Vector3(-38, 14, -4); o.elL = new Vector3(-74, 0, 0); if (act == Act.Note) { o.shR = new Vector3(-46, -26 + Sin(t * 11) * 4, 0); o.elR = new Vector3(-72 + Sin(t * 13) * 5, 0, 0); float u = Bump(Repeat(cyc, 3.4f), 1.6f, 1.9f, 2.8f, 3.1f); o.head = new Vector3(Lerp(24, 2, u), Lerp(-6, slow * 26, u), 0); } }
            if (look.held is Held.Ledger or Held.Clipboard && act is not Act.Cheer) { o.shL = new Vector3(-38, 14, -4); o.elL = new Vector3(-74, 0, 0); if (act is Act.Idle or Act.Note) { float u = Bump(Repeat(cyc, 7), 3.6f, 4, 6.2f, 6.6f); o.shR = new Vector3(Lerp(-46, 2, u), Lerp(-26 + Sin(t * 11) * 4, 0, u), 4 * u); o.elR.x = Lerp(-72 + Sin(t * 13) * 5, -10, u); o.head = new Vector3(Lerp(22, 0, u), Lerp(-6, slow * 26, u), 0); } }
            if (look.held == Held.Toolbox && act is Act.Walk) { o.shL = new Vector3(3, 0, -9); o.elL.x = -4; }
            if (look.Has(Wear.Belly)) { o.shL.z -= 9; o.shR.z += 9; }
            if (look.role == Role.Waiter && act is not Act.Cheer) { o.shL = new Vector3(-34, 0, -10); o.elL = new Vector3(-62, 0, 0); if (act == Act.Serve) { } }
            if ((look.role == Role.Guard || look.Has(Wear.Earpiece)) && act is Act.Idle or Act.Look && (look.role == Role.Guard || look.Has(Wear.Earpiece))) { o.shL = new Vector3(18, 0, -14); o.shR = new Vector3(18, 0, 14); o.elL = new Vector3(-38, 0, 46); o.elR = new Vector3(-38, 0, -46); }
            return o;
        }
        public bool seated;

        /// Süpürge ve alet çantası: yürürken elde taşınır, iş yaparken yere değer.
        void Tools(float k)
        {
            if (!broom && !wrench) return; working = Lerp(working, act is Act.Sweep or Act.Repair ? 1 : 0, k);
            if (broom)
            {
                var hand = transform.InverseTransformPoint(elR.TransformPoint(new Vector3(0, -.16f, .01f))); var foot = Vector3.Lerp(new Vector3(hand.x, .04f, hand.z), new Vector3(Sin(t * 3.4f) * .15f, .005f, .46f), working);
                broom.localPosition = foot; broom.localRotation = Quaternion.FromToRotation(Vector3.up, hand - foot);
            }
            if (wrench) { wrench.gameObject.SetActive(act == Act.Repair); tray.localPosition = Vector3.Lerp(tray.localPosition, new Vector3(-.34f, .15f, .12f), working); }
        }

        /// Yürüyüş fazı gerçek adım boyuna bağlıdır; ayaklar yerde kaymaz.
        public void Step(float distance, float accel) { var s = World.I.data.people; phase += distance / (.42f * transform.lossyScale.y) * PI * s.step; leanVel = Lerp(leanVel, Clamp(accel * 3, -5, 7), .1f); }

        void LateUpdate()
        {
            float dt = Sim.Dt; t += dt; var g = Target(); float k = 1 - Exp(-(act == Act.Walk ? 18 : 9) * Max(dt, 0)); if (dt <= 0) return;
            cur.y = Lerp(cur.y, g.y, k); cur.z = Lerp(cur.z, g.z, k); void L(ref Vector3 a, Vector3 b) => a = Vector3.Lerp(a, b, k);
            L(ref cur.hips, g.hips); L(ref cur.torso, g.torso); L(ref cur.head, g.head); L(ref cur.shL, g.shL); L(ref cur.shR, g.shR); L(ref cur.elL, g.elL); L(ref cur.elR, g.elR); L(ref cur.legL, g.legL); L(ref cur.legR, g.legR); L(ref cur.knL, g.knL); L(ref cur.knR, g.knR);
            hips.localPosition = new Vector3(0, .42f + cur.y, cur.z); hips.localEulerAngles = cur.hips; torso.localEulerAngles = cur.torso; head.localEulerAngles = cur.head; shL.localEulerAngles = cur.shL; shR.localEulerAngles = cur.shR; elL.localEulerAngles = cur.elL; elR.localEulerAngles = cur.elR; legL.localEulerAngles = cur.legL; legR.localEulerAngles = cur.legR; knL.localEulerAngles = cur.knL; knR.localEulerAngles = cur.knR;
            head.localScale = Vector3.one * World.I.data.people.head; if (tray) { tray.position = elL.TransformPoint(look.role == Role.Inspector || look.held is Held.Ledger or Held.Clipboard ? new Vector3(.03f, -.2f, .02f) : look.held == Held.Toolbox ? new Vector3(0, -.17f, 0) : new Vector3(0, -.19f, .03f)); tray.rotation = transform.rotation; }
            Tools(k);
        }
    }
}
