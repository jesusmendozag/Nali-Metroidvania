using UnityEditor;
using UnityEngine;

// Rutas de la música del juego y ajustes de importación (streaming + Vorbis para no inflar la build).
public static class NaliAudio
{
    const string PACK = "Assets/Sounds/Mayan Themed - Music Asset Pack/";
    public const string MainMenu = PACK + "Main Menu/Main Menu [Full Loop].wav";
    public const string LonelyJungle = PACK + "Level 2/Lonely Jungle [Full Loop].wav";
    public const string Victory = PACK + "Victory (Level Complete)/Victory-Level Complete [Full Non-Loop].wav";
    public const string GreatPyramids = "Assets/Sounds/1 Great pyramids.mp3";
    public const string FaceToFace = "Assets/Sounds/2 Face to face.mp3";
    public const string CaveAmbient = "Assets/Sounds/Sonido ambiente cueva para relajarse.mp3";

    public static AudioClip Clip(string path)
    {
        var ai = AssetImporter.GetAtPath(path) as AudioImporter;
        if (ai == null) { Debug.LogError("[Nali] No se encontró el audio: " + path); return null; }
        var s = ai.defaultSampleSettings;
        bool longTrack = path != Victory;
        var wanted = longTrack ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        if (s.loadType != wanted || s.compressionFormat != AudioCompressionFormat.Vorbis)
        {
            s.loadType = wanted;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
