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
        ChipLay = 17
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
        public void PlayChipLay() { PlaySfx(SfxKind.ChipLay); }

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
            switch (kind)
            {
                case SfxKind.CardDeal: return cardDealClip;
                case SfxKind.DiceRoll: return diceRollClip;
                case SfxKind.ChipStack: return chipStackClip;
                case SfxKind.SlotSpin: return slotSpinClip;
                case SfxKind.Jackpot: return jackpotClip;
                case SfxKind.UiClick: return uiClickClip;
                case SfxKind.CashRegister: return cashRegisterClip;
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

    /// <summary>
    /// RP-5 buton hover tetiği (yalnız "select" sesi): mevcut tıklama seslerini
    /// (HudController vb. AudioManager.Click çağrıları) ikiye katlamamak için
    /// yalnız pointer girişinde çalar. SceneBuilder'ın atmosfer kurulumu mekân ve
    /// sokak sahnelerindeki Canvas düğmelerine ekler; kısa soğuma çift sesi önler.
    /// </summary>
    public class UiButtonSound : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler
    {
        [SerializeField] private float cooldownSeconds = 0.05f;

        private static float _lastPlayedTime = -10f;

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (AudioManager.Instance == null) return;
            UnityEngine.UI.Selectable selectable = GetComponent<UnityEngine.UI.Selectable>();
            if (selectable != null && !selectable.interactable) return;
            if (Time.unscaledTime - _lastPlayedTime < cooldownSeconds) return;
            _lastPlayedTime = Time.unscaledTime;
            AudioManager.Instance.PlaySelect();
        }
    }
}
