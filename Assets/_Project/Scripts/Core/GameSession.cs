using System;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Core
{
    // Tek GameState sahibi, sahneler arası kalıcı bileşen (§1.4).
    // IGameEventSource olaylarını yayımlar (§7); katalog ve kayıt
    // servisi Inspector'dan (ya da Bind* ile sahne bootstrap'ından) alınır.
    // Concrete Manager/Data tiplerine bağımlılık yoktur; arayüzler bağlanır.
    [DefaultExecutionOrder(-100)]
    public class GameSession : MonoBehaviour, IGameEventSource
    {
        public static GameSession Instance { get; private set; }

        [SerializeField] private ScriptableObject catalogAsset = null;
        [SerializeField] private MonoBehaviour saveManagerBehaviour = null;

        public GameState State { get; private set; }

        public IContentCatalog Catalog { get; private set; }

        public ISaveManager SaveManager { get; private set; }

        public IResourceEffectApplier ResourceEffects { get; private set; }

        public bool HasActiveGame
        {
            get { return State != null; }
        }

        public event Action StateChanged;
        public event Action<NightPhase, NightPhase> PhaseChanged;
        public event Action<string> ToastRequested;
        public event Action<MilestoneCompletionInfo> MilestoneCompleted;
        public event Action<string> GameEnded;

        private void Awake()
        {
            // BUG-R2-01: yinelenen örnek paylaşılan GameObject'i yok etmez;
            // yalnızca kendi bileşenini kaldırır (Destroy(this)).
            if (SingletonGuard.Decide(Instance, this) == DuplicateSingletonAction.DestroyComponentOnly)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ResourceEffects = new ResourceEffectApplier();
            BindCatalog(catalogAsset as IContentCatalog);
            BindSaveManager(saveManagerBehaviour as ISaveManager);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            StateChanged = null;
            PhaseChanged = null;
            ToastRequested = null;
            MilestoneCompleted = null;
            GameEnded = null;
        }

        public void BindCatalog(IContentCatalog catalog)
        {
            Catalog = catalog;
        }

        public void BindSaveManager(ISaveManager saveManager)
        {
            SaveManager = saveManager;
        }

        // Yeni oyun giriş noktası. Balance verisi katalogdan alınır;
        // katalog bağlı değilse sözleşme varsayılanları kullanılır
        // (testler ve erken bootstrap için).
        public GameState StartNewGame(NewGameOptions options)
        {
            BalanceConfigData balance = Catalog != null ? Catalog.Balance : null;
            State = GameStateFactory.CreateNewGame(options, balance);

            GameStateValidationResult validation = GameStateValidator.Validate(State);
            if (!validation.IsValid)
            {
                Debug.LogError("[GameSession] New game failed validation: " + string.Join("; ", validation.Errors));
            }

            RaiseStateChanged();
            return State;
        }

        public bool TryLoadAutosave()
        {
            if (SaveManager == null)
            {
                ShowToast("No save service is available.");
                return false;
            }

            GameState loaded;
            if (!SaveManager.TryLoad(out loaded) || loaded == null)
            {
                ShowToast("Saved game could not be loaded.");
                return false;
            }

            return AdoptLoadedState(loaded);
        }

        /// <summary>W3 coklu slot yuklemesi (0 = autosave, 1..3 manuel).</summary>
        public bool TryLoadSlot(int slotId)
        {
            if (!SaveSlots.IsValid(slotId))
            {
                ShowToast("That save slot does not exist.");
                return false;
            }

            if (slotId == SaveSlots.Autosave)
            {
                return TryLoadAutosave();
            }

            ISlotSaveManager slotManager = SaveManager as ISlotSaveManager;
            if (slotManager == null)
            {
                ShowToast("Multi-slot saves are not available in this build.");
                return false;
            }

            GameState loaded;
            if (!slotManager.TryLoadSlot(slotId, out loaded) || loaded == null)
            {
                ShowToast("Saved game could not be loaded.");
                return false;
            }

            return AdoptLoadedState(loaded);
        }

        private bool AdoptLoadedState(GameState loaded)
        {
            GameStateValidationResult validation = GameStateValidator.Validate(loaded, Catalog);
            if (!validation.IsValid)
            {
                Debug.LogError("[GameSession] Loaded game failed validation: " + string.Join("; ", validation.Errors));
                ShowToast("Saved game could not be loaded.");
                return false;
            }

            NightPhase previousPhase = State != null ? State.CurrentPhase : NightPhase.Plan;
            State = loaded;
            PhaseChanged = WithoutDestroyedTargets(PhaseChanged);
            if (PhaseChanged != null)
            {
                PhaseChanged(previousPhase, State.CurrentPhase);
            }

            RaiseStateChanged();
            return true;
        }

        public bool HasAutosave()
        {
            return SaveManager != null && SaveManager.HasAutosave();
        }

        // --- Coklu slot sarmalayicilari (W3). Slot destegi olmayan
        // ISaveManager uygulamalarinda guvenli bos donusler yapilir. ---

        public bool HasSlot(int slotId)
        {
            ISlotSaveManager slotManager = SaveManager as ISlotSaveManager;
            if (slotManager != null) return slotManager.HasSlot(slotId);
            return slotId == SaveSlots.Autosave && HasAutosave();
        }

        public bool HasAnySlot()
        {
            ISlotSaveManager slotManager = SaveManager as ISlotSaveManager;
            if (slotManager != null) return slotManager.HasAnySlot();
            return HasAutosave();
        }

        public bool SaveToSlot(int slotId)
        {
            if (State == null || SaveManager == null || !SaveSlots.IsValid(slotId))
            {
                return false;
            }

            if (slotId == SaveSlots.Autosave)
            {
                return SaveNightEnd();
            }

            ISlotSaveManager slotManager = SaveManager as ISlotSaveManager;
            if (slotManager == null)
            {
                ShowToast("Multi-slot saves are not available in this build.");
                return false;
            }

            return slotManager.SaveToSlot(slotId, State);
        }

        public void DeleteSlot(int slotId)
        {
            if (SaveManager == null || !SaveSlots.IsValid(slotId)) return;

            if (slotId == SaveSlots.Autosave)
            {
                SaveManager.DeleteAutosave();
                return;
            }

            ISlotSaveManager slotManager = SaveManager as ISlotSaveManager;
            if (slotManager != null)
            {
                slotManager.DeleteSlot(slotId);
            }
        }

        /// <summary>Autosave dahil tum slotlarin kart ozetleri (sira: 0,1,2,3).</summary>
        public System.Collections.Generic.List<SaveSlotSummary> GetSlotSummaries()
        {
            var summaries = new System.Collections.Generic.List<SaveSlotSummary>();
            ISlotSaveManager slotManager = SaveManager as ISlotSaveManager;
            for (int slotId = SaveSlots.Autosave; slotId <= SaveSlots.LastManual; slotId++)
            {
                SaveSlotSummary summary = null;
                // A damaged file also has a summary, even when parsing failed.
                if (slotManager != null) slotManager.TryGetSlotSummary(slotId, out summary);
                if (summary != null)
                {
                    summaries.Add(summary);
                }
                else
                {
                    SaveSlotSummary empty = SaveSlotSummary.Empty(slotId);
                    if (slotManager == null && slotId == SaveSlots.Autosave && HasAutosave())
                    {
                        empty.FileExists = true;
                    }
                    summaries.Add(empty);
                }
            }
            return summaries;
        }

        // Gece sonu autosave (D-10). Faz geçişi ve NightNumber
        // ilerletme zamanlaması NightController'ındır (§4.1);
        // bu yöntem yalnızca kaydı yazar.
        public bool SaveNightEnd()
        {
            if (State == null || SaveManager == null)
            {
                return false;
            }

            if (SaveManager is ISlotSaveManager slots)
            {
                if (slots.SaveToSlot(SaveSlots.Autosave, State)) return true;
                ShowToast("Autosave failed. Check available disk space and try again.");
                return false;
            }
            SaveManager.SaveNightEnd(State);
            return true;
        }

        public VenueInstanceState GetActiveVenue()
        {
            return GameStateAccess.GetActiveVenue(State);
        }

        public void SetPhase(NightPhase newPhase)
        {
            if (State == null)
            {
                return;
            }

            NightPhase previousPhase = State.CurrentPhase;
            if (previousPhase == newPhase)
            {
                return;
            }

            State.CurrentPhase = newPhase;
            PhaseChanged = WithoutDestroyedTargets(PhaseChanged);
            if (PhaseChanged != null)
            {
                PhaseChanged(previousPhase, newPhase);
            }

            RaiseStateChanged();
        }

        // Alanını yazan sistem (§2.5) değişikliği bitirince çağırır;
        // UI StateChanged sonrası GameState'i çekip okur (§7).
        public void RaiseStateChanged()
        {
            StateChanged = WithoutDestroyedTargets(StateChanged);
            if (StateChanged != null)
            {
                StateChanged();
            }
        }

        public void ShowToast(string message)
        {
            ToastRequested = WithoutDestroyedTargets(ToastRequested);
            if (ToastRequested != null)
            {
                ToastRequested(message == null ? "" : message);
            }
            else
            {
                Debug.Log(message);
            }
        }

        public void NotifyMilestoneCompleted(MilestoneCompletionInfo info)
        {
            MilestoneCompleted = WithoutDestroyedTargets(MilestoneCompleted);
            if (MilestoneCompleted != null)
            {
                MilestoneCompleted(info);
            }
        }

        public void NotifyGameEnded(string reasonCode)
        {
            GameEnded = WithoutDestroyedTargets(GameEnded);
            if (GameEnded != null)
            {
                GameEnded(reasonCode == null ? "" : reasonCode);
            }
        }

        /// <summary>
        /// Oturum sahneler arası yaşar (DontDestroyOnLoad), abonelerinin çoğu sahne
        /// bileşenidir. Unity hiç etkinleşmemiş (Awake almamış) bir bileşeni yok
        /// ederken OnDestroy çağırmaz: GameBootstrap'ın Bind ile abone ettiği pasif
        /// paneller (örn. MiniGameHostPanel) sahne kapanınca ölü abone olarak kalıyor,
        /// ana menüden kayıt yüklerken PhaseChanged NullReferenceException atıp
        /// yüklemeyi yarıda kesiyordu. Olaydan önce yok edilmiş Unity hedefleri ayıklanır.
        /// </summary>
        public static TDelegate WithoutDestroyedTargets<TDelegate>(TDelegate handlers) where TDelegate : Delegate
        {
            if (handlers == null) return null;
            Delegate result = handlers;
            Delegate[] list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                UnityEngine.Object target = list[i].Target as UnityEngine.Object;
                if (!ReferenceEquals(target, null) && target == null)
                {
                    result = Delegate.Remove(result, list[i]);
                }
            }
            return (TDelegate)result;
        }
    }

    /// <summary>Yinelenen singleton örneğinde ne yapılacağını söyler.</summary>
    public enum DuplicateSingletonAction
    {
        Keep = 0,
        /// <summary>Yalnızca bileşeni yok et; paylaşılan GameObject'e dokunma.</summary>
        DestroyComponentOnly = 1
    }

    /// <summary>
    /// Singleton tekrarı kararı (BUG-R2-01): yinelenen örnek GameObject'i
    /// değil yalnızca kendi bileşenini yok eder; böylece aynı kökteki
    /// yöneticiler (Systems) kazara silinmez. Saf mantıktır, EditMode'da
    /// MonoBehaviour kurmadan test edilir.
    /// </summary>
    public static class SingletonGuard
    {
        public static DuplicateSingletonAction Decide(object existingInstance, object candidateInstance)
        {
            if (existingInstance == null || ReferenceEquals(existingInstance, candidateInstance))
            {
                return DuplicateSingletonAction.Keep;
            }
            return DuplicateSingletonAction.DestroyComponentOnly;
        }

        public static bool IsDuplicate(object existingInstance, object candidateInstance)
        {
            return Decide(existingInstance, candidateInstance) == DuplicateSingletonAction.DestroyComponentOnly;
        }
    }
}
