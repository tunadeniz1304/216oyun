using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kariyer özetindeki en büyük an: ilk balina ve atlatılan baskın da seçilebilir (#542).
    public class CareerMomentTests
    {
        Game g; Goals goals; CareerBook book;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// Bu mekâna kadar her birinde bir gece geçirmiş oyun; şimdiki mekânda sabah bekler.
        void At(int tier)
        {
            (goals, book) = (new Goals(), new CareerBook());
            g = Make.Map(goals, new Moving(), book);
            g.MoveIn(Make.Room(), 0);
            Quiet();
            for (int t = 2; t <= tier; t++) { g.OpenMap(); g.MoveIn(Make.Room(t), 0); Quiet(); }
        }
        void Quiet() { g.SkipNight(); g.NextDay(); }
        /// Baskın gelir, gece yine de sabaha varır. Gecesini döndürür.
        int Raid()
        {
            int night = g.Night;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Count(Police.Counter);
            while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
            g.NextDay();
            return night;
        }
        CareerSheet Sheet => new(g);
        void Says(string word, int night) { StringAssert.Contains(word, Sheet.moment); Assert.AreEqual(night, Sheet.momentNight); }

        [Test] public void The_first_whale_is_bigger_than_opening_the_casino()
        {
            At(3);
            Says("casino", 3);
            int night = g.Night;
            goals.Reach(Goals.FirstWhale);
            Quiet();
            Says("first whale", night);
        }

        [Test] public void A_raid_you_survive_in_the_casino_can_be_the_moment()
        {
            At(3);
            int night = Raid();
            Says("raid on your casino", night);
            goals.Reach(Goals.FirstWhale);
            Says("whale", g.Night);
            goals.Reach(Goals.NumberOne);
            Says("number one", g.Night);
        }

        [Test] public void A_raid_in_the_club_is_bigger_than_the_club_but_not_than_the_casino()
        {
            At(2);
            int night = Raid();
            Says("police raid", night);
            g.OpenMap();
            g.MoveIn(Make.Room(3), 0);
            int opened = g.Night;
            Quiet();
            Says("opened the casino", opened);
        }

        /// İlk baskın kulüpteydi: kumarhanedeki de sayılır, kendi gecesiyle.
        [Test] public void The_second_raid_counts_when_it_is_in_the_casino()
        {
            At(2);
            Raid();
            g.OpenMap();
            g.MoveIn(Make.Room(3), 0);
            Quiet();
            int night = Raid();
            Says("raid on your casino", night);
        }

        [Test] public void Losing_to_a_raid_in_the_casino_is_not_a_moment()
        {
            At(3);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Count(Police.Counter);
            g.GameOver(Police.Ending);
            Says("opened the casino", 3);
        }

        /// Eski kayıtta baskının mekânı yazmaz, gecesinden anlaşılır.
        [TestCase(5, "raid on your casino")] [TestCase(2, "opened the casino")]
        public void An_older_save_is_read_by_its_nights(int night, string words)
        {
            At(3);
            book.Data.moments.RemoveAll(m => m.key.StartsWith("raid"));
            book.Data.moments.Add(new Moment { key = CareerBook.Raid, night = night });
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new Goals(), new Moving(), new CareerBook());
            g.Load(file);
            StringAssert.Contains(words, Sheet.moment);
        }

        [Test] public void The_moments_are_kept_in_the_save()
        {
            At(3);
            int night = Raid();
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new Goals(), new Moving(), new CareerBook());
            g.Load(file);
            Says("raid on your casino", night);
        }
    }
}
