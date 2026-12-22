namespace Casino
{
    /// Dayıdan kalan yorgun salon: küçük, eksik ama çalışır.
    public static class StoryHall
    {
        public static LayoutData Make()
        {
            var l = new LayoutData(); l.room.w = 13; l.room.d = 10; l.room.wall = 2; l.people.waiters = 1; l.people.guards = 1;
            ItemData Add(string type, float x, float z, float rot = 0, float len = 0, int a = -1, int seats = -1, int v = -1) { var d = Catalog.Get(type).NewData(); d.id = l.nextId++; d.x = x; d.z = z; d.rot = rot; if (len > 0) d.len = len; if (a >= 0) d.colA = a; if (v >= 0) d.variant = v; d.seats = seats; l.items.Add(d); return d; }
            void Wall(string type, int host, float u, float h = 0, int v = -1) { var d = Add(type, 0, 0, 0, 0, -1, -1, v); d.host = host; d.u = u; if (h > 0) d.h = h; }
            Add("roulette", -2.5f, 2.5f); Add("blackjack", -2.25f, -2f); Add("slot", 3.5f, 4.24f, 0, 2); Add("cashier", 4.5f, -3.25f, 0, 1.6f); Add("plant", -6.1f, 4.6f);
            Wall("sconce", -1, -5f); Wall("sconce", -1, .6f); Wall("clock", -1, -2.5f, 2.05f); Wall("painting", -2, 1.5f, 1.8f, 6); Wall("sconce", -2, -1.5f);
            Economy.Age(l); return l;
        }

        /// Kahvehanenin arka odası: çay ocağı, soba, iki lamba ve yer bekleyen boş bir orta.
        public static LayoutData BackRoom()
        {
            var l = new LayoutData(); l.room.w = 9; l.room.d = 8; l.room.look = 1; l.room.wall = 2; l.room.wood = 1; l.room.floor = 7; l.people.waiters = 0; l.people.guards = 0; l.people.speed = 1.15f;
            ItemData Add(string type, float x, float z, float rot = 0, float len = 0, int a = -1, int b = -1, int v = -1) { var d = Catalog.Get(type).NewData(); d.id = l.nextId++; d.x = x; d.z = z; d.rot = rot; if (len > 0) d.len = len; if (a >= 0) d.colA = a; if (b >= 0) d.colB = b; if (v >= 0) d.variant = v; l.items.Add(d); return d; }
            void Wall(string type, int host, float u, float h = 0, int v = -1) { var d = Add(type, 0, 0, 0, 0, -1, -1, v); d.host = host; d.u = u; if (h > 0) d.h = h; }
            Add("tea", -2.6f, 3.42f, 0, 1.6f); Add("soba", 4.1f, -3.45f, 90); Add("crate", 3.85f, 3.55f, 0, 0, -1, -1, 1); Add("crate", 2.95f, 3.6f, 20, 0, -1, -1, 2); Add("pendant", -1.2f, .2f, 0, 0, 0); Add("pendant", 1.9f, .2f, 0, 0, 0); var r = Add("round", 3f, -1.9f, 20, .8f, 8, 1, 1); r.seats = 3;
            Wall("poster", -1, .15f, 0, 1); Wall("poster", -2, 1.6f, 1.8f, 0); Wall("clock", -2, .2f, 2.05f);
            Economy.Age(l); return l;
        }
    }
}
