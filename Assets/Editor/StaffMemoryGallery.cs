using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Sadakat ve eski tanıdıklar (#741). Resimler Builds/loyal_*.png.
    public static class StaffMemoryGallery
    {
        [MenuItem("Casino/Sadakat Galerisi")]
        public static void Run() => PlayGallery.Run("SADAKAT", Walk);

        static Game G => Game.I;

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Set(Stat.Cash, 200000, "test");
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 6;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            var staff = G.Find<Staff>();
            var worker = staff.ForceHire(Role.Guard);
            foreach (int level in new[] { 1, 5 })
            {
                staff.AddLoyalty(worker, level - worker.loyalty);
                Click(MenuButton("Staff")); yield return 12;
                Check(Root.Query<Label>().ToList().Any(l => l.text == (level == 1 ? "Low loyalty: −10%" : "Loyal: +5%")), "Sadakat satırı yok");
                PlayGallery.Shot("loyal_staff_" + level);
                TycoonHud.I.CloseWindow(); yield return 5;
            }

            var events = G.Find<Events>();
            var size = Settings.Text;
            G.Find<CoffeeHouse>().Data.photo = "hang";
            staff.Fire(worker);
            staff.AddSkill(staff.ForceHire(Role.Dealer), StaffTuning.MaxLevel);
            G.Find<Guests>().Ban("Cihan");
            Check(G.Find<Debt>().Borrow(Lender.Shark, 500), "Borç alınamadı");

            foreach (var (id, file) in new[] { ("6.1", "hasan"), ("10.2", "hired"), ("10.2", "fired"), ("10.3", "debt"), ("8.3", "poach"), ("1.3", "fight") })
            {
                if (file == "fired") staff.Fire(staff.All.FirstOrDefault(w => w.who == Worker.Hasan));
                if (file == "debt") Settings.Text = TextSize.Large;
                if (!events.Open(id)) { Check(false, id + " açılamadı"); Settings.Text = size; continue; }
                yield return 12;
                Check(events.Card?.what.Id == id && Root.Q(className: "ev-card") != null, id + " görünmüyor");
                PlayGallery.Shot("loyal_" + file);
                if (id == "6.1") events.Pick("job");
                else events.Card.result = "x";
                events.Continue();
                Settings.Text = size;
                yield return 6;
            }
        }
    }
}
