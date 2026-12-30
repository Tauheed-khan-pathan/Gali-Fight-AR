using UnityEngine;

/// <summary>
/// GunView — camera ke saamne wali gun ko zinda rakhta hai:
/// halka bob/sway (saans jaisa), goli par recoil kick + muzzle
/// chamak ke saath wapas. Pehle gun bilkul pathar jaisi thi aur
/// goli chalne ka pata hi nahi chalta tha (Tauheed 29 Dec 2026:
/// "gun kaam nahi kar rahi, fire nahi ho raha").
/// ShootingController har goli par GunView.Kick() bulata hai aur
/// laser tracer dikhata hai — fire ab saaf dikhega.
/// </summary>
public class GunView : MonoBehaviour
{
    public static GunView Instance { get; private set; }

    private Vector3 basePos;
    private Quaternion baseRot;
    private float recoil;          // 1 = poora kick, 0 = normal
    private float time;
    private float scopeBlend;      // 0 = hip, 1 = scope ADS (gun center)
    private float scopeTarget;
    private float reloadStart = -1f;
    private float reloadDuration = 1.5f;
    private Transform magazine;
    private Transform magBase;
    private Vector3 magBasePos;
    private Vector3 magBaseBasePos;
    private Transform reloadHand;   // dusra haath (reload ke waqt)

    private void Awake()
    {
        Instance = this;
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        magazine = transform.Find("Magazine");
        magBase = transform.Find("MagBase");
        if (magazine != null) magBasePos = magazine.localPosition;
        if (magBase != null) magBaseBasePos = magBase.localPosition;
        // Haath startup par NAHI bante (30 Dec 2026 v1.28+
        // startup crash jaanch) — StartupGuard match shuru
        // hote hi EnsureHands bulata hai.
    }

    private bool handsBuilt;

    public static void EnsureHands()
    {
        if (Instance == null || Instance.handsBuilt) return;
        Instance.handsBuilt = true;
        try { Instance.BuildHands(); }
        catch (System.Exception e)
        { Debug.LogWarning("[GunView] Haath fail: " + e.Message); }
    }

    /// <summary>
    /// Haath banao (Tauheed 30 Dec 2026: reload animation basic
    /// hai, dusra haath dikhna chahiye reload karte hue).
    /// Ek haath hamesha grip par, dusra (baayein) haath reload ke
    /// waqt neeche se aakar magazine nikaalta/lagaata hai.
    /// Hatheli + ungliyaan + angootha + baanh (sleeve) — asal
    /// haath jaisa lage, dabba nahi.
    /// </summary>
    private void BuildHands()
    {
        if (transform.Find("GripHand") != null)
        {
            reloadHand = transform.Find("ReloadHand");
            return;
        }
        Material skin = FeatureUi.WorldMaterial(new Color(0.70f, 0.50f, 0.36f));
        if (skin.HasProperty("_Metallic")) skin.SetFloat("_Metallic", 0f);
        if (skin.HasProperty("_Smoothness")) skin.SetFloat("_Smoothness", 0.35f);
        if (skin.HasProperty("_Glossiness")) skin.SetFloat("_Glossiness", 0.35f);
        Material sleeve = FeatureUi.WorldMaterial(new Color(0.10f, 0.13f, 0.10f));
        if (sleeve.HasProperty("_Metallic")) sleeve.SetFloat("_Metallic", 0f);

        // Grip wala haath (hamesha dikhta hai)
        Transform gripHand = BuildHand("GripHand", skin, sleeve, 1f);
        gripHand.localPosition = new Vector3(0.012f, -0.125f, -0.115f);
        gripHand.localRotation = Quaternion.Euler(18f, 0f, -24f);

        // Reload wala dusra haath (sirf reload ke waqt)
        reloadHand = BuildHand("ReloadHand", skin, sleeve, -1f);
        reloadHand.gameObject.SetActive(false);
    }

