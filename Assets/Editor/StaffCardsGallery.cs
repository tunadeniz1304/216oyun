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
        static VisualElement RoleButton(string title) => Root.Query(className: "staff-role-btn").ToList().Find(b => b.Q<Label>(className: "staff-role-name")?.text == title);
        static string RoleMark(string title) => RoleButton(title)?.Q<Label>(className: "staff-role-status")?.text ??
            RoleButton(title)?.Q<Label>(className: "staff-role-count")?.text;
        static VisualElement Heart(VisualElement parent) => parent.Query(className: "staff-stat").ToList().Find(e => e.Q<Label>(className: "staff-label")?.text == "Loyalty");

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
            var cards = Root.Query(className: "staff-row").ToList();
            Check(cards.Count >= 4 && cards[0].layout.y == cards[2].layout.y && cards[3].layout.y > cards[2].layout.y
                && cards[2].layout.xMax <= cards[0].parent.layout.width + 1, "Team grid must fit three cards per row");
            Check(!Says("Wages are due tonight"), "maaş ipucu hâlâ çıkıyor");
            Check(!Says("Loyalty:"), "sadakat cümlesi hâlâ görünüyor");
            Check(Heart(Root)?.tooltip.StartsWith(StaffPanel.LoyaltyHint) == true, "kalp ipucu yok");
            Check(Says("May steal") && Says("About to quit"), "uyarı etiketi yok");
            Check(Says("may quit."), "maaş uyarısı yok");

            G.Set(Stat.Cash, 5000, "test");
            for (int i = 0; i < 3; i++) staff.ForceHire(Role.Guard); // dolu rol tiki görünsün
            var pool = staff.Pool(Role.Dealer);
            for (int i = 0; i < pool.Count; i++) (pool[i].skill, pool[i].loyalty) = (3 + i, 1 + i);
            Click(With("staff-btn", "Hire")); yield return 2;
            Check(Root.Query(className: "entering").ToList().Count > 0, "adaylar sırayla açılmıyor");
            yield return 60;
            Check(Root.Query(className: "entering").ToList().Count == 0, "aday kartı gizli kaldı");
            Check(Root.Query(className: "staff-card").ToList().All(c => c.resolvedStyle.opacity > .99f), "aday kartı saydam kaldı: " + string.Join(" ", Root.Query(className: "staff-card").ToList().Select(c => c.resolvedStyle.opacity)));
            Check(RoleMark("Dealer") == staff.Count(Role.Dealer).ToString(), "rol düğmesi sayıyı göstermiyor");
            Check(RoleButton("Dealer")?.tooltip == $"{staff.Count(Role.Dealer)} hired", "rol sayısının ipucu yok");
            Check(RoleMark("Bouncer") == "✓", "dolu rol tik göstermiyor");
            Check(RoleMark("Technician") == "0", "Missing zero count");
            Check(RoleMark("Bartender") == "Needs a bar" && RoleButton("Bartender").ClassListContains("locked"), "kilitli rol nedenini yazmıyor");
            Check(!Says("Loyalty:"), "Hire sekmesinde sadakat cümlesi hâlâ var");
            Check(Heart(Root.Query(className: "staff-card").ToList()[0])?.tooltip.StartsWith(StaffPanel.LoyaltyHint) == true, "aday kalbi ipucu yok");
            Check(Says(StaffTuning.GainShort(Role.Dealer)) && !Says(StaffTuning.Gain(Role.Dealer)) && Root.Q(className: "staff-job")?.tooltip == StaffTuning.Gain(Role.Dealer), "krupiyenin kazancı kısa değil ya da sayıları ipucunda yok");
            Shot("2_hire"); yield return 5;
            Click(Root.Query(className: "hire").ToList()[0]); yield return 1;
            Check(Root.Query(className: "entering").ToList().Count == 0, "onay sorusu kartları yeniden oynattı");

            // liste üç kez yenilenir, yan yana iki aday aynı yüzle çıkmaz (#1143)
            for (int i = 1; i <= 3; i++)
            {
                for (int k = 0; k < 2; k++) { Click(Root.Query(className: "refresh").ToList()[0]); yield return 2; }
                yield return 60;
                Check(staff.Pool(Role.Dealer).Select(w => PersonCast.Of(w.MakeLook())).Distinct().Count() == StaffTuning.Candidates, "iki adayın yüzü aynı");
                Shot("faces_" + i); yield return 5;
            }

            // atama düğmeleri ve boş gişe, olağan ve büyük yazıyla (#1157)
            foreach (var (type, x) in new[] { (SecurityRoom.Desk, -2f), ("cashier", 1f) }) { var d = Catalog.Get(type).NewData(); d.x = x; d.z = -1; World.I.Add(d); }
            staff.ForceHire(Role.Cashier);
            var size = Settings.Text; G.Find<StaffPanel>().OpenTeam(); yield return 5; // açık pencere kapanır
            foreach (var text in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = text;
                G.Find<StaffPanel>().OpenTeam(); yield return 20;
                Check(With("staff-btn", "Send to camera desk") != null, "fedai düğmesi eylemi yazmıyor");
                Check(With("staff-btn", "Fill the cash desk") != null, "boş gişe doldurma düğmesi yok");
                Shot("seats_" + text); yield return 5;
                G.Find<StaffPanel>().OpenTeam(); yield return 5;
            }
            Settings.Text = size;
        }
    }
}
