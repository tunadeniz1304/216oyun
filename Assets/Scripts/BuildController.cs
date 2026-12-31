using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using KeyAct = Casino.Tycoon.KeyAct;
using Keymap = Casino.Tycoon.Keymap;

namespace Casino
{
    /// Eşya koyma, seçme, taşıma ve çevirme.
    public partial class BuildController : MonoBehaviour
    {
        public static BuildController I;
        public enum Mode { Idle, Place, Move }
        public Mode mode; public PlacedItem selected, ghost; public string problem; public bool snap = true;
        public event System.Action SelectionChanged;
        ItemData original; bool moveByDrag, valid; Marker mark, hoverMark; PlacedItem press; Vector2 pressAt, rightAt; readonly Dictionary<string, ItemData> last = new(); int lastLook = 1; GameObject grid; Rect gridFor; Vector2 grabOffset;
        static World W => World.I; static Camera Cam => IsoCamera.I.cam;
        static readonly Color Ok = new(.35f, .85f, .5f), Bad = new(.95f, .3f, .3f), Sel = new(1f, .84f, .42f), Hover = new(1, 1, 1);
        readonly List<TileFlash> flashes = new(); readonly List<Vector2> flashCells = new(); static readonly int FlashCol = Shader.PropertyToID("_BaseColor");
        PlacedItem rayOver; Vector2 rayMp; Vector3 rayCamPos; Quaternion rayCamRot; float rayCamOrtho; bool rayValid; World rayWorld;
        void InvalidateRay() => rayValid = false;

        void Awake() { I = this; mark = new GameObject("Marker").AddComponent<Marker>(); hoverMark = new GameObject("HoverMarker").AddComponent<Marker>(); mark.transform.SetParent(transform); hoverMark.transform.SetParent(transform); }

        // ---------- dışarıdan çağrılanlar (arayüz ve kısayollar) ----------
        public void BeginPlace(ItemDef def)
        {
            if (!GameMode.Building) return; if (GameMode.Locked(def)) { Sfx.Play("no"); Hud.I.Toast(GameMode.LockReason(def), true); return; } Cancel(); Select(null); if (lastLook != Tycoon.VenueColours.Look) { last.Clear(); lastLook = Tycoon.VenueColours.Look; } /* yeni mekânda onun renkleriyle başlanır */ var d = last.TryGetValue(def.key, out var l) ? l.Clone() : Tycoon.VenueColours.Dress(def.NewData()); d.id = 0; if (GameMode.Playing) { var f = def.NewData(); d.len = f.len; d.wid = f.wid; d.scale = f.scale; d.seats = f.seats; } // karttaki fiyatla aynı olsun
            if (Refused(d)) return;
            if (def.wall) { d.rot = l?.rot ?? 0; d.host = 0; if (W.WallsDown) W.ToggleWalls(); }
            StartGhost(d);
        }
        /// House Edge'de ilk gece açılana kadar yalnız bir oyun masasına para harcanır.
        static bool Refused(ItemData d) { if (Tycoon.FirstNight.WhyNot(null, d) is not { } why) return false; Sfx.Play("no"); Hud.I.Toast(why, true); return true; }
        /// Hedef ödülü olan kupa kopyalanmaz ve silinmez.
        bool Kept(string why) { if (!Tycoon.Trophies.Is(selected.data.type) && !(why == Tycoon.Trophies.Only && selected.data.type == Tycoon.CarStand.Type)) return false; Sfx.Play("no"); Hud.I.Toast(why); return true; }
        void StartGhost(ItemData d) { d.book = d.basis = d.paid = 0; d.rig = false; d.wear = 0; d.broken = false; Hold(d); }
        void Hold(ItemData d) { ghost = new GameObject("Ghost").AddComponent<PlacedItem>(); ghost.Set(d, new Vector3(0, -50, 0), Quaternion.identity, false); ghost.SetPickable(false); mode = Mode.Place; SelectionChanged?.Invoke(); }

        /// Seçili eşya kutuya girer (#974). Satış değildir, para oynamaz.
        public bool PutInBox()
        {
            if (GroupCount > 0) return BoxGroup();
            if (!GameMode.HouseEdge || !GameMode.Building || mode != Mode.Idle || !selected) return false;
            var d = selected.data;
            if (Tycoon.Storage.WhyNot(d, W.data) is { } why) { Sfx.Play("no"); if (Hud.I) Hud.I.Toast(why); return false; }
            Select(null); W.PutInBox(d.id); Sfx.Play("remove"); return true;
        }
        /// Kutudaki eşya ele gelir; yerine konana kadar kutuda kalır, vazgeçince hiçbir şey olmaz.
        public bool TakeFromBox(int id)
        {
            if (!GameMode.HouseEdge || !GameMode.Building || W.data.box.Find(i => i.id == id) is not { } d) return false;
            Cancel(); Select(null); d = d.Clone(); if (Catalog.Get(d.type).wall) { d.host = 0; if (W.WallsDown) W.ToggleWalls(); }
            Hold(d); return true;
        }
        /// Kutudakiler sırayla ele gelir (#1160): biri konunca öteki. Vazgeçince kalanlar kutuda durur. Duvara asılanlar en sonda.
        public bool TakeAllFromBox()
        {
            if (!GameMode.HouseEdge || !GameMode.Building) return false;
            var ids = new List<int>(); foreach (bool wall in new[] { false, true }) foreach (var i in W.data.box) if (Catalog.Get(i.type).wall == wall) ids.Add(i.id);
            return NextFromBox(ids);
        }
        bool NextFromBox(List<int> ids)
        {
            while (ids.Count > 0) { int id = ids[0]; ids.RemoveAt(0); if (!TakeFromBox(id)) continue; fromBox = ids; return true; }
            return false;
        }
        List<int> fromBox;
        /// Eldekinden sonra kutudan gelecek eşya sayısı.
        public int BoxLeft => fromBox?.Count ?? 0;
        /// Eldeki eşya kutudan mı geliyor?
        bool FromBox => mode == Mode.Place && ghost && ghost.data.id != 0;

