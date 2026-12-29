using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// İpucu her katta aynı kutuda ve o katın önünde açılır (#894). Resimler Builds/hover_*.png, iki yazı boyuyla.
    public static class HoverTipGallery
    {
        [MenuItem("Casino/İpucu Galerisi")]
        public static void Run() => PlayGallery.Run("IPUCU", Walk);

        const string Long = "This choice costs money now. The guest stays for the rest of the night, and the others at the table hear about it.";
        static Game G => Game.I;
        static VisualElement Tip => Root.Q(className: "he-tip");

        static IEnumerator Walk()
        {
            var was = Settings.Text;
            KeepCard = true;
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Core.night = 12;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<Events>().Data.waiting.Clear(); G.Set(Stat.Cash, 20000, "Test"); yield return 200;

            var d = Catalog.Get("hilo").NewData(); d.x = d.z = 0; World.I.Add(d); yield return 5;
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = size; yield return 20;
                for (var e = Over("üst çubuk", Root.Q("gauge Heat"), null, "gauge", size); e.MoveNext();) yield return e.Current;
                for (var e = Over("hedef damgası", Root.Q(className: "goals-stamp"), null, "goals", size); e.MoveNext();) yield return e.Current;

                BuildController.I.Select(World.I.items.Values.First(i => i.data.type == "hilo")); yield return 20;
                var bar = Root.Q(className: "float");
                foreach (var b in bar.Query(className: "btn").ToList().Where(b => b.resolvedStyle.display != DisplayStyle.None))
                    for (var e = Over("eşya çubuğu", b, b.tooltip, b == bar[bar.childCount - 1] ? "float" : null, size); e.MoveNext();) yield return e.Current;
                var act = Root.Q(className: "side").Query<VisualElement>().ToList().Find(v => !string.IsNullOrEmpty(v.tooltip) && v.worldBound.height > 1);
                for (var e = Over("eşya paneli", act, act?.tooltip, "side", size); e.MoveNext();) yield return e.Current;

                // eşya bırakılınca çubukla birlikte ipucu da gider
                HoverStep.On(bar[bar.childCount - 1]); yield return 5;
                BuildController.I.Select(null); yield return 60;
                Check(TycoonHud.I.ShownTip == null, "çubuk kapandı, ipucu kaldı: " + TycoonHud.I.ShownTip);

                // olay kartı kendi katında, pencerelerin üstünde
                Check(G.Find<Events>().Open("2.6"), "kart açılmadı"); yield return 20;
                var choices = Root.Query(className: "ev-choice").ToList();
                foreach (var (c, name) in new[] { (choices[0], "first"), (choices[^1], "last") })
                {
                    c.tooltip = Long;
                    for (var e = Over("olay kartı", c, Long, "event_" + name, size); e.MoveNext();) yield return e.Current;
                }
                HoverStep.On(choices[0]); yield return 5;
                G.Find<Events>().Pick(G.Find<Events>().Card.choices.Last(c => c.why == null).key); yield return 60;
                Check(TycoonHud.I.ShownTip == null, "kart kapandı, ipucu kaldı");
                G.Find<Events>().Continue(); G.Find<Events>().Data.waiting.Clear(); yield return 20;

                // kutlama katı: kartın kendisi fareyi tutmaz, denemede tutturulur
                var goal = Root.Q(className: "goal-card"); var shown = goal.style.display; var pick = goal.pickingMode;
                goal.style.display = DisplayStyle.Flex; goal.pickingMode = PickingMode.Position; goal.tooltip = "Goal reward"; yield return 10;
                HoverStep.On(goal); yield return 5;
                if (goal.worldBound.width > 1) Look("kutlama", goal, "Goal reward");
                HoverStep.Off(); goal.style.display = shown; goal.pickingMode = pick; goal.tooltip = null; yield return 5;

                // fotoğraf modunda ipucu kalmaz
                HoverStep.On(Root.Q("gauge Heat")); yield return 5;
                PhotoMode.Toggle(); yield return 5;
                Check(TycoonHud.I.ShownTip == null, "fotoğraf modunda ipucu kaldı");
                PhotoMode.Toggle(); yield return 10; HoverStep.Off();
            }
            Check(HoverStep.On(Root, "no such text") == false, "olmayan yazı bulundu");
            Settings.Text = was;
        }

        static IEnumerator Over(string where, VisualElement e, string says, string file, TextSize size)
        {
            Check(HoverStep.On(e), $"{where} {size}: fare değmedi"); yield return 8;
            Look($"{where} {size}", e, says);
            if (file != null) { Shot($"hover_{file}_{size}"); yield return 3; }
            HoverStep.Off(); yield return 3;
            Check(TycoonHud.I.ShownTip == null, $"{where} {size}: fare çekilince ipucu kaldı");
        }

        static void Look(string where, VisualElement e, string says)
        {
            string now = TycoonHud.I.ShownTip;
            Check(!string.IsNullOrEmpty(now) && (says == null || now == says), $"{where}: ipucu '{now}', '{says}' olmalı");
            if (now == null || e == null) return;
            Rect box = Tip.worldBound, all = Root.worldBound;
            Check(box.width > 10 && box.xMin >= all.xMin && box.yMin >= all.yMin && box.xMax <= all.xMax && box.yMax <= all.yMax, $"{where}: kutu ekranda değil {box}");
            Check(!box.Overlaps(e.worldBound), $"{where}: kutu elemanın üstünü örtüyor");
            VisualElement Layer(VisualElement v) { var doc = Tip.parent.parent; while (v.parent != doc) v = v.parent; return v; }
            Check(Tip.parent.parent.IndexOf(Tip.parent) == Tip.parent.parent.childCount - 1, $"{where}: ipucu en üst katta değil"); // kapı düğmesinin de önünde (#1156)
        }
    }
}
