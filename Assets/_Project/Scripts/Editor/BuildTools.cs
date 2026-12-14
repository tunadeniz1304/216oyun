#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Windows (StandaloneWindows64) build aracı.
    /// Menüler: House Edge &gt; Build &gt; Windows (Release / Development).
    /// Batchmode'dan da çağrılabilir:
    ///   -executeMethod HouseEdge.Editor.BuildTools.BuildWindowsRelease
    ///   -executeMethod HouseEdge.Editor.BuildTools.BuildWindowsDevelopment
    /// Çıktı: Builds/Windows/&lt;Release|Development&gt;/HouseEdge.exe (proje kökü),
    /// özet aynı klasöre build_report.txt olarak da yazılır.
    ///
    /// Release'te debug/smoke araçları zaten build'e girmez (ekstra önlem gerekmez):
    /// bu dosya Editor asmdef'inde (includePlatforms: Editor), AutoPlaySmokeMenu de
    /// öyle; Scripts/Debug altındaki AutoPlaySmokeDriver ise dosyası boyunca
    /// #if UNITY_EDITOR ile kapılı, yani player build'inde içi boş.
    /// </summary>
    public static class BuildTools
    {
        private const string ReleaseConfiguration = "Release";
        private const string DevelopmentConfiguration = "Development";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string ExecutableName = "HouseEdge.exe";
        private const string ReportFileName = "build_report.txt";

        [MenuItem("House Edge/Build/Windows (Release)")]
        public static void BuildWindowsRelease()
        {
            BuildWindows(ReleaseConfiguration);
        }

        [MenuItem("House Edge/Build/Windows (Development)")]
        public static void BuildWindowsDevelopment()
        {
            BuildWindows(DevelopmentConfiguration);
        }

        private static void BuildWindows(string configuration)
        {
            bool development = configuration == DevelopmentConfiguration;
            string projectRoot = GetProjectRoot();
            string outputDirectory = Path.Combine(projectRoot, "Builds", "Windows", configuration);
            string outputPath = Path.Combine(outputDirectory, ExecutableName);
            string reportPath = Path.Combine(outputDirectory, ReportFileName);
            string version = PlayerSettings.bundleVersion;
            string originalVersion = version;
            bool versionOverridden = false;

            // Derleme sürerken (ya da Play mode'da) build alınmaz: bayat assembly'ye
            // karşı build yapılmış olur. Batchmode'da derleme, executeMethod'dan
            // önce biter; derleme hatası olursa bu metot zaten yüklenemez.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Abort(configuration, version, reportPath, outputPath, null,
                    "Derleme/güncelleme sürüyor (isCompiling/isUpdating); build iptal edildi.");
                return;
            }

            if (EditorApplication.isPlaying)
            {
                Abort(configuration, version, reportPath, outputPath, null,
                    "Play mode açıkken build alınamaz; build iptal edildi.");
                return;
            }

            string[] scenes = GetEnabledScenesInBuildOrder();
            if (scenes.Length == 0)
            {
                Abort(configuration, version, reportPath, outputPath, scenes,
                    "EditorBuildSettings'te etkin sahne yok; build iptal edildi.");
                return;
            }

            string gitVersion = TryGetGitVersion(projectRoot);
            if (gitVersion != null)
            {
                PlayerSettings.bundleVersion = gitVersion;
                version = gitVersion;
                versionOverridden = true;
                AssetDatabase.SaveAssets();
            }
            else
            {
                Debug.LogWarning("[HouseEdge.Build] Git commit sayısı alınamadı; PlayerSettings.bundleVersion değiştirilmedi (" + version + ").");
            }

            Directory.CreateDirectory(outputDirectory);
            AssetDatabase.SaveAssets();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            };

            Debug.Log("[HouseEdge.Build] Windows (" + configuration + ") build başlıyor: sürüm=" + version
                + ", hedef=" + outputPath + ", sahne=" + scenes.Length);
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            catch
            {
                RestoreBundleVersion(originalVersion, versionOverridden);
                throw;
            }

            bool succeeded = report != null && report.summary.result == BuildResult.Succeeded;
            string resultText = report != null ? report.summary.result.ToString() : "Unknown";
            TimeSpan duration = report != null ? report.summary.totalTime : TimeSpan.Zero;
            ulong size = report != null ? report.summary.totalSize : 0;
            int errors = report != null ? report.summary.totalErrors : 1;
            int warnings = report != null ? report.summary.totalWarnings : 0;

            WriteReport(reportPath, configuration, version, resultText, duration, size, errors, warnings, scenes, outputPath);

            string summary = "[HouseEdge.Build] Windows (" + configuration + ") bitti: sonuç=" + resultText
                + ", süre=" + duration + ", boyut=" + size + " bayt (" + FormatMegabytes(size) + ")"
                + ", hata=" + errors + ", uyarı=" + warnings + ", sürüm=" + version;
            if (succeeded)
            {
                Debug.Log(summary);
            }
            else
            {
                Debug.LogError(summary);
            }

            RestoreBundleVersion(originalVersion, versionOverridden);

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(succeeded ? 0 : 1);
            }
        }

        private static void RestoreBundleVersion(string originalVersion, bool versionOverridden)
        {
            if (!versionOverridden)
            {
                return;
            }

            // Build'e özel yazılan sürüm geri alınır; aksi halde her build
            // ProjectSettings.asset'i kirletir (git'te kalıcı değişiklik ve
            // olası merge çakışması). Player'a gömülen sürüm build sırasında
            // yazıldığı için geri alma build çıktısını etkilemez.
            PlayerSettings.bundleVersion = originalVersion;
            AssetDatabase.SaveAssets();
        }

        private static void Abort(string configuration, string version, string reportPath, string outputPath, string[] scenes, string reason)
        {
            Debug.LogError("[HouseEdge.Build] " + reason);
            WriteReport(reportPath, configuration, version, "Aborted: " + reason,
                TimeSpan.Zero, 0, 1, 0, scenes, outputPath);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        private static string[] GetEnabledScenesInBuildOrder()
        {
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && !string.IsNullOrEmpty(scene.path))
                {
                    scenes.Add(scene.path);
                }
            }

            // MainMenu ilk sırada olsun (oynanış MainMenu'den açılır).
            int mainMenuIndex = scenes.FindIndex(path =>
                string.Equals(path, MainMenuScenePath, StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(path) == "MainMenu.unity");
            if (mainMenuIndex > 0)
            {
                string mainMenu = scenes[mainMenuIndex];
                scenes.RemoveAt(mainMenuIndex);
                scenes.Insert(0, mainMenu);
            }
            else if (mainMenuIndex < 0)
            {
                Debug.LogWarning("[HouseEdge.Build] MainMenu etkin sahneler arasında yok; listedeki ilk sahne açılış sahnesi olacak.");
            }

            return scenes.ToArray();
        }

        private static string TryGetGitVersion(string projectRoot)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "rev-list --count HEAD",
                    WorkingDirectory = projectRoot,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return null;
                    }

                    // İki akış da async okunur: stderr pipe'ı dolarsa senkron
                    // okuma kilitlenir ve WaitForExit zaman aşımına ulaşılamaz.
                    Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errorTask = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(10000))
                    {
                        try { process.Kill(); } catch { }
                        return null;
                    }

                    string output = outputTask.Result.Trim();
                    _ = errorTask.Result; // stderr yalnızca pipe'ı boşaltmak için okunur

                    if (process.ExitCode != 0)
                    {
                        return null;
                    }

                    int count;
                    if (int.TryParse(output, NumberStyles.Integer, CultureInfo.InvariantCulture, out count) && count > 0)
                    {
                        return "0.1." + count.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }
            catch
            {
                // Git yoksa sürüm değiştirilmez.
            }

            return null;
        }

        private static void WriteReport(string reportPath, string configuration, string version, string result,
            TimeSpan duration, ulong sizeBytes, int errors, int warnings, string[] scenes, string outputPath)
        {
            try
            {
                string directory = Path.GetDirectoryName(reportPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var builder = new StringBuilder();
                builder.AppendLine("House Edge - Windows build report");
                builder.AppendLine("Configuration: " + configuration);
                builder.AppendLine("Version: " + version);
                builder.AppendLine("Target: StandaloneWindows64");
                builder.AppendLine("Result: " + result);
                builder.AppendLine("Duration: " + duration);
                builder.AppendLine("DurationSeconds: " + duration.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture));
                builder.AppendLine("SizeBytes: " + sizeBytes.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("SizeMB: " + FormatMegabytes(sizeBytes));
                builder.AppendLine("TotalErrors: " + errors.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("TotalWarnings: " + warnings.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("Output: " + outputPath);
                builder.AppendLine("TimestampUtc: " + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
                builder.AppendLine("Scenes:");
                if (scenes != null)
                {
                    foreach (string scene in scenes)
                    {
                        builder.AppendLine("- " + scene);
                    }
                }

                File.WriteAllText(reportPath, builder.ToString());
                Debug.Log("[HouseEdge.Build] Rapor yazıldı: " + reportPath);
            }
            catch (Exception ex)
            {
                Debug.LogError("[HouseEdge.Build] build_report.txt yazılamadı: " + ex.Message);
            }
        }

        private static string GetProjectRoot()
        {
            string dataPath = Application.dataPath;
            string root = Directory.GetParent(dataPath)?.FullName;
            return !string.IsNullOrEmpty(root) ? root : dataPath;
        }

        private static string FormatMegabytes(ulong bytes)
        {
            double megabytes = bytes / (1024.0 * 1024.0);
            return megabytes.ToString("F1", CultureInfo.InvariantCulture) + " MB";
        }
    }
}
#endif