        public void Select(PlacedItem p) { asking = false; bool hadGroup = GroupActive; ClearGroup(); if (!hadGroup && selected == p) return; selected = p; SelectionChanged?.Invoke(); }
        public ItemData Current => mode == Mode.Place ? ghost.data : selected ? selected.data : null;

        /// +1 sağa, -1 sola.
        public void Rotate(int dir, bool fine = false)
        {
            if (GroupCount > 0) { RotateGroup(dir); return; }
            var d = Current; if (d == null || !GameMode.Building) return;
            if (GameMode.HouseEdge && d.type == "camera") { Sfx.Play("turn"); Edit(x => x.variant = (x.variant + (dir > 0 ? 2 : 1)) % 3, "var"); return; } // kamera duvarda dönmez, baktığı yön değişir (#780)
            float step = fine ? 15 : Catalog.Get(d.type).wall ? 15 : 45; var n = d.Clone(); n.rot = Mathf.Repeat(Mathf.Round(d.rot / 15) * 15 + dir * step, 360);
            if (GameMode.HouseEdge && Catalog.Get(n.type) is { wall: true } def)
            {
                n.rot = Tycoon.FixedSize.Tilt(def, n.rot); if (Mathf.Abs(Mathf.DeltaAngle(n.rot, d.rot)) < .01f) { Sfx.Play("no"); return; }
                if (mode == Mode.Idle && !W.CanPlace(n, out var no)) { Sfx.Play("no"); Hud.I.Toast(no); return; } // sığmayan duvar eşyası çevrilmez
            }
            Sfx.Play("turn");
            if (mode == Mode.Idle) { if (!n.Same(d)) { if (!Catalog.Get(n.type).wall) W.ClampToRoom(n); if (!W.CanPlace(n, out var why)) Hud.I.Toast(Lang.T("{0}, yine de çevrildi. Biraz kaydırabilirsin.", why)); W.Replace(n); } } else Carry(n);
        }

        /// Boyut, renk, model gibi ayarlar.
        public void Edit(System.Action<ItemData> change, string undoKey)
        {
            var d = Current; if (d == null) return; var n = d.Clone(); change(n); if (n.Same(d)) return;
            if (mode != Mode.Idle) { Carry(n); SelectionChanged?.Invoke(); return; }
            W.PullIn(n);
            if (!W.CanPlace(n, out var why) && W.CanPlace(d, out _)) { Hud.I.Toast(why); SelectionChanged?.Invoke(); return; }
            if (Tycoon.FirstNight.WhyNot(d, n) is { } later) { Hud.I.Toast(later, true); SelectionChanged?.Invoke(); return; }
            if (!GameMode.Afford(d, n)) { Hud.I.Toast(NoMoney); SelectionChanged?.Invoke(); return; }
            RememberFor(undoKey + n.id); W.Replace(n, false); last[n.type] = n.Clone();
        }
        const string NoMoney = "Kasada bu kadar para yok"; string lastKey; float lastTime; int lastStamp;
        /// Aynı ayarın art arda gelen küçük adımları tek geri alma olur. Araya çevirme, taşıma, silme gibi bir hamle girdiyse birleşmez (#638).
        public void RememberFor(string key) { if (key != lastKey || W.UndoStamp != lastStamp || Time.unscaledTime - lastTime > 1.2f) W.Remember(); lastKey = key; lastStamp = W.UndoStamp; lastTime = Time.unscaledTime; }

