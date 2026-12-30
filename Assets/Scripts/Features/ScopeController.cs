using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ScopeController — Tauheed 30 Dec 2026 14:34 spec:
/// AIM button = bas gun centre me aaye (ADS), zoom nahi.
/// SCOPE button = camera zoom 1x -> 2x -> 4x -> 8x -> 1x aur
/// screen par gol circle me asal scope (kaala ghaira +
/// crosshair); 2x simple, 4x bada, 8x aur bhi bada circle,
/// camera bhi utna hi zoom.
///
/// Purani galti (Tauheed ka phone test 30 Dec 2026): camera zoom
/// nahi ho raha tha, gun door ja rahi thi. Wajah: camera rect
/// zoom AR camera par kaam nahi karta (AR har frame apni
/// projection/rect khud likhta hai aur background footage rect
/// ko ignore karti hai), lekin gun ka counter-scale lag jaata
/// tha — isliye sirf gun chhoti/door dikhti thi.
///
/// Naya tareeka, render se theek pehle (Camera.onPreCull — AR ke
/// saare update ke baad, isliye AR ise mita nahi sakta):
/// 1) 3D duniya (drone) ke liye FOV zoom: FOV itna ghatao ki
///    cheez screen par zoom guna badi dikhe.
/// 2) Asal camera footage ke liye AR background material ka
///    _DisplayTransform beech se crop karo — footage bhi utni
///    hi badi dikhegi jitne drone, dono ka zoom ek jaisa.
/// 3) Gun ka size/position zoom ke ulta rakho taaki gun har
///    zoom par utni hi badi dikhe jitni 1x par — gun door
///    nahi jayegi, sirf nishana bada hoga.
/// </summary>
public class ScopeController : MonoBehaviour
{
    private static ScopeController instance;
    private static readonly int[] Levels = { 1, 2, 4, 8 };

    private int levelIndex;
    private bool aimOn; // AIM = gun centre, zoom alag hai
    // Scope overlay ke hisse (circle zoom ke hisaab se bada hota hai)
    private RectTransform ringRt;
    private RectTransform darkL, darkR, darkT, darkB;
    private RectTransform lineL, lineR, lineT, lineB;
    private Camera cam;
    private Button scopeButton;
    private TMP_Text scopeLabel;
    private GameObject scopeOverlay;
    private float scanTimer;
    private float currentZoom = 1f;
    private bool aimWired;
    private Transform gunTransform;
    private Vector3 gunBaseScale = Vector3.one;
    private bool gunCounterScaled;
    private ARCameraBackground arBackground;
    private Transform hudTransform;
    // Zoom accumulation rokne ke liye: pichhle frame me humne jo
    // projection/background matrix likha tha, wahi phir dikhe to
    // matlab AR ne naya nahi likha — base purana hi rakho.
    private Matrix4x4 baseProjection;
    private Matrix4x4 lastZoomedProjection;
    private bool hasBaseProjection;
    private Matrix4x4 baseDisplayTransform;
    private Matrix4x4 lastDisplayTransform;
    private bool hasBaseDisplay;

    public static int CurrentZoom =>
        instance != null ? Levels[instance.levelIndex] : 1;

    // Startup par NAHI banta (30 Dec 2026 v1.28+ startup crash
    // jaanch: home screen pehle, match systems match par).
    // StartupGuard match/practice shuru hote hi bulata hai.
    public static void EnsureCreated()
    {
        if (instance != null) return;
        var go = new GameObject("ScopeController");
        instance = go.AddComponent<ScopeController>();
        DontDestroyOnLoad(go);
    }

    private void OnEnable()
    {
        Camera.onPreCull += OnCameraPreCull;
        Camera.onPreRender += OnCameraPreRender;
    }

    private void OnDisable()
    {
        Camera.onPreCull -= OnCameraPreCull;
        Camera.onPreRender -= OnCameraPreRender;
    }

