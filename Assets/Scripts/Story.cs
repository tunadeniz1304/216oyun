using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino
{
    [Serializable]
    public class StoryData { public int mode, chapter = 1, envelopes, hasan; public bool done, paid; public int night = 1, strikes, negNights; public float cash = Economy.StartCash, trust = 55, heat, cheat, total; public LayoutData hall; }

    /// 7 Gece: gündüz kur, gece işlet, sabah gazeteyi oku.
    public partial class Story : MonoBehaviour
    {
        public enum Phase { Off, Title, Day, Night, Closing, Morning, Debt, End }
        public static Story I; public Phase phase = Phase.Title; public StoryData d = new(); public float clock;
        public static bool On => I && I.phase > Phase.Title; public static bool InNight => I && I.phase == Phase.Night; public static bool Building => !I || I.phase is Phase.Off or Phase.Day;
        static World W => World.I; static Crowd C => Crowd.I; static StoryUI UI => StoryUI.I;
        public static string PathOf(int mode) => System.IO.Path.Combine(Application.persistentDataPath, mode == 1 ? "arkaoda.json" : "hikaye.json"); static string Path => PathOf(I.d.mode);

        // gecenin defteri
        public float tonight, costs, openCash; public string endKey; public Texture2D photo; string headline; int photoRank; readonly HashSet<string> news = new(), rigUsed = new(); readonly List<(float t, Action go)> plan = new();
        float worthAtDawn, behind; int guestsMax; bool clockSeen; public static float StayFactor => On && I.clockSeen ? .6f : 1;
        // olaylar
        public Agent inspector, counter, brawlA, brawlB; public float suspicion, brawl; List<PlacedItem> tour; PlacedItem looking; bool cleared; float counterTime; Agent rescue; bool counterHint;

        void Awake() => I = this;

        // ---------- para ----------
        public float Cash => phase == Phase.Day ? d.cash - (Economy.Worth(W.data) - worthAtDawn) : d.cash;
        public bool Afford(ItemData old, ItemData now) { if (phase != Phase.Day) return true; float c = Economy.Worth(now) - (old == null ? 0 : Economy.Worth(old)); return c <= 0 || c <= Cash + .5f; }
        public bool Afford(RoomData now) => phase != Phase.Day || Economy.Worth(now) - Economy.Worth(W.data.room) <= Mathf.Max(0, Cash) + .5f;
        public float NightCost() { float s = (Rise ? Economy.RiseRent : Economy.Rent) + W.data.people.waiters * Economy.Wage(Role.Waiter) + W.data.people.guards * Economy.Wage(Role.Guard); foreach (var p in W.items.Values) foreach (var q in p.seats) s += q.spec.kind switch { SeatKind.Dealer => Economy.Wage(Role.Dealer), SeatKind.Cashier => Economy.Wage(Role.Cashier), SeatKind.Bartender => Economy.Wage(Role.Bartender), SeatKind.Pianist or SeatKind.Singer => Economy.Wage(Role.Singer), _ => 0 }; return s; }
        public int Expected => Economy.Guests(W, d.trust);

        // ---------- akış ----------
        /// Kayıtlı hikâyenin gecesi; kayıt yoksa 0.
        public int SavedNight(int mode) { try { return File.Exists(PathOf(mode)) ? JsonUtility.FromJson<StoryData>(File.ReadAllText(PathOf(mode)))?.night ?? 0 : 0; } catch (Exception) { return 0; } }
        public bool SavedDone(int mode) { try { return File.Exists(PathOf(mode)) && (JsonUtility.FromJson<StoryData>(File.ReadAllText(PathOf(mode)))?.done ?? false); } catch (Exception) { return false; } }
        public void NewGame(int mode = 0) { d = mode == 1 ? new StoryData { mode = 1, cash = Economy.RiseStart, trust = 40, heat = 8, hall = StoryHall.BackRoom() } : new StoryData { hall = StoryHall.Make() }; endKey = null; Load(); }
        public void Continue(int mode = 0) { try { d = JsonUtility.FromJson<StoryData>(File.ReadAllText(PathOf(mode))); } catch (Exception e) { Debug.LogWarning("Hikâye kaydı okunamadı: " + e.Message); d = null; } if (d?.hall == null || d.hall.items.Count == 0) { NewGame(mode); return; } if (d.done) { ReopenChapterEnd(); return; } Load(); }
        void Load() { phase = Phase.Day; C.Clear(); W.ClearUndo(); W.Apply(d.hall, false); IsoCamera.I.Frame(); BeginDay(); }
        public void StartFree() { bool reload = On; phase = Phase.Off; if (reload) { C.Clear(); W.LoadFree(); } Hud.I.SetSpeed(1); Hud.I.ModeChanged(); UI.Sync(); IsoCamera.I.Frame(); }
        public void ToTitle() { UI.MainMenu(); if (On) { Save(); C.Clear(); ClearNight(); phase = Phase.Title; W.LoadFree(); } else { W.Save(); phase = Phase.Title; } BuildController.I.Cancel(); BuildController.I.Select(null); Hud.I.SetSpeed(1); Hud.I.ModeChanged(); UI.Sync(); IsoCamera.I.Frame(); }

        public void BeginDay()
        {
            ClearNight(); phase = Phase.Day; worthAtDawn = Economy.Worth(W.data); W.ClearUndo(); Hud.I.SetSpeed(1); Hud.I.ModeChanged(); UI.Sync(); Save(); if (Rise) { RiseDay(); return; }
            if (d.night != 4 && StoryText.Day.TryGetValue(d.night, out var lines)) foreach (var (w, t) in lines) UI.Say(w, t);
            if (d.night == 4) UI.Choose(Who.Baron, StoryText.Day[4][0].Item2, ("Devret", Ico.Door, () => End("sold")), ("Olmaz", Ico.Close, () => UI.Whisper(Who.Necmi, "Aferin. Dayın da satmazdı."))); 
        }

        public bool OpenDoors()
        {
            if (phase != Phase.Day) return false; if (Economy.GameSeats(W) == 0) { UI.Whisper(Who.Necmi, StoryText.NeedGame); return false; }
            BuildController.I.Cancel(); BuildController.I.Select(null); d.cash = Cash; Economy.Age(W.data); phase = Phase.Night; clock = 0; tonight = behind = 0; openCash = d.cash; costs = NightCost(); RiseOpen(); news.Clear(); rigUsed.Clear(); headline = null; photo = null; photoRank = -1; clockSeen = W.data.items.Exists(i => i.type == "clock"); guestsMax = Expected; W.ClearUndo(); foreach (var t in new[] { "roulette", "blackjack", "slot" }) if (RigOn(t)) SetRig(t, true); Script(); Hud.I.ModeChanged(); UI.Sync(); Sfx.Play("bell"); return true;
        }

        public float Length => Rise ? Economy.RiseLen(d.night) : d.night == 1 ? Economy.FirstNightLen : Economy.NightLen;
        public int GuestTarget => phase == Phase.Night ? Mathf.RoundToInt(guestsMax * Mathf.Clamp01(.25f + clock / 14) * (clock > Length - 12 ? .5f : 1)) : 0;
        public string ClockText { get { float m = 21 * 60 + 6 * 60 * Mathf.Clamp01(clock / Length); int t = (int)(m / 10) * 10; return $"{t / 60 % 24:00}:{t % 60:00}"; } }

        void Update()
        {
            if (Mood.I) { Mood.I.day = phase is Phase.Day or Phase.Debt; Mood.I.dark = lightsOff; Mood.I.dim = Rise; } float dt = Sim.Dt;
            if (phase == Phase.Night)
            {
                clock += dt; for (int i = plan.Count - 1; i >= 0; i--) if (clock >= plan[i].t) { var go = plan[i].go; plan.RemoveAt(i); go(); if (phase != Phase.Night) return; }
                Inspect(dt); Brawl(dt); Count(dt); Drinks(dt); if (Rise) RiseNight(dt); if (phase != Phase.Night) return; if (photo == null && clock > Length * .55f) Snap(BusyTable(), 3.2f, 0); if (clock >= Length) Close();
            }
            else if (phase == Phase.Closing) { clock += dt; if (clock > Length + 7 || !C.all.Any(a => a.role is Role.Guest or Role.Rich or Role.Brawler)) Morning(); }
            else if (phase == Phase.Debt) DebtStep(dt);
        }

        void Close() { phase = Phase.Closing; Lights(true, true); if (counter) { news.Add("sayankacti"); d.trust -= 2; } foreach (var a in C.all.ToArray()) if (a.role is Role.Guest or >= Role.Inspector) a.SendOut(); foreach (var a in C.all) if (a.role is Role.Guest or >= Role.Inspector) a.hurry = 1.8f; Sfx.Play("bell"); Hud.I.ModeChanged(); UI.Sync(); }

        void Morning()
        {
            foreach (var a in C.all.ToArray()) if (a.role is Role.Guest or >= Role.Inspector) C.Gone(a); phase = Phase.Morning; if (photo == null) Snap(BusyTable(), 3.2f, 0); d.cash -= costs; d.total += tonight; if (Rise) RiseMorning(); else { if (rigUsed.Count == 0) d.trust += 5; d.heat = Mathf.Max(0, d.heat - 12); } d.trust = Mathf.Clamp(d.trust, 5, 100); d.negNights = d.cash < 0 ? d.negNights + 1 : 0; headline = Rise ? RiseNote() : Headline(); Hud.I.ModeChanged(); UI.Sync(); if (Rise) UI.Notebook(headline); else UI.Paper(headline);
        }

        public void NextDay()
        {
            if (phase != Phase.Morning) return; if (d.negNights >= 2) { End("bankrupt"); return; }
            if (Rise && d.night >= Economy.Nights) { StartDebt(); return; }
            if (d.night >= Economy.Nights) { End(d.cash >= Economy.Goal ? d.cheat < .08f * Mathf.Max(1, d.total) ? "honest" : "wolf" : "short"); return; }
            d.night++; bool neg = d.negNights > 0; BeginDay(); if (neg) UI.Say(Who.Necmi, StoryText.Broke);
        }

        public void End(string key) { endKey = key; phase = Phase.End; ClearNight(); if (File.Exists(Path)) File.Delete(Path); foreach (var a in C.all.ToArray()) if (a.role is Role.Guest or >= Role.Inspector) a.SendOut(); Hud.I.ModeChanged(); UI.Sync(); UI.Ending(key); }

        public void Save() { if (phase != Phase.Day) return; var s = new StoryData { mode = d.mode, chapter = d.chapter, envelopes = d.envelopes, hasan = d.hasan, done = d.done, paid = d.paid, night = d.night, strikes = d.strikes, negNights = d.negNights, cash = Cash, trust = d.trust, heat = d.heat, cheat = d.cheat, total = d.total, hall = W.data }; try { File.WriteAllText(Path, JsonUtility.ToJson(s)); } catch (Exception e) { Debug.LogWarning("Hikâye kaydedilemedi: " + e.Message); } }

        void ClearNight() { plan.Clear(); inspector = counter = brawlA = brawlB = rescue = null; suspicion = brawl = counterTime = 0; tour = null; looking = null; cleared = counterHint = false; RiseClear(); UI.ClearFx(); }

        // ---------- gecenin olayları ----------
        void Script()
        {
            void At(float t, Action a) => plan.Add((t, a)); bool Risk() => Random.value < .1f + d.heat / 70; if (Rise) { RiseScript(At); return; }
            switch (d.night)
            {
                case 2: At(24, RichGuest); break;
                case 3: At(24, InspectorVisit); break;
                case 4: At(20, CounterVisit); if (Risk()) At(62, InspectorVisit); break;
                case 5: At(24, Jackpot); if (Risk()) At(56, InspectorVisit); break;
                case 6: At(16, StartBrawl); At(46, CounterVisit); if (Risk()) At(72, InspectorVisit); break;
                case 7: At(6, BaronVisit); At(24, RichGuest); At(46, InspectorVisit); At(80, StartBrawl); break;
            }
        }
        void Later(float s, Action a) => plan.Add((clock + s, a));

        public void Bet(Agent a, PlacedItem it)
        {
            var t = it.data; float bet = Mathf.Round(a.bet * (a.drunk > 0 ? 1.5f : 1)); if (a.wallet < bet) { a.React(false); a.wantsOut = true; Icon(a, Ico.Sad); return; }
            // Gecenin şansı uçlara kaçarsa yavaşça beklenene çekilir; tek tek eller yine rastgeledir.
            bool usual = a.role == Role.Guest && !a.counter && a != hasan; if (Rise) RuleMood(t); float fair = Economy.Edge(t), e = a.counter ? -.5f : a == hasan ? .45f : usual ? fair + Mathf.Clamp(behind / (Rise ? 1100 : 4000), -.12f, .12f) : fair, g = Economy.Play(t.type, bet, e); if (usual) behind += bet * fair + g; a.wallet += g; a.net += g; d.cash -= g; tonight -= g; UI.Gain(it, -g); it.earned -= g;
            if (t.rig && !a.counter) { t.rig = false; float honest = Economy.Edge(t); t.rig = true; d.cheat += bet * (fair - honest); d.heat = Mathf.Min(100, d.heat + .065f); d.trust = Mathf.Max(5, d.trust - .025f); rigUsed.Add(t.type); }
            if (g >= bet * 4) { a.React(true); Icon(a, Ico.Coin); Sfx.Play("win"); } else if (g > 0 && Random.value < .1f) a.React(true); else if (g < 0 && a.wallet < bet * 2 && Random.value < .5f) a.React(false);
        }

        public void Icon(Agent a, Ico i, float sec = 2.2f) => UI.Bubble(a.transform, 1.62f, i, sec);

        float drinkIn; void Drinks(float dt)
        {
            if (Rise) { Tea(dt); return; } if ((drinkIn -= dt) > 0) return; drinkIn = 5f / Mathf.Max(1, C.Count(Role.Waiter)); if (!W.data.items.Exists(i => i.type == "bar")) return;
            foreach (var w in C.all) if (w.role == Role.Waiter) { var g = C.all.FirstOrDefault(a => a.role == Role.Guest && a.Seated && a.drunk <= 0 && (a.Pos2 - w.Pos).sqrMagnitude < 4); if (g) { g.drunk = 25; d.cash -= Economy.DrinkCost; tonight -= Economy.DrinkCost; Icon(g, Ico.Glass); return; } }
        }

        void RichGuest()
        {
            var s = C.FreeSeat("roulette") ?? C.FreeSeat("blackjack") ?? C.FreeSeat("poker"); if (s == null) { if (clock < Length - 30) Later(4, RichGuest); return; } var a = C.Send(Role.Rich); a.wallet = 1e6f; a.bet = 60; a.brain = x => { if (!x.GoToSeat(C.FreeSeat("roulette") ?? C.FreeSeat("blackjack") ?? C.FreeSeat("poker"))) x.GoNear(C.DoorInside + new Vector2(2, 0), Act.Look, 3); else x.brain = y => y.SendOut(); };
            UI.Choose(Who.Rich, StoryText.RichAsk, ("Sınır yok", Ico.Coin, () => a.bet = 160), ("En çok 60 $", Ico.Shield, () => a.bet = 60)); Note("zengin");
        }

        void CounterVisit()
        {
            string t = C.FreeSeat("blackjack") != null ? "blackjack" : C.FreeSeat("roulette") != null ? "roulette" : null; if (t == null) { if (clock < Length - 25) Later(3, CounterVisit); return; }
            counter = C.Send(Role.Guest); counter.counter = true; counter.wallet = 1e6f; counter.bet = 65; counterTime = 0; counterHint = false; counter.brain = x => { if (!x.GoToSeat(C.FreeSeat(t))) x.GoNear(C.DoorInside + new Vector2(2, 1), Act.Look, 2); };
        }
        void Count(float dt) { if (!counter || !counter.Seated) return; counterTime += dt; counter.brain = null; if (counterTime > 9 && !counterHint) { counterHint = true; UI.Whisper(Who.Necmi, StoryText.Counter); } }

        void Jackpot()
        {
            var a = C.all.FirstOrDefault(x => x.role == Role.Guest && x.Seated && x.seat.spec.kind == SeatKind.Slot); if (!a) { if (clock < Length - 15) Later(2, Jackpot); return; } a.React(true); Icon(a, Ico.Seven, 5); Sfx.Play("win"); Snap(a.transform.position, 1.9f, 3); var at = a;
            UI.Choose(Who.Winner, StoryText.JackpotAsk, ("Öde, 1.200 $", Ico.Heart, () => { d.cash -= 1200; tonight -= 1200; d.trust = Mathf.Min(100, d.trust + 16); news.Add("ode"); if (at && at.Using) UI.Gain(at.seat.item, -1200); }), ("Makine bozuk", Ico.Close, () => { d.trust = Mathf.Max(5, d.trust - 14); d.heat = Mathf.Min(100, d.heat + 22); news.Add("bozuk"); if (at) { at.React(false); at.SendOut(); Icon(at, Ico.Sad); } }));
        }

        void StartBrawl()
        {
            if (!W.nav.RandomFree(W.nav.Region(C.DoorInside), out var p)) return; brawlA = C.Send(Role.Brawler); brawlB = C.Send(Role.Brawler); brawl = 0; var mid = new Vector3(p.x, 0, p.y); brawlA.hurry = brawlB.hurry = 1.5f;
            brawlA.brain = x => x.GoNear(p + new Vector2(-.3f, 0), Act.Fight, 60, mid); brawlB.brain = x => x.GoNear(p + new Vector2(.3f, 0), Act.Fight, 60, mid);
        }
        public bool Brawling => brawlA && brawlB && brawlA.body.act == Act.Fight && brawlB.body.act == Act.Fight;
        void Brawl(float dt)
        {
            if (!Brawling) return; if (brawl == 0) { Snap(brawlA.transform.position, 1.7f, 3); UI.Whisper(Who.Necmi, C.Count(Role.Guard) > 0 ? StoryText.FightHint : StoryText.NoGuard); Sfx.Play("no"); Icon(brawlA, Ico.Fist, 14); } brawl += dt;
            if (rescue && (rescue.Pos - brawlA.Pos).sqrMagnitude < 1.4f) { EndBrawl(true); return; } if (brawl > 14) EndBrawl(false);
        }
        void EndBrawl(bool stopped) { foreach (var b in new[] { brawlA, brawlB }) if (b) b.SendOut(); brawlA = brawlB = null; if (rescue) { rescue.hurry = 1; rescue.brain = null; } rescue = null; if (Rise) d.heat = Mathf.Min(100, d.heat + (stopped ? 4 : 12)); if (stopped) { news.Add("ayirdi"); d.trust = Mathf.Min(100, d.trust + 3); } else { news.Add("kavga"); d.trust = Mathf.Max(5, d.trust - 12); foreach (var g in C.all.Where(a => a.role == Role.Guest).Take(C.Count(Role.Guest) / 3).ToArray()) { Icon(g, Ico.Bang); g.SendOut(); } } }
        public void CallGuard()
        {
            if (rescue || !Brawling) return; rescue = C.all.Where(a => a.role == Role.Guard).OrderBy(a => (a.Pos - brawlA.Pos).sqrMagnitude).FirstOrDefault(); if (!rescue) { UI.Whisper(Who.Necmi, StoryText.NoGuard); return; } var to = brawlA.Pos + new Vector2(0, -.5f); rescue.hurry = 2.6f; rescue.brain = x => x.GoNear(to, Act.Idle, 1); rescue.Halt(Act.Idle, 0); Icon(rescue, Ico.Bang);
        }

        void BaronVisit() { var a = C.Send(Role.Baron); a.brain = x => { if (W.nav.RandomFree(W.nav.Region(C.DoorInside), out var p)) x.GoNear(p, Act.Look, 14); }; }

        // ---------- müfettiş ----------
        void InspectorVisit()
        {
            tour = W.items.Values.Where(i => Economy.IsGame(i.data)).OrderBy(_ => Random.value).Take(5).ToList(); if (tour.Count == 0) return; inspector = C.Send(Role.Inspector); suspicion = 0; cleared = true; Sfx.Play("door"); if (d.night == 3) UI.Whisper(Who.Necmi, StoryText.InspectorIn);
            inspector.brain = x => { looking = null; tour.RemoveAll(i => !i); if (tour.Count == 0) { if (cleared) { news.Add("temiz"); d.heat = Mathf.Max(0, d.heat - 20); d.trust = Mathf.Min(100, d.trust + 4); UI.Whisper(Who.Inspector, StoryText.Clean); } x.SendOut(); inspector = null; return; } var it = tour[0]; tour.RemoveAt(0); var o = it.Footprint; var side = o.c - o.ay * (o.h.y + .35f); if (x.GoNear(side, Act.Note, 7, it.transform.position)) looking = it; };
        }
        void Inspect(float dt)
        {
            if (!inspector) return; bool at = looking && inspector.body.act == Act.Note && looking.data.rig; suspicion = Mathf.Clamp01(suspicion + (at ? dt / 3.6f : -dt / 3)); if (suspicion < 1) return;
            cleared = false; suspicion = 0; news.Add("yakalandi"); d.strikes++; Snap(inspector.transform.position, 1.8f, 5); AllHonest(); d.trust = Mathf.Max(5, d.trust - 15); var who = inspector; inspector = null; looking = null; Sfx.Play("no");
            if (d.strikes >= 2) { UI.Choose(Who.Inspector, "Yine mi?", ("...", Ico.Next, () => End("license"))); return; }
            float fine = Mathf.Max(500, Mathf.Round(Mathf.Max(0, d.cash) * .2f / 50) * 50); UI.Choose(Who.Inspector, StoryText.Caught1, ("Ceza: " + Economy.Money(fine), Ico.Coin, () => { d.cash -= fine; tonight -= fine; if (who) who.SendOut(); }));
        }

        /// Hile, o türden bütün masalarda birlikte açılıp kapanır.
        public bool CanUseRig(string type) => d.night >= Economy.RigNight(type) && W.data.items.Exists(i => i.type == type);
        public bool RigOn(string type) { foreach (var p in W.items.Values) if (p.data.type == type && p.data.rig) return true; return false; }
        public void SetRig(string type, bool on) { if (!CanUseRig(type)) return; foreach (var p in W.items.Values) if (p.data.type == type) p.data.rig = on; Sfx.Play(on ? "lift" : "turn"); UI.Sync(); }
        public void AllHonest() { foreach (var p in W.items.Values) p.data.rig = false; UI.Sync(); }
        public bool AnyRig { get { foreach (var p in W.items.Values) if (p.data.rig) return true; return false; } }

        // ---------- tıklamalar ----------
        public void ClickAgent(Agent a)
        {
            if (a.role == Role.Brawler || Brawling && (a == brawlA || a == brawlB)) { CallGuard(); return; } if (a == drunkard) { WalkOut(); return; } if (a.role == Role.Inspector && !a.spotted) { a.spotted = true; Icon(a, Ico.Note, 60); UI.Whisper(Who.Necmi, "İyi gördün patron."); Sfx.Play("win"); } UI.Inspect(a);
        }
        public void Throw(Agent a)
        {
            if (!a || a.role != Role.Guest) return; if (a == hasan) { hasan = null; d.trust = Mathf.Min(100, d.trust + 2); UI.Whisper(Who.Necmi, RiseText.HasanOut); } else if (a == counter) { counter = null; news.Add("sayan"); d.trust = Mathf.Min(100, d.trust + 4); UI.Whisper(Who.Necmi, StoryText.CounterOut); Snap(a.transform.position, 1.8f, 4); } else { d.trust = Mathf.Max(5, d.trust - 7); UI.Whisper(Who.Necmi, StoryText.WrongMan); } Icon(a, Ico.Out, 4); a.SendOut(); a.hurry = 1.6f; Sfx.Play("remove");
        }

        // ---------- gazete ----------
        void Note(string k) => news.Add(k);
        string Headline()
        {
            foreach (var k in new[] { "yakalandi", "sayan", "sayankacti", "bozuk", "ode", "kavga", "ayirdi" }) if (news.Contains(k)) return k; if (d.night == 1) return "ilk"; if (news.Contains("temiz")) return "temiz"; if (rigUsed.Count > 0) return rigUsed.Contains("roulette") ? "miknatis" : rigUsed.Contains("blackjack") ? "kart" : "slot"; if (news.Contains("zengin")) return "zengin"; if (tonight - costs < 0) return "kotu"; if (!clockSeen && d.night == 3) return "saat"; return tonight > 1600 ? "iyi" : "normal";
        }
        Vector3 BusyTable() { PlacedItem best = null; int n = -1; foreach (var p in W.items.Values) if (Economy.IsGame(p.data)) { int c = p.seats.Count(s => s.user && s.user.Seated); if (c > n) { n = c; best = p; } } return best ? best.transform.position : Vector3.zero; }

        /// Gazete fotoğrafı: o an salondan çekilir, eski baskı rengine çevrilir.
        void Snap(Vector3 at, float size, int rank)
        {
            if (rank <= photoRank) return; photoRank = rank; const int w = 720, h = 380; var g = new GameObject("PressCam"); var cam = g.AddComponent<Camera>(); cam.CopyFrom(IsoCamera.I.cam); cam.enabled = false; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.orthographicSize = size; var rot = Quaternion.Euler(IsoCamera.Pitch, IsoCamera.I.Yaw, 0); g.transform.SetPositionAndRotation(at + Vector3.up * .7f - rot * Vector3.forward * IsoCamera.Dist, rot); cam.Render();
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); var old = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old; var px = t.GetPixels32(); for (int i = 0; i < px.Length; i++) { float l = (px[i].r * .4f + px[i].g * .45f + px[i].b * .15f) / 255f; l = Mathf.Clamp01((l - .08f) * 1.25f); l = Mathf.Pow(l, .85f); px[i] = Color.Lerp(new Color(.17f, .14f, .12f), new Color(.96f, .92f, .83f), l); } t.SetPixels32(px); t.Apply(); cam.targetTexture = null; rt.Release(); Destroy(g); photo = t;
        }
    }
}
