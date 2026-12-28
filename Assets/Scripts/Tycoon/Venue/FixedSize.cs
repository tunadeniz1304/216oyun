using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// House Edge'de her eşya Catalog'daki ilk boyuyla ve o boyun aldığı en çok koltukla gelir (#411).
    /// Boyu değiştirilmiş eski kayıtlar ilk açılışta bir kere ilk boya döner, yerine sığmayan eşya satılır.
    /// Sonraki açılışlarda her eşya kaydedildiği boyda kalır (#728).
    public class FixedSize : GameSystem<FixedSize.Save>
    {
        /// done: bu salonun boyları elden geçti. #728'den önceki kayıtta yoktur.
        [Serializable] public class Save { public bool done; }

        /// Koltuk sayısı sınırsız istenir, Shape.SeatCount masanın aldığına indirir.
        public const int AllSeats = 99;
        /// Tablo, afiş ve aynanın iki yana en çok eğimi, derece.
        public const float MaxTilt = 15;

        /// Eşya çevrilebilir mi? Duvardakilerden yalnız üçü biraz eğilir.
        public static bool Turns(ItemDef def) => !def.wall && !WallBacked.Is(def.key) && def.key != Service.Door || def.key is "painting" or "poster" or "mirror";
        /// Duvar eşyasının izin verilen eğimi, 0-360 arası.
        public static float Tilt(ItemDef def, float rot) => Turns(def) ? Mathf.Repeat(Mathf.Clamp(Mathf.DeltaAngle(0, rot), -MaxTilt, MaxTilt), 360) : 0;

        /// Boyu ya da eğimi değiştiği için yerine sığıp sığmadığına bakılacak eşyalar.
        readonly List<int> changed = new();

        // Shop'tan önce çalışır: dükkân yeni değerleri sayar.
        // Kayıtta verisi olmayan sistem için de çağrılır: done burada değil MovedIn'de yazılır.
        public override void NewGame() => changed.Clear();
        public override void MovedIn() => Data.done = true; // yeni mekân zaten standart boylarla başlar
        public override void Loaded()
        {
            changed.Clear();
            if (G.Venue?.hall is not { } hall) return;
            if (Data.done) return;
            Data.done = true;
            foreach (var d in hall.items) if (Reset(d, hall)) changed.Add(d.id);
        }

        /// Eşyayı ilk boyuna döndürür. Satış değeri boyu değişmeden önceki gibi kalır. Yerine sığmayabilirse true.
        public static bool Reset(ItemData d, LayoutData hall)
        {
            var def = Catalog.Get(d.type);
            if (def == null || def.partition) return false;

            float was = PriceBySize(d);
            var first = def.NewData();
            var (len, wid) = StageRoom.SizeOf(d, hall) ?? (first.len, first.wid);
            float rot = def.wall ? Tilt(def, d.rot) : d.rot;
            bool moved = d.len != len || d.wid != wid || d.scale != 1 || Mathf.Abs(Mathf.DeltaAngle(rot, d.rot)) > .01f;
            (d.len, d.wid, d.scale, d.rot) = (len, wid, 1, rot);
            if (def.seatsAdjustable) d.seats = AllSeats;

            float now = Economy.Price(d);
            if (now != was && d.basis != now) (d.book, d.basis) = (Mathf.Max(0, d.book + was - d.basis), now);
            return moved;
        }

        /// Bu işten önceki fiyat: boyla çarpılırdı. Yalnız eski kaydın satış değerini korumak için.
        static float PriceBySize(ItemData d)
        {
            var r = ItemStats.Of(d.type);
            if (r == null) return Economy.Price(d);
            var def = Catalog.Get(d.type);
            float k = Mathf.Lerp(1, d.scale, .6f);
            if (d.type == "slot") k *= d.len;
            else if (d.type is not ("pendant" or "chandelier" or "pilaster"))
            {
                if (def.len != null) k *= d.len / def.len.def;
                if (def.wid != null) k *= d.wid / def.wid.def;
            }
            if (d.type is "plant" or "painting" or "rug") k = Mathf.Clamp(k, 100f / r.price, 500f / r.price);
            return Mathf.RoundToInt(r.price * k / 5) * 5;
        }

        /// Salon çizilince: ilk boyuna dönen eşya gerekirse duvardan içeri kayar, yine sığmıyorsa kalkar. Parasını Shop.Settle öder.
        public int Fit(World w)
        {
            int sold = 0;
            foreach (int id in changed)
            {
                if (w.data.items.Find(i => i.id == id) is not { } old) continue;
                var d = old.Clone();
                w.PullIn(d);
                if (!w.CanPlace(d, out _, false)) { w.Remove(id); sold++; }
                else if (!d.Same(old)) w.Replace(d, false);
            }
            changed.Clear();
            return sold;
        }

        // ---------- deneme ----------
        /// Eski kayıt gibi: eşyaların boyunu bozar. Menüye dönüp "Continue" deyince ilk boylarına dönmeli.
        public override void Dev(DevMenu m) => m.Button("Resize items like an old save", () =>
        {
            if (!GameMode.Building || World.I.data != G.Venue?.hall) { Hud.I.Toast("Only by day"); return; }
            foreach (var d in World.I.data.items.ToArray())
            {
                var n = d.Clone();
                n.scale = .7f;
                World.I.Replace(n, false);
            }
            Data.done = false;
            Hud.I.Toast("Go to the menu and continue", true);
        });
    }
}
