using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Şehir olaylarının (OLAYLAR.md 9. grup) bütün sayıları.
    public static class CityTuning
    {
        // 9.1 derbi
        public static readonly int[] Screen = { 50, 120, 250 };       // mekâna göre
        public const float DerbyDemand = .6f;
        // 9.3 Necmi'nin dersi
        public static readonly int[] Lesson = { 120, 250, 500 };      // mekâna göre
        // 9.4 bayram
        public const float HolidayDemand = 2;
        public const int RefusedLoyalty = 1;
    }

    /// Derbi ve bayram geceleri. Kart sınıfları kayda girmediği için gecenin etkisi burada durur.
    public class CityNights : GameSystem<CityNights.Save>
    {
        /// Etkinin geçerli olduğu gece, 0: yok.
        [Serializable] public class Save { public int derby, holiday, screen; }

        public override int Order => 30;

        /// Salonda çalışan bir televizyon var mı?
        public bool HasTv => G.Venue != null && G.Venue.hall.items.Exists(i => i.type == "tv" && G.OutOfUse(i) == null);

        public override void MovedIn() => Data.derby = Data.holiday = Data.screen = 0;

        public override void Mods(ModSheet m)
        {
            // televizyon karttan sonra alınsa da gece normale döner
            if (Data.derby == G.Night && Data.screen != G.Night && !HasTv) m.Times(Mod.Demand, CityTuning.DerbyDemand, "Derby night");
            if (Data.holiday == G.Night) m.Times(Mod.Demand, CityTuning.HolidayDemand, "Holiday");
        }
    }

    /// 9.1 Derbi akşamı ve salonda ekran yok: dev ekran kiralanır ya da sakin gece kabul edilir.
    public class DerbyEvent : CardEvent
    {
        public override string Id => "9.1";
        public override int Cooldown => 7;
        public override bool Morning => true;

        CityNights City => G.Find<CityNights>();

        /// Çalışan televizyon varsa maç onda izlenir, gece normaldir.
        public override bool CanHappen() => City != null && !City.HasTv;
        public override bool Prepare() => CanHappen();

        public override void Shown() => City.Data.derby = G.Night;

        public override int Cost(string key) =>
            key == "screen" ? StaffEventTuning.ByTier(CityTuning.Screen, G.Venue.tier) : 0;

        public override Outcome Choose(string key)
        {
            if (key == "screen") City.Data.screen = G.Night;
            return Outcome.Done;
        }
    }

    /// 9.3 Kara Necmi ücreti karşılığında bir çalışana ders verir: yeteneği bir artar, maaşı da.
    public class LessonEvent : CardEvent
    {
        public override string Id => "9.3";
        public override int Cooldown => 7;
        public override bool Morning => true; // ders o gece işe yarar

        Staff Staff => G.Find<Staff>();
        int Price => StaffEventTuning.ByTier(CityTuning.Lesson, G.Venue.tier);

        /// Yeteneği en üstte olmayanlar.
        List<Worker> Learners()
        {
            var list = new List<Worker>();
            if (Staff != null)
                foreach (var w in Staff.All)
                    if (w.skill < StaffTuning.MaxLevel) list.Add(w);
            return list;
        }

        public override bool CanHappen() => Learners().Count > 0;
        public override bool Prepare() => CanHappen();
        public override string Fill(string text) => text.Replace("{cost}", Lang.Money(Price));
        public override int Cost(string key) => key == "pay" ? Price : 0;

        public override List<(string key, string label)> Ask(string key) => key != "pay" ? null :
            Learners().ConvertAll(w => (w.id.ToString(), $"{w.name}, {StaffTuning.Title(w.Role)}, skill {w.skill}"));

        /// key: "refuse" ya da seçilen kişinin numarası.
        public override Outcome Choose(string key)
        {
            var who = Learners().Find(w => w.id.ToString() == key);
            if (who != null) Staff.AddSkill(who, 1);
            return Outcome.Done;
        }
    }

    /// 9.4 Bayram gecesi: müşteri iki kat, personel fazladan bir maaş ister.
    public class HolidayEvent : CardEvent
    {
        public override string Id => "9.4";
        public override bool Morning => true;

        CityNights City => G.Find<CityNights>();
        Staff Staff => G.Find<Staff>();

        public override bool Prepare() => City != null;

        public override void Shown() => City.Data.holiday = G.Night;

        public override int Cost(string key) => key == "pay" ? Staff?.Wages ?? 0 : 0;

        public override Outcome Choose(string key)
        {
            if (key == "refuse" && Staff != null)
                foreach (var w in Staff.All) Staff.AddLoyalty(w, -CityTuning.RefusedLoyalty);
            return Outcome.Done;
        }
    }
}
