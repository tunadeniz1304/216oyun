using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    public enum Act { Idle, Walk, Sit, PlayTable, PlaySlot, Drink, Deal, Tend, Piano, Sing, Cheer, Look, Serve, Note, Fight, Sad, Fix, Sweep, Post }

    /// Eklemli gövde ve prosedürel animasyon. Her kare hedef pozu hesaplar ve ona yumuşakça geçer.
    public partial class PersonBody : MonoBehaviour
    {
        public Look look; public Act act; public float walkSpeed; public Vector3? lookAt; public float seatHeight = .45f;
        /// Yürürken iki eliyle önünde kasa taşır (#1007).
        public bool carries;
        /// Kurşunlama sırasında yere kapaklanır (#1262).
        public bool duck;
        /// Ara sahne oyuncusu: oyun dururken de hareket eder.
        public bool real;
        internal Transform torso, head; Transform rig, hips, shL, shR, elL, elR, legL, legR, knL, knR, tray; float phase, t, seed; float leanVel;
        MeshFilter headFilter; MeshRenderer headRenderer; MoodFace shownFace;
        /// Şu an baştaki yüz ifadesi.
        public MoodFace CurrentFace => shownFace;
        struct Pose { public float y, z; public Vector3 hips, torso, head, shL, shR, elL, elR, legL, legR, knL, knR; }
        Pose cur;

        /// Gövde tipinin ölçüleri: gövde, kol ile bacak, baş. Yalnız modeller ölçeklenir, eklemler değil:
        /// kıyafet, takı ve şapka gövdeyle birlikte genişler; boy, oturuş ve elin uzandığı yer aynı kalır.
        /// House Edge kalabalığında baş %10-15 daha küçüktür.
        static (Vector3 trunk, Vector3 limb, Vector3 head) Shape(Build b) => b switch
        {
            Build.Thin => (new(.76f, 1, .8f), new(.78f, 1, .78f), new(.84f, .88f, .84f)),
            Build.Normal => (Vector3.one, Vector3.one, new(.87f, .88f, .87f)),
            Build.Wide => (new(1.3f, 1, 1.38f), new(1.22f, 1, 1.22f), new(.90f, .86f, .90f)),
            _ => (Vector3.one, Vector3.one, Vector3.one)
        };

        public void Init(Look l)
        {
            if (PersonCast.On) l.figure = PersonCast.Join(l); else l.figure = null;
            look = l; var (trunk, limb, skull) = Shape(l.build); float wide = trunk.x; seed = Random.value * 100; string tone = l.Key; shownFace = MoodFace.Neutral;
            Transform J(string n, Transform p, Vector3 at) { var g = new GameObject(n).transform; g.SetParent(p, false); g.localPosition = at; return g; }
            GameObject Skin(Transform j, string part, System.Action<MeshKit> make, Vector3 size) { var (m, s) = PersonMesh.Get(part + tone, make); var go = Mats.Spawn(part, m, s, j); go.transform.localScale = size; return go; }
            rig = J("Rig", transform, Vector3.zero); hips = J("Hips", rig, new Vector3(0, .42f, 0)); torso = J("Torso", hips, Vector3.zero); head = J("Head", torso, new Vector3(0, .4f, 0));
            shL = J("ShL", torso, new Vector3(-.158f * wide, .3f, 0)); shR = J("ShR", torso, new Vector3(.158f * wide, .3f, 0)); elL = J("ElL", shL, new Vector3(0, -.155f, 0)); elR = J("ElR", shR, new Vector3(0, -.155f, 0));
            legL = J("LegL", hips, new Vector3(-.07f * wide, -.01f, 0)); legR = J("LegR", hips, new Vector3(.07f * wide, -.01f, 0)); knL = J("KnL", legL, new Vector3(0, -.2f, 0)); knR = J("KnR", legR, new Vector3(0, -.2f, 0));
            if (l.figure != null && PersonFigure.Get(l.figure) is { } drawn) WearFigure(drawn); else BuildParts();
            if (l.role == Role.Waiter && GameMode.HouseEdge) MakeTray(); else if (l.role == Role.Waiter) { var (m, s) = PersonMesh.Get("tray", PersonMesh.Tray); tray = Mats.Spawn("Tray", m, s, transform).transform; }
            if (l.role == Role.Inspector) { var (m, s) = PersonMesh.Get("notebook", PersonMesh.Notebook); tray = Mats.Spawn("Notebook", m, s, transform).transform; }
            if (l.role == Role.Janitor) Hold("Broom", PersonMesh.Broom);
            if (l.role == Role.Technician) Hold("Wrench", PersonMesh.Wrench);
            if (l.role == Role.Accountant) Hold("Ledger", PersonMesh.Ledger);
            if (l.Has(Gear.SleeveCard)) { var (m, s) = PersonMesh.Get("card", PersonMesh.SleeveCard); Mats.Spawn("Card", m, s, elL).transform.localScale = limb; }
            cur = Target(); t = seed; Tycoon.Branding.Badge(this);

            void BuildParts()
            {
                Skin(torso, "torso", k => PersonMesh.Torso(k, l), trunk);
                var hgo = Skin(head, "head", k => PersonMesh.Head(k, l, MoodFace.Neutral), skull);
                headFilter = hgo.GetComponent<MeshFilter>(); headRenderer = hgo.GetComponent<MeshRenderer>();
                Skin(shL, "uarm", k => PersonMesh.UpperArm(k, l), limb); Skin(shR, "uarm", k => PersonMesh.UpperArm(k, l), limb); Skin(elL, "farm", k => PersonMesh.Forearm(k, l), limb); Skin(elR, "farm", k => PersonMesh.Forearm(k, l), limb);
                Skin(legL, "thigh", k => PersonMesh.Thigh(k, l), limb); Skin(legR, "thigh", k => PersonMesh.Thigh(k, l), limb); Skin(knL, "shin", k => PersonMesh.Shin(k, l), limb); Skin(knR, "shin", k => PersonMesh.Shin(k, l), limb);
            }
        }

        PersonFigure figure; SkinnedMeshRenderer drawnSkin;
        /// Hazır çizilmiş kişi: parçaların yerine tek model, aynı eklemler ve aynı hareketler.
        void WearFigure(PersonFigure drawn)
        {
            figure = drawn;
            drawnSkin = drawn.Wear(rig, new[] { hips, torso, head, shL, shR, elL, elR, legL, legR, knL, knR }, new[] { -1, 0, 1, 1, 1, 3, 4, 0, 0, 7, 8 });
            if (look.Has(Gear.Earpiece)) { var (m, s) = PersonMesh.Get("figure earpiece", PersonMesh.FigureEarpiece); Mats.Spawn("Earpiece", m, s, head); }
        }
        /// Göğüsteki rozetin öne kayması: hazır çizilmiş kişinin göğsü kendi ölçüsündedir.
        public float ChestShift => figure == null ? 0 : figure.Front(-.07f, .222f) - .098f;
        /// Berenin yeri ve ölçüsü, başın eklemine göre (#918).
        internal (Vector3 at, Vector3 size) HatFit => figure == null ? (new Vector3(0, .27f, 0), new Vector3(.236f, .2f, .236f)) : figure.HatFit();
        /// Bacağı oyunun kalçasından uzunsa ayakta o kadar yükselir; otururken koltuktaki yeri değişmez.
        float FigureLift(in Pose p) => figure == null ? 0 : (Boxing || Staggering || Parting || retreat >= 0) ? figure.joints[0].y - HipHeight : (figure.joints[0].y - HipHeight + standLift) * (1 - Clamp01(-(p.legL.x + p.legR.x) / 168));
        void OnDestroy() { if (figure != null) PersonCast.Leave(look.figure); }

        /// Elde taşınan eşya; yeri her karede PlaceItem ile ele göre ayarlanır.
        void Hold(string name, System.Action<MeshKit> make) { var (m, s) = PersonMesh.Get(name, make); tray = Mats.Spawn(name, m, s, transform).transform; }

        void PlaceItem()
        {
            if (!tray) return;
            var hand = new Vector3(0, -.16f, .006f);
            switch (look.role)
            {
                case Role.Janitor when act == Act.Sweep: SweepBroom(hand); break;
                case Role.Janitor when figure != null && GameMode.HouseEdge && (act is Act.Idle or Act.Look):
                    tray.localPosition = new Vector3(-.28f, .42f, .02f); tray.localRotation = Quaternion.Euler(6f, 0f, 8f); break;
                case Role.Janitor: tray.position = elR.TransformPoint(hand); tray.rotation = transform.rotation; break;
                case Role.Technician: tray.position = elR.TransformPoint(hand); tray.rotation = transform.rotation * Quaternion.Euler(-20, 8, act == Act.Fix ? Sin(t * 7) * 60 : 0); break;
                case Role.Accountant: tray.position = elL.TransformPoint(new Vector3(.04f, -.19f, .02f)); tray.rotation = transform.rotation; break;
                case Role.Waiter when figure != null && GameMode.HouseEdge:
                    PlaceTray(); break;
                default: tray.position = elL.TransformPoint(look.role == Role.Inspector ? new Vector3(.03f, -.2f, .02f) : new Vector3(0, -.19f, .03f)); tray.rotation = transform.rotation; break;
            }
            PlaceStaffProp();
        }

        /// Sap iki elden geçer, fırça yere değer; eller sap boyunca kayar.
        void SweepBroom(Vector3 hand)
        {
            if (figure != null && GameMode.HouseEdge && staffBroomDir.sqrMagnitude > .1f)
            {
                // Hazır çizilmiş kişide sap yönü önce belirlendi; iki el de sapa gider.
                tray.localPosition = staffBroomAt;
                tray.localRotation = Quaternion.FromToRotation(Vector3.down, staffBroomDir);
                return;
            }
            Vector3 a = transform.InverseTransformPoint(elL.TransformPoint(hand)), b = transform.InverseTransformPoint(elR.TransformPoint(hand));
            Vector3 upper = a.y > b.y ? a : b, dir = ((a.y > b.y ? b : a) - upper).normalized;
            dir.y = Min(dir.y, -.75f); dir.Normalize();
            float length = upper.y / -dir.y; // üst elden yere sap boyunca uzaklık
            tray.localPosition = upper + dir * (length - .4f);
            tray.localRotation = Quaternion.FromToRotation(Vector3.down, dir);
        }

        static float Bump(float x, float a, float b, float c, float d) => Clamp01(Min((x - a) / (b - a), (d - x) / (d - c)));

        partial void Style(ref Pose o, float cyc);  /// yürüyüş ve duruş (PersonGait.cs)
        partial void DealerMoves(ref Pose o, float cyc);  /// krupiyenin oyuna özel hareketleri (PersonDealer.cs)
        partial void GuestLife(ref Pose o, float cyc);  /// müşterinin küçük hareketleri (PersonGuest.cs)
        partial void StaffLife(ref Pose o, float cyc);  /// personelin küçük hareketleri (PersonStaff.cs)
        partial void PlaceHands();  /// elin biçimi (PersonHands.cs)

        Pose Target()
        {
            var o = new Pose(); var s = World.I.data.people; float br = Sin(t * 2.1f + seed), slow = Sin(t * .6f + seed * 3), cyc = Repeat(t + seed, 1000);
            o.torso = new Vector3(br * .8f, slow * 2, 0); o.head = new Vector3(-br * 1.2f, slow * 9, slow * 1.5f); o.shL = new Vector3(2 + br, 0, -7); o.shR = new Vector3(2 + br, 0, 7); o.elL = o.elR = new Vector3(-10, 0, 0);
            bool sit = act is Act.Sit or Act.PlaySlot or Act.Drink or Act.Piano || (act is Act.Cheer or Act.PlayTable && seated);
            if (sit)
            {
                // Otururken gövde sandalyeye gömülmesin; masa ve tezgâhta öne yaklaşır
                o.y = seatHeight + .085f - .42f;
                o.legL = new Vector3(-84, -7, 0); o.legR = new Vector3(-84, 7, 0);
                o.knL = new Vector3(78 + slow * 4, 0, 0); o.knR = new Vector3(78 - slow * 5, 0, 0);
                o.z = act is Act.PlayTable or Act.PlaySlot or Act.Drink ? .045f : .015f;
            }
            switch (act)
            {
                case Act.Walk or Act.Serve:
                    {
                        float k = Clamp01(walkSpeed / 1.1f + .25f), sn = Sin(phase), cs = Cos(phase), A = 30 * k; o.legL.x = -sn * A; o.legR.x = sn * A; o.knL.x = 6 + Max(0, cs) * 46 * k; o.knR.x = 6 + Max(0, -cs) * 46 * k;
                        o.y = (Abs(cs) * .034f - .008f) * s.bounce * k; o.hips = new Vector3(0, sn * 5, cs * 2.2f * s.bounce); o.torso = new Vector3(4 + leanVel, -sn * 7 * s.arms, -cs * 2.4f * s.bounce); o.head = new Vector3(-3, sn * 3, cs * 1.2f);
                        o.shL = new Vector3(sn * 30 * s.arms * k, 0, -8); o.shR = new Vector3(-sn * 30 * s.arms * k, 0, 8); o.elL.x = -18 - Max(0, -sn) * 22 * s.arms; o.elR.x = -18 - Max(0, sn) * 22 * s.arms;
                        if (carries) { o.torso = new Vector3(-3, 0, 0); (o.shL, o.shR) = (new Vector3(-8, 0, -5), new Vector3(-8, 0, 5)); o.elL.x = o.elR.x = -58; }
                        break;
                    }
                case Act.Sit: { float g = Bump(Repeat(cyc, 9), 5, 5.6f, 7.6f, 8.2f); o.shL.x = -34; o.shR.x = -34 - g * 38; o.elL.x = -46; o.elR.x = -46 - g * 46; o.torso.x -= 1; o.head.y = Sin(t * .45f + seed) * 28; break; }
                case Act.PlayTable: { float g = Bump(Repeat(cyc, 6.5f), 0, .5f, 1.1f, 1.7f), h = Bump(Repeat(cyc + 3, 8), 0, .4f, 2, 2.6f); o.torso.x = 12 + g * 8; o.shL = new Vector3(-56, 10, -4); o.elL.x = -56; o.shR = new Vector3(Lerp(-56, -86, g), -10 * g, 4); o.elR.x = Lerp(-54, -18, g); o.head = new Vector3(11 + g * 4, slow * 12, 0); if (h > 0) { o.shL.x = Lerp(o.shL.x, -64, h); o.elL.x = Lerp(o.elL.x, -112, h); } break; }
                case Act.PlaySlot: { float g = Bump(Repeat(cyc, 4.6f), 0, .35f, .6f, 1.05f), b = Bump(Repeat(cyc, 4.6f), 1.8f, 2, 2.1f, 2.3f) + Bump(Repeat(cyc, 4.6f), 2.6f, 2.8f, 2.9f, 3.1f); o.torso = new Vector3(8 + g * 5, g * 12, 0); o.shR = new Vector3(Lerp(-52, -124 + 58 * Bump(Repeat(cyc, 4.6f), .35f, .6f, .6f, 1.1f), g), 0, 10 * g + 6); o.elR.x = Lerp(-46, -10, g); o.shL = new Vector3(-58 - b * 8, 8, -4); o.elL.x = -42 + b * 12; o.head = new Vector3(2 + slow * 3, 0, 0); break; }
                case Act.Drink:
                    {
                        float g = Bump(Repeat(cyc, 7), 0, .7f, 1.7f, 2.3f);
                        if (figure != null && GameMode.HouseEdge)
                        {
                            // Bar taburesinde omuz tezgâhın üstünde kalsın: dirsekler dışarıda, ön kollar tezgâhta, bardak kenardan içeride
                            float sc = Max(.001f, transform.lossyScale.y), topW = barTop > 0 ? barTop : Shapes.BarTop * sc;
                            float ratio = (topW / Shapes.BarTop) / sc, top = topW / sc, edge = .25f * ratio;
                            o.torso.x = 9 - g * 6; o.head = new Vector3(5 - g * 15, slow * 24 * (1 - g), 0);
                            // omuz yüksekliği çizilmiş iskeletin kendi omuz ekleminden; yaşlı eğilmesine 4 derece pay
                            Vector3 sh = shR.localPosition; float a = (o.torso.x + 4f) * Deg2Rad;
                            float shoulder = HipHeight + o.y + sh.y * Cos(a) - sh.z * Sin(a);
                            o.y += Clamp(top + .142f - shoulder, 0f, .22f);
                            Vector3 hip = new(0, HipHeight + o.y + FigureLift(o), o.z);
                            Quaternion tr = Quaternion.Euler(o.torso), hr = tr * Quaternion.Euler(o.head);
                            Vector3 mouth = hip + tr * head.localPosition + hr * new Vector3(0, .109f, .174f);
                            Vector3 rest = new(.10f, top + .04f, edge + .13f);
                            if (g > 0f)
                            {
                                Quaternion gr = Quaternion.Euler(-38f * g, 0, 0);
                                Vector3 drink = mouth - gr * new Vector3(0, .055f, 0) - new Vector3(0, 0, .03f) + gr * new Vector3(0, .035f, 0);
                                rest = Vector3.Lerp(rest, drink, g);
                            }
                            GlAim(ref o, true, rest, 1f);
                            GlAim(ref o, false, new Vector3(-.12f, top + .04f, edge + .13f), 1f);
                        }
                        else
                        {
                            o.torso.x = 9 - g * 6; o.shL = new Vector3(-52, 12, -4); o.elL.x = -62; o.shR = new Vector3(Lerp(-52, -74, g), -6 * g, 4); o.elR.x = Lerp(-54, -118, g); o.head = new Vector3(5 - g * 15, slow * 24 * (1 - g), 0);
                        }
                        break;
                    }
                case Act.Deal: { float p = Repeat(cyc, 5.5f), g = Bump(p, 0, .25f, .4f, .7f) + Bump(p, .8f, 1.05f, 1.2f, 1.5f) + Bump(p, 1.6f, 1.85f, 2, 2.3f), side = p < .75f ? -1 : p < 1.55f ? 0 : 1; o.torso = new Vector3(9 + g * 6, side * 12 * g, 0); o.shL.x = -46; o.elL.x = -52; o.shR = new Vector3(Lerp(-44, -80, g), side * 18 * g, 5); o.elR.x = Lerp(-60, -10, g); o.head = new Vector3(12, side * 16 * g + slow * 6, 0); break; }
                case Act.Tend: { float g = Sin(t * 7) * Bump(Repeat(cyc, 8), 1, 1.5f, 4, 4.6f); o.torso.x = 6; o.shL.x = -48; o.elL.x = -60; o.shR = new Vector3(-46 + g * 5, g * 16, 5); o.elR.x = -58 + g * 10; o.head = new Vector3(9, slow * 16, 0); break; }
                case Act.Piano: { float a = Sin(t * 8.3f), b = Sin(t * 6.1f + 1); o.torso = new Vector3(6 + slow * 3, slow * 6, slow * 3); o.shL = new Vector3(-48 + a * 6, slow * -12, -6); o.shR = new Vector3(-48 + b * 6, slow * 12, 6); o.elL.x = -40 - a * 10; o.elR.x = -40 - b * 10; o.head = new Vector3(6 + Sin(t * 4) * 5, slow * 10, slow * 6); break; }
                case Act.Sing: { float g = .5f + .5f * Sin(t * .9f); o.torso = new Vector3(-2, Sin(t * 1.6f) * 8, Sin(t * 1.6f) * 4); o.shR = new Vector3(-78, -20, 0); o.elR.x = -92; o.shL = new Vector3(-40 * g, 0, -20 - 46 * g); o.elL.x = -20; o.head = new Vector3(-8 + Sin(t * 3.2f) * 4, Sin(t * .8f) * 14, 0); o.hips.y = Sin(t * 1.6f) * 7; o.y = Abs(Sin(t * 1.6f)) * -.012f; break; }
                case Act.Cheer: { float j = Abs(Sin(t * 9)); o.y += j * (seated ? .02f : .06f); o.shL = new Vector3(-162 + j * 16, 0, -14); o.shR = new Vector3(-162 + j * 16, 0, 14); o.elL.x = o.elR.x = -18; o.head.x = -12; break; }
                // tamir: öne eğik, sağ el anahtarı çevirir, ara ara başını kaldırır
                case Act.Fix:
                    {
                        float a = Sin(t * 7), b = Cos(t * 7), u = Bump(Repeat(cyc, 6), 3.6f, 4, 5, 5.4f);
                        o.torso = new Vector3(26, 0, 0); o.head = new Vector3(Lerp(-2, -30, u), Lerp(0, slow * 20, u), 0);
                        o.shL = new Vector3(-58, 12, -4); o.elL = new Vector3(-38, 0, 0);
                        o.shR = new Vector3(-62, -12, 6 + a * 7); o.elR = new Vector3(-34 + b * 12, 0, 0);
                        break;
                    }
                // süpürme: iki el sapta, gövde sağa sola
                case Act.Sweep:
                    {
                        float a = Sin(t * 2.6f), b = Cos(t * 2.6f);
                        o.torso = new Vector3(16 + b * 3, a * 24, a * 3); o.head = new Vector3(16, -a * 8, 0);
                        o.shL = new Vector3(10 - b * 6, 0, 20); o.elL = new Vector3(-105, 0, 0);
                        o.shR = new Vector3(-38 - b * 8, 0, -16); o.elR = new Vector3(-14, 0, 0);
                        break;
                    }
                // kapıda bekleme: dik, eller arkada, hafif sallanır, ara ara çevreye bakar
                case Act.Post:
                    {
                        float a = Sin(t * 1.6f + seed), b = Cos(t * 1.6f + seed), u = Bump(Repeat(cyc, 7), 3, 3.6f, 5.6f, 6.2f);
                        o.torso = new Vector3(-2 + b * 3, 0, a * 5); o.head = new Vector3(-3, b * 5 + u * Sin(t * .45f + seed) * 45, 0);
                        o.shL = new Vector3(18, 0, -14); o.shR = new Vector3(18, 0, 14); o.elL = new Vector3(-38, 0, 46); o.elR = new Vector3(-38, 0, -46);
                        break;
                    }
                case Act.Look: { float g = Bump(Repeat(cyc, 8), 2, 2.6f, 5, 5.6f); o.head.y = Sin(t * .5f + seed) * 40; o.shR.x = Lerp(2, -58, g); o.elR.x = Lerp(-10, -112, g); break; }
            }
            if (act == Act.Sad) { o.head = new Vector3(26, slow * 6, 0); o.torso.x = 12; o.shL.x = seated ? -30 : 4; o.shR.x = seated ? -30 : 4; }
            if (act == Act.Fight) { float a = Bump(Repeat(cyc, .9f), 0, .12f, .2f, .4f), b = Bump(Repeat(cyc + .45f, .9f), 0, .12f, .2f, .4f); o.torso = new Vector3(8 + a * 8 + b * 8, (b - a) * 16, 0); o.shL = new Vector3(Lerp(-58, -96, a), 8, 0); o.shR = new Vector3(Lerp(-58, -96, b), -8, 0); o.elL.x = Lerp(-104, -8, a); o.elR.x = Lerp(-104, -8, b); o.legL.x = -14; o.legR.x = 14; o.y = Abs(Sin(t * 7)) * .02f; }
            if (look.role == Role.Inspector) { o.shL = new Vector3(-38, 14, -4); o.elL = new Vector3(-74, 0, 0); if (act == Act.Note) { o.shR = new Vector3(-46, -26 + Sin(t * 11) * 4, 0); o.elR = new Vector3(-72 + Sin(t * 13) * 5, 0, 0); float u = Bump(Repeat(cyc, 3.4f), 1.6f, 1.9f, 2.8f, 3.1f); o.head = new Vector3(Lerp(24, 2, u), Lerp(-6, slow * 26, u), 0); } }
            if (look.role == Role.Accountant && act is not Act.Cheer) { o.shL = new Vector3(-36, 12, -6); o.elL = new Vector3(-68, 0, 0); if (act == Act.Note) CountBoxes(ref o, cyc); }
            if (look.role == Role.Janitor && act is not (Act.Cheer or Act.Sweep)) { o.shR = new Vector3(2, 0, 9); o.elR = new Vector3(-10, 0, 0); }
            if (look.role == Role.Technician && act is Act.Idle or Act.Look) { o.shR = new Vector3(-8, 0, 9); o.elR = new Vector3(-38, 0, 0); }
            if (look.role == Role.Waiter && act is not Act.Cheer) { o.shL = new Vector3(-34, 0, -10); o.elL = new Vector3(-62, 0, 0); if (act == Act.Serve) { } }
            if (look.role == Role.Guard && act is Act.Idle or Act.Look && look.role == Role.Guard) { o.shL = new Vector3(18, 0, -14); o.shR = new Vector3(18, 0, 14); o.elL = new Vector3(-38, 0, 46); o.elR = new Vector3(-38, 0, -46); }
            if (OnPhone) CheckOldPlace(ref o, cyc);
            if (AtBar) TendBar(ref o, cyc);
            if (AtDesk) CountNotes(ref o, cyc);
            if (figure != null && GameMode.HouseEdge) { Style(ref o, cyc); DealerMoves(ref o, cyc); GuestLife(ref o, cyc); StaffLife(ref o, cyc); }
            if (Staggering) Stagger(ref o);
            AddGesture(ref o, cyc);
            if (duck)
            {
                o.y = Mathf.Min(o.y, 0f) - .26f;
                o.torso = new Vector3(44, 0, 0);
                o.head = new Vector3(28, slow * 14, 0);
                o.legL = new Vector3(-58, -8, 0); o.legR = new Vector3(-58, 8, 0);
                o.knL = new Vector3(108, 0, 0); o.knR = new Vector3(108, 0, 0);
                o.shL = new Vector3(-78, 22, -18); o.shR = new Vector3(-78, -22, 18);
                o.elL = new Vector3(-96, 0, 0); o.elR = new Vector3(-96, 0, 0);
            }
            if (Boxing) Box(ref o);
            if (Drawn && retreat >= 0) StepBack(ref o);
            if (Drawn && heldBy) BeHeld(ref o);
            if (Drawn && holding) HoldGuest(ref o);
            if (Drawn && toss != TossPose.None) TossMove(ref o);
            // yaşlı hafif öne eğiktir: başı kalkık, elleri yerinde kalır. Otururken daha az, masaya girmesin
            if (look.Elder && figure == null) { float b = sit || seated ? 5 : 11; o.torso.x += b; o.head.x -= b; o.shL.x -= b; o.shR.x -= b; }
            return o;
        }
        public bool seated;

        internal bool Drawn => figure != null && GameMode.HouseEdge;
        bool Staggering => Drawn && tipsy > 0 && !seated && sitting <= 0 && rising <= 0
            && retreat < 0 && act is Act.Walk or Act.Idle or Act.Look;

        float staggerDistance, swayX, toe;
        static readonly System.Collections.Generic.List<Vector3> shoeVertices = new();

        // Ayakkabının ucu dizle birlikte döner.
        void Plant(ref Pose o, float left, float right, float upL = 0, float upR = 0, float shift = 0)
        {
            if (toe == 0)
            {
                drawnSkin.sharedMesh.GetVertices(shoeVertices);
                toe = .04f;
                foreach (var v in shoeVertices) if (v.y < .006f) toe = Max(toe, v.z);
            }
            o.hips = Vector3.zero;
            Leg(7, left, upL, o.y, shift, out o.legL, out o.knL);
            Leg(8, right, upR, o.y, shift, out o.legR, out o.knR);
        }

        void Leg(int i, float travel, float lift, float drop, float shift, out Vector3 thigh, out Vector3 knee)
        {
            Vector3 hip = figure.joints[i], joint = figure.joints[i + 2];
            float a = hip.y - joint.y, tip = toe - joint.z;
            float b = Sqrt(joint.y * joint.y + tip * tip);
            float y = hip.y + drop - lift - .004f, z = toe - hip.z + travel;
            float reach = Sqrt(y * y + z * z + shift * shift);
            float axis = Atan2(-z, Sqrt(y * y + shift * shift));
            float upper = axis - Acos(Clamp((a*a + reach*reach - b*b) / (2*a*reach), -1, 1));
            float lower = axis + Acos(Clamp((b*b + reach*reach - a*a) / (2*b*reach), -1, 1)) + Atan2(tip, joint.y);
            thigh = Signed((Quaternion.AngleAxis(-Atan2(shift, y) * Rad2Deg, Vector3.forward)
                * Quaternion.Euler(upper * Rad2Deg, 0, 0)).eulerAngles);
            knee = new Vector3((lower - upper) * Rad2Deg, 0, 0);
        }

        void Stagger(ref Pose o)
        {
            bool walk = act == Act.Walk;
            float amount = Clamp01(tipsy), beat = t * (walk ? 4.1f : 1.9f) + gaitPhase;
            float catchUp = walk ? Bump(Repeat(t + gaitPhase, 2.7f), 0, .12f, .21f, .55f) : 0;
            float wave = amount * (.82f * Sin(beat) + .18f * Sin(beat * 1.7f));
            swayX = wave * .036f;
            o.torso = new Vector3(5 + amount * (4 + 6 * catchUp), wave * 7, -wave * (walk ? 19 : 15));
            o.head = new Vector3(-4 + 5 * Sin(beat), -wave * 9, wave * 6);
            o.shL.z -= amount * (12 + 36 * catchUp) + Max(0, -wave) * 17;
            o.shR.z += amount * (12 + 36 * catchUp) + Max(0, wave) * 17;
            o.z = 0;
            if (!walk) { o.y = -.009f; Plant(ref o, 0, 0, 0, 0, swayX); return; }

            // Basan ayak gidilen yol kadar geriye gelir.
            float stride = figure.joints[0].y * .72f, split = .5f + .07f * amount;
            float u = Repeat(staggerDistance / stride, 1);
            bool left = u < split;
            float f = left ? u / split : (u - split) / (1 - split);
            float length = stride * (left ? split : 1 - split);
            float fixedZ = length * (.5f - f);
            float swingZ = (stride - length) * -.5f - length * f + stride * SmoothStep(0, 1, f);
            float arc = Sin(PI * f);
            float lift = arc * (left ? .047f : .029f);
            o.y = -figure.joints[0].y * (.068f - .035f * arc);
            Plant(ref o, left ? fixedZ : swingZ, left ? swingZ : fixedZ, left ? 0 : lift, left ? lift : 0, swayX);
        }

        /// Verilen andaki hedef pozu geçişsiz uygular (galeri ve testler).
        public void PoseAt(float time) { t = time; cur = Target(); Apply(); }

        /// Hareketin gerektirdiği yüz ifadesi: sevinç, üzüntü, öfke ya da normal.
        MoodFace WantedFace() => act switch
        {
            Act.Cheer => MoodFace.Happy,
            Act.Sad => MoodFace.Sad,
            Act.Fight => MoodFace.Angry,
            _ when heldBy || toss is TossPose.Teeter or TossPose.Stumble or TossPose.Air or TossPose.Pedal or TossPose.Tumble or TossPose.Flat or TossPose.Rise => MoodFace.Sad,
            _ when toss is TossPose.Dust or TossPose.Limp => MoodFace.Angry,
            _ => FaceOf(gesture) ?? MoodFace.Neutral
        };

        /// İfade değişince baş mesh'ini önbellekten değiştirir.
        void UpdateFace()
        {
            if (figure == null && (!headFilter || !headRenderer)) return;
            var want = WantedFace();
            if (want == shownFace) return;
            shownFace = want;
            if (figure != null) { drawnSkin.sharedMesh = Worn(figure.Face(want, shownL, shownR)); return; }
            string key = want == MoodFace.Neutral ? "head" + look.Key : $"head|{want}|{look.Key}";
            var (m, s) = PersonMesh.Get(key, k => PersonMesh.Head(k, look, want));
            headFilter.sharedMesh = m;
            var mats = new Material[s.Length];
            for (int i = 0; i < s.Length; i++) mats[i] = Mats.Of((Sub)s[i]);
            headRenderer.sharedMaterials = mats;
        }

        void Apply()
        {
            var own = cur; if (TeaPosing) TeaPose(ref cur);
            if (figure != null) rig.localPosition = new Vector3(Staggering ? swayX : 0, FigureLift(cur), 0);
            hips.localPosition = new Vector3(0, .42f + cur.y, cur.z); hips.localEulerAngles = cur.hips; torso.localEulerAngles = cur.torso; head.localEulerAngles = cur.head; shL.localEulerAngles = cur.shL; shR.localEulerAngles = cur.shR; elL.localEulerAngles = cur.elL; elR.localEulerAngles = cur.elR; legL.localEulerAngles = cur.legL; legR.localEulerAngles = cur.legR; knL.localEulerAngles = cur.knL; knR.localEulerAngles = cur.knR;
            float headScale = World.I.data.people.head * (look.build == Build.None && GameMode.HouseEdge && look.role.IsStaff() && figure == null ? .87f : 1f);
            if (!Mathf.Approximately(lastHeadScale, headScale)) { lastHeadScale = headScale; head.localScale = Vector3.one * headScale; }
            UpdateFace(); PlaceItem(); PlaceGlass(); PlacePhone(); PlaceNotes(); if (figure != null) PlaceHands();
            if (Parting) OpenPalms();
            cur = own; // çay pozu yumuşatmaya geri beslenmez
        }

        /// Yürüyüş fazı gerçek adım boyuna bağlıdır; ayaklar yerde kaymaz.
        public void Step(float distance, float accel) { var s = World.I.data.people; float stride = 1f; if (GameMode.HouseEdge && figure != null) { EnsureGait(); stride = gait.step; } if (figure != null && GameMode.HouseEdge && tipsy > 0) staggerDistance += distance / transform.lossyScale.y; phase += distance / (.42f * transform.lossyScale.y) * PI * s.step / stride; leanVel = Lerp(leanVel, Clamp(accel * 3, -5, 7), .1f); }

        /// Büyük kazançtan önceki nefes (#921): bu kadar saniye olduğu gibi durur.
        internal float still;
        /// Yaklaşan şüpheli/baskın varken barmen bardak silmeyi kısa süre bırakır (#1293).
        internal float barPause;
        internal bool Still(float dt) { if (still <= 0) return false; still -= dt; return true; }

        float lastHeadScale = -1f;
        void LateUpdate()
        {
            if (still > 0 && !real) return;
            float dt = real ? Min(Time.unscaledDeltaTime, .05f) : Sim.Dt;
            if (dt <= 0) return;
            t += dt; Advance(dt); if (barPause > 0) barPause = Max(0, barPause - dt);
            var g = Target(); float k = 1 - Exp(-(toss != TossPose.None || heldBy ? 26 : act == Act.Walk ? 18 : 9) * dt);
            cur.y = Lerp(cur.y, g.y, k); cur.z = Lerp(cur.z, g.z, k); void L(ref Vector3 a, Vector3 b) => a = Vector3.Lerp(a, b, k);
            L(ref cur.hips, g.hips); L(ref cur.torso, g.torso); L(ref cur.head, g.head); L(ref cur.shL, g.shL); L(ref cur.shR, g.shR); L(ref cur.elL, g.elL); L(ref cur.elR, g.elR); L(ref cur.legL, g.legL); L(ref cur.legR, g.legR); L(ref cur.knL, g.knL); L(ref cur.knR, g.knR);
            // Temas bir kare geride kalmasın.
            if (Boxing || Staggering || Parting || retreat >= 0 || Drawn && holding) cur = g;
            Apply();
        }
    }
}
