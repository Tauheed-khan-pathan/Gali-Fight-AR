using System;
using System.IO;
using Photon.Pun;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// SceneBuilder — ek click me poora Game scene bana deta hai.
/// Menu: "Gali Fight/Build Game Scene"
///
/// Kya banta hai:
/// - AR Session + XR Origin (AR camera ke saath)
/// - Camera ke saamne gun placeholder (neon shapes) + muzzle flash
/// - Canvas: menu panel, HUD (crosshair/health/ammo/score/timer),
///   hit marker, damage flash, result panel
/// - Managers: RoomManager + GameManager (+PhotonView) + PlayerSpawner
///   + UIManager + SoundPool,
///   UIManager ke saare UI references wire kiye hue
/// - Player prefab (Assets/Resources/Player.prefab — PUN network prefab
///   sirf Resources se uthata hai): capsule hitbox, PlayerHealth,
///   ShootingController (gun awaazein wire ki hui), PhotonView +
///   PhotonTransformView (position sync), hit-effect pool
/// - Scene Assets/Scenes/Game.unity me save + Build Settings me add
///
/// Zaroori packages pehle se hone chahiye: AR Foundation, ARCore/ARKit
/// plugin, Photon PUN 2, TextMeshPro (TMP Essential Resources import
/// kiya hua — Window > TextMeshPro > Import TMP Essential Resources).
/// </summary>
public static class SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string PlayerPrefabPath = "Assets/Resources/Player.prefab";
    private const string HitEffectPrefabPath = "Assets/Prefabs/HitEffect.prefab";
    private const string GunMaterialPath = "Assets/Materials/GunNeon.mat";
    private const string HitboxMaterialPath = "Assets/Materials/PlayerHitbox.mat";

    // Brand colors (logo wale: silver/red/black + neon cyan accent)
    private static readonly Color NeonCyan = new Color(0.13f, 0.83f, 0.93f);
    private static readonly Color FightRed = new Color(0.92f, 0.16f, 0.20f);
    private static readonly Color PanelDark = new Color(0.03f, 0.04f, 0.08f, 1f);
    private static readonly Color ButtonDark = new Color(0.08f, 0.11f, 0.19f, 1f);

    [MenuItem("Gali Fight/Build Game Scene")]
    public static void BuildGameScene()
    {
        EnsureFolders();

        // Cloud build (batch mode) me dialog dikhane wala koi nahi hota —
        // wahan bina poochhe aage badho, warna build atka rahega
        if (File.Exists(ScenePath) && !Application.isBatchMode &&
            !EditorUtility.DisplayDialog("Gali Fight",
                "Game.unity pehle se hai. Dobara banane se purana scene overwrite ho jayega. Aage badhein?",
                "Haan, dobara banao", "Cancel"))
            return;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material gunMat = CreateMaterial(GunMaterialPath, NeonCyan, metallic: 0.6f, smoothness: 0.8f);
        Material hitboxMat = CreateMaterial(HitboxMaterialPath,
            new Color(0.1f, 0.9f, 1f, 0.25f), metallic: 0f, smoothness: 0.2f, transparent: true);

        BuildArRig(gunMat, out GameObject muzzleFlash);
        BuildLight();
        BuildCanvas(out UiRefs ui);
        BuildManagers(ui, muzzleFlash);
        BuildEventSystem();
        BuildPlayerPrefab(hitboxMat, gunMat);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Gali Fight] Game scene tayyar: " + ScenePath +
                  " | Player prefab: " + PlayerPrefabPath);
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("Gali Fight",
                "Game scene ban gaya!\n\n" +
                "Baaki haath se sirf ek kaam hai:\n" +
                "Photon AppId daalo (Window > Photon Unity Networking > Highlight Server Settings).\n" +
                "Player spawn, position sync aur gun ki awaazein pehle se wire hain.",
                "OK");
    }

    // ------------------------------------------------------------------
    // AR rig: Session + XR Origin + camera + gun
    // ------------------------------------------------------------------
    private static void BuildArRig(Material gunMat, out GameObject muzzleFlash)
    {
        // AR Session — AR tracking chalata hai
        var session = new GameObject("AR Session");
        // AR menu par BAND (30 Dec 2026 v1.30 open-na-hone fix):
        // ARCore init/permission ki gadbad home screen na roke.
        // StartupGuard match HUD dikhte hi AR chalu karta hai.
        session.AddComponent<ARSession>().enabled = false;
        session.AddComponent<ARInputManager>().enabled = false;

        // XR Origin — camera ko real duniya ke hisaab se ghumata hai
        var originGo = new GameObject("XR Origin");
        var origin = originGo.AddComponent<XROrigin>();

        var offsetGo = new GameObject("Camera Offset");
        offsetGo.transform.SetParent(originGo.transform, false);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offsetGo.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;   // gun paas hai, katna nahi chahiye
        cam.farClipPlane = 50f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<ARCameraManager>().enabled = false;
        camGo.AddComponent<ARCameraBackground>().enabled = false;

        // Camera ki pose tracking: TrackedPoseDriver (Input System package)
        // phone ki asal position/rotation camera ko deta hai. Sirf component
        // lagana kaafi NAHI hai — uske Position/Rotation Input actions par
        // binding bhi chahiye, warna camera origin par atka rahega (AR
        // background chalega par gun/nishana phone ke saath nahi ghumega).
        // Handheld AR device (phone) + XRHMD dono binding rakhi hain,
        // bilkul AR Foundation ke XR Origin (AR) prefab ki tarah.
        var poseDriver = camGo.AddComponent<TrackedPoseDriver>();
        poseDriver.positionInput = new InputActionProperty(new InputAction(
            "Position", InputActionType.Value,
            "<HandheldARInputDevice>/devicePosition",
            expectedControlType: "Vector3"));
        poseDriver.positionInput.action.AddBinding("<XRHMD>/centerEyePosition");
        poseDriver.rotationInput = new InputActionProperty(new InputAction(
            "Rotation", InputActionType.Value,
            "<HandheldARInputDevice>/deviceRotation",
            expectedControlType: "Quaternion"));
        poseDriver.rotationInput.action.AddBinding("<XRHMD>/centerEyeRotation");
        poseDriver.trackingStateInput = new InputActionProperty(new InputAction(
            "TrackingState", InputActionType.Value,
            "<XRHMD>/trackingState",
            expectedControlType: "Integer"));
        // Handheld AR device tracking-state hamesha report nahi karta;
        // use ignore na karo to driver pose lagana hi band kar sakta hai.
        poseDriver.ignoreTrackingState = true;
        poseDriver.enabled = false; // StartupGuard AR ke saath chalu karega

        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offsetGo;
        // AR handheld ke liye Device mode + Y offset 0: AR pose khud hi
        // sahi unchaai deta hai. Default Y offset 1.1176m hai — wo lag
        // jaye to camera asal phone se 1.1m upar chala jayega aur
        // hitbox/nishana dono galat jagah par honge.
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        origin.CameraYOffset = 0f;

        muzzleFlash = BuildGun(camGo.transform, gunMat);
    }

    /// <summary>Camera ke saamne simple shapes se banduk (placeholder).</summary>
    private static GameObject BuildGun(Transform cameraTransform, Material gunMat)
    {
        var gun = new GameObject("Gun");
        gun.transform.SetParent(cameraTransform, false);
        gun.transform.localPosition = new Vector3(0.17f, -0.175f, 0.46f);
        gun.transform.localRotation = Quaternion.Euler(0f, 4f, 0f);

        // AAA gun: gunmetal body, red accent, cyan energy core (apni design)
        Material dark = CreateMaterial("Assets/Materials/GunDark.mat",
            new Color(0.07f, 0.09f, 0.13f), metallic: 0.85f, smoothness: 0.55f);
        Material silver = CreateMaterial("Assets/Materials/GunSilver.mat",
            new Color(0.62f, 0.68f, 0.76f), metallic: 0.95f, smoothness: 0.8f);
        Material red = CreateMaterial("Assets/Materials/GunRed.mat",
            FightRed, metallic: 0.4f, smoothness: 0.6f);
        // Asal material variety: polymer (grip/stock, khurdura),
        // steel (barrel/bolt, chamakta), rubber (butt pad)
        Material polymer = CreateMaterial("Assets/Materials/GunPolymer.mat",
            new Color(0.10f, 0.11f, 0.13f), metallic: 0.05f, smoothness: 0.28f);
        Material steel = CreateMaterial("Assets/Materials/GunSteel.mat",
            new Color(0.42f, 0.46f, 0.52f), metallic: 1f, smoothness: 0.42f);
        Material rubber = CreateMaterial("Assets/Materials/GunRubber.mat",
            new Color(0.03f, 0.03f, 0.035f), metallic: 0f, smoothness: 0.12f);
        // Asal rifle jaisa model (29 Dec 2026): receiver, handguard
        // rail, barrel + muzzle brake, sight lens, grip, magazine,
        // stock, energy cell — pehle sirf dabbe the.
        AddShape(gun, "Receiver", PrimitiveType.Cube,
            new Vector3(0f, 0f, -0.02f), new Vector3(0.062f, 0.11f, 0.34f), dark);
        AddShape(gun, "ReceiverSide", PrimitiveType.Cube,
            new Vector3(0.034f, -0.01f, -0.02f), new Vector3(0.008f, 0.07f, 0.26f), silver);
        AddShape(gun, "ReceiverSideL", PrimitiveType.Cube,
            new Vector3(-0.034f, -0.01f, -0.02f), new Vector3(0.008f, 0.07f, 0.26f), silver);
        AddShape(gun, "Handguard", PrimitiveType.Cube,
            new Vector3(0f, 0.005f, 0.24f), new Vector3(0.056f, 0.085f, 0.20f), dark);
        for (int i = 0; i < 4; i++)
            AddShape(gun, "RailSlot" + i, PrimitiveType.Cube,
                new Vector3(0f, 0.052f, 0.17f + i * 0.045f),
                new Vector3(0.04f, 0.012f, 0.024f), silver);
        AddShape(gun, "EnergyCell", PrimitiveType.Cube,
            new Vector3(0.031f, -0.005f, 0.24f), new Vector3(0.008f, 0.04f, 0.16f), gunMat);
        AddShape(gun, "EnergyCellL", PrimitiveType.Cube,
            new Vector3(-0.031f, -0.005f, 0.24f), new Vector3(0.008f, 0.04f, 0.16f), gunMat);
        AddShape(gun, "AccentStripe", PrimitiveType.Cube,
            new Vector3(0f, -0.048f, 0.06f), new Vector3(0.064f, 0.016f, 0.34f), red);
        var barrel = AddShape(gun, "Barrel", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, 0.42f), new Vector3(0.030f, 0.11f, 0.030f), silver);
        barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var muzzle = AddShape(gun, "MuzzleBrake", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, 0.52f), new Vector3(0.046f, 0.05f, 0.046f), dark);
        muzzle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddShape(gun, "MuzzleRing", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, 0.545f), new Vector3(0.05f, 0.012f, 0.05f), red)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var grip = AddShape(gun, "Grip", PrimitiveType.Cube,
            new Vector3(0f, -0.115f, -0.11f), new Vector3(0.05f, 0.15f, 0.068f), dark);
        grip.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        AddShape(gun, "GripBase", PrimitiveType.Cube,
            new Vector3(0f, -0.185f, -0.135f), new Vector3(0.056f, 0.028f, 0.08f), red);
        var mag = AddShape(gun, "Magazine", PrimitiveType.Cube,
            new Vector3(0f, -0.105f, 0.07f), new Vector3(0.042f, 0.13f, 0.06f), silver);
        mag.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        AddShape(gun, "MagBase", PrimitiveType.Cube,
            new Vector3(0f, -0.175f, 0.085f), new Vector3(0.048f, 0.024f, 0.07f), dark);
        AddShape(gun, "TriggerGuard", PrimitiveType.Cube,
            new Vector3(0f, -0.075f, -0.035f), new Vector3(0.02f, 0.045f, 0.09f), dark);
        // Sight: mount + tube + lens
        AddShape(gun, "SightMount", PrimitiveType.Cube,
            new Vector3(0f, 0.075f, 0.0f), new Vector3(0.03f, 0.04f, 0.10f), dark);
        var sightTube = AddShape(gun, "SightTube", PrimitiveType.Cylinder,
            new Vector3(0f, 0.115f, 0.0f), new Vector3(0.042f, 0.055f, 0.042f), dark);
        sightTube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var lens = AddShape(gun, "SightLens", PrimitiveType.Cylinder,
            new Vector3(0f, 0.115f, 0.052f), new Vector3(0.034f, 0.006f, 0.034f), gunMat);
        lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddShape(gun, "FrontPost", PrimitiveType.Cube,
            new Vector3(0f, 0.075f, 0.33f), new Vector3(0.012f, 0.05f, 0.012f), silver);
        // Stock
        var stock = AddShape(gun, "Stock", PrimitiveType.Cube,
            new Vector3(0f, -0.015f, -0.27f), new Vector3(0.048f, 0.085f, 0.16f), dark);
        stock.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
        AddShape(gun, "ButtPad", PrimitiveType.Cube,
            new Vector3(0f, -0.025f, -0.355f), new Vector3(0.052f, 0.11f, 0.02f), red);
        // Real detail (Tauheed 30 Dec 2026: gun real dikhni chahiye):
        // handguard vents, ejection port, charging handle, selector,
        // screws, front grip, mag ribs, stock cheek rest.
        for (int i = 0; i < 3; i++)
        {
            AddShape(gun, "VentR" + i, PrimitiveType.Cube,
                new Vector3(0.030f, 0.02f, 0.18f + i * 0.055f),
                new Vector3(0.006f, 0.018f, 0.032f), silver);
            AddShape(gun, "VentL" + i, PrimitiveType.Cube,
                new Vector3(-0.030f, 0.02f, 0.18f + i * 0.055f),
                new Vector3(0.006f, 0.018f, 0.032f), silver);
        }
        AddShape(gun, "EjectionPort", PrimitiveType.Cube,
            new Vector3(0.033f, 0.028f, -0.04f),
            new Vector3(0.006f, 0.032f, 0.09f), silver);
        AddShape(gun, "ChargingHandle", PrimitiveType.Cube,
            new Vector3(0f, 0.045f, -0.205f),
            new Vector3(0.07f, 0.016f, 0.03f), silver);
        var selector = AddShape(gun, "Selector", PrimitiveType.Cylinder,
            new Vector3(0.036f, -0.02f, -0.10f),
            new Vector3(0.02f, 0.008f, 0.02f), red);
        selector.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        for (int i = 0; i < 4; i++)
        {
            var screw = AddShape(gun, "Screw" + i, PrimitiveType.Cylinder,
                new Vector3(0.036f, i % 2 == 0 ? 0.03f : -0.035f,
                    -0.14f + i * 0.09f),
                new Vector3(0.012f, 0.005f, 0.012f), silver);
            screw.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        var frontGrip = AddShape(gun, "FrontGrip", PrimitiveType.Cube,
            new Vector3(0f, -0.085f, 0.26f),
            new Vector3(0.042f, 0.11f, 0.055f), dark);
        frontGrip.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        for (int i = 0; i < 3; i++)
            AddShape(gun, "MagRib" + i, PrimitiveType.Cube,
                new Vector3(0f, -0.075f - i * 0.04f, 0.062f + i * 0.009f),
                new Vector3(0.046f, 0.012f, 0.064f), dark);
        AddShape(gun, "CheekRest", PrimitiveType.Cube,
            new Vector3(0f, 0.035f, -0.27f),
            new Vector3(0.052f, 0.03f, 0.13f), silver);
        // Scope turrets (upar/side ghundi) — scope asal lage
        var turretTop = AddShape(gun, "ScopeTurretTop",
            PrimitiveType.Cylinder, new Vector3(0f, 0.155f, 0.0f),
            new Vector3(0.03f, 0.018f, 0.03f), silver);
        var turretSide = AddShape(gun, "ScopeTurretSide",
            PrimitiveType.Cylinder, new Vector3(0.04f, 0.115f, 0.0f),
            new Vector3(0.026f, 0.014f, 0.026f), silver);
        turretSide.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        // ---- Real rifle detail pass 2 (Tauheed 30 Dec 2026) ----
        // Upper/lower receiver alag, gol handguard, poori rail,
        // gas block, bolt, panel lines, laser module, flashlight
        AddShape(gun, "UpperReceiver", PrimitiveType.Cube,
            new Vector3(0f, 0.045f, -0.02f), new Vector3(0.058f, 0.035f, 0.36f), steel);
        var hgRound = AddShape(gun, "HandguardRound", PrimitiveType.Cylinder,
            new Vector3(0f, 0.005f, 0.24f), new Vector3(0.062f, 0.10f, 0.062f), polymer);
        hgRound.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        for (int i = 0; i < 9; i++)
            AddShape(gun, "RailTooth" + i, PrimitiveType.Cube,
                new Vector3(0f, 0.068f, -0.16f + i * 0.055f),
                new Vector3(0.042f, 0.012f, 0.028f), dark);
        AddShape(gun, "GasBlock", PrimitiveType.Cube,
            new Vector3(0f, 0.045f, 0.36f), new Vector3(0.04f, 0.05f, 0.045f), steel);
        var gasTube = AddShape(gun, "GasTube", PrimitiveType.Cylinder,
            new Vector3(0f, 0.062f, 0.28f), new Vector3(0.012f, 0.09f, 0.012f), steel);
        gasTube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        for (int i = 0; i < 3; i++)
        {
            var flute = AddShape(gun, "BarrelRing" + i, PrimitiveType.Cylinder,
                new Vector3(0f, 0.025f, 0.40f + i * 0.045f),
                new Vector3(0.036f, 0.008f, 0.036f), dark);
            flute.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddShape(gun, "MuzzleSlot" + i, PrimitiveType.Cube,
                new Vector3(0f, 0.052f, 0.505f + i * 0.022f),
                new Vector3(0.02f, 0.01f, 0.012f), rubber);
        }
        AddShape(gun, "Bolt", PrimitiveType.Cube,
            new Vector3(0.035f, 0.03f, -0.06f), new Vector3(0.006f, 0.024f, 0.07f), steel);
        AddShape(gun, "MagRelease", PrimitiveType.Cube,
            new Vector3(0.036f, -0.03f, 0.02f), new Vector3(0.008f, 0.02f, 0.03f), red);
        AddShape(gun, "BoltRelease", PrimitiveType.Cube,
            new Vector3(-0.036f, 0.0f, -0.02f), new Vector3(0.008f, 0.035f, 0.02f), steel);
        for (int i = 0; i < 3; i++)
            AddShape(gun, "GripGroove" + i, PrimitiveType.Cube,
                new Vector3(0f, -0.085f - i * 0.04f, -0.082f - i * 0.014f),
                new Vector3(0.054f, 0.012f, 0.02f), rubber)
                .transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        var trigger = AddShape(gun, "Trigger", PrimitiveType.Cube,
            new Vector3(0f, -0.07f, -0.045f), new Vector3(0.012f, 0.045f, 0.014f), steel);
        trigger.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        // Laser module (side) + torch (neeche) — tactical asal look
        AddShape(gun, "LaserModule", PrimitiveType.Cube,
            new Vector3(0.045f, 0.01f, 0.30f), new Vector3(0.028f, 0.045f, 0.09f), polymer);
        var laserLens = AddShape(gun, "LaserLens", PrimitiveType.Cylinder,
            new Vector3(0.045f, 0.01f, 0.35f), new Vector3(0.016f, 0.006f, 0.016f), red);
        laserLens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var torch = AddShape(gun, "Torch", PrimitiveType.Cylinder,
            new Vector3(-0.045f, -0.01f, 0.28f), new Vector3(0.032f, 0.05f, 0.032f), steel);
        torch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var torchLens = AddShape(gun, "TorchLens", PrimitiveType.Cylinder,
            new Vector3(-0.045f, -0.01f, 0.335f), new Vector3(0.026f, 0.005f, 0.026f), gunMat);
        torchLens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        // Scope rings + bada objective lens
        for (int i = 0; i < 2; i++)
        {
            var ring = AddShape(gun, "ScopeRing" + i, PrimitiveType.Cylinder,
                new Vector3(0f, 0.115f, -0.035f + i * 0.07f),
                new Vector3(0.052f, 0.012f, 0.052f), steel);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        // Stock adjustment holes + sling mount
        for (int i = 0; i < 3; i++)
            AddShape(gun, "StockHole" + i, PrimitiveType.Cube,
                new Vector3(0.026f, -0.03f, -0.22f - i * 0.045f),
                new Vector3(0.004f, 0.014f, 0.014f), rubber);
        AddShape(gun, "SlingMount", PrimitiveType.Cube,
            new Vector3(0f, -0.075f, -0.30f), new Vector3(0.02f, 0.03f, 0.02f), steel);

        // ---- Har gun ke alag hisse (GunView.Refresh on/off karega) ----
        // Longshot: lambi barrel + bada scope
        var optLong = AddShape(gun, "OptLongshotBarrel", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, 0.62f), new Vector3(0.024f, 0.09f, 0.024f), steel);
        optLong.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var optScope = AddShape(gun, "OptLongshotScope", PrimitiveType.Cylinder,
            new Vector3(0f, 0.125f, 0.03f), new Vector3(0.055f, 0.085f, 0.055f), dark);
        optScope.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        // Rapid Viper: suppressor
        var optSup = AddShape(gun, "OptRapidSuppressor", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, 0.60f), new Vector3(0.05f, 0.075f, 0.05f), polymer);
        optSup.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        // Heavy Khanjar: bipod + box magazine
        for (int i = 0; i < 2; i++)
        {
            var leg = AddShape(gun, "OptHeavyBipod" + i, PrimitiveType.Cylinder,
                new Vector3(i == 0 ? -0.045f : 0.045f, -0.10f, 0.34f),
                new Vector3(0.014f, 0.09f, 0.014f), steel);
            leg.transform.localRotation = Quaternion.Euler(12f, 0f, i == 0 ? 18f : -18f);
        }
        AddShape(gun, "OptHeavyBoxMag", PrimitiveType.Cube,
            new Vector3(0f, -0.13f, 0.07f), new Vector3(0.07f, 0.11f, 0.10f), polymer);
        // Scatter Shaheen: chauda muzzle + pump grip
        var optScatter = AddShape(gun, "OptScatterMuzzle", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, 0.56f), new Vector3(0.065f, 0.045f, 0.065f), steel);
        optScatter.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddShape(gun, "OptScatterPump", PrimitiveType.Cube,
            new Vector3(0f, -0.045f, 0.26f), new Vector3(0.065f, 0.055f, 0.16f), polymer);
        gun.AddComponent<GunView>();

        // Muzzle flash — goli chalne par UIManager ise ek pal dikhata hai
        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "MuzzleFlash";
        flash.transform.SetParent(gun.transform, false);
        flash.transform.localPosition = new Vector3(0f, 0.025f, 0.56f);
        flash.transform.localScale = Vector3.one * 0.13f;
        flash.GetComponent<MeshRenderer>().sharedMaterial = gunMat;
        UnityEngine.Object.DestroyImmediate(flash.GetComponent<Collider>());
        flash.SetActive(false);
        return flash;
    }

    private static GameObject AddShape(GameObject parent, string name, PrimitiveType type,
        Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        // Gun ke colliders goli ki raycast me adchan banenge — hata do
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static void BuildLight()
    {
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.color = new Color(1f, 0.96f, 0.90f);
        light.shadows = LightShadows.None; // AR me zameen nahi, shadow kharcha bekaar
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        // Ambient/rim: gun ke kaale hisse camera background me ghul na
        // jayein — halki neeli ambient + doosri taraf se cyan rim light
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.28f, 0.40f);
        var rimGo = new GameObject("Rim Light");
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.intensity = 0.55f;
        rim.color = new Color(0.35f, 0.75f, 1f);
        rim.shadows = LightShadows.None;
        rimGo.transform.rotation = Quaternion.Euler(-20f, 140f, 0f);
    }

    // ------------------------------------------------------------------
    // Canvas + UI
    // ------------------------------------------------------------------
    private struct UiRefs
    {
        public GameObject MenuPanel, HudPanel, ResultPanel, ReloadingText;
        public TMP_InputField NameInput, CodeInput;
        public Button CreateButton, JoinButton, StartButton, FireButton, ReloadButton, BackButton;
        public TMP_Text StatusText, RoomCodeText, PlayerCountText;
        public TMP_Text HealthText, AmmoText, ScoreText, TimerText, WinnerText;
        public Slider HealthBar;
        public Image HitMarker, DamageFlash;
    }

    private static void BuildCanvas(out UiRefs ui)
    {
        ui = new UiRefs();

        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f); // LANDSCAPE
        // Expand: chaudi phone screen (20:9) par height 1080 units
        // pakki rahegi — match 0.5 par height sikud jaati thi aur
        // buttons ek dusre par chadh jaate the (30 Dec 2026 modes
        // page screenshot). Extra chaudai side margin banegi.
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        BuildMenuPanel(canvasGo.transform, ref ui);
        BuildHudPanel(canvasGo.transform, ref ui);
        BuildResultPanel(canvasGo.transform, ref ui);
    }

    private static void BuildMenuPanel(Transform canvas, ref UiRefs ui)
    {
        ui.MenuPanel = CreatePanel(canvas, "MenuPanel", PanelDark);
        Transform m = ui.MenuPanel.transform;

        // Upar ki patti (top bar ke peeche) + title block
        CreateBarAt(m, new Vector2(0.5f, 0.985f), new Vector2(1920f, 8f), FightRed);
        var title = CreateText(m, "Title", "GALI FIGHT AR", 104,
            new Vector2(0.27f, 0.765f), new Vector2(900f, 130f), FontStyles.Bold);
        title.color = Color.white;
        var tagline = CreateText(m, "Tagline", "REAL ROOM. REAL FRIENDS. LASER TAG.", 36,
            new Vector2(0.27f, 0.675f), new Vector2(900f, 56f), FontStyles.Bold);
        tagline.color = NeonCyan;

        ui.NameInput = CreateInput(m, "NameInput", "Your name",
            new Vector2(0.27f, 0.565f), characterLimit: 16);

        // Sabse bada kaam sabse bada button (research: ek clear PLAY action)
        ui.CreateButton = CreateButton(m, "CreateRoomButton",
            "CREATE ROOM", new Vector2(0.27f, 0.415f), FightRed,
            new Vector2(760f, 150f));
        CreateText(m, "OrText", "—  OR JOIN A FRIEND  —", 34,
            new Vector2(0.73f, 0.765f), new Vector2(760f, 55f), FontStyles.Bold)
            .color = new Color(0.58f, 0.64f, 0.76f);
        ui.CodeInput = CreateInput(m, "CodeInput", "Room code (4 letters)",
            new Vector2(0.73f, 0.665f), characterLimit: 4);
        ui.CodeInput.contentType = TMP_InputField.ContentType.Alphanumeric;
        ui.JoinButton = CreateButton(m, "JoinRoomButton",
            "JOIN ROOM", new Vector2(0.73f, 0.515f), ButtonDark,
            new Vector2(760f, 130f));
        ui.StartButton = CreateButton(m, "StartMatchButton",
            "START MATCH", new Vector2(0.73f, 0.365f), new Color(0.05f, 0.65f, 0.35f, 1f),
            new Vector2(760f, 145f));
        ui.StartButton.gameObject.SetActive(false);

        ui.StatusText = CreateText(m, "MenuStatusText", "", 38,
            new Vector2(0.5f, 0.235f), new Vector2(1200f, 70f));
        ui.RoomCodeText = CreateText(m, "RoomCodeText", "", 60,
            new Vector2(0.27f, 0.305f), new Vector2(760f, 80f), FontStyles.Bold);
        ui.RoomCodeText.color = NeonCyan;
        ui.PlayerCountText = CreateText(m, "PlayerCountText", "", 42,
            new Vector2(0.27f, 0.24f), new Vector2(760f, 65f));
    }

    private static void BuildHudPanel(Transform canvas, ref UiRefs ui)
    {
        ui.HudPanel = CreatePanel(canvas, "HudPanel", Color.clear);
        ui.HudPanel.GetComponent<Image>().raycastTarget = false;

        BuildCrosshair(ui.HudPanel.transform);
        ui.HitMarker = BuildHitMarker(ui.HudPanel.transform);

        // Damage flash — poori screen par halki laal parat
        var flashGo = CreatePanel(ui.HudPanel.transform, "DamageFlash",
            new Color(1f, 0f, 0f, 0.32f));
        ui.DamageFlash = flashGo.GetComponent<Image>();
        ui.DamageFlash.raycastTarget = false;
        flashGo.SetActive(false);

        ui.TimerText = CreateText(ui.HudPanel.transform, "TimerText", "5:00", 64,
            new Vector2(0.5f, 0.935f), new Vector2(340f, 96f), FontStyles.Bold);
        ui.ScoreText = CreateText(ui.HudPanel.transform, "ScoreText", "0", 56,
            new Vector2(0.105f, 0.905f), new Vector2(300f, 96f), FontStyles.Bold);

        // Health bar + number (neeche-baayein)
        ui.HealthBar = CreateHealthBar(ui.HudPanel.transform);
        ui.HealthText = CreateText(ui.HudPanel.transform, "HealthText", "100", 52,
            new Vector2(0.075f, 0.06f), new Vector2(180f, 84f), FontStyles.Bold);

        ui.AmmoText = CreateText(ui.HudPanel.transform, "AmmoText", "12 / 12", 56,
            new Vector2(0.89f, 0.795f), new Vector2(320f, 96f), FontStyles.Bold);
        ui.ReloadingText = CreateText(ui.HudPanel.transform, "ReloadingText", "RELOADING...", 48,
            new Vector2(0.5f, 0.38f), new Vector2(760f, 90f), FontStyles.Bold).gameObject;
        ui.ReloadingText.SetActive(false);

        ui.FireButton = CreateButton(ui.HudPanel.transform, "FireButton", "TAG",
            new Vector2(0.885f, 0.235f), FightRed, new Vector2(270f, 270f));
        // AIM asal Button hai (30 Dec 2026 review: sirf text tha,
        // runtime wiring fail ho to kabhi kaam nahi karta tha).
        // ScopeController is par scope cycle jodta hai.
        var aimButton = CreateButton(ui.HudPanel.transform, "AimButton",
            "AIM", new Vector2(0.115f, 0.30f),
            new Color(0.05f, 0.35f, 0.45f, 0.85f), new Vector2(210f, 210f));
        var aimLabel = aimButton.GetComponentInChildren<TMP_Text>();
        if (aimLabel != null) aimLabel.gameObject.name = "AimLabel";
        // RELOAD gol button, TAG jaisa (Tauheed 30 Dec 2026) —
        // icon + chhota text HudPolish runtime par lagata hai
        ui.ReloadButton = CreateButton(ui.HudPanel.transform, "ReloadButton", "RELOAD",
            new Vector2(0.885f, 0.52f), ButtonDark, new Vector2(200f, 200f));

        ui.HudPanel.SetActive(false); // match shuru hone par UIManager dikhayega
    }

    private static void BuildCrosshair(Transform parent)
    {
        var root = new GameObject("Crosshair", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        Place(root, new Vector2(0.5f, 0.5f), new Vector2(90f, 90f));

        // Chaar chhoti lakeerein + beech ka bindu; beech me khaali jagah
        // taaki nishana saaf dikhe
        CreateBar(root.transform, new Vector2(0f, 28f), new Vector2(4f, 26f));
        CreateBar(root.transform, new Vector2(0f, -28f), new Vector2(4f, 26f));
        CreateBar(root.transform, new Vector2(-28f, 0f), new Vector2(26f, 4f));
        CreateBar(root.transform, new Vector2(28f, 0f), new Vector2(26f, 4f));
        CreateBar(root.transform, Vector2.zero, new Vector2(5f, 5f));
    }

    private static Image BuildHitMarker(Transform parent)
    {
        // UIManager ek Image toggle karta hai; X do ghumi hui lakeeron se banta hai
        var root = new GameObject("HitMarker", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        Place(root, new Vector2(0.5f, 0.5f), new Vector2(70f, 70f));
        var img = root.GetComponent<Image>();
        img.color = Color.clear;      // parent dikhta nahi, sirf X dikhta hai
        img.raycastTarget = false;

        var bar1 = CreateBar(root.transform, Vector2.zero, new Vector2(56f, 7f), FightRed);
        bar1.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var bar2 = CreateBar(root.transform, Vector2.zero, new Vector2(56f, 7f), FightRed);
        bar2.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);

        root.SetActive(false);
        return img;
    }

    private static void BuildResultPanel(Transform canvas, ref UiRefs ui)
    {
        ui.ResultPanel = CreatePanel(canvas, "ResultPanel", PanelDark);
        ui.WinnerText = CreateText(ui.ResultPanel.transform, "WinnerText", "", 72,
            new Vector2(0.5f, 0.62f), new Vector2(1400f, 220f), FontStyles.Bold);
        ui.BackButton = CreateButton(ui.ResultPanel.transform, "BackToMenuButton",
            "BACK TO MENU", new Vector2(0.5f, 0.42f), ButtonDark);
        ui.ResultPanel.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Managers + UIManager wiring
    // ------------------------------------------------------------------
    private static void BuildManagers(UiRefs ui, GameObject muzzleFlash)
    {
        var managers = new GameObject("Managers");
        managers.AddComponent<RoomManager>();
        // GameManager RPC bhejta hai (match start/timer/result) — uske
        // liye scene PhotonView lazmi hai, warna photonView null hoga
        // aur match kabhi shuru nahi hoga. ViewID 900 scene ke liye
        // rakha hai (player views 1000+ se bante hain, takraav nahi).
        var managerView = managers.AddComponent<PhotonView>();
        managerView.ViewID = 900;
        managers.AddComponent<GameManager>();
        managers.AddComponent<PlayerSpawner>();
        var soundPool = managers.AddComponent<SoundPool>();
        // Gun wale hi clips SoundPool ko bhi do — GameSounds hit/kill/UI
        // awaazein inhi se pitch badal kar bajata hai (asli clips baad me).
        var soundSo = new SerializedObject(soundPool);
        SetRef(soundSo, "shootClip",
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/shoot.wav"));
        SetRef(soundSo, "reloadClip",
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/reload.wav"));
        SetRef(soundSo, "emptyClip",
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/empty.wav"));
        soundSo.ApplyModifiedPropertiesWithoutUndo();
        // Modes/bots/power-ups/pause/leaderboard — apni UI runtime par
        // khud banata hai (FeatureHub jaisa hi pattern). Component na
        // bhi ho to MatchDirector khud bootstrap ho jata hai.
        managers.AddComponent<MatchDirector>();
        var uiManager = managers.AddComponent<UIManager>();
        // Feature bundle (settings/profile/weapons/shop/stats/tutorial/results):
        // apni UI runtime par khud banata hai, isliye yahan sirf ye ek hook hai.
        managers.AddComponent<FeatureHub>();

        // UIManager ke [SerializeField] references Inspector ki jagah yahin jod do.
        // Button listeners UIManager.Start() khud lagata hai.
        var so = new SerializedObject(uiManager);
        SetRef(so, "menuPanel", ui.MenuPanel);
        SetRef(so, "nameInput", ui.NameInput);
        SetRef(so, "codeInput", ui.CodeInput);
        SetRef(so, "createRoomButton", ui.CreateButton);
        SetRef(so, "joinRoomButton", ui.JoinButton);
        SetRef(so, "menuStatusText", ui.StatusText);
        SetRef(so, "roomCodeText", ui.RoomCodeText);
        SetRef(so, "playerCountText", ui.PlayerCountText);
        SetRef(so, "startMatchButton", ui.StartButton);
        SetRef(so, "hudPanel", ui.HudPanel);
        SetRef(so, "healthBar", ui.HealthBar);
        SetRef(so, "healthText", ui.HealthText);
        SetRef(so, "ammoText", ui.AmmoText);
        SetRef(so, "scoreText", ui.ScoreText);
        SetRef(so, "timerText", ui.TimerText);
        SetRef(so, "reloadingText", ui.ReloadingText);
        SetRef(so, "hitMarker", ui.HitMarker);
        SetRef(so, "damageFlash", ui.DamageFlash);
        SetRef(so, "muzzleFlash", muzzleFlash);
        SetRef(so, "fireButton", ui.FireButton);
        SetRef(so, "reloadButton", ui.ReloadButton);
        SetRef(so, "resultPanel", ui.ResultPanel);
        SetRef(so, "winnerText", ui.WinnerText);
        SetRef(so, "backToMenuButton", ui.BackButton);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        // ASAL BUG (28 Dec 2026): InputSystemUIInputModule par editor me
        // AssignDefaultActions() karne se actions asset file me save nahi
        // hota, build wale scene me module khaali reh jata tha aur phone
        // ka touch buttons tak pahunchta hi nahi tha. Runtime par dobara
        // assign karne se bhi actions Enable nahi hote the.
        // Ilaaj: StandaloneInputModule (purana Input Manager,
        // activeInputHandler = Both hai) — koi actions asset nahi chahiye.
        // FeatureHub runtime par bhi yahi pakka karta hai.
        go.AddComponent<StandaloneInputModule>();
    }

    // ------------------------------------------------------------------
    // Player prefab
    // ------------------------------------------------------------------
    private static void BuildPlayerPrefab(Material hitboxMat, Material gunMat)
    {
        // Hit effect pool ke liye chhota neon gola prefab
        var fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "HitEffect";
        fx.transform.localScale = Vector3.one * 0.12f;
        fx.GetComponent<MeshRenderer>().sharedMaterial = gunMat;
        UnityEngine.Object.DestroyImmediate(fx.GetComponent<Collider>());
        GameObject fxPrefab = PrefabUtility.SaveAsPrefabAsset(fx, HitEffectPrefabPath);
        UnityEngine.Object.DestroyImmediate(fx);

        // Player: capsule hitbox = asli dost ke shareer ki jagah.
        // Halka pardarshi rakha hai taaki testing me dikhe kahan goli lagi;
        // release me MeshRenderer band kar dena (sirf collider chahiye).
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.localScale = new Vector3(0.7f, 0.85f, 0.7f); // ~1.7m uncha
        player.transform.position = new Vector3(0f, 0.85f, 0f);
        player.GetComponent<MeshRenderer>().sharedMaterial = hitboxMat;
        var hitbox = player.GetComponent<CapsuleCollider>();

        var view = player.AddComponent<PhotonView>();
        // Position sync: bina iske hitbox dost ke phone par spawn wali
        // jagah par hi atka rahega, asli dost ke saath chalega nahi.
        var transformView = player.AddComponent<PhotonTransformView>();
        transformView.m_SynchronizePosition = true;
        transformView.m_SynchronizeRotation = true;
        transformView.m_SynchronizeScale = false;
        view.ObservedComponents = new System.Collections.Generic.List<Component>
            { transformView };
        var health = player.AddComponent<PlayerHealth>();
        var gun = player.AddComponent<ShootingController>();
        var audio = player.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        // Hit effect pool player ke saath hi rakha hai — prefab scene ke
        // object ko reference nahi kar sakta, isliye pool andar hi hai
        var poolGo = new GameObject("HitEffectPool");
        poolGo.transform.SetParent(player.transform, false);
        var pool = poolGo.AddComponent<ObjectPool>();

        var poolSo = new SerializedObject(pool);
        SetRef(poolSo, "prefab", fxPrefab);
        poolSo.FindProperty("prewarmCount").intValue = 8;
        poolSo.FindProperty("maxSize").intValue = 24;
        poolSo.ApplyModifiedPropertiesWithoutUndo();

        var healthSo = new SerializedObject(health);
        var hitboxes = healthSo.FindProperty("hitboxColliders");
        hitboxes.arraySize = 1;
        hitboxes.GetArrayElementAtIndex(0).objectReferenceValue = hitbox;
        healthSo.ApplyModifiedPropertiesWithoutUndo();

        var gunSo = new SerializedObject(gun);
        SetRef(gunSo, "hitEffectPool", pool);
        SetRef(gunSo, "gunAudio", audio);
        // Gun ki awaazein project me pehle se bani hain (Assets/Audio,
        // khud synthesize ki hui — copyright ka koi issue nahi).
        SetRef(gunSo, "shootClip",
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/shoot.wav"));
        SetRef(gunSo, "reloadClip",
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/reload.wav"));
        SetRef(gunSo, "emptyClip",
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/empty.wav"));
        // arCamera khaali chhoda hai — ShootingController.Awake Camera.main
        // khud utha leta hai.
        gunSo.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
        UnityEngine.Object.DestroyImmediate(player);
    }

    // ------------------------------------------------------------------
    // Chhote helpers
    // ------------------------------------------------------------------
    private static void EnsureFolders()
    {
        foreach (string folder in new[] { "Assets/Scenes", "Assets/Prefabs", "Assets/Resources", "Assets/Materials" })
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            }
        }
    }

    private static Material CreateMaterial(string path, Color color,
        float metallic, float smoothness, bool transparent = false)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Standard");
        var mat = new Material(shader) { color = color };
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        if (transparent)
        {
            // URP + Standard dono ke liye pardarshi setting
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            // Standard shader ko transparent keyword bhi chahiye, warna
            // _Mode set hone ke baad bhi material opaque hi render hoga
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TMP_FontAsset cachedTmpFont;
    private static bool tmpFontLookedUp;

    private static TMP_FontAsset DefaultTmpFont()
    {
        if (!tmpFontLookedUp)
        {
            tmpFontLookedUp = true;
            cachedTmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (cachedTmpFont == null)
                Debug.LogWarning("[Gali Fight] TMP default font nahi mila — " +
                                 "TMP Essential Resources import karo, warna menu ka text nahi dikhega.");
        }
        return cachedTmpFont;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text,
        float fontSize, Vector2 anchor, Vector2 size,
        FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        Place(go, anchor, size);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        // Font khud assign karo. TMP Essential Resources import hue hon to
        // default font khud bhi lag jata hai, lekin scene banne ke time
        // font maujood na ho to text khaali font ke saath save ho jayega
        // aur phone par kuch dikhega hi nahi.
        TMP_FontAsset font = DefaultTmpFont();
        if (font != null)
            tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = style == FontStyles.Bold ? 2f : 0f;
        tmp.lineSpacing = 8f;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label,
        Vector2 anchor, Color color, Vector2? size = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go, anchor, size ?? new Vector2(560f, 120f));
        go.GetComponent<Image>().color = color;
        Vector2 btnSize = size ?? new Vector2(560f, 120f);
        CreateText(go.transform, "Label", label, btnSize.y > 135f ? 56 : 48,
            new Vector2(0.5f, 0.5f), new Vector2(btnSize.x - 24f, btnSize.y - 14f),
            FontStyles.Bold);
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.7f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.8f);
        colors.fadeDuration = 0.06f;
        button.colors = colors;
        button.targetGraphic = go.GetComponent<Image>();
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.22f);
        outline.effectDistance = new Vector2(2f, -2f);
        return button;
    }

    private static TMP_InputField CreateInput(Transform parent, string name,
        string placeholder, Vector2 anchor, int characterLimit)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image),
            typeof(TMP_InputField));
        go.transform.SetParent(parent, false);
        Place(go, anchor, new Vector2(760f, 105f));
        go.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.19f, 1f);

        var textArea = new GameObject("Text Area", typeof(RectTransform),
            typeof(RectMask2D));
        textArea.transform.SetParent(go.transform, false);
        var areaRt = (RectTransform)textArea.transform;
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = new Vector2(24f, 8f);
        areaRt.offsetMax = new Vector2(-24f, -8f);

        var placeholderText = CreateText(textArea.transform, "Placeholder", placeholder,
            42, new Vector2(0.5f, 0.5f), new Vector2(700f, 90f));
        placeholderText.color = new Color(0.45f, 0.50f, 0.62f);
        placeholderText.alignment = TextAlignmentOptions.Left;

        var inputText = CreateText(textArea.transform, "Text", "", 44,
            new Vector2(0.5f, 0.5f), new Vector2(760f, 90f));
        inputText.color = Color.white;
        inputText.fontStyle = FontStyles.Bold;
        inputText.alignment = TextAlignmentOptions.Left;

        var input = go.GetComponent<TMP_InputField>();
        input.textViewport = areaRt;
        input.textComponent = inputText;
        input.placeholder = placeholderText;
        input.characterLimit = characterLimit;
        return input;
    }

    private static Slider CreateHealthBar(Transform parent)
    {
        var go = new GameObject("HealthBar", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        Place(go, new Vector2(0.255f, 0.06f), new Vector2(460f, 44f));

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        Stretch(bg);
        bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        bg.GetComponent<Image>().raycastTarget = false;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        Stretch(fillArea);
        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        Stretch(fill);
        fill.GetComponent<Image>().color = new Color(0.15f, 0.85f, 0.3f);
        fill.GetComponent<Image>().raycastTarget = false;

        var slider = go.GetComponent<Slider>();
        slider.fillRect = (RectTransform)fill.transform;
        slider.targetGraphic = fill.GetComponent<Image>();
        slider.minValue = 0f;
        // UIManager health ko 0-1 fraction me bhejta hai
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false; // sirf dikhane ke liye, khinchne ke liye nahi
        return slider;
    }

    private static GameObject CreateBar(Transform parent, Vector2 offset, Vector2 size,
        Color? color = null)
    {
        var go = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color ?? Color.white;
        img.raycastTarget = false;
        return go;
    }

    private static void CreateBarAt(Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go, anchor, size);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    /// <summary>Anchor point par rakho, size fix.</summary>
    private static void Place(GameObject go, Vector2 anchor, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    private static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetRef(SerializedObject so, string property, UnityEngine.Object value)
    {
        SerializedProperty prop = so.FindProperty(property);
        if (prop == null)
        {
            Debug.LogWarning("[Gali Fight] Serialized field nahi mila: " + property +
                             " — script me naam badla hai kya?");
            return;
        }
        prop.objectReferenceValue = value;
    }

    /// <summary>
    /// Optional package ke component ko bina compile-time dependency ke lagao.
    /// Mila to true, na mila to warning (agar message diya ho) aur false.
    /// </summary>
    private static bool AddComponentByName(GameObject go, string typeName, string warnIfMissing)
    {
        Type type = Type.GetType(typeName);
        if (type == null)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(typeName);
                if (type != null) break;
            }
        }
        if (type == null)
        {
            if (warnIfMissing != null) Debug.LogWarning("[Gali Fight] " + warnIfMissing);
            return false;
        }
        go.AddComponent(type);
        return true;
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(
            EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == scenePath)) return;
        scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
