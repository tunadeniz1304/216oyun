using System;
using HouseEdge.Core;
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
        CashRegister = 6
    }

    public enum AmbienceKind
    {
        None = 0,
        StreetRain = 1
    }

    /// <summary>
    /// Ses yöneticisi: Inspector'daki klip yuvalarından çalar; klip atanmamışsa
    /// sessizce geçer (uyarı bir kez yazılır). Klipler entegrasyonda
    /// Assets/_Project/Audio/SFX altındaki Kenney casino paketi dosyalarından
    /// atanır; SceneBuilder yol bulursa doldurur, bulamazsa boş bırakır.
    /// GameSession gibi kalıcıdır (DontDestroyOnLoad), sahne kopyası yok edilir.
    /// BUG-R2-01: yinelenen örnek yalnızca bileşenini yok eder (Destroy(this));
    /// SceneBuilder bu bileşeni Systems'ten ayrı "Audio" köküne koyar, böylece
    /// tekrar hiçbir zaman yöneticileri paylaşan GameObject'i silmez.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioClip cardDealClip;
        [SerializeField] private AudioClip diceRollClip;
        [SerializeField] private AudioClip chipStackClip;
        [SerializeField] private AudioClip slotSpinClip;
        [SerializeField] private AudioClip jackpotClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip cashRegisterClip;
        [SerializeField] private AudioClip streetRainClip;

        [SerializeField] private float masterVolume = 1f;
        [SerializeField] private float sfxVolume = 1f;

        private AudioSource _sfxSource;
        private AudioSource _ambienceSource;
        private bool _warnedMissing;

        public float MasterVolume { get { return masterVolume; } }
        public float SfxVolume { get { return sfxVolume; } }
        public bool IsAmbiencePlaying { get { return _ambienceSource != null && _ambienceSource.isPlaying; } }

        private void Awake()
        {
            if (SingletonGuard.Decide(Instance, this) == DuplicateSingletonAction.DestroyComponentOnly)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;
            LoadVolumes();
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
            if (_sfxSource == null) return;
            AudioClip clip = GetClip(kind);
            if (clip == null)
            {
                WarnMissingOnce(kind.ToString());
                return;
            }
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void PlayCard() { PlaySfx(SfxKind.CardDeal); }
        public void PlayDice() { PlaySfx(SfxKind.DiceRoll); }
        public void PlayChip() { PlaySfx(SfxKind.ChipStack); }
        public void PlaySlotSpin() { PlaySfx(SfxKind.SlotSpin); }
        public void PlayJackpot() { PlaySfx(SfxKind.Jackpot); }
        public void PlayUiClick() { PlaySfx(SfxKind.UiClick); }
        public void PlayCashRegister() { PlaySfx(SfxKind.CashRegister); }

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
            switch (kind)
            {
                case SfxKind.CardDeal: return cardDealClip;
                case SfxKind.DiceRoll: return diceRollClip;
                case SfxKind.ChipStack: return chipStackClip;
                case SfxKind.SlotSpin: return slotSpinClip;
                case SfxKind.Jackpot: return jackpotClip;
                case SfxKind.UiClick: return uiClickClip;
                case SfxKind.CashRegister: return cashRegisterClip;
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
            }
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
            if (_sfxSource != null) _sfxSource.volume = volume;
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
