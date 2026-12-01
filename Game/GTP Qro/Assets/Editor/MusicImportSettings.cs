using UnityEditor;
using UnityEngine;

namespace GTP.EditorTools
{
    /// <summary>
    /// Las pistas de Resources/Musica se importan en streaming (no se cargan completas en memoria) y comprimidas en
    /// Vorbis; los efectos de sonido conservan la configuración por defecto.
    /// </summary>
    public sealed class MusicImportSettings : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/" + GameMusic.Folder + "/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
