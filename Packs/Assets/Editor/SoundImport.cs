using UnityEditor;
using UnityEngine;

/// <summary>Short sounds lie ready in memory, in one channel, so that they are heard at once.</summary>
public sealed class SoundImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("Resources/Sound/")) return;
        var how = (AudioImporter)assetImporter;
        how.forceToMono = true;
        how.loadInBackground = false;
        var s = how.defaultSampleSettings;
        s.loadType = AudioClipLoadType.DecompressOnLoad;
        s.preloadAudioData = true;
        s.quality = 0.7f;
        how.defaultSampleSettings = s;
    }
}
