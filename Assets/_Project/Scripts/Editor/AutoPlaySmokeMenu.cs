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

        public const string DiagPrefsKey = "HouseEdge.Qa8Diag";

        [MenuItem("House Edge/Debug/Auto Play Smoke")]
        public static void Run()
        {
            EditorPrefs.SetBool(PrefsKey, true);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            EditorApplication.isPlaying = true;
        }

        /// <summary>r8 ek tanilama kosusu: ayni akis + masa/krupiye/karar/instant zorlama.</summary>
        [MenuItem("House Edge/Debug/Auto Play Smoke (QA8 Diag)")]
        public static void RunDiag()
        {
            EditorPrefs.SetBool(PrefsKey, true);
            EditorPrefs.SetBool(DiagPrefsKey, true);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