    private Transform BuildHand(string name, Material skin,
        Material sleeve, float side)
    {
        var hand = new GameObject(name);
        hand.transform.SetParent(transform, false);

        // Hatheli: chapta gola
        HandPart(hand.transform, "Palm", PrimitiveType.Sphere,
            Vector3.zero, new Vector3(0.075f, 0.095f, 0.045f), skin);
        // Chaar ungliyaan: band mutthi jaisi, magazine/grip ke gird
        for (int i = 0; i < 4; i++)
        {
            var finger = HandPart(hand.transform, "Finger" + i,
                PrimitiveType.Capsule,
                new Vector3(side * 0.038f, 0.028f - i * 0.021f, 0.012f),
                new Vector3(0.019f, 0.034f, 0.019f), skin);
            finger.transform.localRotation =
                Quaternion.Euler(72f, 0f, side * 68f);
            // Ungli ka sira (naakhun wala hissa)
            HandPart(hand.transform, "Fingertip" + i, PrimitiveType.Sphere,
                new Vector3(side * 0.052f, 0.030f - i * 0.021f, -0.016f),
                Vector3.one * 0.019f, skin);
        }
        // Angootha doosri taraf
        var thumb = HandPart(hand.transform, "Thumb", PrimitiveType.Capsule,
            new Vector3(-side * 0.040f, -0.005f, 0.020f),
            new Vector3(0.020f, 0.036f, 0.020f), skin);
        thumb.transform.localRotation = Quaternion.Euler(58f, 0f, -side * 52f);
        // Kalai + baanh (sleeve) neeche-bahar jaati hui
        var wrist = HandPart(hand.transform, "Wrist", PrimitiveType.Cylinder,
            new Vector3(-side * 0.018f, -0.075f, -0.012f),
            new Vector3(0.052f, 0.05f, 0.052f), skin);
        wrist.transform.localRotation = Quaternion.Euler(10f, 0f, side * 16f);
        var arm = HandPart(hand.transform, "Sleeve", PrimitiveType.Cylinder,
            new Vector3(-side * 0.055f, -0.20f, -0.045f),
            new Vector3(0.082f, 0.16f, 0.082f), sleeve);
        arm.transform.localRotation = Quaternion.Euler(14f, 0f, side * 22f);
        return hand.transform;
    }

    private static GameObject HandPart(Transform parent, string name,
        PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().material = mat;
        return go;
    }

