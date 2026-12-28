using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hazır ekip (#941): Hire sayfasındaki teklif, ekip listede, kovma sorusu, taşınma. Resimler Builds/crew_*.png.
    public static class CrewGallery
    {
        static Game G => Game.I;
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static VisualElement Btn(string text) => Root.Query(className: "staff-btn").ToList().Find(b => b.Q<Label>()?.text.StartsWith(text) == true);

        [MenuItem("Casino/Hazır Ekip Galerisi")]
        public static void Run() => PlayGallery.Run("EKIP", Walk);

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "mekâna geçilemedi"); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            ClubVenue.Furnish(G); G.Core.night = 20; G.Venue.opened = 5; G.Set(Stat.Cash, 20000, "Test"); Size(1280, 720); yield return 120;
            var staff = G.Find<Staff>();
            foreach (var w in staff.All.Where(w => w.Role == Role.Bartender).ToList()) staff.Remove(w);

            staff.Refresh(Role.Dealer); foreach (var w in staff.All.Where(w => w.Role == Role.Dealer).Take(2).ToList()) staff.Assign(w, 0); // en dolu hali: üç aday ve boş masalar
            staff.CallCrew(); yield return 60; Shot("crew_news"); yield return 3;
            var crew = staff.Crew.ToList();
            Click(MenuButton("Staff")); yield return 20; Click(Btn("Hire")); yield return 60;
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = size; yield return 30; Shot($"crew_offer_{size}"); yield return 3;
                foreach (var part in new[] { Btn("Hire all three") })
                    Check(part != null && part.worldBound.yMax <= Root.worldBound.yMax && part.worldBound.xMax <= Root.worldBound.xMax, $"{size}: düğme ekrandan taşıyor {part?.worldBound}");
            }
            Settings.Text = TextSize.Normal; yield return 20;
            Click(Root.Query(className: "staff-role-btn").ToList()[0]); yield return 40; Shot("crew_dealers"); yield return 3; // düğme öteki sayfalarda da durur
            Click(Btn("Hire")); yield return 40;
            Click(Btn("Hire all three")); yield return 20; Shot("crew_sure"); yield return 3; Click(Btn("Sure? Hire")); yield return 30;
            Check(crew.All(staff.Holds), "ekip işe girmedi");
            Click(Btn("Team")); yield return 30;
            var name = Root.Query<Label>().ToList().First(l => l.text == crew[1].name);
            name.GetFirstAncestorOfType<ScrollView>().ScrollTo(name.parent.parent); yield return 10;
            var fire = name.parent.parent.Query(className: "fire").ToList()[0]; Click(fire); yield return 20;
            Check(Says("Fire all three?"), "kovma sorusu yok"); Shot("crew_fire"); yield return 3;
            Click(Btn("Fire all three?")); yield return 60; Shot("crew_gone"); yield return 3;
            Check(!crew.Any(staff.Holds), "ekip yarım kaldı");
        }
    }
}
