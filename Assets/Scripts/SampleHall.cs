using UnityEngine;

namespace Casino
{
    /// İlk açılışta gelen örnek salon (hedef görselin düzenine yakın, küçük bir başlangıç).
    public static class SampleHall
    {
        public static LayoutData Empty(LayoutData from = null) { var l = new LayoutData(); if (from != null) { l.room = JsonUtility.FromJson<RoomData>(JsonUtility.ToJson(from.room)); l.people = JsonUtility.FromJson<PeopleData>(JsonUtility.ToJson(from.people)); l.nextId = from.nextId; } return l; }

        public static LayoutData Make()
        {
            var l = new LayoutData(); l.room.w = 18; l.room.d = 14; l.people.guests = 22; l.people.waiters = 2; l.people.guards = 3;
            ItemData Add(string type, float x, float z, float rot = 0, float len = 0, float wid = 0, int a = -1, int b = -1, int v = -1, int seats = -1) { var d = Catalog.Get(type).NewData(); d.id = l.nextId++; d.x = x; d.z = z; d.rot = rot; if (len > 0) d.len = len; if (wid > 0) d.wid = wid; if (a >= 0) d.colA = a; if (b >= 0) d.colB = b; if (v >= 0) d.variant = v; d.seats = seats; l.items.Add(d); return d; }
            ItemData Wall(string type, int host, float u, float h = 0, float len = 0, float wid = 0, int a = -1, int b = -1, int v = -1, int side = 0) { var d = Add(type, 0, 0, 0, len, wid, a, b, v); d.host = host; d.side = side; d.u = u; if (h > 0) d.h = h; return d; }

            // ana salon
            Add("roulette", -5.5f, 4.25f, 0, 3f); Add("roulette", -1.5f, 4.25f, 0, 3f); Add("blackjack", -5.5f, .75f); Add("blackjack", -2f, .75f, 0, 2.4f, 0, 1); Add("poker", -4.5f, -3.5f, 0, 2.8f);
            // slot köşesi
            Add("slot", 5.5f, 6.24f, 0, 6); Add("slot", 8.18f, 2.75f, 90, 4); Add("slot", 4.5f, 2.25f, 0, 4);
            Add("wall", 1.75f, 5.5f, 90, 3f);
            // sahne ve kanepeler
            Add("stage", 7.5f, -1.5f, 90, 4.5f, 3f); Add("curtain", 8.75f, -1.5f, 90, 4.5f); Add("piano", 7.75f, -.25f, 90); Add("mic", 6.75f, -2.25f, 90);
            Add("round", 3.75f, -1f, 0, 0, 0, -1, -1, -1, 3); Add("round", 3.75f, -3.25f, 45, 0, 0, -1, -1, -1, 3); Add("rug", 1.5f, -5.5f, 0, 4f, 2.5f); Add("sofa", 1.5f, -4.6f, 0, 2.2f); Add("coffee", 1.5f, -5.6f); Add("armchair", -.1f, -5.6f, 270); Add("armchair", 3.1f, -5.6f, 90); Add("lamp", 3.25f, -4.6f);
            // kasa
            Add("cashier", 6f, -5.25f, 0, 3.6f); Add("safe", 8.5f, -4.4f, 90); Add("safe", 8.5f, -5.3f, 90);
            // dekor
            Add("plant", -8.7f, 6.7f); Add("plant", 1.35f, 6.7f); Add("plant", -8.7f, -6.7f, 0, 0, 0, 1); Add("rope", -7.25f, 2.25f, 90, 2f); Add("rope", -7.25f, -2.25f, 90, 2f); Add("chips", .25f, 2.25f); Add("dice", -7.9f, -5.2f, 30);
            foreach (float u in new[] { -7.6f, -3.5f, .4f }) Wall("sconce", -1, u);
            foreach (float u in new[] { -5.55f, -1.55f }) Wall("pilaster", -1, u);
            Wall("neon", -1, 5.5f, 2.35f, 2f); Wall("painting", -1, -6.6f, 1.85f, 1.1f, .8f, -1, -1, 0); Wall("painting", -1, -4.5f, 1.85f, .9f, .9f, -1, -1, 6); Wall("clock", -1, -2.5f, 2.05f); Wall("mirror", -1, -.6f, 1.75f); Wall("suits", -2, 5.4f, 2f, 1.8f); Wall("sconce", -2, 6.55f); Wall("sconce", -2, 4.25f);
            return l;
        }
    }
}
