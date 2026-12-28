using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino.Tycoon
{
    /// 2. ve 3. mekânın otoparkı (#922): yolun karşısında, yaya geçidinin iki yanında. Araba yanaşır, içinden gelen müşteri iner; çıkan müşteri arabasına yürür, biner ve araba gider.
    /// Yalnız görüntüdür. Müşterinin ne zaman geleceğini ve gideceğini hesap söyler, araba ona uyar; boş araba yoksa müşteri eskisi gibi kaldırımdan gelir ve gider.
    public partial class StreetLife
    {
        /// Gündüz bu kadar araba durur; gece bir yer hep boş kalır.
        public const int ByDay = 3;
        /// Bir arabaya en çok bu kadar kişi biner, bir arabadan en çok bu kadar kişi iner.
        public const int Seats = 3;
        /// İlk binen arkadaşlarını bu kadar bekler, saniye.
        const float WaitForFriends = 3.5f;
        const float StayInside = 12;
        const float TurnRadius = 1.6f, Creep = 1.5f, Near = .75f;

        class Bay { public float z; public Ride car; public bool parked; public int inside, coming, sat; public float wait; }
        readonly List<Bay> bays = new();
        /// Yolda ya da park yerlerinin arasında yürüyenler: arabalar onlara yol verir.
        readonly List<Transform> feet = new();
        float nextGuest = 1.5f, nextLeave = 6;
        int brought, called;
        bool wasNight;
        GameObject valetUmbrella;
        readonly List<GameObject> valetWarm = new();

        public int Bays => bays.Count;
        public int Parked { get { int n = 0; foreach (var b in bays) if (b.parked) n++; return n; } }
        /// Galeri ve testler: park edip giden araba sayısı.
        public int Left { get; private set; }
        public int GotOut { get; private set; }

        float TurnLength => Mathf.PI / 2 * TurnRadius + LaneX - TurnRadius - site.park.x;
        float LaneX => site.road.x - Radius;
        float TurnAtBay(Bay b) => site.road.z1 - b.z - TurnRadius;

        void BuildLot()
        {
            if (site.park == null) return;
            foreach (float z in site.park.bays) bays.Add(new Bay { z = z });
            for (int i = 0; i < ByDay && i < bays.Count; i++)
            {
                var b = bays[(i * 3 + 1) % bays.Count];
                Park(NewGuestCar(b), b);
            }
            Valet();
        }

        /// Vale: otoparkın başında durur. Çalışan değildir, maaşı yoktur.
        void Valet()
        {
            var body = new GameObject("Valet").AddComponent<PersonBody>();
            body.transform.SetParent(transform, false);
            body.Init(Look.For(Role.Waiter));
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) Dress(r);
            valetUmbrella = Rain.MakeUmbrella(body.torso, paint, 3);
            Rain.DressWarm(body, 922, Dress, valetWarm);
            body.act = Act.Idle;
            body.transform.localPosition = site.park.valet;
            body.transform.localRotation = Quaternion.Euler(0, 90, 0);
            body.transform.localScale = Vector3.one * World.I.data.people.height;
            DressValet();
        }
        void DressValet()
        {
            if (valetUmbrella && valetUmbrella.activeSelf != Rain.Active) valetUmbrella.SetActive(Rain.Active);
            foreach (var g in valetWarm) if (g && g.activeSelf != Rain.Winter) g.SetActive(Rain.Winter);
        }

        /// Müşterinin kendi arabası: taksi ve otobüs otoparkta durmaz.
        Ride NewGuestCar(Bay b)
        {
            var district = site.road.turns ? District.Coast : District.Market;
            var (kind, color) = CarShapes.Pick(district, brought++, parked: true);
            while (kind is CarKind.Taxi or CarKind.Van) (kind, color) = CarShapes.Pick(district, brought++, parked: true);
            var r = NewRide(kind, color, 0, 0);
            (r.bay, b.car) = (b, r);
            return r;
        }

        void Park(Ride r, Bay b)
        {
            rides.Remove(r);
            (r.turn, r.v, b.parked, b.sat, b.wait) = (TurnLength, 0, true, 0, 0);
            r.t.name = "ParkedCar";
            Lamps(r, false);
            if (r.sound) { var src = r.sound.GetComponent<AudioSource>(); Kill(r.sound); if (src) Kill(src); r.sound = null; }
            PlaceTurning(r);
        }
        /// Duran arabanın farları söner.
        void Lamps(Ride r, bool on)
        {
            var body = r.t.Find("Body").GetComponent<MeshRenderer>();
            var all = body.sharedMaterials;
            for (int i = 0; i < all.Length; i++) if (all[i] == (on ? paint : glow) && (!on || i == r.lamp)) { if (!on) r.lamp = i; all[i] = on ? glow : paint; }
            body.sharedMaterials = all;
        }

        /// Yoldan park yerine giren çeyrek daire ve düz bölüm; u metresindeki yer ve burnun yönü. Çıkarken aynı yolu geri geri gider.
        (Vector3 at, Vector3 nose) TurnPoint(Bay b, float u)
        {
            float arc = Mathf.PI / 2 * TurnRadius;
            if (u >= arc) return (new Vector3(LaneX - TurnRadius - (u - arc), 0, b.z), Vector3.left);
            float a = u / TurnRadius;
            return (new Vector3(LaneX - TurnRadius * (1 - Mathf.Cos(a)), 0, b.z + TurnRadius * (1 - Mathf.Sin(a))), new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)));
        }
        void PlaceTurning(Ride r)
        {
            var (at, nose) = TurnPoint(r.bay, r.turn);
            float up = Mathf.InverseLerp(site.park.edge + .3f, site.park.edge - .3f, at.x) * SurroundingShapes.LotRise; // yol kaldırımdan alçaktır
            r.t.localPosition = at + Vector3.up * up;
            r.t.localRotation = Quaternion.LookRotation(-nose);
            r.t.localScale = Vector3.one;
        }

        /// Park yerine giren ya da oradan çıkan arabanın bir adımı.
        void Maneuver(Ride r, float dt)
        {
            bool stop = r.leaving ? r.turn > TurnLength - .4f && !WayOut(r.bay, r) : Someone(r.bay);
            r.v = stop ? 0 : Mathf.MoveTowards(r.v, Creep, 2 * dt);
            float step = Mathf.Min(r.v * dt, r.leaving ? r.turn : TurnLength - r.turn);
            r.turn += r.leaving ? -step : step;
            r.sound.Speed = r.v;
            foreach (var w in r.wheels) w.Rotate((r.leaving ? step : -step) / r.radius * Mathf.Rad2Deg, 0, 0, Space.Self);
            PlaceTurning(r);
            if (r.leaving && r.turn <= .001f)
            {
                var b = r.bay;
                (b.car, b.parked, r.bay, r.turn, r.leaving, r.v) = (null, false, null, -1, false, .5f);
                Left++;
            }
            else if (!r.leaving && r.turn >= TurnLength - .001f) Park(r, r.bay);
        }

        /// Park yerinin ağzında yürüyen var mı?
        bool Someone(Bay b)
        {
            foreach (var f in feet)
                if (f && f.localPosition.x > site.park.x - .6f && f.localPosition.x < LaneX + .3f && Mathf.Abs(f.localPosition.z - b.z) < 1.15f) return true;
            return false;
        }
        /// Geri çıkacak araba için yol boş mu? Limo yoldayken kimse önüne çıkmaz.
        bool WayOut(Bay b, Ride but)
        {
            if (clear || pendingLimo || Honoured || Someone(b)) return false;
            foreach (var f in feet) // bu yandaki yerlere yürüyen geçsin
                if (f && f.localPosition.x > site.park.x - .6f && f.localPosition.x < site.park.edge + .3f && f.localPosition.z * b.z > 0 && Mathf.Abs(f.localPosition.z) < Mathf.Abs(b.z) + 1.2f && Mathf.Abs(f.localPosition.z) > .7f) return false;
            float s = TurnAtBay(b);
            foreach (var o in rides)
                if (o != but && o.lane == 0 && o.s > s - 7 && o.s < s + 4.5f) return false;
            return true;
        }
        /// O yandaki park yerlerinden birine araba giriyor ya da çıkıyor mu? Yürüyen, geçidin başında onu bekler.
        bool Busy(Bay b)
        {
            foreach (var r in rides) if (r.turn >= 0 && r.bay != null && r.bay.z * b.z > 0) return true;
            return false;
        }
        /// Limo ya da VIP arabası kapıya geliyor.
        bool Honoured { get { foreach (var r in rides) if (r.special && !r.dropped) return true; return false; } }

        void Leave(Bay b)
        {
            var r = b.car;
            b.parked = false;
            (r.s, r.lane, r.leaving, r.stop, r.v) = (TurnAtBay(b), 0, true, false, 0);
            r.t.name = "Car";
            Lamps(r, true);
            r.sound = EngineSound.On(r.t, .45f);
            rides.Add(r);
        }

        /// Otoparkın bir karesi: boş yere araba çağırır, dolan arabayı yollar.
        void Lot(float dt)
        {
            if (site.park == null) return;
            feet.RemoveAll(f => !f || f.localPosition.x > site.park.curb + .3f && !f.TryGetComponent<Passer>(out _)); // gelen kaldırıma vardı
            DressValet();
            var game = Game.I;
            bool skipping = game?.Skipping == true, night = game?.Phase == Phase.Night;
            foreach (var b in bays)
            {
                if (!b.parked) continue;
                if (b.sat > 0 || b.inside > 0) b.wait += dt;
                if (b.inside > 0 && b.wait > StayInside) (b.inside, b.wait) = (0, 0); // inecek kimse gelmedi: araba boş sayılır
                if (b.sat > 0 && b.coming == 0 && (b.sat >= Seats || b.wait > WaitForFriends) && WayOut(b, null)) Leave(b);
            }
            if (skipping) return;

            if (night && !wasNight) foreach (var b in bays) if (b.parked && b.sat == 0) (b.inside, b.wait) = (2, 0); // kapı açılana kadar arabada bekleyenler
            wasNight = night;
            int taken = 0;
            foreach (var b in bays) if (b.car != null) taken++;
            if ((nextGuest -= dt) <= 0)
            {
                nextGuest = night ? 1.6f : 7;
                if (taken < (night ? bays.Count - 1 : ByDay) && rides.Count < (night ? MostCars + 1 : MostCars) && !clear && !pendingLimo) Bring(night);
            }
            // gündüz geceden kalan arabalar seyrekçe gider
            if (game?.Phase == Phase.Day && taken > ByDay && (nextLeave -= dt) <= 0)
            {
                nextLeave = 5;
                foreach (var b in bays) if (b.parked && b.sat == 0 && b.coming == 0 && WayOut(b, null)) { Leave(b); break; }
            }
        }

        /// Yolun başından, boş bir yere park edecek araba çıkarır. Geçide yakın yer önce dolar.
        void Bring(bool guests)
        {
            foreach (var o in rides) if (o.lane == 0 && o.s < 3 + Gap) return;
            Bay to = null;
            foreach (var b in bays) if (b.car == null && (to == null || Mathf.Abs(b.z) < Mathf.Abs(to.z))) to = b;
            if (to == null) return;
            var r = NewGuestCar(to);
            to.inside = guests ? 2 + brought % 2 : 0;
            r.v = Cruise;
            r.sound = EngineSound.On(r.t, .45f);
            rides.Add(r);
            Place(r);
        }

        /// Deneme menüsü: boş yerlerin hepsi dolar.
        internal void FillLot() { foreach (var b in bays) if (b.car == null) Park(NewGuestCar(b), b); }

        // ---------- yaya geçidi ----------
        /// Geçitte yürüyen varken yaklaşan araba durur. left: arabanın önündeki boş yol.
        float Yield(Ride r, float left)
        {
            if (site.park == null || !Crossing) return left;
            const float before = 1.35f;
            float s0 = site.road.z1, s1 = site.road.turns ? Half + Arc - TurnAt : -site.road.z0; // z = 0'daki geçidin iki şeritteki yeri
            void At(float s) { float free = s - before - r.length / 2 - r.s; if (free > -.05f) left = Mathf.Min(left, Mathf.Max(0, free)); }
            if (r.lane == 0) At(s0);
            if (r.lane == 1 || site.road.turns) At(s1);
            return left;
        }
        bool Crossing
        {
            get
            {
                foreach (var f in feet) if (f && f.localPosition.x > site.park.edge && f.localPosition.x < site.park.curb && Mathf.Abs(f.localPosition.z) < 1.2f) return true;
                return false;
            }
        }
        /// Karşıya geçecek kişi: geçide bir araba çok yakınsa (limoda daha uzaktan) kaldırımda bekler.
        bool MayCross()
        {
            foreach (var r in rides)
            {
                if (r.v < .2f && !r.special || r.turn >= 0) continue;
                float ahead = Vector3.Dot(-r.t.localPosition, -r.t.forward);
                if (ahead > -r.length / 2 - .8f && ahead < (r.special ? 10 : 3.4f) + r.length / 2 && Mathf.Abs(r.t.localPosition.x - site.road.x) < site.road.wide) return false;
            }
            return true;
        }

        /// Arabanın kapısı: geçit tarafındaki yanı.
        Vector2 DoorOf(Bay b) => new(site.park.x + .1f, b.z - Mathf.Sign(b.z) * Near);
        Vector2 Behind(Bay b) => new(site.park.edge - .12f, b.z - Mathf.Sign(b.z) * Near);

        /// Yeni gelen müşteri bir arabadan iner. way: kaldırıma kadar basacağı yerler. İçinde yolcusu olan araba yoksa false.
        public bool GetOut(out Vector2 at, out List<Vector2> way)
        {
            if (site.stop != null) return StepOut(out at, out way);
            (at, way) = (default, null);
            if (site.park == null || !MayCross()) return false;
            foreach (var b in bays)
            {
                if (!b.parked || b.inside <= 0 || Busy(b)) continue;
                b.inside--;
                b.wait = 0;
                GotOut++;
                at = DoorOf(b);
                float z = Mathf.Sign(b.z) * .45f;
                way = new() { Behind(b), new(site.park.edge + .1f, z), new(site.park.curb, z) };
                return true;
            }
            return false;
        }
        public void Watch(Transform walker) { if (site.park != null) feet.Add(walker); }

        /// Çıkan müşterinin arabası: yolu ve binince olacaklar. Yer yoksa false.
        public bool GetIn(float pavement, out List<Vector2> way, out Func<int, bool> wait, out Action sit)
        {
            if (site.stop != null) return StandInLine(pavement, out way, out wait, out sit);
            (way, wait, sit) = (null, null, null);
            if (site.park == null) return false;
            Bay best = null;
            foreach (var b in bays) // önce arkadaşlarını bekleyen araba, sonra geçide en yakını
                if (b.parked && b.inside == 0 && b.sat + b.coming < Seats && (best == null || Rank(b) < Rank(best))) best = b;
            if (best == null) return false;
            best.coming++;
            float z = Mathf.Sign(best.z) * .45f;
            int n = called++; // geçitte üst üste beklemesinler
            float back = n % 3 * .4f, aside = (n % 2 - .5f) * .3f;
            way = new() { new(pavement, z * .8f), new(site.park.curb + .15f + back, z + aside), new(site.park.edge - .12f, z + aside), Behind(best), DoorOf(best) };
            wait = at => at == 1 ? !MayCross() : at == 2 && Busy(best);
            sit = () => { best.coming--; best.sat++; best.wait = 0; };
            return true;
            static float Rank(Bay b) => Mathf.Abs(b.z) - (b.sat + b.coming > 0 ? 100 : 0);
        }
    }
}
