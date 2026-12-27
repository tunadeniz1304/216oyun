using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Gece açılınca DJ kabininin başına DJ geçer (#606). Yalnız görüntüdür: maaşı, yeteneği ve kaydı yoktur, kabinle birlikte gelir.
    /// Kabin bozuk ya da kapalıysa DJ de yoktur. Dans edenleri RoomVisits yollar.
    public class ClubNight : GameSystem
    {
        /// Kabinlere bakma sıklığı ve DJ'in belirme süresi, saniye.
        const float LookEvery = .4f, Appear = .4f;

        readonly Dictionary<PlacedItem, PersonBody> djs = new();
        readonly List<PlacedItem> gone = new();
        bool open;
        float look;

        /// Şu an çalan DJ sayısı.
        public int Playing { get { int n = 0; foreach (var (p, b) in djs) if (p && b) n++; return n; } }

        /// Kabinlerdeki DJ'ler; sesleri PeopleSounds'tan gelir (#649).
        public Dictionary<PlacedItem, PersonBody>.ValueCollection DJs => djs.Values;

        public override void NightStart() { Clear(); open = true; look = 0; }
        public override void NightEnd(NightReport report) => Clear();
        public override void MovingOut(VenueData old) => Clear();

        void Clear()
        {
            foreach (var b in djs.Values) Remove(b);
            djs.Clear();
            open = false;
        }
        static void Remove(PersonBody b)
        {
            if (!b) return;
            if (Application.isPlaying) Object.Destroy(b.gameObject); else Object.DestroyImmediate(b.gameObject);
        }

        public override void Tick(float dt)
        {
            if (!open || G.Skipping || !World.I) return;
            foreach (var b in djs.Values)
                if (b && b.transform.localScale.x < Size) b.transform.localScale = Vector3.one * Mathf.MoveTowards(b.transform.localScale.x, Size, dt / Appear);
            if ((look -= dt) > 0) return;
            look = LookEvery;
            gone.Clear();
            foreach (var (p, b) in djs) if (!p || !b || !Works(p)) gone.Add(p);
            foreach (var p in gone) { Remove(djs[p]); djs.Remove(p); }
            foreach (var p in World.I.items.Values) if (p.data.type == "dj" && Works(p) && !djs.ContainsKey(p)) djs[p] = Stand(p);
        }

        bool Works(PlacedItem p) => G.OutOfUse(p.data) == null;
        static float Size => World.I.data.people.height;

        /// DJ'i kabinin basamağına koyar, yüzü salona. Kabinin çocuğudur: taşınınca onunla gider, satılınca onunla kalkar.
        static PersonBody Stand(PlacedItem p)
        {
            var go = new GameObject("DJ");
            go.transform.SetParent(p.transform, false);
            go.transform.localPosition = Shapes.DJSpot;
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            go.transform.localScale = Vector3.one * .05f;
            var body = go.AddComponent<PersonBody>();
            body.Init(Dress);
            body.act = Act.Idle;
            var (mesh, subs) = PersonMesh.Get("headphones", Shapes.Headphones);
            var phones = Mats.Spawn("Headphones", mesh, subs, go.transform.Find("Rig/Hips/Torso/Head")).transform;
            if (PersonCast.On) phones.localScale = Vector3.one * .62f; // hazır çizilmiş kişinin başı daha küçük
            DanceMove.Of(body, () => true, p.data.id % 7, true);
            return body;
        }

        /// Hep aynı kişi: koyu kısa saç, turkuaz üst.
        static Look Dress => new()
        {
            role = Role.Doorman, skin = Pal.Skin3, hair = Pal.Hair1, style = Hair.Short, beard = true,
            top = Pal.Teal, bottom = Pal.Black, accent = Pal.White, shoe = Pal.White, sleeves = false, figure = "dj_baris",
        };

        public override void Dev(DevMenu m) => m.Row("DJ and dancers", () => $"{Playing}, {G.Find<RoomVisits>()?.Dancing ?? 0}");
    }
}
