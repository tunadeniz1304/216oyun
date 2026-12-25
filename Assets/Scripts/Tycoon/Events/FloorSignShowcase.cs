using System;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// F1 deneme menüsü: zemin işaretlerinin çerçevelerini ve 3B/çizgi ikon setini gösterir.
    public class FloorSignShowcase : GameSystem
    {
        public override void Dev(DevMenu m)
        {
            m.Button("Icon set (3D & line)", () => OpenSheet(m));
            m.Button("Sample floor signs", () => SpawnSamples(m));
        }

        static void OpenSheet(DevMenu m)
        {
            m.Toggle();
            if (TycoonHud.I != null) TycoonHud.I.Window("Icon set", FillSheet, "FloorSigns");
        }

        static void FillSheet(VisualElement panel)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("fs-scroll");
            panel.Add(scroll);
            var body = scroll.contentContainer;

            body.Add(Hud.Text("Floor sign frames", "fs-heading"));
            var frames = TycoonHud.Box("fs-frames", body);
            Badge(frames, "Work", FloorSigns.PinKind.Work, Ico.Wrench, .65f, false, true, false);
            Badge(frames, "Danger", FloorSigns.PinKind.Danger, Ico.Punch, .18f, true, true, false);
            Badge(frames, "VIP", FloorSigns.PinKind.Vip, Ico.Star, .8f, false, true, false);
            Badge(frames, "Cluster x3", FloorSigns.PinKind.Work, Ico.Litter, .5f, false, true, false, "3");

            body.Add(Hud.Text("3D icons (33)", "fs-heading"));
            var grid3d = TycoonHud.Box("fs-grid", body);
            foreach (var ico in Icon.Set3D) IconTile(grid3d, ico);

            body.Add(Hud.Text("Line tool icons (25)", "fs-heading"));
            var gridLine = TycoonHud.Box("fs-grid", body);
            foreach (Ico ico in Enum.GetValues(typeof(Ico)))
                if (!Icon.Is3D(ico)) IconTile(gridLine, ico);
        }

        static void Badge(VisualElement parent, string label, FloorSigns.PinKind kind, Ico icon, float timer, bool urgent, bool hasTimer, bool busy, string count = null)
        {
            var tile = TycoonHud.Box("fs-badge", parent);
            var mark = TycoonHud.Box("fs-mark", tile);
            mark.generateVisualContent += c => FloorSigns.DrawFrame(c, mark.contentRect, kind, timer, urgent, hasTimer, busy);
            mark.Add(new Icon(icon, 34));
            if (count != null) mark.Add(Hud.Text(count, "fs-count"));
            tile.Add(Hud.Text(label, "fs-badge-name"));
        }

        static void IconTile(VisualElement parent, Ico ico)
        {
            var tile = TycoonHud.Box("fs-icon", parent);
            tile.Add(new Icon(ico, 40));
            tile.Add(Hud.Text(ico.ToString(), "fs-icon-name"));
        }

        void SpawnSamples(DevMenu m)
        {
            if (G == null || G.Phase != Phase.Night)
            {
                if (Hud.I != null) Hud.I.Toast("Open the doors first");
                return;
            }
            var events = G.Find<Events>();
            if (events != null)
            {
                StartFirst(events, "1.5", "2.1");
                StartFirst(events, "1.2", "4.3");
                StartFirst(events, "6.2");
            }
            m.Toggle();
        }

        static void StartFirst(Events events, params string[] ids)
        {
            foreach (string id in ids)
                if (events.Try(id) == null) return;
        }
    }
}