    /// <summary>
    /// Reload ke waqt dusre haath ki harkat: neeche se aakar
    /// magazine pakadta hai, nikaal kar neeche le jaata hai,
    /// naya magazine laakar lagaata hai, thapki dekar wapas
    /// neeche chala jaata hai. t = reload ka 0..1 hissa.
    /// </summary>
    private void AnimateReloadHand(float t, Vector3 magOffset)
    {
        if (reloadHand == null) return;
        reloadHand.gameObject.SetActive(true);
        // Magazine ke neeche pakadne ki jagah
        Vector3 gripMag = new Vector3(0f, -0.185f, 0.085f) + magOffset;
        Vector3 below = new Vector3(-0.09f, -0.46f, 0.02f);
        Vector3 pos;
        if (t < 0.15f)
            pos = Vector3.Lerp(below, gripMag, Smooth(t / 0.15f));
        else if (t < 0.55f)
            pos = gripMag; // purana magazine nikaal kar neeche
        else if (t < 0.65f)
            // Purana magazine neeche chhod kar haath gayab
            pos = Vector3.Lerp(gripMag, below, Smooth((t - 0.55f) / 0.10f));
        else if (t < 0.72f)
            // Naya magazine lekar neeche se upar (teleport nahi)
            pos = Vector3.Lerp(below, gripMag, Smooth((t - 0.65f) / 0.07f));
        else if (t < 0.88f)
            pos = gripMag; // naya magazine andar dhakelta hua
        else if (t < 0.94f)
            // Magazine ke neeche halki thapki (pakka baith gaya)
            pos = gripMag + Vector3.down *
                  (Mathf.Sin((t - 0.88f) / 0.06f * Mathf.PI) * 0.018f);
        else
            pos = Vector3.Lerp(gripMag, below, Smooth((t - 0.94f) / 0.06f));
        reloadHand.localPosition = pos;
        reloadHand.localRotation = Quaternion.Euler(
            -12f, 0f, 18f + Mathf.Sin(t * Mathf.PI) * 10f);
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private void Start()
    {
        // Gun par halki fill light — andhere me bhi detail dikhe,
        // asal rifle jaisi chamak aaye (camera ke saath chalti hai)
        var fillGo = new GameObject("GunFillLight");
        fillGo.transform.SetParent(transform, false);
        fillGo.transform.localPosition = new Vector3(0.12f, 0.18f, -0.05f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.intensity = 0.55f;
        fill.range = 1.1f;
        fill.color = new Color(1f, 0.94f, 0.86f);
        Refresh();
    }

    /// <summary>
    /// Chuni hui gun ke hisaab se model ka size/shape badlo — har
    /// gun gameplay me alag dikhe (Tauheed: 5 alag gun, jo choose
    /// karo wahi dikhe). Rang ApplyGunColour sambhalta hai.
    /// </summary>
    public static void Refresh()
    {
        if (Instance == null) return;
        Transform t = Instance.transform;
        switch (WeaponCatalog.Selected.Id)
        {
            case "rapid":   // halki, patli, tez
                t.localScale = new Vector3(0.88f, 0.9f, 0.94f); break;
            case "heavy":   // badi, bhari
                t.localScale = new Vector3(1.18f, 1.15f, 1.05f); break;
            case "longshot": // lambi barrel wali
                t.localScale = new Vector3(0.95f, 1f, 1.22f); break;
            case "scatter": // chaudi, chhoti blast gun
                t.localScale = new Vector3(1.22f, 1.1f, 0.85f); break;
            default:        // Striker balanced
                t.localScale = Vector3.one; break;
        }
        // Har gun ke khaas hisse sirf usi gun par dikhen
        string id = WeaponCatalog.Selected.Id;
        SetPart(t, "OptLongshotBarrel", id == "longshot");
        SetPart(t, "OptLongshotScope", id == "longshot");
        SetPart(t, "OptRapidSuppressor", id == "rapid");
        SetPart(t, "OptHeavyBipod0", id == "heavy");
        SetPart(t, "OptHeavyBipod1", id == "heavy");
        SetPart(t, "OptHeavyBoxMag", id == "heavy");
        SetPart(t, "OptScatterMuzzle", id == "scatter");
        SetPart(t, "OptScatterPump", id == "scatter");
    }

    private static void SetPart(Transform gun, string name, bool on)
    {
        Transform part = gun.Find(name);
        if (part != null && part.gameObject.activeSelf != on)
            part.gameObject.SetActive(on);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Kick()
    {
        if (Instance != null) Instance.recoil = 1f;
    }

    /// <summary>Scope on/off: gun screen ke center (ADS) me aati hai.</summary>
    public static void SetScope(bool scoped)
    {
        if (Instance != null) Instance.scopeTarget = scoped ? 1f : 0f;
    }

    /// <summary>
    /// Reload animation (Tauheed 30 Dec 2026): gun halki jhukti hai,
    /// magazine neeche nikal kar wapas lagta hai, aakhir me charging
    /// jhatka. Duration asal reload time ke barabar.
    /// </summary>
    public static void PlayReload(float duration)
    {
        if (Instance == null) return;
        EnsureHands();
        Instance.reloadStart = Time.time;
        Instance.reloadDuration = Mathf.Max(0.3f, duration);
    }

    public static void CancelReload()
    {
        if (Instance == null) return;
        Instance.reloadStart = -1f;
        Instance.ResetMagazine();
        if (Instance.reloadHand != null)
            Instance.reloadHand.gameObject.SetActive(false);
    }

    private void ResetMagazine()
    {
        if (magazine != null) magazine.localPosition = magBasePos;
        if (magBase != null) magBase.localPosition = magBaseBasePos;
    }

    private void Update()
    {
        time += Time.deltaTime;
        recoil = Mathf.Max(0f, recoil - Time.deltaTime * 7f);
        scopeBlend = Mathf.MoveTowards(scopeBlend, scopeTarget,
            Time.deltaTime * 6f);
        float bobY = Mathf.Sin(time * 1.7f) * 0.004f * (1f - scopeBlend);
        float bobX = Mathf.Cos(time * 1.15f) * 0.003f * (1f - scopeBlend);

        // Reload animation ke hisse: 0-0.35 mag bahar, 0.35-0.6 khaali,
        // 0.6-0.85 naya mag andar, 0.85-1 charging jhatka.
        float reloadTilt = 0f, reloadDrop = 0f, magOut = 0f;
        if (reloadStart >= 0f)
        {
            float t = (Time.time - reloadStart) / reloadDuration;
            if (t >= 1f)
            {
                reloadStart = -1f;
                ResetMagazine();
                if (reloadHand != null)
                    reloadHand.gameObject.SetActive(false);
            }
            else
            {
                reloadTilt = Mathf.Sin(t * Mathf.PI) * 14f;
                reloadDrop = Mathf.Sin(t * Mathf.PI) * 0.035f;
                if (t < 0.35f) magOut = t / 0.35f;
                else if (t < 0.72f) magOut = 1f;
                else if (t < 0.88f) magOut = 1f - (t - 0.72f) / 0.16f;
                else magOut = 0f;
                magOut = magOut * magOut * (3f - 2f * magOut); // smooth
                Vector3 magOffset = new Vector3(0f, -0.16f * magOut,
                    0.03f * magOut);
                if (magazine != null)
                    magazine.localPosition = magBasePos + magOffset;
                if (magBase != null)
                    magBase.localPosition = magBaseBasePos + magOffset;
                AnimateReloadHand(t, magOffset);
                if (t > 0.85f)
                    recoil = Mathf.Max(recoil, (t - 0.85f) / 0.15f * 0.6f);
            }
        }

        // Hip position se ADS (center, sight crosshair par) tak blend
        Vector3 adsPos = new Vector3(0f, -0.115f, 0.40f);
        Vector3 pos = Vector3.Lerp(basePos, adsPos, scopeBlend);
        transform.localPosition = pos + new Vector3(
            bobX, bobY + recoil * 0.012f - reloadDrop,
            -recoil * 0.045f);
        Quaternion adsRot = Quaternion.identity;
        transform.localRotation = Quaternion.Slerp(baseRot, adsRot,
            scopeBlend) * Quaternion.Euler(-recoil * 7f + reloadTilt,
                0f, Mathf.Sin(time * 0.9f) * 0.6f * (1f - scopeBlend)
                    + reloadTilt * 0.5f);
    }
}

/// <summary>
/// LaserTracer — goli ki lakeer (gun ke munh se nishane tak).
/// Ek hi LineRenderer dobara use hota hai, koi allocation nahi.
/// </summary>
public class LaserTracer : MonoBehaviour
{
    private static LaserTracer instance;
    private LineRenderer line;
    private float hideAt = -1f;

    public static void Show(Vector3 from, Vector3 to, Color colour)
    {
        if (instance == null)
        {
            var go = new GameObject("LaserTracer");
            instance = go.AddComponent<LaserTracer>();
            instance.line = go.AddComponent<LineRenderer>();
            instance.line.positionCount = 2;
            instance.line.useWorldSpace = true;
            instance.line.startWidth = 0.032f;
            instance.line.endWidth = 0.014f;
            instance.line.material = FeatureUi.WorldMaterial(colour);
            instance.line.startColor = Color.white;
            instance.line.endColor = Color.white;
            go.SetActive(false);
        }
        instance.line.SetPosition(0, from);
        instance.line.SetPosition(1, to);
        if (instance.line.material != null)
            instance.line.material.color = colour;
        instance.gameObject.SetActive(true);
        // Goli nikalti saaf dikhe (Tauheed 30 Dec 2026) — pehle
        // 0.09s me gayab ho jaati thi, pata hi nahi chalta tha
        instance.hideAt = Time.time + 0.16f;
    }

    private void Update()
    {
        if (hideAt > 0f && Time.time >= hideAt)
        {
            hideAt = -1f;
            gameObject.SetActive(false);
        }
    }
}

/// <summary>
/// ImpactFlash — goli lagne ki jagah par chhoti chamak, taaki
/// goli lagti hui bhi dikhe (Tauheed 30 Dec 2026). 8 ka pool,
/// match ke beech Instantiate nahi.
/// </summary>
public class ImpactFlash : MonoBehaviour
{
    private static ImpactFlash instance;
    private readonly GameObject[] flashes = new GameObject[8];
    private readonly float[] hideAt = new float[8];
    private int cursor;

    public static void Show(Vector3 position, Color colour)
    {
        if (instance == null)
        {
            var go = new GameObject("ImpactFlash");
            instance = go.AddComponent<ImpactFlash>();
            for (int i = 0; i < instance.flashes.Length; i++)
            {
                var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flash.name = "Impact" + i;
                flash.transform.SetParent(go.transform, false);
                Object.Destroy(flash.GetComponent<Collider>());
                flash.GetComponent<MeshRenderer>().material =
                    FeatureUi.WorldMaterial(colour);
                flash.SetActive(false);
                instance.flashes[i] = flash;
            }
        }
        GameObject f = instance.flashes[instance.cursor];
        instance.hideAt[instance.cursor] = Time.time + 0.18f;
        instance.cursor = (instance.cursor + 1) % instance.flashes.Length;
        f.transform.position = position;
        f.transform.localScale = Vector3.one * 0.22f;
        var renderer = f.GetComponent<MeshRenderer>();
        if (renderer != null && renderer.material != null)
            renderer.material.color = colour;
        f.SetActive(true);
    }

    private void Update()
    {
        float now = Time.time;
        for (int i = 0; i < flashes.Length; i++)
        {
            if (flashes[i] == null || !flashes[i].activeSelf) continue;
            if (now >= hideAt[i]) flashes[i].SetActive(false);
            else
                flashes[i].transform.localScale =
                    Vector3.one * (0.22f + (hideAt[i] - now) * 0.9f);
        }
    }
}
