using UnityEditor;
using UnityEngine;

namespace Wanxi.Credits.Editor {
    // Songs dropped into Assets/Resources/Credits/ are imported for streaming: a full song decoded
    // in memory would cost tens of megabytes.
    sealed class CreditsAudioImport : AssetPostprocessor {
        void OnPreprocessAudio() {
            if (!assetPath.StartsWith("Assets/Resources/Credits/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .7f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
        }
    }
}
