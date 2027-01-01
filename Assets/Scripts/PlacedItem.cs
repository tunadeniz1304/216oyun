using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    public class Seat
    {
        public PlacedItem item; public SeatSpec spec; public Agent user;
        internal int navVer = -1, navRegion; internal bool navReachable;
        /// Başka bir masanın gövdesinde ya da başka bir eşyanın koltuğuyla çakışan misafir yeri kapalıdır (World.CheckSeats).
        public bool blocked;
        /// item boşsa koltuk odanın parçasıdır (müdür koltuğu, #845): spec dünyadaki yeri ve yönü söyler.
        public Vector3 Pos => item ? item.transform.TransformPoint(spec.pos) : spec.pos;
        public float Yaw => item ? item.transform.eulerAngles.y + spec.yaw : spec.yaw;
        public float Height => item ? spec.height * item.data.scale : spec.height;
        /// Oturacak kişinin geldiği nokta (Agent.Approach ile aynı).
        public Vector2 Behind { get { var p = Pos + Quaternion.Euler(0, Yaw, 0) * Vector3.back * (spec.height > .1f ? .5f : .3f); return new Vector2(p.x, p.z); } }
        public bool IsStaff => spec.kind is SeatKind.Dealer or SeatKind.Cashier or SeatKind.Bartender or SeatKind.Pianist or SeatKind.Singer or SeatKind.Guard;
    }

    /// Salondaki tek bir eşya.
    public class PlacedItem : MonoBehaviour
    {
        public ItemData data; public ItemDef def; public Built built; public float earned;
        public readonly List<Seat> seats = new();
        internal MeshRenderer Body { get; private set; }
        internal bool CanDimLamp => !off && !held && !asleep && !rejectTinted;
        internal float LampDim { get; set; }
        Transform visual; MeshCollider col; string shape; float pop = 1, yawLag; Transform fan, wheel, hour, minute, flip, fortune; readonly Transform[] die = new Transform[2]; readonly Vector3[] dieAt = new Vector3[2]; float toss = 9, tossGap = 3, turn, spinV; Quaternion rollA, rollB; Vector3 flipAt; float wheelSpeed = 120, minutes = -1;
        float popSpeed = 3.2f, popWeight, shake = 1; bool rejectTinted, poseDirty = true; float lastCut = -1f; static MaterialPropertyBlock rejectMpb;
        const float ShakeSpeed = 4.2f;
        /// Rulet çarkı ve topu. Başka eşyada ve eski modlarda null.
        public Tycoon.RouletteBall Ball { get; private set; }
        /// Oyuncuların fiş ve kartları: blackjack, poker, rulet, Hi-Lo, barbut ve çarkıfelek. Başka eşyada ve eski modlarda null.
        public Tycoon.TableBets Bets { get; private set; }
        readonly List<bool> taken = new();
        /// Bu masada bir el oynandı (NightFloor). Kart ve zar burada değil, hemen ardından gelen sonuçla başlar (TableBets.Played): sonuca uymaları gerekir.
        public void Hand() { Ball?.Throw(Random.Range(0, Tycoon.RouletteBall.Pockets)); /* gözü sonuca göre masa seçer */ if (Bets?.Toss != null && Tycoon.HouseEdge.Of(data.type) is { machine: false }) Bets.SevenToHouse = Tycoon.HouseEdge.RuleOf(data) == 1; }
        /// Oynayanların ve krupiyenin sağ eli fişe, karta, zara ya da topa uzanır. Sevinen, üzülen, kavga eden ve yumruğunu sıkan kendi pozunda kalır.
        /// Krupiyeye masası her karede söylenir (oyuncu yokken de): tür, el oynanıyor mu, elin saniyesi, sonuç anı, tezgâh yüksekliği.
        void Hands()
        {
            if (Bets == null) return;
            bool busy = Bets.HandPlaying; float time = Bets.HandTime, shown = Bets.ResultAt;
            float tableScale = data.scale > 0f ? data.scale : 1f;
            float top = transform.position.y + .66f * tableScale;
            string model = Tycoon.GamePacks.ModelOf(data.type);
            string kind = Tycoon.GamePacks.Of(data.type)?.DealerKind ?? model;
            float edge = transform.position.y + PersonBody.EdgeHeight(kind) * tableScale;
            for (int i = 0; i < seats.Count; i++)
            {
                if (seats[i].user is not { } u || !u) continue;
                if (seats[i].spec.kind == SeatKind.Dealer && u.body.look.figure != null)
                {
                    Vector3? aim = null;
                    if (time < 1e6f && time >= shown)
                    {
                        if (Ball != null) { if (visual.Find("ball") is { } bp) aim = bp.position; }
                        else if (kind is "overunder" or "sicbo") aim = visual.Find(kind == "sicbo" ? SicBoTable.DomePart : OverUnderBoard.Die1) is { } dice ? dice.position : null;
                        else if (Bets.Toss != null && Bets.Toss.Number > 0)
                        {
                            if (model == "barbut") { var c = built.layout.center; aim = visual.TransformPoint(new Vector3(c.x, .66f, c.y)); }
                            else if (model == "hilo") { var c = Tycoon.TableThrow.Side(built.layout, false, System.Math.Sign(Bets.Toss.Number - 7)).center; aim = visual.TransformPoint(new Vector3(c.x, .66f, c.y)); }
                        }
                    }
                    u.body.Table(kind, busy, time, shown, top, aim, edge, tableScale);
                    bool dealerReach = Bets.DealerReach && kind != "bingo" /* sahneden fişe uzanmaz */ && !(model is "roulette" or "fortune" && busy);
                    if (u.Using && u.body.act == Act.Deal && u.body.Doing == Gesture.None && dealerReach) Tycoon.HandReach.To(u, visual.TransformPoint(Bets.DealerHand));
                    continue;
                }
                if (u.body.look.figure != null)
                {
                    if (model == "barbut" && seats[i].spec.height <= .1f) u.body.TableLift(edge, tableScale, .16f);
                    else u.body.TableLift(-1f, 1f, 0f);
                }
                if (u.Using && u.body.act is Act.PlayTable or Act.Deal && (u.body.Doing is not (Gesture.Win or Gesture.Lose or Gesture.Give) || !seats[i].IsStaff && Bets.Bows(i)) // kolu çeviren önceki ele üzülmeyi bırakır
                    && (seats[i].IsStaff || u.body.look.figure == null || !u.body.seated || Bets.PlayerReach(i)))
                    Tycoon.HandReach.To(u, visual.TransformPoint(seats[i].IsStaff ? Bets.DealerHand : Bets.HandOf(i)), left: !seats[i].IsStaff && Bets.LeftHand(i), bow: !seats[i].IsStaff && Bets.Bows(i));
            }
        }
        /// a'nın önünde yemek tabağının duracağı yer, dünyada (#1172). Masa yüzü yoksa (makine) null.
        internal Vector3? PlateSpot(Agent a)
        {
            int i = seats.FindIndex(s => s.user == a);
            return a && visual && Bets != null && i >= 0 && i < Bets.Count && !seats[i].IsStaff ? visual.TransformPoint(Bets.PlateAt(i)) : null;
        }
        /// Sandalyedekinin son sonucu masada ya da makinenin ekranında görünüyor mu (HallCheer)? passed: elin oynanmasından beri geçen saniye.
        /// hand: sonucun göründüğü el (TableBets.Due); makinede kullanılmaz.
        public bool Told(int seat, float passed, int hand)
        {
            if (Bets != null) return seat < 0 || seat >= Bets.Count || Bets.Told(seat, hand);
            var s = Screen ? Screen : seat >= 0 && seat < Screens.Count ? Screens[seat] : null;
            return !s || passed > 0 && s.Told; // ekran eli bir an sonra alır
        }
        /// Tuvalet kabininin kapısı kaç derece açık?
        public float DoorOpen { get; private set; }
        Transform door; bool inside; float doorHold;
        /// Kapı yalnız biri girerken ve çıkarken açılır; içerideki de boş klozet de salondan görünmez.
        public void Swing(float dt)
        {
            if (!door) return; var s = seats[0]; bool here = s.user && (s.user.Using || (s.user.Pos - s.Behind).sqrMagnitude < .64f);
            if (inside && !here) doorHold = .7f; inside = here; doorHold -= dt;
            DoorOpen = Mathf.MoveTowards(DoorOpen, here && !s.user.Using || doorHold > 0 ? 100 : 0, dt * 380); door.localRotation = Quaternion.Euler(0, -DoorOpen, 0);
        }
        /// Duvar saatinin gösterdiği dakika, gün başından. Saat değilse ya da eski moddaysa -1.
        public float ClockShows => hour && GameMode.HouseEdge ? minutes : -1;
        readonly List<Light> lights = new();
        /// Roket, mayın ve video pokerin canlı ekranı. Başka eşyada null.
        public MachineScreen Screen { get; private set; }
        /// Eşyadaki bütün canlı ekranlar. Slot sırasında her makinenin ekranı, sandalyelerin sırasıyla (yalnız House Edge).
        public readonly List<MachineScreen> Screens = new();

        public Obb Footprint => FootprintOf(data, built);
        public static Obb FootprintOf(ItemData d, Built b) => Obb.Of(new Vector2(d.x, d.z), d.rot, b.footC * d.scale, b.footS * d.scale);

        public IEnumerable<Obb> NavBlocks() => NavBlocksOf(data, built);
        public static IEnumerable<Obb> NavBlocksOf(ItemData d, Built b)
        {
            if (Catalog.Get(d.type).wall) yield break;
            if (b.nav == null) { yield return FootprintOf(d, b); yield break; }
            foreach (var r in b.nav) yield return Obb.Of(new Vector2(d.x, d.z), d.rot, r.center * d.scale, r.size * d.scale);
        }

        /// Eşyanın ağırlığı: taban alanı ve ölçeğinden; duvar eşyaları daha hafif sayılır.
        public static float WeightOf(ItemData d, Built b)
        {
            if (d == null || b == null) return 0f;
            float area = Mathf.Max(0f, b.footS.x * b.footS.y * d.scale * d.scale);
            if (Catalog.Get(d.type) is { wall: true }) return Mathf.Clamp(Mathf.InverseLerp(.15f, 3.2f, area), 0f, .6f);
            return Mathf.Clamp01(Mathf.InverseLerp(.35f, 4.5f, area));
        }

        /// Yere oturma yayının hızı: ağır eşya daha yavaş iner.
        public static float PopSpeedOf(float weight) => Mathf.Lerp(4.6f, 2.4f, Mathf.Clamp01(weight));

        /// Oturma yayının o anki ölçeği ve yüksekliği. t: 0'dan 1'e ilerleme.
        public static (Vector3 scale, float lift) SettlePose(float t, float weight)
        {
            if (t >= 1f) return (Vector3.one, 0f);
            t = Mathf.Clamp01(t); float w = Mathf.Clamp01(weight);
            if (t < .25f)
            {
                float p = t / .25f;
                float lift = Mathf.Lerp(.11f, .22f, w) * (1f - p * p);
                float sy = Mathf.Lerp(1.06f, 1f, p);
                float sxz = Mathf.Lerp(.94f, 1f, p);
                return (new Vector3(sxz, sy, sxz), lift);
            }
            float u = (t - .25f) / .75f;
            float amp = Mathf.Lerp(.14f, .19f, w);
            float freq = Mathf.Lerp(1.65f, 1.05f, w);
            float env = Mathf.Exp(-u * 4.2f) * (1f - u);
            float squash = -Mathf.Sin(u * Mathf.PI * 2f * freq) * amp * env * 1.4f;
            float sy2 = Mathf.Max(.72f, 1f + squash);
            float sxz2 = 1f - squash * .55f;
            return (new Vector3(sxz2, sy2, sxz2), 0f);
        }

        /// Geçersiz yerleşimde kısa kırmızı sarsıntı. t: 0'dan 1'e sönüm; calm: az ışık modu.
        public static float ShakeOffset(float t, bool calm = false)
        {
            if (t <= 0f || t >= 1f) return 0f;
            float amp = calm ? .05f : .09f;
            return Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * amp;
        }

        internal void StopSignature()
        {
            Bets?.StopSignature();
            foreach (var screen in Screens) if (screen) screen.StopSignature();
        }

        public void Set(ItemData d, Vector3 pos, Quaternion rot, bool animate)
        {
            if (transform.position != pos || transform.rotation != rot) StopSignature();
            def = Catalog.Get(d.type);
            if (shape != Key(d)) Rebuild(d);
            if (animate && data != null && !def.wall && data.rot != d.rot) yawLag += Mathf.DeltaAngle(d.rot, data.rot);
            data = d; transform.SetPositionAndRotation(pos, rot); transform.localScale = Vector3.one * d.scale; poseDirty = true;
        }

        /// House Edge'de çay ocağının başında kimse durmaz: barmen ilk boş yere gider (StaffFloor), o da bar tezgâhı olsun. Eski modlarda çaycı orada durur.
        static bool NoStaff(ItemData d) => d.type == "tea" && GameMode.HouseEdge;
        static string Key(ItemData d) => (NoStaff(d) ? d.ShapeKey + "|he" : d.ShapeKey) + Shapes.Local(d);

        void Rebuild(ItemData d)
        {
            shape = Key(d); built = Catalog.Build(d); var places = NoStaff(d) ? built.seats.FindAll(s => s.kind != SeatKind.Bartender) : built.seats;
            if (visual) Destroy(visual.gameObject);
            visual = new GameObject("Model").transform; visual.SetParent(transform, false); lights.Clear(); fan = wheel = hour = minute = flip = fortune = door = die[0] = die[1] = null; DoorOpen = 0; Screen = null; Screens.Clear(); off = false; rejectTinted = false;
            var body = Mats.Spawn(d.type, built.mesh, built.subs, visual);
            Body = body.GetComponent<MeshRenderer>();
            foreach (var (kind, mesh, subs, p) in built.partMeshes) { if (GameMode.HouseEdge ? kind == Tycoon.TableBets.Still : Tycoon.TableBets.IsLive(kind)) continue; var t = Mats.Spawn(kind, mesh, subs, visual, p).transform; if (kind == "fan") fan = t; else if (kind == "wheel") wheel = t; else if (kind == "hour") hour = t; else if (kind == "minute") minute = t; else if (kind == "flip") { flip = t; flipAt = p; } else if (kind == Tycoon.FortuneWheel.Part) fortune = t; else if (kind == "door") door = t; else if (kind == "die0") { die[0] = t; dieAt[0] = p; } else if (kind == "die1") { die[1] = t; dieAt[1] = p; } else if (kind == Tycoon.MemoryPhoto.Part) Tycoon.MemoryPhoto.Apply(t); else if (kind == Tycoon.HarborPage.Part) Tycoon.HarborPage.Attach(t); else if (kind == "screen") { Screen = t.gameObject.AddComponent<MachineScreen>(); Screen.type = d.type; Screens.Add(Screen); } else if (kind == MachineScreen.Reels(Screens.Count)) { var r = t.gameObject.AddComponent<MachineScreen>(); r.type = d.type; r.look = Shapes.SlotGame(d, Screens.Count); Screens.Add(r); } }
            if (wheel && Tycoon.GamePacks.Of(d.type) is Tycoon.AutoRoulettePack) wheel = null; // Çarkı ve topu kendi eli oynatır.
            Ball = null; if (wheel && visual.Find("ball") is { } ball) { if (GameMode.HouseEdge) Ball = new Tycoon.RouletteBall(wheel, ball, d.id); else ball.SetParent(wheel, true); } // eski modlarda top çarkla döner
            Bets = GameMode.HouseEdge ? Tycoon.TableBets.Of(visual, built, d.id, Ball, Tycoon.GamePacks.Of(d.type)) : null; if (Bets?.Toss != null) flip = die[0] = die[1] = null; if (Bets?.Wheel != null) fortune = null; // kartı, zarı ve çarkı el oynatır, zamanlayıcı değil
            Tycoon.ClubLight.Attach(this, d.type, visual); // dönen ışık, lazer, sis (#996)
            Tycoon.AquariumMotion.Attach(this, d.type, visual); // yüzen balıklar, kabarcıklar (#1208)
            if (GameMode.HouseEdge && d.type == Tycoon.SlotFloor.Tower) visual.gameObject.AddComponent<Tycoon.JackpotTower>().item = this;
            if (GameMode.HouseEdge && d.type == Tycoon.StaffHelp.Board) visual.gameObject.AddComponent<Tycoon.NumberBoard>().item = this;
            if (GameMode.HouseEdge && d.type == Tycoon.StaffHelp.Cart) visual.gameObject.AddComponent<Tycoon.CartTow>().item = this;
            foreach (var l in built.lights) Mats.AddLight(visual, l);
            visual.GetComponentsInChildren(lights);
            if (!col) col = gameObject.AddComponent<MeshCollider>();
            bool hasMesh = built.mesh && built.mesh.vertexCount > 0;
            col.sharedMesh = hasMesh ? built.mesh : null;
            col.enabled = hasMesh;
            for (int i = places.Count; i < seats.Count; i++) { var u = seats[i].user; seats[i].user = null; if (u) u.LoseSeat(); }
            while (seats.Count > places.Count) seats.RemoveAt(seats.Count - 1);
            for (int i = 0; i < places.Count; i++) { if (i >= seats.Count) seats.Add(new Seat { item = this }); if (seats[i].user && seats[i].spec.kind != places[i].kind) { var u = seats[i].user; seats[i].user = null; u.LoseSeat(); } seats[i].spec = Bets != null ? Tycoon.TableBets.Placed(built, places[i]) : places[i]; }
        }

        public void ReleaseSeats() { StopSignature(); foreach (var s in seats) { var u = s.user; s.user = null; if (u) u.LoseSeat(); } }
        public float Weight => WeightOf(data, built);
        public bool Rejecting => shake < 1f;
        float ringing, mediaSoundIn;
        /// Modelin adı bilinen hareketli parçası. Yoksa null.
        public Transform Part(string name) => visual ? visual.Find(name) : null;
        /// Masa telefonu çalıyor: zilin süresince titrer (#977).
        public void Ring() => ringing = 1.1f;
        void Tremble(float dt)
        {
            if (ringing <= 0 || visual.Find(Shapes.Ringer) is not { } phone) return;
            ringing -= dt;
            phone.localRotation = Quaternion.Euler(0, 0, ringing > 0 ? Mathf.Sin(ringing * 60) * (Tycoon.Settings.FewerFlashes ? 1 : 3) : 0);
        }
        public void Pop() { pop = 0; popWeight = Weight; popSpeed = PopSpeedOf(popWeight); poseDirty = true; }
        public void Reject() { shake = 0; poseDirty = true; if (visual) ApplyRejectTint(Tycoon.Settings.FewerFlashes ? .55f : .85f); }
        public void Lamps(bool on) { on &= !off && !asleep; foreach (var l in lights) if (l && l.enabled != on) l.enabled = on; }
        bool off, held, asleep, outOfUse; float outOfUseAt = -1f; static MaterialPropertyBlock dim;
        bool OutOfUseNow()
        {
            if (data == null) return false;
            float now = Time.unscaledTime;
            if (outOfUseAt < 0f || now >= outOfUseAt)
            {
                outOfUseAt = now + 0.5f;
                outOfUse = Tycoon.Game.I?.OutOfUse(data) != null;
            }
            return outOfUse;
        }
        /// Bozuk eşya sönüktür: lambası yanmaz, ışıyan parçaları ve ekranları kararır. Yalnız House Edge'de eşya bozulur.
        void Off(bool on) { off = on; Shade(); }
        /// Kapanışta (ClosingLights) salon kararırken eşya kendi ışığını korur, sırası gelince söner, sabah yeniden yanar.
        public void Hold() { held = true; Shade(); }
        public void Sleep() { asleep = true; Shade(); }
        public void Wake() { held = asleep = false; Shade(); }
        void Shade()
        {
            Lamps(!GameMode.Dark); dim ??= new MaterialPropertyBlock(); if (!visual) return; bool dark = off || asleep;
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != Mats.Of(Sub.Glow) && mats[i] != Mats.Of(Sub.Screen)) continue;
                    var color = dark ? new Color(.13f, .14f, .17f) : mats[i].GetColor("_BaseColor");
                    if (!dark && held && r == Body && LampDim > 0 && mats[i] == Mats.Of(Sub.Glow)) color *= 1 - LampDim;
                    dim.SetColor("_BaseColor", color); r.SetPropertyBlock(dark || held ? dim : null, i);
                }
            }
        }
        /// Geçersiz yerleşimde eşyayı kısa süre kırmızıya boyar; süre bitince eski görünümü geri verir.
        void ApplyRejectTint(float amount)
        {
            if (!visual) return;
            if (amount > 0f)
            {
                rejectMpb ??= new MaterialPropertyBlock();
                var tint = Color.Lerp(Color.white, new Color(1f, .28f, .28f), Mathf.Clamp01(amount));
                var dimTint = Color.Lerp(new Color(.13f, .14f, .17f), new Color(.55f, .12f, .12f), Mathf.Clamp01(amount));
                foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        bool dimmed = off && (mats[i] == Mats.Of(Sub.Glow) || mats[i] == Mats.Of(Sub.Screen));
                        rejectMpb.SetColor("_BaseColor", dimmed ? dimTint : tint);
                        r.SetPropertyBlock(rejectMpb, i);
                    }
                }
                rejectTinted = true;
            }
            else if (rejectTinted)
            {
                foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) r.SetPropertyBlock(null, i);
                }
                rejectTinted = false;
                if (off) Off(true);
            }
        }
        public void SetVisible(bool on) { if (visual && visual.gameObject.activeSelf != on) { visual.gameObject.SetActive(on); col.enabled = on && built?.mesh && built.mesh.vertexCount > 0; } }
        public void SetPickable(bool on) => col.enabled = on && built?.mesh && built.mesh.vertexCount > 0;

        /// Masanın üstündeki hareket: açılan kart, yuvarlanan zarlar, yavaşlayan çark. Oynayan yoksa durur.
        void Play()
        {
            bool on = Crowd.I && Crowd.I.HasPlayers(this) && !GameMode.Dark; float dt = Sim.Dt; toss += dt; if (on && toss > tossGap) { toss = 0; tossGap = Random.Range(2.6f, 4.6f); rollA = Random.rotation; rollB = Random.rotation; turn = turn > 90 ? 0 : 180; spinV = Random.Range(420f, 640f); }
            if (flip) { float k = Mathf.SmoothStep(0, 1, toss / .5f); flip.localPosition = flipAt + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .12f); flip.localRotation = Quaternion.Euler(0, 0, turn == 0 ? 180 + k * 180 : k * 180); }
            if (die[0]) for (int i = 0; i < 2; i++) { float k = Mathf.Clamp01(toss / .9f), h = Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2.5f)) * (1 - k) * .32f; var from = dieAt[i] + new Vector3(-.55f, 0, .12f * (i * 2 - 1)); die[i].localPosition = Vector3.Lerp(from, dieAt[i], 1 - (1 - k) * (1 - k)) + Vector3.up * h; var end = Quaternion.Euler(Mathf.Round((i == 0 ? rollA : rollB).eulerAngles.x / 90) * 90, (i == 0 ? rollA : rollB).eulerAngles.y, 0); die[i].localRotation = Quaternion.Slerp(i == 0 ? rollB : rollA, end, k) * Quaternion.Euler((1 - k) * 720, 0, (1 - k) * 540); }
            if (fortune) { spinV = Mathf.Max(0, spinV - dt * 170); fortune.Rotate(0, 0, spinV * dt); if (spinV > 20) toss = Mathf.Min(toss, 1); }
        }

        void Update()
        {
            if (!visual) return; if (off != data.broken) Off(data.broken);
            float dt = Mathf.Min(Time.deltaTime, .05f);
            float cut = GameMode.HouseEdge && data.type is "column" or "mirrorcolumn" && World.I && World.I.WallsDown ? .24f : 1f;
            if (poseDirty || pop < 1f || shake < 1f || Mathf.Abs(yawLag) > 1e-4f || cut != lastCut)
            {
                pop = Mathf.MoveTowards(pop, 1, dt * popSpeed); shake = Mathf.MoveTowards(shake, 1, dt * ShakeSpeed);
                yawLag = Mathf.Lerp(yawLag, 0, 1 - Mathf.Exp(-16 * Time.deltaTime));
                if (Mathf.Abs(yawLag) <= 1e-4f) yawLag = 0;
                var (sc, lift) = SettlePose(pop, popWeight);
                // Duvar kesme (Lower walls) açıkken sütunlar da alçalır (#733).
                visual.localScale = new Vector3(sc.x, sc.y * cut, sc.z);
                float sx = ShakeOffset(shake, Tycoon.Settings.FewerFlashes);
                visual.localPosition = (def.wall ? new Vector3(0, 0, -lift) : new Vector3(0, lift, 0)) + new Vector3(sx, 0, 0);
                if (shake < 1f) ApplyRejectTint((1f - shake) * (Tycoon.Settings.FewerFlashes ? .55f : .85f)); else if (rejectTinted) ApplyRejectTint(0f);
                if (!def.wall) visual.localRotation = Quaternion.Euler(0, yawLag, 0);
                lastCut = cut;
                poseDirty = pop < 1f || shake < 1f || yawLag != 0f;
            }
            if (ringing > 0) Tremble(dt);
            if (data != null && Sim.Dt > 0 && !off && !asleep)
            {
                // Kuyruklu piyano çalarken hafif çalma hareketi
                bool pianoPlaying = data.type == Tycoon.Service.Piano || (data.type == "piano" && seats.Exists(s => s.spec.kind == SeatKind.Pianist && s.user && s.user.Using));
                if (pianoPlaying && !OutOfUseNow())
                {
                    visual.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(Sim.Clock * 13f)) * .004f, 0);
                    visual.localRotation = Quaternion.Euler(0, Mathf.Sin(Sim.Clock * 6.5f) * .4f, 0);
                }
                // Müzik ve ekran eşyalarına hafif canlılık ve ses tepkisi
                else if (data.type is "jukebox" or "radio" or "transistorradio" or "boombox" or "tv" or "crttv" && !OutOfUseNow())
                {
                    bool audioItem = data.type is "jukebox" or "radio" or "transistorradio" or "boombox";
                    if (!Tycoon.Effects.Fewer)
                    {
                        float pulse = Mathf.Sin(Sim.Clock * (audioItem ? 9f : 14f) + data.id);
                        if (audioItem) visual.localScale = Vector3.one * (1f + pulse * .007f);
                        LampDim = .88f + .12f * pulse;
                    }
                    if ((mediaSoundIn -= dt) <= 0f)
                    {
                        mediaSoundIn = Random.Range(9f, 16f);
                        Sfx.Soft(audioItem ? "piano" : "tap", transform.position, audioItem ? .2f : .14f, Random.Range(.9f, 1.12f));
                    }
                }
            }
            if (data != null && data.type == Tycoon.Service.Door) Tycoon.RevolvingDoor.Turn(this, dt);
            if (fan && Sim.Dt > 0 && !off && !Tycoon.Effects.Fewer && !OutOfUseNow()) fan.Rotate(0, 42 * Sim.Dt, 0);
            if (Ball != null) Ball.Step(Sim.Dt, Crowd.I && Crowd.I.HasPlayers(this) && !GameMode.Dark); else if (wheel) { wheelSpeed = Mathf.Lerp(wheelSpeed, 60 + 260 * Mathf.PerlinNoise(Sim.Clock * .15f, data.id), .02f); wheel.Rotate(0, wheelSpeed * Sim.Dt, 0); }
            if (Bets != null)
            {
                bool anyUser = false;
                for (int i = 0; i < seats.Count; i++) if (seats[i].user) { anyUser = true; break; }
                if (Sim.Dt > 0 || anyUser)
                {
                    taken.Clear(); foreach (var s in seats) taken.Add(!s.IsStaff && s.user && s.user.Seated);
                    Bets.Step(Sim.Dt, taken);
                    if (anyUser) Hands();
                }
            }
            if (flip || die[0] || fortune) Play(); Swing(Sim.Dt);
            if (hour && GameMode.HouseEdge) { float now = Tycoon.Game.I.Minutes; minutes = Mathf.Abs(now - minutes) > 30 ? now : Mathf.MoveTowards(minutes, now, Time.deltaTime * 30); minute.localRotation = Quaternion.Euler(0, 0, -minutes % 60 * 6); hour.localRotation = Quaternion.Euler(0, 0, -minutes % 720 * .5f); }
            else if (hour) { var n = System.DateTime.Now; minute.localRotation = Quaternion.Euler(0, 0, -(n.Minute * 6 + n.Second * .1f)); hour.localRotation = Quaternion.Euler(0, 0, -(n.Hour % 12 * 30 + n.Minute * .5f)); }
        }
    }
}
