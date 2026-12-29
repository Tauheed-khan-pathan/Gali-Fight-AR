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

    private void Awake()
    {
        Instance = this;
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
    }

    private void Start() { Refresh(); }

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
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Kick()
    {
        if (Instance != null) Instance.recoil = 1f;
    }

    private void Update()
    {
        time += Time.deltaTime;
        recoil = Mathf.Max(0f, recoil - Time.deltaTime * 7f);
        float bobY = Mathf.Sin(time * 1.7f) * 0.004f;
        float bobX = Mathf.Cos(time * 1.15f) * 0.003f;
        transform.localPosition = basePos + new Vector3(
            bobX, bobY + recoil * 0.012f, -recoil * 0.045f);
        transform.localRotation = baseRot *
            Quaternion.Euler(-recoil * 7f, 0f, Mathf.Sin(time * 0.9f) * 0.6f);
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
            instance.line.startWidth = 0.016f;
            instance.line.endWidth = 0.006f;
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
        instance.hideAt = Time.time + 0.09f;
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
