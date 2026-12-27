using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salonun sesi: makineler, bardak, kasa, süren kavga ve kalabalığın uğultusu. Hesaba karışmaz, yalnız dinler.
    /// Tek tek sesler SoundKit içinde, olayların sesi EventSounds içinde, insanların hareketlerininki PeopleSounds, masalarınki TableSounds içinde. Müzik HallMusic içinde.
    public class HallSounds : GameSystem
    {
        /// Makinede el oynanınca: ses, yükseklik, perde. Masaların sesi görünen elden gelir (TableSounds, #695).
        static readonly Dictionary<string, (string sound, float loud, float pitch)> games = new()
        {
            ["slot"] = ("slot", .45f, 1), ["videopoker"] = ("beep", .4f, 1), ["mines"] = ("mine", .42f, 1), ["rocket"] = ("rocket", .4f, 1), ["plinko"] = ("peg", .36f, 1),
        };
        /// Oyunun tanındığı ses: makinede ekranın, masada görünen elin.
        public static string SoundOf(string game) => games.TryGetValue(game, out var s) ? s.sound : TableSounds.Of(game);

        HallHum hum;
        HallMusic music;
        float punch; // süren kavganın sıradaki vuruşu

        /// NightShift'ten (0) sonra: gecenin hesabı kurulmuş olsun.
        public override int Order => 15;

        bool Quiet => !hum || G.Skipping;

        public override void BuildUI(TycoonHud hud)
        {
            hum = HallHum.Attach(G);
            music = HallMusic.Attach(G);
            G.Changed += (stat, amount, _) => { if (stat == Stat.Cash && amount > 0 && G.Phase == Phase.Day) Sfx.Play("cash"); };
            G.PhaseChanged += () => { if (hum && G.Phase == Phase.Report && !G.Skipping && G.Report?.Profit > 0) hum.Later("cash", .45f); };
        }

        public override void NightStart()
        {
            punch = 0;
            if (hum) { hum.people.Clear(); hum.machines.Clear(); }
            if (!hum || G.Find<NightShift>()?.Sim is not { } sim) return;
            sim.Drank += (_, _) =>
            {
                if (Quiet || StaffFloor.Barman()) return; // barmen varsa ses bardağı uzattığı anda gelir (PeopleSounds)
                foreach (var p in World.I.items.Values) if (p.data.type == "bar") { Sfx.At("glass", p.transform.position, .5f); return; }
            };
        }

        /// Kavga ayrılana kadar yumruk sesi sürer.
        public override void Tick(float dt)
        {
            if (Quiet || G.Find<Events>() is not { } events) return;
            punch -= dt;
            foreach (var e in events.Lives)
                if (e.what.Id == "1.2" && punch <= 0)
                {
                    if (punch > -10) Sfx.At("fight", e.At, .55f);
                    punch = 2.2f;
                }
        }

        /// F1: her ses tek düğmeyle dinlenir.
        public override void Dev(DevMenu m)
        {
            if (music) music.Dev(m);
            m.Row("Crowd hum", () => hum ? $"{hum.Loud * 100:0}%" : "-");
            m.Row("Listening to", () => hum && hum.tables.Ear ? $"{hum.tables.Ear.data.type} #{hum.tables.Ear.data.id}" : "no table in view");
            m.Row("Machine ear", () => hum && hum.machines.Ear ? $"{hum.machines.Ear.data.type} #{hum.machines.Ear.data.id}" : "no machine in view");
            m.Button("Throw the roulette ball", () =>
            {
                PlacedItem near = null; // kameraya en yakın rulet
                foreach (var p in World.I.items.Values) if (p && p.Ball is { Ready: true } && (!near || Sfx.Near(p.transform.position) > Sfx.Near(near.transform.position))) near = p;
                if (near) near.Ball.Throw(UnityEngine.Random.Range(0, RouletteBall.Pockets)); else Hud.I.Toast("No roulette is free");
            });
            foreach (var (name, _) in SoundKit.All)
            {
                var sound = name;
                m.Button("Sound: " + sound, () => Sfx.Play(sound));
            }
        }
    }

    /// Kalabalığın uğultusu: içerideki müşteri arttıkça yükselir ve sıklaşır. Işıklar kapanınca herkes susar, oyun durunca kısılır.
    public class HallHum : MonoBehaviour
    {
        /// En kalabalık salonun yüksekliği. Olay sesleri üstünde duyulsun diye düşük.
        const float Most = .3f;

        /// Hareketlerin sesi: gece ve kapanışta. Kapanışta GameSystem.Tick çağrılmadığı için buradan yürür.
        internal readonly PeopleSounds people = new();
        /// Masaların görünen eli.
        internal readonly TableSounds tables = new();
        /// Makinelerin ekranda görünen eli: makara, roket, mayın kutusu, poker kartı.
        internal readonly MachineSounds machines = new();

        Game game;
        AudioSource few, many;
        string later;
        float laterAt, loud;

        /// Şu anki yükseklik, 0-1.
        public float Loud => loud;

        /// n müşterinin uğultusu: bütünün yüksekliği ve kalabalık kaydının payı. İkisi de 0-1.
        public static (float loud, float dense) Of(int n) => (1 - Mathf.Exp(-n / 14f), Mathf.InverseLerp(4, 24, n));

        // iki kayıt bir kere, arka planda üretilir: oyun açılırken beklenmez
        static Task<float[]>[] making;
        static readonly AudioClip[] clips = new AudioClip[2];

        public static HallHum Attach(Game game)
        {
            var h = new GameObject("HallHum").AddComponent<HallHum>();
            h.game = game;
            h.tables.quiet = () => Game.I != game || game.Skipping;
            h.machines.quiet = () => Game.I != game || game.Skipping;
            making ??= new[] { Task.Run(() => SoundKit.Hum(false)), Task.Run(() => SoundKit.Hum(true)) };
            return h;
        }

        internal void Later(string sound, float seconds) => (later, laterAt) = (sound, Time.unscaledTime + seconds);

        AudioSource Loop(int i)
        {
            if (!making[i].IsCompletedSuccessfully) return null;
            if (!clips[i])
            {
                var d = making[i].Result;
                clips[i] = AudioClip.Create(i == 0 ? "few" : "many", d.Length, 1, Synth.Hz, false);
                clips[i].SetData(d, 0);
            }
            var s = gameObject.AddComponent<AudioSource>();
            (s.clip, s.loop, s.spatialBlend, s.volume) = (clips[i], true, 0, 0);
            s.Play();
            return s;
        }

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (later != null && Time.unscaledTime >= laterAt) { Sfx.Play(later); later = null; }
            if (game.Phase is Phase.Night or Phase.Closing && !game.Skipping && !game.LightsOff && Sim.Dt > 0) { people.Step(game, Time.unscaledTime); tables.Step(World.I.items.Values); }
            if (World.I && !game.Skipping && !game.LightsOff && Sim.Dt > 0) machines.Step(World.I.items.Values, Sim.Dt);
            if (!few) few = Loop(0);
            if (!many) many = Loop(1);
            if (!few || !many) return;

            int n = game.Phase is Phase.Night or Phase.Closing && !game.Skipping ? Crowd.I.Count(Role.Guest) : 0;
            var (want, dense) = Of(n);
            if (game.LightsOff) want *= .06f;
            else if (PauseMenu.On) want = 0;
            else if (Sim.Dt == 0) want *= .45f; // kart, duraklatma ya da ara sahne
            loud = Mathf.MoveTowards(loud, want, Time.unscaledDeltaTime * (game.LightsOff ? 3 : .7f));

            float all = Sfx.Muted ? 0 : loud * Most * Sfx.Level(SoundPart.Crowd);
            few.volume = all * (1 - dense * .6f);
            many.volume = all * dense;
        }
    }

    /// Makinelerin ekranında görünen elin sesi (#203): makara, roket, mayın kutusu ve poker kartı tam o anda.
    /// Kulak kameraya en yakın makinededir: onun her küçük sesi, ötekilerin yalnız ana sesi duyulur. TableSounds gibi çalışır.
    public sealed class MachineSounds
    {
        /// Kulak, yanındaki makine bu kadar daha yakın olmadan yer değiştirmez.
        const float Stay = .12f;

        public Func<Vector3, float> near = Sfx.Near;
        /// Kulağın makinesi: tam o anda çalar. Öteki makineler: sırası gelirse çalar (Sfx.At).
        public Action<string, Vector3, float, float> close = (sound, at, loud, pitch) => Sfx.Now(sound, at, loud, pitch);
        public Action<string, Vector3, float, float> far = (sound, at, loud, pitch) => Sfx.At(sound, at, loud, pitch);
        /// Atlanan gecede makineler susar.
        public Func<bool> quiet = () => false;

        /// Kulağın olduğu makine.
        public PlacedItem Ear { get; private set; }

        class Track { public MachineRound round; public float t; public int stage; }
        readonly Dictionary<MachineScreen, Track> seen = new();
        readonly List<MachineScreen> gone = new();

        public void Clear() { seen.Clear(); Ear = null; }

        /// Her kare: yeni makineleri dinlemeye başlar, kulağı en yakın makineye koyar, ekranlardaki eli seslendirir.
        public void Step(IEnumerable<PlacedItem> items, float dt)
        {
            PlacedItem best = null; float most = 0, mine = 0;
            foreach (var p in items)
            {
                if (!p || p.Screens.Count == 0) continue;
                float d = near(p.transform.position);
                if (p == Ear) mine = d;
                if (d > most) (best, most) = (p, d);
            }
            if (!Ear || mine <= 0 || most > mine + Stay) Ear = best;

            foreach (var p in items)
            {
                if (!p) continue;
                foreach (var s in p.Screens)
                {
                    if (!s) continue;
                    if (!seen.TryGetValue(s, out var tr)) seen[s] = tr = new Track();
                    var r = s.Round;
                    if (r == null) { tr.round = null; tr.t = 0; tr.stage = 0; continue; }
                    if (!ReferenceEquals(r, tr.round)) { tr.round = r; tr.t = 0; tr.stage = 0; }
                    else tr.t += dt;
                    if (quiet()) continue;
                    switch (r)
                    {
                        case SlotRound:
                            if (tr.stage == 0) { tr.stage = 1; Emit(p, "slot", .45f, 1, true); }
                            break;
                        case RocketRound:
                            if (tr.stage == 0 && tr.t >= .15f) { tr.stage = 1; Emit(p, "rocket", .4f, 1, true); }
                            break;
                        case MinesRound m:
                            float boxTime = Mathf.Min(.3f, 1.7f / Mathf.Max(1, m.opened));
                            float end = .1f + m.opened * boxTime;
                            int open = Mathf.Clamp(Mathf.CeilToInt((tr.t - .1f) / boxTime), 0, m.opened);
                            if (!m.Won && tr.t < end) open = Mathf.Min(open, m.opened - 1);
                            if (open > tr.stage)
                            {
                                bool first = tr.stage == 0;
                                tr.stage = open;
                                bool boom = !m.Won && open == m.opened;
                                float pitch = boom ? .78f : .94f + Mathf.Min(open - 1, 6) * .04f;
                                Emit(p, "mine", .42f, pitch, first);
                            }
                            break;
                        case PlinkoRound pk: // her çivi bir tık, kutunun dibi tok
                            int taps = PlinkoBoard.Taps(pk, tr.t);
                            if (taps > tr.stage) { bool first = tr.stage == 0, home = taps > PlinkoBoard.Rows; tr.stage = taps; Emit(p, "peg", home ? .42f : .34f, home ? .62f : 1.08f - taps * .025f, first); }
                            break;
                        case PokerRound pr:
                            if (tr.stage == 0 && tr.t >= .08f) { tr.stage = 1; Emit(p, "beep", .4f, 1, true); }
                            else if (tr.stage == 1 && pr.held != 31 && tr.t >= 1.13f) { tr.stage = 2; Emit(p, "beep", .36f, 1.12f, false); }
                            break;
                    }
                }
            }
            if (seen.Count > 32)
            {
                gone.Clear();
                foreach (var s in seen.Keys) if (!s) gone.Add(s);
                foreach (var s in gone) seen.Remove(s);
            }
        }

        void Emit(PlacedItem machine, string sound, float loud, float pitch, bool main)
        {
            if (machine == Ear) close(sound, machine.transform.position, loud, pitch);
            else if (main) far(sound, machine.transform.position, loud, pitch);
        }
    }
}
