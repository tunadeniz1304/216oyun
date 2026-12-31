using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// #1264: Balina'nın Uğurlu Sayısı, jeneratör modeli ve şehir elektrik kesintisi testleri.
    public class Mini2Tests
    {
        [SetUp] public void Up() { Game.Close(); ItemPacks.Reset(); ItemNames.Register(); }
        [TearDown] public void Down() => Game.Close();

        [Test]
        public void Generator_item_and_blender_model_are_valid()
        {
            var def = Catalog.Get(GeneratorPack.KeyName);
            Assert.IsNotNull(def);
            Assert.AreEqual("Backup generator", def.name);
            Assert.AreEqual(1200, ItemStats.Price(def.NewData(), 1));

            var model = ModelFile.Get(GeneratorPack.KeyName);
            Assert.IsNotNull(model);
            Assert.Greater(model.corners.Length / 3, 1000, "Blender jeneratör modeli ayrıntılı olmalı");
        }

        [Test]
        public void Whales_lucky_number_ignores_small_bets_and_non_roulette()
        {
            var local = new Guest { kind = GuestType.Local, bet = 30 };
            var smallWhale = new Guest { kind = GuestType.Whale, bet = 50 };
            var bigWhale = new Guest { kind = GuestType.Whale, bet = WhaleLuckyTuning.MinWhaleBet };

            Assert.IsFalse(WhaleLuckyNumber.IsBigRouletteBet(local));
            Assert.IsFalse(WhaleLuckyNumber.IsBigRouletteBet(smallWhale));
            Assert.IsTrue(WhaleLuckyNumber.IsBigRouletteBet(bigWhale));
        }

        [Test]
        public void Whales_lucky_number_card_is_optional_and_reflects_in_cash()
        {
            var lucky = new WhaleLuckyNumber();
            var events = new Events(new WhaleLuckyEvent());
            var g = Make.Day(lucky, events);
            g.Set(Stat.Cash, 10000, "test");

            lucky.PrepareBet(500);
            Assert.IsTrue(events.Open(WhaleLuckyNumber.EventId));
            Assert.IsNotNull(events.Card);

            // Reddetme tamamen isteğe bağlıdır ve kasayı değiştirmez.
            events.Pick("decline");
            events.Continue();
            Assert.AreEqual(10000, g.Cash);

            // Kabul edip kasa kazandığında gerçek hasılata yansır.
            lucky.PrepareBet(500);
            int win = lucky.WinAmount;
            Assert.IsTrue(events.Open(WhaleLuckyNumber.EventId));
            events.Pick("accept");
            events.Continue();
            Assert.IsTrue(lucky.Resolved);
            Assert.AreEqual(10000 + (lucky.LastWonHouse ? win : -lucky.LossAmount), g.Cash);
            Assert.IsTrue(g.Core.today.lines.Any(l => l.why == WhaleLuckyNumber.Why));
        }

        [Test]
        public void Blackout_requires_working_generator_and_has_fuel_tension()
        {
            var blackout = new CityBlackout();
            var g = Make.Day(blackout, new NightShift());
            g.Set(Stat.Cash, 5000, "test");

            Assert.IsFalse(blackout.HasWorkingGenerator);
            blackout.BeginBlackout();
            Assert.IsFalse(blackout.Active);

            // Çalışan jeneratör konur.
            var gen = Catalog.Get(GeneratorPack.KeyName).NewData();
            g.Venue.hall.items.Add(gen);
            Assert.IsTrue(blackout.HasWorkingGenerator);

            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            float baseDemand = g.Value(Mod.Demand);
            blackout.BeginBlackout();
            Assert.IsTrue(blackout.Active);
            Assert.IsFalse(blackout.OutOfFuel);
            Assert.Greater(g.Value(Mod.Demand), baseDemand * 1.5f);

            // Yakıt eklenince süre uzar ve gece sonunda itibar kazandırır.
            float beforeRefuel = blackout.Fuel;
            Assert.IsTrue(blackout.Refuel());
            Assert.Greater(blackout.Fuel, beforeRefuel);
            Assert.AreEqual(5000 - blackout.RefuelCost, g.Cash);

            // Yakıt tükenirse salon da kararır ve gece sonunda itibar/güven cezası kesilir.
            blackout.Tick(BlackoutTuning.TankSeconds * 2f);
            Assert.IsTrue(blackout.OutOfFuel);
        }

        [Test]
        public void Whales_lucky_number_has_positive_house_ev_and_clear_odds_note()
        {
            float ev = WhaleLuckyTuning.HouseWinChance * 1f - (1f - WhaleLuckyTuning.HouseWinChance) * WhaleLuckyTuning.PayoutRatio;
            Assert.Greater(ev, 0f, "Kasa beklenen değeri pozitif olmalı");

            var lucky = new WhaleLuckyNumber();
            var evCard = new WhaleLuckyEvent();
            var g = Make.Day(lucky, new Events(evCard));
            lucky.PrepareBet(500);

            string note = evCard.Note("accept");
            Assert.IsNotNull(note);
            StringAssert.Contains("70%", note);
            StringAssert.Contains("30%", note);
        }

        [Test]
        public void Blackout_refuel_requires_confirmation_and_blocks_full_tank_and_double_click()
        {
            var blackout = new CityBlackout();
            var g = Make.Day(blackout, new NightShift());
            g.Set(Stat.Cash, 5000, "test");
            g.Venue.hall.items.Add(Catalog.Get(GeneratorPack.KeyName).NewData());
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            blackout.BeginBlackout();

            int cost = blackout.RefuelCost;
            // İlk tık onay ister, para kesmez.
            Assert.IsFalse(blackout.PressRefuel(1f));
            Assert.IsTrue(blackout.IsSure(1.5f));
            Assert.AreEqual(5000, g.Cash);

            // İkinci tık yakıtı doldurur ve onayı sıfırlar.
            Assert.IsTrue(blackout.PressRefuel(2f));
            Assert.AreEqual(5000 - cost, g.Cash);
            Assert.AreEqual(1, blackout.RefillsTonight);
            Assert.IsFalse(blackout.IsSure(2.05f));

            // Hemen ardından gelen çift tık ikinci kez para kesmez.
            Assert.IsFalse(blackout.PressRefuel(2.05f));
            Assert.AreEqual(5000 - cost, g.Cash);

            // Depo tam dolduğunda Refuel reddedilir ve para kesmez.
            Assert.IsTrue(blackout.PressRefuel(2.2f)); // şimdi 0.35 + 0.45 + 0.45 -> 1.0 (dolu)
            Assert.IsTrue(blackout.IsTankFull);
            int cashAtFull = g.Cash;
            Assert.IsFalse(blackout.Refuel());
            Assert.IsFalse(blackout.PressRefuel(3f));
            Assert.AreEqual(cashAtFull, g.Cash);
        }

        [Test]
        public void Blackout_out_of_fuel_applies_rep_and_trust_penalties()
        {
            var blackout = new CityBlackout();
            var g = Make.Day(blackout, new NightShift());
            g.Set(Stat.Reputation, 30, "test");
            g.Set(Stat.Trust, 50, "test");
            g.Venue.hall.items.Add(Catalog.Get(GeneratorPack.KeyName).NewData());
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            blackout.BeginBlackout();

            blackout.Tick(BlackoutTuning.TankSeconds * 2f);
            Assert.IsTrue(blackout.OutOfFuel);

            var report = new NightReport();
            blackout.NightEnd(report);
            Assert.AreEqual(30 - BlackoutTuning.OutOfFuelRepPenalty, g.Get(Stat.Reputation));
            Assert.AreEqual(50 - BlackoutTuning.OutOfFuelTrustPenalty, g.Get(Stat.Trust));
            Assert.IsTrue(report.notes.Any(n => n.Contains("generator")));
        }
    }
}