        // ---------- aynı türün hepsi (#440) ----------
        /// Hepsine verilen seçenek: yazı, resim, biçim, oyun, masanın oturması ile bitki ve kasanın türü. Lavabo klozet olmasın, kamera dönmesin diye onlar kopyalanmaz.
        static bool Shared(ItemDef d) => d.key is not ("wc" or "camera") && d.variantLabel is "Yazı" or "Resim" or "Biçim" or "Oyun" or "Oturma" or "Tür";
        /// Seçilinin rengi, kuralı ve yazısı ya da resmi aynı türün hepsine verilebilir mi? Yalnız House Edge'de, gündüz, salonda eşi varken.
        public bool HasTwins => GameMode.HouseEdge && GameMode.Building && mode == Mode.Idle && selected && (selected.def.a != null || selected.def.b != null || Shared(selected.def) || Tycoon.HouseEdge.Of(selected.data.type) != null) && W.data.items.Exists(i => i.type == selected.data.type && i.id != selected.data.id);
        /// Seçiliye uymayan eşlerin yeni hâlleri. Hepsi uyuyorsa boş.
        public List<ItemData> Twins()
        {
            var all = new List<ItemData>(); if (!HasTwins) return all; var d = selected.data; bool mixed = d.type == "slot" && d.variant == 4; // karışık slotun rengi yok
            foreach (var i in W.data.items) { if (i.type != d.type || i.id == d.id) continue; var n = i.Clone(); if (!mixed) n.colA = d.colA; n.colB = d.colB; if (Shared(selected.def)) n.variant = d.variant; Tycoon.HouseEdge.CopyRule(d, n); if (!n.Same(i)) all.Add(n); }
            return all;
        }
        /// Bunların bedeli yoktur, yer ve boy da değişmez: Edit'teki para ve sığma soruları burada sorulmaz. Tek geri alma adımıdır. Değişen eşya sayısı döner.
        public int ApplyToAll() { var all = Twins(); if (all.Count == 0) return 0; W.ReplaceAll(all); last[selected.data.type] = selected.data.Clone(); return all.Count; }

        public void BeginMove(bool drag) { if (!GameMode.Building || !selected || mode != Mode.Idle) return; if (selected.def.wall && W.WallsDown) W.ToggleWalls(); original = selected.data.Clone(); ghost = selected; ghost.SetPickable(false); moveByDrag = drag; mode = Mode.Move; if (!drag) grabOffset = Vector2.zero; Sfx.Play("lift"); SelectionChanged?.Invoke(); }
        public void Duplicate() { asking = false; if (GroupCount > 0) { if (CopyAsked) PlaceCopy(); else CopyGroup(); return; } if (!GameMode.Building || !selected || mode != Mode.Idle) return; if (Kept(Tycoon.Trophies.Only)) return; if (Tycoon.ItemShop.WhyNoCopy(selected.data) is { } gone) { Sfx.Play("no"); Hud.I.Toast(gone, true); return; } var d = selected.data.Clone(); d.id = 0; if (Refused(d)) return; Select(null); if (Catalog.Get(d.type).wall && W.WallsDown) W.ToggleWalls(); StartGhost(d); }
        public void Delete() { if (GroupCount > 0) { SellGroup(); return; } if (mode == Mode.Place) { Cancel(); return; } if (!selected || !GameMode.Building || Kept(Tycoon.Trophies.Stays)) return; if (Tycoon.TableWarnings.WhyNotDelete(selected.data, W.data) is { } why) { Sfx.Play("no"); if (Hud.I) Hud.I.Toast(why); return; } if (mode == Mode.Move) { Cancel(); asking = false; } if (GameMode.HouseEdge) { SellSelected(); return; } int id = selected.data.id; Select(null); W.Remove(id); Sfx.Play("remove"); }

        public void Cancel()
        {
            ClearGroup(); fromBox = null;
            Tycoon.Decorating.Stop();
            if (mode == Mode.Place) { Destroy(ghost.gameObject); } else if (mode == Mode.Move) { var (p, r) = W.Pose(original); ghost.Set(Home(original), p, r, false); ghost.SetPickable(true); W.Repose(); }
            ghost = null; mode = Mode.Idle; problem = null; if (mark) mark.Hide(); SelectionChanged?.Invoke();
        }

        /// House Edge'de eşya salondaki kaydına geri bağlanır, kopyasına değil: gece yaşlanan ya da bozulan kayıttır. Eski modlarda eskisi gibi.
        static ItemData Home(ItemData d) => GameMode.HouseEdge ? W.data.items.Find(i => i.id == d.id) ?? d : d;

        public void Drop(bool again)
        {
            if (mode == Mode.Idle) return;
            if (!valid)
            {
                Sfx.Play("no"); if (Hud.I) Hud.I.Toast(problem ?? "Buraya sığmıyor");
                if (ghost) { ghost.Reject(); FlashItem(ghost, true); }
                if (mode == Mode.Move && moveByDrag) Cancel();
                return;
            }
            float weight = ghost.Weight; var d = ghost.data.Clone(); last[d.type] = d.Clone(); Sfx.PlayPlace(weight);
            if (mode == Mode.Place)
            {
                bool boxed = FromBox; var p = boxed ? W.TakeFromBox(d) : W.Add(d); FlashItem(p, false);
                if (GameMode.HouseEdge && Hud.I)
                {
                    var shop = Tycoon.Game.I?.Find<Tycoon.ItemShop>();
                    if (shop != null && shop.TakeClockHint(d.type)) Hud.I.Toast(Tycoon.ItemShop.ClockHint, true);
                    if (Tycoon.ItemShop.ExtraDecor(Tycoon.Game.I, p?.data ?? d)) Hud.I.Toast(Tycoon.ClubMoneyNumbers.ExtraDecorHint, true);
                }
                if (!again || boxed || Tycoon.FirstNight.WhyNot(null, d) != null) { Destroy(ghost.gameObject); ghost = null; mode = Mode.Idle; if (mark) mark.Hide(); if (boxed && fromBox is { Count: > 0 } next && NextFromBox(next)) return; fromBox = null; Select(p); SelectionChanged?.Invoke(); }
            }
            else { var g = ghost; ghost = null; mode = Mode.Idle; g.data = Home(original); g.SetPickable(true); if (!d.Same(original)) { W.Replace(d); } g.Pop(); FlashItem(g, false); SelectionChanged?.Invoke(); }
        }

