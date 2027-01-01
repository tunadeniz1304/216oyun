using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Elin bir noktaya uzandığı hareketler (#609, yalnız House Edge): bardağı elden ele geçirme, barmenin içki hazırlaması,
    /// kavgayı ayırma ve müdürün telefonla eski mekânı izlemesi. Yalnız görüntüdür.
    public partial class PersonBody
    {
        // ---------- uzanma ----------
        const float UpperArm = .155f, ToHand = .175f, HipHeight = .42f;
        static readonly Vector3 Palm = new(0, -ToHand, .012f);

        /// Eli, bedenin kendi ölçüsündeki noktaya götürür; yetişemezse o yöne uzatır. Gövdenin son hâli belli olunca çağrılır.
        void Reach(ref Pose o, bool right, Vector3 at, float k)
        {
            var d = Quaternion.Inverse(Quaternion.Euler(o.hips) * Quaternion.Euler(o.torso)) * (at - new Vector3(0, HipHeight + o.y + FigureLift(o), o.z)) - (right ? shR : shL).localPosition;
            float far = Max(.01f, d.magnitude), r = Clamp(far, .06f, UpperArm + ToHand - .004f);
            float bend = PI - Acos(Clamp((UpperArm * UpperArm + ToHand * ToHand - r * r) / (2 * UpperArm * ToHand), -1, 1));
            float ahead = Atan2(ToHand * Sin(bend), UpperArm + ToHand * Cos(bend)), up = Acos(Clamp(-d.y / far, -1, 1));
            float x = (ahead - up) * Rad2Deg, y = Atan2(d.x, d.z) * Rad2Deg;
            if (right) { To(ref o.shR, x, y, 0, k); To(ref o.elR, -bend * Rad2Deg, 0, 0, k); }
            else { To(ref o.shL, x, y, 0, k); To(ref o.elL, -bend * Rad2Deg, 0, 0, k); }
        }

        // ---------- bardağı elden ele geçirme ----------
        /// Uzatma süresinin kaçta kaçında eller buluşur ve bardak geçer. Öneri.
        public const float MeetAt = .65f;
        PersonBody partner, giver; float passAt, passFor;

        /// Alırken barda içen sağ eliyle, ötekiler sol eliyle tutar.
        Transform GlassHand => gesture == Gesture.Give || act == Act.Drink ? elR : elL;
        Vector3 Chest => transform.TransformPoint(0, HipHeight + cur.y + .33f, cur.z);
        /// Bardağın sahnedeki yeri (testler ve galeri).
        public Vector3 GlassAt => GlassWaits ? onTray[lifted].transform.position : glass ? glass.position : transform.position;

        /// Karşısındakinin uzattığı bardağa elini uzatır; bardağın kendisi HandTo ile geçer.
        public void TakeFrom(PersonBody who, float seconds)
        {
            Play(Gesture.Take, seconds);
            (partner, who.partner) = (who, this);
        }

        /// Bardak verenin elinden (ya da tezgâhtan) alanın eline yolda kaybolmadan gider.
        void PassFrom(PersonBody who, float seconds) => (giver, passAt, passFor) = (who, 0, seconds);

        /// Ellerin buluşacağı yer, bedenin kendi ölçüsünde. Karşısında kimse yoksa null.
        Vector3? Meeting() => partner ? transform.InverseTransformPoint((Chest + partner.Chest) / 2) : null;

        void TakeGlass(ref Pose o)
        {
            if (Meeting() is not { } at) return;
            float p = gestureAt / Max(.01f, gestureFor), k = SmoothStep(0, 1, (p - .2f) / .3f) * Clamp01((1 - p) / .15f);
            float side = Clamp(Atan2(at.x, at.z) * Rad2Deg, -95, 95);
            o.torso.y = Lerp(o.torso.y, side * .4f, k); o.head.y = Lerp(o.head.y, side * .55f, k);
            Reach(ref o, act == Act.Drink, at, k);
        }

        // ---------- kavgayı ayırma ----------
        internal PersonBody partLeft, partRight;
        bool Parting => Drawn && gesture == Gesture.Part && (partLeft || partRight);
        internal float PartDistance(PersonBody guest)
        {
            float y = ShoulderY * ScaleY;
            float dy = y - guest.ContactY((y + .035f) / guest.ScaleY) * guest.ScaleY + .035f;
            float arm = (elR.localPosition.magnitude - figure.handR.wrist.y - .015f) * ScaleY;
            return (shR.localPosition.x + .024f) * ScaleY + guest.ChestDepth * guest.ScaleY
                + Sqrt(Max(.035f, arm * arm - dy * dy));
        }

        void PushChest(ref Pose o, bool right, PersonBody guest, float k)
        {
            if (!guest) return;
            float side = right ? 1 : -1;
            Vector3 at = transform.InverseTransformPoint(guest.transform.position);
            float y = guest.ContactY((ShoulderY * ScaleY + .035f) / guest.ScaleY);
            at.y = y * guest.ScaleY / ScaleY - .035f;
            at.x -= side * (guest.ChestDepth * guest.ScaleY / ScaleY + .023f);
            // Kol çözücüsü avucu hedefler, açık elde bilek göğse gelir.
            at.x += side * (ToHand + figure.Hand(right).wrist.y);
            Arm(ref o, right, Vector3.Lerp(new Vector3(side * .25f, ShoulderY - .23f, .12f), at, k));
        }

        void OpenPalms()
        {
            // Parmaklar yukarı, avuçlar iki yana.
            var rot = transform.rotation * Quaternion.Euler(0, 0, 180);
            float k = Bump(gestureAt, 0, .2f, gestureFor - .25f, gestureFor);
            if (partLeft && handGoL) handGoL.transform.rotation = Quaternion.Slerp(handGoL.transform.rotation, rot, k);
            if (partRight && handGoR) handGoR.transform.rotation = Quaternion.Slerp(handGoR.transform.rotation, rot, k);
        }

        /// İki yanındakileri açık kollarıyla geri iter, bir ona bir ötekine bakar.
        void PartFight(ref Pose o, float k)
        {
            if (Parting)
            {
                o = default;
                o.y = -.012f;
                Plant(ref o, 0, 0);
                o.head.y = Sin(gestureAt * 4) * 45;
                PushChest(ref o, false, partLeft, k);
                PushChest(ref o, true, partRight, k);
                return;
            }
            float push = Sin(gestureAt * 7) * 5, look = Sin(gestureAt * 3.6f);
            o.torso = Vector3.Lerp(o.torso, new Vector3(4, look * 10, 0), k); o.head = Vector3.Lerp(o.head, new Vector3(0, look * 48, 0), k);
            To(ref o.shL, -88 + push, -84, 0, k); To(ref o.elL, -8 - push, 0, 0, k);
            To(ref o.shR, -88 - push, 84, 0, k); To(ref o.elR, -8 + push, 0, 0, k);
            To(ref o.legL, 0, 0, -9, k); To(ref o.legR, 0, 0, 9, k);
        }

        // ---------- barmen ----------
        /// Bir içkinin hazırlanma süresi ve bardağın tezgâha uzatıldığı an (saniye). Öneri.
        public const float MixSeconds = 3.2f; const float ShakeStart = .3f, ShakeEnd = 1.5f, PourEnd = 2.2f, ServeAt = 2.75f;
        /// Başında durduğu tezgâhın üstü (metre). 0: tezgâhta değil.
        [NonSerialized] public float counter;
        /// Tezgâh boyundan yüksek: barmen arkasında alçak bir basamakta durur ki elleri görünsün (metre).
        static float StepUp => Shapes.BarTop - .68f;
        Transform shaker, step; Action served; float tilt; bool poured;

        /// Tezgâhının başında, elinde shaker var.
        public bool AtBar => counter > 0 && act == Act.Tend && look.role == Role.Bartender && GameMode.HouseEdge;
        public bool Mixing => gesture == Gesture.Mix;
        /// Başında durduğu barda üçlü pirinç bira musluğu var mı?
        public bool HasBeerTaps => AtBar && Shapes.HasBeerTaps;
        /// Doldurma sırasında kullanılan musluğun sırası (0..2), yoksa -1.
        public int ActiveBeerTap => Mixing && HasBeerTaps ? Abs(glassColor) % Shapes.BeerTapCount : -1;

        PlacedItem BarItem()
        {
            var a = GetComponent<Agent>();
            return a && a.seat != null && a.seat.item && Bars.Is(a.seat.item.data.type) ? a.seat.item : null;
        }
        Vector3 TapLocal(bool handle, int tap)
        {
            var item = BarItem();
            float len = item ? item.data.len : 2.8f;
            Vector3 p = handle ? Shapes.BeerTapHandle(len, Shapes.BarTop, tap) : Shapes.BeerTapSpout(len, Shapes.BarTop, tap);
            if (item && item.data.type == Bars.Glass) p.z += Bars.TapOffset;
            if (item) return transform.InverseTransformPoint(item.transform.TransformPoint(p));
            return new Vector3(-p.x, p.y / Max(.3f, transform.lossyScale.y), .72f - p.z);
        }
        /// Hazırlanan içkinin hangi anı (sesler buradan okunur): 1 çalkalıyor, 2 döküyor, 3 bardağı uzatıyor. 0: hazırlamıyor ya da daha başlamadı.
        public int MixStep => !Mixing || gestureAt < ShakeStart ? 0 : gestureAt < ShakeEnd ? 1 : gestureAt < PourEnd ? 2 : 3;
        public bool ShakerShown => shaker && shaker.gameObject.activeSelf;

        /// İçki hazırlar ve bardağı tezgâha uzatır. done: bardak uzatıldı. Meşgulse ya da tezgâhta değilse false.
        public bool Mix(int color, Action done = null)
        {
            if (!AtBar || Mixing) return false;
            poured = GlassShown; // tezgâhta bekleyen bardak geri çekilir, yoksa alttan yenisi çıkar
            Show(color); glass.position = OnBar(BarGlass(0));
            served = done; Play(Gesture.Mix, MixSeconds);
            return true;
        }
        /// Tezgâhtaki bardak müşteriye kayar.
        public void SlideTo(PersonBody guest)
        {
            if (!GlassShown) return;
            guest.GiveGlass(GlassSeconds, glassColor);
            guest.PassFrom(this, Max(.3f, (guest.Chest - glass.position).magnitude / 2.2f));
            ClearBar();
        }
        /// Garson tezgâhtaki bardağı aldı.
        public void ClearBar() { if (look.role == Role.Bartender && glass && !Mixing) glass.gameObject.SetActive(false); }

        void Serve()
        {
            var s = served; served = null;
            gesture = Gesture.None; s?.Invoke();
        }

        float Top => counter / Max(.3f, transform.lossyScale.y);
        Vector3 OnBar(Vector3 local) => transform.TransformPoint(local);

        /// Bardağın hazırlanırken durduğu yer: önce önüne gelir, sonra müşteriye doğru uzatılır.
        Vector3 BarGlass(float at)
        {
            var mine = new Vector3(-.09f, Top, .39f); var theirs = new Vector3(-.06f, Top, .5f);
            var from = poured ? theirs : new Vector3(-.12f, Top - .32f, .26f);
            if (HasBeerTaps)
            {
                int tap = Abs(glassColor) % Shapes.BeerTapCount;
                var spout = TapLocal(false, tap);
                var underTap = new Vector3(spout.x, Top + Shapes.BeerTapTrayTop, spout.z);
                if (at < ShakeEnd - .25f) return Vector3.Lerp(from, mine, SmoothStep(0, 1, at / .45f));
                if (at < PourEnd) return Vector3.Lerp(mine, underTap, SmoothStep(0, 1, (at - (ShakeEnd - .25f)) / .25f));
                return Vector3.Lerp(underTap, theirs, SmoothStep(0, 1, (at - PourEnd) / (ServeAt - PourEnd)));
            }
            if (at < PourEnd) return Vector3.Lerp(from, mine, SmoothStep(0, 1, at / .45f));
            return Vector3.Lerp(mine, theirs, SmoothStep(0, 1, (at - PourEnd) / (ServeAt - PourEnd)));
        }

        /// Shaker sağ elde, tezgâhın üstünde durur; ara ara ve sipariş gelince çalkalar, bardağa döker, bardağı uzatır.
        void TendBar(ref Pose o, float cyc)
        {
            float idle = barPause > 0 ? 0 : Bump(Repeat(cyc, 8), 1, 1.4f, 4.2f, 4.6f), shake = Mixing ? Bump(gestureAt, ShakeStart, .55f, ShakeEnd - .2f, ShakeEnd) : idle * .999f;
            float pour = Mixing ? Bump(gestureAt, ShakeEnd, ShakeEnd + .25f, PourEnd - .15f, PourEnd + .1f) : 0, give = Mixing ? Bump(gestureAt, PourEnd, ServeAt - .1f, ServeAt + .1f, MixSeconds) : 0;
            float lift = StepUp / Max(.3f, transform.lossyScale.y);
            float beat = Sin(t * 15) * .06f;
            var rest = new Vector3(.15f, Top + .1f, .36f); var up = new Vector3(.17f, .8f + lift + beat, .29f + beat * .4f); var glassAt = Mixing ? BarGlass(gestureAt) : new Vector3(-.17f, Top - .02f, .36f);
            if (HasBeerTaps)
            {
                int tap = Abs(glassColor) % Shapes.BeerTapCount;
                o.z = Lerp(.08f, .19f, pour); o.y = lift;
                o.torso = new Vector3(Lerp(3 + give * 12, 10, pour), o.torso.y * .5f * (1 - pour), 0);
                o.head = Vector3.Lerp(o.head, new Vector3(4, 10, 0), shake);
                o.head = Vector3.Lerp(o.head, new Vector3(10, -14, 0), pour);
                o.head.x -= give * 10;
                tilt = 0; // musluktan doldururken boş shaker'ı bardağa eğmez
                var right = Vector3.Lerp(rest, up, shake);
                var left = Vector3.Lerp(glassAt + Vector3.up * .04f, up + new Vector3(-.05f, .06f, 0), shake);
                if (pour > 0) left = Vector3.Lerp(left, TapLocal(true, tap), pour);
                Reach(ref o, true, right, 1);
                Reach(ref o, false, left, 1);
                return;
            }
            o.z = .08f; o.y = lift; o.torso = new Vector3(3 + give * 12, o.torso.y * .5f, 0);
            o.head = Vector3.Lerp(o.head, new Vector3(4, 10, 0), Max(shake, pour)); o.head.x -= give * 10;
            tilt = pour * 118;

            Reach(ref o, true, Vector3.Lerp(Vector3.Lerp(rest, up, shake), new Vector3(.1f, Top + .23f, .37f), pour), 1);
            Reach(ref o, false, Vector3.Lerp(glassAt + Vector3.up * .04f, up + new Vector3(-.05f, .06f, 0), shake), 1);
        }

        /// Shaker eldedir, tezgâhın içine girmez; bardak hazırlanırken tezgâhta durur.
        void PlaceBar()
        {
            bool on = AtBar;
            if (on && !shaker) { var (m, s) = PersonMesh.Get("shaker", Shaker); shaker = Mats.Spawn("Shaker", m, s, transform).transform; }
            if (on && !step)
            {
                var (m, s) = PersonMesh.Get("bar step", k =>
                {
                    float w = .62f, d = .4f, h = StepUp, z = .05f;
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            k.Box(new Vector3(sx * (w * .5f - .04f), (h - .04f) * .5f, z + sz * (d * .5f - .04f)), new Vector3(.05f, h - .04f, .05f), Pal.WoodBlack, .006f);
                    k.Box(new Vector3(0, h - .025f, z), new Vector3(w, .045f, d), Pal.WoodMid, .012f);
                    k.Box(new Vector3(0, h - .002f, z), new Vector3(w - .06f, .012f, d - .06f), Pal.Charcoal, .004f);
                    k.Box(new Vector3(0, h - .025f, z - d * .5f + .004f), new Vector3(w - .03f, .014f, .012f), Pal.GoldDark, .003f);
                }); step = Mats.Spawn("Step", m, s, transform).transform;
                step.localScale = Vector3.one / Max(.3f, transform.lossyScale.y);
            }
            if (shaker && shaker.gameObject.activeSelf != on) { shaker.gameObject.SetActive(on); step.gameObject.SetActive(on); }
            if (!on) { if (glass) glass.gameObject.SetActive(false); return; }
            shaker.rotation = transform.rotation * Quaternion.Euler(0, 0, tilt);
            var at = elR.TransformPoint(Palm) - shaker.up * (.1f * transform.lossyScale.y);
            if (tilt < 5) at.y = Max(at.y, transform.position.y + counter);
            shaker.position = at;
            if (!Mixing || !glass) return;
            glass.localScale = Vector3.one * 1.3f; glass.SetPositionAndRotation(OnBar(BarGlass(gestureAt)), transform.rotation);
        }
        static void Shaker(MeshKit k)
        {
            k.Lathe(new Vector2[] { new(0, 0), new(.034f, 0), new(.045f, .012f), new(.05f, .13f), new(.046f, .145f), new(.024f, .19f), new(.024f, .215f), new(0, .22f) }, 16, Pal.Steel);
            k.Cylinder(new Vector3(0, .128f, 0), .0515f, .012f, Pal.Gold, 16, .003f);
        }

        // ---------- müdür ----------
        Transform phone, papers;
        /// Telefon ve evrak elinde: eski mekânı izliyor.
        public bool OnPhone => look.role == Role.Manager && act == Act.Note && GameMode.HouseEdge;
        public bool PhoneShown => phone && phone.gameObject.activeSelf;
        /// Telefonu indirmiş, evraka bakıyor.
        public bool Reading { get; private set; }

        /// Bir süre telefonla konuşur, sonra telefonu indirip evraka bakar.
        void CheckOldPlace(ref Pose o, float cyc)
        {
            float read = Bump(Repeat(cyc, 9), 5, 5.6f, 8.2f, 8.8f), nod = Sin(t * 3.2f) * (1 - read); Reading = read > .5f;
            o.torso = new Vector3(2 + read * 5, o.torso.y, 0);
            o.head = Vector3.Lerp(new Vector3(-2 + nod * 5, 8 + Sin(t * .9f) * 10, 5), new Vector3(24, -8, 0), read);
            o.shL = new Vector3(-36, 14, -6); o.elL = new Vector3(-72, 0, 0);
            Reach(ref o, true, Vector3.Lerp(new Vector3(.15f, .93f, .07f), new Vector3(.09f + Sin(t * 7) * .012f, .66f, .27f), read), 1);
        }
        void PlacePhone()
        {
            bool on = OnPhone;
            if (on && !phone)
            {
                var (m, s) = PersonMesh.Get("phone", Phone); phone = Mats.Spawn("Phone", m, s, transform).transform;
                (m, s) = PersonMesh.Get("papers", Papers); papers = Mats.Spawn("Papers", m, s, transform).transform;
            }
            if (!phone) return;
            if (phone.gameObject.activeSelf != on) { phone.gameObject.SetActive(on); papers.gameObject.SetActive(on); }
            if (!on) return;
            phone.position = elR.TransformPoint(0, -.19f, .02f); phone.rotation = transform.rotation * Quaternion.Euler(-14, 0, 0);
            papers.position = elL.TransformPoint(.04f, -.19f, .02f); papers.rotation = transform.rotation * Quaternion.Euler(-24, 0, 0);
        }
        static void Phone(MeshKit k) { k.Box(Vector3.zero, new Vector3(.05f, .13f, .022f), Pal.Black, .008f); k.Box(new Vector3(0, .012f, .012f), new Vector3(.038f, .08f, .004f), Pal.Steel, .001f); }
        static void Papers(MeshKit k)
        {
            k.Box(Vector3.zero, new Vector3(.19f, .012f, .25f), Pal.WoodDark, .004f); k.Box(new Vector3(0, .009f, -.008f), new Vector3(.165f, .008f, .21f), Pal.White, .002f);
            k.Box(new Vector3(0, .014f, .112f), new Vector3(.07f, .014f, .022f), Pal.Steel, .003f);
            for (int i = 0; i < 5; i++) k.Box(new Vector3(i % 2 * -.015f, .0145f, .066f - i * .034f), new Vector3(i % 2 == 0 ? .13f : .1f, .002f, .01f), i == 2 ? Pal.Red : Pal.DarkGray, .0005f);
        }
    }
}
