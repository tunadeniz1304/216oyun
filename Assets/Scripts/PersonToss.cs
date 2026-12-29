using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Hilecinin kapı dışarı edilişinin duruşları (#1210): fedainin tutuşu, atışı ve tekmesi; hilecinin çırpınması, uçuşu, düşüşü ve topallaması.
    /// Gövdenin yerdeki ve havadaki dönüşünü ThrownGuest verir, burası yalnız eklemleri.
    public partial class PersonBody
    {
        internal enum TossPose { None, Haul, Boot, Wipe, Teeter, Stumble, Air, Pedal, Tumble, Flat, Rise, Dust, Limp }
        TossPose toss;
        float tossAt, tossFor, heldFor;
        internal TossPose Tossing => toss;

        /// seconds verilirse süre bitince kendiliğinden eski hâline döner.
        internal void Toss(TossPose p, float seconds = 0)
        {
            if (toss != p) tossAt = 0;
            (toss, tossFor) = (p, seconds);
        }

        void AdvanceToss(float dt)
        {
            heldFor = heldBy || holding ? heldFor + dt : 0;
            if (toss == TossPose.None) return;
            tossAt += dt;
            if (tossFor > 0 && tossAt >= tossFor) toss = TossPose.None;
        }

        /// Kalçanın yerden yüksekliği, bedenin kendi ölçüsünde: yatan ve dönen beden buradan çevrilir.
        internal float HipNow => rig.localPosition.y + hips.localPosition.y;

        // ---------- tutma ----------
        internal PersonBody holding, heldBy;

        /// Sağ elin tuttuğu yer: ense, yakanın arkası. Sol elinki: belin arkası, kemer.
        Vector3 GripNape => holding.torso.TransformPoint(new Vector3(.02f, .295f, -.095f));
        Vector3 GripBelt => holding.hips.TransformPoint(new Vector3(-.03f, .06f, -.12f));
        /// Ellerin tuttukları yere en büyük uzaklığı (testler), metre.
        internal float GripMiss => holding ? Max(NapeMiss, BeltMiss) : 0;
        internal float NapeMiss => (elR.TransformPoint(Palm) - GripNape).magnitude;
        internal float BeltMiss => (elL.TransformPoint(Palm) - GripBelt).magnitude;
        /// Yakasından kaldırırken 0-1.
        float Yanked => Bump(heldFor, 0, .1f, .2f, .42f);

        /// Bir eli ensede, öteki kemerde: kaldırırken geriye yaslanır, yürürken iter.
        void HoldGuest(ref Pose o)
        {
            float shove = Bump(Repeat(t, .8f), 0, .14f, .22f, .45f);
            o.torso = new Vector3(9 + 5 * shove - 20 * Yanked, 0, 0);
            o.head = new Vector3(-4, 0, 0);
            Reach(ref o, true, transform.InverseTransformPoint(GripNape), 1);
            Reach(ref o, false, transform.InverseTransformPoint(GripBelt), 1);
            askL = askR = HandShape.Fist;
        }

        /// Tutulan parmak ucunda sürülür: ayakları yere zor değer, kolları ve bacakları çırpınır, başını sağa sola çevirir.
        void BeHeld(ref Pose o)
        {
            float shove = Bump(Repeat(heldBy.t, .8f), .04f, .18f, .26f, .5f), up = Yanked;
            float run = t * 13, arm = t * 9 + 1, l = Sin(run), r = -l;
            o.y = .045f + .018f * Abs(Cos(run)) + .11f * up;
            o.z = 0;
            o.hips = new Vector3(-5, l * 7, 0);
            o.torso = new Vector3(12 + 7 * shove - 24 * up, Sin(run * .5f) * 9, Sin(run * .5f) * 6);
            o.head = new Vector3(-12 + 14 * up, Sin(t * 3.1f) * 30, Sin(t * 4.3f) * 7);
            o.legL = new Vector3(-10 - 36 * l, 0, -5); o.legR = new Vector3(-10 - 36 * r, 0, 5);
            o.knL = new Vector3(26 + 38 * Max(0, Cos(run)), 0, 0); o.knR = new Vector3(26 + 38 * Max(0, -Cos(run)), 0, 0);
            o.shL = new Vector3(-72 + 62 * Sin(arm) - 60 * up, 0, -34 - 16 * Cos(arm)); o.shR = new Vector3(-72 - 62 * Sin(arm) - 60 * up, 0, 34 - 16 * Cos(arm));
            o.elL = new Vector3(-40 + 24 * Cos(arm), 0, 0); o.elR = new Vector3(-40 - 24 * Cos(arm), 0, 0);
            askL = askR = HandShape.Flat;
        }

        // ---------- atma, düşme, kalkma ----------
        void TossMove(ref Pose o)
        {
            float a = tossAt;
            switch (toss)
            {
                // iki eliyle geriye çeker, sonra bütün gövdesiyle ileri savurur
                case TossPose.Haul:
                    {
                        float pull = Bump(a, 0, .18f, .24f, .34f), push = SmoothStep(0, 1, (a - .24f) / .16f) * (1 - SmoothStep(0, 1, (a - .56f) / .2f));
                        o.torso = new Vector3(6 - 20 * pull + 26 * push, 0, 0); o.head = new Vector3(-8 * push, 0, 0); o.hips = Vector3.zero;
                        o.legL = new Vector3(-28 * push + 6 * pull, 0, -4); o.knL = new Vector3(16 * push, 0, 0);
                        o.legR = new Vector3(22 * push - 8 * pull, 0, 4); o.knR = new Vector3(6 + 10 * pull, 0, 0);
                        o.y = -.022f * push;
                        if (holding) break; // elleri hâlâ tutuyor
                        o.shL = new Vector3(-96, 0, -8); o.shR = new Vector3(-96, 0, 8); o.elL = o.elR = new Vector3(-8, 0, 0);
                        askL = askR = HandShape.Flat;
                        break;
                    }
                // ayağını geriye alır, tekmeyi basar
                case TossPose.Boot:
                    {
                        float load = SmoothStep(0, 1, Bump(a, .08f, .24f, .28f, .34f)), kick = SmoothStep(0, 1, Bump(a, .28f, .4f, .54f, .72f));
                        o.torso = new Vector3(6 + 8 * load - 20 * kick, 0, 0); o.head = new Vector3(2 + 10 * kick, 0, 0); o.hips = Vector3.zero;
                        o.legR = new Vector3(36 * load - 92 * kick, 0, 4); o.knR = new Vector3(6 + 62 * load, 0, 0);
                        o.legL = new Vector3(4 * kick, 0, -4); o.knL = new Vector3(10 * load + 6 * kick, 0, 0);
                        o.y = -.012f;
                        if (holding) break;
                        o.shL = new Vector3(-30 * load + 26 * kick, 0, -18 - 42 * kick); o.shR = new Vector3(26 * load - 34 * kick, 0, 18 + 42 * kick);
                        o.elL = o.elR = new Vector3(-28, 0, 0);
                        askL = askR = HandShape.Fist;
                        break;
                    }
                // iş bitti: ellerini birbirine vurup tozunu alır
                case TossPose.Wipe:
                    {
                        float beat = Sin(a * 15), k = SmoothStep(0, 1, Bump(a, 0, .16f, tossFor - .24f, tossFor));
                        o.torso.x += 4 * k; o.head = Vector3.Lerp(o.head, new Vector3(8, 0, 0), k);
                        Reach(ref o, false, new Vector3(-.022f, .625f + .045f * beat, .215f), k);
                        Reach(ref o, true, new Vector3(.022f, .625f - .045f * beat, .215f), k);
                        askL = askR = HandShape.Flat;
                        break;
                    }
                // kapının ağzında, ayak parmaklarında dengesini arar
                case TossPose.Teeter:
                    Windmill(ref o, 17);
                    o.y = .03f; o.torso = new Vector3(16, 0, Sin(t * 11) * 9); o.head = new Vector3(-10, Sin(t * 9) * 16, 0);
                    o.legL = new Vector3(-4, 0, -3); o.legR = new Vector3(4, 0, 3); o.knL = o.knR = new Vector3(8, 0, 0);
                    break;
                // itilince sendeler: öne kapanacak gibi, kolları savrulur
                case TossPose.Stumble:
                    Windmill(ref o, 13);
                    o.torso = new Vector3(28, o.torso.y, Sin(t * 8) * 10); o.head = new Vector3(-20, 0, 0);
                    break;
                // başı önde uçar, kolları önde kulaç atar
                case TossPose.Air:
                    {
                        float s = Sin(t * 23), c = Cos(t * 23);
                        o.y = o.z = 0; o.hips = Vector3.zero;
                        o.torso = new Vector3(-10, 0, 0); o.head = new Vector3(-34, 0, 0);
                        o.shL = new Vector3(-158 + 26 * s, 0, -16); o.shR = new Vector3(-158 - 26 * s, 0, 16); o.elL = o.elR = new Vector3(-16, 0, 0);
                        o.legL = new Vector3(6 + 20 * c, 0, -8); o.legR = new Vector3(6 - 20 * c, 0, 8); o.knL = new Vector3(20 + 18 * s, 0, 0); o.knR = new Vector3(20 - 18 * s, 0, 0);
                        askL = askR = HandShape.Flat;
                        break;
                    }
                // tekmeyi yiyen havada koşar
                case TossPose.Pedal:
                    {
                        float s = Sin(t * 21), c = Cos(t * 21);
                        Windmill(ref o, 21);
                        o.y = o.z = 0; o.hips = Vector3.zero;
                        o.torso = new Vector3(-16, 0, 0); o.head = new Vector3(-16, 0, 0);
                        o.legL = new Vector3(-30 - 46 * s, 0, -8); o.legR = new Vector3(-30 + 46 * s, 0, 8); o.knL = new Vector3(52 + 34 * c, 0, 0); o.knR = new Vector3(52 - 34 * c, 0, 0);
                        break;
                    }
                // top gibi toplanıp takla atar
                case TossPose.Tumble:
                    o.y = o.z = 0; o.hips = Vector3.zero;
                    o.torso = new Vector3(42, 0, 0); o.head = new Vector3(34, 0, 0);
                    o.legL = new Vector3(-104, 0, -6); o.legR = new Vector3(-104, 0, 6); o.knL = o.knR = new Vector3(112, 0, 0);
                    o.shL = new Vector3(-78, 0, 8); o.shR = new Vector3(-78, 0, -8); o.elL = o.elR = new Vector3(-72, 0, 0);
                    askL = askR = HandShape.Fist;
                    break;
                // yüzükoyun: kolları önde açık, ayakları bir kez havalanıp düşer
                case TossPose.Flat:
                    {
                        float flop = Bump(a, 0, .09f, .14f, .34f);
                        o.y = o.z = 0; o.hips = Vector3.zero;
                        o.torso = new Vector3(-3, 0, 0); o.head = new Vector3(-16, 18, 0);
                        o.shL = new Vector3(-148, 0, -34); o.shR = new Vector3(-136, 0, 40); o.elL = new Vector3(-34, 0, 0); o.elR = new Vector3(-22, 0, 0);
                        o.legL = new Vector3(4, 0, -9); o.legR = new Vector3(2, 0, 11); o.knL = new Vector3(4 + 72 * flop, 0, 0); o.knR = new Vector3(4 + 58 * flop, 0, 0);
                        askL = askR = HandShape.Flat;
                        break;
                    }
                // elleriyle iter, dizlerini altına çeker, doğrulur
                case TossPose.Rise:
                    {
                        float k = Clamp01(a / RiseFor), fold = Sin(PI * k);
                        o.y = o.z = 0; o.hips = Vector3.zero;
                        o.torso = new Vector3(34 * fold, 0, 0); o.head = new Vector3(-20 * fold, 0, 0);
                        o.legL = new Vector3(-92 * fold, 0, -4); o.legR = new Vector3(-64 * fold, 0, 4); o.knL = new Vector3(104 * fold, 0, 0); o.knR = new Vector3(92 * fold, 0, 0);
                        o.shL = new Vector3(Lerp(-120, -10, k), 0, -10); o.shR = new Vector3(Lerp(-112, -10, k), 0, 10); o.elL = o.elR = new Vector3(-30 - 20 * fold, 0, 0);
                        break;
                    }
                // üstünü silkeler, başı kapıda
                case TossPose.Dust:
                    {
                        float beat = Sin(a * 17), low = SmoothStep(0, 1, (a - .34f) / .12f);
                        o.torso = new Vector3(10 + 14 * low, 0, 5 * beat * (1 - low)); o.head = new Vector3(6, 24 * Sin(a * 5), 0);
                        Reach(ref o, false, new Vector3(-.075f, Lerp(.6f, .4f, low) + .06f * beat, .17f), 1);
                        Reach(ref o, true, new Vector3(.075f, Lerp(.6f, .4f, low) - .06f * beat, .17f), 1);
                        askL = askR = HandShape.Flat;
                        break;
                    }
                // yürüyüşün üstüne: bir bacağı tutuk, eli belinin arkasında
                case TossPose.Limp:
                    {
                        float dip = Max(0, Sin(phase));
                        o.y -= .03f * dip; o.hips.z += 7 * dip; o.torso = new Vector3(13, o.torso.y, 9 * Sin(phase)); o.head = new Vector3(-6, 0, -5 * Sin(phase));
                        o.legR.x *= .45f; o.knR.x = 4; o.legR.z = 7;
                        o.shR = new Vector3(44, 0, 22); o.elR = new Vector3(-78, 0, -40);
                        break;
                    }
            }
        }

        /// Süre ThrownGuest ile ortaktır.
        internal const float RiseFor = .46f;

        /// Kolları iki yanda değirmen gibi döner.
        void Windmill(ref Pose o, float speed)
        {
            float s = Sin(t * speed), c = Cos(t * speed);
            o.shL = new Vector3(-88 + 74 * s, 0, -44 - 22 * c); o.shR = new Vector3(-88 - 74 * s, 0, 44 - 22 * c);
            o.elL = new Vector3(-26 + 16 * c, 0, 0); o.elR = new Vector3(-26 - 16 * c, 0, 0);
            askL = askR = HandShape.Flat;
        }
    }
}