        // ---------- her kare ----------
        void Update()
        {
            UpdateFlashes(Time.deltaTime);
            if (Tycoon.VenueIntro.Playing || Tycoon.Narrator.ScenePlaying) { hoverMark.Hide(); return; } // ara sahnede salona dokunulmaz
            var m = Mouse.current; var kb = Keyboard.current; if (m == null || kb == null || W.items == null) return;
            if (rayWorld != W) { if (rayWorld) rayWorld.Changed -= InvalidateRay; rayWorld = W; if (rayWorld) rayWorld.Changed += InvalidateRay; rayValid = false; }
            if (selected == null && !ReferenceEquals(selected, null)) { selected = null; SelectionChanged?.Invoke(); }
            if (GroupActive && (!CanGroup || group.Exists(p => !p || !W.items.ContainsKey(p.data.id)))) ClearGroup(); if (copy != null && !CopyAsked) DropCopy();
            // tek eşyada çöp düğmesinin ikinci basışı da onaydır: arayüze tıklamak soruyu silmez
            if (asking && (m.leftButton.wasPressedThisFrame && !(GroupCount == 0 && Hud.I.PointerOverUI) || m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame ||
                m.scroll.ReadValue() != Vector2.zero || OtherKey(kb))) asking = false;
            Keys(kb); bool ui = Hud.I.PointerOverUI; var mp = m.position.ReadValue(); var ray = Cam.ScreenPointToRay(mp); ShowGrid(dragGroup || mode != Mode.Idle && ghost && !ghost.def.wall);
            if (Tycoon.Decorating.On) { hoverMark.Hide(); mark.Hide(); Tycoon.Decorating.Step(m, ui, mp, ray); return; }
            if (mode == Mode.Idle) { Idle(m, ui, mp, ray); return; }
            hoverMark.Hide(); if (!ui || moveByDrag) Carry(null, ray); valid = W.CanPlace(ghost.data, out problem) && ghost.data.host != 0 | !ghost.def.wall; if (!valid && problem == null) problem = "Bir duvarın üstüne getir"; if (valid && mode == Mode.Place && !GameMode.Afford(FromBox ? W.data.box.Find(i => i.id == ghost.data.id) : null, ghost.data)) { valid = false; problem = NoMoney; } mark.Show(ghost, valid ? Ok : Bad, .28f);
            if (!valid && ghost && ghost.Rejecting) mark.Show(ghost, Bad, Tycoon.Settings.FewerFlashes ? .35f : .48f);
            if (m.rightButton.wasPressedThisFrame) rightAt = mp; if (m.rightButton.wasReleasedThisFrame && (mp - rightAt).sqrMagnitude < 64) { Cancel(); return; }
            if (mode == Mode.Move && moveByDrag) { if (!m.leftButton.isPressed) Drop(false); } else if (m.leftButton.wasPressedThisFrame && !ui) Drop(kb.shiftKey.isPressed);
        }

        void Idle(Mouse m, bool ui, Vector2 mp, Ray ray)
        {
            if (!GameMode.Building) { hoverMark.Hide(); mark.Hide(); rayValid = false; if (GameMode.InNight) Night(m, ui, ray); return; }
            PlacedItem over = null;
            if (!ui && !IsoCamera.I.Dragging)
            {
                var cam = Cam;
                var tr = cam.transform;
                if (!rayValid || (mp - rayMp).sqrMagnitude > .01f || tr.position != rayCamPos || tr.rotation != rayCamRot || cam.orthographicSize != rayCamOrtho)
                {
                    rayValid = true;
                    rayMp = mp;
                    rayCamPos = tr.position;
                    rayCamRot = tr.rotation;
                    rayCamOrtho = cam.orthographicSize;
                    rayOver = Physics.Raycast(ray, out var hit, 200) ? hit.collider.GetComponent<PlacedItem>() : null;
                }
                over = rayOver;
            }
            else rayValid = false;
            if (GameMode.HouseEdge && Tycoon.TycoonHud.I && Tycoon.TycoonHud.I.Blocks) { if (GroupActive) Select(null); return; }
            if (CopyAsked) { hoverMark.Hide(); mark.Hide(); CopyInput(m, ui, mp); return; }
            if (CanGroup && GroupInput(m, ui, mp, ray, over)) return;
            if (over && over != selected && !m.leftButton.isPressed) hoverMark.Show(over, Hover, .06f); else hoverMark.Hide(); if (selected) mark.Show(selected, Sel, .1f); else mark.Hide();
            if (m.leftButton.wasPressedThisFrame && !ui) { var prev = selected; Select(over); if (over && over != prev) Sfx.Play("click"); press = over; pressAt = mp; if (over && !over.def.wall && Ground(ray, over.transform.position.y, out var g)) grabOffset = new Vector2(over.data.x - g.x, over.data.z - g.z); }
            if (press && m.leftButton.isPressed && (mp - pressAt).sqrMagnitude > 90) { press = null; BeginMove(true); } if (!m.leftButton.isPressed) press = null;
        }

