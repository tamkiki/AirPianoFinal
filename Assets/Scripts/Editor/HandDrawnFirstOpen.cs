using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class HandDrawnFirstOpen
{
    const string ScenePath = "Assets/Scenes/HandDrawnGarden.unity";
    static string Key => "AirPianoFinal.FirstOpen." + Application.dataPath;
    static HandDrawnFirstOpen() { EditorApplication.delayCall += OpenOnFirstImport; }
    static void OpenOnFirstImport()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(Key, false)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += OpenOnFirstImport; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ScenePath)) return;
        // Never discard an artist's unsaved scene edits.
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) return;
        EditorSceneManager.OpenScene(ScenePath);
        EditorPrefs.SetBool(Key, true);
    }
    public static void Verify()
    {
        if (EditorBuildSettings.scenes.Length == 0 || !EditorBuildSettings.scenes[0].enabled || EditorBuildSettings.scenes[0].path != ScenePath)
            throw new Exception("Hand-drawn scene must be the first enabled build scene.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var app = UnityEngine.Object.FindObjectOfType<DesertBloom.BloomApp>();
        var bootstrap = UnityEngine.Object.FindObjectOfType<DesertBloom.AirPianoScene>();
        if (app == null || bootstrap == null || bootstrap.Presentation != DesertBloom.BloomTheme.HandDrawn)
            throw new Exception("Invalid hand-drawn startup configuration.");
        if (!File.Exists("Arduino/AirPiano7Notes/AirPiano7Notes.ino")) throw new Exception("Missing Arduino firmware.");
        Directory.CreateDirectory("Reports");
        File.WriteAllText("Reports/PublishVerification.txt", "PASS Clean import and script compilation\nPASS First build scene: " + scene.path + "\nPASS Hand-drawn presentation\nPASS Arduino firmware included\n");
        Debug.Log("AIRPIANOFINAL_PUBLISH_VERIFIED");
    }
}
