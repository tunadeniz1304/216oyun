using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Zemin ve duvar fırçasını oyunun içinde gezer (#430); resimleri Builds/decor_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class DecorGallery
    {
        [MenuItem("Casino/Zemin ve Duvar Galerisi")]
        public static void Run() => PlayGallery.Run("DEKOR", Walk);

        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static VisualElement Side => Root.Q(className: "side");
        static VisualElement ButtonOf(VisualElement from, string text) => from.Query<Label>().ToList().Find(l => l.text.StartsWith(text))?.parent;
        /// Ekranın üstündeki ipucunda bugüne kadar verilen para doğru yazıyor mu?
        static void SaysSpent(string when) { string want = Decorating.Spent; Check(want.EndsWith(Lang.Money(W.data.decor)) && Root.Q(className: "hint").Query<Label>().ToList().Exists(l => l.text.EndsWith(want)), $"{when}: ipucunda \"{want}\" yok"); }
        static Ray At(Vector3 p) { var c = IsoCamera.I.cam; var s = c.WorldToScreenPoint(p); return c.ScreenPointToRay(s); }

        /// Basar, sürükler, bırakır.
        static IEnumerator Drag(Vector3 a, Vector3 b, string shot)
        {
            Decorating.Aim(At(a), false, true, true);
            Decorating.Aim(At(b), false, false, true);
            string text = Decorating.Text;
            yield return 2;
            Decorating.Aim(At(b), false, false, true);
            yield return 1;
            Shot(shot);
            int cash = G.Cash;
            Decorating.Aim(At(b), false, false, false);
            yield return 2;
            SaysSpent(shot);
            Check(G.Cash < cash && text.StartsWith(Lang.Money(cash - G.Cash) + " for"), $"{shot}: yazan \"{text}\", ödenen {cash - G.Cash}");
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 60000, "Test");
            yield return Quiet;
            Click(ButtonOf(Root.Q(className: "bl"), "Hall"));
            yield return Quiet;
            Check(ButtonOf(Side, "Loose boards need the New floor renovation ($400)") != null, "kırık tahta uyarısı yok");
            G.Find<Decorating>().Sample();
            yield return Quiet;
            Shot("decor_1_back_room");
            Click(ButtonOf(Side, "Open Venue"));
            yield return Quiet;
            Check(TycoonHud.I.WindowOpen, "Venue penceresi açılmadı");
            Shot("decor_1_venue");
            TycoonHud.I.CloseWindow();

            foreach (int tier in new[] { 2, 3 })
            {
                G.OpenMap();
                yield return 5;
                G.Set(Stat.Cash, 90000, "Test");
                G.MoveIn(VenueDefs.Of(tier).Make(), 6000);
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                yield return Quiet;
                Click(ButtonOf(Root.Q(className: "bl"), "Hall"));
                yield return Quiet;
                Shot($"decor_{tier}_bare");
                Check(ButtonOf(Side, "Wall wood") == null, "Wall wood House Edge'de duruyor");
                G.Find<Renovation>().DoAll();
                G.Find<Rooms>().OpenAll();
                Click(ButtonOf(Root.Q(className: "bl"), "Hall"));
                yield return Quiet;
                Click(ButtonOf(Root.Q(className: "bl"), "Hall"));
                yield return Quiet;
                Check(ButtonOf(Side, "Loose boards") == null, "zemin yenilendi, uyarı duruyor");
                G.Find<Decorating>().Sample();
                yield return Quiet;

                Click(Side.Query<Label>(className: "opt").ToList().Find(l => l.text.StartsWith("Red carpet")));
                yield return 5;
                Check(Decorating.On && Decorating.Floor == 1, "zemin seçilmedi");
                for (var e = Drag(new Vector3(-3.6f, 0, -3.6f), new Vector3(1.4f, 0, -1.4f), $"decor_{tier}_drag_floor"); e.MoveNext();) yield return e.Current;
                Click(Side.Query(className: "sw").ToList()[2]);
                yield return 5;
                Check(Decorating.Color == 2, "renk seçilmedi");
                var right = Decor.Walls(W.data).Where(s => s.room == "" && s.wall == 1).ToList();
                for (var e = Drag(right[0].at + Vector3.up * 1.8f, right[2].at + Vector3.up * 1.8f, $"decor_{tier}_drag_wall"); e.MoveNext();) yield return e.Current;

                // odanın bütünü düğmeyle
                string room = nameof(RoomKind.Bar);
                int cash = G.Cash, price = Decorating.WholePrice(room);
                Check(price > 0 && Decorating.Buy(room) && G.Cash == cash - price, $"{room} duvarı boyanmadı: {price}");
                Decorating.PickFloor(5);
                price = Decorating.WholePrice(room); cash = G.Cash;
                Hud.I.Relayout();
                yield return 5;
                Shot($"decor_{tier}_panel");
                Click(ButtonOf(Side, Decor.Name(room) + ", " + Lang.Money(price)));
                yield return Quiet;
                Check(G.Cash == cash - price, $"{room} zemini düğmeyle değişmedi");
                W.Undo();
                yield return 5;
                Check(G.Cash == cash, "geri al parayı vermedi");
                SaysSpent("geri alınca");
                W.Redo();
                yield return 5;
                Decorating.Stop();
                Hud.I.ClosePanels();
                yield return Quiet;
                Shot($"decor_{tier}_done");

                string key = Decor.Key(W.data);
                cash = G.Cash;
                GameRunner.I.ToMenu();
                yield return Quiet;
                GameRunner.I.Continue();
                yield return Quiet;
                Check(Decor.Key(W.data) == key && G.Cash == cash, $"kayıttan kareler ya da para değişti: {cash} → {G.Cash}");
                IsoCamera.I.Turn(1);
                IsoCamera.I.Turn(1);
                yield return 80;
                Shot($"decor_{tier}_loaded_turned");
                IsoCamera.I.Turn(1);
                IsoCamera.I.Turn(1);
                yield return 80;
            }

            GameRunner.I.ToMenu();
            yield return Quiet;
            GameRunner.I.OpenFree();
            yield return Quiet;
            Click(ButtonOf(Root.Q(className: "bl"), "Salon"));
            yield return Quiet;
            Shot("decor_free");
            Check(ButtonOf(Side, "Duvar ahşabı") != null, "Serbest Mod'da duvar ahşabı yok");
            Check(Side.Query(className: "opt").ToList().Count == 8 && Side.Q(className: "decor-btn") == null, "Serbest Mod'un salon paneli değişti");
        }
    }
}
