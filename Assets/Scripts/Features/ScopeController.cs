using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ScopeController — firing scope sirf 2x, 4x, 8x (Tauheed
/// 30 Dec 2026). HUD par SCOPE ya AIM button: har tap par zoom
/// 1x -> 2x -> 4x -> 8x -> 1x. Scope jitna, camera zoom
/// utna hi: FOV = 2*atan(tan(baseFov/2)/zoom), matlab 2x scope par
/// cheez screen par dugni badi, 10x par das guna.
/// Scope on hone par gun center (ADS) me aati hai aur screen par
/// scope ghaira (ring) + crosshair lakeerein dikhti hain.
/// AR camera ka FOV har frame device se set hota hai, isliye zoom
/// LateUpdate me lagta hai (AR ke baad). Base FOV pehle frame ka
/// asal FOV hai, 1x par wahi wapas lag jata hai.
/// </summary>
public class ScopeController : MonoBehaviour
{
    private static ScopeController instance;
    private static readonly int[] Levels = { 1, 2, 4, 8 };

    private int levelIndex;
    private Camera cam;
    private float baseFov = -1f;
    private Button scopeButton;
    private TMP_Text scopeLabel;
    private GameObject scopeOverlay;
    private float scanTimer;

    public static int CurrentZoom =>
        instance != null ? Levels[instance.levelIndex] : 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ScopeController");
        instance = go.AddComponent<ScopeController>();
        DontDestroyOnLoad(go);
    }

    private void Update()
    {
        // HUD panel scene me pehle se hai (band haalat me) — button
        // usi ke andar lagao taaki match ke saath dikhe/chhupe.
        if (scopeButton == null)
        {
            scanTimer -= Time.deltaTime;
            if (scanTimer > 0f) return;
            scanTimer = 0.5f;
            BuildButton();
        }
    }

    private void BuildButton()
    {
        GameObject hud = null;
        foreach (GameObject go in
                 Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "HudPanel" && go.scene.IsValid())
            { hud = go; break; }
        }
        if (hud == null) return;
        if (hud.transform.Find("ScopeButton") != null)
        {
            scopeButton = hud.transform.Find("ScopeButton")
                .GetComponent<Button>();
            return;
        }

        // AIM ghaira (baayein neeche) ke upar, RELOAD se takraye nahi
        scopeButton = FeatureUi.Button(hud.transform, "ScopeButton",
            "SCOPE 1x", new Vector2(0.095f, 0.545f),
            FeatureUi.ButtonDark, new Vector2(250f, 105f), 40f);
        scopeLabel = scopeButton.GetComponentInChildren<TMP_Text>();
        scopeButton.onClick.AddListener(CycleScope);
        BuildOverlay(hud.transform);
        WireAimButton(hud.transform);
    }

    /// <summary>
    /// AIM ghaira bhi button hai (Tauheed: AIM kaam nahi karta) —
    /// dabane par scope cycle hota hai, bilkul SCOPE button jaisa.
    /// </summary>
    private void WireAimButton(Transform hud)
    {
        Transform aim = hud.Find("AimLabel");
        if (aim == null || aim.GetComponent<Button>() != null) return;
        var img = aim.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f); // dikhega nahi, sirf touch
        img.raycastTarget = true;
        var btn = aim.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(CycleScope);
    }

    private void BuildOverlay(Transform hud)
    {
        scopeOverlay = new GameObject("ScopeOverlay",
            typeof(RectTransform));
        scopeOverlay.transform.SetParent(hud, false);
        FeatureUi.Stretch(scopeOverlay);

        // Scope ghaira: bada gol kinara beech me
        var ring = FeatureUi.Box(scopeOverlay.transform, "ScopeRing",
            new Vector2(0.5f, 0.5f), new Vector2(760f, 760f),
            new Color(0f, 0f, 0f, 0.0f));
        ring.sprite = FeatureUi.CircleSprite;
        ring.raycastTarget = false;
        var outline = ring.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.85f, 1f, 0.85f);
        outline.effectDistance = new Vector2(6f, -6f);

        // Kinare kaala (scope ke bahar andhera) — chaar paratein
        Color dark = new Color(0f, 0f, 0f, 0.55f);
        FeatureUi.Box(scopeOverlay.transform, "ScopeDarkL",
            new Vector2(0.09f, 0.5f), new Vector2(360f, 1080f), dark)
            .raycastTarget = false;
        FeatureUi.Box(scopeOverlay.transform, "ScopeDarkR",
            new Vector2(0.91f, 0.5f), new Vector2(360f, 1080f), dark)
            .raycastTarget = false;
        FeatureUi.Box(scopeOverlay.transform, "ScopeDarkT",
            new Vector2(0.5f, 0.94f), new Vector2(1920f, 140f), dark)
            .raycastTarget = false;
        FeatureUi.Box(scopeOverlay.transform, "ScopeDarkB",
            new Vector2(0.5f, 0.06f), new Vector2(1920f, 140f), dark)
            .raycastTarget = false;

        // Crosshair lakeerein (beech me khaali jagah)
        Color line = new Color(0f, 0.85f, 1f, 0.9f);
        FeatureUi.Box(scopeOverlay.transform, "ScopeLineL",
            new Vector2(0.41f, 0.5f), new Vector2(300f, 3f), line)
            .raycastTarget = false;
        FeatureUi.Box(scopeOverlay.transform, "ScopeLineR",
            new Vector2(0.59f, 0.5f), new Vector2(300f, 3f), line)
            .raycastTarget = false;
        FeatureUi.Box(scopeOverlay.transform, "ScopeLineT",
            new Vector2(0.5f, 0.64f), new Vector2(3f, 260f), line)
            .raycastTarget = false;
        FeatureUi.Box(scopeOverlay.transform, "ScopeLineB",
            new Vector2(0.5f, 0.36f), new Vector2(3f, 260f), line)
            .raycastTarget = false;

        scopeOverlay.SetActive(false);
    }

    private void CycleScope()
    {
        levelIndex = (levelIndex + 1) % Levels.Length;
        int zoom = Levels[levelIndex];
        if (scopeLabel != null) scopeLabel.text = "SCOPE " + zoom + "x";
        if (scopeOverlay != null) scopeOverlay.SetActive(zoom > 1);
        GunView.SetScope(zoom > 1);
    }

    private void LateUpdate()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
        }
        if (baseFov < 0f)
        {
            // Pehla asal FOV hi 1x hai (AR device jo de)
            if (cam.fieldOfView > 10f && cam.fieldOfView < 120f)
                baseFov = cam.fieldOfView;
            else
                baseFov = 60f;
        }
        int zoom = Levels[levelIndex];
        float target = zoom <= 1
            ? baseFov
            : 2f * Mathf.Atan(Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad)
                / zoom) * Mathf.Rad2Deg;
        // Smooth zoom — ekdum jhatka nahi
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target,
            Time.deltaTime * 10f);
        ApplyBackgroundZoom(zoom);
    }

    private ARCameraBackground arBackground;
    private float appliedBgZoom = -1f;

    /// <summary>
    /// Asal camera footage zoom (Tauheed: zoom footage par nahi ho
    /// raha tha). AR background apni texture se banta hai, FOV se
    /// nahi badalta — isliye background material ki texture ko
    /// beech se crop karke bada dikhao: scale 1/zoom, offset beech.
    /// Fail ho to chup-chaap chhodo, 3D zoom phir bhi chalega.
    /// </summary>
    private void ApplyBackgroundZoom(int zoom)
    {
        if (Mathf.Approximately(appliedBgZoom, zoom)) return;
        try
        {
            if (arBackground == null && cam != null)
                arBackground = cam.GetComponent<ARCameraBackground>();
            if (arBackground == null) return;
            Material mat = arBackground.material;
            if (mat == null) return;
            float scale = 1f / Mathf.Max(1, zoom);
            float offset = (1f - scale) * 0.5f;
            mat.mainTextureScale = new Vector2(scale, scale);
            mat.mainTextureOffset = new Vector2(offset, offset);
            appliedBgZoom = zoom;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Scope] AR background zoom fail: " + e.Message);
            appliedBgZoom = zoom; // baar-baar try mat karo
        }
    }
}
