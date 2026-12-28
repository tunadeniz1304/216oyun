using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Otel girişindeki host masası (#937): 9.6'daki otelle anlaşılınca kapının otel tarafında, kaldırımda durur. Otelden inen damgalı kartını alır; bir kısmı içeri girer, ötekiler otele döner.
    /// Yalnız görüntüdür: içeri girenler hesabın zaten getirdiği turistlerdir (CityNights.HotelTourists), yeni müşteri ya da para doğurmaz. Görevli çalışan değildir, masayla gelir.
    public class HostDesk : MonoBehaviour
    {
        /// Masanın başında geçen süre; kart bu anda uzatılır ve bu anda el değiştirir.
        public const float Serve = 2.4f, Stamp = .5f, Hand = 1.3f;
        /// Aynı anda en çok bu kadar kişi masaya uğrar, ötekiler doğrudan girer.
        public const int Most = 3;
        /// Kartını alıp otele dönenler bu arayla iner.
        const float EveryLow = 7, EveryHigh = 13;
        const float Apart = .75f, Reach = .32f, Pace = 1.5f;

        class Visit { public Agent guest; public PersonBody body; public Vector2 at; public float yaw, served, size; public bool back; }
        readonly List<Visit> line = new();
        readonly List<Visit> leaving = new();
        PersonBody host;
        GameObject stand, umbrella;
        Transform card;
        System.Action<Renderer> fade;
        System.Random dice;
        float next = 4, owed, cardFor;

        /// Galeri ve testler: kartını alan, onlardan içeri giren.
        public int Cards { get; private set; }
        public int CameIn { get; private set; }
        public int Waiting => line.Count;
        public bool Shown => stand && stand.activeSelf;

        static CityNights City => Game.I?.Find<CityNights>();
        /// Masa yalnız 3. mekânda, otelden turist gelirken durur.
        public static bool On => Game.I?.Venue?.tier == 3 && City is { HotelTourists: > 1 };

        /// Masanın ortası, müşterinin durduğu yer ve otelin köşesi.
        static Vector2 Place(LayoutData l) => new(HallPlan.DoorX(l) - 1.15f, l.room.d / 2 + 1.05f);
        static Vector2 Spot(LayoutData l) => Place(l) + new Vector2(-.62f, 0);
        static Vector2 Corner(LayoutData l) => Place(l) + new Vector2(.1f, 3.6f);

        public static HostDesk Of(GameObject root, System.Action<Renderer> fade)
        {
            var h = root.AddComponent<HostDesk>();
            h.fade = fade;
            h.dice = new System.Random(937);
            var l = World.I.data;
            var at = Place(l);
            h.stand = new GameObject("HostDesk");
            h.stand.transform.SetParent(root.transform, false);
            h.stand.transform.localPosition = new Vector3(at.x, 0, at.y);
            h.stand.transform.localRotation = Quaternion.Euler(0, 90, 0); // ön yüzü sokağa bakar
            var k = new MeshKit();
            Shapes.HostDesk(k);
            Mats.Spawn("Desk", k, h.stand.transform, default, false);
            k = new MeshKit();
            Shapes.WelcomeCard(k);
            h.card = Mats.Spawn("Card", k, root.transform, default, false).transform;
            h.card.gameObject.SetActive(false);
            h.host = h.Person(Look.For(Role.Cashier), h.stand.transform);
            h.host.transform.localPosition = new Vector3(0, 0, .5f);
            h.host.transform.localRotation = Quaternion.Euler(0, 180, 0);
            h.host.transform.localScale = Vector3.one * l.people.height;
            h.umbrella = Rain.MakeUmbrella(h.host.torso, null, 1);
            h.umbrella.SetActive(false);
            h.stand.SetActive(On);
            return h;
        }

        /// Oyunun zarlarını kaydırmadan bir insan kurar.
        PersonBody Person(Look look, Transform parent)
        {
            var old = Random.state;
            var body = new GameObject("HotelPerson").AddComponent<PersonBody>();
            body.transform.SetParent(parent, false);
            body.Init(look);
            body.act = Act.Idle;
            Random.state = old;
            return body;
        }

        /// Kapıya gelen gerçek müşteri otelden mi iniyor? Turistlerin otelin getirdiği kadarı masaya uğrar. true: yolu buradan geçer.
        public bool Take(Agent a, float pavement)
        {
            if (!Shown || !On || a.body.look.guest != GuestType.Tourist) return false;
            owed += 1 - 1 / City.HotelTourists;
            if (owed < 1) return false;
            owed--;
            if (line.Count >= Most) return false;
            var l = World.I.data;
            var v = new Visit { guest = a };
            a.ComeFrom(Corner(l), new Vector2(pavement, .35f), new List<Vector2> { Corner(l), Spot(l), new(pavement, Place(l).y - 1) });
            a.hold = () => Holds(v);
            line.Add(v);
            return true;
        }

        /// Sırası gelene ve kartını alana kadar bekler.
        bool Holds(Visit v)
        {
            int i = line.IndexOf(v);
            return i >= 0 && Near(v, i);
        }
        bool Near(Visit v, int i) => (At(v) - Spot(World.I.data)).magnitude <= Reach + i * Apart;
        static Vector2 At(Visit v) => v.guest ? v.guest.Pos : v.at;

        void Update() => Step(Sim.Dt);

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            bool on = On;
            if (stand.activeSelf != on) stand.SetActive(on);
            if (umbrella.activeSelf != Rain.Active) umbrella.SetActive(Rain.Active);
            bool night = on && Game.I.Phase == Phase.Night && !Game.I.Skipping;
            line.RemoveAll(v => !v.guest && !v.body);
            if (!night)
            {
                foreach (var v in line) if (v.guest) v.guest.hold = null; else { v.back = true; leaving.Add(v); }
                line.Clear();
                if (card.gameObject.activeSelf) card.gameObject.SetActive(false);
            }
            if (dt <= 0) return;
            if (night && (next -= dt) <= 0)
            {
                next = Mathf.Lerp(EveryLow, EveryHigh, (float)dice.NextDouble());
                if (line.Count < Most && leaving.Count < Most) ComeDown();
            }
            for (int i = 0; i < line.Count; i++) if (line[i].body && !Near(line[i], i)) Walk(line[i], Spot(World.I.data), dt); else if (line[i].body) Stand(line[i], dt);
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var v = leaving[i];
                if (v.body && !Walk(v, Corner(World.I.data), dt)) continue;
                if (v.body) Remove(v.body.gameObject);
                leaving.RemoveAt(i);
            }
            if (line.Count > 0 && Near(line[0], 0)) ServeOne(line[0], dt);
            ShowCard(dt);
        }

        void ComeDown()
        {
            var l = World.I.data;
            var old = Random.state;
            Random.InitState(dice.Next());
            var look = Look.For(GuestType.Tourist);
            Random.state = old;
            var body = Person(look, transform);
            if (fade != null) foreach (var r in body.GetComponentsInChildren<Renderer>(true)) fade(r);
            if (Rain.Active) Rain.MakeUmbrella(body.torso, null, line.Count);
            var v = new Visit { body = body, at = Corner(l), yaw = 180, size = l.people.height };
            line.Add(v);
            Pose(v);
        }

        /// true: vardı.
        bool Walk(Visit v, Vector2 to, float dt)
        {
            var d = to - v.at;
            float step = Mathf.Min(d.magnitude, Pace * dt);
            if (d.magnitude < .05f) return true;
            v.at += d.normalized * step;
            v.yaw = Mathf.LerpAngle(v.yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-9 * dt));
            (v.body.act, v.body.walkSpeed) = (Act.Walk, Pace);
            v.body.Step(step, 0);
            Pose(v);
            return false;
        }
        void Stand(Visit v, float dt)
        {
            (v.body.act, v.body.walkSpeed) = (Act.Idle, 0);
            v.yaw = Mathf.LerpAngle(v.yaw, 90, 1 - Mathf.Exp(-6 * dt));
            Pose(v);
        }
        /// Otelin köşesinde belirir, orada kaybolur.
        void Pose(Visit v)
        {
            v.body.transform.SetPositionAndRotation(new Vector3(v.at.x, 0, v.at.y), Quaternion.Euler(0, v.yaw, 0));
            v.body.transform.localScale = Vector3.one * (v.size * Mathf.Clamp01((v.at - Corner(World.I.data)).magnitude / .6f + .05f));
        }

        PersonBody taker;
        void ServeOne(Visit v, float dt)
        {
            float was = v.served;
            v.served += dt;
            var body = v.guest ? v.guest.body : v.body;
            var over = stand.transform.TransformPoint(new Vector3(-.12f, .96f, 0));
            if (was < Stamp && v.served >= Stamp) { host.Fetch(over); taker = null; cardFor = Serve; }
            if (was < Hand && v.served >= Hand) { body.Fetch(over); taker = body; Cards++; }
            if (v.served < Serve) return;
            line.RemoveAt(0);
            if (v.guest) { v.guest.hold = null; CameIn++; }
            else { v.back = true; leaving.Add(v); }
        }

        /// Kart önce masanın üstündedir, sonra alanın elinde bir süre görünür.
        void ShowCard(float dt)
        {
            bool shown = (cardFor -= dt) > 0 && (taker || line.Count > 0);
            if (card.gameObject.activeSelf != shown) card.gameObject.SetActive(shown);
            if (!shown) return;
            var desk = stand.transform.TransformPoint(new Vector3(-.12f, .97f, -.05f));
            var to = taker ? taker.transform.TransformPoint(new Vector3(.2f, 1.05f, .3f)) : desk;
            float k = taker ? Mathf.SmoothStep(0, 1, (Serve - Hand + Stamp - (cardFor - (Hand - Stamp))) / .5f) : 0;
            card.SetPositionAndRotation(Vector3.Lerp(desk, to, taker ? Mathf.Max(.2f, k) : 0), taker ? taker.transform.rotation * Quaternion.Euler(-50, 0, 0) : stand.transform.rotation);
        }

        static void Remove(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        void OnDestroy() { foreach (var v in line) if (v.guest) v.guest.hold = null; }
    }
}

