// CloudBuild.cs — GitHub Actions (cloud) par APK banane ke liye.
// Scene repo me save nahi hai, isliye pehle SceneBuilder se poora scene
// banta hai, phir Android APK build hota hai.
// Workflow: .github/workflows/build-android.yml (buildMethod: CloudBuild.BuildAndroid)
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

public static class CloudBuild
{
    public static void BuildAndroid()
    {
        // 0) Active build target Android hona chahiye. game-ci workflow
        // -buildTarget Android deta hai, isliye aam taur par ye skip hoga;
        // agar kabhi na mile to yahi switch kar do, warna BuildPlayer
        // "target not active" bol kar fail hoga.
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.Log("[CloudBuild] Build target Android par switch kar rahe hain...");
            EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android, BuildTarget.Android);
        }

        // 0a) Android Player Settings code se pakki karo. ProjectSettings.asset
        // minimal hai (Unity baaki defaults khud bharta hai) aur default
        // Graphics API Vulkan hota hai — ARCore Vulkan par chalta hi nahi,
        // camera kaala rahega. Isliye OpenGLES3 yahan zabardasti set hai,
        // saath me IL2CPP + ARM64 + min API 24 (ARCore minimum).
        EnsureAndroidSettings();

        // 0a2) Clean build: pehle se bane hue generated assets
        // (XR settings, TMP essentials, gaming font, Player
        // prefab) hata do taaki Library cache ki purani aadhi
        // haalat naye build me na chipke (30 Dec 2026 v1.28+
        // startup crash jaanch). Ye sab neeche dobara bante hain.
        CleanGeneratedAssets();

        // 0b) TextMeshPro ke font (TMP Essential Resources) bina menu/HUD
        // ka text dikhega hi nahi. Editor me ye popup se import hota hai,
        // cloud par koi popup dabane wala nahi — isliye package ke andar
        // rakhi .unitypackage file khud import kar do (sirf pehli baar).
        EnsureTmpEssentials();

        // 0c) ARCore plug-in ON karo. Package install hone se plug-in on
        // nahi hota — XR Plug-in Management me tick karna padta hai, warna
        // APK banega par camera kaala rahega, AR chalega hi nahi. Cloud
        // par tick karne wala koi nahi, isliye settings asset yahi banao.
        EnsureArCoreLoader();

        // 0d) Gaming font (Audiowide, free licence) base64 text se
        // asal .ttf banao aur TMP font asset Resources me rakho —
        // title/logo dono jagah yahi font chalega (Tauheed 29 Dec).
        EnsureGamingFont();

        // 1) Poora game scene banao (AR rig, gun, menu, HUD, player prefab)
        SceneBuilder.BuildGameScene();

        // Scene ya Player prefab na bane hon to APK aadha-adhura banega —
        // chup-chaap aage badhne ke bajaye build yahi rok kar wajah batao.
        if (!File.Exists("Assets/Scenes/Game.unity") ||
            !File.Exists("Assets/Resources/Player.prefab"))
        {
            FailBuild("SceneBuilder ke baad Game.unity ya Resources/Player.prefab nahi mila.");
            return;
        }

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

        // Pakki test keystore se sign karo (29 Dec 2026 parse-error fix):
        // debug key har cloud build me NAYI banti thi, isliye har APK ka
        // signature alag hota tha aur phone purane installed game ke
        // upar naya APK lagane se inkaar kar deta tha (MIUI par
        // "problem while parsing the package"). Ab har build ek hi
        // test key se sign hoga. Ye sirf test key hai — Play Store
        // release par proper upload key alag se banegi.
        if (!EnsureSigning())
        {
            // Keystore na mile to debug-signed APK chup-chaap bahar
            // mat bhejo — wahi purana parse-error wala chakkar hoga.
            FailBuild("Test keystore set nahi hui, build roka gaya.");
            return;
        }
        EditorUserBuildSettings.buildAppBundle = false;

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            FailBuild("Build FAIL: " + report.summary.result +
                      " (errors: " + report.summary.totalErrors + ")");
            return;
        }

        // APK ki khud jaanch: file asal me khulne layak zip hai aur
        // uske andar manifest + ARM64 native library hai ya nahi.
        // 29 Dec 2026 v1.17 phone par "problem parsing the package"
        // aaya tha — kharab/aadhi file build se bahar hi na jaye.
        if (!VerifyApk(apkPath))
        {
            FailBuild("APK jaanch FAIL: " + apkPath +
                      " kharab ya aadhi file lagti hai.");
            return;
        }

        Debug.Log("[CloudBuild] APK tayyar: " + apkPath +
                  " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
    }

    // Test keystore repo me base64 text hai (binary push nahi hota).
    // Build ke waqt use asal .keystore file bana kar Unity ko do, taaki
    // har APK ek hi signature se bane aur phone par update install ho.
    private static bool EnsureSigning()
    {
        try
        {
            const string b64Path = "Assets/Editor/galifight-test-keystore.txt";
            if (!File.Exists(b64Path))
            {
                Debug.LogError("[CloudBuild] Test keystore file nahi mili: " +
                               b64Path);
                return false;
            }
            string b64 = File.ReadAllText(b64Path).Replace("\n", "").Replace("\r", "").Trim();
            string keystorePath = Path.GetFullPath("galifight-test.keystore");
            File.WriteAllBytes(keystorePath, Convert.FromBase64String(b64));

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = "galifight123";
            PlayerSettings.Android.keyaliasName = "galifight";
            PlayerSettings.Android.keyaliasPass = "galifight123";
            Debug.Log("[CloudBuild] Pakki test keystore set ho gayi: " + keystorePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[CloudBuild] Keystore set fail: " + e.Message);
            return false;
        }
    }

    // APK = zip file. Use khol kar zaroori hisse dekho; koi hissa
    // gayab ho ya zip khule hi na, to false (build fail hoga).
    private static bool VerifyApk(string apkPath)
    {
        try
        {
            var info = new FileInfo(apkPath);
            if (!info.Exists || info.Length < 1024 * 1024)
            {
                Debug.LogError("[CloudBuild] APK file chhoti/gayab: " +
                               info.Length + " bytes");
                return false;
            }

            bool hasManifest = false, hasDex = false, hasArm64Lib = false;
            using (ZipArchive zip = ZipFile.OpenRead(apkPath))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (entry.FullName == "AndroidManifest.xml")
                        hasManifest = true;
                    else if (entry.FullName.StartsWith("classes") &&
                             entry.FullName.EndsWith(".dex"))
                        hasDex = true;
                    else if (entry.FullName.StartsWith("lib/arm64-v8a/") &&
                             entry.FullName.EndsWith(".so"))
                        hasArm64Lib = true;
                }
            }

            // Signature block hai ya nahi (bina signature wala APK
            // phone par parse error deta hai).
            bool hasSigBlock = false;
            using (var fs = File.OpenRead(apkPath))
            {
                long tailLen = Math.Min(info.Length, 65536);
                fs.Seek(info.Length - tailLen, SeekOrigin.Begin);
                byte[] tail = new byte[tailLen];
                int read = fs.Read(tail, 0, tail.Length);
                string tailText = Encoding.ASCII.GetString(tail, 0, read);
                hasSigBlock = tailText.Contains("APK Sig Block 42");
            }

            Debug.Log("[CloudBuild] APK jaanch: " + info.Length +
                      " bytes, manifest=" + hasManifest +
                      ", dex=" + hasDex + ", arm64=" + hasArm64Lib +
                      ", sigBlock=" + hasSigBlock);
            return hasManifest && hasDex && hasArm64Lib && hasSigBlock;
        }
        catch (Exception e)
        {
            Debug.LogError("[CloudBuild] APK jaanch me error: " + e.Message);
            return false;
        }
    }

    // Generated assets saaf karo (clean build). Sirf wahi cheezein
    // jo CloudBuild/SceneBuilder har build me dobara banate hain —
    // repo ki asal files ko haath nahi lagta. Fail ho to build
    // nahi rukega, purana tareeka chalega.
    private static void CleanGeneratedAssets()
    {
        try
        {
            string[] folders = { "Assets/XR", "Assets/TextMesh Pro" };
            foreach (string folder in folders)
            {
                if (AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.DeleteAsset(folder);
            }
            string[] files =
            {
                "Assets/Resources/Player.prefab",
                "Assets/Resources/GamingFont.asset",
                "Assets/Resources/GamingFont.ttf",
            };
            foreach (string file in files)
            {
                if (File.Exists(file))
                    AssetDatabase.DeleteAsset(file);
            }
            AssetDatabase.Refresh();
            // IL2CPP incremental cache bhi saaf: purani cached
            // Library ke upar naye types (HudPolish/DamageNumber)
            // ke saath stale native artifacts ban sakte hain —
            // symptom: splash ke baad bina error app band
            // (30 Dec 2026 review). Fresh IL2CPP compile hoga,
            // build thoda lamba chalega par saaf banega.
            string il2cppCache = Path.Combine("Library",
                "Il2CppBuildCache");
            if (Directory.Exists(il2cppCache))
            {
                Directory.Delete(il2cppCache, true);
                Debug.Log("[CloudBuild] IL2CPP cache saaf.");
            }
            Debug.Log("[CloudBuild] Generated assets saaf (clean build).");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudBuild] Clean fail: " + e.Message);
        }
    }

    private static void FailBuild(string message)
    {
        Debug.LogError("[CloudBuild] " + message);
        // Batch mode (cloud) me exit code 1 do taaki workflow laal ho;
        // haath se Editor me chalaya ho to Editor band mat karo.
        if (Application.isBatchMode)
            EditorApplication.Exit(1);
    }

    // Android ki zaroori Player Settings har cloud build me pakki karo.
    // ProjectSettings.asset me bhi yehi values hain, lekin wahan koi field
    // reh jaye / Unity default bhar de to bhi build sahi bane — isliye
    // code se dobara set karte hain.
    private static void EnsureAndroidSettings()
    {
        try
        {
            PlayerSettings.companyName = "Shaheen Enterprises";
            PlayerSettings.productName = "Gali Fight AR";
            // Har build ka version code khud badhe (28 Dec 2026 bug:
            // code hamesha 1 tha, isliye phone par naya APK purane ko
            // replace nahi karta tha aur purana portrait version atka raha).
            // UTC minutes since epoch: har minute bada number, Android
            // versionCode ki limit (2100000000) se bahut neeche.
            int versionCode = (int)(DateTime.UtcNow -
                new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMinutes;
            PlayerSettings.Android.bundleVersionCode = versionCode;
            PlayerSettings.bundleVersion =
                "1.33." + DateTime.UtcNow.ToString("yyMMddHHmm");
            Debug.Log("[CloudBuild] Version: " + PlayerSettings.bundleVersion +
                      " (code " + versionCode + ")");
            // Game LANDSCAPE hai (28 Dec 2026, Tauheed ke screenshots)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,
                "com.shaheenenterprises.galifightar");

            // ARCore sirf OpenGL ES par chalta hai, Vulkan par nahi.
            // Unity ka default Android Graphics API Vulkan pehle rakhta
            // hai — use hata kar sirf OpenGLES3 rakho.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { GraphicsDeviceType.OpenGLES3 });

            // IL2CPP + ARM64 (Play Store ke liye bhi zaroori)
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // API 24 = Android 7.0, ARCore ka minimum.
            // Target API 35 par PIN hai (29 Dec 2026 v1.17 parse-error
            // ke baad): Automatic par Unity 6.7 image ka sabse naya SDK
            // (API 36+) lag raha tha, Tauheed ka phone Android 10 hai.
            // 35 purane phone par bhi saaf install hota hai aur cloud
            // image me maujood hai. Play Store release par wahan ki
            // maang ke hisaab se badha denge.
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;

            // Photon server se judne ke liye internet permission lazmi hai
            PlayerSettings.Android.forceInternetPermission = true;

            Debug.Log("[CloudBuild] Android settings set: OpenGLES3, IL2CPP, " +
                      "ARM64, min API 24, target API 34.");
        }
        catch (Exception e)
        {
            Debug.LogError("[CloudBuild] Android settings set fail: " + e);
        }
    }

    private static void EnsureGamingFont()
    {
        try
        {
            const string b64Path = "Assets/Resources/gaming-font.txt";
            // .ttf Resources me rakho taaki runtime par asal Font
            // load karke dynamic TMP asset ban sake (30 Dec 2026:
            // sirf .asset save karne se atlas/material sub-asset
            // gayab the, phone par font lagate hi homepage ruk gaya)
            const string fontPath = "Assets/Resources/GamingFont.ttf";
            const string assetPath = "Assets/Resources/GamingFont.asset";
            if (!File.Exists(b64Path)) return;
            File.WriteAllBytes(fontPath,
                Convert.FromBase64String(File.ReadAllText(b64Path).Trim()));
            AssetDatabase.Refresh();
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogWarning("[CloudBuild] Gaming font load nahi hua");
                return;
            }
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset == null) return;
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            AssetDatabase.CreateAsset(asset, assetPath);
            // Atlas texture + material ko sub-asset bana kar save
            // karo, warna build me font adhoora jayega
            if (asset.atlasTextures != null)
                foreach (var tex in asset.atlasTextures)
                    if (tex != null) AssetDatabase.AddObjectToAsset(tex, asset);
            if (asset.material != null)
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[CloudBuild] Gaming font asset tayyar");
        }
        catch (Exception e)
        {
            // Font na bane to bhi build na ruke — purana font chalega
            Debug.LogWarning("[CloudBuild] Gaming font fail: " + e.Message);
        }
    }

    private static void EnsureTmpEssentials()
    {
        const string fontPath =
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Pehle se import hai to kuch mat karo
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(fontPath) != null)
            return;

        // Unity 6 me TMP uGUI 2.0 package ke andar hai; purane project me
        // alag textmeshpro package hota tha — dono jagah dekho.
        var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
            "Packages/com.unity.ugui") ??
            UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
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

        // AssetDatabase.ImportPackage ASYNCHRONOUS hai: call turant return
        // kar deta hai, assets baad me aate hain. Batch build me uske turant
        // baad SceneBuilder chalega to font milega hi nahi aur menu ka text
        // gayab ho sakta hai. Isliye .unitypackage ko khud synchronously
        // khol kar files likh do (.unitypackage = gzip tar hota hai, har
        // asset ke liye <guid>/pathname + <guid>/asset + <guid>/asset.meta).
        bool extracted = ExtractUnityPackage(essentials);
        if (extracted)
        {
            AssetDatabase.Refresh();
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(fontPath) != null)
            {
                Debug.Log("[CloudBuild] TMP Essential Resources import ho gaya (synchronous).");
                return;
            }
            Debug.LogWarning("[CloudBuild] TMP package khula par font asset nahi mila, " +
                             "ImportPackage se dobara try karte hain.");
        }

        // Aakhri upaay: purana tareeka (async hai, par kuch na hone se behtar)
        AssetDatabase.ImportPackage(essentials, false);
        AssetDatabase.Refresh();
        Debug.LogWarning("[CloudBuild] TMP Essential Resources ImportPackage se bheja " +
                         "(async) — font na dikhe to yahi wajah hogi.");
    }

    // .unitypackage (gzip tar) ko khol kar uski files project me likho.
    // Sirf Assets/ ke andar wali files likhte hain. Fail ho to false,
    // caller ImportPackage par gir jayega — build yahan nahi rukega.
    private static bool ExtractUnityPackage(string packagePath)
    {
        try
        {
            var pathnames = new Dictionary<string, string>();
            var assetData = new Dictionary<string, byte[]>();
            var metaData = new Dictionary<string, byte[]>();

            byte[] tar;
            using (var file = File.OpenRead(packagePath))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            using (var memory = new MemoryStream())
            {
                gzip.CopyTo(memory);
                tar = memory.ToArray();
            }

            int offset = 0;
            while (offset + 512 <= tar.Length)
            {
                string name = ReadTarString(tar, offset, 100);
                if (string.IsNullOrEmpty(name))
                    break; // tar khatam (khaali block)

                // ustar prefix (lambe path ke liye)
                string prefix = ReadTarString(tar, offset + 345, 155);
                if (!string.IsNullOrEmpty(prefix))
                    name = prefix + "/" + name;

                string sizeText = ReadTarString(tar, offset + 124, 12).Trim();
                long size = string.IsNullOrEmpty(sizeText)
                    ? 0
                    : Convert.ToInt64(sizeText, 8); // tar size octal hota hai

                int dataStart = offset + 512;
                if (size > 0 && dataStart + size <= tar.Length)
                {
                    var data = new byte[size];
                    Array.Copy(tar, dataStart, data, 0, size);

                    int slash = name.IndexOf('/');
                    if (slash > 0)
                    {
                        string guid = name.Substring(0, slash);
                        string kind = name.Substring(slash + 1);
                        if (kind == "pathname")
                            pathnames[guid] = Encoding.UTF8.GetString(data).Trim();
                        else if (kind == "asset")
                            assetData[guid] = data;
                        else if (kind == "asset.meta")
                            metaData[guid] = data;
                        // preview.png waghera ignore
                    }
                }

                offset = dataStart + (int)((size + 511) / 512) * 512;
            }

            int written = 0;
            foreach (KeyValuePair<string, string> entry in pathnames)
            {
                string path = entry.Value.Replace('\\', '/').TrimEnd('/');
                // Sirf Assets ke andar, aur path se bahar nikalne wala koi
                // ".." nahi — package par bharosa hai par hifazat bhi hai
                if (!path.StartsWith("Assets/", StringComparison.Ordinal) ||
                    path.Contains(".."))
                    continue;

                byte[] data;
                bool hasAsset = assetData.TryGetValue(entry.Key, out data);
                if (hasAsset)
                {
                    string folder = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(folder))
                        Directory.CreateDirectory(folder);
                    File.WriteAllBytes(path, data);
                    written++;
                }
                else
                {
                    // Asset nahi hai matlab ye folder hai
                    Directory.CreateDirectory(path);
                }

                byte[] meta;
                if (metaData.TryGetValue(entry.Key, out meta))
                    File.WriteAllBytes(path + ".meta", meta);
            }

            Debug.Log("[CloudBuild] TMP package se " + written + " files likhi gayin.");
            return written > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudBuild] TMP package khud kholna fail: " + e.Message);
            return false;
        }
    }

    private static string ReadTarString(byte[] tar, int start, int length)
    {
        int end = start;
        int limit = Math.Min(start + length, tar.Length);
        while (end < limit && tar[end] != 0)
            end++;
        return Encoding.ASCII.GetString(tar, start, end - start);
    }

    // XR settings reflection se banti hain taaki package ke API me chhota
    // farq ho to bhi ye file compile ho jaye; fail ho to log me saaf dikhega.
    private static void EnsureArCoreLoader()
    {
        try
        {
            Type perTargetType = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            Type generalType = FindType("UnityEngine.XR.Management.XRGeneralSettings");
            Type managerType = FindType("UnityEngine.XR.Management.XRManagerSettings");
            Type storeType = FindType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
            if (perTargetType == null || generalType == null ||
                managerType == null || storeType == null)
            {
                Debug.LogError("[CloudBuild] XR Management types nahi mile — " +
                               "ARCore loader set nahi hua, camera kaala reh sakta hai.");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/XR"))
                AssetDatabase.CreateFolder("Assets", "XR");

            // Pehle se bani settings hon to unhi ko istemaal karo (Library
            // cache wali dusri build me ye files maujood hongi). Purana code
            // settings file dekh kar turant return kar deta tha — agar pehli
            // baar loader assign hue bina file ban gayi ho to AR hamesha
            // band rehta. Ab har baar loader assigned hai ya nahi, check hota hai.
            ScriptableObject manager = LoadOrCreate(managerType,
                "Assets/XR/XRManagerSettings.asset");
            ScriptableObject general = LoadOrCreate(generalType,
                "Assets/XR/XRGeneralSettings_Android.asset");
            ScriptableObject perTarget = LoadOrCreate(perTargetType,
                "Assets/XR/XRGeneralSettings.asset");

            generalType.GetProperty("Manager")?.SetValue(general, manager);
            // XR/ARCore native init app khulte hi NA chale (30 Dec 2026
            // v1.28+ startup crash: "Made with Unity" ke baad app band,
            // home kabhi nahi aaya). Loader ab StartupGuard match shuru
            // hone par haath se chalu karta hai — menu/home tak koi
            // native AR code nahi chalega, crash wahan ruk hi nahi sakta.
            generalType.GetProperty("InitManagerOnStart")?.SetValue(general, false);
            // Reflection chup-chaap fail na ho — asal value log karo,
            // build log me "InitManagerOnStart=False" dikhna chahiye.
            object initOnStart = generalType
                .GetProperty("InitManagerOnStart")?.GetValue(general);
            Debug.Log("[CloudBuild] InitManagerOnStart=" + initOnStart +
                      " (False hona chahiye — AR match par chalu hoga)");
            managerType.GetProperty("automaticLoading")?.SetValue(manager, true);
            managerType.GetProperty("automaticRunning")?.SetValue(manager, true);

            perTargetType.GetMethod("SetSettingsForBuildTarget")
                ?.Invoke(perTarget, new object[] { BuildTargetGroup.Android, general });

            string key = generalType.GetField("k_SettingsKey",
                    BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string
                ?? generalType.GetField("settingsKey",
                    BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string
                ?? "UnityEditor.XR.Management.XRGeneralSettings";
            EditorBuildSettings.AddConfigObject(key, perTarget, true);

            const string loaderTypeName = "UnityEngine.XR.ARCore.ARCoreLoader";
            object alreadyAssigned = storeType.GetMethod("IsLoaderAssigned",
                    BindingFlags.Public | BindingFlags.Static)
                ?.Invoke(null, new object[] { loaderTypeName, BuildTargetGroup.Android });

            if (alreadyAssigned is bool && (bool)alreadyAssigned)
            {
                Debug.Log("[CloudBuild] ARCore loader pehle se assigned hai.");
            }
            else
            {
                object assigned = storeType.GetMethod("AssignLoader",
                        BindingFlags.Public | BindingFlags.Static)
                    ?.Invoke(null, new object[]
                    {
                        manager, loaderTypeName, BuildTargetGroup.Android,
                    });
                if (assigned is bool && (bool)assigned)
                    Debug.Log("[CloudBuild] ARCore loader set ho gaya.");
                else
                    Debug.LogError("[CloudBuild] ARCore loader assign NAHI hua (" +
                                   assigned + ") — camera kaala reh sakta hai.");
            }

            // ARCoreSettings asset bhi lazmi hai: isi se AndroidManifest me
            // ARCore required/optional wala meta-data aur camera permission
            // wala hissa banta hai. GetOrCreateSettings na ho to default
            // bana kar build settings me khud jod deta hai.
            Type arCoreSettingsType = FindType("UnityEditor.XR.ARCore.ARCoreSettings");
            if (arCoreSettingsType != null)
            {
                object settings = arCoreSettingsType
                    .GetMethod("GetOrCreateSettings",
                        BindingFlags.Public | BindingFlags.Static)
                    ?.Invoke(null, null);
                Debug.Log("[CloudBuild] ARCoreSettings tayyar: " +
                          (settings != null ? settings.GetType().Name : "null"));
            }
            else
            {
                Debug.LogWarning("[CloudBuild] ARCoreSettings type nahi mila — " +
                                 "manifest me ARCore meta-data shayad na bane.");
            }

            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogError("[CloudBuild] ARCore loader set fail: " + e);
        }
    }

    private static ScriptableObject LoadOrCreate(Type type, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath(path, type) as ScriptableObject;
        if (existing != null)
            return existing;
        var created = ScriptableObject.CreateInstance(type);
        AssetDatabase.CreateAsset(created, path);
        return created;
    }

    private static Type FindType(string fullName)
    {
        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }
}
