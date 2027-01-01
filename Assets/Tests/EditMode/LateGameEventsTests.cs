using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// 3. mekân yüksek itibar risk zinciri, liderlik sonrası rakip tepkisi ve gece ikili ikilemleri (#1287).
    public class LateGameEventsTests
    {
        Game g;
        Events events;
        Rivals rivals;
        SyndicateChain chain;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Setup(int tier = 3, float reputation = 80, int cash = 50000)
        {
            Sim.Hold = false;
            events = new Events();
            rivals = new Rivals();
            chain = new SyndicateChain();
            g = Make.Map(events, new NightShift(), new Staff(), rivals, chain);
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Reputation, reputation, "test");
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Trust, 50, "test");
            g.Set(Stat.Heat, 20, "test");
        }

        // ---------- 3. mekân yüksek itibar risk zinciri (11.1 -> 11.2 -> 11.3) ----------
        [Test] public void Syndicate_chain_requires_tier_3_and_high_reputation()
        {
            Setup(tier: 2, reputation: 90);
            var junket = (CardEvent)events.Find("11.1");
            Assert.IsFalse(junket.CanHappen());

            Setup(tier: 3, reputation: SyndicateTuning.MinReputation - 5);
            junket = (CardEvent)events.Find("11.1");
            Assert.IsFalse(junket.CanHappen());

            g.Set(Stat.Reputation, SyndicateTuning.MinReputation, "test");
            Assert.IsTrue(junket.CanHappen());
        }

        [Test] public void Vip_only_option_requires_vip_room()
        {
            Setup(tier: 3, reputation: 80);
            Assert.IsNull(events.Try("11.1"));
            var vipChoice = events.Card.choices.Single(c => c.key == "vip");
            Assert.IsNotNull(vipChoice.why);
            events.Pick("decline");
            events.Continue();

            g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vip), x = -2, z = -2, w = 4, d = 4 });
            Assert.IsNull(events.Try("11.1"));
            vipChoice = events.Card.choices.Single(c => c.key == "vip");
            Assert.IsNull(vipChoice.why);
        }

        [Test] public void Syndicate_chain_advances_through_all_three_cards_and_persists_in_save()
        {
            Setup(tier: 3, reputation: 85, cash: 50000);
            var c2 = (CardEvent)events.Find("11.2");
            var c3 = (CardEvent)events.Find("11.3");
            Assert.IsFalse(c2.CanHappen());
            Assert.IsFalse(c3.CanHappen());

            Assert.IsNull(events.Try("11.1"));
            events.Pick("accept");
            events.Continue();
            Assert.AreEqual(1, chain.Data.stage);
            Assert.AreEqual(SyndicateTuning.JunketDemand, g.Value(Mod.Demand), 1e-4f);
            Assert.AreEqual(SyndicateTuning.JunketVips, g.Value(VipRoom.Guests), 1e-4f);

            // Aynı gece 11.2 açılmaz; sonraki güne geçince açılır
            Assert.IsFalse(c2.CanHappen());
            g.SkipNight();
            g.NextDay();
            Assert.IsTrue(c2.CanHappen());

            // Kayıt/yükleme sonrası aşama korunur
            string json = JsonUtility.ToJson(g.ToSave());
            var loaded = JsonUtility.FromJson<SaveFile>(json);
            Game.Close();
            Setup(tier: 3);
            g.Load(loaded);
            c2 = (CardEvent)events.Find("11.2");
            c3 = (CardEvent)events.Find("11.3");
            Assert.AreEqual(1, chain.Data.stage);
            Assert.IsTrue(c2.CanHappen());

            // 11.2'de kazanılan bir seed bulup 3. halkaya geçelim
            bool reachedStage2 = false;
            for (int seed = 0; seed < 40; seed++)
            {
                Setup(tier: 3, reputation: 85, cash: 50000);
                g.Core.seed = seed;
                chain.Data.stage = 1;
                chain.Data.stageNight = g.Night - 1;
                Assert.IsNull(events.Try("11.2"));
                events.Pick("double");
                if (events.Card.outcome == Outcome.Done)
                {
                    reachedStage2 = true;
                    Assert.AreEqual(2, chain.Data.stage);
                    events.Continue();
                    g.SkipNight();
                    g.NextDay();
                    Assert.IsTrue(((CardEvent)events.Find("11.3")).CanHappen());
                    Assert.IsNull(events.Try("11.3"));
                    events.Pick("close");
                    Assert.AreEqual(0, chain.Data.stage);
                    break;
                }
            }
            Assert.IsTrue(reachedStage2);
        }

        // ---------- Liderlik sonrası rakip tepkisi (8.9) ----------
        [Test] public void Rivals_join_forces_only_when_player_leads_and_effects_work()
        {
            Setup(tier: 3, reputation: 80, cash: 50000);
            var coalition = (CardEvent)events.Find("8.9");
            Assert.Greater(rivals.Standing, 1);
            Assert.IsFalse(coalition.CanHappen());

            // 1. sıraya çık
            int top = rivals.Active.Max(r => r.Week);
            rivals.Data.ourDays.Add(top + 500);
            Assert.AreEqual(1, rivals.Standing);
            Assert.IsTrue(coalition.CanHappen());

            // weather: 3 gece talep düşer
            Assert.IsNull(events.Try("8.9"));
            events.Pick("weather");
            events.Continue();
            Assert.AreEqual(RivalNumbers.CoalitionDemand, g.Value(Mod.Demand), 1e-4f);
            Assert.IsFalse(coalition.CanHappen(), "aktif kampanya sürerken tekrar gelmez");

            // counter: rakiplerin cazibesi düşer ve kendi kampanyamız baskın çıkar
            Setup(tier: 3, reputation: 80, cash: 50000);
            float beforeAppeal = rivals.Of(District.Coast).appeal;
            Assert.IsNull(events.Try("8.9"));
            events.Pick("counter");
            events.Continue();
            Assert.Less(rivals.Of(District.Coast).appeal, beforeAppeal);
            Assert.AreEqual(RivalNumbers.CoalitionCounterDemand, g.Value(Mod.Demand), 1e-4f);

            // undercut: masa kasa payı düşer, güven artar
            Setup(tier: 3, reputation: 80, cash: 50000);
            float beforeTrust = g.Get(Stat.Trust);
            Assert.IsNull(events.Try("8.9"));
            events.Pick("undercut");
            events.Continue();
            Assert.AreEqual(RivalNumbers.CoalitionUndercutEdge, g.Value(Rivals.EdgeTimes), 1e-4f);
            Assert.AreEqual(beforeTrust + RivalNumbers.CoalitionUndercutTrust, g.Get(Stat.Trust), 1e-4f);
        }

        // ---------- Gece ikili ikilemleri (12.1, 12.2) ----------
        [Test] public void Each_dual_crisis_choice_sacrifices_the_other_side()
        {
            Setup(tier: 3, reputation: 60, cash: 30000);
            var two = (CardEvent)events.Find("12.1");
            var raid = (CardEvent)events.Find("12.2");
            Assert.GreaterOrEqual(two.Weight, 1, "öteki kartlardan seyrek değil (#1365)");
            Assert.GreaterOrEqual(raid.Weight, 1);
            Assert.IsFalse(two.CanHappen(), "gündüz gelmez");

            Assert.IsTrue(g.OpenNight());
            g.Find<NightShift>().Sim.Bring(GuestType.Local, 1);

            // 12.1 vip: itibar artar ama nakit kaybı olur
            float rep0 = g.Get(Stat.Reputation);
            int cash0 = g.Cash;
            Assert.IsNull(events.Try("12.1"));
            events.Pick("vip");
            events.Continue();
            Assert.Greater(g.Get(Stat.Reputation), rep0);
            Assert.AreEqual(cash0 - two.Cost("vip"), g.Cash, "bedel bir kez kesilir (#1365)");

            // 12.2 police: ısı düşer ama hırsız nakit çalar
            float heat0 = g.Get(Stat.Heat);
            int cash1 = g.Cash;
            Assert.IsNull(events.Try("12.2"));
            events.Pick("police");
            events.Continue();
            Assert.Less(g.Get(Stat.Heat), heat0);
            Assert.AreEqual(cash1 - raid.Cost("police"), g.Cash, "bedel bir kez kesilir (#1365)");
        }
    }
}