        static readonly RaycastHit[] nightHits = new RaycastHit[32];

        /// Gece eşya yerine insanlara tıklanır.
        void Night(Mouse m, bool ui, Ray ray)
        {
            Agent a = null; float best = float.MaxValue;
            if (!ui && !IsoCamera.I.Dragging && (!GameMode.HouseEdge || m.leftButton.wasPressedThisFrame))
            {
                int n = Physics.RaycastNonAlloc(ray, nightHits, 200, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++) { var h = nightHits[i]; if (h.distance < best && h.collider.TryGetComponent<Agent>(out var x)) { best = h.distance; a = x; } }
            }
            PlacedItem t = null; if ((Story.Rise || GameMode.HouseEdge) && !a && !ui && !IsoCamera.I.Dragging && Physics.Raycast(ray, out var th, 200, ~0, QueryTriggerInteraction.Ignore)) { t = th.collider.GetComponent<PlacedItem>(); if (t && !(GameMode.HouseEdge ? Tycoon.Wear.Clickable(t.data) : Economy.IsGame(t.data))) t = null; } if (t) hoverMark.Show(t, Hover, .08f);
            if (GameMode.HouseEdge) { if (m.leftButton.wasPressedThisFrame && !ui) { if (a) Tycoon.Game.I.Click(a); else if (t) Tycoon.Game.I.Click(t); } return; }
            StoryUI.I.Hover(a); if (m.leftButton.wasPressedThisFrame && !ui) { StoryUI.I.CloseCard(); if (a) Story.I.ClickAgent(a); else if (t) StoryUI.I.TableCard(t); }
        }

        void Keys(Keyboard kb)
        {
            if (Tycoon.TycoonHud.I && Tycoon.TycoonHud.I.Blocks || StoryUI.I && StoryUI.I.KeyAdvance(kb)) return; bool build = GameMode.Building; if (Story.InNight && kb.lKey.wasPressedThisFrame) Story.I.ToggleLights(); if (Story.InNight && kb.hKey.wasPressedThisFrame && Story.I.AnyRig) { Story.I.AllHonest(); Sfx.Play("turn"); }
            bool ctrl = kb.ctrlKey.isPressed, shift = kb.shiftKey.isPressed; if (Hud.I.Typing) return;
            if (ctrl) { if (!build) return; if (kb.zKey.wasPressedThisFrame) { if (mode != Mode.Idle || GroupActive) Cancel(); if (shift ? W.Redo() : W.Undo()) Sfx.Play("lift"); } if (kb.yKey.wasPressedThisFrame) { if (mode != Mode.Idle || GroupActive) Cancel(); if (W.Redo()) Sfx.Play("lift"); } if (kb.dKey.wasPressedThisFrame) Duplicate(); return; }
            if (Keymap.Pressed(kb, KeyAct.RotateLeft)) Rotate(-1, shift); if (Keymap.Pressed(kb, KeyAct.RotateRight)) Rotate(1, shift); if (Keymap.Pressed(kb, KeyAct.Sell, 0) || GroupCount == 0 && Keymap.Pressed(kb, KeyAct.Sell, 1)) Delete(); if (kb.escapeKey.wasPressedThisFrame) { if (mode != Mode.Idle) Cancel(); else if (CopyAsked) DropCopy(); else if (selected || GroupActive) Select(null); else Hud.I.ClosePanels(); }
            if (Keymap.Pressed(kb, KeyAct.TurnLeft)) IsoCamera.I.Turn(-1); if (Keymap.Pressed(kb, KeyAct.TurnRight)) IsoCamera.I.Turn(1); if (Keymap.Pressed(kb, KeyAct.Walls)) W.ToggleWalls(); if (Keymap.Pressed(kb, KeyAct.FitHall)) IsoCamera.I.Frame(); if (SpeedKeysAllowed) { if (Keymap.Pressed(kb, KeyAct.Pause)) Hud.I.TogglePause(); if (GameMode.HouseEdge) SpeedKeys(kb); } if (Keymap.Pressed(kb, KeyAct.Snap)) ToggleSnap();
        }

        /// Izgaraya oturtmayı açar ya da kapatır: G tuşu ve House Edge'deki "Snap" düğmesi.
        public void ToggleSnap() { asking = false; snap = !snap; Hud.I.Relayout(); Hud.I.Toast(snap ? "Izgaraya oturtma açık" : "Izgaraya oturtma kapalı: serbest yerleştirme", GameMode.HouseEdge); }

