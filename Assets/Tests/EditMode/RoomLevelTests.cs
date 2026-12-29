using System;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Oda basamakları, komşuluk ve yıldız (#684). Ekransız.
    public class RoomLevelTests
    {
        Game g;
        Rooms Shop => g.Find<Rooms>();
        LayoutData Hall => g.Venue.hall;
        static readonly RoomKind[] Stepped = { RoomKind.Bar, RoomKind.Toilet, RoomKind.SlotHall, RoomKind.Vip, RoomKind.Vault, RoomKind.Stage, RoomKind.SecretEntrance };

        [TearDown] public void Down() => Game.Close();

        void Open(int tier = 3)
        {
            g = Game.Open(new Rooms());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 900000, "test");
        }
        void Room(RoomKind k) { if (k == RoomKind.SlotHall) { Assert.IsTrue(Shop.OpenOldSlotHall()); return; } Assert.IsNull(Shop.WhyNot(Rooms.Def(k)), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k))); }
        /// Odaları verilen sırayla yan yana dizer.
        void Line(params RoomKind[] order)
        {
            float at = HallPlan.Hall(Hall).xMin;
            foreach (var k in order) { var z = Hall.rooms.Find(r => r.room == k.ToString()); z.x = z.door = at + z.w / 2; at += z.w + HallPlan.Wall; }
        }

        [Test] public void Only_rooms_for_sale_show_the_pitch_and_neighbour_hint()
        {
            Open();
            const RoomKind kind = RoomKind.Toilet;
            var room = Rooms.Def(kind);
            VisualElement Card()
            {
                var list = new VisualElement();
                typeof(Rooms).GetMethod("Card", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(Shop, new object[] { list, room, new VisualElement() });
                return list.Q(className: "rooms-card");
            }

            var sale = Card();
            Assert.IsNotEmpty(VenueStats.Gain(kind));
            Assert.AreEqual(room.about + VenueStats.Gain(kind), sale.Q<Label>(className: "rooms-about").text);
            Assert.AreEqual(Rooms.Neighbour(kind).text, sale.Q<Label>(className: "rooms-near").text);
            Assert.IsNull(sale.Q(className: "rooms-step"));

            Room(kind);
            for (int level = 1; level <= 3; level++)
            {
                var card = Card();
                Assert.IsNull(card.Q(className: "rooms-near"));
                var text = card.Q(className: "rooms-text");
                Assert.IsFalse(text.Children().Any(c => c.ClassListContains("rooms-about")));
                var step = card.Q(className: "rooms-step");
                var name = step.Q<Label>(className: "rooms-step-name").text;
                if (level == 3)
                {
                    Assert.AreEqual($"Level 3 of 3: {Rooms.StepTo(kind, 3).name}", name);
                    Assert.AreEqual(1, step.Query<Label>().ToList().Count);
                    break;
                }
                var next = Rooms.StepTo(kind, level + 1);
                Assert.AreEqual($"Level {level} of 3. Next: {next.name}", name);
                Assert.AreEqual(next.about, step.Q<Label>(className: "rooms-about").text);
                Assert.IsFalse(Shop.PressStep(kind));
                Assert.IsTrue(Shop.PressStep(kind));
            }
        }

        [TestCaseSource(nameof(Stepped))]
        public void Every_room_has_three_steps_that_cost_and_give(RoomKind kind)
        {
            Open(); Room(kind);
            Assert.AreEqual(1, Rooms.LevelOf(kind));
            for (int to = 2; to <= Rooms.TopLevel; to++)
            {
                int cash = g.Cash, rent = Rooms.Rent, price = Rooms.StepPriceOf(kind), more = Rooms.StepRentOf(kind);
                Assert.Greater(price, 0); Assert.Greater(more, 0); Assert.IsNotEmpty(Rooms.NextStep(kind).gives);
                Assert.IsFalse(Shop.PressStep(kind)); Assert.IsTrue(Shop.AskedStep(kind)); Assert.AreEqual(cash, g.Cash);
                Assert.IsTrue(Shop.PressStep(kind)); Assert.AreEqual((to, cash - price, rent + more), (Rooms.LevelOf(kind), g.Cash, Rooms.Rent));
            }
            Assert.IsNull(Rooms.NextStep(kind)); Assert.AreEqual("Already the best", Shop.WhyNotStep(kind)); Assert.IsFalse(Shop.BuyStep(kind));
        }

        /// Karttaki sayılar tablodaki etkilerle aynı kalsın.
        [TestCaseSource(nameof(Stepped))]
        public void The_card_says_the_real_numbers(RoomKind kind)
        {
            for (int to = 2; to <= Rooms.TopLevel; to++)
            {
                var step = Rooms.StepTo(kind, to);
                var said = Regex.Matches(step.about, @"\d+").Select(m => int.Parse(m.Value)).ToList();
                if (step.about.Contains("half")) said.Add(50);
                var real = step.gives.Where(x => x.mod != VipRoom.Guests).Select( // VIP sayısı o akşamın hesabından gelir (Rooms.AboutOf, #1164)
                    x => x.times != 1 ? Mathf.RoundToInt(Mathf.Abs(x.times - 1) * 100) : Mathf.RoundToInt(x.add));
                CollectionAssert.AreEquivalent(real, said, step.name);
            }
        }

        [Test] public void Steps_add_up_and_a_moved_question_is_forgotten()
        {
            Open(); Room(RoomKind.Bar); Room(RoomKind.Toilet);
            float before = g.Value(Mod.DrinkIncome);
            Shop.BuyStep(RoomKind.Bar); Shop.BuyStep(RoomKind.Bar);
            Assert.AreEqual(before * 1.2f * 1.2f, g.Value(Mod.DrinkIncome), .001f); Assert.AreEqual(2, Rooms.StepComfort);
            Shop.PressStep(RoomKind.Toilet); Shop.Press(Parcel.Deeper); Assert.IsFalse(Shop.AskedStep(RoomKind.Toilet));
        }

        [Test] public void Neighbours_matter_only_side_by_side()
        {
            Open(); foreach (var k in new[] { RoomKind.Bar, RoomKind.Stage, RoomKind.Toilet, RoomKind.Vip }) Room(k);
            Line(RoomKind.Bar, RoomKind.Toilet, RoomKind.Stage, RoomKind.Vip);
            float apart = g.Value(Mod.DrinkIncome);
            Assert.IsNull(Rooms.Neighbour(RoomKind.Bar).good); Assert.IsNull(Rooms.Neighbour(RoomKind.Vip).good); Assert.IsEmpty(g.Explain(VipRoom.Guests));
            Line(RoomKind.Bar, RoomKind.Stage, RoomKind.Toilet, RoomKind.Vip);
            Assert.AreEqual(apart * 1.1f, g.Value(Mod.DrinkIncome), .001f); Assert.AreEqual(-1, g.Explain(VipRoom.Guests).Sum(l => l.add));
            Assert.AreEqual(true, Rooms.Neighbour(RoomKind.Stage).good); Assert.AreEqual(false, Rooms.Neighbour(RoomKind.Toilet).good);
        }

        [Test] public void Rooms_side_by_side_as_sold_cost_no_guest()
        {
            Open(); foreach (var lot in RoomDefs.Lots(3)) if (!RoomDefs.Extra(lot.room)) Room(lot.room); // ofis tablo ölçüsünde sığmaz (#845)
            Assert.IsFalse(Rooms.Beside(Hall, RoomKind.Toilet, RoomKind.Vip));
        }

        [Test] public void Stars_follow_items_care_and_level()
        {
            Open(); Assert.AreEqual(0, Rooms.Stars(RoomKind.Bar));
            Room(RoomKind.Bar); var z = Hall.rooms.Last(); Hall.items.RemoveAll(i => HallPlan.Of(z).Contains(HallPlan.Spot(Hall, i)));
            int bare = Rooms.Stars(RoomKind.Bar); Assert.That(bare, Is.InRange(1, 2));
            var made = Enumerable.Range(0, 6).Select(i => { var d = Catalog.Get("sofa").NewData(); (d.id, d.x, d.z) = (Hall.nextId++, z.x, z.z); Hall.items.Add(d); return d; }).ToList();
            int full = Rooms.Stars(RoomKind.Bar); Assert.Greater(full, bare);
            Shop.BuyStep(RoomKind.Bar); Shop.BuyStep(RoomKind.Bar); int top = Rooms.Stars(RoomKind.Bar); Assert.AreEqual(Rooms.MaxStars, top);
            made.ForEach(d => d.wear = 95); Assert.Less(Rooms.Stars(RoomKind.Bar), top);
        }

        [Test] public void The_level_survives_the_save()
        {
            Open(); Room(RoomKind.Bar); Shop.BuyStep(RoomKind.Bar); int rent = Rooms.Rent;
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); g = Game.Open(new Rooms()); g.Load(file);
            Assert.AreEqual((2, rent), (Rooms.LevelOf(RoomKind.Bar), Rooms.Rent));
        }

        [TestCaseSource(nameof(Stepped))]
        public void Each_step_can_be_seen(RoomKind kind)
        {
            int Size(int level) { var k = new MeshKit(); Shapes.RoomLevel(k, new RoomZone { room = kind.ToString(), x = 0, z = -9, w = RoomDefs.Lots(3).First(l => l.room == kind).width, d = 4, door = 0 }, kind, level); if (k.Empty) return 0; var m = k.ToMesh("x", out _); int n = m.vertexCount; UnityEngine.Object.DestroyImmediate(m); return n; }
            Assert.AreEqual(0, Size(1)); Assert.Greater(Size(2), 0); Assert.Greater(Size(3), Size(2));
        }
    }
}
