// CloudBuild.cs — GitHub Actions (cloud) par APK banane ke liye.
// Scene repo me save nahi hai, isliye pehle SceneBuilder se poora scene
// banta hai, phir Android APK build hota hai.
// Workflow: .github/workflows/build-android.yml (buildMethod: CloudBuild.BuildAndroid)
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CloudBuild
{
    public static void BuildAndroid()
    {
        // 0) TextMeshPro ke font (TMP Essential Resources) bina menu/HUD
        // ka text dikhega hi nahi. Editor me ye popup se import hota hai,
        // cloud par koi popup dabane wala nahi — isliye package ke andar
        // rakhi .unitypackage file khud import kar do (sirf pehli baar).
        EnsureTmpEssentials();

        // 1) Poora game scene banao (AR rig, gun, menu, HUD, player prefab)
        SceneBuilder.BuildGameScene();

        // 2) APK ka path — workflow artifact yahi se uthata hai
        const string outputDir = "Builds/Android";
        Directory.CreateDirectory(outputDir);
        string apkPath = Path.Combine(outputDir, "GaliFightAR.apk");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = apkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };

        // Test APK hai — debug signing chalegi, Play Store keystore baad me
        EditorUserBuildSettings.buildAppBundle = false;

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[CloudBuild] Build FAIL: " + report.summary.result);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[CloudBuild] APK tayyar: " + apkPath +
                  " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
    }

    private static void EnsureTmpEssentials()
    {
        // Pehle se import hai to kuch mat karo
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;

        var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
            "Packages/com.unity.textmeshpro");
        if (package == null)
        {
            Debug.LogWarning("[CloudBuild] TextMeshPro package nahi mila — " +
                             "menu ka text shayad na dikhe.");
            return;
        }

        string essentials = Path.Combine(package.resolvedPath,
            "Package Resources", "TMP Essential Resources.unitypackage");
        if (!File.Exists(essentials))
        {
            Debug.LogWarning("[CloudBuild] TMP Essential Resources file nahi " +
                             "mili: " + essentials);
            return;
        }

        AssetDatabase.ImportPackage(essentials, false);
        AssetDatabase.Refresh();
        Debug.Log("[CloudBuild] TMP Essential Resources import ho gaya.");
    }
}
