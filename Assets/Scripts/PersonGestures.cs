using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kısa hareketler: küçük kazanç, küçük kayıp, bardağı uzatma ve alma, kapıda durdurma, kavgayı ayırma, içki hazırlama, kasada para verme ve alma.
    public enum Gesture { None, Win, Lose, Give, Stop, Take, Part, Mix, Pay, Collect }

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
        const float GlassStep = 2.1f; // tepsideki bardakların arası (radyan)
        static void Plate(MeshKit k) => k.Lathe(new Vector2[] { new(0, 0), new(.15f, 0), new(.165f, .018f), new(.155f, .018f), new(.145f, .008f), new(0, .008f) }, 22, Pal.Steel);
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

        void Show(int color)
        {
            if (glass && color == glassColor) return;
            if (glass) { glass.gameObject.SetActive(false); if (Application.isPlaying) Destroy(glass.gameObject); else DestroyImmediate(glass.gameObject); }
            glass = Glass(color, transform).transform; glassColor = color;
        }

        /// Süreleri ilerletir. Oyun dururken çağrılmaz.
        public void Advance(float dt)
        {
            glassLeft = Max(0, glassLeft - dt); passAt += dt; TurnTray(dt);
            if (gesture == Gesture.None) return;
            gestureAt += dt;
            if (gesture == Gesture.Mix && gestureAt >= ServeAt) { Serve(); return; }
            if (gestureAt < gestureFor) return;
            if (gesture == Gesture.Give) PutBack(); // sipariş yarıda düştü
            gesture = Gesture.None;
        }

        // ---------- poz ----------
        static void To(ref Vector3 a, float x, float y, float z, float k) => a = Vector3.Lerp(a, new Vector3(x, y, z), k);

        /// Hareketleri ve bardağı hedef pozun üstüne ekler.
        void AddGesture(ref Pose o, float cyc)
        {
            sip = act == Act.Drink ? Bump(Repeat(cyc, 7), 0, .7f, 1.7f, 2.3f) : 0;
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
                case Gesture.Collect: Collect(ref o); break;
                // eliyle durdurur, sonra dışarıyı gösterir
                case Gesture.Stop:
                    {
                        float away = SmoothStep(0, 1, (p - .5f) / .2f);
                        To(ref o.shR, Lerp(-92, -78, away), Lerp(0, 62, away), 4, k); To(ref o.elR, Lerp(-26, -4, away), 0, 0, k);
                        o.torso.x += 4 * k; o.head = Vector3.Lerp(o.head, new Vector3(4, Sin(gestureAt * 8) * 14, 0), k); break;
                    }
            }
        }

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

        static MoodFace? FaceOf(Gesture g) => g switch { Gesture.Win => MoodFace.Happy, Gesture.Lose => MoodFace.Sad, _ => null };
    }
}
