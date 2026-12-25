using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salonun sesi: oynanan eller, kapıdan giren, bardak, kasa, süren kavga ve kalabalığın uğultusu. Hesaba karışmaz, yalnız dinler.
    /// Tek tek sesler SoundKit içinde, olayların sesi EventSounds içinde, insanların hareketlerininki PeopleSounds içinde. Müzik yok (KARARLAR 38).
    public class HallSounds : GameSystem
    {
        /// Müşterinin eli oynanınca: ses, yükseklik, perde.
        static readonly Dictionary<string, (string sound, float loud, float pitch)> games = new()
        {
            ["hilo"] = ("card", .5f, 1), ["blackjack"] = ("card", .5f, 1.12f), ["poker"] = ("card", .5f, .9f), ["barbut"] = ("dice", .55f, 1),
            ["roulette"] = ("wheel", .5f, 1), ["fortune"] = ("wheel", .55f, .72f),
            ["slot"] = ("slot", .45f, 1), ["videopoker"] = ("beep", .4f, 1), ["mines"] = ("beep", .4f, .75f), ["rocket"] = ("rocket", .4f, 1),
        };
        public static string SoundOf(string game) => games.TryGetValue(game, out var s) ? s.sound : null;

        HallHum hum;
        float punch; // süren kavganın sıradaki vuruşu

        /// NightShift'ten (0) sonra: gecenin hesabı kurulmuş olsun.
        public override int Order => 15;

        bool Quiet => !hum || G.Skipping;

        public override void BuildUI(TycoonHud hud)
        {
            hum = HallHum.Attach(G);
            G.Changed += (stat, amount, _) => { if (stat == Stat.Cash && amount > 0 && G.Phase == Phase.Day) Sfx.Play("cash"); };
            G.PhaseChanged += () => { if (hum && G.Phase == Phase.Report && !G.Skipping && G.Report?.Profit > 0) hum.Later("cash", .45f); };
        }

        public override void NightStart()
        {
            punch = 0;
            if (hum) hum.people.Clear();
            if (!hum || G.Find<NightShift>()?.Sim is not { } sim) return;
            sim.Arrived += _ => { if (!Quiet) At("entry", Crowd.I.DoorInside, .6f); };
            sim.Played += (_, table, _) =>
            {
                if (!Quiet && games.TryGetValue(table.type, out var s) && World.I.items.TryGetValue(table.id, out var item) && item) Sfx.At(s.sound, item.transform.position, s.loud, s.pitch);
            };
            sim.Drank += (_, _) =>
            {
                if (Quiet) return;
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

        static void At(string sound, Vector2 p, float loud) => Sfx.At(sound, new Vector3(p.x, 0, p.y), loud);

        /// F1: her ses tek düğmeyle dinlenir.
        public override void Dev(DevMenu m)
        {
            m.Row("Crowd hum", () => hum ? $"{hum.Loud * 100:0}%" : "-");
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
            if (game.Phase is Phase.Night or Phase.Closing && !game.Skipping && !game.LightsOff && Sim.Dt > 0) people.Step(game, Time.unscaledTime);
            if (!few) few = Loop(0);
            if (!many) many = Loop(1);
            if (!few || !many) return;

            int n = game.Phase is Phase.Night or Phase.Closing && !game.Skipping ? Crowd.I.Count(Role.Guest) : 0;
            var (want, dense) = Of(n);
            if (game.LightsOff) want *= .06f;
            else if (PauseMenu.On) want = 0;
            else if (Sim.Dt == 0) want *= .45f; // kart, duraklatma ya da ara sahne
            loud = Mathf.MoveTowards(loud, want, Time.unscaledDeltaTime * (game.LightsOff ? 3 : .7f));

            float all = Sfx.Muted ? 0 : loud * Most;
            few.volume = all * (1 - dense * .6f);
            many.volume = all * dense;
        }
    }
}
