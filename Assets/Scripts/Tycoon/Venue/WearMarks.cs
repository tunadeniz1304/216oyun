using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Salondaki işaretler: bozuk eşyanın üstünde küçük kırmızı anahtar, gündüz bozulmak üzere olanda sarısı (tıklanınca eşya seçilir),
    /// süren bina olaylarının ikonunda ne olduğu ve bedeli. İkonun kendisini EventView çizer. Kural yazmaz, yalnız gösterir.
    [DefaultExecutionOrder(66)]
    public class WearMarks : MonoBehaviour
    {
        Game game; Wear wear; Events events;
        VisualElement layer;
        readonly Dictionary<int, VisualElement> marks = new();
        readonly Dictionary<Live, Label> tags = new();
        readonly HashSet<int> live = new();
        readonly List<int> goneItems = new();
        readonly List<Live> goneLives = new();
        float nextText, nextMarks; // yazılar her karede değil, saniyede dört kere yenilenir: bedel teknisyenin yolunu sorar
        bool lastShow;

        public static void Attach(TycoonHud hud, Wear wear, Game game)
        {
            var view = new GameObject("WearMarks").AddComponent<WearMarks>();
            view.wear = wear;
            view.game = game;
            view.events = game.Find<Events>();
            view.Build(hud.GetComponent<UIDocument>().rootVisualElement);
        }

        void Build(VisualElement root)
        {
            layer = TycoonHud.Box("root", null);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Wear"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            root.Insert(0, layer); // bütün panellerin altında
        }

        void OnDestroy() => wear?.Look.Clear();

        void LateUpdate()
        {
            if (Game.I != game)
            {
                wear.Look.Clear();
                layer.RemoveFromHierarchy();
                Destroy(gameObject);
                return;
            }
            bool home = game.Venue != null && World.I && World.I.data == game.Venue.hall;
            if (home && !game.OnBoat) wear.Look.Apply(World.I, wear.Level);
            else wear.Look.Clear();
            bool show = home && !GameMode.FullScreen && !VenueIntro.Playing;
            if (show != lastShow) { lastShow = show; layer.style.display = show ? DisplayStyle.Flex : DisplayStyle.None; }
            if (!show) return;
            Tags();
            Marks();
        }

        void Put(VisualElement e, Vector3 at)
        {
            var view = IsoCamera.I.cam.WorldToViewportPoint(at);
            var size = layer.layout.size;
            e.style.left = view.x * size.x;
            e.style.top = (1 - view.y) * size.y;
        }
        static Vector3 Top(PlacedItem p) => p.transform.position + Vector3.up * (p.built.height * p.data.scale + .5f);

        // ---------- süren olaylar ----------
        void Tags()
        {
            live.Clear();
            goneLives.Clear();
            bool write = Time.unscaledTime >= nextText;
            if (write) nextText = Time.unscaledTime + .25f;
            foreach (var e in tags.Keys) goneLives.Add(e);
            if (events != null)
                foreach (var e in events.Lives)
                {
                    if (e.what is not (WearEvent or PipeEvent)) continue;
                    live.Add(e.item);
                    goneLives.Remove(e);
                    if (!tags.TryGetValue(e, out var tag))
                    {
                        tags[e] = tag = Hud.Text("", "wear-tag");
                        TycoonHud.Box("wear-anchor", layer).Add(tag);
                    }
                    if (write || tag.text == "") tag.text = Say(e);
                    Put(tag.parent, World.I.items.TryGetValue(e.item, out var p) && p ? Top(p) : e.At + Vector3.up * e.what.IconHeight);
                }
            foreach (var e in goneLives)
            {
                tags[e].parent.RemoveFromHierarchy();
                tags.Remove(e);
            }
        }

        string Say(Live e)
        {
            string name = e.item != 0 ? ItemNames.InText(game.Venue.hall.items.Find(i => i.id == e.item) ?? World.I.items[e.item].data) : RoomDefs.Of(game.Find<Building>()?.Flooded ?? RoomKind.Hall).name;
            name = char.ToUpperInvariant(name[0]) + name[1..];
            if (e.helper) return $"{name}: technician on it";
            int cost = e.what.Cost(e);
            return cost > 0 ? $"{name}: {Lang.Money(cost)}" : name;
        }

        // ---------- bozuk duran ve bozulmak üzere olan eşya ----------
        void Marks()
        {
            bool day = game.Phase == Phase.Day;
            if (Time.unscaledTime >= nextMarks)
            {
                nextMarks = Time.unscaledTime + .2f;
                goneItems.Clear();
                foreach (int id in marks.Keys) goneItems.Add(id);
                foreach (var d in game.Venue.hall.items)
                {
                    bool broken = Wear.IsBroken(d);
                    if (!broken && !(day && Wear.Durability(d) < WearNumbers.BreaksUnder) || live.Contains(d.id) || !World.I.items.TryGetValue(d.id, out var p) || !p) continue;
                    goneItems.Remove(d.id);
                    if (!marks.TryGetValue(d.id, out var mark)) marks[d.id] = mark = NewMark(d.id);
                    bool wasWorn = mark.ClassListContains("worn");
                    mark.EnableInClassList("worn", !broken);
                    mark.EnableInClassList("pin-danger", broken);
                    mark.EnableInClassList("pin-work", !broken);
                    if (wasWorn != !broken) mark.MarkDirtyRepaint();
                    mark.pickingMode = day ? PickingMode.Position : PickingMode.Ignore; // gece tamir edilmez
                }
                foreach (int id in goneItems)
                {
                    marks[id].parent.RemoveFromHierarchy();
                    marks.Remove(id);
                }
            }
            if (marks.Count == 0) return;
            float ortho = IsoCamera.I && IsoCamera.I.cam ? IsoCamera.I.cam.orthographicSize : 8.2f;
            foreach (var (id, mark) in marks)
            {
                if (!World.I.items.TryGetValue(id, out var p) || !p) continue;
                bool broken = !mark.ClassListContains("worn");
                float sc = FloorSigns.WearScaleFor(broken, ortho);
                mark.parent.style.scale = new Scale(new Vector2(sc, sc));
                Put(mark.parent, Top(p));
            }
        }

        VisualElement NewMark(int id)
        {
            var mark = TycoonHud.Box("wear-mark", TycoonHud.Box("wear-anchor", layer), true);
            mark.Add(new Icon(Ico.Wrench, 24));
            mark.generateVisualContent += c => FloorSigns.DrawWearFrame(c, mark.contentRect, !mark.ClassListContains("worn"));
            mark.RegisterCallback<ClickEvent>(_ =>
            {
                if (!GameMode.Building || !World.I.items.TryGetValue(id, out var p)) return;
                Sfx.Play("click");
                BuildController.I.Cancel();
                BuildController.I.Select(p);
            });
            return mark;
        }
    }
}
