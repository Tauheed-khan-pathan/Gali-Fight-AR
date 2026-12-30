using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.InputSystem.XR;

/// <summary>
/// StartupGuard — game khulte hi band/atkne se bachao (30 Dec 2026:
/// v1.30 Oppo Reno 13 par install hua par open nahi ho raha tha).
///
/// Teen hifazat:
/// 1) AR session/camera menu par band rehta hai — ARCore init,
///    camera permission ya tracking ki gadbad home screen ko
///    khulne se nahi rok sakti. Match ka HUD dikhte hi AR chalu.
/// 2) Splash 5 second se zyada atke to khud hata do — loading
///    screen kabhi hamesha ke liye nahi rukegi.
/// 3) Koi startup error aaye to screen ke neeche chhota sa laal
///    text dikha do, taaki screenshot se asal wajah pakdi jaye —
///    game chup-chaap band nahi hoga.
/// </summary>
public class StartupGuard : MonoBehaviour
{
    private static StartupGuard instance;
    private ARSession arSession;
    private ARCameraManager arCameraManager;
    private ARCameraBackground arBackground;
    private TrackedPoseDriver poseDriver;
    private ARInputManager arInputManager;
    private float errorShownAt = -1f;
    private bool arStarted;
    private float startTime;
    private float pollTimer;
    private Text errorText;
    private string lastError;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("StartupGuard");
        instance = go.AddComponent<StartupGuard>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        startTime = Time.realtimeSinceStartup;
        Application.logMessageReceived += OnLog;
        // AR ko menu par roko (SceneBuilder bhi band rakhta hai,
        // ye dusri parat hai agar scene purana ho)
        try
        {
            arSession = FindFirstObjectByType<ARSession>();
            arCameraManager = FindFirstObjectByType<ARCameraManager>();
            arBackground = FindFirstObjectByType<ARCameraBackground>();
            poseDriver = FindFirstObjectByType<TrackedPoseDriver>();
            arInputManager = FindFirstObjectByType<ARInputManager>();
            SetArEnabled(false);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[StartupGuard] AR rokna fail: " + e.Message);
        }
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        if (instance == this) instance = null;
    }

    private void SetArEnabled(bool on)
    {
        if (arSession != null) arSession.enabled = on;
        if (arCameraManager != null) arCameraManager.enabled = on;
        if (arBackground != null) arBackground.enabled = on;
        if (poseDriver != null) poseDriver.enabled = on;
        if (arInputManager != null) arInputManager.enabled = on;
    }

    private void Update()
    {
        pollTimer -= Time.unscaledDeltaTime;
        if (pollTimer > 0f) return;
        pollTimer = 0.25f;
        float elapsed = Time.realtimeSinceStartup - startTime;

        // Splash failsafe: 5s se zyada atke to hata do
        if (elapsed > 5f)
        {
            var splash = GameObject.Find("SplashPanel");
            if (splash != null)
            {
                Debug.LogWarning("[StartupGuard] Splash atka tha, hataya.");
                Destroy(splash);
            }
        }

        // Match HUD dikha matlab khel shuru — ab AR chalu karo.
        // Menu par AR band rehne se home hamesha khulega.
        if (!arStarted)
        {
            var hud = GameObject.Find("HudPanel");
            var practice = GameObject.Find("PracticeRoot");
            bool inGame = (hud != null && hud.activeInHierarchy) ||
                          (practice != null && practice.activeInHierarchy);
            if (inGame)
            {
                arStarted = true;
                try { SetArEnabled(true); }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[StartupGuard] AR chalu fail: " +
                                     e.Message);
                }
                ArGyroCamera.ResetArWait();
                Debug.Log("[StartupGuard] Match shuru, AR chalu.");
            }
        }

        if (lastError != null && errorText == null)
        {
            ShowError(lastError);
            errorShownAt = elapsed;
        }
        // Error text 20s baad hata do, hamesha chipka na rahe
        if (errorText != null && errorShownAt > 0f &&
            elapsed - errorShownAt > 20f)
        {
            Destroy(errorText.gameObject);
            errorText = null;
            lastError = null;
            errorShownAt = -1f;
        }
    }

    private void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception)
        {
            // Sirf pehla asal error rakho, spam nahi
            if (lastError == null)
                lastError = condition;
        }
    }

    private void ShowError(string message)
    {
        try
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("StartupErrorText",
                typeof(RectTransform), typeof(Text));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.02f, 0.01f);
            rt.anchorMax = new Vector2(0.98f, 0.09f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            errorText = go.GetComponent<Text>();
            errorText.font = Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf");
            errorText.fontSize = 26;
            errorText.color = new Color(1f, 0.35f, 0.35f, 0.95f);
            errorText.raycastTarget = false;
            errorText.text = "Error: " + message;
            go.transform.SetAsLastSibling();
        }
        catch
        {
            // Error dikhana hi fail ho to chup raho, game chale
        }
    }
}
