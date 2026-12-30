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
    private float currentZoom = 1f;
    private bool aimWired;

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
        if (scopeButton == null || !aimWired)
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
            // Pehle yahan return ho jaata tha — AIM button, label aur
            // overlay kabhi judte hi nahi the (30 Dec 2026: AIM kaam
            // nahi karta). Ab teeno har baar pakke karo.
            if (scopeLabel == null)
                scopeLabel = scopeButton.GetComponentInChildren<TMP_Text>();
            if (scopeOverlay == null)
            {
                Transform ov = hud.transform.Find("ScopeOverlay");
                if (ov != null) scopeOverlay = ov.gameObject;
                else BuildOverlay(hud.transform);
            }
            // Label/overlay asal zoom se milao (match ke baad
            // mismatch na rahe)
            int zoom = Levels[levelIndex];
            if (scopeLabel != null) scopeLabel.text = "SCOPE " + zoom + "x";
            if (scopeOverlay != null) scopeOverlay.SetActive(zoom > 1);
            WireAimButton(hud.transform);
            return;
        }

        // AIM ghaira (baayein neeche) ke upar, RELOAD se takraye nahi
        scopeButton = FeatureUi.Button(hud.transform, "ScopeButton",
            "SCOPE 1x", new Vector2(0.115f, 0.545f),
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
        Transform aim = hud.Find("AimButton");
        if (aim == null) aim = hud.Find("AimLabel");
        if (aim == null) return; // Update dobara try karega
        aimWired = true;
        var img = aim.GetComponent<Image>();
        if (img == null) img = aim.gameObject.AddComponent<Image>();
        // Asal AimButton ka rang rakho; purana text-label ho tabhi
        // pardarshi karo (sirf touch ke liye)
        if (aim.name == "AimLabel")
            img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;
        var btn = aim.GetComponent<Button>();
        if (btn == null) btn = aim.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.RemoveListener(CycleScope);
        btn.onClick.AddListener(CycleScope);
        // AIM sabse upar rahe — koi parat touch na roke
        aim.SetAsLastSibling();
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
        if (zoom <= 1 && cam.fieldOfView > 10f && cam.fieldOfView < 120f)
            baseFov = cam.fieldOfView; // device FOV taaza rakho
        // Asal zoom: camera rect bada karo — AR footage aur 3D dono
        // beech se crop hokar bade dikhenge. FOV lerp AR ke har-frame
        // reset se kabhi target tak pahunchta hi nahi tha, aur
        // background texture scale shader ignore karta hai
        // (30 Dec 2026 review).
        currentZoom = Mathf.Lerp(currentZoom, zoom, Time.deltaTime * 10f);
        if (Mathf.Abs(currentZoom - zoom) < 0.01f) currentZoom = zoom;
        float z = Mathf.Max(1f, currentZoom);
        cam.rect = new Rect((1f - z) * 0.5f, (1f - z) * 0.5f, z, z);
        // Sirf rect zoom: ye footage + 3D dono ko beech se crop
        // karta hai. Background texture bhi crop karne se footage
        // zoom ka square ho jaata (2x par 4x) aur drone se match
        // nahi karta — isliye texture zoom nahi lagta (30 Dec review).
        CounterScaleGun(z, zoom);
    }

    private Transform gunTransform;
    private Vector3 gunBaseScale = Vector3.one;
    private bool gunBaseCaptured;

    /// <summary>
    /// Rect zoom gun ko bhi 2x/4x/8x bada kar deta hai — 8x par
    /// sight lens crosshair ka center hi dhak degi (30 Dec 2026
    /// audit). Gun ko zoom ke ulta scale karo aur uski screen
    /// position bhi wahi rakho, taaki gun har zoom par utni hi
    /// badi dikhe jitni 1x par. GunView.Update har frame position
    /// base se dobara likhta hai, isliye yahan ki adjustment
    /// agle frame me jama nahi hoti.
    /// </summary>
    private void CounterScaleGun(float z, int targetZoom)
    {
        if (gunTransform == null && cam != null)
            gunTransform = cam.transform.Find("Gun");
        if (gunTransform == null) return;
        // 1x par asal scale yaad rakho (weapon badalne par GunView
        // scale badalta hai — 1x par taaza scale pakad lo)
        if (targetZoom <= 1 && z < 1.01f)
        {
            gunBaseScale = gunTransform.localScale;
            gunBaseCaptured = true;
            return;
        }
        if (!gunBaseCaptured)
        {
            gunBaseScale = gunTransform.localScale;
            gunBaseCaptured = true;
        }
        gunTransform.localScale = gunBaseScale / z;
        Vector3 p = gunTransform.localPosition;
        gunTransform.localPosition = new Vector3(p.x / z, p.y / z, p.z);
    }

    private ARCameraBackground arBackground;
    private Material appliedBgMaterial;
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
        try
        {
            if (arBackground == null && cam != null)
                arBackground = cam.GetComponent<ARCameraBackground>();
            if (arBackground == null) return;
            Material mat = arBackground.material;
            if (mat == null) return;
            // AR session material badal de to purana zoom gayab ho
            // jaata tha — material ya zoom badla ho tabhi dobara lagao
            if (mat == appliedBgMaterial &&
                Mathf.Approximately(appliedBgZoom, zoom)) return;
            float scale = 1f / Mathf.Max(1, zoom);
            float offset = (1f - scale) * 0.5f;
            mat.mainTextureScale = new Vector2(scale, scale);
            mat.mainTextureOffset = new Vector2(offset, offset);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTextureScale("_MainTex", new Vector2(scale, scale));
                mat.SetTextureOffset("_MainTex", new Vector2(offset, offset));
            }
            appliedBgMaterial = mat;
            appliedBgZoom = zoom;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Scope] AR background zoom fail: " + e.Message);
            appliedBgZoom = zoom; // baar-baar try mat karo
        }
    }
}
