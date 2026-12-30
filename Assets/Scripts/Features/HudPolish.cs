using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HudPolish — gameplay HUD ko Tauheed ke 30 Dec 2026 spec par
/// rakhta hai, bina purani sahi cheezein chhede:
/// - TAG, AIM, SCOPE, RELOAD sab gol (circle) button, beech me
///   real icon, neeche chhota text, halke transparent.
/// - Health line se: dil icon + line + number (100).
/// - Bullets line se: bullet icon + line + 6/12.
/// - Damage mile to screen ke kinaron/corners par halka laal
///   blood effect ~1 second, phir gayab.
/// Purane health bar/number aur ammo text chhupa diye jaate hain
/// taaki HUD par overload na ho. Ye runtime par HudPanel ke
/// andar banta hai, isliye scene dobara banne par bhi chalega.
/// </summary>
public class HudPolish : MonoBehaviour
{
    private Transform hud;
    private float scanTimer;
    private bool built;

    private Image healthFill;
    private TMP_Text healthNumber;
    private Image ammoFill;
    private TMP_Text ammoNumber;
    private readonly Image[] bloodEdges = new Image[4];
    private float bloodUntil = -1f;
    private int lastHealth = -1;
    private int lastAmmo = -1;
    private int lastMagazine = -1;

    private static HudPolish instance;

    // Startup par NAHI banta (30 Dec 2026 v1.28+ startup crash
    // jaanch: home screen pehle, match systems match par).
    // StartupGuard match/practice shuru hote hi bulata hai.
    public static void EnsureCreated()
    {
        if (instance != null) return;
        var go = new GameObject("HudPolish");
        instance = go.AddComponent<HudPolish>();
        DontDestroyOnLoad(go);
    }

    private void Update()
    {
        if (built && hud == null)
        {
            // Scene reload par purane refs khatam — dobara banao
            built = false;
            lastHealth = -1;
            lastAmmo = -1;
            lastMagazine = -1;
        }
        if (!built)
        {
            scanTimer -= Time.deltaTime;
            if (scanTimer > 0f) return;
            scanTimer = 0.5f;
            TryBuild();
            return;
        }
        RefreshLines();
        RefreshBlood();
        // SCOPE button baad me banta hai — jab dikhe, use bhi gol karo
        if (hud != null && hud.Find("ScopeButton") != null &&
            hud.Find("ScopeButton/HudIcon") == null)
            StyleCircleButton(hud.Find("ScopeButton"), "practice",
                new Color(0.05f, 0.35f, 0.45f, 0.55f));
    }

    private void TryBuild()
    {
        foreach (GameObject go in
                 Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "HudPanel" && go.scene.IsValid())
            { hud = go.transform; break; }
        }
        if (hud == null) return;

        // Gol button: icon beech me, chhota text neeche, transparent
        StyleCircleButton(hud.Find("FireButton"), "weapons",
            new Color(0.92f, 0.16f, 0.20f, 0.62f));
        StyleCircleButton(hud.Find("AimButton"), "crosshair",
            new Color(0.05f, 0.35f, 0.45f, 0.55f));
        StyleCircleButton(hud.Find("ReloadButton"), "reload",
            new Color(0.08f, 0.11f, 0.19f, 0.55f));
        if (hud.Find("ScopeButton") != null)
            StyleCircleButton(hud.Find("ScopeButton"), "practice",
                new Color(0.05f, 0.35f, 0.45f, 0.55f));

        // Purane health/ammo hisse chhupao (overload khatam) —
        // unki jagah neeche wali saaf lines aayengi
        Hide(hud.Find("HealthBar"));
        Hide(hud.Find("HealthText"));
        Hide(hud.Find("AmmoText"));

