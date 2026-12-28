using System;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Ünlü şarkıcı gecesinin sayıları (#427). Hepsi başlangıç önerisidir.
    public static class StarNumbers
    {
        /// Kumarhanenin gecelik kârının (docs/DENGE.md) yaklaşık üç katı.
        public const int Fee = 30000;
        /// Gelen her müşterinin kapıda ödediği bilet.
        public const int Ticket = 100;
        /// İki gösteri arasında geçmesi gereken en az gece.
        public const int Rest = 5;
        /// Gelmek isteyenler ve oyun masası boş olmasa da içeri sığan kalabalık.
        public const float Demand = 1.5f, Crowd = 1.3f;
        public const int Vips = 3, Reputation = 8;
    }

    /// Bir geceliğine tutulan ünlü şarkıcı (#427). Gündüz tutulur, ücreti o an ödenir, kapılar açılana kadar iptal edilebilir.
    /// O gece mikrofonda o vardır; yer bulamayan müşteri küsmez, sahneyi seyreder. Düğmesi StaffPanel'de, bedeni StaffFloor'da.
    public class StarNight : GameSystem<StarNight.Save>
    {
        /// Son tutulduğu gece. 0: hiç gelmedi.
        [Serializable] public class Save { public int night; }

        public const string Name = "Mira Lane";
        /// Rapordaki satırlar.
        public const string Fee = "Star singer", Tickets = "Show tickets";

        /// Gecenin müşterisi belli olduktan (NightShift 0) sonra, giderlerden (Costs 40) önce.
        public override int Order => 6;

        bool played;

        /// Bu gece için tutuldu mu?
        public bool Booked => G.Venue != null && Data.night == G.Night;
        /// Yeniden gelmesine kaç gece var? 0: bu gece gelebilir.
        public int Wait => Data.night > 0 ? Mathf.Max(0, Data.night + StarNumbers.Rest + 1 - G.Night) : 0;

        /// Salondaki kişi: personel listesinde yoktur, maaş almaz. Bu gece yoksa null.
        public static Worker Star => Game.I?.Find<StarNight>() is { Booked: true } ? Person : null;
        public static readonly Worker Person = new() { name = Name, role = nameof(Role.Singer), who = Name };
        /// Bu gece sahnede mi?
        public static bool On => Star != null && StageRoom.MicReady;

        /// Hep aynı yüz, altın elbise.
        public static Look Dress() => new()
        {
            role = Role.Singer, skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Long, skirt = true,
            top = Pal.Gold, bottom = Pal.Gold, shoe = Pal.Gold, accent = Pal.Gold, figure = "star_diva",
        };

        // ---------- tutma ----------
        /// null: bu gece için tutulabilir.
        public string WhyNot()
        {
            if (Booked) return "Already booked for tonight";
            if (G.Phase != Phase.Day) return "Only by day";
            if (BoatNight.Tonight) return "You are on the boat tonight";
            if (!Rooms.Has(RoomKind.Stage)) return "Needs a stage";
            if (Rooms.Unfinished(RoomKind.Stage)) return "The stage opens tomorrow";
            if (Wait > 0) return Wait == 1 ? "Back tomorrow" : $"Back in {Wait} nights";
            if (!StageRoom.MicReady) return "The stage is not ready";
            return G.Cash < StarNumbers.Fee ? "Not enough cash" : null;
        }

        public bool Book()
        {
            if (WhyNot() != null) return false;
            Data.night = G.Night;
            G.Add(Stat.Cash, -StarNumbers.Fee, Fee);
            return true;
        }

        /// Kapılar açılmadan vazgeçmek: para geri gelir, bekleme başlamaz.
        public bool Cancel()
        {
            if (!Booked || G.Phase is not (Phase.Day or Phase.Map)) return false;
            Data.night = 0;
            G.Add(Stat.Cash, StarNumbers.Fee, Fee);
            return true;
        }

        /// O gün taşınan, parasını geri alır: yeni mekânda sahne yok. Bekleme süresi oyuncuyla gelir.
        public override void MovingOut(VenueData old) => Cancel();

        /// Parası ödenmiş gösteri boşa gitmesin.
        public override string WhyClosed() => Booked && !StageRoom.MicReady ? "Fix the stage or cancel tonight's star" : null;

        // ---------- gece ----------
        public override void Mods(ModSheet m)
        {
            if (!On) return;
            m.Times(Mod.Demand, StarNumbers.Demand, Fee);
            m.Add(VipRoom.Guests, StarNumbers.Vips, Fee);
        }

        public override void NightStart()
        {
            played = On;
            if (played && !G.Skipping && Hud.I) Hud.I.Toast($"{Name} takes the stage", true);
        }

        public override void NightEnd(NightReport report)
        {
            if (!played) return;
            played = false;
            int guests = G.Find<NightShift>()?.Sim?.Guests.Count ?? 0;
            G.Add(Stat.Cash, guests * StarNumbers.Ticket, Tickets);
            G.Add(Stat.Reputation, StarNumbers.Reputation, Fee);
            report.good.Add($"{Name} sang for {guests} guests.");
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Star singer tonight", () => { m.Toggle(); Hud.I.Toast(BookNow() ?? $"{Name} sings tonight", Booked); });
            m.Button("Star singer can come again", () => { if (!Booked) Data.night = 0; });
            m.Row("Star singer", () => Booked ? "Tonight" : Wait > 0 ? $"Back in {Wait} nights" : "Free");
        }

        /// F1: sahnesi yoksa kurar, beklemeyi ve parayı sorun etmez. Olmadıysa nedeni.
        public string BookNow()
        {
            if (!Rooms.Has(RoomKind.Stage) && G.Systems.OfType<StageRoom>().First().Show() is { } why) return why;
            if (!Booked) Data.night = 0;
            if (G.Cash < StarNumbers.Fee) G.Add(Stat.Cash, StarNumbers.Fee, "Dev menu");
            return Book() ? null : WhyNot();
        }
    }
}
