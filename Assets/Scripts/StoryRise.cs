using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino
{
    /// Arka Odadan Saraya, birinci bölüm: gizli oda, devriye, ısı, Hasan Amca ve yedinci sabahtaki taksit.
    public partial class Story
    {
        public static bool Rise => I && I.d.mode == 1 && On; public static bool Dark => I && I.lightsOff;
        bool lightsOff, patrolled, warned; float darkFor, seen, teaIn, drunkFor, debtIn; public Agent hasan, visitor, drunkard; Agent gangA, gangB;
        public float CrowdFactor => d.night == 5 ? HasTv ? 1.35f : .5f : d.night == 7 ? 1.25f : d.night == 4 ? 1.15f : 1; bool HasTv => W.data.items.Exists(i => i.type == "tv");
        /// Baş üstü çubuğu: müfettişin şüphesi ya da devriyenin ışığı fark etmesi.
        public (Transform at, float v, float y) Watch => Rise ? (Street.I.Car, seen, 1.35f) : (inspector ? inspector.transform : null, suspicion, 2.25f);

        // ---------- gündüz ----------
        void RiseDay()
        {
            if (RiseText.Day.TryGetValue(d.night, out var lines)) foreach (var (w, t) in lines) UI.Say(w, t);
        }
        public float EnvelopePrice => Economy.Envelope(d.envelopes); public bool CanEnvelope => Rise && phase == Phase.Day && d.night >= 3 && d.heat >= 12;
        public void SendEnvelope() { if (!CanEnvelope) return; if (Cash < EnvelopePrice) { Hud.I.Toast("Kasada bu kadar para yok"); return; } d.cash -= EnvelopePrice; d.envelopes++; d.heat = Mathf.Max(0, d.heat - 25); Sfx.Play("paper"); W.TouchPeople(); UI.Sync(); Hud.I.Relayout(); }

        // ---------- ışık ----------
        public void Lights(bool on, bool quiet = false)
        {
            if (lightsOff == !on) return; lightsOff = !on; darkFor = 0; if (!quiet) Sfx.Play("switch"); UI.Sync();
        }
        public void ToggleLights() { if (Rise && phase == Phase.Night) Lights(lightsOff); }

        void RiseOpen() { if (!Rise) return; lightsOff = patrolled = warned = false; darkFor = seen = 0; drunkFor = 0; teaIn = 4; foreach (var p in W.items.Values) p.earned = 0; }
        void RiseClear() { lightsOff = false; hasan = visitor = drunkard = gangA = gangB = null; seen = 0; if (Street.I) Street.I.Clear(); }

        // ---------- gecenin planı ----------
        void RiseScript(Action<float, Action> at)
        {
            void Cop(float t) => at(t + Random.Range(-4f, 4f), () => Patrol(true)); void Cab(float t) => at(t + Random.Range(-3f, 3f), () => Patrol(false));
            switch (d.night)
            {
                case 1: at(30, () => Patrol(true)); break;
                case 2: at(14, HasanVisit); Cop(58); break;
                case 3: at(16, HaydarVisit); Cop(46); Cop(76); break;
                case 4: at(12, HasanVisit); Cab(30); at(42, DrunkGuest); Cop(68); break;
                case 5: at(5, () => UI.Whisper(Who.Necmi, HasTv ? RiseText.WithTv : RiseText.NoTv)); Cop(28); Cab(50); Cop(72); break;
                case 6: at(10, HasanVisit); Cop(26); at(40, GangVisit); Cab(60); at(64, DrunkGuest); Cop(80); break;
                case 7: at(8, RizaVisit); Cop(24); at(40, DrunkGuest); Cop(54); Cab(68); Cop(80); break;
            }
        }
        /// Müşteri kaybı olmadan sadece bir karar kartı aynı anda açık kalsın.
        bool Busy => UI.Talking || Brawling || visitor;

        void RiseNight(float dt)
        {
            var car = Street.I; if (car.Police)
            {
                if (car.AtDoor && !lightsOff) { if (!warned) seen += dt / .85f; if (seen >= 1) { seen = 0; warned = true; car.Alarm(); d.heat = Mathf.Min(100, d.heat + 24); d.trust = Mathf.Max(5, d.trust - 2); news.Add("isik"); UI.Whisper(Who.Necmi, RiseText.Seen); Snap(new Vector3(-W.data.room.w / 2, 0, 0), 3f, 2); patrolled = false; } }
                else if (car.AtDoor) { patrolled = true; } else if (!car.AtDoor && car.Z < 0 && patrolled) { patrolled = false; if (!warned) { news.Add("karanlik"); d.heat = Mathf.Max(0, d.heat - 3); if (lightsOff) { UI.Whisper(Who.Necmi, d.night == 1 ? RiseText.Passed : RiseText.Well); } } }
            }
            else { seen = 0; if (car.Busy && car.AtDoor && lightsOff && !patrolled) { patrolled = true; UI.Whisper(Who.Necmi, RiseText.Taxi); } }
            if (warned) seen = 0; if (!car.Busy) { warned = false; patrolled = false; }
            if (lightsOff) { darkFor += dt; if (darkFor > 5) d.trust = Mathf.Max(5, d.trust - .6f * dt); if (darkFor > 9 && darkFor - dt <= 9) UI.Whisper(Who.Necmi, RiseText.Bored); }
            if (drunkard) { if (!drunkard.Seated) drunkard = null; else if ((drunkFor += lightsOff ? 0 : dt) > 13) DrunkFight(); }
            if (d.heat >= 100 && !UI.Talking) Raid();
        }

        void Patrol(bool cop)
        {
            if (Street.I.Busy || Brawling) { Later(3, () => Patrol(cop)); return; } if (clock > Length - 12) return; Street.I.Send(cop, cop ? 2.3f + d.night * .12f : 3.4f); seen = 0; warned = patrolled = false; if (!cop) return; if (Sim.Speed > 1) Hud.I.SetSpeed(1);
            if (d.night == 1) UI.Choose(Who.Necmi, RiseText.Patrol, (RiseText.PatrolOk, Ico.Check, () => { }));
        }

        // ---------- masa kuralı, çay ----------
        void RuleMood(ItemData t) { if (t.type is not ("hilo" or "barbut")) return; d.trust = Mathf.Clamp(d.trust + (t.rule == 0 ? .0075f : -.026f), 5, 100); }
        public void SetRule(PlacedItem p, int rule) { if (!p || p.data.rule == rule) return; p.data.rule = rule; Sfx.Play("turn"); if (phase == Phase.Day) W.TouchPeople(); }

        void Tea(float dt)
        {
            if ((teaIn -= dt) > 0) return; bool hot = C.all.Any(a => a.role == Role.Bartender && a.Using); teaIn = hot ? 7f / (1 + C.Count(Role.Waiter)) * (d.hasan == 3 ? .7f : 1) : 2; if (!hot) return;
            Agent g = null; int n = 0; foreach (var a in C.all) if (a.role == Role.Guest && a.Seated && a.drunk <= 0 && a != drunkard && Random.Range(0, ++n) == 0) g = a; if (!g) return; g.drunk = 22; g.Stay(5); d.cash -= 1; tonight -= 1; d.trust = Mathf.Min(100, d.trust + .12f); Icon(g, Ico.Tea, 1.6f);
        }

        // ---------- misafirler ----------
        Agent Visit(Who w, Action<Agent> ask, float wait = 40)
        {
            var a = C.Send(Role.Visitor, Look.Of(w)); visitor = a; bool asked = false; Sfx.Play("door"); var to = C.DoorInside + new Vector2(2.1f, -.4f);
            a.brain = x => { if (asked) { x.SendOut(); if (visitor == x) visitor = null; return; } if ((x.Pos - to).sqrMagnitude < 2.2f) { asked = true; x.GoNear(x.Pos, Act.Idle, .2f); ask(x); return; } if (!x.GoNear(to, Act.Idle, .3f)) { asked = true; ask(x); } }; return a;
        }
        void Leave(Agent a) { if (visitor == a) visitor = null; if (a) a.SendOut(); }

        void HasanVisit()
        {
            if (d.hasan == 3) return; if (Busy || Street.I.Busy) { if (clock < Length - 30) Later(3, HasanVisit); return; } if (d.night == 2) UI.Whisper(Who.Necmi, RiseText.HasanIntro);
            Visit(Who.Hasan, a =>
            {
                bool ring = d.night == 4 && d.hasan == 1; var o = new List<(string, Ico, Action)>();
                if (ring) o.Add(("Alyansı al", Ico.Ring, () => { d.hasan = 4; d.cash += 250; tonight += 250; d.trust = Mathf.Max(5, d.trust - 3); news.Add("yuzuk"); HasanPlays(a); }));
                else o.Add(("Oynasın", Ico.Coin, () => { if (d.hasan != 4) d.hasan = 1; news.Add("hasanoynadi"); HasanPlays(a); }));
                o.Add((ring ? "Alyans kalsın, eve git" : "Eve git", Ico.Door, () => { if (d.hasan != 4) d.hasan = 2; news.Add("hasandondu"); UI.Whisper(Who.Hasan, RiseText.HasanNo); d.trust = Mathf.Min(100, d.trust + 2); Leave(a); }));
                if (d.night >= 4) o.Add(("Çay ocağında çalış", Ico.Tea, () => HasanWorks(a)));
                UI.Choose(Who.Hasan, d.night == 2 ? RiseText.Hasan2 : ring ? RiseText.Hasan4Ring : d.night == 4 ? RiseText.Hasan4 : RiseText.Hasan6, o.ToArray());
            });
        }
        void HasanPlays(Agent a)
        {
            if (!a) return; visitor = null; UI.Whisper(Who.Hasan, RiseText.HasanYes); hasan = a; a.role = Role.Guest; a.wallet = 340; a.bet = 30; a.brain = x => { if (!x.GoToSeat(C.GameSeat())) x.GoNear(C.DoorInside + new Vector2(2.4f, .8f), Act.Look, 2); }; a.Halt(Act.Idle, .3f);
        }
        void HasanWorks(Agent a)
        {
            if (!W.data.items.Exists(i => i.type == "tea")) { UI.Whisper(Who.Necmi, RiseText.NoStove); Leave(a); return; }
            d.hasan = 3; news.Add("hasanis"); d.trust = Mathf.Min(100, d.trust + 4); UI.Whisper(Who.Hasan, RiseText.HasanJob); foreach (var b in C.all) if (b.role == Role.Bartender && b != a) b.SendOut();
            visitor = null; if (!a) return; a.role = Role.Bartender; a.brain = x => { var s = C.PickPost(Role.Bartender); if (s != null) { x.brain = null; x.GoToSeat(s); } else x.GoNear(C.DoorInside + new Vector2(2.4f, .8f), Act.Idle, 1); }; a.Halt(Act.Idle, .3f);
        }

        void HaydarVisit()
        {
            if (Busy || Street.I.Busy) { if (clock < Length - 25) Later(3, HaydarVisit); return; } float p = EnvelopePrice + 50; Visit(Who.Haydar, a => UI.Choose(Who.Haydar, RiseText.HaydarAsk, ("Zarf, " + Economy.Money(p), Ico.Coin, () => { d.cash -= p; tonight -= p; d.envelopes++; d.heat = Mathf.Max(0, d.heat - 30); news.Add("zarf"); UI.Whisper(Who.Haydar, RiseText.HaydarYes); Leave(a); }), ("Çay bizden", Ico.Tea, () => { d.heat = Mathf.Min(100, d.heat + 14); news.Add("zarfyok"); UI.Whisper(Who.Haydar, RiseText.HaydarNo); Leave(a); })));
        }

        void GangVisit()
        {
            if (Busy || Street.I.Busy) { if (clock < Length - 25) Later(3, GangVisit); return; } gangB = C.Send(Role.Visitor, Look.Of(Who.Harac)); var b = gangB; b.brain = x => x.GoNear(C.DoorInside + new Vector2(1.5f, .5f), Act.Idle, 3); const float ask = 400;
            gangA = Visit(Who.Harac, a => UI.Choose(Who.Harac, RiseText.HaracAsk, ("Öde, " + Economy.Money(ask), Ico.Coin, () => { d.cash -= ask; tonight -= ask; news.Add("harac"); Leave(a); if (b) b.SendOut(); }), ("Kapı orada", Ico.Shield, () =>
            {
                bool ok = C.Count(Role.Guard) > 0; Leave(a); if (b) b.SendOut(); if (ok) { news.Add("direndi"); d.trust = Mathf.Min(100, d.trust + 5); UI.Whisper(Who.Necmi, RiseText.HaracKick); foreach (var g in C.all) if (g.role == Role.Guard) Icon(g, Ico.Shield, 4); }
                else { d.cash -= 250; tonight -= 250; d.trust = Mathf.Max(5, d.trust - 8); d.heat = Mathf.Min(100, d.heat + 10); news.Add("kavga"); Sfx.Play("no"); UI.Whisper(Who.Necmi, RiseText.HaracBroke); foreach (var g in C.all.Where(q => q.role == Role.Guest).Take(3).ToArray()) { Icon(g, Ico.Bang); g.SendOut(); } }
            })));
        }

        void RizaVisit() { var a = C.Send(Role.Visitor, Look.Of(Who.Riza)); a.brain = x => { if (W.nav.RandomFree(W.nav.Region(C.DoorInside), out var p)) x.GoNear(p, Act.Look, 16); }; UI.Whisper(Who.Necmi, RiseText.RizaIn); }

        // ---------- sarhoş ----------
        void DrunkGuest()
        {
            if (Busy || Street.I.Busy) { if (clock < Length - 22) Later(3, DrunkGuest); return; } var a = C.all.Where(x => x.role == Role.Guest && x.Seated && x != hasan).OrderBy(_ => Random.value).FirstOrDefault(); if (!a) { if (clock < Length - 22) Later(3, DrunkGuest); return; }
            drunkard = a; drunkFor = 0; a.Stay(30); a.drunk = 60; Icon(a, Ico.Bottle, 14); if (d.night == 4) UI.Whisper(Who.Necmi, RiseText.Drunk);
        }
        void WalkOut() { var a = drunkard; drunkard = null; if (!a) return; news.Add("sarhos"); Icon(a, Ico.Out, 3); a.SendOut(); Sfx.Play("remove"); UI.Whisper(Who.Necmi, RiseText.DrunkOut); }
        /// Çıkarılmayan sarhoş yanındakine sataşır.
        void DrunkFight()
        {
            var a = drunkard; drunkard = null; var b = C.all.Where(x => x.role == Role.Guest && x != a && x != hasan && x.Seated).OrderBy(x => (x.Pos2 - a.Pos2).sqrMagnitude).FirstOrDefault(); if (!b || !W.nav.RandomFree(W.nav.Region(C.DoorInside), out var p)) { a.SendOut(); return; }
            brawlA = a; brawlB = b; brawl = 0; var mid = new Vector3(p.x, 0, p.y); a.brain = x => x.GoNear(p + new Vector2(-.3f, 0), Act.Fight, 60, mid); b.brain = x => x.GoNear(p + new Vector2(.3f, 0), Act.Fight, 60, mid); a.StandUp(); b.StandUp(); a.hurry = b.hurry = 1.5f;
        }

        // ---------- baskın ----------
        PlacedItem BestTable() => W.items.Values.Where(i => Economy.IsGame(i.data)).OrderByDescending(i => Economy.Price(i.data)).FirstOrDefault();
        void Raid()
        {
            d.strikes++; Lights(true, true); if (Street.I.Police) Street.I.Alarm(9); else { Street.I.Send(true, 2); Street.I.Alarm(0); } Sfx.Play("siren"); news.Add("baskin"); drunkard = null; if (d.strikes >= 2) { UI.Choose(Who.Haydar, RiseText.RaidAsk, ("...", Ico.Next, () => End("muhur"))); return; }
            d.heat = 45; float half = Mathf.Max(400, Mathf.Round(Mathf.Max(0, d.cash) / 2 / 50) * 50); var t = BestTable(); var o = new List<(string, Ico, Action)> { ("Kasanın yarısı, " + Economy.Money(half), Ico.Coin, () => { d.cash -= half; tonight -= half; }) }; if (t) o.Add((t.def.name + " gitsin", Ico.Box, () => { if (t) W.Remove(t.data.id); W.ClearUndo(); })); UI.Choose(Who.Haydar, RiseText.RaidAsk, o.ToArray());
        }

        // ---------- sabah ----------
        void RiseMorning()
        {
            bool calm = !news.Contains("isik") && !news.Contains("kavga") && !news.Contains("baskin"); d.heat = Mathf.Clamp(d.heat + 9 + Mathf.Max(0, tonight) / 250 - (calm ? 5 : 0), 0, 95); if (d.night == 5) news.Add(HasTv ? "mac" : "macyok"); if (calm) d.trust += 1;
        }
        string RiseNote()
        {
            foreach (var k in new[] { "baskin", "yuzuk", "hasanis", "hasanoynadi", "hasandondu", "kavga", "direndi", "harac", "isik", "zarf", "zarfyok", "macyok", "mac" }) if (news.Contains(k)) return k; if (d.night == 1) return "ilk"; if (news.Contains("sarhos")) return "sarhos"; if (tonight - costs < 0) return "zarar"; if (tonight - costs > 700) return "iyi"; return news.Contains("karanlik") ? "karanlik" : "normal";
        }

        // ---------- taksit ----------
        void StartDebt() { ClearNight(); phase = Phase.Debt; debtIn = 0; Hud.I.SetSpeed(1); Hud.I.ModeChanged(); UI.Sync(); Visit(Who.Riza, AskDebt); }
        void DebtStep(float dt) { if (UI.Talking) { debtIn = -99; return; } debtIn += dt; if (debtIn > 14) { debtIn = -99; AskDebt(visitor); } }
        void AskDebt(Agent a)
        {
            if (phase != Phase.Debt || UI.Talking) return; float debt = Economy.RiseDebt; if (d.cash >= debt) UI.Choose(Who.Riza, RiseText.DebtAsk, ("Taksiti öde, " + Economy.Money(debt), Ico.Coin, () => { d.cash -= debt; d.paid = true; Sfx.Play("chip"); Settle(a, RiseText.DebtPaid); }));
            else UI.Choose(Who.Riza, RiseText.DebtAsk, ("Para yetmedi", Ico.Sad, () => { var t = BestTable(); if (t) { W.Remove(t.data.id); W.ClearUndo(); Sfx.Play("remove"); } d.cash = Mathf.Min(d.cash, 500); d.paid = false; Settle(a, RiseText.DebtShort); }));
        }
        void Settle(Agent a, string line) { UI.Choose(Who.Riza, line, ("Güle güle", Ico.Door, () => { Leave(a); d.done = true; SaveDone(); phase = Phase.End; Hud.I.ModeChanged(); UI.Sync(); UI.ChapterEnd(); })); }
        void SaveDone() { d.hall = W.data; try { File.WriteAllText(Path, JsonUtility.ToJson(d)); WebGLFiles.Sync(); } catch (Exception e) { Debug.LogWarning("Hikâye kaydedilemedi: " + e.Message); } }
        /// Bölümü bitmiş kayıt açılınca özet yeniden gösterilir.
        void ReopenChapterEnd() { phase = Phase.End; C.Clear(); W.ClearUndo(); W.Apply(d.hall, false); ClearNight(); Hud.I.ModeChanged(); UI.Sync(); UI.ChapterEnd(); IsoCamera.I.Frame(); }
    }
}