        public static bool SpeedKeysAllowed => Tycoon.Game.I?.Find<Tycoon.Events>()?.Card == null && !Tycoon.RaidMoment.On;

        static void SpeedKeys(Keyboard kb) { if (Keymap.Pressed(kb, KeyAct.Speed1)) Hud.I.SetSpeed(1); if (Keymap.Pressed(kb, KeyAct.Speed2)) Hud.I.SetSpeed(2); if (Keymap.Pressed(kb, KeyAct.Speed3)) Hud.I.SetSpeed(3); }

        static bool Ground(Ray r, float y, out Vector3 p) { p = default; if (Mathf.Abs(r.direction.y) < 1e-4f) return false; p = r.origin + r.direction * ((y - r.origin.y) / r.direction.y); return true; }

        void Carry(ItemData changed) => Carry(changed, Cam.ScreenPointToRay(Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero));
        void Carry(ItemData changed, Ray ray)
        {
            var d = changed ?? ghost.data.Clone(); bool rotated = changed != null && changed.rot != ghost.data.rot; float s = snap ? SnapStep : .01f;
            if (ghost.def.wall)
            {
                if (FindWall(ray, d, out int host, out int side, out float u, out float h)) { var half = World.WallHalf(d); d.host = host; d.side = side; W.HostFrame(d, out _, out _, out _, out float hei); if (snap) { u = Mathf.Round(u / .1f) * .1f; h = Mathf.Abs(h - ghost.def.hDef) < .14f ? ghost.def.hDef : Mathf.Round(h / .05f) * .05f; } d.u = W.ClampU(d, u, half.x); d.h = Mathf.Clamp(h, half.y, Mathf.Max(half.y, hei - half.y)); var (p, r) = W.Pose(d); ghost.Set(d, p, r, false); }
                else { d.host = 0; Ground(ray, 1.4f, out var g); ghost.Set(d, g, Quaternion.Euler(0, IsoCamera.I.Yaw + 45, 0) * Quaternion.Euler(0, 0, -d.rot), false); }
                return;
            }
            if (Ground(ray, mode == Mode.Move ? original != null ? W.Elevation(original) : 0 : 0, out var q)) { var off = mode == Mode.Move && moveByDrag ? grabOffset : Vector2.zero; d.x = Mathf.Round((q.x + off.x) / s) * s; d.z = Mathf.Round((q.z + off.y) / s) * s; W.ClampToRoom(d); }
            var (pos, rot) = W.Pose(d); ghost.Set(d, pos, rot, rotated); if (mode == Mode.Move) Tycoon.StaffHelp.Ride(W, original, d); if (ghost.def.partition && mode == Mode.Move) foreach (var it in W.items.Values) if (it.def.wall && it.data.host == d.id) { var (wp, wr) = W.Pose(it.data); it.Set(it.data, wp, wr, false); }
        }

        /// Fare altındaki, odaya bakan duvar yüzeyi.
        bool FindWall(Ray ray, ItemData d, out int host, out int side, out float u, out float h)
        {
            host = side = 0; u = h = 0; float best = float.MaxValue; int bh = 0, bs = 0; float bu = 0, bhh = 0; var t = d.Clone();
            void Try(int ho, int si, float a = -999, float b = 999) { t.host = ho; t.side = si; t.u = (a + b) / 2; if (!W.HostFrame(t, out var p, out var r, out _, out float hei)) return; var n = r * Vector3.back; float dn = Vector3.Dot(ray.direction, n); if (dn > -.05f) return; float k = Vector3.Dot(p - ray.origin, n) / dn; if (k < 0 || k > best) return; var l = Quaternion.Inverse(r) * (ray.origin + ray.direction * k - p); if (l.x < a - .1f || l.x > b + .1f || !W.OnWall(t, l.x, .1f) || ho < 0 && !W.WallHigh(-ho - 1, l.x) || l.y < -.1f || l.y > hei + .25f) return; best = k; bh = ho; bs = si; bu = l.x; bhh = l.y; }
            for (int i = 0; i < 4; i++) if (W.WallHigh(i)) { if (HallPlan.Spread(W.data)) foreach (var run in HallPlan.Runs(W.data, i)) Try(-i - 1, 0, run.a, run.b); else Try(-i - 1, 0); } foreach (var it in W.items.Values) if (it.data.type == "wall") { Try(it.data.id, 0); Try(it.data.id, 1); }
            host = bh; side = bs; u = bu; h = bhh; return best < float.MaxValue;
        }

