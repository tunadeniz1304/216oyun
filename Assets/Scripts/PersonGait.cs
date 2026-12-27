using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Yürüyüş biçimi: kişinin rolü, müşteri tipi ve model adından seçilir, kişide sabittir.
    /// Yalnız görüntüdür; yolu ve zamanı değiştirmez.
    [System.Serializable]
    public struct Gait
    {
        public float step, bounce, arms, shoulders, lean, sway, head;
    }

    /// Yürüyüş, ayakta durma ve oturup kalkma (House Edge, hazır çizilmiş kişiler).
    public partial class PersonBody
    {
        enum GaitKind { Normal, Guard, Waiter, Elder, Tourist, Boss, Young }

        /// Kişinin yürüyüş biçimi. Değişmez.
        public Gait gait;
        /// Sarhoşluk 0-1: gövde yana salınır, adım düzensizleşir.
        public float tipsy;
        /// Oturma ilerlemesi: -1 yok, 0 ayakta, 1 oturuyor.
        public float sitting = -1f;
        /// Kalkma ilerlemesi: 0 başlamadı, 1 ayakta.
        public float rising;
        /// Kalkmaya başlarken oturma miktarı (yarıda kesilen oturmadan devam etmek için).
        internal float standFrom = 1f;

        GaitKind gaitKind;
        bool gaitReady, tipsyFromAgent;
        float gaitPhase, idleShiftPeriod, idleShiftOffset, idleShiftAmp, idleActPeriod, idleActOffset;
        int idleOrder;
        Agent gaitAgent;

        /// Kır saçlı olmayan ama yaşlı çizilmiş figürler.
        static readonly string[] ElderFigures =
        {
            "who_hasan", "local_riza", "local_sami", "local_ibrahim", "local_dursun", "local_huseyin",
            "guest_zeki", "guest_nermin", "guest_gonul", "janitor_melahat"
        };
        /// Genç çizilmiş figürler: sekerek yürür.
        static readonly string[] YoungFigures =
        {
            "guest_arda", "guest_emir", "guest_buse", "guest_defne", "guest_ece", "guest_irmak", "guest_naz",
            "guest_onur", "guest_seda", "guest_leyla", "guest_melis", "guest_banu", "guest_gunes", "guest_kerem",
            "guest_berk", "guest_volkan", "guest_tolga", "guest_levent", "guest_hale", "guest_selin", "guest_aylin",
            "guest_sevgi", "guest_murat", "guest_zerrin", "guest_rasim", "guest_cemal", "guest_ferit",
            "tourist_can", "tourist_kaan", "tourist_derin", "tourist_lale",
            "tourist_sibel", "gambler_mert", "gambler_berk", "gambler_rana", "gambler_sinem", "gambler_hulya"
        };

        static uint GaitHashOf(string s)
        {
            uint h = 2166136261;
            if (s != null) foreach (char c in s) h = (h ^ c) * 16777619;
            h ^= h >> 13; h *= 1540483477; return h ^ h >> 16;
        }
        static float Next01(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) * (1f / 16777215f); }
        static bool InList(string[] list, string s) { for (int i = 0; i < list.Length; i++) if (list[i] == s) return true; return false; }

        void EnsureGait()
        {
            if (gaitReady) return;
            gaitReady = true;
            string fig = look.figure ?? "";
            uint z = GaitHashOf(fig) | 1u;
            gaitPhase = Next01(ref z) * 2f * PI;

            bool guard = look.role is Role.Guard or Role.Brawler || fig.StartsWith("guard_") || fig.StartsWith("police_") || fig.StartsWith("brawler_");
            bool waiter = look.role == Role.Waiter || fig.StartsWith("waiter_");
            bool elder = look.Elder || InList(ElderFigures, fig);
            bool tourist = look.guest == GuestType.Tourist || fig.StartsWith("tourist_");
            bool boss = look.guest == GuestType.Whale || fig.StartsWith("whale_") || fig.StartsWith("vip_");
            bool young = InList(YoungFigures, fig);
            if (guard)
            {
                gaitKind = GaitKind.Guard;
                gait = new Gait { step = 1.12f, bounce = 1.35f, arms = .45f, shoulders = 16f, lean = 5f, sway = 1.15f, head = .7f };
            }
            else if (waiter)
            {
                gaitKind = GaitKind.Waiter;
                gait = new Gait { step = .78f, bounce = .55f, arms = .45f, shoulders = 8f, lean = .5f, sway = .45f, head = .6f };
            }
            else if (elder)
            {
                gaitKind = GaitKind.Elder;
                gait = new Gait { step = .68f, bounce = .55f, arms = .45f, shoulders = 7f, lean = 9f, sway = .5f, head = .6f };
            }
            else if (boss)
            {
                gaitKind = GaitKind.Boss;
                gait = new Gait { step = 1.10f, bounce = .5f, arms = .55f, shoulders = 11f, lean = -2.5f, sway = .6f, head = .6f };
            }
            else if (tourist)
            {
                gaitKind = GaitKind.Tourist;
                gait = new Gait { step = 1.05f, bounce = 1.15f, arms = 1.35f, shoulders = 9f, lean = 2f, sway = 1.15f, head = 1f };
            }
            else if (young)
            {
                gaitKind = GaitKind.Young;
                gait = new Gait { step = .95f, bounce = 1.85f, arms = 1.25f, shoulders = 8.5f, lean = 3f, sway = 1.2f, head = 1.15f };
            }
            else
            {
                gaitKind = GaitKind.Normal;
                float v = .88f + .24f * Next01(ref z);
                gait = new Gait
                {
                    step = v,
                    bounce = .88f + .24f * Next01(ref z),
                    arms = .88f + .24f * Next01(ref z),
                    shoulders = 8f * (.88f + .24f * Next01(ref z)),
                    lean = 4f * (.88f + .24f * Next01(ref z)),
                    sway = .88f + .24f * Next01(ref z),
                    head = .88f + .24f * Next01(ref z)
                };
            }
            if (gaitKind != GaitKind.Normal)
            {
                // Aynı türden iki kişi de birebir aynı yürümesin: küçük kişisel fark.
                uint v = GaitHashOf(fig + "~vary") | 1u;
                gait.step *= .96f + .08f * Next01(ref v);
                gait.bounce *= .94f + .12f * Next01(ref v);
                gait.arms *= .94f + .12f * Next01(ref v);
                gait.shoulders *= .97f + .06f * Next01(ref v);
                gait.lean += -.4f + .8f * Next01(ref v);
                gait.sway *= .94f + .12f * Next01(ref v);
                gait.head *= .94f + .12f * Next01(ref v);
            }

            uint i = GaitHashOf(fig + "~idle") | 1u;
            idleShiftPeriod = 3f + Next01(ref i) * 4f; // 3-7 sn
            idleShiftOffset = Next01(ref i) * idleShiftPeriod;
            idleShiftAmp = .85f + Next01(ref i) * .3f;
            idleActPeriod = 4.5f + Next01(ref i) * 2.5f;
            idleActOffset = Next01(ref i) * idleActPeriod;
            idleOrder = (int)(Next01(ref i) * 4f) & 3;
            gaitAgent = GetComponent<Agent>();
        }

        /// Oturarak yapılan iş (PersonBody.Target'daki koşulun aynısı).
        bool SitAct => act is Act.Sit or Act.PlaySlot or Act.Drink or Act.Piano || (act is Act.Cheer or Act.PlayTable && seated);

        /// Ayakta dururken doldurulacak oturma hedefi: taban çizgisiyle aynı kalça yüksekliği ve bacak açıları.
        void SeatedTarget(ref Pose p, float slow)
        {
            p.y = seatHeight + .085f - .42f; p.z = .03f;
            p.hips = Vector3.zero;
            p.torso = new Vector3(4f, slow * 2f, 0f);
            p.head = new Vector3(-2f, slow * 9f, 0f);
            p.shL = new Vector3(-28f, 12f, -6f); p.elL = new Vector3(-52f, 0f, 0f);
            p.shR = new Vector3(-28f, -12f, 6f); p.elR = new Vector3(-52f, 0f, 0f);
            p.legL = new Vector3(-84f, -7f, 0f); p.legR = new Vector3(-84f, 7f, 0f);
            p.knL = new Vector3(78f + slow * 4f, 0f, 0f); p.knR = new Vector3(78f - slow * 5f, 0f, 0f);
        }

        static Pose Mix(in Pose a, in Pose b, float k)
        {
            Pose p;
            p.y = Lerp(a.y, b.y, k); p.z = Lerp(a.z, b.z, k);
            p.hips = Vector3.Lerp(a.hips, b.hips, k); p.torso = Vector3.Lerp(a.torso, b.torso, k);
            p.head = Vector3.Lerp(a.head, b.head, k);
            p.shL = Vector3.Lerp(a.shL, b.shL, k); p.shR = Vector3.Lerp(a.shR, b.shR, k);
            p.elL = Vector3.Lerp(a.elL, b.elL, k); p.elR = Vector3.Lerp(a.elR, b.elR, k);
            p.legL = Vector3.Lerp(a.legL, b.legL, k); p.legR = Vector3.Lerp(a.legR, b.legR, k);
            p.knL = Vector3.Lerp(a.knL, b.knL, k); p.knR = Vector3.Lerp(a.knR, b.knR, k);
            return p;
        }

        void ApplyTipsy(ref Pose o, float amount)
        {
            amount = Clamp01(amount);
            if (amount <= 0f) return;
            float w1 = Sin(t * 2.3f + seed * 1.7f), w2 = Sin(t * 1.37f + seed * .6f);
            o.torso.z += w1 * 6f * amount;
            o.hips.z -= w1 * 2.4f * amount;
            o.head.z -= w1 * 2.8f * amount;
            o.legL.x *= 1f + w2 * .24f * amount;
            o.legR.x *= 1f - w2 * .24f * amount;
            o.shL.x += w2 * 7f * amount;
            o.shR.x += w2 * 7f * amount;
        }

        void StyleWalk(ref Pose o)
        {
            var s = World.I.data.people;
            float k = Clamp01(walkSpeed / 1.1f + .25f), sn = Sin(phase), cs = Cos(phase);
            float A = 30f * k * gait.step, bounce = s.bounce * gait.bounce, sway = gait.sway;
            float lean = gaitKind == GaitKind.Elder ? Min(gait.lean + leanVel, 10f) : gait.lean + leanVel;
            o.y = (Abs(cs) * .034f - .008f) * bounce * k; o.z = 0f;
            o.hips = new Vector3(0f, sn * 5f * sway, cs * 2.2f * bounce);
            o.torso = new Vector3(lean, -sn * 7f * s.arms * sway, -cs * 2.4f * bounce);
            o.head = new Vector3(-3f - gait.lean * .6f, sn * 3f * gait.head, cs * 1.2f * bounce);
            o.legL = new Vector3(-sn * A, 0f, 0f); o.legR = new Vector3(sn * A, 0f, 0f);
            // Basan bacak düz, öne savrulan bacak bükük; öne varınca diz düzelir (topuk önce basar).
            float swL = Max(0f, cs), swR = Max(0f, -cs);
            o.knL = new Vector3(4f + Pow(swL, 1.35f) * 48f * k * gait.step, 0f, 0f);
            o.knR = new Vector3(4f + Pow(swR, 1.35f) * 48f * k * gait.step, 0f, 0f);

            bool leftFixed = look.role is Role.Waiter or Role.Inspector or Role.Accountant;
            bool rightFixed = look.role == Role.Janitor;
            float drop = lean * .6f;
            if (!leftFixed)
            {
                o.shL = new Vector3(sn * 30f * s.arms * k * gait.arms - drop, 0f, -gait.shoulders);
                o.elL = new Vector3(-18f - Max(0f, -sn) * 22f * s.arms * gait.arms, 0f, 0f);
            }
            if (!rightFixed)
            {
                o.shR = new Vector3(-sn * 30f * s.arms * k * gait.arms - drop, 0f, gait.shoulders);
                o.elR = new Vector3(-18f - Max(0f, sn) * 22f * s.arms * gait.arms, 0f, 0f);
            }
            if (gaitKind == GaitKind.Tourist) o.head.y += Sin(t * .85f + gaitPhase) * 36f;

            ApplyTipsy(ref o, Max(tipsy, HasGlass ? .35f : 0f));
        }

        void ApplyIdle(ref Pose o)
        {
            // Ağırlık bir bacaktan ötekine geçer; kalça yana 1-1.5 cm (z açılarıyla).
            float u = (t + idleShiftOffset) / idleShiftPeriod, n = Floor(u), f = u - n;
            float side = ((int)n & 1) == 0 ? 1f : -1f;
            float w = Lerp(-side, side, SmoothStep(0f, 1f, Clamp01(f / .24f))) * idleShiftAmp;
            float roll = w * 3.6f;
            o.hips.z += roll; o.torso.z -= roll * .55f;
            o.legL.z -= roll; o.legR.z -= roll;
            float bendL = Max(0f, -w) * 9f, bendR = Max(0f, w) * 9f;
            o.legL.x -= bendL * .5f; o.knL.x += bendL;
            o.legR.x -= bendR * .5f; o.knR.x += bendR;

            if (gaitKind == GaitKind.Elder) { o.torso.x += 6f; o.head.x -= 6f; o.shL.x -= 6f; o.shR.x -= 6f; }

            // Müşterinin ayaktaki küçük hareketlerini GuestLife yapıyor; Style'ın boş duruşları personelde kalır.
            bool busy = HasGlass || gesture != Gesture.None ||
                look.role is Role.Waiter or Role.Inspector or Role.Accountant or Role.Janitor or Role.Technician;
            if (look.role.IsStaff() && act == Act.Idle && !busy)
            {
                float ua = (t + idleActOffset) / idleActPeriod;
                int slot = FloorToInt(ua);
                float local = (ua - slot) * idleActPeriod;
                int which = ((slot + idleOrder) % 4 + 4) % 4;
                float k = Bump(local, .05f, .45f, 1.55f, 2.05f);
                if (k > 0f)
                {
                    switch (which)
                    {
                        case 0: // saatine bakar
                            o.shR = Vector3.Lerp(o.shR, new Vector3(-56f, -10f, 8f), k);
                            o.elR = Vector3.Lerp(o.elR, new Vector3(-112f, 0f, 0f), k);
                            o.head = Vector3.Lerp(o.head, new Vector3(17f, -16f, 0f), k);
                            o.torso.x += 2f * k; break;
                        case 1: // ellerini önde birleştirir
                            o.shL = Vector3.Lerp(o.shL, new Vector3(-30f, 16f, -5f), k);
                            o.shR = Vector3.Lerp(o.shR, new Vector3(-30f, -16f, 5f), k);
                            o.elL = Vector3.Lerp(o.elL, new Vector3(-72f, 0f, 0f), k);
                            o.elR = Vector3.Lerp(o.elR, new Vector3(-72f, 0f, 0f), k);
                            o.head.x += 4f * k; o.torso.x += 2f * k; break;
                        case 2: // omuz silker
                            o.shL.x -= 14f * k; o.shR.x -= 14f * k;
                            o.shL.z -= 9f * k; o.shR.z += 9f * k;
                            o.elL.x -= 10f * k; o.elR.x -= 10f * k;
                            o.head.x += 3f * k; o.torso.x -= 1.5f * k; break;
                        default: // elleri arkada
                            o.shL = Vector3.Lerp(o.shL, new Vector3(18f, 0f, -14f), k);
                            o.shR = Vector3.Lerp(o.shR, new Vector3(18f, 0f, 14f), k);
                            o.elL = Vector3.Lerp(o.elL, new Vector3(-38f, 0f, 46f), k);
                            o.elR = Vector3.Lerp(o.elR, new Vector3(-38f, 0f, -46f), k); break;
                    }
                }
            }
            if (tipsy > 0f || HasGlass)
            {
                float tp = Clamp01(Max(tipsy, HasGlass ? .35f : 0f));
                o.torso.z += (Sin(t * 2.1f + seed * 1.7f) * 5f + Sin(t * 1.3f + seed) * 2f) * tp;
                o.hips.z -= Sin(t * 2.1f + seed * 1.7f) * 2f * tp;
            }
        }

        partial void Style(ref Pose o, float cyc)
        {
            if (figure == null || !GameMode.HouseEdge) return;
            EnsureGait();
            if (gaitAgent)
            {
                float d = gaitAgent.drunk > 0f ? Clamp01(gaitAgent.drunk / 6f) : 0f;
                if (d > 0f) { tipsy = Max(tipsy, d); tipsyFromAgent = true; }
                else if (tipsyFromAgent) { tipsy = 0f; tipsyFromAgent = false; }
            }

            // Oturup kalkma: gövde yüksekliği ve pozu ilerlemeye bağlı.
            float slow = Sin(t * .6f + seed * 3f);
            float amount = -1f;
            if (rising > 0f) amount = sitting >= 0f ? Min(Clamp01(sitting), 1f - Clamp01(rising)) : 1f - Clamp01(rising);
            else if (sitting >= 0f && (sitting < 1f || !SitAct)) amount = Clamp01(sitting);
            if (amount > 0f)
            {
                // Ayakta duruşun kendisiyle (ağırlık geçişi dahil) başla: s=0 ile arada sıçrama olmasın.
                Pose stand = o;
                if ((act is Act.Idle or Act.Look or Act.Post) && !seated) ApplyIdle(ref stand);
                Pose seat = new Pose();
                SeatedTarget(ref seat, slow);
                float k = SmoothStep(0f, 1f, amount);
                o = Mix(stand, seat, k);
                float peak = Sin(amount * PI);
                o.torso.x += 16f * peak; o.head.x -= 7f * peak;
                o.shL.x -= 10f * peak; o.shR.x -= 10f * peak;
                return;
            }

            if (act is Act.Walk or Act.Serve) { StyleWalk(ref o); return; }
            if ((act is Act.Idle or Act.Look or Act.Post) && !seated) { ApplyIdle(ref o); return; }

            if (gaitKind == GaitKind.Elder)
            {
                float b = seated ? 4f : 5f;
                o.torso.x += b; o.head.x -= b; o.shL.x -= b; o.shR.x -= b;
            }
        }
    }
}
