using System.Collections;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Müdür odası (#845): boş oda, masasında müdür, oda kartı, süresi uzamış olay kartı. Resimler Builds/845/.
    public static class BossOfficeGallery
    {
        static Game G => Game.I;
        static Events E => G.Find<Events>();
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));

        [MenuItem("Casino/Müdür Odası Galerisi")]
        public static void Run() => PlayGallery.Run("OFIS", Walk);

        static void Close() { while (E.Card != null) { if (E.Card.result == null && !E.Card.stuck) E.Card.result = "x"; E.Continue(); } }

        static void Look(Vector2 at) { IsoCamera.I.target = new Vector3(at.x + 1.1f, 0, at.y - 1.1f); IsoCamera.I.size = 4.2f; } // oda alt menünün üstünde kalsın

        static IEnumerator Walk()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "845"));
            for (int tier = 2; tier <= 3; tier++)
            {
                KeepStory = false; KeepCard = false; GameRunner.I.StartNew(); yield return 5;
                Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi: " + tier);
                yield return 3; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                G.Core.night = 12; G.Set(Stat.Cash, 200000, "Test"); Close(); Size(1280, 720); yield return 10;
                if (tier == 3) Settings.Text = TextSize.Large; // son mekânda büyük yazı
                // döşeli salonda yer kalmaz: önce komşu dükkân alınır
                var rooms = G.Find<Rooms>();
                Check(rooms.BuyWider(), "salon genişlemedi: " + rooms.WhyNotWider());
                Check(rooms.Buy(Rooms.Def(RoomKind.Office)), "oda alınamadı: " + rooms.WhyNot(Rooms.Def(RoomKind.Office)));
                var staff = G.Find<Staff>();
                foreach (var w in staff.All.Where(w => w.Role == Role.Manager).ToArray()) staff.Fire(w);
                Close(); yield return 30;
                if (Rooms.Area(RoomKind.Office) is not { } area) { Check(false, "oda yok"); break; }
                Look(area.center); yield return 400; // hedef yazısı kaybolsun
                Shot($"845/empty_{tier}"); yield return 3;

                var boss = staff.ForceHire(Role.Manager); StaffFloor.Sync(true);
                var body = Crowd.I.all.FirstOrDefault(a => a.worker == boss);
                Check(body, "müdür salonda yok");
                for (int f = 0; f < 2400 && body && !(body.Using && area.Contains(body.Pos2)); f++) yield return 1;
                Check(body && body.Using && area.Contains(body.Pos2), tier + ". mekânda müdür masasına oturmadı");
                yield return 30;
                Shot($"845/manager_{tier}"); yield return 3;

                Click(MenuButton("Rooms")); yield return 10;
                var name = Root.Query<Label>(className: "rooms-name").ToList().Find(l => l.text == "Boss's office");
                Check(name != null, "oda kartı yok");
                if (name?.GetFirstAncestorOfType<ScrollView>() is { } list) list.scrollOffset = new Vector2(0, 99999); yield return 10; // son kart: müdür odası
                Check(Says("15 more seconds"), "kartta süre yazmıyor");
                Shot($"845/panel_{tier}"); yield return 3;
                TycoonHud.I.CloseWindow(); Close(); yield return 5;

                KeepCard = true; Check(E.Open("2.6"), "kart açılmadı"); yield return 5;
                Check(E.QuestionSeconds == Events.QuestionTime + RoomDefs.OfficeSeconds && E.Remaining > Events.QuestionTime, "kartın süresi uzamadı: " + E.Remaining);
                Shot($"845/card_{tier}"); yield return 3;
                Close(); yield return 5;
            }
            Debug.Log(Problems.Count == 0 ? "OFIS OK" : "OFIS HATA " + string.Join("; ", Problems));
        }
    }
}
