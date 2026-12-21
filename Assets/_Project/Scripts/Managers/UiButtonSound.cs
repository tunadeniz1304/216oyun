using UnityEngine;

namespace HouseEdge.Managers
{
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

        // Domain Reload kapalıyken statik alan Play oturumları arasında taşınır;
        // yeni oturumda unscaledTime sıfırlanır, eski değer hover sesini bastırırdı.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastPlayedTime = -10f;
        }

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
