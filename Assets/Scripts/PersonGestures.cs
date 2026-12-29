using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kısa hareketler: küçük kazanç, küçük kayıp, bardağı uzatma ve alma, kapıda durdurma, kavgayı ayırma, içki hazırlama, kasada para verme ve alma, kadeh kaldırma, selam, sandalye tutma.
    public enum Gesture { None, Win, Lose, Give, Stop, Take, Part, Mix, Pay, Collect, Toast, Bow, Chair, Fetch }

    /// Yapılan işin (Act) üstüne binen kısa hareketler ve elden ele geçen bardak (#558, yalnız House Edge). Yalnız görüntüdür.
    public partial class PersonBody
    {
        /// Tepsideki bardak sayısı ve bardağın elde kalma süresi (saniye). Öneri.
        public const int FullTray = 3; public const float GlassSeconds = 20;
        static readonly Pal[] Drinks = { Pal.Orange, Pal.Red, Pal.Yellow };

        Gesture gesture; float gestureAt, gestureFor;
        /// Şu an sürüyor olan kısa hareket.
        public Gesture Doing => gesture;

        Transform glass; int glassColor = -1; float glassLeft, sip;
        readonly GameObject[] onTray = new GameObject[FullTray]; int lifted = -1;

        /// Elinde servis edilen bardak var.
        public bool HasGlass => glassLeft > 0;
        /// Bardak şu an görünüyor mu (galeri ve testler).
        public bool GlassShown => glass && glass.gameObject.activeSelf;
        /// Tepside kalan bardak.
        public int TrayGlasses { get { int n = 0; for (int i = 0; i < FullTray; i++) if ((i != lifted || GlassWaits) && onTray[i] && onTray[i].activeSelf) n++; return n; } }

        public void Play(Gesture g, float seconds) => (gesture, gestureAt, gestureFor) = (g, 0, seconds);

        // ---------- garson ----------
        /// House Edge tepsisi: bardaklar tek tek eksilir.
        void MakeTray()
        {
            var (m, s) = PersonMesh.Get("tray plate", Plate);
            tray = Mats.Spawn("Tray", m, s, transform).transform;
            for (int i = 0; i < FullTray; i++)
            {
                float a = i * GlassStep;
                onTray[i] = Glass(i, tray);
                onTray[i].transform.localPosition = new Vector3(Sin(a) * .08f, .008f, Cos(a) * .08f);
            }
        }
        GameObject cover;
        /// Tepside kapaklı tabak (#1005): bardaklar o sırada görünmez, tabak verilince eskisi gibi durur.
        internal bool Covered => cover && cover.activeSelf;
        internal void Cover(bool on)
        {
            if (on == Covered || !tray) return;
            if (cover && cover.TryGetComponent<Renderer>(out var seen)) seen.enabled = true;
            if (!cover) { var (m, s) = PersonMesh.Get("cloche", Shapes.Cloche); cover = Mats.Spawn("Cloche", m, s, tray); cover.transform.localPosition = new Vector3(0, .008f, 0); }
            PutBack();
            cover.SetActive(on);
            foreach (var g in onTray) if (g && g.TryGetComponent<Renderer>(out var r)) r.enabled = !on;
        }
        /// Tabak masaya geçti: tepsi, kapak geri gelene (Cover(false)) kadar boş görünür.
        internal void HideCover() { if (Covered && cover.TryGetComponent<Renderer>(out var r)) r.enabled = false; }
        /// Tepsideki tabağın yeri, dünyada.
        internal Vector3 PlateAt => tray ? tray.TransformPoint(new Vector3(0, .008f, 0)) : transform.position + Vector3.up * .6f;
        const float GlassStep = 2.1f; // tepsideki bardakların arası (radyan)
        static void Plate(MeshKit k) => k.Lathe(new Vector2[] { new(0, 0), new(.15f, 0), new(.165f, .018f), new(.155f, .018f), new(.145f, .008f), new(0, .008f) }, 22, Pal.Steel);
        /// Tepside i. bardak duruyor mu, yeri nerede (#1002)?
        internal bool OnTray(int i) => onTray[i] && onTray[i].activeSelf;
        internal Vector3 TraySlot(int i) => onTray[i] ? onTray[i].transform.position : transform.position;
        internal static GameObject SpareGlass(int color, Transform parent) => Glass(color, parent);
        Vector3 fetchAt;
        /// Sağ elini alınan bardağa götürür (#1002). at: bardağın o anki yeri, dünyada.
        internal void Fetch(Vector3 at) { fetchAt = at; if (gesture != Gesture.Fetch) Play(Gesture.Fetch, Tycoon.WindowGlasses.Seconds); }
        static GameObject Glass(int color, Transform parent)
        {
            var (m, s) = PersonMesh.Get("glass" + color, k => Tumbler(k, Drinks[color]));
            return Mats.Spawn("Glass", m, s, parent);
        }
        /// Bardaki viski bardağının dolusu (#648): dibi ve ağzı açık renk, gövdesi saydam, içki dolu yerinde kendi rengiyle parlar, üstü saydam cam.
        static void Tumbler(MeshKit k, Pal drink)
        {
            k.Lathe(new Vector2[] { new(0, 0), new(.023f, 0), new(.0235f, .007f), new(0, .007f) }, 12, Pal.GlassClear);
            k.Lathe(new Vector2[] { new(0, .007f), new(.0232f, .007f), new(.0252f, .044f), new(0, .044f) }, 12, Palette.Bottle(drink));
            k.Lathe(new Vector2[] { new(.0255f, .067f), new(.0275f, .0685f), new(.0255f, .07f) }, 12, Pal.GlassClear);
            k.S = Sub.Glass; k.Lathe(new Vector2[] { new(.0253f, .044f), new(.0268f, .068f) }, 12, Pal.White);
        }

        internal void EmptyTray() { PutBack(); foreach (var g in onTray) if (g) g.SetActive(false); }
        public void FillTray() { foreach (var g in onTray) if (g) g.SetActive(true); lifted = -1; }

        /// Uzatma süresinin kaçta kaçında el bardağa varır ve bardak tepsiden kalkar. Eski gövdede hemen. Öneri.
        public float GrabAt => figure != null ? .3f : 0;
        /// Uzatmaya başladı ama eli daha bardağa varmadı: bardak tepside.
        public bool GlassWaits => lifted >= 0 && gestureAt < GrabAt * gestureFor;
        /// Alınma sırası: önce sağ ele yakın olan.
        static readonly int[] LiftOrder = { 1, 2, 0 };
        /// Tepsiden bir bardak alıp uzatmaya başlar. Bardak, el ona varana kadar tepside kalır.
        public void LiftGlass(float seconds)
        {
            PutBack();
            foreach (int i in LiftOrder) if (lifted < 0 && onTray[i] && onTray[i].activeSelf) lifted = i;
            Play(Gesture.Give, seconds);
        }
        /// Verilemeyen bardak tepsiye döner.
        public void PutBack() { if (lifted >= 0) onTray[lifted].SetActive(true); lifted = -1; }
        /// Uzattığı bardak karşısındakinin eline geçer.
        public void HandTo(PersonBody guest)
        {
            if (lifted < 0) return;
            guest.GiveGlass(GlassSeconds, lifted);
            guest.PassFrom(this, .3f);
            onTray[lifted].SetActive(false);
            lifted = -1;
        }

        // ---------- müşteri ----------
        /// color verilmezse elindeki bardak tazelenir, yoksa ilk renk gelir.
        public void GiveGlass(float seconds, int color = -1)
        {
            Show(color >= 0 ? color : Max(0, glassColor));
            glassLeft = seconds;
        }
        public void DropGlass() => glassLeft = 0;

        /// Kadeh kaldırmanın süresi (saniye).
        public const float ToastSeconds = 1.6f;
        /// İkram (#919): bardağını tazeler ve kaldırır. Elleri başka işteyse (bardak alıyor, para veriyor) dokunmaz.
        public bool Toast(int color)
        {
            if (gesture is not (Gesture.None or Gesture.Win or Gesture.Lose)) return false;
            GiveGlass(GlassSeconds, HasGlass ? -1 : color);
            Play(Gesture.Toast, ToastSeconds);
            return true;
        }

        /// Dans ediyor (#767): kollarını DanceMove götürür, telefona bakmaz, elindeki bardaktan içmez.
        [System.NonSerialized] public bool dancing;
        /// Kollar dışarıdan götürüldükten sonra bardak yeniden ele oturur.
        public void HoldGlass() { if (glass) PlaceGlass(); }

        void Show(int color)
        {
            if (glass && color == glassColor) return;
            if (glass) { glass.gameObject.SetActive(false); if (Application.isPlaying) Destroy(glass.gameObject); else DestroyImmediate(glass.gameObject); }
            glass = Glass(color, transform).transform; glassColor = color;
        }

        /// Süreleri ilerletir. Oyun dururken çağrılmaz.
        public void Advance(float dt)
        {
            glassLeft = Max(0, glassLeft - dt); passAt += dt; TurnTray(dt); AdvanceTea(dt);
            if (gesture == Gesture.None) return;
            gestureAt += dt;
            if (gesture == Gesture.Part && gestureAt >= gestureFor) partLeft = partRight = null;
            if (gesture == Gesture.Mix && gestureAt >= ServeAt) { Serve(); return; }
            if (gestureAt < gestureFor) return;
            if (gesture == Gesture.Give) PutBack(); // sipariş yarıda düştü
            gesture = Gesture.None;
        }

        // ---------- kavga ----------
        internal PersonBody rival;
        internal float exchange, retreat = -1;
        internal bool second;
        float chestDepth;
        bool Boxing => Drawn && act == Act.Fight && rival && rival.Drawn;
        float ScaleY => transform.lossyScale.y;
        internal float ChestDepth => chestDepth > 0 ? chestDepth :
            chestDepth = Max(.105f, figure.Front(0, shR.localPosition.y * .74f));
        float ShoulderY => figure.joints[4].y - .012f;
        internal float ContactY(float from) => Clamp(from, figure.joints[0].y + .12f, ShoulderY - .018f);

        // Yumruk avuçtan ileride. Kısa kol mesafeyi belirler.
        internal float FistOverhang => Max(0, -figure.handR.wrist.y + figure.FistLength(true) - ToHand);
        float RangeTo(PersonBody other)
        {
            Vector3 shoulder = Quaternion.Euler(11, -26, 0) * shR.localPosition;
            float y = (figure.joints[0].y - .012f + shoulder.y) * ScaleY;
            float dy = y - other.ContactY(y / other.ScaleY) * other.ScaleY;
            float arm = (elR.localPosition.magnitude + Palm.magnitude - .008f) * ScaleY;
            float dx = shoulder.x * ScaleY;
            return (shoulder.z + Lunge + FistOverhang + .009f) * ScaleY + other.ChestDepth * other.ScaleY
                + Sqrt(Max(0, arm * arm - dy * dy - dx * dx));
        }
        const float Lunge = .11f; // vururken gövde bu kadar öne gider, ayaklar yerinde kalır
        internal float FightGap(PersonBody other) => Max(.43f * Max(ScaleY, other.ScaleY), Min(RangeTo(other), other.RangeTo(this)));

        internal float backStep;
        void StepBack(ref Pose o)
        {
            float u = retreat, a = Clamp01(2 * u), b = Clamp01(2 * u - 1);
            float step = Min(backStep, .24f);
            o = default;
            o.y = -.012f - .024f * Sin(PI * u);
            Plant(ref o, (u - a) * step, (u - b) * step, .035f * Sin(PI * a), .035f * Sin(PI * b));
            float k = SmoothStep(1, 0, u);
            o.torso.x = -7 * k;
            o.shL = new Vector3(-25 * k, 0, -10 - 22 * k);
            o.shR = new Vector3(-25 * k, 0, 10 + 22 * k);
            o.elL.x = o.elR.x = -12 - 58 * k;
        }

        void Box(ref Pose o)
        {
            float beat = Repeat(exchange + (second ? .6f : 0), 1.2f);
            float load = SmoothStep(0, 1, Bump(beat, 0, .16f, .2f, .32f));
            float hit = SmoothStep(0, 1, Bump(beat, .19f, .32f, .41f, .59f));
            float recoil = SmoothStep(0, 1, Bump(beat, .92f, 1.05f, 1.08f, 1.2f));
            o = default;
            o.y = -.022f - .016f * hit;
            o.z = Lunge * hit - .035f * load - .05f * recoil;
            Plant(ref o, .05f - o.z, -.05f - o.z);
            o.torso = new Vector3(11 * hit - 17 * recoil, 32 * load - 26 * hit, 6 * recoil);
            o.head = new Vector3(4 - o.torso.x, -o.torso.y, -9 * recoil);
            float h = ShoulderY;
            Arm(ref o, false, new Vector3(-shR.localPosition.x + .01f, h - .01f, o.z + .19f), .35f, -.9f);
            Vector3 guard = new(shR.localPosition.x + .02f + .05f * load, h - .03f - load * .05f, o.z + .18f - .17f * load);
            Vector3 from = StaffTorsoPoint(o, shR.localPosition);
            float y = from.y * ScaleY;
            float gap = Vector3.Distance(transform.position, rival.transform.position);
            Vector3 target = new(0, rival.ContactY(y / rival.ScaleY) * rival.ScaleY / ScaleY,
                (gap - rival.ChestDepth * rival.ScaleY) / ScaleY);
            // yumruk avucun önünde: aşağı vururken de göğse o kadar kala durur
            target -= (target - from).normalized * (FistOverhang + .009f);
            Arm(ref o, true, Vector3.Lerp(guard, target, hit), .6f, -.7f);
            askL = askR = HandShape.Fist;
        }

        // ---------- kapıya götürme (#929) ----------
        /// Tuttuğu kişi ve onu tutan fedai (Agent.Escort).
        internal PersonBody holding, heldBy;

        /// Sol elin tuttuğu yer: sağ omzun arkası. Sağ elinki: sağ üst kolun dışı. Avuç dışarıda kalır, içine girmez.
        Vector3 GripShoulder => holding.shR.position + holding.transform.TransformVector(new Vector3(-.03f, .02f, -.07f));
        Vector3 GripArm => Vector3.Lerp(holding.shR.position, holding.elR.position, .55f) + holding.transform.TransformVector(new Vector3(.045f, 0, -.03f));
        /// Ellerin tuttukları yere en büyük uzaklığı (testler), metre.
        internal float GripMiss => holding ? Max((elL.TransformPoint(Palm) - GripShoulder).magnitude, (elR.TransformPoint(Palm) - GripArm).magnitude) : 0;

        /// Bir eli omzunda, öteki kolunda: arada bir öne iter.
        void HoldGuest(ref Pose o)
        {
            float shove = Bump(Repeat(t, 1.1f), 0, .16f, .24f, .5f);
            o.torso = new Vector3(12 + 4 * shove, 0, 0);
            o.head = new Vector3(2, 0, 0);
            Reach(ref o, false, transform.InverseTransformPoint(GripShoulder), 1);
            Reach(ref o, true, transform.InverseTransformPoint(GripArm), 1);
            askL = askR = HandShape.Relaxed;
        }

        /// İtilen kişi öne eğik yürür, başı önünde, elleri boş olduğunu göstermek için önde açıktır.
        void BeHeld(ref Pose o)
        {
            float shove = Bump(Repeat(heldBy.t, 1.1f), .04f, .2f, .28f, .6f), shake = Sin(t * 5);
            o.torso = new Vector3(10 + 7 * shove, o.torso.y * .5f, 0);
            o.head = new Vector3(10 - 14 * shove, Sin(t * 1.9f) * 24, 0);
            o.shL = new Vector3(-34 - 10 * shove, 0, -16);
            o.shR = new Vector3(-34 - 10 * shove, 0, 16);
            o.elL = new Vector3(-72 + shake * 6, 0, 0);
            o.elR = new Vector3(-72 - shake * 6, 0, 0);
            askL = askR = HandShape.Flat;
        }

        // ---------- poz ----------
        static void To(ref Vector3 a, float x, float y, float z, float k) => a = Vector3.Lerp(a, new Vector3(x, y, z), k);

        float joinAt = float.NegativeInfinity;
        internal void JoinCheer(float delay) => joinAt = t + delay;

        // Dirsek öne savrulmadan yumruk kulağın yanından yükselir.
        void Pump(ref Vector3 shoulder, ref Vector3 elbow, bool right, float angle)
        {
            var sh = right ? shR : shL;
            var el = right ? elR : elL;
            float side = right ? 1 : -1;
            float spread = Clamp((.25f - Abs(sh.localPosition.x) - Abs(el.localPosition.x)) / el.localPosition.magnitude, 0, .6f);
            float roll = side * Asin(spread);
            shoulder = new Vector3(-angle, 0, roll * Rad2Deg);
            elbow = new Vector3(angle - 179, 0, Atan(Cos(angle * Deg2Rad) * Tan(roll)) * Rad2Deg);
        }

        void Reaction(ref Pose o, bool win, bool full, bool watching)
        {
            float at = watching ? t - joinAt : full ? t : gestureAt;
            float duration = watching ? 1.2f : gestureFor;
            float k = full ? 1 : SmoothStep(0, 1, Bump(at, 0, .28f, duration - .32f, duration));
            float beat = .5f + .5f * Sin(at * (8 + Repeat(seed, 3)) + seed);
            float side = Repeat(seed, 2) < 1 ? -1 : 1;
            if (seated)
            {
                // Güçlü kayıpta da kalça taburede, ayaklar önde kalır.
                if (act == Act.Sad) SeatedTarget(ref o, Sin(t * .6f + seed * 3));
                o.z = -.035f;
            }
            o.hips = Vector3.zero;
            o.torso = new Vector3(3, 0, 0);
            if (win)
            {
                float lift = (seated ? .022f : .046f) * (.55f + .45f * beat);
                if (full) o.y = seated ? seatHeight + .085f - HipHeight : 0;
                o.y += lift * k;
                o.torso.x -= 9 * k;
                To(ref o.head, -9 + 5 * beat, side * 6, side * 4, k);
                float high = 160 + 17 * beat, low = 65 + 28 * (1 - beat); // yumruk yüzün önünde değil, başın üstünde
                Pump(ref o.shL, ref o.elL, false, Lerp(24, full || side < 0 || watching ? high : low, k));
                Pump(ref o.shR, ref o.elR, true, Lerp(24, full || side > 0 ? high : low, k));
                askL = askR = HandShape.Fist;
            }
            else
            {
                o.torso.x += (seated ? 16 : 21) * k;
                To(ref o.head, 29 + 5 * beat, side * Sin(at * 8) * 16, side * 5, k);
                o.shL = new Vector3(-12, 0, -6); o.shR = new Vector3(-12, 0, 6);
                o.elL = o.elR = new Vector3(Lerp(-34, -12, k), 0, 0);
                askL = askR = HandShape.Relaxed;
            }
        }

        /// Hareketleri ve bardağı hedef pozun üstüne ekler.
        void AddGesture(ref Pose o, float cyc)
        {
            if (dancing) { sip = 0; return; }
            sip = act == Act.Drink ? Bump(Repeat(cyc, 7), 0, .7f, 1.7f, 2.3f) : 0;
            if (figure != null && GameMode.HouseEdge && !look.role.IsStaff())
            {
                bool playing = act is Act.PlayTable or Act.PlaySlot;
                bool full = act is Act.Cheer or Act.Sad && (seated || gaitAgent && gaitAgent.Using);
                bool watching = playing && gesture == Gesture.None && gaitAgent && gaitAgent.Glancing && t >= joinAt && t < joinAt + 1.2f;
                if (full || watching || (playing || act is Act.Idle or Act.Sit) && gesture is Gesture.Win or Gesture.Lose)
                {
                    Reaction(ref o, full ? act == Act.Cheer : watching || gesture == Gesture.Win, full, watching);
                    return;
                }
            }
            bool strong = act is Act.Cheer or Act.Sad or Act.Fight;
            if (HasGlass && !strong && act != Act.Drink)
            {
                sip = Bump(Repeat(cyc, 6), 1, 1.6f, 2.6f, 3.2f);
                if (!seated) { To(ref o.shL, -26, 8, -8, 1); To(ref o.elL, -66, 0, 0, 1); }
                To(ref o.shL, -66, 14, -4, sip); To(ref o.elL, -118, 0, 0, sip); o.head.x -= sip * 14;
            }
            if (gesture == Gesture.None || strong) return;

            float k = Bump(gestureAt, 0, .18f, gestureFor - .25f, gestureFor), p = gestureAt / Max(.01f, gestureFor);
            switch (gesture)
            {
                // yumruğunu sıkıp başını sallar
                case Gesture.Win:
                    To(ref o.shR, -62 + Sin(gestureAt * 14) * 12, -6, 12, k); To(ref o.elR, -112, 0, 0, k);
                    o.torso.x -= 6 * k; o.head.x += (-10 + Sin(gestureAt * 14) * 9) * k; break;
                // omuzları düşer, başını iki yana sallar
                case Gesture.Lose:
                    o.torso.x += 7 * k; o.y -= .012f * k; o.head.x += 18 * k; o.head.y = Lerp(o.head.y, Sin(gestureAt * 9) * 16, k);
                    o.shL.z = Lerp(o.shL.z, 3, k); o.shR.z = Lerp(o.shR.z, -3, k); break;
                // tepsiden alır, sonra uzatır
                case Gesture.Give when figure != null: GiveFromTray(ref o, p, k); break;
                case Gesture.Give:
                    {
                        float reach = SmoothStep(0, 1, (p - .2f) / .3f);
                        To(ref o.shR, Lerp(-44, -76, reach), Lerp(-40, 0, reach), 4, k); To(ref o.elR, Lerp(-82, -14, reach), 0, 0, k);
                        o.torso.x += 9 * reach * k; o.head.x += 8 * k;
                        if (Meeting() is { } at) Reach(ref o, true, at, reach * k);
                        break;
                    }
                case Gesture.Take: TakeGlass(ref o); break;
                case Gesture.Part: PartFight(ref o, k); break;
                case Gesture.Pay: Pay(ref o); break;
                // bardağı tutan el omuzun üstüne kalkar, bir an durur, iner
                case Gesture.Toast:
                    {
                        bool right = act == Act.Drink; float up = SmoothStep(0, 1, k);
                        Reach(ref o, right, new Vector3(right ? .13f : -.13f, HipHeight + o.y + .47f + .012f * Sin(gestureAt * 7), o.z + .2f), up);
                        sip *= 1 - up; o.torso.x -= 4 * up; o.head.x -= 9 * up; break;
                    }
                case Gesture.Collect: Collect(ref o); break;
                // sağ eli göğsünde, hafifçe eğilir
                case Gesture.Bow:
                    {
                        float down = SmoothStep(0, 1, k);
                        o.torso.x += 20 * down; o.head.x += 10 * down;
                        Reach(ref o, true, StaffTorsoPoint(o, new Vector3(-.02f, shR.localPosition.y - .12f, .15f)), down); break;
                    }
                // pencereden bardağı alıp tepsisine koyar
                case Gesture.Fetch: o.torso.x += 7 * k; o.head.x += 8 * k; Reach(ref o, true, transform.InverseTransformPoint(fetchAt + Vector3.up * .035f) - new Vector3(0, 0, .03f), k); break;
                // iki eli sırtlıkta, önce geri çeker, sonra bırakır
                case Gesture.Chair:
                    {
                        float hold = SmoothStep(0, 1, k); var back = transform.InverseTransformPoint(chairAt); back.z = Min(back.z, .4f);
                        back.z -= .06f * SmoothStep(0, 1, p / .4f);
                        o.torso.x += 14 * hold; o.head.x += 12 * hold;
                        Reach(ref o, false, back + new Vector3(-.09f, 0, 0), hold); Reach(ref o, true, back + new Vector3(.09f, 0, 0), hold); break;
                    }
                // eliyle durdurur, sonra dışarıyı gösterir
                case Gesture.Stop:
                    {
                        if (figure != null && GameMode.HouseEdge) { StopGuest(ref o); break; }
                        float away = SmoothStep(0, 1, (p - .5f) / .2f);
                        To(ref o.shR, Lerp(-92, -78, away), Lerp(0, 62, away), 4, k); To(ref o.elR, Lerp(-26, -4, away), 0, 0, k);
                        o.torso.x += 4 * k; o.head = Vector3.Lerp(o.head, new Vector3(4, Sin(gestureAt * 8) * 14, 0), k); break;
                    }
            }
        }

        Vector3 chairAt;
        /// Sandalyenin arkasını iki eliyle tutar (#933). at: sırtlığın üstü, dünyada.
        internal void HoldChair(Vector3 at, float seconds) { chairAt = at; Play(Gesture.Chair, seconds); }

        /// Garson tepsiyi önüne getirir, sağ eliyle bardağı tutar, sonra müşteriye uzatır.
        void GiveFromTray(ref Pose o, float p, float k)
        {
            float near = SmoothStep(0, 1, p / (GrabAt * .75f)) * k, reach = SmoothStep(0, 1, (p - GrabAt - .04f) / .24f);
            float at = near * (1 - reach);
            o.torso.x += (6 * at + 9 * reach) * k; o.torso.y -= 16 * at; o.head.x += (14 * at + 8 * reach) * k; o.head.y -= 6 * at;
            Reach(ref o, false, Vector3.Lerp(TrayHold, TrayNear, at), 1);
            if (lifted >= 0) Reach(ref o, true, GlassGrip(lifted), near);
            To(ref o.shR, -76, 0, 4, reach * k); To(ref o.elR, -14, 0, 0, reach * k);
            if (Meeting() is { } meet) Reach(ref o, true, meet, reach * k);
        }

        /// Avucun tepsideki bardağı tuttuğu yer, bedenin kendi ölçüsünde (InHand'in tersi).
        Vector3 GlassGrip(int i) => transform.InverseTransformPoint(onTray[i].transform.TransformPoint(new Vector3(0, .035f, 0))) - new Vector3(0, 0, .03f);

        /// Muhasebecinin işi: deftere yazar, sonra kasaları göstererek sayar ve başıyla onaylar.
        void CountBoxes(ref Pose o, float cyc)
        {
            float count = Bump(Repeat(cyc, 9), 5, 5.5f, 8.3f, 8.8f), beat = Sin(t * 5);
            o.shR = Vector3.Lerp(new Vector3(-46, -26 + Sin(t * 11) * 4, 0), new Vector3(-84 + beat * 7, Sin(t * 1.25f) * 16, 4), count);
            o.elR = Vector3.Lerp(new Vector3(-72 + Sin(t * 13) * 5, 0, 0), new Vector3(-16, 0, 0), count);
            o.head = Vector3.Lerp(new Vector3(24, -8, 0), new Vector3(beat * 5, Sin(t * 1.25f) * 16, 0), count);
        }

        /// Garsonun uzattığı ve müşterinin içtiği bardak elde durur, hep dik kalır, içerken ağza eğilir.
        void PlaceGlass()
        {
            if (look.role == Role.Bartender) { PlaceBar(); return; }
            bool giving = lifted >= 0 && gesture == Gesture.Give;
            bool holds = GameMode.HouseEdge && act != Act.Fight && !look.role.IsStaff() && (HasGlass || act == Act.Drink);
            // el bardağa varana kadar bardak tepside durur
            if (giving && figure != null)
            {
                bool grabbed = !GlassWaits;
                if (onTray[lifted].activeSelf == grabbed) onTray[lifted].SetActive(!grabbed);
                giving = grabbed;
            }
            else if (giving) onTray[lifted].SetActive(false);
            if (giving) Show(lifted);
            else if (holds && !glass) Show(0);
            if (!glass) return;
            if (glass.gameObject.activeSelf != (giving || holds)) glass.gameObject.SetActive(giving || holds);
            if (!giving && !holds) return;
            var hand = GlassHand;
            glass.rotation = transform.rotation * Quaternion.Euler(giving ? 0 : -38 * sip, 0, 0);
            float up = giving && figure != null ? SmoothStep(0, 1, (gestureAt / Max(.01f, gestureFor) - GrabAt) / .12f) : 1; // tepsiden ele geçiş
            glass.localScale = Vector3.one * Lerp(1, 1.3f, up);
            var at = InHand(hand);
            if (up < 1) at = Vector3.Lerp(onTray[lifted].transform.position, at, up);
            if (giver && passAt < passFor)
            {
                var from = giver.HandedFrom; at = Vector3.Lerp(from, at, SmoothStep(0, 1, passAt / passFor));
                if (giver.look.role == Role.Bartender) at.y = Max(at.y, from.y); // tezgâhın üstünde kayar
            }
            else giver = null;
            glass.position = at;
        }

        Vector3 InHand(Transform hand) => hand.TransformPoint(Palm) + transform.TransformVector(new Vector3(0, 0, .03f)) - glass.TransformVector(new Vector3(0, .035f, 0));
        /// Verdiği bardağın elinden çıktığı yer: barmende tezgâh, garsonda sağ el.
        Vector3 HandedFrom => !glass ? transform.position : look.role == Role.Bartender ? glass.position : InHand(elR);

        static MoodFace? FaceOf(Gesture g) => g switch { Gesture.Win or Gesture.Toast => MoodFace.Happy, Gesture.Lose => MoodFace.Sad, _ => null };
    }
}
