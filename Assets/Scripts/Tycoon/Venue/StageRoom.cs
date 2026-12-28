using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Sahne odası ve gösteri. Oda platformu, perdesi, piyanosu ve mikrofonuyla birlikte gelir; eşyalar odanın içinde taşınabilir.
    /// Şarkıcı mikrofonun, piyanist piyanonun başında çalışır (StaffFloor). Getirdikleri Staff.Mods içinde, sayıları ShowNumbers'ta.
    public class StageRoom : GameSystem
    {
        /// Odayla gelenler. Yalnız bu odaya konurlar (RoomDefs).
        public static readonly string[] Kit = { "stage", "curtain", "piano", "mic" };
        /// Odanın rahat sığdığı en az genişlik.
        public const float Narrowest = 4.4f;

        float applause, headsIn;

        /// Bir şarkıcı ve bir piyanist çalışır, ikinci mikrofon ya da piyano boşa para olur (#779). Eskiden alınmış fazlası yine taşınır.
        public static string WhyNoMore(LayoutData hall, string type, int id) =>
            type is "mic" or "piano" && hall != null && !hall.items.Exists(i => i.id == id) && hall.items.Exists(i => i.type == type)
                ? $"One {(type == "mic" ? "microphone" : "piano")} is enough" : null;

        // ---------- gösteri ----------
        /// Bu kişi şimdi sahneye çıkabilir mi? Şarkıcıya mikrofon, piyaniste piyano gerekir; ikisi de platformun üstünde olmalı.
        public static bool Ready(Worker w) => w.Role == Role.Singer && Works(Game.I, w.pianist ? "piano" : "mic");

        /// Mikrofon platformda ve çalışıyor mu? Ünlü şarkıcı (StarNight) da bunu ister.
        public static bool MicReady => Works(Game.I, "mic");

        static bool Works(Game g, string type)
        {
            if (g?.Venue?.hall is not { } hall || Building.IsFlooded(RoomKind.Stage) || Rooms.Unfinished(RoomKind.Stage)) return false;
            return hall.items.Exists(i => i.type == type && g.OutOfUse(i) == null && hall.items.Exists(p => p.type == "stage" && OnTop(p, i)));
        }
        static bool OnTop(ItemData platform, ItemData d) => PlacedItem.FootprintOf(platform, Catalog.Build(platform)).Contains(new Vector2(d.x, d.z), -.05f);

        /// Şu an sahnede biri var mı?
        public static bool On
        {
            get
            {
                if (StarNight.On) return true;
                if (Game.I?.Find<Staff>() is not { } staff) return false;
                foreach (var w in staff.All) if (Ready(w)) return true;
                return false;
            }
        }

        // ---------- oda ----------
        /// Platform odanın sağ duvarına yaslıdır ve sola bakar: kapıdan giren önünde durur, kameradan da yüzü görünür.
        /// Kapı tarafında geçit kalır.
        static (float front, float back, float middle, float length) Platform(RoomZone z)
        {
            var r = HallPlan.Of(z);
            float deep = Mathf.Clamp(r.width - 1.9f, 1.5f, 2.4f), length = Mathf.Min(3.2f, r.height - .7f), back = r.xMax - .04f;
            return (back - deep, back, r.yMin + .06f + length / 2, length);
        }

        /// Odayla gelen eşyalar, yerlerinde. Bedelleri odanın içindedir: satınca para etmezler.
        public static List<ItemData> Furniture(RoomZone z)
        {
            var (front, back, middle, length) = Platform(z);
            var list = new List<ItemData>();
            ItemData Add(string type, float x, float along, Action<ItemData> size = null)
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z, d.rot) = (x, middle + along, 90);
                size?.Invoke(d);
                d.basis = Economy.Price(d);
                list.Add(d);
                return d;
            }
            Add("stage", (front + back) / 2, 0, d => (d.len, d.wid) = (length, back - front));
            Add("curtain", back - .2f, 0, d => d.len = length);
            Add("piano", back - 1.02f, length / 2 - .72f);
            Add("mic", front + .5f, -.45f);
            return list;
        }

        /// Sahne odasındaki platform ve perde boyunu odadan alır (FixedSize). Başka eşyada null.
        public static (float len, float wid)? SizeOf(ItemData d, LayoutData hall)
        {
            if (d.type is not ("stage" or "curtain")) return null;
            if (hall.rooms.Find(z => z.room == nameof(RoomKind.Stage) && HallPlan.Of(z).Contains(new Vector2(d.x, d.z))) is not { } zone) return null;
            var (front, back, _, length) = Platform(zone);
            return d.type == "stage" ? (length, back - front) : (length, d.wid);
        }

        /// Seyircinin durduğu yer: platformun önü.
        public static Rect Audience(RoomZone z)
        {
            var r = HallPlan.Of(z);
            return Rect.MinMaxRect(r.xMin + .35f, r.yMin + .35f, Platform(z).front - .35f, r.yMax - .7f);
        }

        /// Seyircilerin arası, metre.
        public const float SpotSpace = .62f;
        /// Seyircinin durduğu yerler, sahneye en yakından: sıralar şaşırtmalıdır, arkadaki öndekinin omzundan bakar.
        public static List<Vector2> Spots(RoomZone z)
        {
            var r = Audience(z);
            var list = new List<Vector2>();
            int rows = Mathf.FloorToInt(Mathf.Max(0, r.width) / (SpotSpace * .87f)) + 1;
            for (int i = 0; i < rows && r.width > 0; i++)
                for (float y = r.yMin + (i % 2) * SpotSpace / 2; y <= r.yMax + .001f; y += SpotSpace) list.Add(new Vector2(r.xMax - i * SpotSpace * .87f, y));
            return list;
        }

        /// p seyircilerin arası mı? Gezinen müşteri orada durmaz, yerler seyredenindir.
        public static bool InFront(LayoutData l, Vector2 p)
        {
            if (l.rooms.Find(z => z.room == nameof(RoomKind.Stage)) is not { } zone) return false;
            var r = Audience(zone);
            return r.width > 0 && p.x > r.xMin - .5f && p.x < r.xMax + .5f && p.y > r.yMin - .5f && p.y < r.yMax + .4f;
        }

        /// Yeni alınan odayla gelen takım, salonun sıradaki numaralarıyla. Salona Rooms ekler.
        internal static List<ItemData> Delivery(LayoutData hall, RoomZone z)
        {
            var list = Furniture(z);
            for (int i = 0; i < list.Count; i++) list[i].id = hall.nextId + i;
            return list;
        }

        // ---------- gece ----------
        public override void NightStart() => (applause, headsIn) = (6, 4);

        /// Arada bir alkış; seyreden yoksa susar.
        public override void Tick(float dt)
        {
            if (G.Skipping || !World.I) return;
            if ((headsIn -= dt) <= 0) { headsIn = UnityEngine.Random.Range(HeadsFrom, HeadsTo); TurnHeads(); }
            if ((applause -= dt) > 0) return;
            applause = 16;
            if (On && Rooms.Area(RoomKind.Stage) is { } r && G.Find<RoomVisits>()?.Watching > 0) Sfx.At("cheer", new Vector3(r.center.x, 0, r.center.y), .8f);
        }

        /// Sahneye bu kadar yakın masada oynayan arada başını çevirir (#1002); kaç saniyede bir ve ne kadar bakılır.
        public const float NearStage = 9.5f;
        const float HeadsFrom = 1.6f, HeadsTo = 3.6f, HeadFrom = 1.8f, HeadTo = 3;
        /// Sahnenin ortası. Oda yoksa null.
        public static Vector2? Middle => World.I && World.I.data.rooms.Find(z => z.Is(RoomKind.Stage)) is { } z && Platform(z) is var p ? new Vector2((p.front + p.back) / 2, p.middle) : null;

        /// Yakındaki oyunculardan biri (all: hepsi) sahneye bakar. Oyun sürer, yalnız başı döner; sevinen, üzülen ve kadeh kaldıran rahat bırakılır. Dönen: bakan sayısı.
        public int TurnHeads(bool all = false)
        {
            if (!On || Middle is not { } stage || !Crowd.I) return 0;
            var near = new List<Agent>();
            foreach (var a in Crowd.I.all)
                if (a && a.role == Role.Guest && a.Using && a.seat.item && a.seat.spec.kind is SeatKind.Table or SeatKind.Slot && a.body.act is Act.PlayTable or Act.PlaySlot && a.body.Doing == Gesture.None
                    && !a.Glancing && !a.Noticing && !a.Awaited && (a.Pos2 - stage).sqrMagnitude < NearStage * NearStage && !(Rooms.At(a.Pos2) is RoomKind.Vip)) near.Add(a);
            while (!all && near.Count > 1) near.RemoveAt(UnityEngine.Random.Range(0, near.Count));
            foreach (var a in near) Glance.At(a, new Vector3(stage.x, 0, stage.y), 0, UnityEngine.Random.Range(HeadFrom, HeadTo), true);
            return near.Count;
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Stage and performers", () => { m.Toggle(); if (Show() is { } why) Hud.I.Toast(why); });
            m.Row("On stage", () => On ? $"{G.Find<Staff>().Count(Role.Singer)} performers" : "Nobody");
        }

        /// F1 menüsü: 3. mekâna geçer, sahne odasını açar, şarkıcı ve piyanist tutar. Olmadıysa nedeni.
        public string Show()
        {
            if (G.Phase == Phase.Report) G.NextDay();
            if ((G.Venue?.tier ?? 0) < 3 && G.Find<Moving>()?.Jump(3) is { } why) return why;
            if (G.Phase != Phase.Day) return "Only by day";
            if (IntroStage.I) IntroStage.I.End(); // ara sahne eşyaları saklıyor
            if (G.Find<Rooms>()?.OpenStage() == false) return "No space for the stage here";
            var staff = G.Find<Staff>();
            while (staff != null && staff.Count(Role.Singer) < StaffTuning.Max(Role.Singer)) staff.ForceHire(Role.Singer);
            return null;
        }
    }

    /// Sanatçının sayıları. Denge işi (#343) burayı ayarlar.
    public static class ShowNumbers
    {
        /// Sahnedeki her sanatçının cazibesi. BALANCE bölüm 6: yeteneği 4 olan +15.
        public static int Appeal(int skill) => 3 + 3 * skill;
        /// Öneri: cazibe tavandayken (NightNumbers.AppealCeiling) de sanatçılı gece dolsun diye gelmek isteyenleri artırır.
        public static float Demand(int skill) => 1 + .04f * skill;
    }

    public partial class Rooms
    {
        /// F1: sahne odasını bedava açar. Yeri bu mekânda belli değilse son odanın yanına konur. false: sığmadı.
        public bool OpenStage()
        {
            if (Has(RoomKind.Stage)) return true;
            if (Hall == null || G.Phase != Phase.Day) return false;
            var stage = RoomDefs.Of(RoomKind.Stage);
            if (Lot(RoomKind.Stage) != null)
            {
                float size = Find(RoomKind.Stage, 0) != null ? 0 : Sizes(RoomKind.Stage)[0];
                if (Find(RoomKind.Stage, size) == null) return false;
                Open(stage, size);
                return true;
            }
            var h = HallPlan.Hall(Hall);
            float at = h.xMin;
            foreach (var z in Hall.rooms) at = Mathf.Max(at, HallPlan.Of(z).xMax + HallPlan.Wall);
            const float width = 5.4f;
            if (at + width > h.xMax) return false;
            Open(stage, width, Area(at, width));
            return true;
        }
    }
}
