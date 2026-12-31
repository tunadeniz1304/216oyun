using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Casino
{
    /// Salonun tek gerçek kaynağı: yerleşim verisi, kurallar, geri alma ve kaydetme.
    public class World : MonoBehaviour
    {
        public static World I;
        public LayoutData data = new();
        public readonly Dictionary<int, PlacedItem> items = new();
        readonly List<PlacedItem> stages = new();
        public readonly NavGrid nav = new();
        public RoomView room;
        public event Action Changed;
        public int NavVersion { get; private set; }
        public bool WallsDown { get; private set; }

        readonly List<string> undo = new(), redo = new();
        float dirtyAt = -1;
        public static string SavePath => GameMode.OldSave("salon.json");
        public void ClearUndo() { UndoStamp++; undo.Clear(); redo.Clear(); Changed?.Invoke(); }
        /// Serbest moddaki salonu yükler.
        public void LoadFree() { LayoutData d = null; if (File.Exists(SavePath)) { try { d = JsonUtility.FromJson<LayoutData>(File.ReadAllText(SavePath)); } catch (Exception e) { Debug.LogWarning("Kayıt okunamadı, örnek salon açılıyor: " + e.Message); } } ClearUndo(); Apply(d ?? SampleHall.Make(), false); dirtyAt = -1; }

        public const float DoorWidth = 1.8f, WallH = 2.9f;
        public const int DoorWall = 3;

        void Awake() { I = this; room = new GameObject("Room").AddComponent<RoomView>(); room.transform.SetParent(transform); }
        void Start()
        {
            LoadFree();
        }
        void Update() { Tycoon.RoomCamera.Keep(this); Sim.Clock += Sim.Dt; if (dirtyAt >= 0 && Time.unscaledTime - dirtyAt > 1.5f) Save(); }
        void OnApplicationQuit() { if (dirtyAt >= 0) Save(); }

        public void Save() { dirtyAt = -1; if (GameMode.HouseEdge) { Tycoon.Game.I.Save(); return; } if (Story.On) { Story.I.Save(); return; } try { File.WriteAllText(SavePath, JsonUtility.ToJson(data, true)); WebGLFiles.Sync(); } catch (Exception e) { Debug.LogWarning("Kaydedilemedi: " + e.Message); } }

        // ---------- geri alma ----------
        public bool CanUndo => undo.Count > 0; public bool CanRedo => redo.Count > 0;
        string Snap() => JsonUtility.ToJson(data);
        /// Geri alma listesi her değiştiğinde artar: hızlı ayarlar araya başka hamle girince yeni adım açar (BuildController.RememberFor, #638).
        public int UndoStamp { get; private set; }
        /// Değişiklikten önce çağrılır.
        public void Remember() { UndoStamp++; undo.Add(Snap()); if (undo.Count > 100) undo.RemoveAt(0); redo.Clear(); }
        public bool Undo() { if (!CanUndo) return false; UndoStamp++; redo.Add(Snap()); var s = undo[^1]; undo.RemoveAt(undo.Count - 1); Apply(JsonUtility.FromJson<LayoutData>(s), true); return true; }
        public bool Redo() { if (!CanRedo) return false; UndoStamp++; undo.Add(Snap()); var s = redo[^1]; redo.RemoveAt(redo.Count - 1); Apply(JsonUtility.FromJson<LayoutData>(s), true); return true; }

        // ---------- uygulama ----------
        public void Apply(LayoutData d, bool animate)
        {
            Tycoon.Litter.Clear(); // başka salon açılınca yerdeki çöp kalmasın
            Show(d, animate);
        }
        /// Yalnız kurar; rakibin salonu (RivalHall) bizim yerdeki çöpe dokunmasın diye ayrı.
        internal void Show(LayoutData d, bool animate)
        {
            data = d; d.items.RemoveAll(i => Catalog.Get(i.type) == null); d.box.RemoveAll(i => Catalog.Get(i.type) == null);
            var keep = new HashSet<int>(); foreach (var i in d.items) keep.Add(i.id);
            var gone = new List<int>(); foreach (var id in items.Keys) if (!keep.Contains(id)) gone.Add(id);
            foreach (var id in gone) DestroyItem(id);
            room.Build(d);
            if (stages.Count > 0) stages.RemoveAll(s => !s || !items.ContainsKey(s.data.id));
            foreach (var i in d.items) if (!Catalog.Get(i.type).wall) Place(i, animate);
            foreach (var i in d.items) if (Catalog.Get(i.type).wall) Place(i, animate);
            Commit();
        }

        void Commit(bool navDirty = true)
        {
            // sahne üstündekilerin yüksekliği ve bölmelere bağlı süsler tazelenir
            Repose();
            if (navDirty)
            {
                CheckSeats();
                nav.Rebuild(HallPlan.All(data), Blocks(), HallPlan.Shut(data)); if (data.rooms.Count > 0) PinSeats(); NavVersion++;
            }
            dirtyAt = Time.unscaledTime; Changed?.Invoke();
        }
        public void Repose() { foreach (var p in items.Values) { var (pos, rot) = Pose(p.data); p.Set(p.data, pos, rot, false); } RefreshWalls(); }
        IEnumerable<Obb> Blocks() { foreach (var p in items.Values) foreach (var b in p.NavBlocks()) yield return b; foreach (var b in HallPlan.Blocks(data)) yield return b; }
        void PinSeats() { foreach (var p in items.Values) { var home = HallPlan.At(data, new Vector2(p.data.x, p.data.z)); foreach (var s in p.seats) { var at = s.Pos; nav.Pin(new Vector2(at.x, at.z), home); nav.Pin(s.Behind, home); } } }

        /// Başka bir eşyanın gövdesine düşen ya da başka bir eşyanın koltuğuyla çakışan misafir koltuklarını kapatır; yalnız salon değişince çalışır.
        void CheckSeats()
        {
            const float bodyPad = .05f, seatGapSq = .35f * .35f;
            var bodies = new List<(PlacedItem item, Obb box)>();
            var order = new List<PlacedItem>(items.Values);
            order.Sort((a, b) => a.data.id.CompareTo(b.data.id));
            foreach (var p in order)
            {
                foreach (var s in p.seats) s.blocked = false;
                if (p.def.wall || p.def.flat) continue;
                foreach (var b in p.NavBlocks()) bodies.Add((p, b));
            }
            var taken = new List<(PlacedItem item, Vector2 pos)>();
            foreach (var p in order)
                foreach (var s in p.seats)
                {
                    if (s.IsStaff) continue;
                    var w = s.Pos; var pos = new Vector2(w.x, w.z);
                    bool bad = false;
                    for (int i = 0; i < bodies.Count && !bad; i++) if (bodies[i].item != p && bodies[i].box.Contains(pos, bodyPad)) bad = true;
                    for (int i = 0; i < taken.Count && !bad; i++) if (taken[i].item != p && (taken[i].pos - pos).sqrMagnitude < seatGapSq) bad = true;
                    if (bad) { s.blocked = true; if (s.user) { var u = s.user; s.user = null; u.LoseSeat(); } }
                    else taken.Add((p, pos));
                }
        }

        PlacedItem Place(ItemData i, bool animate)
        {
            bool fresh = !items.TryGetValue(i.id, out var p); var (pos, rot) = Pose(i);
            if (fresh) { p = new GameObject(i.type + "_" + i.id).AddComponent<PlacedItem>(); p.transform.SetParent(transform); items[i.id] = p; }
            p.Set(i, pos, rot, animate); if (i.type == "stage" && !stages.Contains(p)) stages.Add(p); if (fresh && animate) p.Pop(); return p;
        }
        void DestroyItem(int id) { if (!items.TryGetValue(id, out var p)) return; stages.Remove(p); p.ReleaseSeats(); items.Remove(id); if (Application.isPlaying) Destroy(p.gameObject); else DestroyImmediate(p.gameObject); /* testler oyun açılmadan çalışır */ }

        public PlacedItem Add(ItemData d) { Remember(); d = d.Clone(); d.id = data.nextId++; d.book = d.basis = d.paid = 0; d.rig = false; d.wear = 0; d.broken = false; data.items.Add(d); var p = Place(d, true); Commit(); return p; }

        /// Eşyanın yeni hâli. Yıpranması ve bozukluğu salondakinden gelir: çevirmek, taşımak ya da boyamak ne tamir eder ne eskitir.
        public void Replace(ItemData d, bool remember = true)
        {
            int k = data.items.FindIndex(i => i.id == d.id); if (k < 0) return;
            var old = data.items[k];
            bool navDirty = old.type != d.type || old.x != d.x || old.z != d.z || old.rot != d.rot || old.scale != d.scale || old.len != d.len || old.host != d.host || old.u != d.u || old.h != d.h || old.side != d.side;
            if (remember) Remember(); Swap(d, k); Commit(navDirty);
        }
        /// Birçok eşyanın yeni hâli birden: tek geri alma adımı, salon bir kez tazelenir.
        public void ReplaceAll(List<ItemData> all) { Remember(); foreach (var d in all) { int k = data.items.FindIndex(i => i.id == d.id); if (k >= 0) Swap(d, k); } Commit(); }
        void Swap(ItemData d, int k)
        {
            d = d.Clone(); d.wear = data.items[k].wear; d.broken = data.items[k].broken; var rider = Tycoon.StaffHelp.Follow(data, data.items[k], d); data.items[k] = d; Place(d, true); if (rider != null) Place(rider, false);
            if (Catalog.Get(d.type).partition) for (int j = 0; j < data.items.Count; j++) { var c = data.items[j]; if (c.host == d.id && Catalog.Get(c.type).wall) { float lim = d.len * d.scale / 2 - WallHalf(c).x; c.u = lim < 0 ? 0 : Mathf.Clamp(c.u, -lim, lim); } }
        }

        public void Remove(int id)
        {
            Remember(); data.items.RemoveAll(i => i.id == id || (i.host == id && Catalog.Get(i.type).wall)); var gone = new List<int>(); foreach (var k in items.Keys) if (!data.items.Exists(i => i.id == k)) gone.Add(k); foreach (var g in gone) DestroyItem(g); Commit();
        }

        /// Eşya ve üstünde asılı olanlar kutuya girer: tek geri alma adımı.
        public void PutInBox(int id) => PutInBox(new HashSet<int> { id });
        public void PutInBox(HashSet<int> ids)
        {
            var gone = data.items.FindAll(i => ids.Contains(i.id) || ids.Contains(i.host) && Catalog.Get(i.type).wall); if (gone.Count == 0) return;
            Remember(); foreach (var i in gone) { data.items.Remove(i); data.box.Add(i); DestroyItem(i.id); } Commit();
        }
        /// Kutudaki eşya yeni yerine konur; numarası ve yıpranması kutudaki kayıttan gelir. Kutuda yoksa null.
        public PlacedItem TakeFromBox(ItemData d)
        {
            int k = data.box.FindIndex(i => i.id == d.id); if (k < 0) return null;
            Remember(); d = d.Clone(); d.wear = data.box[k].wear; d.broken = data.box[k].broken; data.box.RemoveAt(k); data.items.Add(d); var p = Place(d, true); Commit(); return p;
        }

        /// Kutudaki eşya satılır, salona hiç çıkmaz (#1160).
        public void RemoveFromBox(int id) { int k = data.box.FindIndex(i => i.id == id); if (k < 0) return; Remember(); data.box.RemoveAt(k); Commit(); }

        public void RemoveAll(HashSet<int> ids)
        {
            Remember();
            data.items.RemoveAll(i => ids.Contains(i.id));
            foreach (int id in ids) DestroyItem(id);
            Commit();
        }

        public void SetRoom(RoomData r, bool remember) { if (remember) Remember(); data.room = r; room.Build(data); Commit(); }
        /// Geri alınmayan bir değişiklik (oda, tadilat, tamir, odaların yer değiştirmesi). Aynısı geri alma listesindeki eski hâllere de
        /// işlenir: önceki eşya hamleleri geri alınır, parası ödenen şey yerinde kalır. Yeni binada duramayan eski hâller (fits) listeden atılır.
        public void Extend(Action<LayoutData> add, Predicate<LayoutData> fits = null)
        {
            add(data); redo.Clear();
            for (int i = undo.Count - 1; i >= 0; i--)
            {
                var old = JsonUtility.FromJson<LayoutData>(undo[i]); add(old);
                if (fits == null || fits(old)) undo[i] = JsonUtility.ToJson(old); else undo.RemoveAt(i);
            }
            if (room) room.Build(data);
            foreach (var i in data.items) if (!items.ContainsKey(i.id)) Place(i, true); // odayla gelen eşyalar
            Commit();
        }
        /// Zemin karesi ya da duvar parçası değişir; geri alınabilir.
        public void Decorate(Action<LayoutData> change) { Remember(); change(data); room.Build(data); Commit(false); }
        /// Bina elle değişti (F1 menüsü, galeriler): kabuk baştan kurulur, eşyalar yerinde kalır, geri alma listesi silinir.
        public void Rebuild() { undo.Clear(); redo.Clear(); if (room) room.Build(data); Commit(); }
        public void TouchPeople() { dirtyAt = Time.unscaledTime; }

        /// Mevcut eşyalar dışarıda kalmadan oda en fazla ne kadar küçülebilir?
        public Vector2 MinRoom()
        {
            var m = new Vector2(6, 6);
            foreach (var p in items.Values)
            {
                if (p.def.wall) { if (p.data.host < 0) { float e = 2 * (Mathf.Abs(p.data.u) + WallHalf(p.data).x); if (p.data.host is -1 or -3) m.x = Mathf.Max(m.x, e); else m.y = Mathf.Max(m.y, e); } continue; }
                var o = p.Footprint; var x = o.Extents; m = Vector2.Max(m, new Vector2(2 * (Mathf.Abs(o.c.x) + x.x), 2 * (Mathf.Abs(o.c.y) + x.y)));
            }
            return new Vector2(Mathf.Ceil(m.x - .02f), Mathf.Ceil(m.y - .02f));
        }

        // ---------- konumlar ----------
        /// Duvarın salona düşen parçası. Odaların önündeki parçalar HallPlan.Spans içindedir.
        public float WallLength(int wall) => wall is 0 or 2 ? data.room.w : data.room.d;
        public (Vector3 pos, Quaternion rot) WallFrame(int wall) { float w = data.room.w / 2, d = data.room.d / 2; var p = wall switch { 0 => new Vector3(0, 0, d), 1 => new Vector3(w, 0, 0), 2 => new Vector3(0, 0, -HallPlan.Far(data, 2)), _ => new Vector3(-w, 0, 0) }; return (p, Quaternion.Euler(0, wall * 90, 0)); }

        /// Süsün asıldığı yüzey: iç yüzeyin ortası (zeminde) ve yönü. -z odaya bakar.
        public bool HostFrame(ItemData d, out Vector3 pos, out Quaternion rot, out float length, out float height)
        {
            if (d.host < 0) { int w = -d.host - 1; (pos, rot) = WallFrame(w); pos += rot * Vector3.forward * HallPlan.Off(data, w, d.u); length = WallLength(w); height = WallH; return true; }
            pos = default; rot = Quaternion.identity; length = height = 0; if (!items.TryGetValue(d.host, out var p) || Shapes.IsLow(p.data)) return false;
            rot = Quaternion.Euler(0, p.data.rot + (d.side == 1 ? 180 : 0), 0); pos = new Vector3(p.data.x, 0, p.data.z) + rot * new Vector3(0, 0, -(d.type == "pilaster" ? .06f : .075f) * p.data.scale); length = p.data.len * p.data.scale; height = Shapes.PartitionH * p.data.scale; return true;
        }

        /// Duvarın, u'ya en yakın asılabilen aralığı.
        (float a, float b) Span(ItemData d, float u)
        {
            if (d.host >= 0) { HostFrame(d, out _, out _, out float len, out _); return (-len / 2, len / 2); }
            (float a, float b) best = default; float near = float.MaxValue; foreach (var s in HallPlan.Spans(data, -d.host - 1)) { float gap = Mathf.Max(s.a - u, u - s.b, 0); if (gap < near) { near = gap; best = s; } } return best;
        }
        /// Yarı eni half olan süsü duvarda tutar. Sığmıyorsa ortalar.
        public float ClampU(ItemData d, float u, float half) { var (a, b) = Span(d, u); return b - a < half * 2 ? (a + b) / 2 : Mathf.Clamp(u, a + half, b - half); }
        public bool OnWall(ItemData d, float u, float pad) { var (a, b) = Span(d, u); return u > a - pad && u < b + pad; }

        public (Vector3, Quaternion) Pose(ItemData d)
        {
            if (Catalog.Get(d.type).wall) { if (!HostFrame(d, out var p, out var r, out _, out _)) return (Vector3.zero, Quaternion.identity); return (p + r * new Vector3(d.u, d.h, 0), r * Quaternion.Euler(0, 0, -d.rot)); }
            return (new Vector3(d.x, Elevation(d), d.z), Quaternion.Euler(0, d.rot, 0));
        }

        public float Elevation(ItemData d)
        {
            if (d.type is "stage" or "wall" or "glass" or "arch") return 0; if (d.type == Tycoon.StaffHelp.Shuffler) return Tycoon.StaffHelp.Height(data, d); var p = new Vector2(d.x, d.z);
            for (int i = 0; i < stages.Count; i++) { var s = stages[i]; if (s && s.data.id != d.id && s.Footprint.Contains(p, -.05f)) return .28f * s.data.scale; } return 0;
        }

        // ---------- kurallar ----------
        public static Vector2 WallHalf(ItemData d)
        {
            var b = Catalog.Build(d); float a = d.rot * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(a)), s = Mathf.Abs(Mathf.Sin(a)); var h = b.footS * d.scale / 2; return new Vector2(h.x * c + h.y * s, h.x * s + h.y * c);
        }

        /// Eşyayı bulunduğu odanın sınırına yapıştırır; duvara yaklaştırınca sırtı duvara oturur.
        public void ClampToRoom(ItemData d)
        {
            if (d.type == Tycoon.Service.Door) { Tycoon.RevolvingDoor.Snap(data, d); return; } // girişin içinde durur
            if (d.type == Tycoon.StaffHelp.Shuffler) Tycoon.StaffHelp.Snap(data, d);
            if (Tycoon.WallBacked.Is(d.type)) Tycoon.WallBacked.Lean(this, d);
            var o = PlacedItem.FootprintOf(d, Catalog.Build(d)); var e = o.Extents; var r = HallPlan.At(data, o.c); if (e.x * 2 > r.width || e.y * 2 > r.height) return;
            d.x += Mathf.Clamp(o.c.x, r.xMin + e.x, r.xMax - e.x) - o.c.x; d.z += Mathf.Clamp(o.c.y, r.yMin + e.y, r.yMax - e.y) - o.c.y;
        }

        /// Boyu ya da eğimi değişen eşyayı duvardan içeri alır.
        public void PullIn(ItemData d)
        {
            if (!Catalog.Get(d.type).wall) ClampToRoom(d); else if (HostFrame(d, out _, out _, out _, out float hei)) { var h = WallHalf(d); d.u = ClampU(d, d.u, h.x); d.h = Mathf.Clamp(d.h, h.y, Mathf.Max(h.y, hei - h.y)); }
        }

        /// placing false: eşya zaten salonda, yalnız sığıp sığmadığına bakılır. Odası sonradan satışa çıkan eşya yerinde kalabilir.
        public bool CanPlace(ItemData d, out string why, bool placing = true, Dictionary<int, Obb> destinations = null)
        {
            var def = Catalog.Get(d.type); why = null;
            if (def.wall)
            {
                if (!HostFrame(d, out _, out _, out _, out float hei)) { why = "Bir duvarın üstüne getir"; return false; }
                var h = WallHalf(d); var (a, z) = Span(d, d.u); if (d.u - h.x < a - .01f || d.u + h.x > z + .01f || d.h - h.y < -.01f || d.h + h.y > hei + .01f) { why = "Bu duvara sığmıyor"; return false; }
                if (d.host == -DoorWall - 1 && Mathf.Abs(d.u) < DoorWidth / 2 + .1f + h.x && d.h - h.y < 2.35f) { why = "Kapının önünü kapatıyor"; return false; }
                foreach (var p in items.Values)
                {
                    if (!p.def.wall || p.data.id == d.id || p.data.host != d.host || p.data.side != d.side) continue; var q = WallHalf(p.data);
                    if (Mathf.Abs(p.data.u - d.u) < h.x + q.x - .02f && Mathf.Abs(p.data.h - d.h) < h.y + q.y - .02f) { why = "Başka bir süsle çakışıyor"; return false; }
                }
                return true;
            }
            if (d.type == Tycoon.Service.Door) return Tycoon.RevolvingDoor.Fits(this, d, out why);
            var o = destinations != null && destinations.TryGetValue(d.id, out var target) ? target : PlacedItem.FootprintOf(d, Catalog.Build(d)); var e = o.Extents;
            var r = HallPlan.At(data, o.c); if (o.c.x - e.x < r.xMin - .02f || o.c.x + e.x > r.xMax + .02f || o.c.y - e.y < r.yMin - .02f || o.c.y + e.y > r.yMax + .02f) { why = data.rooms.Count > 0 ? "Buraya sığmıyor" : "Salona sığmıyor"; return false; }
            why = placing ? Tycoon.Rooms.WhyNotHere(d.type, o, d.id) : HallPlan.OnFixture(data, o) ? "Something is already built in there" : null; if (why != null) return false;
            if (placing && Tycoon.WallBacked.Is(d.type) && Tycoon.WallBacked.WhyNot(this, d) is { } wall) { why = wall; return false; }
            // Grup taşınırken öteki üyelerin yalnız yeni yerlerine bakılır.
            Obb Foot(PlacedItem p) => destinations != null && destinations.TryGetValue(p.data.id, out var at) ? at : p.Footprint;
            if (def.flat)
            {
                if (d.type == Tycoon.StaffHelp.Shuffler && placing) return (why = Tycoon.StaffHelp.WhyNot(data, d)) == null;
                // yere serilen ve tavana asılan eşya masalarla çakışmaz; House Edge'de kendi cinsinin üstüne de konmaz
                if (GameMode.HouseEdge && Taken(d.type) is { } taken) foreach (var p in items.Values) if (p.data.id != d.id && Taken(p.data.type) == taken && o.Overlaps(Foot(p), .06f)) { why = taken == "ceilingfan" ? Overlap(p.def) : taken; return false; }
                return true;
            }
            var door = Obb.Of(new Vector2(-data.room.w / 2 + .45f, 0), 0, Vector2.zero, new Vector2(.9f, DoorWidth)); if (o.Overlaps(door, .02f)) { why = "Giriş kapısını kapatıyor"; return false; }
            foreach (var z in data.rooms) if (o.Overlaps(HallPlan.Way(data, z), .02f)) { why = "It blocks a doorway"; return false; }
            foreach (var p in items.Values)
            {
                if (p.def.wall || p.def.flat || p.data.id == d.id || (def.partition && p.def.partition)) continue;
                if (o.Overlaps(Foot(p), .06f)) { why = Overlap(p.def); return false; }
            }
            return true;
        }

        internal static string Overlap(ItemDef def) => Lang.T("{0} ile çakışıyor", def.name);
        static string Taken(string type) => type switch { "ceilingfan" => type, "rug" => "There is already a rug here", "chandelier" or "pendant" or "discoball" => "There is already a light here", _ => null };

        // ---------- duvar görünümü ----------
        public void ToggleWalls() { WallsDown = !WallsDown; RefreshWalls(); Changed?.Invoke(); }
        public bool WallHigh(int wall) => !WallsDown && room.IsHigh(wall);
        /// Duvarın u'daki parçası: 1. mekânda bir odanın önünü kesen parça da alçalır (HallPlan.Hides).
        public bool WallHigh(int wall, float u) => !WallsDown && room.IsHigh(wall, u);
        public void RefreshWalls()
        {
            room.Refresh(WallsDown);
            foreach (var p in items.Values)
            {
                if (p.def.wall) p.SetVisible(p.data.host < 0 ? WallHigh(-p.data.host - 1, p.data.u) : !WallsDown);
                else if (Tycoon.WallBacked.Is(p.data.type)) p.transform.localScale = new Vector3(1, WallHigh(Tycoon.WallBacked.WallOf(p.data), HallPlan.Along(Tycoon.WallBacked.WallOf(p.data), new Vector2(p.data.x, p.data.z))) ? 1 : Tycoon.WallBacked.Low, 1) * p.data.scale; // duvarıyla birlikte alçalır, salonu kapatmaz
                else if (p.def.partition) p.transform.localScale = new Vector3(p.data.scale, p.data.scale * (WallsDown ? .16f : 1), p.data.scale);
            }
        }
    }
}
