using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>Dalga 1 temel efektleri (D-19). Müzik backlog'dadır.</summary>
    public enum SfxKind
    {
        CardDeal = 0,
        DiceRoll = 1,
        ChipStack = 2,
        SlotSpin = 3,
        Jackpot = 4,
        UiClick = 5,
        CashRegister = 6,
        // RP-5 juice tetikleri (mevcut numaralar korunur, yeni türler sona eklenir).
        Coin = 8,
        WinJingle = 9,
        Error = 10,
        Confirm = 11,
        Open = 12,
        Close = 13,
        Select = 14,
        Siren = 15,
        CardPlace = 16,
        ChipLay = 17,
        // FP-6: varyasyonlu kumarhane sesleri (mevcut numaralar korunur).
        CardSlide = 18,
        CardShuffle = 19,
        ChipHandle = 20,
        ChipCollide = 21,
        Payout = 22,
        DiceShake = 23,
        DiceThrow = 24
    }

    public enum AmbienceKind
    {
        None = 0,
        StreetRain = 1
    }

    /// <summary>FP-6: ayni olay icin birden fazla klip havuzu (SceneBuilder doldurur).</summary>
    [Serializable]
    public class SfxClipPool
    {
        public SfxKind kind;
        public AudioClip[] clips;
    }

    /// <summary>
    /// Ses yöneticisi: Inspector'daki klip yuvalarından çalar; klip atanmamışsa
    /// sessizce geçer (uyarı bir kez yazılır). Klipler entegrasyonda
    /// Assets/_Project/Audio/SFX ve Assets/_Project/Audio/Kenney/CasinoAudio
    /// altındaki Kenney casino paketi dosyalarından atanır; SceneBuilder yol
    /// bulursa doldurur, bulamazsa boş bırakır.
    /// FP-6: her olay icin 2-6 kliplik varyasyon havuzu (SfxKind basina) ve
    /// ±%6 pitch varyasyonu; mekan gecesi Open fazinda 3-8 sn arayla dusuk
    /// sesli rastgele masa ambiyansi (kart/fis) calar.
    /// GameSession gibi kalıcıdır (DontDestroyOnLoad), sahne kopyası yok edilir.
    /// BUG-R2-01: yinelenen örnek yalnızca bileşenini yok eder (Destroy(this));
    /// SceneBuilder bu bileşeni Systems'ten ayrı "Audio" köküne koyar, böylece
    /// tekrar hiçbir zaman yöneticileri paylaşan GameObject'i silmez.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const float PitchVariance = 0.06f;
        private const int SfxSourceCount = 4;
        private const float TableAmbienceMinInterval = 3f;
        private const float TableAmbienceMaxInterval = 8f;
        private const float TableAmbienceMinVolume = 0.16f;
        private const float TableAmbienceMaxVolume = 0.28f;

        private static readonly SfxKind[] TableAmbienceKinds =
        {
            SfxKind.CardPlace, SfxKind.CardSlide, SfxKind.ChipLay,
            SfxKind.ChipHandle, SfxKind.ChipStack, SfxKind.ChipCollide
        };

        [SerializeField] private AudioClip cardDealClip;
        [SerializeField] private AudioClip diceRollClip;
        [SerializeField] private AudioClip chipStackClip;
        [SerializeField] private AudioClip slotSpinClip;
        [SerializeField] private AudioClip jackpotClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip cashRegisterClip;
        [SerializeField] private AudioClip streetRainClip;
        // RP-5 juice ses yuvaları (SceneBuilder'ın atmosfer kurulumu doldurur; boşsa sessiz).
        [SerializeField] private AudioClip coinClip;
        [SerializeField] private AudioClip winJingleClip;
        [SerializeField] private AudioClip errorClip;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip selectClip;
        [SerializeField] private AudioClip sirenClip;
        [SerializeField] private AudioClip cardPlaceClip;
        [SerializeField] private AudioClip chipLayClip;
        // FP-6: olay basina varyasyon havuzlari (SceneBuilder doldurur; bossa tek klibe duser).
        [SerializeField] private SfxClipPool[] sfxPools;

        [SerializeField] private float masterVolume = 1f;
        [SerializeField] private float sfxVolume = 1f;

        private AudioSource[] _sfxSources;
        private int _sfxSourceCursor;
        private AudioSource _ambienceSource;
        private bool _warnedMissing;
        private readonly Dictionary<SfxKind, AudioClip[]> _poolCache = new Dictionary<SfxKind, AudioClip[]>();
        private System.Random _rng;
        private float _tableAmbienceTimer;
        private bool _tableAmbienceActive;

        public float MasterVolume { get { return masterVolume; } }
        public float SfxVolume { get { return sfxVolume; } }
        public bool IsAmbiencePlaying { get { return _ambienceSource != null && _ambienceSource.isPlaying; } }
        /// <summary>FP-6: mekan gecesi Open fazinda masa ambiyansi zamanlayicisi etkin mi?</summary>
        public bool IsTableAmbienceActive { get { return _tableAmbienceActive; } }

        private void Awake()
        {
            if (SingletonGuard.Decide(Instance, this) == DuplicateSingletonAction.DestroyComponentOnly)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _rng = new System.Random(unchecked(Environment.TickCount * 397) ^ Guid.NewGuid().GetHashCode());
            _sfxSources = new AudioSource[SfxSourceCount];
            for (int i = 0; i < SfxSourceCount; i++)
            {
                // FP-6: her tek-atim icin ayri kaynak; pitch varyasyonu calan diger
                // sesleri bozmasin ve ust uste binen fis/kart sesleri kesilmesin.
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                _sfxSources[i] = source;
            }
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;
            RebuildPoolCache();
            LoadVolumes();
        }

        private void Update()
        {
            UpdateTableAmbience(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            ApplyVolumes();
            PlayerPrefs.SetFloat("he_vol_master", masterVolume);
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplyVolumes();
            PlayerPrefs.SetFloat("he_vol_sfx", sfxVolume);
        }

        public void PlaySfx(SfxKind kind)
        {
            PlaySfx(kind, 1f);
        }

        public void PlaySfx(SfxKind kind, float volumeScale)
        {
            if (_sfxSources == null) return;
            AudioClip clip = GetClip(kind);
            if (clip == null)
            {
                WarnMissingOnce(kind.ToString());
                return;
            }
            PlayClip(clip, volumeScale);
        }

        public void PlayCard() { PlaySfx(SfxKind.CardDeal); }
        public void PlayDice() { PlaySfx(SfxKind.DiceRoll); }
        public void PlayChip() { PlaySfx(SfxKind.ChipStack); }
        public void PlaySlotSpin() { PlaySfx(SfxKind.SlotSpin); }
        public void PlayJackpot() { PlaySfx(SfxKind.Jackpot); }
        public void PlayUiClick() { PlaySfx(SfxKind.UiClick); }
        public void PlayCashRegister() { PlaySfx(SfxKind.CashRegister); }
        // RP-5 tetik kancaları: metin/efekt bileşenleri sese doğrudan buradan erişir.
        public void PlayCoin() { PlaySfx(SfxKind.Coin); }
        public void PlayWinJingle() { PlaySfx(SfxKind.WinJingle); }
        public void PlayError() { PlaySfx(SfxKind.Error); }
        public void PlayConfirm() { PlaySfx(SfxKind.Confirm); }
        public void PlayOpen() { PlaySfx(SfxKind.Open); }
        public void PlayClose() { PlaySfx(SfxKind.Close); }
        public void PlaySelect() { PlaySfx(SfxKind.Select); }
        public void PlaySiren() { PlaySfx(SfxKind.Siren); }
        public void PlayCardPlace() { PlaySfx(SfxKind.CardPlace); }
        public void PlayCardPlace(float volumeScale) { PlaySfx(SfxKind.CardPlace, volumeScale); }
        public void PlayChipLay() { PlaySfx(SfxKind.ChipLay); }
        public void PlayChipLay(float volumeScale) { PlaySfx(SfxKind.ChipLay, volumeScale); }
        // FP-6 varyasyonlu kumarhane olaylari.
        public void PlayCardSlide() { PlaySfx(SfxKind.CardSlide); }
        public void PlayCardShuffle() { PlaySfx(SfxKind.CardShuffle); }
        public void PlayChipHandle() { PlaySfx(SfxKind.ChipHandle); }
        public void PlayChipCollide() { PlaySfx(SfxKind.ChipCollide); }
        public void PlayWinPayout() { PlaySfx(SfxKind.Payout); }
        public void PlayWinPayout(float volumeScale) { PlaySfx(SfxKind.Payout, volumeScale); }
        public void PlayDiceShake() { PlaySfx(SfxKind.DiceShake); }

        public bool HasClip(SfxKind kind)
        {
            return GetClip(kind) != null;
        }

        public void StartAmbience(AmbienceKind kind)
        {
            if (_ambienceSource == null || kind == AmbienceKind.None) return;
            AudioClip clip = kind == AmbienceKind.StreetRain ? streetRainClip : null;
            if (clip == null)
            {
                WarnMissingOnce("Ambience:" + kind);
                return;
            }
            if (_ambienceSource.clip == clip && _ambienceSource.isPlaying) return;
            _ambienceSource.clip = clip;
            _ambienceSource.Play();
        }

        public void StopAmbience()
        {
            if (_ambienceSource != null) _ambienceSource.Stop();
        }

        public AudioClip GetClip(SfxKind kind)
        {
            if (_rng == null) _rng = new System.Random();
            AudioClip[] pool;
            if (TryGetPool(kind, out pool))
            {
                return pool[_rng.Next(pool.Length)];
            }
            return GetLegacyClip(kind);
        }

        private AudioClip GetLegacyClip(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.CardDeal: return cardDealClip != null ? cardDealClip : cardPlaceClip;
                case SfxKind.DiceRoll: return diceRollClip;
                case SfxKind.ChipStack: return chipStackClip;
                case SfxKind.SlotSpin: return slotSpinClip != null ? slotSpinClip : chipStackClip;
                case SfxKind.Jackpot: return jackpotClip != null ? jackpotClip : winJingleClip;
                case SfxKind.UiClick: return uiClickClip;
                case SfxKind.CashRegister: return cashRegisterClip != null ? cashRegisterClip : coinClip;
                case SfxKind.Coin: return coinClip;
                case SfxKind.WinJingle: return winJingleClip;
                case SfxKind.Error: return errorClip;
                case SfxKind.Confirm: return confirmClip;
                case SfxKind.Open: return openClip;
                case SfxKind.Close: return closeClip;
                case SfxKind.Select: return selectClip;
                case SfxKind.Siren: return sirenClip;
                case SfxKind.CardPlace: return cardPlaceClip;
                case SfxKind.ChipLay: return chipLayClip;
                // FP-6: havuz henuz baglanmamis (eski sahne) ise tek klibe dus.
                case SfxKind.CardSlide: return cardPlaceClip != null ? cardPlaceClip : cardDealClip;
                case SfxKind.CardShuffle: return cardDealClip;
                case SfxKind.ChipHandle: return chipLayClip != null ? chipLayClip : chipStackClip;
                case SfxKind.ChipCollide: return chipStackClip;
                case SfxKind.Payout: return chipStackClip;
                case SfxKind.DiceShake: return diceRollClip;
                case SfxKind.DiceThrow: return diceRollClip;
                default: return null;
            }
        }

        /// <summary>SceneBuilder klip yuvalarını yol bazlı doldururken kullanır.</summary>
        public void SetClip(SfxKind kind, AudioClip clip)
        {
            switch (kind)
            {
                case SfxKind.CardDeal: cardDealClip = clip; break;
                case SfxKind.DiceRoll: diceRollClip = clip; break;
                case SfxKind.ChipStack: chipStackClip = clip; break;
                case SfxKind.SlotSpin: slotSpinClip = clip; break;
                case SfxKind.Jackpot: jackpotClip = clip; break;
                case SfxKind.UiClick: uiClickClip = clip; break;
                case SfxKind.CashRegister: cashRegisterClip = clip; break;
                case SfxKind.Coin: coinClip = clip; break;
                case SfxKind.WinJingle: winJingleClip = clip; break;
                case SfxKind.Error: errorClip = clip; break;
                case SfxKind.Confirm: confirmClip = clip; break;
                case SfxKind.Open: openClip = clip; break;
                case SfxKind.Close: closeClip = clip; break;
                case SfxKind.Select: selectClip = clip; break;
                case SfxKind.Siren: sirenClip = clip; break;
                case SfxKind.CardPlace: cardPlaceClip = clip; break;
                case SfxKind.ChipLay: chipLayClip = clip; break;
            }
        }

        /// <summary>FP-6: bir olay icin varyasyon havuzunu baglar (SceneBuilder cagirir).</summary>
        public void SetVariationClips(SfxKind kind, AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            var filtered = new List<AudioClip>(clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && !filtered.Contains(clips[i])) filtered.Add(clips[i]);
            }
            if (filtered.Count == 0) return;
            if (sfxPools == null) sfxPools = new SfxClipPool[0];
            for (int i = 0; i < sfxPools.Length; i++)
            {
                if (sfxPools[i] != null && sfxPools[i].kind == kind)
                {
                    sfxPools[i].clips = filtered.ToArray();
                    RebuildPoolCache();
                    return;
                }
            }
            var next = new SfxClipPool[sfxPools.Length + 1];
            Array.Copy(sfxPools, next, sfxPools.Length);
            next[next.Length - 1] = new SfxClipPool { kind = kind, clips = filtered.ToArray() };
            sfxPools = next;
            RebuildPoolCache();
        }

        private void RebuildPoolCache()
        {
            _poolCache.Clear();
            if (sfxPools == null) return;
            for (int i = 0; i < sfxPools.Length; i++)
            {
                SfxClipPool entry = sfxPools[i];
                if (entry == null || entry.clips == null || entry.clips.Length == 0) continue;
                var valid = new List<AudioClip>(entry.clips.Length);
                for (int j = 0; j < entry.clips.Length; j++)
                {
                    if (entry.clips[j] != null) valid.Add(entry.clips[j]);
                }
                if (valid.Count > 0) _poolCache[entry.kind] = valid.ToArray();
            }
        }

        private bool TryGetPool(SfxKind kind, out AudioClip[] pool)
        {
            if (_poolCache.Count == 0 && sfxPools != null && sfxPools.Length > 0) RebuildPoolCache();
            if (_poolCache.TryGetValue(kind, out pool) && pool != null && pool.Length > 0) return true;
            pool = null;
            return false;
        }

        private void PlayClip(AudioClip clip, float volumeScale)
        {
            if (clip == null || _sfxSources == null || _sfxSources.Length == 0) return;
            if (_rng == null) _rng = new System.Random();
            AudioSource source = _sfxSources[_sfxSourceCursor % _sfxSources.Length];
            _sfxSourceCursor = (_sfxSourceCursor + 1) % _sfxSources.Length;
            // ±%6 pitch varyasyonu: ayni ses tekrarinda robotik tekrar hissini kirar.
            source.pitch = 1f + ((float)_rng.NextDouble() * 2f - 1f) * PitchVariance;
            source.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        private void UpdateTableAmbience(float dt)
        {
            GameSession session = GameSession.Instance;
            GameState state = session != null ? session.State : null;
            bool venueOpen = state != null
                && state.CurrentMode == NightMode.Venue
                && state.CurrentPhase == NightPhase.Open;
            if (!venueOpen)
            {
                _tableAmbienceActive = false;
                _tableAmbienceTimer = 0f;
                return;
            }
            if (!_tableAmbienceActive)
            {
                _tableAmbienceActive = true;
                _tableAmbienceTimer = NextTableAmbienceDelay();
                return;
            }
            if (dt < 0f) dt = 0f;
            if (dt > 0.25f) dt = 0.25f;
            _tableAmbienceTimer -= dt;
            if (_tableAmbienceTimer > 0f) return;
            PlayTableAmbienceBlip();
            _tableAmbienceTimer = NextTableAmbienceDelay();
        }

        private float NextTableAmbienceDelay()
        {
            if (_rng == null) _rng = new System.Random();
            return TableAmbienceMinInterval
                + (float)_rng.NextDouble() * (TableAmbienceMaxInterval - TableAmbienceMinInterval);
        }

        private void PlayTableAmbienceBlip()
        {
            if (_sfxSources == null || _sfxSources.Length == 0) return;
            if (_rng == null) _rng = new System.Random();
            // Kisik sesli, rastgele kart/fis sesi: gece boyunca masalarda oyun oynandigi hissi.
            SfxKind kind = TableAmbienceKinds[_rng.Next(TableAmbienceKinds.Length)];
            AudioClip clip = GetClip(kind);
            if (clip == null) return;
            float volume = TableAmbienceMinVolume
                + (float)_rng.NextDouble() * (TableAmbienceMaxVolume - TableAmbienceMinVolume);
            PlayClip(clip, volume);
        }

        public void SetAmbienceClip(AmbienceKind kind, AudioClip clip)
        {
            if (kind == AmbienceKind.StreetRain) streetRainClip = clip;
        }

        /// <summary>Ambience klibi atanmış mı? (Ana menü varsa başlatır; yoksa sessiz.)</summary>
        public bool HasAmbienceClip(AmbienceKind kind)
        {
            return kind == AmbienceKind.StreetRain && streetRainClip != null;
        }

        private void ApplyVolumes()
        {
            float volume = Mathf.Clamp01(masterVolume * sfxVolume);
            if (_sfxSources != null)
            {
                for (int i = 0; i < _sfxSources.Length; i++)
                {
                    if (_sfxSources[i] != null) _sfxSources[i].volume = volume;
                }
            }
            if (_ambienceSource != null) _ambienceSource.volume = volume;
        }

        private void LoadVolumes()
        {
            if (PlayerPrefs.HasKey("he_vol_master")) masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("he_vol_master", 1f));
            if (PlayerPrefs.HasKey("he_vol_sfx")) sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("he_vol_sfx", 1f));
            ApplyVolumes();
        }

        private void WarnMissingOnce(string what)
        {
            if (_warnedMissing) return;
            _warnedMissing = true;
            Debug.LogWarning("[AudioManager] No clip assigned for: " + what + " (assign in Inspector or via SceneBuilder).");
        }

        public static void Click()
        {
            if (Instance != null) Instance.PlayUiClick();
        }
    }
}
