using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino.Tycoon
{
    /// İnsanların hareketlerinin sesi (#561): oturup kalkan, tuvalete giren, dans eden ve kapıdan çıkan müşteri, sahnedekiler, DJ, çalışanların görünen işi.
    /// Kimseye karışmaz, dışarıdan bakar: ne yaptıkları Agent'tan okunur. Müzik yok (KARARLAR 38): piyano arada tek bir akora dokunur.
    public sealed class PeopleSounds
    {
        /// Aynı ses en az gap, en çok gap + more saniye sonra yeniden duyulur. Gerçek saniyedir: hız düğmesi sesleri sıklaştırmaz.
        static readonly Dictionary<string, (float gap, float more, float loud)> rules = new()
        {
            // müşteri
            ["sit"] = (2.2f, 1, .24f), ["stand"] = (2.2f, 1, .22f), ["leave"] = (2.4f, .6f, .5f),
            ["walk"] = (1.8f, 1.4f, .24f), // sakin salonda yürüyen müşterinin ayak sesi
            ["entry"] = (2, .6f, .5f), ["hinge"] = (3, 1, .4f), ["pay"] = (3, 1, .5f), // eşikten giren, açılan kanat, kasadan parasını alan (#610)
            ["cheerup"] = (7, 5, .3f), ["sigh"] = (8, 5, .34f), // küçük kazanç ve kayıp: kalabalıkta her elde değil, arada bir
            ["cabin"] = (1.6f, 0, .4f), ["flush"] = (5, 2, .4f), ["tap"] = (4, 2, .34f),
            // sahne
            ["piano"] = (6, 4, .5f), ["mic"] = (17, 9, .4f), ["murmur"] = (9, 5, .4f), ["clap"] = (1.5f, 1, .34f),
            // eğlence masaları (#1241): seyrek, yalnız kameraya yakınken
            ["pool"] = (5.5f, 4.5f, .24f), ["foosball"] = (4.5f, 3.5f, .24f), ["airhockey"] = (4, 3, .24f), ["arcade"] = (5, 4, .22f), ["pinball"] = (4.5f, 3.5f, .24f),
            // dans pisti ve DJ kabini (#649): aralar uzun ve hep farklı, ritim çıkmaz
            ["step"] = (3, 3, .3f), ["vinyl"] = (6, 5, .34f),
            // çalışan
            ["sweep"] = (2.4f, .8f, .36f), ["wrench"] = (2.6f, 1.4f, .4f), ["tray"] = (1.8f, .6f, .42f),
            ["count"] = (5, 3, .4f), ["halt"] = (2, 0, .5f), // muhasebecinin sayımı, kapıcının durdurması
            ["papers"] = (4, 3, .36f), ["phone"] = (7, 4, .34f), ["notes"] = (6, 5, .3f), // müdürün evrakı ve telefonu, kasiyerin sayımı (#695)
        };
        /// Sıra beklemeyen sesler: hareketin tam o anında çalar (#695). Barmen çalkalar, döker, bardağı bırakır; fedai kavgaya girer; kasiyer parayı uzatır.
        static readonly Dictionary<string, float> moments = new() { ["shaker"] = .42f, ["pour"] = .36f, ["glass"] = .42f, ["tussle"] = .55f, ["notes"] = .4f };
        public static IEnumerable<string> Moments => moments.Keys;
        public static IEnumerable<string> All => rules.Keys;
        public static float Gap(string sound) => rules[sound].gap;

        /// Bütün bu sesler arasında en az bu kadar saniye geçer.
        public const float Breath = .5f;
        /// Bir kez olan ses (kapı, sifon) o anda sıra oyunun seslerindeyse en çok bu kadar bekler, sonra kaçar.
        public const float Patience = .5f;
        /// Çıkan müşteri kapıya bu kadar yaklaşınca kapı sesi gelir.
        const float AtDoor = .4f;
        /// Kısa anlık çalışan sesleri arasında genel nefes.
        public const float MomentBreath = .18f;
        /// Aynı anlık çalışan sesi en az bu kadar arayla çalar.
        public const float MomentGap = .45f;
        readonly Dictionary<string, float> momentNext = new();
        float momentFree;
        /// Bu müşteri sayısının altında sakin salonda yürüme sesi duyulur.
        public const int QuietCrowd = 10;
        /// Yürüme sesi yalnız kameraya bu kadar yakınken duyulur.
        public const float WalkNear = .45f;
        /// Eğlence masalarının sesi yalnız kameraya bu kadar yakınken duyulur (#1241).
        public const float PastimeNear = .35f;
        const float Stride = .55f;
        /// Akor her seferinde bunlardan biri kadar kayar; sırası zar, ezgi çıkmaz.
        static readonly float[] chords = { 1, .891f, 1.122f, .749f };

        /// Bir insanın son bakıştaki hâli.
        class Seen { public Guest guest; public bool used, left, washed, outside, reading, phoning; public Gesture gesture; public SeatKind kind; public float height; public int glasses, mix; public Vector3 at; public float walked; }
        readonly Dictionary<Agent, Seen> seen = new();
        readonly List<Agent> gone = new();
        /// Bu karede duyulmak isteyenler: her ses için kameraya en yakın olan.
        readonly Dictionary<string, (Vector3 at, float near, bool once, float pitch)> asked = new();
        /// Sırasını bekleyen tek seferlik sesler: nerede, ne zamana kadar.
        readonly Dictionary<string, (Vector3 at, float until, float pitch)> late = new();
        readonly List<string> order = new();
        readonly Dictionary<string, float> next = new();
        float free, clock;
        int opened = DoorLeaves.Openings; // kapının en son bilinen açılışı

        /// Müşterinin hesaptaki karşılığı: gülüşü ve homurdanması keyfine bağlıdır (#926). Bilinmiyorsa null.
        public Func<Agent, Guest> guest = a => Game.I?.Find<NightFloor>()?.GuestOf(a);
        /// Aynı iki sesin perdesi: keyifli müşteri ince güler, mutsuz kalın homurdanır, kalkarken içini çeker.
        public const float Laugh = 1.15f, Grumble = .8f, Weary = .92f;
        /// Homurdananın ya da içini çekip kalkanın sandalyesi, sesinden sonra gıcırdar.
        (Vector3 at, float when)? creak;

        /// Sesi çalar; duyulmadıysa false (uzakta ya da sıra oyunun seslerinde). Testler kendi kulağını takar.
        public Func<string, Vector3, float, float, bool> speaker = (sound, at, loud, pitch) => Sfx.Soft(sound, at, loud, pitch, sound == "piano");
        /// Anlık sesi çalar (moments).
        public Action<string, Vector3, float> moment = (sound, at, loud) => Sfx.Now(sound, at, loud);
        void Now(string sound, Vector3 at)
        {
            if (near(at) <= 0) return;
            if (clock < momentFree || clock < momentNext.GetValueOrDefault(sound)) return;
            moment(sound, at, moments[sound]);
            momentFree = clock + MomentBreath;
            momentNext[sound] = clock + MomentGap;
            if (rules.TryGetValue(sound, out var r)) next[sound] = clock + r.gap; // aynısı bir de sırayla gelmesin
        }
        public Func<Vector3, float> near = Sfx.Near;

        /// Yakın çekimde kazananın sevinci (#923): sırasını beklemez, salondakinden yüksektir.
        public void Front(Vector3 at) => moment("cheerup", at, rules["cheerup"].loud * TableSounds.FrontLoud);

        public void Clear() { seen.Clear(); next.Clear(); late.Clear(); creak = null; momentNext.Clear(); momentFree = 0; free = 0; opened = DoorLeaves.Openings; }

        bool Ready(string sound, float now) => now >= next.GetValueOrDefault(sound);

        /// once: bir kez olur, kaçarsa kaçar (oturma, kapı). Değilse sürüyor demektir, sırası gelince duyulur.
        void Ask(string sound, Vector3 at, bool once, float pitch = 1)
        {
            float d = near(at);
            if (d <= 0 || asked.TryGetValue(sound, out var a) && a.near >= d) return;
            asked[sound] = (at, d, once, pitch);
            if (once) late[sound] = (at, clock + Patience, pitch);
        }

        /// Her kare. now: gerçek saniye.
        public void Step(Game g, float now)
        {
            if (Crowd.I is not { } crowd || !World.I) return;
            clock = now;
            asked.Clear();
            foreach (var (sound, w) in late) if (w.until >= now) asked[sound] = (w.at, near(w.at), true, w.pitch);
            if (creak is { } c && now >= c.when) { creak = null; Ask("stand", c.at, true); }
            var toilet = Rooms.Area(RoomKind.Toilet);
            bool calm = crowd.Count(Role.Guest) < QuietCrowd;
            if (opened != DoorLeaves.Openings) { opened = DoorLeaves.Openings; Ask("hinge", new Vector3(HallPlan.DoorX(World.I.data) + .5f, 0, 0), true); }
            DanceMove bestDancer = null; float mostDance = 0;
            Agent bestMurmur = null; float mostMurmur = 0;
            bool needMurmur = Ready("murmur", now) && !(Rooms.Area(RoomKind.Stage) is { } && g.Find<RoomVisits>()?.Watching > 1) && g.Trust == TrustLevel.Low;
            foreach (var a in crowd.all)
            {
                if (!a) continue;
                if (!seen.TryGetValue(a, out var s)) seen[a] = s = new Seen { used = a.Using, left = a.wantsOut && AtTheDoor(a), glasses = a.body.TrayGlasses, outside = Outside(a), gesture = a.body.Doing, at = a.transform.position };
                if (a.worker == null) Guest(a, s, toilet);
                else Work(a, s);
                (s.used, s.gesture) = (a.Using, a.body.Doing);
                if (s.used) (s.kind, s.height) = (a.seat.spec.kind, a.seat.spec.height);
                Walk(a, s, calm);
                if (a.role == Role.Guest)
                {
                    if (a.TryGetComponent(out DanceMove d) && d.Share > .5f && near(a.transform.position) is var nd && nd > mostDance) (bestDancer, mostDance) = (d, nd);
                    if (needMurmur && !Outside(a) && !a.wantsOut && near(a.transform.position) is var nm && nm > mostMurmur) (bestMurmur, mostMurmur) = (a, nm);
                }
            }
            if (bestDancer && bestDancer.Tapped) Ask("step", bestDancer.transform.position, false);
            if (g.Find<ClubNight>() is { } club)
                foreach (var dj in club.DJs)
                    if (dj && dj.TryGetComponent(out DanceMove d) && d.Tapped) Ask("vinyl", dj.transform.position, false);
            if (Ready("murmur", now) && Rooms.Area(RoomKind.Stage) is { } stage && g.Find<RoomVisits>()?.Watching > 1) Ask("murmur", new Vector3(stage.center.x, 0, stage.center.y), false);
            else if (bestMurmur) Ask("murmur", bestMurmur.transform.position, false, .9f);
            Speak(now);

            if (seen.Count <= crowd.all.Count + 20) return;
            foreach (var a in seen.Keys) if (!a) gone.Add(a);
            foreach (var a in gone) seen.Remove(a);
            gone.Clear();
        }

        /// Pistte kameraya en yakın dansçının yere basan ayağı ve kabinde plağı iten el. Kaçarsa kaçar, sırası gelince sonraki harekette duyulur.
        void Dance(Game g, Crowd crowd)
        {
            DanceMove best = null;
            float most = 0;
            foreach (var a in crowd.all)
                if (a && a.role == Role.Guest && a.TryGetComponent(out DanceMove d) && d.Share > .5f && near(a.transform.position) is var n && n > most) (best, most) = (d, n);
            if (best && best.Tapped) Ask("step", best.transform.position, false);
            if (g.Find<ClubNight>() is not { } club) return;
            foreach (var dj in club.DJs)
                if (dj && dj.TryGetComponent(out DanceMove d) && d.Tapped) Ask("vinyl", dj.transform.position, false);
        }

        static bool AtTheDoor(Agent a) => (a.Pos - new Vector2(HallPlan.DoorX(World.I.data) + .5f, 0)).sqrMagnitude < AtDoor * AtDoor;

        /// Kapı duvarının dışında: kaldırımda, kuyrukta ya da daha belirmemiş.
        static bool Outside(Agent a) => a.Unborn || a.Pos.x < HallPlan.DoorX(World.I.data);

        void Guest(Agent a, Seen s, Rect? toilet)
        {
            var at = a.transform.position;
            // zil: içeri girmekte olan eşiği geçtiği anda. Kaldırımda yürüyen ve kuyrukta bekleyen çaldırmaz.
            bool outside = Outside(a);
            if (s.outside && !outside && a.role == Role.Guest && a.Inbound) Ask("entry", at, true);
            s.outside = outside;
            if (a.Using != s.used)
            {
                var (kind, height) = a.Using ? (a.seat.spec.kind, a.seat.spec.height) : (s.kind, s.height);
                if (kind == SeatKind.Stand) { if (!a.Using && a.wantsOut) Ask("pay", at, true); } // bankodan parasını alıp ayrıldı
                else if (kind == SeatKind.Stall) Ask(a.Using ? "cabin" : "flush", at, true);
                else if (height > .1f) // ayakta oynanan yerde sandalye yok
                {
                    if (!a.Using && Mood(a, s) < NightNumbers.MoodUnhappy && Ready("sigh", clock)) { Ask("sigh", at, true, Weary); creak = (at, clock + Breath); }
                    else Ask(a.Using ? "sit" : "stand", at, true);
                }
                if (a.Using) Mood(a, s); // giderken hesaptan silinmiş olur, kim olduğu otururken öğrenilir
            }
            // masada küçük kazanç ve kayıp (HallCheer); büyük kazancın kendi sesi var (NightFloor)
            if (a.Using)
            {
                if (a.body.act == Act.PlayTable && Pastimes.SoundOf(a.seat?.item?.data?.type) is { } pastime && near(at) >= PastimeNear) Ask(pastime, at, false);
                if (a.body.Doing != s.gesture && a.body.Doing is (Gesture.Win or Gesture.Lose)) React(a, s, at);
            }
            else if (a.body.act == Act.Cheer && a.StateName == "Think") Ask("clap", at, false); // sahneyi ayakta seyreden alkışlıyor
            if (!s.left && a.wantsOut && AtTheDoor(a)) { s.left = true; Ask("leave", at, true); }

            bool washing = toilet is { } r && r.Contains(a.Pos) && !a.Using && a.seat == null && a.body.act != Act.Walk && AtSink(a.Pos);
            if (washing && !s.washed) Ask("tap", at, true);
            s.washed = washing;
        }

        float? Mood(Agent a, Seen s) => (s.guest ??= guest(a))?.mood;

        /// Küçük kazanç ve kayıp: mutsuz kazanınca gülmez, keyifli kaybedince içini çekmez. Aralar rules'tadır, her elde duyulmaz.
        void React(Agent a, Seen s, Vector3 at)
        {
            float? mood = Mood(a, s);
            bool happy = mood >= GuestMind.Happy, unhappy = mood < NightNumbers.MoodUnhappy;
            if (a.body.Doing == Gesture.Win) { if (!unhappy) Ask("cheerup", at, true, happy ? Laugh : 1); }
            else if (!happy) Ask("sigh", at, true, unhappy ? Grumble : 1);
        }

        /// Yürüyen müşterinin ayak sesi: sakin salonda, kameraya yakınken ve her adımda bir kere.
        void Walk(Agent a, Seen s, bool calm)
        {
            var pos = a.transform.position;
            float step = Vector3.Distance(pos, s.at);
            s.at = pos;
            if (Outside(a) || a.Using || a.body.act is not (Act.Walk or Act.Serve) || step <= .002f || step >= 2f || (a.TryGetComponent(out DanceMove d) && d.Share > .5f))
            {
                s.walked = 0;
                return;
            }
            s.walked += step;
            if (s.walked < Stride) return;
            s.walked = 0;
            if (calm && near(pos) >= WalkNear) Ask("walk", pos, false);
        }

        /// Lavabonun kabini, yani oturma yeri yoktur.
        static bool AtSink(Vector2 p)
        {
            foreach (var i in World.I.items.Values)
                if (i && i.data.type == "wc" && i.seats.Count == 0 && (p - new Vector2(i.data.x, i.data.z)).sqrMagnitude < 1) return true;
            return false;
        }

        void Work(Agent a, Seen s)
        {
            var at = a.transform.position;
            if (a.Using)
            {
                if (a.seat.spec.kind switch { SeatKind.Pianist => "piano", SeatKind.Singer => "mic", SeatKind.Cashier => "notes", _ => null } is { } sound) Ask(sound, at, false);
            }
            else if (a.body.act == Act.Sweep) Ask("sweep", at, false);
            else if (a.body.act == Act.Fix) Ask("wrench", at, false);
            else if (a.role == Role.Accountant && a.body.act == Act.Note) Ask("count", at, false);
            if (a.body.Doing == Gesture.Stop && s.gesture != Gesture.Stop) Ask("halt", at, true);
            if (a.body.Doing == Gesture.Part && s.gesture != Gesture.Part) Now("tussle", at);
            if (a.body.Doing == Gesture.Pay && s.gesture != Gesture.Pay) Now("notes", at);

            // barmen: çalkalarken, dökerken, bardağı bırakırken
            int mix = a.body.MixStep;
            if (mix != s.mix && (mix switch { 1 => "shaker", 2 => "pour", 0 when s.mix == 3 => "glass", _ => null }) is { } drink) Now(drink, at);
            s.mix = mix;

            // müdür: telefonu kulağına kaldırır, arada indirip evraka bakar
            bool phoning = a.body.OnPhone, reading = phoning && a.body.Reading;
            if (reading && !s.reading) Ask("papers", at, true);
            else if (phoning && !reading && (s.reading || !s.phoning)) Ask("phone", at, true);
            (s.phoning, s.reading) = (phoning, reading);

            int glasses = a.role == Role.Waiter ? a.body.TrayGlasses : 0; // tepsiden bardak alındı ya da tepsi barda doldu
            if (glasses != s.glasses) Ask("tray", at, true);
            s.glasses = glasses;
        }

        /// Bir karede en çok bir ses: önce kaçacak olan, sonra en uzun süredir susan.
        void Speak(float now)
        {
            if (now < free || asked.Count == 0) return;
            order.Clear();
            foreach (var sound in asked.Keys) if (Ready(sound, now)) order.Add(sound);
            order.Sort((x, y) => asked[x].once != asked[y].once ? asked[x].once ? -1 : 1 : next.GetValueOrDefault(x).CompareTo(next.GetValueOrDefault(y)));
            foreach (var sound in order)
            {
                var (gap, more, loud) = rules[sound];
                if (!speaker(sound, asked[sound].at, loud, sound == "piano" ? chords[Random.Range(0, chords.Length)] : asked[sound].pitch)) continue;
                if (sound == "sigh" && asked[sound].pitch == Grumble) creak = (asked[sound].at, now + Breath);
                next[sound] = now + gap + Random.Range(0, more);
                free = now + Breath;
                late.Remove(sound);
                return;
            }
        }
    }
}