        BuildHealthLine();
        BuildAmmoLine();
        BuildBloodEdges();
        built = true;
    }

    private static void Hide(Transform t)
    {
        if (t != null) t.gameObject.SetActive(false);
    }

    private void StyleCircleButton(Transform button, string iconName,
        Color fill)
    {
        if (button == null) return;
        var image = button.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = FeatureUi.CircleSprite;
            image.type = Image.Type.Simple;
            image.color = fill; // halka transparent
            image.raycastTarget = true;
        }
        // FeatureUi.Button ki chaukor Shine patti gol button se
        // bahar niklegi — hata do
        Transform shine = button.Find("Shine");
        if (shine != null) shine.gameObject.SetActive(false);
        var rt = (RectTransform)button;
        float size = Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y);
        if (button.name == "ReloadButton") size = 200f;
        rt.sizeDelta = new Vector2(size, size);

        // Icon beech me (upar ki taraf), text chhota neeche
        if (button.Find("HudIcon") == null)
        {
            var icon = FeatureUi.Icon(button, iconName,
                new Vector2(0.5f, 0.60f), size * 0.42f, Color.white);
            icon.gameObject.name = "HudIcon";
        }
        var label = button.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.fontSize = 30f;
            label.alignment = TextAlignmentOptions.Center;
            var labelRt = (RectTransform)label.transform;
            labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0.20f);
            labelRt.pivot = new Vector2(0.5f, 0.5f);
            labelRt.anchoredPosition = Vector2.zero;
            labelRt.sizeDelta = new Vector2(size, 44f);
            label.raycastTarget = false;
        }
    }

    /// <summary>Dil icon + health line + number, neeche-baayein.</summary>
    private void BuildHealthLine()
    {
        var root = new GameObject("HealthLine", typeof(RectTransform));
        root.transform.SetParent(hud, false);
        FeatureUi.Place(root, new Vector2(0.155f, 0.062f),
            new Vector2(520f, 64f));

        FeatureUi.Icon(root.transform, "heart", new Vector2(0.055f, 0.5f),
            52f, new Color(1f, 0.25f, 0.30f));

        var bg = FeatureUi.Box(root.transform, "HealthLineBg",
            new Vector2(0.47f, 0.5f), new Vector2(360f, 20f),
            new Color(0f, 0f, 0f, 0.55f));
        bg.raycastTarget = false;
        healthFill = FeatureUi.Box(root.transform, "HealthLineFill",
            new Vector2(0.47f, 0.5f), new Vector2(360f, 20f),
            new Color(0.20f, 0.95f, 0.35f));
        healthFill.raycastTarget = false;
        // Fill baayein se ghatega: pivot baayein kinare par
        var fillRt = (RectTransform)healthFill.transform;
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.anchoredPosition = new Vector2(-180f, 0f);

        healthNumber = FeatureUi.Text(root.transform, "HealthLineNumber",
            "100", 46f, new Vector2(0.90f, 0.5f), new Vector2(110f, 60f),
            FontStyles.Bold, Color.white);
    }

    /// <summary>Bullet icon + ammo line + 6/12, neeche-daayein.</summary>
    private void BuildAmmoLine()
    {
        var root = new GameObject("AmmoLine", typeof(RectTransform));
        root.transform.SetParent(hud, false);
        FeatureUi.Place(root, new Vector2(0.815f, 0.062f),
            new Vector2(460f, 64f));

        FeatureUi.Icon(root.transform, "ammo", new Vector2(0.06f, 0.5f),
            52f, FeatureUi.Gold);

        var bg = FeatureUi.Box(root.transform, "AmmoLineBg",
            new Vector2(0.44f, 0.5f), new Vector2(270f, 20f),
            new Color(0f, 0f, 0f, 0.55f));
        bg.raycastTarget = false;
        ammoFill = FeatureUi.Box(root.transform, "AmmoLineFill",
            new Vector2(0.44f, 0.5f), new Vector2(270f, 20f),
            FeatureUi.Gold);
        ammoFill.raycastTarget = false;
        var fillRt = (RectTransform)ammoFill.transform;
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.anchoredPosition = new Vector2(-135f, 0f);

        ammoNumber = FeatureUi.Text(root.transform, "AmmoLineNumber",
            "12/12", 46f, new Vector2(0.88f, 0.5f), new Vector2(130f, 60f),
            FontStyles.Bold, Color.white);
    }

    /// <summary>
    /// Kinaron/corners par laal blood effect ki chaar paratein.
    /// Damage par ~1 second dikhta hai, phir dheere-dheere gayab.
    /// </summary>
    private void BuildBloodEdges()
    {
        var colour = new Color(0.75f, 0.02f, 0.04f, 0f);
        bloodEdges[0] = Edge("BloodTop", new Vector2(0.5f, 0.965f),
            new Vector2(1920f, 110f), colour);
        bloodEdges[1] = Edge("BloodBottom", new Vector2(0.5f, 0.035f),
            new Vector2(1920f, 110f), colour);
        bloodEdges[2] = Edge("BloodLeft", new Vector2(0.028f, 0.5f),
            new Vector2(120f, 1080f), colour);
        bloodEdges[3] = Edge("BloodRight", new Vector2(0.972f, 0.5f),
            new Vector2(120f, 1080f), colour);
    }

    private Image Edge(string name, Vector2 anchor, Vector2 size, Color colour)
    {
        var img = FeatureUi.Box(hud, name, anchor, size, colour);
        img.raycastTarget = false;
        img.gameObject.SetActive(false);
        return img;
    }

    private void RefreshLines()
    {
        PlayerHealth local = PlayerRegistry.Local;
        if (local == null) return;

        int health = Mathf.Max(0, local.CurrentHealth);
        if (health != lastHealth)
        {
            // Health ghati = damage mila — blood effect chalao
            if (lastHealth > 0 && health < lastHealth &&
                !GameSettings.HideFlashes)
                bloodUntil = Time.time + 1f;
            lastHealth = health;
            float fraction = local.MaxHealth > 0
                ? (float)health / local.MaxHealth : 0f;
            if (healthFill != null)
            {
                var rt = (RectTransform)healthFill.transform;
                rt.sizeDelta = new Vector2(360f * Mathf.Clamp01(fraction), 20f);
                healthFill.color = fraction > 0.5f
                    ? new Color(0.20f, 0.95f, 0.35f)
                    : fraction > 0.25f
                        ? new Color(1f, 0.75f, 0.10f)
                        : new Color(0.95f, 0.15f, 0.15f);
            }
            if (healthNumber != null) healthNumber.text = health.ToString();
        }

        var gun = local.GetComponent<ShootingController>();
        if (gun == null) return;
        if (gun.AmmoInMagazine != lastAmmo ||
            gun.MagazineSize != lastMagazine)
        {
            lastAmmo = gun.AmmoInMagazine;
            lastMagazine = gun.MagazineSize;
            float fraction = lastMagazine > 0
                ? (float)lastAmmo / lastMagazine : 0f;
            if (ammoFill != null)
            {
                var rt = (RectTransform)ammoFill.transform;
                rt.sizeDelta = new Vector2(270f * Mathf.Clamp01(fraction), 20f);
                ammoFill.color = lastAmmo == 0
                    ? new Color(0.95f, 0.15f, 0.15f) : FeatureUi.Gold;
            }
            if (ammoNumber != null)
                ammoNumber.text = lastAmmo + "/" + lastMagazine;
        }
    }

    private void RefreshBlood()
    {
        float remaining = bloodUntil - Time.time;
        bool show = remaining > 0f;
        float alpha = show ? 0.30f * Mathf.Clamp01(remaining) : 0f;
        for (int i = 0; i < bloodEdges.Length; i++)
        {
            Image edge = bloodEdges[i];
            if (edge == null) continue;
            if (edge.gameObject.activeSelf != show)
                edge.gameObject.SetActive(show);
            if (show)
            {
                Color c = edge.color;
                c.a = alpha;
                edge.color = c;
            }
        }
    }
}
