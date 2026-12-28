using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 1. mekânın durağı (#925): otobüs ve taksi yolun yakın şeridinden gelir, kapının yanında durur. Müşteri inip kapıya yürür; çıkan durakta bekler, biner, araç gider.
    /// Yalnız görüntüdür. Kimin ne zaman gelip gideceğini hesap söyler; durak doluysa ya da araç yoksa müşteri eskisi gibi kaldırımdan gelir ve gider.
    public partial class StreetLife
    {
        public const int TaxiSeats = 3, BusSeats = 12;
        /// Durakta en çok bu kadar kişi bekler, sonraki kaldırımdan yürür.
        public const int StopLine = 8;
        /// Kapıdan bu arayla binilir ve inilir; araç en az bu kadar durur; son araç yoldakileri en çok bu kadar bekler (saniye).
        const float StepOn = .4f, StepOff = .5f, MinStay = 2.5f, LastStay = 25;
        const float StayFull = 9;

        class Caller { public Ride r; public bool bus, standing, gone; public int inside, coming, sat; public float stay, door; public int Free => (bus ? BusSeats : TaxiSeats) - inside - coming - sat; }
        class Waiting { public int spot; }
        readonly List<Caller> callers = new();
        readonly Waiting[] line = new Waiting[StopLine];
        float nextCaller;
        int summoned;

        /// Galeri ve testler: duraktaki ve yoldaki araçlar, bekleyenler, kalkan araç, inen ve binen kişi sayısı.
        public int Callers => callers.Count;
        public bool AtStop => Here != null;
        public int InLine { get { int n = 0; foreach (var w in line) if (w != null) n++; return n; } }
        public int Departed { get; private set; }
        public int Boarded { get; private set; }

        Caller Here { get { foreach (var c in callers) if (c.standing) return c; return null; } }
        Caller Coming { get { foreach (var c in callers) if (!c.gone) return c; return null; } }

        /// Durağın bir karesi: gerekince araç çağırır, araçları yürütür, işi biten aracı yollar.
        void Stopping(float dt)
        {
            if (site.stop == null) return;
            var g = Game.I;
            for (int i = callers.Count - 1; i >= 0; i--)
            {
                var c = callers[i];
                Roll(c, dt);
                if (c.gone && c.r.s <= Street.CarEndZ(site.stop.z0, true)) { Kill(c.r.t.gameObject); callers.RemoveAt(i); }
            }
            if (Here is { } here)
            {
                here.stay += dt;
                here.door -= dt;
                if (here.inside > 0 && here.stay > StayFull) here.inside = 0; // inecek kimse gelmedi
                bool more = GoingHome && here.stay < LastStay && here.Free > 0;
                if (here.inside == 0 && here.coming == 0 && here.stay > MinStay && !more && (InLine == 0 || here.Free <= 0)) { (here.standing, here.gone) = (false, true); Departed++; }
            }
            if ((nextCaller -= dt) > 0 || Coming != null || g?.Skipping == true) return;
            int waiting = InLine;
            bool last = GoingHome;
            if (last || waiting > 0) Call(last || waiting > TaxiSeats, 0);
            else if (Guests(g)) { bool bus = summoned % 3 == 0; Call(bus, bus ? 5 : 2); }
        }

        /// Kapanıştan sonra hâlâ mekândan çıkan var mı? Son araç onları bekler.
        static bool GoingHome
        {
            get
            {
                if (Game.I is not { Phase: Phase.Closing or Phase.Report } || !Crowd.I) return false;
                foreach (var a in Crowd.I.all) if (a && a.wantsOut) return true;
                return false;
            }
        }
        /// Bu gece daha müşteri gelecek mi?
        static bool Guests(Game g) => g?.Phase == Phase.Night && g.Clock < Tuning.NightLength * NightNumbers.ArriveUntil;

        internal bool Call(bool bus, int guests)
        {
            if (site.stop == null || Coming != null) return false;
            var r = NewRide(bus ? CarKind.Bus : CarKind.Taxi, summoned++ % 2 == 0 ? Pal.Cream : Pal.Teal, 1, site.stop.z1 - .5f);
            r.t.name = bus ? "Bus" : "Taxi";
            r.v = Cruise;
            r.sound = EngineSound.On(r.t, bus ? .6f : .45f);
            r.sound.Deep = bus ? .78f : 1;
            callers.Add(new Caller { r = r, bus = bus, inside = guests });
            nextCaller = 5;
            PlaceCaller(r);
            return true;
        }

        void Roll(Caller c, float dt)
        {
            var r = c.r;
            if (c.standing) { r.sound.Speed = 0; return; }
            float left = float.MaxValue;
            if (!c.gone) left = Mathf.Max(0, r.s - StandAt(c));
            foreach (var o in callers) if (o != c && o.r.s < r.s) left = Mathf.Min(left, Mathf.Max(0, r.s - o.r.s - (r.length + o.r.length) / 2 - Gap));
            float want = Mathf.Min(Cruise, Slow(left, 0));
            r.v = Mathf.MoveTowards(r.v, want, (want < r.v ? Brake * 3 : 2) * dt);
            float step = Mathf.Min(left, r.v * dt);
            r.s -= step;
            r.sound.Speed = r.v;
            foreach (var w in r.wheels) w.Rotate(-step / r.radius * Mathf.Rad2Deg, 0, 0, Space.Self);
            PlaceCaller(r);
            if (!c.gone && r.s - StandAt(c) < .02f) (c.standing, r.v, c.door) = (true, 0, .5f);
        }
        /// Aracın kapısı durağın hizasına gelir: otobüsün önü, taksinin ortası. Bekleyenler aracın önünde kalır, kameradan gizlenmez.
        float StandAt(Caller c) => site.stop.z + (c.bus ? 1.5f : 0);
        void PlaceCaller(Ride r)
        {
            r.t.localPosition = new Vector3(site.stop.lane, 0, r.s);
            r.t.localRotation = Quaternion.identity; // önü -z
            r.t.localScale = Vector3.one * Street.CarScale(r.s, site.stop.z0, site.stop.z1, r.length);
        }

        Vector2 StopDoor => new(site.stop.curb - .15f, site.stop.z);
        Vector2 SpotOf(int i) => new(site.stop.curb + .3f + i % 2 * .34f, site.stop.z - .75f - i * .33f);

        bool StepOut(out Vector2 at, out List<Vector2> way)
        {
            (at, way) = (default, null);
            if (Here is not { inside: > 0, door: <= 0 } c) return false;
            c.inside--;
            c.door = StepOff;
            GotOut++;
            at = StopDoor;
            way = new() { new(site.stop.curb + .35f, site.stop.z), new(site.stop.curb + .5f, -.4f) };
            return true;
        }

        bool StandInLine(float pavement, out List<Vector2> way, out Func<int, bool> wait, out Action sit)
        {
            (way, wait, sit) = (null, null, null);
            int spot = Array.IndexOf(line, null);
            if (spot < 0) return false;
            var me = line[spot] = new Waiting { spot = spot };
            Caller mine = null;
            way = new() { new(pavement, -.35f), SpotOf(spot), new(site.stop.curb + .1f, site.stop.z), StopDoor };
            wait = at =>
            {
                if (at != 1 || mine != null) return false;
                if (Here is not { door: <= 0, Free: > 0 } c) return true;
                c.door = StepOn;
                c.coming++;
                mine = c;
                line[me.spot] = null;
                return false;
            };
            sit = () => { mine.coming--; mine.sat++; Boarded++; };
            return true;
        }
    }
}
