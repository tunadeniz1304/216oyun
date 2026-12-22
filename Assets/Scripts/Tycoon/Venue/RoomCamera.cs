using UnityEngine;

namespace Casino.Tycoon
{
    /// IsoCamera salonu dünyanın ortasında sanır ve yalnız room.w x room.d'yi kadraja alır. Oda varsa aynı kadraj bütün binaya göre kurulur.
    /// IsoCamera.Fit ölçüyü HallPlan.All'dan alırsa bu dosyaya gerek kalmaz.
    public static class RoomCamera
    {
        /// Her kare çağrılır. Biri salonu yeni kadraja aldıysa düzeltir, oyuncunun kendi seçtiği görüntüye dokunmaz.
        public static void Keep(World w)
        {
            var cam = IsoCamera.I;
            if (!cam || w.data.rooms.Count == 0) return;

            var (target, size) = (cam.target, cam.size);
            cam.Frame();
            if (cam.target != target || cam.size != size) { cam.target = target; cam.size = size; return; }
            Frame(w);
        }

        public static void Frame(World w)
        {
            var hall = w.data.room;
            var all = HallPlan.All(w.data);
            w.data.room = new RoomData { w = all.width, d = all.height, look = hall.look };
            IsoCamera.I.Frame();
            w.data.room = hall;
            IsoCamera.I.target += new Vector3(all.center.x, 0, all.center.y);
        }
    }
}
