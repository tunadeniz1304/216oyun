#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Play duman testini baslatir: MainMenu sahnesini acar, bayragi
    /// EditorPrefs'e yazar ve Play mode'a girer. Surucunun kendisi
    /// (HouseEdge.Debug.AutoPlaySmokeDriver) RuntimeInitializeOnLoad ile
    /// dogar, akisi surer, ekran goruntulerini alir ve Play mode'dan cikar.
    /// </summary>
    public static class AutoPlaySmokeMenu
    {
        public const string PrefsKey = "HouseEdge.AutoPlaySmoke";

        [MenuItem("House Edge/Debug/Auto Play Smoke")]
        public static void Run()
        {
            EditorPrefs.SetBool(PrefsKey, true);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
