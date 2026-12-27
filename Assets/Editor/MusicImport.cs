using UnityEditor;
using UnityEngine;

namespace Casino
{
    /// Şarkılar diskten akarak çalar (#846): dakikalarca kayıt belleğe açılmaz, oyunun açılışını bekletmez.
    public class MusicImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/Audio/Music/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = .6f;
            s.preloadAudioData = false;
            imp.defaultSampleSettings = s;
        }
    }
}