        public const float SnapStep = .25f;
        public static float GridStep => GameMode.HouseEdge ? SnapStep : .5f;
        float gridStep;
        internal bool GridVisible => grid && grid.activeSelf;
        internal void StepGrid(bool on) => ShowGrid(on);
        void ShowGrid(bool on)
        {
            if (GameMode.HouseEdge && !snap) on = false;
            if (!on) { if (grid && grid.activeSelf) grid.SetActive(false); return; }
            var all = HallPlan.All(W.data); if (!grid || gridFor != all || gridStep != GridStep)
            {
                if (grid) { Destroy(grid.GetComponent<MeshFilter>().sharedMesh); Destroy(grid); } gridStep = GridStep; gridFor = all; var v = new List<Vector3>(); var t = new List<int>(); void Line(float x0, float z0, float x1, float z1) { int o = v.Count; v.Add(new(x0, 0, z0)); v.Add(new(x0, 0, z1)); v.Add(new(x1, 0, z1)); v.Add(new(x1, 0, z0)); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
                float Half(int i) => GameMode.HouseEdge && i % 2 != 0 ? .0035f : .006f;
                for (int i = Mathf.CeilToInt(all.xMin / gridStep); i * gridStep <= all.xMax; i++) Line(i * gridStep - Half(i), all.yMin, i * gridStep + Half(i), all.yMax);
                for (int i = Mathf.CeilToInt(all.yMin / gridStep); i * gridStep <= all.yMax; i++) Line(all.xMin, i * gridStep - Half(i), all.xMax, i * gridStep + Half(i));
                var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); grid = new GameObject("Grid"); grid.transform.SetParent(transform); grid.transform.position = Vector3.up * .015f; grid.AddComponent<MeshFilter>().sharedMesh = m; var mr = grid.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Overlay; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", new Color(1, 1, 1, .13f)); mr.SetPropertyBlock(b);
            }
            if (grid && !grid.activeSelf) grid.SetActive(true);
        }

        // ---------- eşya altındaki karelerin anlık parlaması (#821) ----------
        /// Eşyanın taban izi altındaki ızgara karelerinin merkezlerini toplar.
        public static int CollectFlashCells(Obb foot, float step, List<Vector2> outCells)
        {
            outCells.Clear();
            if (step <= .001f) return 0;
            var ext = foot.Extents;
            int x0 = Mathf.FloorToInt((foot.c.x - ext.x) / step);
            int x1 = Mathf.FloorToInt((foot.c.x + ext.x) / step);
            int z0 = Mathf.FloorToInt((foot.c.y - ext.y) / step);
            int z1 = Mathf.FloorToInt((foot.c.y + ext.y) / step);
            if ((x1 - x0 + 1) * (z1 - z0 + 1) > 400) return 0;
            for (int ix = x0; ix <= x1; ix++)
                for (int iz = z0; iz <= z1; iz++)
                {
                    var c = new Vector2((ix + .5f) * step, (iz + .5f) * step);
                    if (foot.Contains(c)) outCells.Add(c);
                }
            return outCells.Count;
        }

        class TileFlash { public GameObject go; public Mesh mesh; public MeshRenderer mr; public MaterialPropertyBlock mpb; public Color color; public float age, duration, peakAlpha; public bool active, reject; }

