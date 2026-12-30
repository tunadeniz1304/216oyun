using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Casino.EditorTools
{
    /// WebGL derlemesi: Builds/HouseEdge-WebGL/index.html. Tarayıcıda çalışır (iş parçacığı yok, kayıtlar IndexedDB'de).
    /// Komut satırı: Unity.exe -batchmode -quit -projectPath . -executeMethod Casino.EditorTools.WebGLBuild.Batch
    public static class WebGLBuild
    {
        const string Folder = "HouseEdge-WebGL";
        const string Template = "HouseEdge";
        const string Scene = "Assets/Scenes/Casino.unity";

        [MenuItem("Casino/WebGL Derlemesi")]
        static void Menu() { if (Make()) EditorUtility.RevealInFinder(OutDir); }

        public static void Batch() { if (!Make()) EditorApplication.Exit(1); }

        static string Root => Directory.GetParent(Application.dataPath).FullName;
        static string OutDir => Path.Combine(Root, "Builds", Folder);

        /// WebGL ayarları: Gzip + JavaScript açıcı (her statik sunucuda çalışsın), veri önbelleği, iş parçacığı yok, kendi şablonumuz.
        static void Configure()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.threadsSupport = false;
            // Kendi şablonumuz Assets/WebGLTemplates'ta: PROJECT:; Unity'nin hazır şablonları Base'de: APPLICATION:
            bool own = File.Exists(Path.Combine(Application.dataPath, "WebGLTemplates", Template, "index.html"));
            PlayerSettings.WebGL.template = own ? "PROJECT:" + Template : "APPLICATION:Default";
        }

        static bool Make()
        {
            Configure();
            Directory.CreateDirectory(OutDir);
            var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene }, locationPathName = OutDir, target = BuildTarget.WebGL,
            }).summary;
            Debug.Log($"WEBGL DERLEME {Folder}: {s.result}, {s.totalErrors} hata, {s.totalSize / 1048576f:0.0} MB, {s.totalTime.TotalSeconds:0} saniye");
            if (s.result != BuildResult.Succeeded) return false;
            string readme = Path.Combine(Root, "ReadMe.txt");
            if (File.Exists(readme)) File.Copy(readme, Path.Combine(OutDir, "ReadMe.txt"), true);
            return true;
        }
    }
}
