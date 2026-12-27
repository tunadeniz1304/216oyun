using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Her seçeneğin kendi bedeli ekranda da yazıyor mu (#688)? Security kartındaki soygun riski, kasa ipucu, bedelli kartlar ve tutmayan denemeden sonraki baskın.
    /// Resimleri Builds/fair_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class FairChoicesGallery
    {
        [MenuItem("Casino/Adil Seçenekler Galerisi")]
        public static void Run() => PlayGallery.Run("ADIL", Walk);

        static Game G => Game.I;
        static Events E => G.Find<Events>();
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static void Shot(string name) => PlayGallery.Shot("fair_" + name);

        static void Fits(string name, string part)
        {
            var box = Root.Q(className: part)?.worldBound;
            Check(box is { } b && b.yMin >= Root.worldBound.yMin - 1 && b.yMax <= Root.worldBound.yMax + 1, $"{name} ekrana sığmıyor: {box}");
        }

        static IEnumerator Card(string id, string says)
        {
            Check(E.Open(id), id + " açılmadı");
            yield return 12;
            Check(Says(says), $"{id} kartında '{says}' yazmıyor");
            Fits(id, "ev-card");
            Shot(id);
            yield return 3;
        }
        static void Close()
        {
            while (E.Card != null) { if (E.Card.result == null && !E.Card.stuck) E.Card.result = "x"; E.Continue(); }
        }

        static IEnumerator Walk()
        {
            KeepCard = true;
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Find<FirstNight>().EndTour();
            ClubVenue.Furnish(G);
            G.Core.night = 10;
            G.Set(Stat.Cash, 9000, "Test");
            G.Set(Stat.Reputation, 60, "Test");
            Close();
            Size(1280, 720);
            yield return 30;

            // ---------- soygun riski ----------
            string risk = RobberyEvent.RiskLine(G);
            Check(risk.StartsWith("Robber tonight: "), "risk yazısı yok: " + risk);
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size;
                Click(MenuButton("Venue"));
                yield return 20;
                Check(Says(risk), "Security kartında risk yazmıyor");
                Fits("Venue " + size, "he-window");
                Shot("venue_" + size);
                yield return 3;
                TycoonHud.I.CloseWindow();
                yield return 5;
            }
            using (var over = PointerEnterEvent.GetPooled()) { var gauge = Root.Q("gauge Cash"); over.target = gauge; gauge.SendEvent(over); }
            yield return 10;
            Check(Says(risk), "kasa ipucunda risk yazmıyor");
            Shot("cash_tip");
            yield return 3;

            // ---------- gündüz kartları ----------
            for (var e = Card("8.2", "Reputation −4"); e.MoveNext();) yield return e.Current;
            Close();
            for (var e = Card("9.4", "Pay the extra"); e.MoveNext();) yield return e.Current;
            Close();
            yield return 5;

            // ---------- risk ve olay dengesi (#742) ----------
            for (var e = Card("9.6", "for each guest it brings"); e.MoveNext();) yield return e.Current;
            Close();
            for (var e = Card("8.5", "Free drinks at Liman"); e.MoveNext();) yield return e.Current;
            Close();
            G.Set(Stat.Heat, 95, "Test");
            for (var e = Card("7.3", "people hear about it"); e.MoveNext();) yield return e.Current;
            Close();
            G.Set(Stat.Heat, 20, "Test"); G.Set(Stat.Reputation, 90, "Test"); G.Set(Stat.Cash, VenueDefs.Of(3).price + 2000, "Test");
            foreach (var goal in Goals.All) if (goal.tier == G.Venue.tier) G.Find<Goals>().Reach(goal.key); // satın alma düğmesi açılsın
            Check(G.Find<CityMap>().Open(), "harita açılmadı"); yield return 30;
            Check(Says("A raid bribe there costs"), "haritada rüşvet uyarısı yok");
            Shot("map_bribe"); yield return 3;
            G.CloseMap(); yield return 10;
            G.Set(Stat.Cash, 9000, "Test"); G.Set(Stat.Reputation, 60, "Test");

            // ---------- gece ----------
            G.Find<Staff>().FillTables();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (float t = Time.unscaledTime + 25; Time.unscaledTime < t && G.Clock < 22 && G.Phase == Phase.Night;) { Close(); yield return 1; }
            for (var e = Card("3.3", "Can do it again"); e.MoveNext();) yield return e.Current;
            Close();
            for (var e = Card("6.4", "15% more"); e.MoveNext();) yield return e.Current;
            Close();
            for (var e = Card("6.1", "after his first night"); e.MoveNext();) yield return e.Current;
            Close();

            // rüşvetin tutmayacağı bir akşam
            G.Set(Stat.Heat, 85, "Test");
            G.Set(Stat.Cash, 90000, "Test");
            for (int s = 0; s < 500 && G.Dice("raid bribe 0").NextDouble() < PoliceNumbers.BribeChance(85); s++) G.Core.seed++;
            G.Find<Police>().TestDoor = true;
            for (var e = Card("5.4", "Heat drops to 40"); e.MoveNext();) yield return e.Current;
            E.Pick("bribe");
            yield return 12;
            Check(G.Find<Police>().Failed == 1, "rüşvet tuttu, tutmayan hâli görülemedi");
            if (E.Card?.result != null) E.Continue();
            yield return 12;
            Shot("5.4_failed");
            yield return 3;
            Check(Says("+10 for what went wrong"), "tutmayan denemenin bedeli yazmıyor");
            E.Pick("lawyer");
            yield return 12;
            Shot("5.4_lawyer");
            Check(Mathf.Abs(G.Get(Stat.Heat) - 50) < 1, "avukattan sonra ısı " + G.Get(Stat.Heat));
        }
    }
}
