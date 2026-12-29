using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.EditorTools
{
    /// Ekrandaki yazılar yerine sığıyor mu? Ekrandan ya da kutusundan taşan, kesilen, üst üste binen yazıyı ve düğmeyi bulur.
    /// Galeriler her ekranda çağırır, bulunan PlayGallery.Problems'a yazılır.
    public static class TextFit
    {
        /// Kendi yerinde kayan ya da birbirinin üstüne gelebilen şeyler: yükselen paralar, ekrandan büyük harita, toz perdesi.
        static readonly string[] Loose = { "gain", "map-stage", "in-stage" };
        const float Slack = 1.5f;

        static readonly HashSet<string> told = new();
        public static void Forget() => told.Clear();

        static readonly List<(VisualElement e, Rect r, string name)> seen = new();
        static readonly List<(VisualElement e, Rect r)> panels = new();
        static Rect screen;
        static string where;

        public static void Look(VisualElement root, string at)
        {
            where = at;
            screen = root.worldBound;
            seen.Clear();
            panels.Clear();
            foreach (var layer in root.hierarchy.Children()) Walk(layer, null, null, false);
            for (int i = 0; i < seen.Count; i++)
                for (int k = i + 1; k < seen.Count; k++)
                    if (Cross(seen[i].r, seen[k].r) && !Apart(seen[i].e, seen[k].e)) Tell($"'{seen[i].name}' ile '{seen[k].name}' üst üste", seen[i].r);
            for (int i = 0; i < panels.Count; i++)
                for (int k = i + 1; k < panels.Count; k++)
                    if (Cross(panels[i].r, panels[k].r)) Tell($"[{Name(panels[i].e)}] ile [{Name(panels[k].e)}] paneli üst üste", panels[i].r);
        }

        static void Tell(string what, Rect r)
        {
            if (told.Add(what)) PlayGallery.Problems.Add($"{where}: {what} {r}");
        }

        static bool Has(VisualElement e, params string[] any) => any.Any(e.ClassListContains);
        static string Name(VisualElement e) => string.Join(" ", e.GetClasses());

        /// box: en yakın görünen kutu. clip: kayan listenin penceresi. inPanel: bir panelin içindeyiz.
        static void Walk(VisualElement e, VisualElement box, VisualElement clip, bool inPanel)
        {
            var s = e.resolvedStyle;
            if (s.display == DisplayStyle.None || s.visibility == Visibility.Hidden || s.opacity < .01f || Has(e, Loose)) return;
            Rect r = e.worldBound;
            bool words = e is Label { text: { Length: > 0 } } && r.width > 0, button = Has(e, "btn", "opt", "tab", "menu", "open", "rig");
            if (words || button)
            {
                string name = words ? ((Label)e).text : e.Q<Label>()?.text ?? Name(e);
                if (words) Cut((Label)e, name);
                if (clip == null && Out(r, screen)) Tell($"'{name}' ekrandan taşıyor", r);
                if (box != null && !Has(box, "he-tile") && Out(r, box.worldBound)) Tell($"'{name}' kutusundan [{Name(box)}] taşıyor {box.worldBound}", r);
                var shown = clip == null ? r : Common(r, clip.worldBound);
                if (shown.width > 1 && shown.height > 1) seen.Add((e, shown, name));
            }
            bool page = Has(e, "scrim", "ev-dim", "move-dim", "np-dim", "help", "he-dev");
            if (page) { panels.Clear(); seen.Clear(); } // arkada kalanın önemi yok
            if (!inPanel && !page && Has(e, "panel", "he-menu") && !Has(e, "float", "person", "he-dev")) { panels.Add((e, r)); inPanel = true; }
            if (page) inPanel = true;
            if (e is ScrollView view) { clip = view.contentViewport; box = null; }
            else if (s.backgroundColor.a > .05f || s.borderTopWidth > 0 && s.borderLeftWidth > 0) box = e;
            foreach (var c in e.hierarchy.Children()) Walk(c, box, clip, inPanel);
        }

        static void Cut(Label l, string name)
        {
            var at = l.contentRect;
            const VisualElement.MeasureMode free = VisualElement.MeasureMode.Undefined;
            if (l.resolvedStyle.whiteSpace == WhiteSpace.NoWrap)
            {
                if (l.MeasureTextSize(l.text, 0, free, 0, free).x > at.width + Slack) Tell($"'{name}' kesiliyor", l.worldBound);
            }
            else if (l.MeasureTextSize(l.text, at.width + 1, VisualElement.MeasureMode.Exactly, 0, free).y > at.height + Slack) Tell($"'{name}' boyuna sığmıyor", l.worldBound);
            if (at.height < l.resolvedStyle.fontSize) Tell($"'{name}' ezilmiş", l.worldBound);
        }

        static bool Out(Rect r, Rect of) => r.xMin < of.xMin - Slack || r.yMin < of.yMin - Slack || r.xMax > of.xMax + Slack || r.yMax > of.yMax + Slack;
        static Rect Common(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
        static bool Cross(Rect a, Rect b) { var c = Common(a, b); return c.width > 3 && c.height > 3; }

        /// Biri ötekinin içinde ya da ayrı katmanlarda: üst üste gelmeleri olağan.
        static bool Apart(VisualElement a, VisualElement b)
        {
            var up = a.FindCommonAncestor(b);
            return up == null || up == a || up == b || Has(up, "root", "ev-icons") || up.parent == null || up is TemplateContainer;
        }
    }
}
