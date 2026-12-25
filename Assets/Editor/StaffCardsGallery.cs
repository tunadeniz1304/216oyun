using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Personel kartları ve ipucu (#679): yıldız, kalp, çerçeve, uyarılar, sırayla açılan adaylar. Resimler Builds/cards_*.png.
    public static class StaffCardsGallery
    {
        [MenuItem("Casino/Personel Kartları Galerisi")]
        public static void Run() => PlayGallery.Run("KARTLAR", Walk);

        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("cards_" + name);
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static VisualElement With(string cls, string text) => Root.Query(className: cls).ToList().Find(e => e.Query<Label>().ToList().Any(l => l.text == text));

        static IEnumerator Walk()
        {
            CheckText = true;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;

            var staff = G.Find<Staff>();
            int n = 0;
            foreach (var r in new[] { Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor }) { var w = staff.ForceHire(r); (w.skill, w.loyalty) = (2 + n, 1 + n); n++; }
            G.Set(Stat.Cash, 10, "test");
            G.Find<StaffTips>().DayStart(); yield return 5;
            Click(MenuButton("Staff")); yield return 20;
            Shot("1_team"); yield return 5;
            Check(Says("Wages are due tonight"), "ipucu görünmüyor");
            Check(Says("May steal") && Says("About to quit"), "uyarı etiketi yok");
            Check(Says("may quit."), "maaş uyarısı yok");

            G.Set(Stat.Cash, 5000, "test");
            var pool = staff.Pool(Role.Dealer);
            for (int i = 0; i < pool.Count; i++) (pool[i].skill, pool[i].loyalty) = (3 + i, 1 + i);
            Click(With("staff-btn", "Hire")); yield return 2;
            Check(Root.Query(className: "entering").ToList().Count > 0, "adaylar sırayla açılmıyor");
            yield return 60;
            Check(Root.Query(className: "entering").ToList().Count == 0, "aday kartı gizli kaldı");
            Shot("2_hire"); yield return 5;
            Click(Root.Query(className: "hire").ToList()[0]); yield return 1;
            Check(Root.Query(className: "entering").ToList().Count == 0, "onay sorusu kartları yeniden oynattı");
        }
    }
}