        /// Eşya yerine oturunca ya da reddedilince altındaki kareleri kısa bir an parlatır.
        public void FlashItem(PlacedItem p, bool reject)
        {
            if (!p || p.data == null || p.built == null) return;
            var color = reject ? Bad : new Color(1f, .92f, .62f);
            float duration = reject ? .26f : Mathf.Lerp(.32f, .48f, p.Weight);
            float peakAlpha = Tycoon.Settings.FewerFlashes ? (reject ? .26f : .28f) : (reject ? .50f : .54f);
            TileFlash f = null;
            for (int i = 0; i < flashes.Count; i++) if (!flashes[i].active) { f = flashes[i]; break; }
            if (f == null && flashes.Count < 6)
            {
                f = new TileFlash { go = new GameObject("TileFlash"), mesh = new Mesh { name = "TileFlash" }, mpb = new MaterialPropertyBlock() };
                f.go.transform.SetParent(transform, false);
                f.go.AddComponent<MeshFilter>().sharedMesh = f.mesh;
                f.mr = f.go.AddComponent<MeshRenderer>();
                f.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; f.mr.receiveShadows = false;
                var mat = Mats.Overlay; if (mat != null) f.mr.sharedMaterial = mat;
                flashes.Add(f);
            }
            else if (f == null)
            {
                float oldest = -1f;
                for (int i = 0; i < flashes.Count; i++) if (flashes[i].age > oldest) { oldest = flashes[i].age; f = flashes[i]; }
            }
            var verts = new List<Vector3>(); var tris = new List<int>();
            if (p.def != null && p.def.wall)
            {
                var size = p.built.footS * p.data.scale; const float step = .25f, gap = .014f;
                int nx = Mathf.Max(1, Mathf.CeilToInt(size.x / step)), ny = Mathf.Max(1, Mathf.CeilToInt(size.y / step));
                float cw = size.x / nx, ch = size.y / ny;
                for (int ix = 0; ix < nx; ix++)
                    for (int iy = 0; iy < ny; iy++)
                    {
                        float x0 = -size.x / 2 + ix * cw + gap, x1 = -size.x / 2 + (ix + 1) * cw - gap;
                        float y0 = -size.y / 2 + iy * ch + gap, y1 = -size.y / 2 + (iy + 1) * ch - gap;
                        if (x1 <= x0 || y1 <= y0) continue;
                        int o = verts.Count;
                        verts.Add(new Vector3(x0, y0, 0)); verts.Add(new Vector3(x0, y1, 0)); verts.Add(new Vector3(x1, y1, 0)); verts.Add(new Vector3(x1, y0, 0));
                        tris.Add(o); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o); tris.Add(o + 2); tris.Add(o + 3);
                    }
                f.go.transform.position = p.transform.position + p.transform.rotation * new Vector3(0, 0, -.016f);
                f.go.transform.rotation = p.transform.rotation;
            }
            else
            {
                float step = GridStep;
                if (CollectFlashCells(p.Footprint, step, flashCells) == 0) flashCells.Add(p.Footprint.c);
                var cen = Vector2.zero; foreach (var c in flashCells) cen += c; cen /= flashCells.Count;
                float half = step * .5f - .016f;
                foreach (var c in flashCells)
                {
                    float dx = c.x - cen.x, dz = c.y - cen.y; int o = verts.Count;
                    verts.Add(new Vector3(dx - half, 0, dz - half)); verts.Add(new Vector3(dx - half, 0, dz + half)); verts.Add(new Vector3(dx + half, 0, dz + half)); verts.Add(new Vector3(dx + half, 0, dz - half));
                    tris.Add(o); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o); tris.Add(o + 2); tris.Add(o + 3);
                }
                f.go.transform.position = new Vector3(cen.x, p.transform.position.y + .02f, cen.y);
                f.go.transform.rotation = Quaternion.identity;
            }
            f.mesh.Clear(); f.mesh.SetVertices(verts); f.mesh.SetTriangles(tris, 0); f.mesh.RecalculateBounds();
            f.color = color; f.color.a = peakAlpha; f.duration = duration; f.peakAlpha = peakAlpha; f.reject = reject; f.age = 0; f.active = true;
            f.mpb.SetColor(FlashCol, f.color); f.mr.SetPropertyBlock(f.mpb);
            f.go.transform.localScale = Vector3.one; f.go.SetActive(true);
        }

        /// Yanıp sönen kareleri kısa sürede söndürür; kare başına en çok 0.05 saniye ilerler.
        void UpdateFlashes(float dt)
        {
            dt = Mathf.Min(dt, .05f);
            for (int i = 0; i < flashes.Count; i++)
            {
                var f = flashes[i]; if (!f.active) continue;
                f.age += dt; float u = f.age / f.duration;
                if (u >= 1f) { f.active = false; if (f.go) f.go.SetActive(false); continue; }
                float a = f.peakAlpha * (1f - u) * (1f - u);
                f.color.a = a; f.mpb.SetColor(FlashCol, f.color); if (f.mr) f.mr.SetPropertyBlock(f.mpb);
                if (f.go) f.go.transform.localScale = Vector3.one * (1f + u * (f.reject ? .02f : .04f));
            }
        }

        void OnDestroy()
        {
            if (rayWorld) rayWorld.Changed -= InvalidateRay;
            for (int i = 0; i < flashes.Count; i++)
            {
                var m = flashes[i].mesh; if (!m) continue;
                if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
            }
            if (grid)
            {
                var mf = grid.GetComponent<MeshFilter>(); Mesh m = mf ? mf.sharedMesh : null;
                if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            }
        }
    }
}

namespace Casino.Tycoon
{
    /// Eşya oturma, parlama ve tok tık sesini F1 menüsünden dener (#821).
    public class ItemSnapDev : GameSystem
    {
        public override int Order => 200;

        static PlacedItem Pick(bool heaviest)
        {
            if (!World.I) return null;
            if (BuildController.I && BuildController.I.selected) return BuildController.I.selected;
            PlacedItem best = null;
            foreach (var p in World.I.items.Values)
            {
                if (!p || p.def == null || p.def.wall) continue;
                if (!best || (heaviest ? p.Weight > best.Weight : p.Weight < best.Weight)) best = p;
            }
            return best;
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Snap: bounce & glow", () =>
            {
                var p = Pick(false);
                if (!p) { Sfx.PlayPlace(0f); Hud.I?.Toast("No floor item to test"); return; }
                m.Toggle();
                p.Pop();
                BuildController.I?.FlashItem(p, false);
                Sfx.PlayPlace(p.Weight);
            });
            m.Button("Snap: heavy drop", () =>
            {
                var p = Pick(true);
                if (!p) { Sfx.PlayPlace(1f); Hud.I?.Toast("No floor item to test"); return; }
                m.Toggle();
                p.Pop();
                BuildController.I?.FlashItem(p, false);
                Sfx.PlayPlace(1f);
            });
            m.Button("Snap: invalid shake", () =>
            {
                var p = Pick(false);
                if (!p) { Sfx.Play("no"); Hud.I?.Toast("No floor item to test"); return; }
                m.Toggle();
                p.Reject();
                BuildController.I?.FlashItem(p, true);
                Sfx.Play("no");
            });
            m.Button("Snap: group sound (once)", () =>
            {
                Sfx.PlayPlace(.3f);
                Sfx.PlayPlace(.5f);
                Sfx.PlayPlace(.8f);
                Hud.I?.Toast("Played 1 snap sound");
            });
        }
    }
}
