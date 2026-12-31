using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Çalışmayan salon uyarıları: hiç oyun masası yoksa kapı sorar; müşterinin ulaşamadığı masanın
    /// panelinde ve üstünde yazar, yolu kapatan eşya konunca bildirim çıkar.
    public class TableWarnings : GameSystem
    {
        public override int Order => 20; // paneldeki satır krupiye bölümünün üstünde dursun

        public override string AskFirst() => G.Venue != null && !BoatNight.Tonight && !G.Venue.hall.items.Exists(IsGame) ? "No game tables yet" : null;
        static bool IsGame(ItemData d) => HouseEdge.Of(d.type) != null;

        /// Son çalışan oyun masası/makinesi silinemez: onsuz para kazanılmaz (Costs.IsLastGame kuralı).
        public const string LastGame = "Keep at least one working game";
        /// Bu gece oynanabilir mi? Krupiye tutmak bedavadır; bozuk ya da elektriksiz makineyi açmak ise para ister (Costs.Runs ile aynı).
        static bool Runs(Game g, ItemData d) => HouseEdge.Of(d.type) != null && (Staff.NeedsDealer(d) ? !Wear.IsBroken(d) : g.OutOfUse(d) == null);
        /// Salondaki tek çalışan oyun bu mu?
        public static bool IsLastGame(ItemData d, LayoutData hall = null)
        {
            if (d == null || Game.I is not { } g) return false;
            hall ??= g.Venue?.hall;
            return hall != null && Runs(g, d) && !hall.items.Exists(i => i.id != d.id && Runs(g, i));
        }
        /// Silinmesine engel varsa kısa İngilizce neden, yoksa null. Eski modlarda engel yoktur.
        public static string WhyNotDelete(ItemData d, LayoutData hall = null) => GameMode.HouseEdge && IsLastGame(d, hall) ? LastGame : null;

        /// Müşteri bu oyunun hiçbir yerine ulaşamıyorsa uyarı, yoksa null. Salon yoksa bilinmez, null.
        public string Warning(ItemData d)
        {
            if (HouseEdge.Of(d.type) is not { } game || G.Find<NightFloor>()?.Seats(d) != 0) return null;
            return game.machine ? "Guests cannot reach this machine" : "Guests cannot reach this table";
        }
        List<ItemData> Unreachable() => G.Venue?.hall.items.FindAll(d => Warning(d) != null) ?? new();

        // ---------- yeni kapanan ----------
        HashSet<int> known = new();
        /// Son bakıştan beri yeni kapanan bir oyun varsa uyarısı, yoksa null.
        public string Look()
        {
            var now = Unreachable(); var fresh = now.Find(d => !known.Contains(d.id)); known = now.Select(d => d.id).ToHashSet();
            return fresh == null ? null : Warning(fresh);
        }
        public override void Loaded() => known.Clear();
        public override void MovedIn() => known.Clear();

        // ---------- ekran ----------
        VisualElement layer; List<ItemData> marked = new(); int seen = -1;
        static StyleSheet Sheet => Resources.Load<StyleSheet>("UI/Tycoon/TableWarnings");

        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            if (d.id == 0 || G.Phase != Phase.Day || Warning(d) is not { } why) return;
            var note = Hud.Text(why, "tw-panel"); note.styleSheets.Add(Sheet); panel.Insert(Mathf.Min(1, panel.childCount), note);
        }

        public override void BuildUI(TycoonHud hud)
        {
            if (World.I) World.I.Changed += HallChanged;
            var doc = hud.GetComponent<UIDocument>().rootVisualElement;
            layer = TycoonHud.Box("root", null); layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); layer.styleSheets.Add(Sheet);
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            doc.Insert(Mathf.Min(2, doc.childCount), layer); // arayüzün altında: pencere açılınca etiketler de kararır
            layer.schedule.Execute(Place).Every(15);
        }

        void HallChanged()
        {
            if (Game.I != G) { World.I.Changed -= HallChanged; return; }
            if (G.Phase == Phase.Day && Look() is { } why) Hud.I.Toast(why);
        }

        /// Etiketler kapalı masaların üstünde durur.
        bool lastDay, layerShown = true;
        Vector3 lastCamPos; Quaternion lastCamRot; float lastCamOrtho; int lastMarkedVer = -1;
        readonly List<Label> markLabels = new();

        void Place()
        {
            if (Game.I != G) { layer.RemoveFromHierarchy(); return; }
            var cam = IsoCamera.I ? IsoCamera.I.cam : null; var world = World.I;
            bool day = G.Phase == Phase.Day && cam && world && layer.panel != null;
            if (!day)
            {
                if (layerShown) { layerShown = false; layer.style.display = DisplayStyle.None; }
                lastDay = false;
                return;
            }
            if (!layerShown) { layerShown = true; layer.style.display = DisplayStyle.Flex; }
            if (seen != world.NavVersion) { seen = world.NavVersion; marked = Unreachable(); }
            if (marked.Count == 0 && !lastDay && lastMarkedVer == seen) return;
            var tr = cam.transform;
            if (lastDay && lastMarkedVer == seen && tr.position == lastCamPos && tr.rotation == lastCamRot && cam.orthographicSize == lastCamOrtho) return;
            lastDay = true; lastMarkedVer = seen; lastCamPos = tr.position; lastCamRot = tr.rotation; lastCamOrtho = cam.orthographicSize;

            while (layer.childCount < marked.Count)
            {
                var lbl = Hud.Text("", "tw-text");
                TycoonHud.Box("tw-mark", layer).Add(lbl);
                markLabels.Add(lbl);
            }
            for (int i = 0; i < layer.childCount; i++)
            {
                var mark = layer[i]; bool on = i < marked.Count && world.items.ContainsKey(marked[i].id);
                var wantDisp = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (mark.style.display != wantDisp) mark.style.display = wantDisp;
                if (!on) continue;
                var item = world.items[marked[i].id];
                string why = Warning(marked[i]);
                if (markLabels[i].text != why) markLabels[i].text = why;
                var screen = cam.WorldToScreenPoint(item.transform.position + Vector3.up * (item.built.height * item.data.scale + .35f));
                var at = RuntimePanelUtils.ScreenToPanel(layer.panel, new Vector2(screen.x, Screen.height - screen.y)); mark.style.left = at.x; mark.style.top = at.y;
            }
        }

        // ---------- deneme ----------
        /// Kapının önünü şerit bariyerle çevirir: içeri giren hiçbir masaya ulaşamaz. Geri al ile kalkar.
        public void FenceEntrance()
        {
            float x = HallPlan.DoorX(World.I.data);
            foreach (var (dx, z, rot, len) in new[] { (1f, 0f, 90f, 2.5f), (.5f, 1.2f, 0f, 1f), (.5f, -1.2f, 0f, 1f) })
            {
                var d = Catalog.Get("rope").NewData(); (d.x, d.z, d.rot, d.len) = (x + dx, z, rot, len); World.I.Add(d);
            }
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Fence in the entrance", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } FenceEntrance(); });
            m.Button("Remove the game tables", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } foreach (var d in World.I.data.items.FindAll(IsGame)) World.I.Remove(d.id); });
        }
    }
}
