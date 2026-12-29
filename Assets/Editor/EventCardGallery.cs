using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yeni olay kartı (#686): süre, şans halkası, etkiler, kapalı seçenek, acil kart ve sonuç ekranı. Resimler Builds/card_*.png.
    public static class EventCardGallery
    {
        [MenuItem("Casino/Yeni Olay Kartı Galerisi")]
        public static void Run() => PlayGallery.Run("KARTYENI", Walk);

        static Game G => Game.I;
        static Events E => G.Find<Events>();

        static void Fits(string id)
        {
            var card = Root.Q(className: "ev-card"); if (card == null) { Check(false, $"{id} kartı yok"); return; }
            var box = card.worldBound; var all = Root.worldBound;
            Check(box.yMin >= all.yMin - 1 && box.yMax <= all.yMax + 1, $"{id} ekrana sığmıyor: {box.yMin:0}-{box.yMax:0} / {all.yMax:0}");
        }

        /// Kilitli seçeneğin nedeni düğmesinin içinde kalır, yanındaki fiyata ve halkaya değmez (#1142).
        static void WhysFit(string id)
        {
            foreach (var b in Root.Query(className: "ev-choice").ToList())
            {
                if (b.Q<Label>(className: "ev-why") is not { } why) continue;
                Rect w = why.worldBound, box = b.worldBound;
                Check(w.height > 0 && w.yMax <= box.yMax + 1 && w.xMax <= box.xMax + 1, $"{id} neden düğmeden taşıyor: {why.text}");
                foreach (var side in new[] { b.Q(className: "ev-cost"), b.Q(className: "ev-ring") })
                    Check(side == null || !side.worldBound.Overlaps(w), $"{id} neden fiyatın üstüne biniyor: {why.text}");
                if (why.text.Length > longest.Length) longest = why.text;
            }
        }
        static string longest = "";

        static IEnumerator Walk()
        {
            CheckText = KeepCard = true;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            foreach (int tier in new[] { 1, 2, 3 }) { G.Set(Stat.Cash, 200000, "test"); G.Set(Stat.Reputation, 80, "test"); if (tier == 1) { G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10; } }
            foreach (var (type, x) in new[] { ("hilo", -1.5f), ("barbut", 1.5f) }) { var d = Catalog.Get(type).NewData(); d.x = x; World.I.Add(d); yield return 3; }
            var staff = G.Find<Staff>(); staff.FillTables(); staff.ForceHire(Role.Guard); yield return 10;
            G.Set(Stat.Cash, 420, "test"); G.Set(Stat.Heat, 55, "test"); G.Set(Stat.Reputation, 40, "test");
            G.OpenNight(); if (G.Phase == Phase.Day) G.OpenNight(); yield return 120;

            int shown = 0;
            foreach (var t in EventTexts.All.Where(t => !t.instant).OrderBy(t => t.id == "5.4").ToList())
            {
                if (G.Phase is not (Phase.Night or Phase.Closing) || !E.Open(t.id)) continue;
                yield return 12; Fits(t.id); WhysFit(t.id);
                foreach (var b in Root.Query(className: "ev-choice").ToList())
                    Check(b.Q<Label>(className: "ev-tag") == null && b.Q<Label>(className: "ev-default") == null && b.Q<Label>(className: "ev-fail") == null
                        && b.Q<Label>(className: "ev-why") != null == b.ClassListContains("off") && b.Q(className: "ev-changes") == null, $"{t.id}: seçenekte ayrıntı yüzeyde kaldı");
                if (t.id == "5.4")
                {
                    var locked = Root.Query(className: "ev-choice").ToList().FirstOrDefault(b => b.Q<Label>(className: "ev-choice-text")?.text == "Use the hidden exit");
                    Check(locked != null && locked.ClassListContains("off"), "5.4 gizli çıkış kapalı değil");
                    Check(locked?.Q<Label>(className: "ev-why")?.text.Contains("secret entrance") == true && locked.tooltip?.Contains("secret entrance") != true, "5.4 kilitli neden kartta değil");
                    if (locked != null)
                    {
                        Check(HoverStep.On(locked), "5.4 kilitli seçeneğe fare değmedi"); yield return 8;
                        Check(TycoonHud.I.ShownTip == locked.tooltip, "5.4 kilitli ipucu: " + TycoonHud.I.ShownTip);
                        PlayGallery.Shot("card_5.4_tip"); yield return 2;
                        HoverStep.Off(); yield return 2;
                    }
                }
                PlayGallery.Shot($"card_{t.id}"); shown++;
                if (t.id is "3.2" or "5.4" or "8.1")
                {
                    var size = Settings.Text; // oyuncunun ayarı geri konur
                    Settings.Text = TextSize.Large; yield return 12;
                    Fits(t.id + " büyük yazı"); WhysFit(t.id + " büyük yazı"); PlayGallery.Shot($"card_{t.id}_large");
                    Settings.Text = size; yield return 6;
                }
                if (t.id == "5.4") break; // cevapsız baskın oyunu bitirir
                if (t.id is "1.3" or "5.1")
                {
                    G.Set(Stat.Heat, 40, "test"); E.Pick(t.id == "1.3" ? "police" : "refuse"); yield return 12;
                    Fits(t.id); PlayGallery.Shot($"card_{t.id}_result"); E.Continue();
                }
                else if (t.id == "7.1")
                {
                    var choices = Root.Query(className: "ev-choice").ToList();
                    var bargain = choices.FirstOrDefault(b => b.Q<Label>(className: "ev-choice-text")?.text == "Bargain");
                    var timed = choices.FirstOrDefault(b => b.tooltip?.Contains("If time runs out") == true);
                    Check(bargain?.tooltip?.Contains("If it fails:") == true, "7.1 başarısızlık ipucunda yok: " + bargain?.tooltip);
                    Check(timed != null, "7.1 süre seçeneği ipucunda yok");
                    if (bargain != null)
                    {
                        Check(HoverStep.On(bargain), "7.1 pazarlık seçeneğine fare değmedi"); yield return 8;
                        Check(TycoonHud.I.ShownTip == bargain.tooltip, "7.1 pazarlık ipucu: " + TycoonHud.I.ShownTip);
                        PlayGallery.Shot("card_7.1_tip"); yield return 2;
                        HoverStep.Off(); yield return 2;
                    }
                    for (int i = 0; i < 500 && E.Remaining > 8; i++) E.Wait(.1f);
                    yield return 6; PlayGallery.Shot("card_7.1_low");
                    for (int i = 0; i < 120 && E.Card is { result: null }; i++) E.Wait(.1f);
                    yield return 6; Check(E.Card?.result != null, "süre bitince cevap verilmedi");
                    for (int i = 0; i < 300 && E.Card != null; i++) E.Wait(.1f);
                    Check(E.Card == null, "sonuç ekranı kapanmadı");
                }
                // cevap vermeden kapat: sıradaki kart temiz açılsın
                while (E.Card != null) { if (E.Card.result == null && !E.Card.stuck) E.Card.result = "x"; E.Continue(); }
                yield return 3;
            }
            Debug.Log("En uzun kilitli neden: " + longest);
            Check(shown >= 12, $"yalnız {shown} kart açıldı");
        }
    }
}
