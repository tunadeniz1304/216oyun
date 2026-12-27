using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kasiyerin işi (#693, yalnız House Edge): boştayken para sayar, müşteri gelince banknotu tezgâhtan uzatır, müşteri alır. Yalnız görüntüdür.
    public partial class PersonBody
    {
        /// Paranın verilme süresi ve elden çıktığı, karşı ele geçtiği anlar (sürenin payı). Öneri.
        public const float PaySeconds = 1.9f; const float LetGo = .45f, Taken = .62f;
        /// Bankonun üstü, metre (ItemShapes.Cashier).
        const float DeskTop = .93f;
        Transform notes; PersonBody payee;

        public bool AtDesk => look.role == Role.Cashier && act == Act.Tend && GameMode.HouseEdge;
        /// Banknot görünüyor mu, nerede (testler ve galeri)?
        public bool NotesShown => notes && notes.gameObject.activeSelf;
        public Vector3 NotesAt => notes ? notes.position : transform.position;

        /// Karşısındaki müşteriye parasını verir.
        public void PayTo(PersonBody guest)
        {
            payee = guest;
            Play(Gesture.Pay, PaySeconds);
            guest.partner = this;
            guest.Play(Gesture.Collect, PaySeconds);
        }

        /// Dünyadaki noktayı bedenin kendi ölçüsüne çevirip elini oraya uzatır. Çizilmiş kişide gerçek kemik boyu kullanılır.
        void ReachWorld(ref Pose o, bool right, Vector3 at, float k)
        {
            Vector3 local = transform.InverseTransformPoint(at);
            if (figure != null && GameMode.HouseEdge) StaffAim(ref o, right, local, k);
            else Reach(ref o, right, local, k);
        }
        /// Bankonun üstünde, bedenin önünde bir nokta.
        Vector3 OnDesk(float x, float ahead, float up) => new Vector3(transform.position.x, transform.position.y + DeskTop + up, transform.position.z) + transform.right * x + transform.forward * ahead;

        /// Boşta: iki eli tezgâhta, banknotları birer birer sayar, arada başını kaldırır.
        void CountNotes(ref Pose o, float cyc)
        {
            float flick = Max(0, Sin(t * 6)), up = Bump(Repeat(cyc, 9), 6, 6.5f, 8, 8.5f);
            o.torso = new Vector3(8 - up * 5, o.torso.y * .3f, 0); o.head = Vector3.Lerp(new Vector3(20, 0, 0), new Vector3(0, Sin(t * .9f) * 22, 0), up);
            ReachWorld(ref o, false, OnDesk(-.07f, .24f, .03f), 1);
            ReachWorld(ref o, true, OnDesk(.06f + flick * .05f, .25f, figure != null && GameMode.HouseEdge ? .03f : .05f + flick * .035f), 1);
        }

        void Pay(ref Pose o)
        {
            float p = gestureAt / Max(.01f, gestureFor), k = SmoothStep(0, 1, p / .25f) * Clamp01((1 - p) / .2f), out_ = SmoothStep(0, 1, (p - .15f) / .3f);
            o.torso.x = Lerp(o.torso.x, 6 + 12 * out_, k); o.head = Vector3.Lerp(o.head, new Vector3(6, 0, 0), k);
            ReachWorld(ref o, true, OnDesk(.04f, Lerp(.2f, .42f, out_), figure != null && GameMode.HouseEdge ? .03f : .06f), k);
        }

        void Collect(ref Pose o)
        {
            float p = gestureAt / Max(.01f, gestureFor), k = SmoothStep(0, 1, (p - .3f) / .25f) * Clamp01((1 - p) / .25f);
            o.torso.x = Lerp(o.torso.x, 12, k); o.head = Vector3.Lerp(o.head, new Vector3(12, 0, 0), k);
            ReachWorld(ref o, true, OnDesk(-.04f, .42f, .04f), k);
        }

        /// Banknot kasiyerin elinden tezgâha, oradan müşterinin eline geçer; hareket bitince görünmez.
        void PlaceNotes()
        {
            bool on = gesture == Gesture.Pay && payee;
            if (on && !notes) { var (m, s) = PersonMesh.Get("banknotes", Notes); notes = Mats.Spawn("Notes", m, s, transform).transform; }
            if (notes && notes.gameObject.activeSelf != on) notes.gameObject.SetActive(on);
            if (!on) return;
            float p = gestureAt / Max(.01f, gestureFor);
            Vector3 mine = elR.TransformPoint(Palm), theirs = payee.elR.TransformPoint(Palm);
            notes.position = p < LetGo ? mine : Vector3.Lerp(mine, theirs, SmoothStep(0, 1, (p - LetGo) / (Taken - LetGo)));
            notes.rotation = transform.rotation;
        }
        static void Notes(MeshKit k)
        {
            for (int i = 0; i < 3; i++) { k.Push(new Vector3(i * .006f, i * .007f, i * .004f), Quaternion.Euler(0, i * 7 - 7, 0)); k.Box(Vector3.zero, new Vector3(.075f, .006f, .15f), i % 2 == 0 ? Pal.Green : Pal.Leaf, .002f); k.Pop(); }
            k.Box(new Vector3(.006f, .012f, .004f), new Vector3(.08f, .022f, .026f), Pal.Cream, .002f);
        }
    }
}