namespace Casino
{
    public partial class Agent
    {
        /// Kaldırımdan gelirken doğru dediği sürece olduğu yerde, yüzü binaya dönük bekler (HostDesk).
        internal System.Func<bool> hold;
        bool HeldUp(float dt)
        {
            if (hold == null || !hold()) return false;
            (body.act, body.walkSpeed) = (Act.Idle, 0);
            yaw = Mathf.LerpAngle(yaw, 90, 1 - Mathf.Exp(-6 * dt));
            Apply(dt);
            return true;
        }
    }

    public static partial class Shapes
    {
        /// Host masası: ön yüz -z sokağa bakar, görevli +z yanındadır.
        internal static void HostDesk(MeshKit k)
        {
            const float w = 1.15f, d = .46f, h = .88f;
            k.Box(V(0, .04f, 0), V(w + .06f, .08f, d + .06f), Pal.WoodBlack, .012f);
            k.Box(V(0, h / 2, 0), V(w, h - .06f, d), Pal.Teal, .02f);
            k.Box(V(0, h, 0), V(w + .1f, .06f, d + .1f), Pal.Cream, .018f);
            k.Box(V(0, h - .06f, 0), V(w + .05f, .035f, d + .05f), Pal.Gold, .008f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * (w / 2 - .05f), h / 2, -d / 2 - .01f), V(.05f, h - .16f, .025f), Pal.Gold, .006f);
            Letters(k, "WELCOME IN", V(0, .62f, -d / 2 - .02f), w - .24f, .12f, 0, Pal.GlowWarm);
            // altın rozet
            k.Rod(V(0, .33f, -d / 2), V(0, .33f, -d / 2 - .03f), .12f, Pal.Gold, 24);
            k.Rod(V(0, .33f, -d / 2 - .02f), V(0, .33f, -d / 2 - .036f), .085f, Pal.Red, 24);
            // masanın üstü: program defteri, damga, kart kutusu ve zil
            float y = h + .03f;
            k.Push(V(.26f, y + .012f, .04f), 6);
            k.Box(Vector3.zero, V(.34f, .02f, .25f), Pal.RedDark, .004f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * .08f, .014f, 0), V(.15f, .01f, .22f), Pal.White, .002f);
            k.Pop();
            k.Box(V(-.14f, y + .012f, .1f), V(.13f, .022f, .09f), Pal.Charcoal, .005f);
            k.Cylinder(V(-.14f, y + .024f, .1f), .03f, .03f, Pal.Red, 12, .004f);
            k.Cylinder(V(-.14f, y + .054f, .1f), .016f, .05f, Pal.WoodDark, 10, .006f);
            k.Box(V(-.4f, y + .035f, .05f), V(.15f, .07f, .11f), Pal.WoodDark, .008f);
            for (int i = 0; i < 4; i++) k.Box(V(-.4f, y + .075f, .015f + i * .022f), V(.12f, .06f, .008f), i % 2 == 0 ? Pal.Cream : Pal.White, .002f);
        }

        /// Damgalı davet kartı.
        internal static void WelcomeCard(MeshKit k)
        {
            k.Box(Vector3.zero, V(.17f, .012f, .11f), Pal.Cream, .003f);
            k.Box(V(0, .007f, .038f), V(.15f, .004f, .014f), Pal.Gold, .001f);
            k.Cylinder(V(.04f, .006f, -.012f), .028f, .003f, Pal.Red, 14, .001f);
        }
    }
}
