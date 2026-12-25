using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gelir yazıları ve balonlar üst çubuğun altında kalır; Loans, Rooms ve Goals yazıları zemininde okunur (#590).
    /// Ekranın kendisini Casino > Üst Çubuk Galerisi ölçer.
    public class TopBarTests
    {
        // ---------- kontrast ----------
        const string Panel = "Hud.uss|.panel", Card = "Tycoon/Rooms.uss|.rooms-card", Buy = "Tycoon/Rooms.uss|.btn.rooms-buy", Rent = "Tycoon/Rooms.uss|.rooms-buy-rent";

        [TestCase("Tycoon/Debt.uss|.btn.loan-offer.sure", "Tycoon/Debt.uss|.btn.loan-offer.sure")]
        [TestCase("Tycoon/Debt.uss|.loan-free", Panel)]
        [TestCase("Tycoon/Debt.uss|.loan-line", Panel)]
        [TestCase("Tycoon/Debt.uss|.loan-why", Panel)]
        [TestCase("Tycoon/Debt.uss|.loan-night", "Hud.uss|.btn")]
        [TestCase("Tycoon/Debt.uss|.btn.loan-offer.off", "Tycoon/Debt.uss|.btn.loan-offer.off")]
        [TestCase("Tycoon/Debt.uss|.btn.loan-offer.off .loan-night", "Tycoon/Debt.uss|.btn.loan-offer.off")]
        [TestCase("Tycoon/Rooms.uss|.rooms-mine", "Tycoon/Rooms.uss|.rooms-mine")]
        [TestCase("Tycoon/Rooms.uss|.rooms-rent", Card)]
        [TestCase("Tycoon/Rooms.uss|.rooms-why", Card)]
        [TestCase(Buy, Buy)]
        [TestCase(Buy, Buy + ":hover")]
        [TestCase(Buy, Buy + ".ask")]
        [TestCase(Buy, Buy + ".off")]
        [TestCase(Rent, Buy)]
        [TestCase(Rent, Buy + ":hover")]
        [TestCase(Rent, Buy + ".ask")]
        [TestCase(Rent, Buy + ".off")]
        [TestCase("Tycoon/Goals.uss|.goals-term.done .goals-key", Panel)]
        [TestCase("Tycoon/Goals.uss|.goals-term.done .goals-now", Panel)]
        [TestCase("Tycoon/Goals.uss|.goals-ready", Panel)]
        [TestCase("Tycoon/Goals.uss|.goal-gift", "Tycoon/Goals.uss|.goal-card")]
        public void Text_can_be_read(string text, string back) => new ContrastTests().Text_stands_out_from_its_background(text, back);

        // ---------- üst sınır ----------
        [Test] public void Marks_stay_under_the_bar()
        {
            Assert.AreEqual(150, StoryUI.Under(100, 40, 50), "çubuğun arkasına giren altına iner");
            Assert.AreEqual(400, StoryUI.Under(100, 400, 50), "salondaki yerinde kalır");
            Assert.AreEqual(50, StoryUI.Under(0, 10, 50), "çubuk yokken ekranın kenarından kesilmez");
            Assert.AreEqual(-30, StoryUI.Under(100, -30, 50), "ekranda olmayan masanın yazısı kenara dizilmez");
        }

        // ---------- yazılar ----------
        static readonly List<Rect> None = new();
        static Rect Text(float x, float y) => new(x, y, 70, 26);

        [Test] public void A_text_with_room_does_not_move() => Assert.AreEqual(Text(100, 100), StoryUI.Clear(Text(100, 100), new List<Rect> { Text(300, 100) }, new List<Rect> { new(300, 100, 42, 50) }));

        [Test] public void Texts_at_the_same_place_make_a_column()
        {
            var placed = new List<Rect>();
            for (int i = 0; i < 5; i++) placed.Add(StoryUI.Clear(Text(100 + i * 9, 100), placed, None));
            for (int a = 0; a < placed.Count; a++) for (int b = 0; b < a; b++) Assert.IsFalse(placed[a].Overlaps(placed[b]), $"{a} ile {b} üst üste");
            Assert.AreEqual(100, placed[0].y, "ilki yerinde kalır");
        }

        [Test] public void A_text_goes_under_a_bubble()
        {
            var bubble = new Rect(110, 90, 42, 50); var at = StoryUI.Clear(Text(100, 100), None, new List<Rect> { bubble });
            Assert.IsFalse(at.Overlaps(bubble)); Assert.AreEqual(140, at.y);
        }

        [Test] public void A_text_does_not_travel_far_to_avoid_a_crowd()
        {
            var crowd = new List<Rect>(); for (int i = 0; i < 8; i++) crowd.Add(new Rect(110, 90 + i * 45, 42, 50));
            Assert.AreEqual(100, StoryUI.Clear(Text(100, 100), None, crowd).y, "masasından kopmaz");
            Assert.AreEqual(126, StoryUI.Clear(Text(100, 100), new List<Rect> { Text(100, 100) }, crowd).y, "öbür yazının üstüne yine binmez");
        }
    }
}
