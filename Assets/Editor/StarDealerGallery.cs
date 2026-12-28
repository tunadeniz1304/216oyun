using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Rakibin krupiyesi (#939): rakibin salonunda, 8.8 kartında ve bizim masamızda. Resimler Builds/star_*.png.
    public static class StarDealerGallery
    {
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static Rivals Rivals => G.Find<Rivals>();
        static VisualElement Card => Root.Q(className: "ev-card");
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static void Drop() { Events.Data.waiting.Clear(); RivalGallery.Clear(); RivalGallery.Close(); }

        [MenuItem("Casino/Rakip Krupiye Galerisi")]
        public static void Run() => PlayGallery.Run("KRUPIYE", Walk);

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            GameRunner.I.StartNew(); yield return 5;
            foreach (int tier in new[] { 2, 3 })
            {
                Drop();
                Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi"); yield return 3;
                IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                G.Core.night = tier * 10; G.Venue.opened = 5; G.Set(Stat.Cash, 20000, "Test"); Size(1280, 720); yield return 200;
                var home = VenueDefs.Of(tier).district; var star = Rivals.StarOf(home); string name = star.dealer;

                Drop(); Click(MenuButton("Ranking")); yield return 40;
                Click(Root.Query(className: "rank-hall").ToList().Find(b => b.Q<Label>().text == Tycoon.Rivals.Name(home))); yield return 60;
                Check(Says("Their dealer: " + name), "salonda krupiyenin adı yok"); Shot($"star_{tier}_hall"); yield return 3; Drop(); yield return 5;

                Check(Events.Try("8.8") == null, "8.8 açılmadı"); yield return 90;
                Check(Says(name), "kartta krupiyenin adı yok");
                foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = size; yield return 30;
                    Shot($"star_{tier}_card_{size}"); RivalGallery.Fits(Card, $"{tier} {size}"); yield return 3;
                }
                Settings.Text = TextSize.Normal; yield return 5;
                var staff = G.Find<Staff>(); int people = staff.All.Count;
                Click(RivalGallery.Choice("Offer a big wage")); yield return 60;
                Check(Events.Card?.result?.Contains(name) == true, "sonuçta krupiyenin adı yok"); Shot($"star_{tier}_answer"); yield return 3; Drop(); yield return 5;
                var w = staff.All.FirstOrDefault(x => x.name == name);
                Check(w != null && staff.All.Count == people + 1, "krupiye gelmedi"); Check(star.Feeling == Feeling.Hostile, "rakip kızmadı");
                Click(MenuButton("Staff")); yield return 60;
                var row = Root.Query<Label>().ToList().FirstOrDefault(l => l.text == name); Check(row != null, "personel listesinde yok");
                if (row != null) { row.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(row); yield return 20; }
                Shot($"star_{tier}_staff"); yield return 3; Drop(); yield return 5;
                if (tier == 3) continue;
                if (w != null && w.table == 0) staff.Assign(w, G.Venue.hall.items.Find(d => HouseEdge.NeedsDealer(d.type)).id);
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 400;
                var body = Crowd.I.all.Find(a => a && a.worker == w);
                Check(body, "krupiye salonda yok");
                var last = Vector3.one * 999; // masasına varınca durur
                for (int i = 0; body && i < 40 && (body.transform.position - last).sqrMagnitude > .0001f; i++) { last = body.transform.position; yield return 90; }
                Check(body && body.seat != null && body.seat.item == World.I.items[w.table], "krupiye masasında değil");
                if (body) { IsoCamera.I.target = body.transform.position; IsoCamera.I.size = 2.6f; yield return 60; Shot("star_table"); yield return 3; }
                G.SkipNight(); yield return 10; if (G.Phase == Phase.Report) G.NextDay(); yield return 30;
            }
        }
    }
}
