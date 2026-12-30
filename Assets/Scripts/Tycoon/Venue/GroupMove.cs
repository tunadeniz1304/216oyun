using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Casino
{
    public partial class BuildController
    {
        readonly List<PlacedItem> group = new();
        readonly List<Marker> groupMarks = new();
        readonly List<ItemData> targets = new();
        readonly Dictionary<int, Obb> footprints = new();
        bool boxing, dragGroup, asking;
        int turns;
        float grabHeight;
        Vector3 start;
        Vector2 previewOffset;
        int previewTurns, previewVersion;
        public int GroupCount => group.Count;
        public IReadOnlyList<PlacedItem> Group => group;
        /// Duvara asılanlar duvar boyunca kayar, yerdekilerle birlikte seçilmez (#1238). Kutunun içinde kaldıysa ipucu söyler.
        public const string WallAlone = "Move wall items one by one";
        public bool WallLeft { get; private set; }
        public bool GroupDragged => dragGroup;
        public bool GroupActive => boxing || GroupCount > 0;
        bool CanGroup => GameMode.HouseEdge && GameMode.Building && mode == Mode.Idle && !Tycoon.Decorating.On;

        bool OtherKey(Keyboard kb)
        {
            // yedek satış tuşu (Backspace) yalnız tek eşyada satar, orada ikinci basışı da sayılır
            foreach (var key in kb.allKeys) if (key.wasPressedThisFrame && !Tycoon.Keymap.Is(Tycoon.KeyAct.Sell, 0, key.keyCode) && !(GroupCount == 0 && Tycoon.Keymap.Is(Tycoon.KeyAct.Sell, 1, key.keyCode))) return true;
            return false;
        }

        public void SelectGroup(IEnumerable<PlacedItem> items)
        {
            if (!CanGroup) return;
            Select(null);
            press = null;
            foreach (var p in items) if (p && !p.def.wall && !group.Contains(p)) group.Add(p);
            if (GroupCount == 1) Select(group[0]);
            else if (GroupCount > 1) SelectionChanged?.Invoke();
        }

        void ClearGroup()
        {
            if (!GroupActive) return;
            if (boxing && Hud.I) Hud.I.SelectionBox(null);
            if (dragGroup) Restore();
            foreach (var m in groupMarks) m.Hide();
            DropCopy();
            group.Clear(); targets.Clear(); footprints.Clear();
            boxing = asking = WallLeft = false;
            press = null;
            problem = null;
        }

        void Restore()
        {
            foreach (var p in group) if (p) p.data = Home(p.data);
            W.Repose();
            dragGroup = false;
            turns = 0;
        }

        void MarkGroup()
        {
            for (int i = 0; i < GroupCount; i++)
            {
                if (i == groupMarks.Count)
                {
                    var m = new GameObject("GroupMarker").AddComponent<Marker>();
                    m.transform.SetParent(transform, false);
                    groupMarks.Add(m);
                }
                groupMarks[i].Show(group[i], !dragGroup ? Sel : problem == null ? Ok : Bad, dragGroup ? .28f : .1f);
            }
        }

        bool GroupInput(Mouse m, bool ui, Vector2 mp, Ray ray, PlacedItem over)
        {
            var left = m.leftButton;
            if (left.wasPressedThisFrame && !ui && !IsoCamera.I.Dragging)
            {
                if (over && !group.Contains(over)) return false;
                if (!over) { Select(null); boxing = true; }
                pressAt = mp;
                press = over;
                if (press) { grabHeight = press.transform.position.y; Ground(ray, grabHeight, out start); }
            }
            if (!GroupActive) return false;
            mark.Hide(); hoverMark.Hide();
            bool moved = (mp - pressAt).sqrMagnitude > 90;
            if (boxing)
            {
                var a = Vector2.Min(mp, pressAt); var b = Vector2.Max(mp, pressAt);
                var rect = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
                if (left.isPressed) Hud.I.SelectionBox(moved ? rect : (Rect?)null);
                else
                {
                    ClearGroup();
                    if (moved)
                    {
                        var inside = new List<PlacedItem>();
                        bool wall = false;
                        foreach (var p in W.items.Values)
                        {
                            if (!rect.Contains((Vector2)Cam.WorldToScreenPoint(p.transform.position))) continue;
                            if (p.def.wall) wall = true; else inside.Add(p);
                        }
                        SelectGroup(inside);
                        WallLeft = wall && GroupCount > 0;
                        if (wall && inside.Count == 0 && Hud.I) Hud.I.Toast(WallAlone, true);
                    }
                }
                return true;
            }
            if (press && !dragGroup && moved) { dragGroup = true; previewVersion = -1; Sfx.Play("lift"); }
            if (dragGroup && Ground(ray, grabHeight, out var point))
            {
                var delta = point - start;
                var offset = new Vector2(delta.x, delta.z);
                if (left.isPressed)
                {
                    offset = GroupOffset(offset);
                    if (previewVersion != W.NavVersion || previewOffset != offset || previewTurns != turns)
                    {
                        previewVersion = W.NavVersion; previewOffset = offset; previewTurns = turns;
                        Prepare(offset, turns);
                        // Önce bütün taşıyıcılar, sonra sahne yüksekliği ve duvar süsleri.
                        for (int i = 0; i < GroupCount; i++) group[i].data = targets[i];
                        W.Repose();
                    }
                }
                else
                {
                    int rotation = turns;
                    Restore();
                    press = null;
                    TransformGroup(offset, rotation);
                }
            }
            else if (press && !left.isPressed) Select(press);
            MarkGroup();
            return true;
        }

        public bool MoveGroup(Vector2 offset) => TransformGroup(offset, 0);
        public bool RotateGroup(int dir)
        {
            if (dragGroup) { turns += dir; return true; }
            return TransformGroup(Vector2.zero, dir);
        }

        Vector2 GroupOffset(Vector2 offset) => snap
            ? new Vector2(Mathf.Round(offset.x / SnapStep), Mathf.Round(offset.y / SnapStep)) * SnapStep : offset;

        void Prepare(Vector2 offset, int rotation)
        {
            asking = false; DropCopy();
            targets.Clear(); footprints.Clear();
            Vector2 center = default;
            foreach (var p in group)
            {
                var d = Home(p.data).Clone();
                targets.Add(d);
                center += new Vector2(d.x, d.z);
            }
            center /= GroupCount;
            for (int i = 0; i < GroupCount; i++)
            {
                var d = targets[i];
                if (rotation % 4 != 0)
                {
                    var v = new Vector2(d.x, d.z) - center;
                    for (int k = 0; k < (rotation % 4 + 4) % 4; k++) v = new Vector2(v.y, -v.x);
                    d.x = center.x + v.x; d.z = center.y + v.y;
                    d.rot = Mathf.Repeat(d.rot + rotation * 90, 360);
                }
                d.x += offset.x; d.z += offset.y;
                footprints[d.id] = PlacedItem.FootprintOf(d, group[i].built);
            }
            foreach (var d in targets)
                if ((problem = Tycoon.FirstNight.WhyNot(Home(d), d)) != null || !W.CanPlace(d, out problem, destinations: footprints)) return;
        }

        bool RefuseGroup(string why)
        {
            Sfx.Play("no");
            if (Hud.I) Hud.I.Toast(why);
            problem = null; asking = false;
            return false;
        }

        bool TransformGroup(Vector2 offset, int rotation)
        {
            if (!CanGroup || GroupCount < 2 || dragGroup) return false;
            Prepare(GroupOffset(offset), rotation);
            if (problem != null) return RefuseGroup(problem);
            if (!targets.Exists(d => !d.Same(Home(d)))) return true;
            W.ReplaceAll(targets);
            Sfx.Play(rotation == 0 ? "place" : "turn");
            return true;
        }

        public bool SellGroup()
        {
            if (!CanGroup || GroupCount < 2 || dragGroup) return false;
            DropCopy();
            var ids = new HashSet<int>();
            foreach (var p in group) if (!Tycoon.Trophies.Is(p.data.type)) ids.Add(p.data.id);
            return Sell(ids);
        }

        /// Seçilenler birlikte kutuya girer (#1160): tek geri alma adımı. Kutuya giremeyen (kupa, son çalışan oyun) yerinde kalır, nedeni yazar.
        public bool BoxGroup()
        {
            if (!CanGroup || GroupCount < 2 || dragGroup) return false;
            var left = new LayoutData { items = new List<ItemData>(W.data.items) };
            var ids = new HashSet<int>();
            string stays = null;
            foreach (var p in group)
            {
                int id = p.data.id;
                if (Tycoon.Storage.WhyNot(p.data, left) is { } why) { stays = why; continue; }
                ids.Add(id);
                left.items.RemoveAll(i => i.id == id || i.host == id && Catalog.Get(i.type).wall);
            }
            if (ids.Count == 0) return RefuseGroup(stays);
            Select(null);
            W.PutInBox(ids);
            Sfx.Play("remove");
            if (Hud.I) Hud.I.Toast($"{(ids.Count == 1 ? "1 item is" : ids.Count + " items are")} in the box. {stays ?? "Undo: Ctrl+Z"}", true);
            return true;
        }

        /// Tek eşya da grup gibi ikinci basışta satılır (#731). Eski modlarda tek basış yeter.
        bool SellSelected() => Sell(new HashSet<int> { selected.data.id });

        int askedStamp; // sorudan sonra salon değiştiyse yeniden sorulur
        /// Satış sorusu açık mı: bir sonraki basış satar (#830, karttaki düğme).
        public bool SellAsked => asking && askedStamp == W.UndoStamp;
        bool Sell(HashSet<int> ids)
        {
            bool many = GroupCount > 0;
            // Kupayı taşıyan bölme de kalsın. Öteki asılı eşyalar bölmeyle satılır.
            foreach (var d in W.data.items) if (Tycoon.Trophies.Is(d.type)) ids.Remove(d.host);
            foreach (var d in W.data.items) if (ids.Contains(d.host) && Catalog.Get(d.type).wall) ids.Add(d.id);
            if (ids.Count == 0) return RefuseGroup(Tycoon.Trophies.Stays);
            var remaining = new LayoutData { items = W.data.items.FindAll(d => !ids.Contains(d.id)) };
            int total = 0;
            string name = null;
            foreach (var d in W.data.items)
            {
                if (!ids.Contains(d.id)) continue;
                if (Tycoon.TableWarnings.WhyNotDelete(d, remaining) is { } why) return RefuseGroup(why);
                if (many && Tycoon.HouseEdge.Of(d.type) != null && !remaining.items.Exists(i => Tycoon.HouseEdge.Of(i.type) != null))
                    return RefuseGroup(Tycoon.TableWarnings.LastGame);
                total += Tycoon.Costs.SalePrice(d);
                name = Lang.T(Catalog.Get(d.type).name);
            }
            string what = ids.Count == 1 ? name : $"{ids.Count} items";
            if (!asking || askedStamp != W.UndoStamp)
            {
                asking = true;
                askedStamp = W.UndoStamp;
                if (Hud.I) Hud.I.Toast($"Sell {what} for {Lang.Money(total)}? Press Delete again.", true);
                return false;
            }
            Select(null);
            W.RemoveAll(ids);
            Sfx.Play("remove");
            if (Hud.I) Hud.I.Toast($"Sold {what} for {Lang.Money(total)}. Undo: Ctrl+Z", true);
            return true;
        }

        // ---------- grubu kopyalama (#731) ----------
        List<ItemData> copy; // salona girmeyi bekleyen kopya; ilk copyFloor tanesi yerde durur, kalanı bölmelerde asılıdır
        int copyFloor, copyNext, copyStamp;
        readonly List<PlacedItem> copyGhosts = new();
        readonly List<Marker> copyMarks = new();
        public bool CopyAsked => copy != null && copyStamp == W.UndoStamp;
        public float CopyCost { get; private set; }
        public int CopyCount => copy?.Count ?? 0;

        /// Seçili düzenin aynısını en yakın boş yerde hayalet olarak gösterir ve bedelini söyler (#1160). Para PlaceCopy'de ödenir.
        /// Bölmede asılı olanlar da gelir. Kupalar kopyalanmaz.
        public bool CopyGroup()
        {
            if (!CanGroup || GroupCount < 2 || dragGroup) return false;
            asking = false; DropCopy();
            var from = new List<PlacedItem>();
            foreach (var p in group) if (!Tycoon.Trophies.Is(p.data.type) && p.data.type != Tycoon.CarStand.Type && Tycoon.ItemShop.WhyNoCopy(p.data) == null) from.Add(p);
            if (from.Count == 0) return RefuseGroup(group.Find(p => Tycoon.ItemShop.WhyNoCopy(p.data) != null) ? Tycoon.ItemShop.NotSoldHere : Tycoon.Trophies.Only);

            // Numaralar salonunkilerin devamıdır: hem yer ararken hem salona girerken aynı kalırlar.
            int id = W.data.nextId;
            var ids = new Dictionary<int, int>();
            var floor = new List<ItemData>();
            var hung = new List<ItemData>();
            foreach (var p in from)
            {
                if (!W.CanPlace(p.data, out var why, false)) return RefuseGroup(why); // üst üste binen düzen çoğaltılmaz
                floor.Add(Fresh(p.data, ids[p.data.id] = id++));
            }
            foreach (var d in W.data.items)
            {
                if (!ids.TryGetValue(d.host, out int host) || !Catalog.Get(d.type).wall || Tycoon.Trophies.Is(d.type)) continue;
                var n = Fresh(d, id++);
                n.host = host;
                hung.Add(n);
            }
            var all = new List<ItemData>(floor);
            all.AddRange(hung);
            float cost = 0;
            foreach (var d in all)
            {
                if (Tycoon.FirstNight.WhyNot(null, d) is { } later) return RefuseGroup(later);
                cost += Economy.Worth(d);
            }
            if (cost > GameMode.Cash) return RefuseGroup($"{Lang.Money(Mathf.Ceil(cost - GameMode.Cash))} short");
            if (FreeOffset(floor, from) is not { } at) return RefuseGroup("No room for a copy");
            foreach (var d in floor) { d.x += at.x; d.z += at.y; }

            (copy, copyFloor, copyNext, copyStamp, CopyCost) = (all, floor.Count, id, W.UndoStamp, cost);
            foreach (var d in floor)
            {
                var g = new GameObject("CopyGhost").AddComponent<PlacedItem>();
                var (pos, rot) = W.Pose(d);
                g.Set(d, pos, rot, false);
                g.SetPickable(false);
                int k = copyGhosts.Count;
                copyGhosts.Add(g);
                if (!Application.isPlaying) continue; // testlerde işaretçi kurulmaz
                if (k == copyMarks.Count) { var m = new GameObject("CopyMarker").AddComponent<Marker>(); m.transform.SetParent(transform, false); copyMarks.Add(m); }
                copyMarks[k].Show(g, Ok, .28f);
            }
            Sfx.Play("lift");
            return true;
        }

        /// Gösterilen kopya kurulur: bedeli bir kerede ödenir, tek adımda geri alınır, kopya seçili kalır.
        public bool PlaceCopy()
        {
            if (!CanGroup || !CopyAsked) { DropCopy(); return false; }
            if (CopyCost > GameMode.Cash) { string low = $"{Lang.Money(Mathf.Ceil(CopyCost - GameMode.Cash))} short"; DropCopy(); return RefuseGroup(low); }
            var (all, floor, next, cost) = (copy, copyFloor, copyNext, CopyCost);
            Select(null); // hayaletler de kalkar
            W.Remember();
            W.data.items.AddRange(all);
            W.data.nextId = next;
            W.Apply(W.data, true);
            var placed = new List<PlacedItem>();
            for (int i = 0; i < floor; i++) placed.Add(W.items[all[i].id]);
            SelectGroup(placed);
            Sfx.Play("place");
            if (Hud.I) Hud.I.Toast($"Copied {(all.Count == 1 ? "1 item" : all.Count + " items")} for {Lang.Money(cost)}. Undo: Ctrl+Z", true);
            return true;
        }

        public void DropCopy()
        {
            copy = null; CopyCost = 0;
            foreach (var m in copyMarks) if (m) m.Hide();
            foreach (var g in copyGhosts) if (g) { if (Application.isPlaying) Destroy(g.gameObject); else DestroyImmediate(g.gameObject); }
            copyGhosts.Clear();
        }

        /// Kopya beklerken sol tık kurar, sağ tık vazgeçer. Sağ tuşla sürüklemek yine kamerayı oynatır.
        void CopyInput(Mouse m, bool ui, Vector2 mp)
        {
            if (m.rightButton.wasPressedThisFrame) rightAt = mp;
            if (m.rightButton.wasReleasedThisFrame && (mp - rightAt).sqrMagnitude < 64) DropCopy();
            else if (m.leftButton.wasPressedThisFrame && !ui) PlaceCopy();
        }

        /// Dükkândan yeni alınmış hâli.
        static ItemData Fresh(ItemData d, int id)
        {
            var n = d.Clone();
            n.id = id;
            n.book = n.basis = n.paid = 0;
            n.rig = false;
            n.wear = 0;
            n.broken = false;
            return n;
        }

        /// Hepsinin birden sığdığı en yakın kayma. Yoksa null.
        static Vector2? FreeOffset(List<ItemData> floor, List<PlacedItem> from)
        {
            var hall = HallPlan.All(W.data);
            int nx = Mathf.CeilToInt(hall.width / SnapStep), nz = Mathf.CeilToInt(hall.height / SnapStep);
            var steps = new List<Vector2Int>();
            for (int x = -nx; x <= nx; x++) for (int z = -nz; z <= nz; z++) if (x != 0 || z != 0) steps.Add(new Vector2Int(x, z));
            // eşit uzaklıkta sıra hep aynı olsun
            steps.Sort((a, b) => a.sqrMagnitude != b.sqrMagnitude ? a.sqrMagnitude.CompareTo(b.sqrMagnitude) : a.x != b.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
            var feet = new Obb[floor.Count];
            for (int i = 0; i < feet.Length; i++) feet[i] = PlacedItem.FootprintOf(floor[i], from[i].built);
            var spots = new Dictionary<int, Obb>();
            foreach (var step in steps)
            {
                var move = (Vector2)step * SnapStep;
                bool fits = true;
                for (int i = 0; fits && i < feet.Length; i++)
                {
                    var foot = feet[i];
                    foot.c += move;
                    if (!hall.Contains(foot.c)) { fits = false; break; }
                    spots[floor[i].id] = foot;
                    fits = W.CanPlace(floor[i], out _, destinations: spots);
                }
                if (fits) return move;
            }
            return null;
        }
    }
}
