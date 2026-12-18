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
    /// Windows ve macOS masaüstü derlemeleri.
    /// Menüler: House Edge &gt; Build &gt; Windows (Release / Development / Smoke), macOS (Release).
    /// Batchmode'dan da çağrılabilir:
    ///   -executeMethod HouseEdge.Editor.BuildTools.BuildWindowsRelease
    ///   -executeMethod HouseEdge.Editor.BuildTools.BuildWindowsDevelopment
    ///   -executeMethod HouseEdge.Editor.BuildTools.BuildWindowsSmoke
    ///   -executeMethod HouseEdge.Editor.BuildTools.BuildMacRelease
    /// Builds/macOS/Release/House Edge.app
    /// Çıktı: Builds/Windows/&lt;Release|Development|Smoke&gt;/HouseEdge.exe (proje kökü),
    /// özet aynı klasöre build_report.txt olarak da yazılır. Smoke build'i yalnız
    /// Windows içindir ve zip üretmez.
    ///
    /// Release/Development build'lerinde HOUSEEDGE_SMOKE tanımlı değildir; bu dosya
    /// Editor asmdef'inde (includePlatforms: Editor), AutoPlaySmokeMenu de öyle;
    /// Scripts/Debug altındaki AutoPlaySmokeDriver ise yalnız
    /// `#if UNITY_EDITOR || HOUSEEDGE_SMOKE` ile derlenir, yani Release/Development
    /// player build'inde içi boştur. Smoke build'inde HOUSEEDGE_SMOKE yalnız
    /// BuildPlayerOptions.extraScriptingDefines ile o derlemeye verilir
    /// (PlayerSettings kalıcı değiştirilmez).
    /// </summary>
    public static class BuildTools
    {
        private const string ReleaseConfiguration = "Release";
        private const string DevelopmentConfiguration = "Development";
        private const string SmokeConfiguration = "Smoke";
        private const string SmokeScriptingDefine = "HOUSEEDGE_SMOKE";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string ExecutableName = "HouseEdge.exe";
        private const string ReportFileName = "build_report.txt";

        [MenuItem("House Edge/Build/Windows (Release)")]
        public static void BuildWindowsRelease()
        {
            BuildDesktop(BuildTarget.StandaloneWindows64, ReleaseConfiguration);
        }

        [MenuItem("House Edge/Build/Windows (Development)")]
        public static void BuildWindowsDevelopment()
        {
            BuildDesktop(BuildTarget.StandaloneWindows64, DevelopmentConfiguration);
        }

        [MenuItem("House Edge/Build/Windows (Smoke)")]
        public static void BuildWindowsSmoke()
        {
            BuildDesktop(BuildTarget.StandaloneWindows64, SmokeConfiguration);
        }

        [MenuItem("House Edge/Build/macOS (Release)")]
        public static void BuildMacRelease()
        {
            BuildDesktop(BuildTarget.StandaloneOSX, ReleaseConfiguration);
        }

        private static string PlatformName(BuildTarget target)
        {
            return target == BuildTarget.StandaloneOSX ? "macOS" : "Windows";
        }

        private static void BuildDesktop(BuildTarget target, string configuration)
        {
            string platform = PlatformName(target);
            string executable = target == BuildTarget.StandaloneOSX ? "House Edge.app" : ExecutableName;
            bool smoke = configuration == SmokeConfiguration;
            bool development = configuration == DevelopmentConfiguration || smoke;
            string projectRoot = GetProjectRoot();
            string outputDirectory = Path.Combine(projectRoot, "Builds", platform, configuration);
            string outputPath = Path.Combine(outputDirectory, executable);
            string reportPath = Path.Combine(outputDirectory, ReportFileName);
            string version = PlayerSettings.bundleVersion;
            string originalVersion = version;
            bool versionOverridden = false;

            // Derleme sürerken (ya da Play mode'da) build alınmaz: bayat assembly'ye
            // karşı build yapılmış olur. Batchmode'da derleme, executeMethod'dan
            // önce biter; derleme hatası olursa bu metot zaten yüklenemez.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Abort(target, configuration, version, reportPath, outputPath, null,
                    "Derleme/güncelleme sürüyor (isCompiling/isUpdating); build iptal edildi.");
                return;
            }

            if (EditorApplication.isPlaying)
            {
                Abort(target, configuration, version, reportPath, outputPath, null,
                    "Play mode açıkken build alınamaz; build iptal edildi.");
                return;
            }

            string[] scenes = GetEnabledScenesInBuildOrder();
            if (scenes.Length == 0)
            {
                Abort(target, configuration, version, reportPath, outputPath, scenes,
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
                target = target,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            if (smoke)
            {
                options.extraScriptingDefines = new[] { SmokeScriptingDefine };
            }

            Debug.Log("[HouseEdge.Build] " + platform + " (" + configuration + ") build başlıyor: sürüm=" + version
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

#if UNITY_EDITOR_OSX
            if (succeeded && target == BuildTarget.StandaloneOSX)
            {
                try
                {
                    VerifyLocalMacBuild(outputPath);
                }
                catch (Exception ex)
                {
                    succeeded = false;
                    errors++;
                    resultText = "macOS signing failed: " + ex.Message;
                }
            }
#endif
            WriteReport(target, reportPath, configuration, version, resultText, duration, size, errors, warnings, scenes, outputPath);

            string summary = "[HouseEdge.Build] " + platform + " (" + configuration + ") bitti: sonuç=" + resultText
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

#if UNITY_EDITOR_OSX
        // Unity can leave invalid signatures after thinning its bundled frameworks.
        // This menu produces a local build, not a notarized distribution.
        private static void VerifyLocalMacBuild(string app)
        {
            const string verify = "--verify --deep --strict";
            string frameworks = Path.Combine(app, "Contents", "Frameworks");
            foreach (string library in Directory.GetFiles(frameworks, "*.dylib"))
            {
                RunCodesign("--force --sign -", library);
            }
            RunCodesign("--force --sign -", app);
            RunCodesign(verify, app);
        }

        private static void RunCodesign(string arguments, string path)
        {
            var info = new ProcessStartInfo
            {
                FileName = "/usr/bin/codesign",
                Arguments = arguments + " \"" + path.Replace("\"", "\\\"") + "\"",
                UseShellExecute = false,
                RedirectStandardError = true
            };
            using (Process process = Process.Start(info))
            {
                if (process == null) throw new InvalidOperationException("Could not run codesign.");
                string message = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException(message.Trim());
            }
        }
#endif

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

        private static void Abort(BuildTarget target, string configuration, string version, string reportPath, string outputPath, string[] scenes, string reason)
        {
            Debug.LogError("[HouseEdge.Build] " + reason);
            WriteReport(target, reportPath, configuration, version, "Aborted: " + reason,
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

        private static void WriteReport(BuildTarget target, string reportPath, string configuration, string version, string result,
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
                builder.AppendLine("House Edge - " + PlatformName(target) + " build report");
                builder.AppendLine("Configuration: " + configuration);
                builder.AppendLine("Version: " + version);
                builder.AppendLine("Target: " + target);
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
