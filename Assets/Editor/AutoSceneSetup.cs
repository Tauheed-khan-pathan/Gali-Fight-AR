using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// AutoSceneSetup — project khulte hi asal game scene tayyar kar deta hai.
///
/// Repo me Assets/Scenes/Game.unity ek chhoti bootstrap placeholder hai
/// (script GUID har machine par alag bante hain, isliye poori scene repo
/// me save karke bhejna bharosemand nahi). Editor pehli baar khulte hi
/// ye placeholder pehchan kar SceneBuilder se poori scene bana deta hai —
/// phir Tauheed ko sirf Game.unity double-click karke Play karna hai.
/// Ek baar asal scene ban jaye to ye dobara haath nahi lagata.
/// </summary>
[InitializeOnLoad]
public static class AutoSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";

    static AutoSceneSetup()
    {
        // Import/compile ke beech me scene banana theek nahi —
        // Editor taiyar ho jaye tab ek baar check karo.
        EditorApplication.delayCall += EnsureGameScene;
    }

    private static void EnsureGameScene()
    {
        if (Application.isBatchMode)
            return; // cloud build SceneBuilder khud chalata hai

        bool missing = !File.Exists(ScenePath);
        bool placeholder = !missing &&
            File.ReadAllText(ScenePath).Contains("GaliFightBootstrap");
        if (!missing && !placeholder)
            return; // asal scene pehle se hai

        Debug.Log("[Gali Fight] Asal game scene bana rahe hain...");
        SceneBuilder.BuildGameScene();
        Debug.Log("[Gali Fight] Scene tayyar. Assets/Scenes/Game.unity " +
                  "double-click karo, phir Play dabao.");
    }
}
