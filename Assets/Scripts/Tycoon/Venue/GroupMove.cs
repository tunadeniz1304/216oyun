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
        public bool GroupActive => boxing || GroupCount > 0;
        bool CanGroup => GameMode.HouseEdge && GameMode.Building && mode == Mode.Idle && !Tycoon.Decorating.On;

        static bool OtherKey(Keyboard kb)
        {
            foreach (var key in kb.allKeys) if (key != kb.deleteKey && key.wasPressedThisFrame) return true;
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
            group.Clear(); targets.Clear(); footprints.Clear();
            boxing = asking = false;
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
                        foreach (var p in W.items.Values)
                            if (!p.def.wall && rect.Contains((Vector2)Cam.WorldToScreenPoint(p.transform.position))) inside.Add(p);
                        SelectGroup(inside);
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
            asking = false;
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
            var ids = new HashSet<int>();
            foreach (var p in group) if (!Tycoon.Trophies.Is(p.data.type)) ids.Add(p.data.id);
            // Kupayı taşıyan bölme de kalsın. Öteki asılı eşyalar bölmeyle satılır.
            foreach (var d in W.data.items) if (Tycoon.Trophies.Is(d.type)) ids.Remove(d.host);
            foreach (var d in W.data.items) if (ids.Contains(d.host) && Catalog.Get(d.type).wall) ids.Add(d.id);
            if (ids.Count == 0) return RefuseGroup(Tycoon.Trophies.Stays);
            var remaining = new LayoutData { items = W.data.items.FindAll(d => !ids.Contains(d.id)) };
            int total = 0;
            foreach (var d in W.data.items)
            {
                if (!ids.Contains(d.id)) continue;
                if (Tycoon.TableWarnings.WhyNotDelete(d, remaining) is { } why) return RefuseGroup(why);
                if (Tycoon.HouseEdge.Of(d.type) != null && !remaining.items.Exists(i => Tycoon.HouseEdge.Of(i.type) != null))
                    return RefuseGroup(Tycoon.TableWarnings.LastGame);
                total += Tycoon.Costs.SalePrice(d);
            }
            if (!asking)
            {
                asking = true;
                if (Hud.I) Hud.I.Toast($"Sell {ids.Count} {(ids.Count == 1 ? "item" : "items")} for {Lang.Money(total)}? Press Delete again.", true);
                return false;
            }
            Select(null);
            W.RemoveAll(ids);
            Sfx.Play("remove");
            return true;
        }
    }
}
