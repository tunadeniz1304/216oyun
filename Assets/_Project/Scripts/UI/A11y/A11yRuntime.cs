using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HouseEdge.UI
{
    /// <summary>
    /// A11Y18-02/03: metin olcegi (100/115/130%) ve 720p taban kuralini sahne
    /// genelindeki TMP metinlerine uygulayan kalici runtime kokü. Ayarlar
    /// panelindeki degisikliklerde ve sahne yuklenisinde aninda, arada yeni
    /// acilan modallar icin kisa araliklarla (0.75 sn) tarama yapar.
    /// </summary>
    public class A11yRuntimeHost : MonoBehaviour
    {
        private const float SweepIntervalSeconds = 0.75f;
        private float _sweepTimer;
        // Varsayilan (100%) ayara donuldugunde bir kez taban puntolara geri
        // yazilir; sonra bosuna tarama yapilmaz.
        private static bool _needsRestore;

        // Domain Reload kapalıyken bayrak önceki Play oturumundan taşınmasın.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _needsRestore = false;
        }

        private void OnEnable()
        {
            A11ySettings.Changed -= Refresh;
            A11ySettings.Changed += Refresh;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Refresh();
        }

        private void OnDisable()
        {
            A11ySettings.Changed -= Refresh;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _sweepTimer = 0f;
            Refresh();
        }

        private void Update()
        {
            _sweepTimer -= Time.unscaledDeltaTime;
            if (_sweepTimer > 0f) return;
            _sweepTimer = SweepIntervalSeconds;
            Refresh();
        }

        public static void Refresh()
        {
            float scale = A11ySettings.TextScale;
            int width = Screen.width;
            int height = Screen.height;
            bool nonDefault = !Mathf.Approximately(scale, 1f) || UiA11y.Is720pClass(width, height);
            if (!nonDefault && !_needsRestore) return;
            UiA11y.ApplyTextScaleToScene(scale, width, height);
            _needsRestore = nonDefault;
        }
    }

    /// <summary>Oturum basina tek A11yRuntimeHost olusturur (sahne bagimsiz).</summary>
    public static class A11yRuntime
    {
        private static GameObject _host;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Bootstrap()
        {
            if (_host != null) return;
            _host = new GameObject("A11yRuntime");
            UnityEngine.Object.DontDestroyOnLoad(_host);
            _host.AddComponent<A11yRuntimeHost>();
        }
    }
}
