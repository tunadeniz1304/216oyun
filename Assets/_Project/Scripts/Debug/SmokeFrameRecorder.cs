#if UNITY_EDITOR || HOUSEEDGE_SMOKE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace HouseEdge.SmokeTest
{
    /// <summary>
    /// QA18: oynanis videosu icin kare kaydedici. Ekran kaydi DX12 penceresini
    /// yakalamadigi icin kareler oyunun icinden alinir.
    /// Komut satiri: `-recordframes &lt;fps&gt;` (orn. 15) ve opsiyonel
    /// `-recordframes-dir &lt;yol&gt;`. Arguman yoksa hicbir sey yapmaz
    /// (Editor'de de normalde calismaz). Kareler 1280 genislige olceklenip
    /// JPG (kalite 85) olarak persistentDataPath/AutoPlaySmoke/frames (ya da
    /// verilen klasor) altina f_000001.jpg, f_000002.jpg ... sirasiyla yazilir;
    /// EncodeToJPG ana thread'de, File.WriteAllBytes arka thread'de calisir.
    /// </summary>
    public class SmokeFrameRecorder : MonoBehaviour
    {
        private const int TargetWidth = 1280;
        private const int JpegQuality = 85;

        private float _fps;
        private float _interval;
        private float _nextCaptureTime;
        private int _frameIndex;
        private string _outputDir;
        private WaitForEndOfFrame _endOfFrame;

        private readonly object _pendingLock = new object();
        private readonly List<Task> _pendingWrites = new List<Task>();
        private bool _flushed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            float fps;
            string dir;
            if (!TryParseCommandLine(out fps, out dir)) return;
            var obj = new GameObject("SmokeFrameRecorder");
            DontDestroyOnLoad(obj);
            var recorder = obj.AddComponent<SmokeFrameRecorder>();
            recorder.Configure(fps, dir);
        }

        private static bool TryParseCommandLine(out float fps, out string dir)
        {
            fps = 15f;
            dir = null;
            string[] args;
            try
            {
                args = Environment.GetCommandLineArgs();
            }
            catch
            {
                return false;
            }

            bool found = false;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "-recordframes", StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    float parsed;
                    if (i + 1 < args.Length
                        && !args[i + 1].StartsWith("-", StringComparison.Ordinal)
                        && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                        && parsed > 0f)
                    {
                        fps = parsed;
                        i++;
                    }
                }
                else if (string.Equals(arg, "-recordframes-dir", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length && !string.IsNullOrEmpty(args[i + 1]))
                    {
                        dir = args[i + 1];
                        i++;
                    }
                }
            }

            if (!found) return false;
            if (fps < 1f) fps = 1f;
            if (fps > 60f) fps = 60f;
            return true;
        }

        private void Configure(float fps, string customDir)
        {
            _fps = fps;
            _interval = 1f / fps;
            _outputDir = string.IsNullOrEmpty(customDir)
                ? Path.Combine(Application.persistentDataPath, "AutoPlaySmoke", "frames")
                : customDir;
            try
            {
                Directory.CreateDirectory(_outputDir);
                CleanOldFrames(_outputDir);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SmokeFrameRecorder] klasor hazirlanamadi: " + e.Message);
            }
        }

        private static void CleanOldFrames(string dir)
        {
            try
            {
                foreach (string existing in Directory.GetFiles(dir, "f_*.jpg"))
                {
                    try { File.Delete(existing); }
                    catch { }
                }
            }
            catch { }
        }

        private void OnEnable()
        {
            Application.quitting += FlushPendingWrites;
            _endOfFrame = new WaitForEndOfFrame();
            _nextCaptureTime = Time.unscaledTime;
            _frameIndex = 1;
            StartCoroutine(RecordLoop());
        }

        private void OnDisable()
        {
            Application.quitting -= FlushPendingWrites;
        }

        private void OnApplicationQuit()
        {
            FlushPendingWrites();
        }

        private void OnDestroy()
        {
            FlushPendingWrites();
        }

        private System.Collections.IEnumerator RecordLoop()
        {
            while (true)
            {
                yield return _endOfFrame;
                if (_interval <= 0f) continue;
                float now = Time.unscaledTime;
                if (now + 0.0005f < _nextCaptureTime) continue;
                CaptureFrame();
                _nextCaptureTime += _interval;
                if (_nextCaptureTime < now - _interval)
                {
                    _nextCaptureTime = now + _interval;
                }
            }
        }

        private void CaptureFrame()
        {
            Texture2D full = null;
            RenderTexture rt = null;
            RenderTexture previousActive = RenderTexture.active;
            Texture2D scaled = null;
            try
            {
                full = ScreenCapture.CaptureScreenshotAsTexture();
                if (full == null) return;

                int targetHeight = Mathf.Max(1, Mathf.RoundToInt(full.height * (TargetWidth / (float)full.width)));
                // Linear color space (ProjectSettings m_ActiveColorSpace: 1): ekran goruntusu zaten
                // sRGB kodlanmis baytlardir. GetTemporary'nin varsayilan readWrite degeri (sRGB)
                // CaptureScreenshotAsTexture'nin lineer etiketli dokusunu sRGB render target'a
                // yazarken ikinci bir Linear->sRGB kodlama uyguluyor ve kareyi yikiyor.
                // Render target'in renk uzayini kaynak dokunun ornekleme uzayina esitleyerek
                // donusumu etkisiz (decode+encode = ayni bayt) hale getiriyoruz:
                // sRGB kaynak -> sRGB RT, lineer etiketli kaynak -> Linear RT (ham kopya).
                RenderTextureReadWrite readWrite = GraphicsFormatUtility.IsSRGBFormat(full.graphicsFormat)
                    ? RenderTextureReadWrite.sRGB
                    : RenderTextureReadWrite.Linear;
                rt = RenderTexture.GetTemporary(TargetWidth, targetHeight, 0, RenderTextureFormat.ARGB32, readWrite);
                Graphics.Blit(full, rt);
                RenderTexture.active = rt;
                // linear=false (sRGB) hedef: ReadPixels RT baytlarini oldugu gibi kopyalar,
                // EncodeToJPG bu sRGB baytlarini yazar; ScreenCapture PNG tonuyla eslesir.
                scaled = new Texture2D(TargetWidth, targetHeight, TextureFormat.RGB24, false, false);
                scaled.ReadPixels(new Rect(0, 0, TargetWidth, targetHeight), 0, 0, false);
                scaled.Apply(false, false);

                byte[] jpg = scaled.EncodeToJPG(JpegQuality);
                if (jpg == null || jpg.Length == 0) return;

                string path = Path.Combine(_outputDir, "f_" + _frameIndex.ToString("D6") + ".jpg");
                _frameIndex++;
                QueueWrite(path, jpg);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SmokeFrameRecorder] kare alinamadi: " + e.Message);
            }
            finally
            {
                RenderTexture.active = previousActive;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (scaled != null) Destroy(scaled);
                if (full != null) Destroy(full);
            }
        }

        private void QueueWrite(string path, byte[] bytes)
        {
            Task task = Task.Run(() =>
            {
                try
                {
                    File.WriteAllBytes(path, bytes);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[SmokeFrameRecorder] yazilamadi " + path + ": " + e.Message);
                }
            });
            lock (_pendingLock)
            {
                _pendingWrites.RemoveAll(t => t.IsCompleted);
                _pendingWrites.Add(task);
            }
        }

        private void FlushPendingWrites()
        {
            Task[] tasks;
            lock (_pendingLock)
            {
                _pendingWrites.RemoveAll(t => t.IsCompleted);
                tasks = _pendingWrites.ToArray();
                _pendingWrites.Clear();
            }
            if (tasks.Length == 0) return;
            try
            {
                Task.WaitAll(tasks);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SmokeFrameRecorder] bekleyen yazmalar tamamlanamadi: " + e.Message);
            }
        }
    }
}
#endif