    /// <summary>
    /// Footage crop render se bilkul pehle lagao — AR background
    /// apna _DisplayTransform jis bhi waqt likhe, ye uske baad
    /// chalega (handler baad me register hua hai), isliye crop
    /// mita nahi sakta.
    /// </summary>
    private void OnCameraPreRender(Camera renderingCamera)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || renderingCamera != cam) return;
        float z = Mathf.Max(1f, currentZoom);
        if (z > 1.001f) ApplyBackgroundZoom(z);
    }

    private void Update()
    {
        // Match khatam (HUD band) to scope 1x par wapas — menu me
        // zoom laga na rahe, agla match scoped shuru na ho
        if (levelIndex != 0 && hudTransform != null &&
            !hudTransform.gameObject.activeInHierarchy)
        {
            levelIndex = 0;
            aimOn = false;
            if (scopeLabel != null) scopeLabel.text = "SCOPE 1x";
            if (scopeOverlay != null) scopeOverlay.SetActive(false);
            GunView.SetScope(false);
        }
        // Zoom dheere-dheere badle, jhatke se nahi
        float target = Levels[levelIndex];
        currentZoom = Mathf.Lerp(currentZoom, target, Time.deltaTime * 10f);
        if (Mathf.Abs(currentZoom - target) < 0.01f) currentZoom = target;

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
        hudTransform = hud.transform;
        if (hud.transform.Find("ScopeButton") != null)
        {
            scopeButton = hud.transform.Find("ScopeButton")
                .GetComponent<Button>();
            if (scopeLabel == null)
                scopeLabel = scopeButton.GetComponentInChildren<TMP_Text>();
            if (scopeOverlay == null)
            {
                Transform ov = hud.transform.Find("ScopeOverlay");
                if (ov != null) scopeOverlay = ov.gameObject;
                else BuildOverlay(hud.transform);
            }
            int zoom = Levels[levelIndex];
            if (scopeLabel != null) scopeLabel.text = "SCOPE " + zoom + "x";
            if (scopeOverlay != null) scopeOverlay.SetActive(zoom > 1);
            WireAimButton(hud.transform);
            return;
        }

        // AIM ghaira (baayein) ke upar gol SCOPE button — icon +
        // chhota text neeche, halka transparent (HudPolish sajata hai)
        scopeButton = FeatureUi.Button(hud.transform, "ScopeButton",
            "SCOPE 1x", new Vector2(0.115f, 0.52f),
            new Color(0.05f, 0.35f, 0.45f, 0.55f), new Vector2(190f, 190f), 34f);
        var scopeImage = scopeButton.GetComponent<Image>();
        if (scopeImage != null)
        {
            scopeImage.sprite = FeatureUi.CircleSprite;
            scopeImage.type = Image.Type.Simple;
        }
        scopeLabel = scopeButton.GetComponentInChildren<TMP_Text>();
        scopeButton.onClick.AddListener(CycleScope);
        BuildOverlay(hud.transform);
        WireAimButton(hud.transform);
    }

    /// <summary>
    /// AIM button: bas gun centre me aaye/jaaye (Tauheed
    /// 30 Dec 2026) — zoom SCOPE button se hota hai.
    /// </summary>
    private void WireAimButton(Transform hud)
    {
        Transform aim = hud.Find("AimButton");
        if (aim == null) aim = hud.Find("AimLabel");
        if (aim == null) return; // Update dobara try karega
        aimWired = true;
        var img = aim.GetComponent<Image>();
        if (img == null) img = aim.gameObject.AddComponent<Image>();
        if (aim.name == "AimLabel")
            img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;
        var btn = aim.GetComponent<Button>();
        if (btn == null) btn = aim.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.RemoveListener(CycleScope);
        btn.onClick.RemoveListener(ToggleAim);
        btn.onClick.AddListener(ToggleAim);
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
        ringRt = (RectTransform)ring.transform;
        var outline = ring.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.85f, 1f, 0.85f);
        outline.effectDistance = new Vector2(6f, -6f);

        // Kinare kaala (scope ke bahar andhera) — chaar paratein
        Color dark = new Color(0f, 0f, 0f, 0.55f);
        darkL = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeDarkL", new Vector2(0.09f, 0.5f),
            new Vector2(360f, 1080f), dark).transform;
        darkR = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeDarkR", new Vector2(0.91f, 0.5f),
            new Vector2(360f, 1080f), dark).transform;
        darkT = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeDarkT", new Vector2(0.5f, 0.94f),
            new Vector2(1920f, 140f), dark).transform;
        darkB = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeDarkB", new Vector2(0.5f, 0.06f),
            new Vector2(1920f, 140f), dark).transform;

        // Crosshair lakeerein (beech me khaali jagah)
        Color line = new Color(0f, 0.85f, 1f, 0.9f);
        lineL = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeLineL", new Vector2(0.41f, 0.5f),
            new Vector2(300f, 3f), line).transform;
        lineR = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeLineR", new Vector2(0.59f, 0.5f),
            new Vector2(300f, 3f), line).transform;
        lineT = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeLineT", new Vector2(0.5f, 0.64f),
            new Vector2(3f, 260f), line).transform;
        lineB = (RectTransform)FeatureUi.Box(scopeOverlay.transform,
            "ScopeLineB", new Vector2(0.5f, 0.36f),
            new Vector2(3f, 260f), line).transform;

        scopeOverlay.SetActive(false);
    }

    private void ToggleAim()
    {
        aimOn = !aimOn;
        ApplyAds();
    }

    private void ApplyAds()
    {
        // Gun centre me AIM se, ya scope zoom chalu ho tab bhi
        GunView.SetScope(aimOn || Levels[levelIndex] > 1);
    }

    private void CycleScope()
    {
        levelIndex = (levelIndex + 1) % Levels.Length;
        int zoom = Levels[levelIndex];
        if (scopeLabel != null) scopeLabel.text = "SCOPE " + zoom + "x";
        if (scopeOverlay != null) scopeOverlay.SetActive(zoom > 1);
        if (zoom > 1) SizeScopeCircle(zoom);
        ApplyAds();
        // Button scope overlay ke kaale hisso ke upar rahen
        if (scopeButton != null)
            scopeButton.transform.SetAsLastSibling();
    }

    /// <summary>
    /// Gol scope circle zoom ke hisaab se: 2x simple (chhota),
    /// 4x bada, 8x aur bhi bada (Tauheed 30 Dec 2026 photo
    /// jaisa kaala gol ghaira + crosshair). Kaale kinare circle
    /// ke hisaab se sarakte hain.
    /// </summary>
    private void SizeScopeCircle(int zoom)
    {
        float diameter = zoom >= 8 ? 1000f : zoom >= 4 ? 840f : 660f;
        if (ringRt != null) ringRt.sizeDelta = new Vector2(diameter, diameter);
        float sideW = Mathf.Max(0f, (1920f - diameter) * 0.5f);
        float topH = Mathf.Max(0f, (1080f - diameter) * 0.5f);
        PlacePart(darkL, new Vector2(sideW * 0.5f / 1920f, 0.5f),
            new Vector2(sideW, 1080f));
        PlacePart(darkR, new Vector2(1f - sideW * 0.5f / 1920f, 0.5f),
            new Vector2(sideW, 1080f));
        PlacePart(darkT, new Vector2(0.5f, 1f - topH * 0.5f / 1080f),
            new Vector2(1920f, topH));
        PlacePart(darkB, new Vector2(0.5f, topH * 0.5f / 1080f),
            new Vector2(1920f, topH));
        float lineLen = diameter * 0.36f;
        float gap = diameter * 0.07f;
        PlacePart(lineL, new Vector2(0.5f - (gap + lineLen * 0.5f) / 1920f, 0.5f),
            new Vector2(lineLen, 3f));
        PlacePart(lineR, new Vector2(0.5f + (gap + lineLen * 0.5f) / 1920f, 0.5f),
            new Vector2(lineLen, 3f));
        PlacePart(lineT, new Vector2(0.5f, 0.5f + (gap + lineLen * 0.5f) / 1080f),
            new Vector2(3f, lineLen));
        PlacePart(lineB, new Vector2(0.5f, 0.5f - (gap + lineLen * 0.5f) / 1080f),
            new Vector2(3f, lineLen));
    }

    private static void PlacePart(RectTransform rt, Vector2 anchor, Vector2 size)
    {
        if (rt == null) return;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    /// <summary>
    /// Render se theek pehle zoom lagao. AR camera manager apni
    /// projection isse pehle likh chuka hota hai, isliye yahan
    /// likha projection zoom is frame me pakka chalega.
    /// </summary>
    private void OnCameraPreCull(Camera renderingCamera)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || renderingCamera != cam) return;

        float z = Mathf.Max(1f, currentZoom);
        if (z <= 1.001f)
        {
            // 1x: asal projection yaad rakho (AR har frame likhta hai)
            baseProjection = cam.projectionMatrix;
            hasBaseProjection = true;
            RestoreGunScale();
            return;
        }
        if (!hasBaseProjection)
        {
            baseProjection = cam.projectionMatrix;
            hasBaseProjection = true;
        }
        else if (cam.projectionMatrix != lastZoomedProjection)
        {
            // AR ne taaza projection likha hai — wahi naya base hai.
            // (Wahi purana zoomed matrix dikhe to base mat badlo,
            // warna zoom har frame jama hota jayega.)
            baseProjection = cam.projectionMatrix;
        }
        // 1) 3D zoom (drone): projection ke m00/m11 (aur off-center
        // m02/m12) ko z se guna — cheez screen par z guna badi.
        // fieldOfView AR tracking me ignore hota hai kyunki AR
        // camera.projectionMatrix seedha set karta hai (review P0).
        Matrix4x4 proj = baseProjection;
        proj.m00 *= z;
        proj.m11 *= z;
        proj.m02 *= z;
        proj.m12 *= z;
        cam.projectionMatrix = proj;
        lastZoomedProjection = proj;

        // 2) Footage zoom OnCameraPreRender me lagta hai

        // 3) Gun utni hi badi dikhe jitni 1x par (door na jaye)
        CounterScaleGun(z);
    }

    private void RestoreGunScale()
    {
        if (gunTransform == null && cam != null)
            gunTransform = cam.transform.Find("Gun");
        if (gunTransform == null) return;
        if (gunCounterScaled)
        {
            // Zoom-out par asal scale wapas lagao, warna har scope
            // cycle me gun ~2% chhoti hoti jayegi (review P1)
            gunTransform.localScale = gunBaseScale;
            gunCounterScaled = false;
        }
        else
        {
            // 1x par jo scale hai wahi asal hai (weapon badalne par
            // GunView.Refresh scale badalta hai, yahan taaza pakdo)
            gunBaseScale = gunTransform.localScale;
        }
    }

    /// <summary>
    /// FOV zoom gun ko bhi bada kar deta hai. Gun ko zoom ke ulta
    /// scale karo aur camera se doori bhi usi hisaab se rakho, taaki
    /// screen par gun ka size aur jagah 1x jaisi hi rahe. GunView
    /// har frame position base se dobara likhta hai, isliye yahan
    /// ki adjustment agle frame me jama nahi hoti. Scale yahan
    /// har frame base se likha jaata hai (jama nahi hota).
    /// </summary>
    private void CounterScaleGun(float z)
    {
        if (gunTransform == null && cam != null)
            gunTransform = cam.transform.Find("Gun");
        if (gunTransform == null) return;
        Vector3 p = gunTransform.localPosition;
        // Doori itni kam na ho ki gun near-clip se kat jaye
        float newZ = Mathf.Max(p.z / z, 0.14f);
        float ratio = p.z > 0.001f ? newZ / p.z : 1f / z;
        // Screen par jagah ~ (offset/doori)/tan(FOV/2) aur size ~
        // scale/(doori*tan(FOV/2)). tan(FOV/2) z guna chhota hua
        // hai, isliye offset aur scale dono ratio/z guna rakho —
        // gun ki screen-jagah aur size 1x jaisi hi rahegi.
        float k = ratio / z;
        gunTransform.localPosition = new Vector3(p.x * k, p.y * k, newZ);
        gunTransform.localScale = gunBaseScale * k;
        gunCounterScaled = true;
    }

    /// <summary>
    /// Asal camera footage zoom. AR background shader texture ko
    /// _UnityDisplayTransform matrix se map karta hai; usi par
    /// beech-crop compose kar do: uv' = center + (uv-center)/z.
    /// AR har frame apna matrix dobara likhta hai aur ye onPreCull
    /// me uske baad chalta hai, isliye crop har frame taaza lagta
    /// hai, jama nahi hota. Matrix na mile to texture scale try
    /// karo; kuch na chale to 3D zoom phir bhi chalega.
    /// </summary>
    private void ApplyBackgroundZoom(float z)
    {
        try
        {
            if (arBackground == null && cam != null)
                arBackground = cam.GetComponent<ARCameraBackground>();
            if (arBackground == null) return;
            Material mat = arBackground.material;
            if (mat == null) return;

            // AR Foundation shader ki property _UnityDisplayTransform
            // hai aur wo row-vector hai: mul(float3(uv,1), matrix).
            // Crop display ke BAAD lagega: result = display * crop,
            // crop ki translation teesri row me (review P0).
            if (mat.HasProperty("_UnityDisplayTransform"))
            {
                Matrix4x4 display = mat.GetMatrix("_UnityDisplayTransform");
                if (!hasBaseDisplay || display != lastDisplayTransform)
                {
                    baseDisplayTransform = display;
                    hasBaseDisplay = true;
                }
                float inv = 1f / z;
                float c = 0.5f * (1f - inv);
                var crop = Matrix4x4.identity;
                crop.SetRow(0, new Vector4(inv, 0f, 0f, 0f));
                crop.SetRow(1, new Vector4(0f, inv, 0f, 0f));
                crop.SetRow(2, new Vector4(c, c, 1f, 0f));
                crop.SetRow(3, new Vector4(0f, 0f, 0f, 1f));
                Matrix4x4 result = baseDisplayTransform * crop;
                mat.SetMatrix("_UnityDisplayTransform", result);
                lastDisplayTransform = result;
            }
            else if (mat.HasProperty("_MainTex"))
            {
                float scale = 1f / z;
                float offset = (1f - scale) * 0.5f;
                mat.SetTextureScale("_MainTex", new Vector2(scale, scale));
                mat.SetTextureOffset("_MainTex", new Vector2(offset, offset));
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Scope] AR background zoom fail: " + e.Message);
        }
    }
}
