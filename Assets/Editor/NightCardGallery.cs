using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gece kartında sonucu görüp menüye dönen oyuncu (#544): pazarlık tutmaz, oyun gerçek kayıttan açılır, aynı kart başka cevabı kabul etmez.
    /// Resimler Builds/nightcard_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class NightCardGallery
    {
        static Game G => Game.I;
        static Tycoon.Events Events => G.Find<Tycoon.Events>();

        [MenuItem("Casino/Gece Kartı Kaydı Galerisi")]
        public static void Run() => PlayGallery.Run("GECEKARTI", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); yield return 20;
            G.Find<FirstNight>().Again(false);
            G.Core.night = 6;
            G.Set(Stat.Cash, 2000, "Test");
            var d = Catalog.Get("hilo").NewData(); d.x = d.z = 0;
            World.I.Add(d); yield return 5;
            G.Find<Staff>().FillTables();
            while (G.Dice("haggle").NextDouble() < GangEvent.HaggleChance(G.Get(Stat.Reputation))) G.Core.seed++; // pazarlığın tutmadığı oyun
            KeepCard = true;

            for (var e = OpenCard(); e.MoveNext();) yield return e.Current;
            int cash = G.Cash;
            Shot("nightcard_1_first");
            Events.Pick("haggle"); yield return 40;
            Check(Events.Card?.result == null && Events.Card.choices.Find(c => c.key == "pay").cost > DebtNumbers.Protection[0], "pazarlık cezası gelmedi");
            Shot("nightcard_2_failed");

            GameRunner.I.ToMenu(); yield return 10;
            GameRunner.I.Continue(); yield return 40;
            Check(G.Phase == Phase.Day && G.Night == 6, $"akşamdan sürmedi: {G.Phase}, {G.Night}. gece");
            for (var e = OpenCard(); e.MoveNext();) yield return e.Current;
            Check(G.Cash == cash, $"kasa {cash} → {G.Cash}");
            Check(Events.Card.choices.Find(c => c.key == "pay").why != null && Events.Card.choices.Find(c => c.key == "haggle").why == null, "başka cevap verilebiliyor");
            Check(Root.Query(className: "ev-choice").ToList().Any(b => b.tooltip?.Split('\n').Contains("You gave another answer tonight") == true), "nedeni ipucunda yazmıyor");
            Shot("nightcard_3_again");
            foreach (var size in new[] { TextSize.Large, TextSize.Normal }) { var text = Settings.Text; Settings.Text = size; yield return 20; TextFit.Look(Root, "nightcard_" + size); if (size == TextSize.Large) Shot("nightcard_4_large"); Settings.Text = text; }
            Events.Pick("haggle"); Events.Pick("pay"); yield return 5; Events.Continue(); yield return 5;
            Check(G.Cash < cash, "ceza ödenmedi");
            G.SkipNight(); yield return 10;
            Check(G.Phase == Phase.Report && Events.Data.tonight.Count == 0, "gece bitince cevaplar silinmedi");
            KeepCard = false;
        }

        static IEnumerator OpenCard()
        {
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            while (Events.Card != null) { if (Events.Card.result == null && Events.Card.choices.Find(c => c.why == null) is { } c) Events.Pick(c.key); Events.Continue(); }
            Check(Events.Try("7.1") == null, "7.1 açılmadı"); yield return 40;
        }
    }
}
