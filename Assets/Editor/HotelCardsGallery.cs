using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Otel bodrumunun kartları (#642): soygun sürerken 5.3, otel misafiri 2.6, ev sahibi 2.8 ve Rıza'nın adamları 7.2; karşılaştırmak için 2. mekânın komşusu.
    /// Resimler Builds/hotel_*.png, iki yazı boyunda. Komut satırından -quit olmadan çalıştırılır.
    public static class HotelCardsGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static Tycoon.Events Events => G.Find<Tycoon.Events>();
        static string Who => Root.Q<Label>(className: "ev-who")?.text;

        [MenuItem("Casino/Otel Kartları Galerisi")]
        public static void Run() => PlayGallery.Run("OTELKART", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            KeepCard = true;
            G.Core.night = 10;
            G.Find<FirstNight>().Again(false); // rehber açıkken borç alınmaz
            for (int tier = 2; tier <= 3; tier++)
            {
                if (tier == 3) { G.OpenMap(); yield return 5; }
                G.Set(Stat.Cash, 200000, "Test");
                G.MoveIn(VenueDefs.Of(tier).Make(), 0);
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyaların hepsi sığmadı");
                yield return Quiet;
                Drop();
                for (var e = Card("2.6", $"noise_{tier}"); e.MoveNext();) yield return e.Current;
                Check(Who == (tier == 2 ? "The neighbour" : "The hotel guest"), $"{tier}. mekânda konuşan: {Who}");
                Answer("gift");
                yield return 5;
            }

            for (var e = Card("2.8", "rent"); e.MoveNext();) yield return e.Current;
            Answer("accept");
            Check(G.Find<Debt>().Borrow(Lender.Shark, 1000), "borç alınamadı");
            G.Find<Debt>().Data.shark.grace = false;
            if (!G.Find<Staff>().Has(Role.Guard)) G.Find<Staff>().ForceHire(Role.Guard);
            for (var e = Card("7.2", "riza"); e.MoveNext();) yield return e.Current;
            Events.Pick("bouncer"); yield return Quiet;
            for (var e = Shots("riza_bouncer"); e.MoveNext();) yield return e.Current;
            Drop();

            // ---------- soygun sürerken söylenti ----------
            G.Set(Stat.Cash, 90000, "Test"); G.Set(Stat.Heat, 60, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 6 && G.Phase == Phase.Night) { Drop(); yield return 1; }
            Drop();
            Check(Events.Lives.Any(l => l.what is RobberyEvent) || Events.Try("4.3") == null, "soygun başlamadı");
            yield return 5;
            for (var e = Card("5.3", "rumour_robbery"); e.MoveNext();) yield return e.Current;
            var close = Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text == "Close early");
            Check(close != null && close.ClassListContains("off"), "Close early tıklanabiliyor");
            Check(Root.Query<Label>(className: "ev-why").ToList().Any(l => l.text == "Stop the robber first"), "nedeni ekranda yazmıyor");
            Click(close); yield return 5;
            Check(G.Phase == Phase.Night && Events.Card?.result == null, $"soygun sürerken kapandı: {G.Phase}");
            Answer("risk");
            KeepCard = false;
        }

        static void Answer(string key) { Events.Pick(key); Events.Continue(); }

        /// Rastgele gelen kartlar cevaplanır.
        static void Drop()
        {
            Events.Data.waiting.Clear();
            while (Events.Card != null) { if (Events.Card.result == null && Events.Card.choices.Find(c => c.why == null) is { } c) Events.Pick(c.key); Events.Continue(); }
        }

        static IEnumerator Card(string id, string name)
        {
            Drop();
            Check(Events.Try(id) == null, id + " açılmadı"); yield return Quiet;
            for (var e = Shots(name); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator Shots(string name)
        {
            var text = Settings.Text;
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size; yield return 20;
                TextFit.Look(Root, $"hotel_{name}_{size}"); Shot($"hotel_{name}_{size}".ToLowerInvariant());
            }
            Settings.Text = text;
        }
    }
}
