using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Casino.EditorTools
{
    /// Windows derlemesi: Builds/HouseEdge-Windows/HouseEdge.exe. Unity kurulu olmayan bilgisayarda da çalışır.
    /// Komut satırı: Unity.exe -batchmode -quit -projectPath . -executeMethod Casino.EditorTools.WindowsBuild.Batch
    public static class WindowsBuild
    {
        /// Deneme derlemesine kendi kendine oynayan bölümü ekler (BuildTrial). Teslim edilen derlemede yoktur.
        const string TrialDefine = "HOUSE_EDGE_TRIAL";

        /// Demo derlemesi: yalnız arka oda (Demo.cs).
        const string DemoDefine = "HOUSE_EDGE_DEMO";

        [MenuItem("Casino/Windows Demo Derlemesi")]
        static void DemoMenu() { if (Make("HouseEdge-Demo", DemoDefine)) EditorUtility.RevealInFinder(PathOf("HouseEdge-Demo")); }

        [MenuItem("Casino/Windows Derlemesi")]
        static void Menu() { if (Make("HouseEdge-Windows")) EditorUtility.RevealInFinder(PathOf("HouseEdge-Windows")); }

        public static void Batch() { if (!Make("HouseEdge-Windows")) EditorApplication.Exit(1); }
        public static void BatchTrial() { if (!Make("HouseEdge-Deneme", TrialDefine)) EditorApplication.Exit(1); }

        static string PathOf(string folder) => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", folder, "HouseEdge.exe");

        static bool Make(string folder, params string[] defines)
        {
            var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Casino.unity" }, locationPathName = PathOf(folder),
                target = BuildTarget.StandaloneWindows64, extraScriptingDefines = defines,
            }).summary;
            Debug.Log($"DERLEME {folder}: {s.result}, {s.totalErrors} hata, {s.totalSize / 1048576} MB, {s.totalTime.TotalSeconds:0} saniye");
            return s.result == BuildResult.Succeeded;
        }
    }
}
