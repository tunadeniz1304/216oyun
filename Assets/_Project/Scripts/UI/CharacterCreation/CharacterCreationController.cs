using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Karakter yaratma denetleyicisi iskeleti (WP10). Adim akisi:
    /// cinsiyet -> gorunum -> isim/mekan -> attribute -> onay
    /// (saf akis CharacterCreationSession'dadir). Prefab/UI baglantisini
    /// WP8 sahne entegrasyonu yapar: butonlar bu metotlari cagirir,
    /// StepChanged/DraftChanged ile gorunum tazelenir. uGUI bagimliligi
    /// yoktur; onayda CreationConfirmed yayimlanir, GameSession (WP1)
    /// GameState'i baglar.
    /// </summary>
    public class CharacterCreationController : MonoBehaviour
    {
        [SerializeField] private LayeredCharacterView previewView;

        // Dalga 1 Outfit SO seti (sac + baslangic kiyafetleri); entegrasyonda
        // prefaba atanir. Bos ise onizleme katman sprite'lari gorunmez kalir.
        [SerializeField] private Outfit[] outfitAssets;

        private CharacterCreationSession _session;

        public event Action StepChanged;
        public event Action DraftChanged;
        public event Action<CharacterCreationDraft> CreationConfirmed;

        public CharacterCreationSession Session => _session;
        public CharacterCreationDraft Draft => _session != null ? _session.Draft : null;
        public CharacterCreationStep CurrentStep => _session != null
            ? _session.Step
            : CharacterCreationStep.Gender;

        private void Awake()
        {
            StartNew();
        }

        public void StartNew()
        {
            _session = new CharacterCreationSession();
            ApplyStartDefaults();
            RefreshPreview();
            if (StepChanged != null) StepChanged.Invoke();
            if (DraftChanged != null) DraftChanged.Invoke();
        }

        public void StartNew(int attributePointsAtStart)
        {
            CharacterCreationDraft draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.UnspentPoints = Math.Max(0, attributePointsAtStart);
            _session = new CharacterCreationSession(draft, attributePointsAtStart);
            ApplyStartDefaults();
            RefreshPreview();
            if (StepChanged != null) StepChanged.Invoke();
            if (DraftChanged != null) DraftChanged.Invoke();
        }

        // FIX-19: yeni yaratmada varsayilan ad "Tony" ve ilk koken karti
        // (Dock Rat) secili gelir; boylece +1 bonus basta uygulanir.
        private void ApplyStartDefaults()
        {
            if (_session == null || _session.Draft == null) return;
            _session.Draft.DisplayName = CharacterCreationPanel.DefaultPlayerName;
            _session.SelectOrigin(CharacterOriginCatalog.DefaultOriginId);
        }

        // --- Adim 1: cinsiyet ---
        public void SelectGender(CharacterGender gender)
        {
            EnsureSession();
            _session.SelectGender(gender);
            NotifyDraftChanged();
        }

        // --- Adim 2: gorunum (D-11 indeksleri) ---
        public void SetHairIndex(int index)
        {
            EnsureSession();
            Draft.HairIndex = ClampIndex(index, CharacterOptionCatalog.HairOptionCount);
            NotifyDraftChanged();
        }

        public void SetFaceIndex(int index)
        {
            EnsureSession();
            Draft.FaceIndex = ClampIndex(index, CharacterOptionCatalog.FaceOptionCount);
            NotifyDraftChanged();
        }

        public void SetSkinToneIndex(int index)
        {
            EnsureSession();
            Draft.SkinToneIndex = ClampIndex(index, CharacterOptionCatalog.SkinToneCount);
            NotifyDraftChanged();
        }

        public void SetOutfitIndex(int index)
        {
            EnsureSession();
            Draft.OutfitIndex = ClampIndex(index, CharacterOptionCatalog.StarterOutfitOptionCount);
            NotifyDraftChanged();
        }

        // --- Adim 3: isim / lakap / mekan + tabela ---
        public void SetDisplayName(string value)
        {
            EnsureSession();
            Draft.DisplayName = value ?? "";
            NotifyDraftChanged();
        }

        // --- FIX-19: koken (origin) secimi ---
        public bool SelectOrigin(string originId)
        {
            EnsureSession();
            bool ok = _session.SelectOrigin(originId);
            if (ok) NotifyDraftChanged();
            return ok;
        }

        public bool SelectOrigin(int originIndex)
        {
            CharacterOriginOption option = CharacterOriginCatalog.Get(originIndex);
            return option != null && SelectOrigin(option.Id);
        }

        public void SetNickname(string value)
        {
            EnsureSession();
            Draft.Nickname = value ?? "";
            NotifyDraftChanged();
        }

        public void SetVenueName(string value)
        {
            EnsureSession();
            Draft.VenueName = value ?? "";
            NotifyDraftChanged();
        }

        public void SetSignColorId(string signColorId)
        {
            EnsureSession();
            Draft.SignColorId = signColorId ?? "";
            NotifyDraftChanged();
        }

        public void SetSignSymbolId(string signSymbolId)
        {
            EnsureSession();
            Draft.SignSymbolId = signSymbolId ?? "";
            NotifyDraftChanged();
        }

        // --- Adim 4: attribute dagitimi ---
        public bool TrySpendPoint(PlayerAttributeKind kind)
        {
            EnsureSession();
            bool ok = _session.TrySpendPoint(kind);
            if (ok) NotifyDraftChanged();
            return ok;
        }

        public bool TryRefundPoint(PlayerAttributeKind kind)
        {
            EnsureSession();
            bool ok = _session.TryRefundPoint(kind);
            if (ok) NotifyDraftChanged();
            return ok;
        }

        /// <summary>
        /// "Randomize" (UX-F): gorunum + bos isimler + attribute dagilimini
        /// verilen RNG ile yeniden secer; adim degismez, yazilmis isimler
        /// korunur. Ayni seed ayni taslagi uretir (deterministik).
        /// </summary>
        public CharacterCreationDraft RandomizeDraft(IGameRandom rng)
        {
            EnsureSession();
            // FIX-19: koken bonusu dagitim puanina karismaz; rastgele dagitim
            // yalnizca harcanabilir baslangic puani uzerinden yapilir, koken
            // +1'i Randomizer sonunda yeniden uygular.
            int basePoints = Math.Max(0, _session.TotalGrantedPoints - _session.OriginBonusPoints);
            CharacterCreationDraft draft = CharacterRandomizer.RandomizeDraft(Draft, rng, basePoints);
            NotifyDraftChanged();
            return draft;
        }

        public CharacterCreationDraft Randomize()
        {
            EnsureSession();
            var rng = new SystemRandomSource(UnityEngine.Random.Range(int.MinValue, int.MaxValue));
            if (CurrentStep != CharacterCreationStep.Identity) return RandomizeDraft(rng);
            CharacterRandomizer.FillMissingNames(Draft, rng);
            NotifyDraftChanged();
            return Draft;
        }

        public CharacterCreationDraft RandomizeWithSeed(int seed)
        {
            return RandomizeDraft(new SystemRandomSource(seed));
        }

        // --- Akis ---
        public bool GoNext(out CharacterValidationResult result)
        {
            EnsureSession();
            bool ok = _session.TryAdvance(out result);
            if (ok && StepChanged != null) StepChanged.Invoke();
            return ok;
        }

        public bool GoBack()
        {
            EnsureSession();
            bool ok = _session.GoBack();
            if (ok && StepChanged != null) StepChanged.Invoke();
            return ok;
        }

        /// <summary>
        /// Adim 5 (onay): taslagi state.Player'a yazar; basarida
        /// CreationConfirmed yayimlar (WP1/WP8 GameSession'a baglar).
        /// </summary>
        public bool TryConfirm(GameState state, out CharacterValidationResult result)
        {
            EnsureSession();
            bool ok = _session.TryConfirm(state, out result);
            if (ok)
            {
                RefreshPreview();
                if (CreationConfirmed != null) CreationConfirmed.Invoke(Draft);
            }
            return ok;
        }

        public void RefreshPreview()
        {
            if (previewView != null && Draft != null)
            {
                previewView.ApplyDraft(Draft, outfitAssets);
            }
        }

        private void NotifyDraftChanged()
        {
            RefreshPreview();
            if (DraftChanged != null) DraftChanged.Invoke();
        }

        private void EnsureSession()
        {
            if (_session == null) _session = new CharacterCreationSession();
        }

        private static int ClampIndex(int index, int count)
        {
            if (index < 0) return 0;
            if (index >= count) return count - 1;
            return index;
        }
    }
}
