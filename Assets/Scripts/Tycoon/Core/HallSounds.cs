using System;
using System.Collections.Generic;
using System.Globalization;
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
        public static string SoundOf(string game) => games.TryGetValue(game, out var s) ? s.sound : GamePacks.Of(game)?.HandSound ?? TableSounds.Of(game);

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
                foreach (var p in World.I.items.Values) if (Bars.CanServe(p.data)) { Sfx.At("glass", p.transform.position, .5f); return; }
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
            m.Row("Room tone", () => hum ? $"{hum.RoomLoud * 100:0}%{(hum.HasClock ? " (clock)" : "")}" : "-");
            m.Row("Hum pitch", () => hum ? $"{hum.Pitch.ToString("0.00", CultureInfo.InvariantCulture)}x{(hum.Hushing ? " (hush)" : "")}" : "-");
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

    /// Kalabalığın uğultusu ve boş salonun oda tonu (#898): az misafirde uğultu susar, oda tonu öne çıkar;
    /// ısı 60 (Hot) ve üstünde uğultu kalınlaşıp arada yumuşakça duraksar, ısı düşük ve keyif yüksekken canlı döner.
    /// Işıklar kapanınca, gece atlanınca, gündüz/harita/raporda, duraklat menüsünde ve Crowd 0'da tamamen susar.
    public class HallHum : MonoBehaviour
    {
        /// En kalabalık salonun uğultu yüksekliği. Olay sesleri üstünde duyulsun diye düşük.
        public const float Most = .3f;
        /// Oda tonunun en yüksek sesi: kalabalık uğultusunun yarısından az.
        public const float RoomMost = .11f;
        /// Saat tıkırtısının en yüksek sesi (oda tonuyla ve kamera uzaklığıyla çarpılır).
        public const float ClockMost = .14f;
        /// Uğultu bu sayının altında neredeyse susar, FullGuests'e kadar yumuşak geçer.
        public const int QuietGuests = 10, FullGuests = 20;
        /// Isı Hot eşiğinde ve üstünde uğultunun perdesi (en çok %9 düşer).
        public const float LowPitchAtHot = .96f, LowestPitch = .91f;
        /// Isı düşük ve keyif yüksekken uğultunun en çok yükseleceği perde (+%3,5).
        public const float HighPitchBoost = .035f;
        /// Keyif bu eşikten sonra canlı duyulur.
        public const float HighJoyFrom = 60f;
        /// Gerginlikte kısa kısılma aralığı (saniye).
        public const float HushMinSeconds = .4f, HushMaxSeconds = .8f;
        /// Saat eşyasının katalog anahtarı, tarama ve tıkırtı aralığı (saniye).
        public const string ClockKey = "clock";
        public const float ClockScanGap = 1f, ClockTickGap = 1f;

        /// Saf ton hesabı sonucu: uğultu, kalabalık payı, oda tonu, perde ve gerginlik duraksama payı.
        public readonly struct Tone
        {
            public readonly float hum, dense, room, pitch, hush;
            public Tone(float hum, float dense, float room, float pitch, float hush) =>
                (this.hum, this.dense, this.room, this.pitch, this.hush) = (hum, dense, room, pitch, hush);
        }

        /// Hareketlerin sesi: gece ve kapanışta. Kapanışta GameSystem.Tick çağrılmadığı için buradan yürür.
        internal readonly PeopleSounds people = new();
        /// Masaların görünen eli.
        internal readonly TableSounds tables = new();
        /// Makinelerin ekranda görünen eli: makara, roket, mayın kutusu, poker kartı.
        internal readonly MachineSounds machines = new();
        /// Şafakta uyanan sokak.
        internal readonly MorningSounds morning = new();
        /// Şafak sökerken uğultu bu kadar kısılır.
        const float DawnHush = .5f;

        Game game;
        AudioSource few, many, roomSrc, streetSrc, clockSrc;
        AudioClip clockClip;
        PlacedItem clockItem;
        readonly System.Random dice = new(898); // oyunun zarını (G.Dice) ve UnityEngine.Random'ı hiç kullanmaz
        string later;
        float laterAt, loud, roomLoud, pitch = 1, dip = 1, cheer = 1, humFade = 1, roomFade = 1;
        float hushWait = 2.5f, hushLeft, cueLeft, nextClockScan, nextClockTick;
        bool tickTock;

        /// Yaklaşan polis/hileci ipucunda ortam sesi kısa süreliğine ağırlaşır (#1293).
        public const float CuePitchShare = .92f, CueDip = .62f;

        /// Şu anki uğultu yüksekliği, 0-1.
        public float Loud => loud;
        /// Şu anki oda tonu yüksekliği, 0-1.
        public float RoomLoud => roomLoud;
        /// Şu anki uğultu perdesi.
        public float Pitch => pitch;
        /// Gerginlik kısılması şu an sürüyor mu?
        public bool Hushing => hushLeft > 0;
        /// Yaklaşma ipucu ağırlaşması şu an sürüyor mu?
        public bool Cueing => cueLeft > 0;
        /// Ortam sesini kısa süreliğine ağırlaştırır (#1293).
        public void CueHeavy(float seconds = 3.2f) => cueLeft = Mathf.Max(cueLeft, seconds);
        /// Yaklaşma ipucu varken uğultunun hedef perdesi.
        public static float ApproachPitch(float basePitch, float cueSeconds) => cueSeconds > 0 ? Mathf.Min(basePitch, basePitch * CuePitchShare) : basePitch;
        /// Yaklaşma ipucu varken uğultunun hedef kısılması.
        public static float ApproachDip(float baseDip, float cueSeconds) => cueSeconds > 0 ? Mathf.Min(baseDip, CueDip) : baseDip;
        /// Salonda gerçekten Saat eşyası var mı?
        public bool HasClock => clockItem && clockItem.data != null && clockItem.data.type == ClockKey;

        /// n müşterinin ham uğultusu: bütünün yüksekliği ve kalabalık kaydının payı. İkisi de 0-1.
        public static (float loud, float dense) Of(int n) => (1 - Mathf.Exp(-n / 14f), Mathf.InverseLerp(4, 24, n));

        /// Saf hesap: misafir sayısı, ısı (0-100) ve keyif (0-100) -> uğultu, oda tonu, perde ve duraksama payı.
        public static Tone Mix(int guests, float heat, float satisfaction)
        {
            int n = Math.Max(0, guests);
            var (baseHum, dense) = Of(n);

            // 10'dan az misafirde uğultu neredeyse susar, 10 ile 20 arasında yumuşak geçer
            float gate;
            if (n <= 0) gate = 0;
            else if (n < QuietGuests) gate = Mathf.Lerp(.02f, .08f, n / (float)QuietGuests);
            else if (n < FullGuests) gate = Mathf.Lerp(.08f, 1f, Mathf.SmoothStep(0, 1, (n - QuietGuests) / (float)(FullGuests - QuietGuests)));
            else gate = 1f;
            float hum = baseHum * gate;

            // Misafir arttıkça oda tonu geri çekilir
            float room = Mathf.Lerp(1f, .1f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 22, n)));

            // Isı 60 (Hot) ve üstünde kalınlaşır ve duraksar; ısı düşük ve keyif yüksekken hafifçe canlanır
            float wantPitch, hush;
            if (heat >= PoliceNumbers.RaidHot)
            {
                float hot = Mathf.InverseLerp(PoliceNumbers.RaidHot, 100f, heat);
                wantPitch = Mathf.Lerp(LowPitchAtHot, LowestPitch, hot);
                hush = Mathf.Lerp(.35f, 1f, hot);
            }
            else
            {
                float cool = 1f - Mathf.InverseLerp(PoliceNumbers.RaidWarn, PoliceNumbers.RaidHot, heat);
                float joy = Mathf.InverseLerp(HighJoyFrom, 100f, satisfaction);
                wantPitch = 1f + HighPitchBoost * cool * joy;
                hush = 0;
            }
            return new Tone(hum, dense, room, wantPitch, hush);
        }

        /// Kapanışta tıklayıp geçince ses tek karede kesilmesin diye yumuşak sönümleme (#1280).
        public static float StepClosingFade(float current, float target, float dt) =>
            target < current ? Mathf.MoveTowards(current, target, dt * 4.5f) : target;
        /// Faz ve duraklatmaya göre ses kapısı: gündüz, harita, rapor, gece atlama, ışık kapalı, duraklat menüsü, sessiz ve Crowd 0'da 0; kartta 0,45.
        public static float Gate(Phase phase, bool skipping, bool lightsOff, bool pauseMenu, bool paused, bool muted, float crowdLevel)
        {
            if (phase is not (Phase.Night or Phase.Closing) || skipping || lightsOff || pauseMenu || muted || crowdLevel <= 0) return 0;
            return paused ? .45f : 1f;
        }

        /// Kamera balinanın masasındayken uğultudan kalan pay (#923).
        public const float LookShare = .3f;
        /// Salonun kısılması tek yerden: nefes ya da gerginlik (held) ile yakın çekim (look, 0-1) çarpılmaz, hangisi kısıksa o geçerlidir.
        public static float Duck(float held, float look, float share = LookShare) => look <= 0 ? held : Mathf.Min(held, Mathf.Lerp(1, share, look));
        /// Çekim yarıda kesilse de ses sıçramaz: bir saniyede en çok bu kadar değişir.
        public const float LookSpeed = 3;
        /// Kamera masaya vardıktan bu kadar sonra kazananın sevinci duyulur; önce fişler.
        const float JoyAfter = .35f;
        float look, landed;

        /// Kamera masaya varınca önce fişler, sonra kazananın sevinci.
        void Front(float dt)
        {
            look = Mathf.MoveTowards(look, TableLook.Focus, dt * LookSpeed);
            if (!TableLook.Landed) { landed = 0; return; }
            float before = landed;
            landed += dt;
            if (before == 0) tables.Front(TableLook.At.item);
            if (before < JoyAfter && landed >= JoyAfter && !TableLook.Catching) people.Front(TableLook.At.Pos);
        }

        /// Gerginlik duraksamasında uğultunun ineceği çarpan (0-1).
        public static float HushDepth(float hush) => hush <= 0 ? 1f : Mathf.Lerp(.58f, .38f, Mathf.Clamp01(hush));

        /// Salondaki saat tıkırtısının ses yüksekliği: saat yoksa, oda tonu kapalıysa ya da kamera uzaksa 0.
        public static float ClockVolume(bool hasClock, float roomLevel, float near, float crowdLevel, bool muted)
        {
            if (!hasClock || muted || crowdLevel <= 0 || roomLevel <= .02f || near <= .02f) return 0;
            return roomLevel * ClockMost * Mathf.Clamp01(near) * Mathf.Clamp01(crowdLevel);
        }

        /// Salondaki saat eşyaları ("clock") arasından kameraya en yakınını bulur. Yoksa null.
        public static PlacedItem FindNearestClock(IEnumerable<PlacedItem> items, Func<Vector3, float> near)
        {
            if (items == null) return null;
            PlacedItem best = null;
            float most = -1;
            foreach (var p in items)
            {
                if (!p || p.data == null || p.data.type != ClockKey) continue;
                float d = near != null ? near(p.transform.position) : 1;
                if (d > most) (best, most) = (p, d);
            }
            return best;
        }

        // beş kayıt bir kere, arka planda üretilir: oyun açılırken beklenmez
        static Task<float[]>[] making;
        // WebGL'de iş parçacığı yok: kayıtlar ilk gerektiğinde, karede en fazla bir tane, sırayla üretilir
        static readonly float[][] raw = new float[5][];
        static int rawFrame = -1;
        static readonly AudioClip[] clips = new AudioClip[5];
        static readonly string[] clipNames = { "few", "many", "room", "street", "clock" };

        public static HallHum Attach(Game game)
        {
            var h = new GameObject("HallHum").AddComponent<HallHum>();
            h.game = game;
            h.tables.quiet = () => Game.I != game || game.Skipping;
            h.machines.quiet = () => Game.I != game || game.Skipping;
            h.machines.slots = () => game.Find<BigPot>()?.Hush ?? 1;
            h.people.moment = (sound, at, loud) => Sfx.Now(sound, at, loud * ClosingLights.Sound(ClosingSound.Bar));
            if (!WebGLCompat.On) making ??= new[]
            {
                Task.Run(() => SoundKit.Hum(false)),
                Task.Run(() => SoundKit.Hum(true)),
                Task.Run(() => SoundKit.RoomTone()),
                Task.Run(() => SoundKit.StreetBed()),
                Task.Run(() => SoundKit.ClockTick()),
            };
            return h;
        }

        internal void Later(string sound, float seconds) => (later, laterAt) = (sound, Time.unscaledTime + seconds);

        /// WebGL: karede en fazla bir kayıt üretir; hazır olmayan kayıt null döner, oyun beklemez.
        static float[] Raw(int i)
        {
            if (raw[i] != null) return raw[i];
            if (Time.frameCount == rawFrame) return null;
            rawFrame = Time.frameCount;
            return raw[i] = i switch
            {
                0 => SoundKit.Hum(false),
                1 => SoundKit.Hum(true),
                2 => SoundKit.RoomTone(),
                3 => SoundKit.StreetBed(),
                _ => SoundKit.ClockTick(),
            };
        }

        AudioClip Clip(int i)
        {
            if (!clips[i])
            {
                float[] d;
                if (WebGLCompat.On) d = Raw(i);
                else d = making != null && making[i].IsCompletedSuccessfully ? making[i].Result : null;
                if (d == null) return null;
                clips[i] = AudioClip.Create(clipNames[i], d.Length, 1, Synth.Hz, false);
                clips[i].SetData(d, 0);
                if (WebGLCompat.On) raw[i] = null;
                else if (making != null) { making[i] = null; if (System.Array.TrueForAll(making, t => t == null)) making = null; }
            }
            return clips[i];
        }

        AudioSource Loop(int i)
        {
            if (Clip(i) is not { } c) return null;
            var s = gameObject.AddComponent<AudioSource>();
            (s.clip, s.loop, s.spatialBlend, s.volume) = (c, true, 0, 0);
            s.Play();
            return s;
        }

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            Front(dt);
            if (later != null && now >= laterAt) { Sfx.Play(later); later = null; }
            if (game.Phase is Phase.Night or Phase.Closing && !game.Skipping && !game.LightsOff && Sim.Dt > 0) { people.Step(game, now); tables.Step(World.I.items.Values); }
            if (World.I && !game.Skipping && !game.LightsOff && Sim.Dt > 0) machines.Step(World.I.items.Values, Sim.Dt);
            if (game.Phase != Phase.Night) morning.Clear();
            else if (!game.Skipping && !game.LightsOff && !PauseMenu.On && Sim.Dt > 0) morning.Step(game.Dawn, now, game.OnBoat);
            if (!few) few = Loop(0);
            if (!many) many = Loop(1);
            if (!roomSrc) roomSrc = Loop(2);
            if (!streetSrc) streetSrc = Loop(3);
            if (!clockClip) clockClip = Clip(4);
            if (clockClip && !clockSrc)
            {
                clockSrc = gameObject.AddComponent<AudioSource>();
                (clockSrc.clip, clockSrc.loop, clockSrc.spatialBlend, clockSrc.playOnAwake, clockSrc.volume) = (clockClip, false, 0, false, 0);
            }
            if (!few || !many) return;

            float crowdLevel = Sfx.Level(SoundPart.Crowd);
            bool inHall = game.Phase is Phase.Night or Phase.Closing && !game.Skipping;
            int n = inHall && Crowd.I ? Crowd.I.Count(Role.Guest) : 0;
            var tone = Mix(n, game.Get(Stat.Heat), game.Get(Stat.Satisfaction));
            float gate = Gate(game.Phase, game.Skipping, game.LightsOff, PauseMenu.On, Sim.Dt == 0 && !TableLook.On, Sfx.Muted, crowdLevel); // yakın çekimde kısan Duck'tır

            float wantHum = tone.hum * gate;
            float wantRoom = tone.room * gate;
            if (game.Skipping || Sfx.Muted || crowdLevel <= 0)
            {
                loud = roomLoud = 0;
                hushLeft = 0;
                cueLeft = 0;
                dip = 1;
            }
            else
            {
                float speed = game.LightsOff || PauseMenu.On ? 3f : .7f;
                loud = Mathf.MoveTowards(loud, wantHum, dt * speed);
                roomLoud = Mathf.MoveTowards(roomLoud, wantRoom, dt * speed);
            }

            if (cueLeft > 0) cueLeft = Mathf.Max(0, cueLeft - dt);

            // gerginlikte yumuşak perde kayması ve arada 0,4-0,8 sn kısılma
            float wantPitch = ApproachPitch(tone.pitch, cueLeft);
            pitch = Mathf.MoveTowards(pitch, wantPitch, dt * (cueLeft > 0 ? .28f : .14f));
            float wantDip = 1f;
            if (tone.hush > 0 && gate >= 1f && loud > .04f && !TableLook.On)
            {
                if (hushLeft > 0)
                {
                    hushLeft -= dt;
                    wantDip = HushDepth(tone.hush);
                }
                else if ((hushWait -= dt) <= 0)
                {
                    hushLeft = HushMinSeconds + (float)dice.NextDouble() * (HushMaxSeconds - HushMinSeconds);
                    float minGap = Mathf.Lerp(7f, 3.5f, tone.hush), maxGap = Mathf.Lerp(11f, 6f, tone.hush);
                    hushWait = minGap + (float)dice.NextDouble() * (maxGap - minGap);
                    wantDip = HushDepth(tone.hush);
                }
            }
            else
            {
                hushLeft = 0;
                if (tone.hush <= 0) hushWait = 2.5f;
            }
            wantDip = ApproachDip(wantDip, cueLeft);
            dip = Mathf.MoveTowards(dip, wantDip, dt * 2.2f);

            // şafakta kısılır; kapanışta uğultu barla, odanın sesi müzikle birlikte susar (#917). Skip edilince tek karede kesilmez (#1280).
            bool closing = game.Phase == Phase.Closing;
            float dawn = 1 - DawnHush * game.Dawn;
            float wantHumLeft = dawn * (closing ? ClosingLights.Sound(ClosingSound.Bar) : 1) * MoveFeel.Sound(ClosingSound.Bar); // sessiz saatte uğultu çekilir (#919)
            float wantRoomLeft = closing ? ClosingLights.Sound(ClosingSound.Music) : 1;
            humFade = StepClosingFade(humFade, wantHumLeft, dt);
            roomFade = StepClosingFade(roomFade, wantRoomLeft, dt);
            float humLeft = humFade, roomLeft = roomFade;
            cheer = Mathf.MoveTowards(cheer, game.Find<NightFloor>()?.Cheer.Hum ?? 1, dt * 5); // büyük kazançta nefes, sonra kısa bir kabarma (#921)
            float humAll = Sfx.Muted ? 0 : loud * Duck(dip * cheer, look) * Most * crowdLevel * humLeft;
            few.pitch = many.pitch = pitch;
            few.volume = humAll * (1 - tone.dense * .6f);
            many.volume = humAll * tone.dense;

            float roomAll = Sfx.Muted ? 0 : Duck(1, look) * roomLoud * RoomMost * crowdLevel * roomLeft;
            if (roomSrc) roomSrc.volume = roomAll * .72f;
            if (streetSrc) streetSrc.volume = game.OnBoat ? 0 : roomAll * (Rain.Snowing ? .12f : Rain.Active && !Settings.LessRain ? .18f : .28f);

            // saat eşyası her karede taranmaz, saniyede bir bakılır
            if (now >= nextClockScan)
            {
                nextClockScan = now + ClockScanGap;
                clockItem = World.I ? FindNearestClock(World.I.items.Values, Sfx.Near) : null;
            }
            if (gate <= 0 || !HasClock || !clockSrc)
            {
                if (gate <= 0 && clockSrc && clockSrc.isPlaying) clockSrc.Stop();
                nextClockTick = now + ClockTickGap;
            }
            else if (now >= nextClockTick)
            {
                nextClockTick = now + ClockTickGap;
                float vol = ClockVolume(true, Duck(1, look) * roomLoud * roomLeft, Sfx.Near(clockItem.transform.position), crowdLevel, Sfx.Muted);
                if (vol > 0)
                {
                    clockSrc.pitch = tickTock ? 1f : .93f;
                    clockSrc.volume = vol;
                    clockSrc.Play();
                    tickTock = !tickTock;
                }
            }
        }
    }

    /// Şafakta uyanan sokak (#917): kısık martılar, uzaktan bir vapur ve ilk araba. Yalnız 2. ve 3. mekânda, gece sonuna kadar açık kaldıysa (Game.Dawn).
    public sealed class MorningSounds
    {
        /// Şafağın ne kadarında hangi ses, ne kadar kısık.
        public static readonly (float dawn, string sound, float loud)[] Plan =
        {
            (.1f, "gull", .22f), (.3f, "ferry", .24f), (.52f, "gull", .3f), (.68f, "firstcar", .3f), (.86f, "gull", .26f),
        };
        /// İki ses arasında en az bu kadar gerçek saniye: hızlandırılmış gecede üst üste binmesinler.
        public const float Breath = 1.1f;

        /// Sesi çalar; o an sıra oyunun seslerindeyse false. Sokak kameranın baktığı yere bağlı değildir.
        public Func<string, float, bool> play = (sound, loud) => IsoCamera.I && Sfx.Soft(sound, IsoCamera.I.target, loud);

        int next;
        float free;

        public void Clear() => (next, free) = (0, 0);

        public void Step(float dawn, float now, bool onBoat)
        {
            if (next >= Plan.Length || dawn < Plan[next].dawn || now < free) return;
            var (_, sound, loud) = Plan[next];
            if (!(onBoat && sound == "firstcar") && !play(sound, loud)) return; // nehirde araba yok
            next++;
            free = now + Breath;
        }
    }

    /// Makinelerin ekranında görünen elin sesi (#203): makara, roket, mayın kutusu ve poker kartı tam o anda.
    /// Kulak kameraya en yakın makinededir: onun her küçük sesi, ötekilerin yalnız ana sesi duyulur. TableSounds gibi çalışır.
    public sealed class MachineSounds
    {
        /// Ağırlaşan makaranın ilk tıkı ve bir ton.
        public const float FirstTick = .8f; public static readonly float Tone = Mathf.Pow(2, 2 / 12f);
        /// Kulak, yanındaki makine bu kadar daha yakın olmadan yer değiştirmez.
        const float Stay = .12f;

        public Func<Vector3, float> near = Sfx.Near;
        /// Kulağın makinesi: tam o anda çalar. Öteki makineler: sırası gelirse çalar (Sfx.At).
        public Action<string, Vector3, float, float> close = (sound, at, loud, pitch) => Sfx.Now(sound, at, loud, pitch);
        public Action<string, Vector3, float, float> far = (sound, at, loud, pitch) => Sfx.At(sound, at, loud, pitch);
        /// Atlanan gecede makineler susar.
        public Func<bool> quiet = () => false;
        /// Slotların sesinin çarpanı: ikramiye düşerken yarıya iner (BigPot.Hush).
        public Func<float> slots = () => 1;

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
                    if (GamePacks.Of(s.type) is { } pack)
                    {
                        if (tr.stage == 0) { tr.stage = 1; Emit(p, pack.HandSound, .4f, 1, true); }
                        continue;
                    }
                    switch (r)
                    {
                        case SlotRound sr:
                            if (tr.stage == 0) { tr.stage = 1; Emit(p, "slot", .45f, 1, true); }
                            // ağırlaşan üçüncü makara: geçen her sembol bir ton yukarı, duruşu tok (#927)
                            int passed = ScreenArt.Passed(sr, tr.t);
                            if (passed >= tr.stage)
                            {
                                tr.stage = passed + 1;
                                bool stop = passed == ScreenArt.Passes;
                                Emit(p, "peg", stop ? .36f : .3f, stop ? .62f : FirstTick * Mathf.Pow(Tone, passed - 1), false);
                            }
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
                            if (taps > tr.stage) { bool first = tr.stage == 0, home = taps == PlinkoBoard.Taps(pk); tr.stage = taps; Emit(p, "peg", home ? .42f : .34f, home ? .62f : 1.08f - taps * .014f, first); }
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
            loud *= ClosingLights.Sound(ClosingSound.Machines) * MoveFeel.Sound(ClosingSound.Machines); // kapanışta önce makineler susar
            if (machine.data.type == "slot") loud *= slots();
            if (machine == Ear) close(sound, machine.transform.position, loud, pitch);
            else if (main) far(sound, machine.transform.position, loud, pitch);
        }
    }
}
