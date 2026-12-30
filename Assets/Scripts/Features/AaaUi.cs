using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// AaaUi — AAA UI/UX layer (29 Dec 2026, Tauheed ka redesign mission).
/// Existing screens ke upar design system lagata hai: splash, rounded
/// premium surfaces, HUD chips, gol TAG/AIM, panel frames, menu music.
/// Gameplay logic bilkul nahi chhedta. Decoration raycast band hai.
/// </summary>
public class AaaUi : MonoBehaviour
{
    private static AaaUi instance;
    private Transform canvasRoot;
    private float scanTimer;
    private GameObject splash;
    private CanvasGroup splashGroup;
    private RectTransform splashBar;
    private float splashTime;
    private RectTransform splashBg;
    private Image splashOverlay;
    private readonly System.Collections.Generic.List<RectTransform> splashFog =
        new System.Collections.Generic.List<RectTransform>();
    private readonly System.Collections.Generic.List<RectTransform> splashParticles =
        new System.Collections.Generic.List<RectTransform>();
    private AudioSource music;
    private readonly HashSet<EntityId> chipped = new HashSet<EntityId>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("AaaUi");
        instance = go.AddComponent<AaaUi>();
        DontDestroyOnLoad(go);
    }

    private void Start()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        canvasRoot = canvas.transform;
        // Ek hissa fail ho to baaki na ruke (30 Dec 2026 startup fix)
        try { BuildSplash(); }
        catch (System.Exception e)
        { Debug.LogWarning("[AaaUi] Splash fail: " + e.Message); }
        try { StartMusic(); }
        catch (System.Exception e)
        { Debug.LogWarning("[AaaUi] Music fail: " + e.Message); }
        try { Restyle(); }
        catch (System.Exception e)
        { Debug.LogWarning("[AaaUi] Restyle fail: " + e.Message); }
    }

    // ---------------- Splash / loading ----------------
    // Tauheed 29 Dec 2026: bheji hui arena image startup background hai.
    // Binary push nahi ho sakta, isliye image optimized JPEG ke base64
    // text ke roop me Resources/startup-bg.txt me hai; runtime par
    // texture banti hai. Cover positioning: aspect ratio barkarar,
    // stretch nahi — screen bharne ke liye halka crop ho sakta hai.
    private void BuildSplash()
    {
        splash = FeatureUi.Panel(canvasRoot, "SplashPanel", FeatureUi.Charcoal);
        splashGroup = splash.AddComponent<CanvasGroup>();
        Transform root = splash.transform;

        // Background image (sirf background — loading UI upar alag hai)
        Sprite bgSprite = FeatureUi.LoadBackgroundSprite("startup-bg");
        if (bgSprite != null)
        {
            var bgGo = new GameObject("SplashBackground",
                typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(root, false);
            splashBg = (RectTransform)bgGo.transform;
            splashBg.anchorMin = splashBg.anchorMax = new Vector2(0.5f, 0.5f);
            splashBg.pivot = new Vector2(0.5f, 0.5f);
            // Cover: 1920x1080 reference ko bhare, aspect na bigde.
            // Zoom animation ke liye 8% extra bada rakha hai.
            float imgAspect = bgSprite.rect.width / bgSprite.rect.height;
            float w = 1920f * 1.08f;
            float h = w / imgAspect;
            if (h < 1080f * 1.08f) { h = 1080f * 1.08f; w = h * imgAspect; }
            splashBg.sizeDelta = new Vector2(w, h);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.preserveAspect = false; // size hi cover hisaab se hai
            bgImg.raycastTarget = false;
        }

        // Halka dark overlay + neeche gradient (text padhne ke liye)
        var overlay = FeatureUi.Box(root, "SplashOverlay", new Vector2(0.5f, 0.5f),
            new Vector2(1920f, 1080f), new Color(0.01f, 0.02f, 0.05f, 0.12f));
        overlay.sprite = null;
        splashOverlay = overlay;
        for (int i = 0; i < 4; i++)
        {
            var shade = FeatureUi.Box(root, "SplashShade" + i,
                new Vector2(0.5f, 0.04f + i * 0.07f), new Vector2(1920f, 90f),
                new Color(0f, 0f, 0.02f, 0.34f - i * 0.08f));
            shade.sprite = null;
        }

        // Halki fog paratein (dheere behengi)
        for (int i = 0; i < 3; i++)
        {
            var fog = FeatureUi.Box(root, "SplashFog" + i,
                new Vector2(0.30f + i * 0.22f, 0.30f + i * 0.16f),
                new Vector2(900f, 150f),
                new Color(0.65f, 0.78f, 0.95f, 0.05f + i * 0.015f));
            FeatureUi.StyleImage(fog, true);
            splashFog.Add((RectTransform)fog.transform);
        }
        // Minimal particles
        for (int i = 0; i < 18; i++)
        {
            float x = (i * 0.173f) % 1f;
            float y = (i * 0.291f) % 1f;
            Color c = i % 3 == 0 ? FeatureUi.FightRed : FeatureUi.NeonCyan;
            c.a = 0.4f;
            var p = FeatureUi.Box(root, "SplashParticle" + i, new Vector2(x, y),
                new Vector2(5f, 5f), c);
            FeatureUi.StyleImage(p, true);
            splashParticles.Add((RectTransform)p.transform);
        }

        // Loading UI — neeche-baayein, character (daayein) saaf dikhe
        FeatureUi.Box(root, "SplashTopBar", new Vector2(0.5f, 0.985f),
            new Vector2(1920f, 8f), FeatureUi.FightRed);
        var title = FeatureUi.Text(root, "SplashTitle",
            "GALI FIGHT <color=#FF1A26>AR</color>", 92f,
            new Vector2(0.29f, 0.265f), new Vector2(980f, 130f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        var shadow = title.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
        shadow.effectDistance = new Vector2(0f, -4f);
        FeatureUi.Text(root, "SplashTag",
            "REAL ROOM. REAL FRIENDS. LASER TAG.", 34f,
            new Vector2(0.29f, 0.185f), new Vector2(980f, 56f),
            FontStyles.Bold, FeatureUi.NeonCyan, TextAlignmentOptions.Left);
        FeatureUi.Box(root, "SplashBarBg", new Vector2(0.29f, 0.115f),
            new Vector2(760f, 20f), new Color(1f, 1f, 1f, 0.16f));
        var bar = FeatureUi.Box(root, "SplashBar", new Vector2(0.29f, 0.115f),
            new Vector2(760f, 20f), FeatureUi.TacticalOrange);
        splashBar = (RectTransform)bar.transform;
        splashBar.pivot = new Vector2(0f, 0.5f);
        splashBar.anchorMin = splashBar.anchorMax =
            new Vector2(0.29f - 380f / 1920f, 0.115f);
        splashBar.sizeDelta = new Vector2(10f, 20f);
        FeatureUi.Text(root, "SplashHint", "Loading arena...", 32f,
            new Vector2(0.29f, 0.062f), new Vector2(980f, 50f),
            FontStyles.Normal, new Color(0.85f, 0.90f, 0.98f),
            TextAlignmentOptions.Left);
        splash.transform.SetAsLastSibling();
    }

    // ---------------- Menu music (original, code-synthesized) ----------------
    private void StartMusic()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.clip = MakeMusicLoop();
        music.volume = 0.16f; // AudioListener volume pehle se lagta hai
        music.Play();
    }

    private static AudioClip MakeMusicLoop()
    {
        const int rate = 22050;
        const int seconds = 8;
        var clip = AudioClip.Create("GaliMenuLoop", rate * seconds, 1, rate, false);
        var data = new float[rate * seconds];
        // Gehra tactical pad: A minor arpeggio, halki pulse — original.
        float[] notes = { 110f, 130.81f, 164.81f, 196f, 164.81f, 130.81f, 98f, 146.83f };
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate;
            int step = Mathf.FloorToInt(t) % notes.Length;
            float f = notes[step];
            float env = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f * 0.5f);
            float v = Mathf.Sin(t * Mathf.PI * 2f * f) * 0.30f
                    + Mathf.Sin(t * Mathf.PI * 2f * f * 2f) * 0.10f
                    + Mathf.Sin(t * Mathf.PI * 2f * 55f) * 0.18f;
            // Loop seam smooth
            float fade = Mathf.Min(1f, Mathf.Min(t, seconds - t) * 4f);
            data[i] = v * env * fade * 0.7f;
        }
        clip.SetData(data, 0);
        return clip;
    }

    // ---------------- Restyle scan ----------------
    private void Update()
    {
        if (splash != null)
        {
            splashTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(splashTime / 2.4f);
            if (splashBar != null)
                splashBar.sizeDelta = new Vector2(10f + 750f * (1f - Mathf.Pow(1f - t, 3f)), 20f);
            // Bahut slow zoom + halka camera pan (character frame me rahe)
            if (splashBg != null)
            {
                float zoom = 1f + 0.045f * t;
                splashBg.localScale = new Vector3(zoom, zoom, 1f);
                splashBg.anchoredPosition = new Vector2(-26f * t, 10f * t);
            }
            // Soft lighting variation
            if (splashOverlay != null)
            {
                Color oc = splashOverlay.color;
                oc.a = 0.12f + 0.035f * Mathf.Sin(splashTime * 1.6f);
                splashOverlay.color = oc;
            }
            // Fog dheere behti hai
            for (int i = 0; i < splashFog.Count; i++)
            {
                if (splashFog[i] == null) continue;
                Vector2 a = splashFog[i].anchorMin;
                a.x += Time.unscaledDeltaTime * (0.006f + i * 0.003f);
                if (a.x > 1.25f) a.x = -0.25f;
                splashFog[i].anchorMin = splashFog[i].anchorMax = a;
            }
            // Particles halke upar
            for (int i = 0; i < splashParticles.Count; i++)
            {
                if (splashParticles[i] == null) continue;
                Vector2 a = splashParticles[i].anchorMin;
                a.y += Time.unscaledDeltaTime * 0.018f;
                a.x += Mathf.Sin(splashTime * 1.3f + i) * 0.0004f;
                if (a.y > 1.02f) a.y = -0.02f;
                splashParticles[i].anchorMin = splashParticles[i].anchorMax = a;
            }
            if (splashTime > 2.4f)
            {
                splashGroup.alpha = Mathf.Max(0f, splashGroup.alpha - Time.unscaledDeltaTime * 3f);
                splashGroup.blocksRaycasts = false;
                if (splashGroup.alpha <= 0f) { Destroy(splash); splash = null; }
            }
        }
        if (music != null)
            music.volume = 0.16f; // AudioListener volume pehle se lagta hai
        scanTimer -= Time.unscaledDeltaTime;
        if (scanTimer <= 0f) { scanTimer = 0.6f; Restyle(); }
    }

    private void Restyle()
    {
        if (canvasRoot == null) return;
        // Ek hi font poore game me (Tauheed 29 Dec 2026): har TMP text
        // wahi font + wahi spacing, button label ek line me
        if (FeatureUi.Font != null)
        {
            foreach (TMP_Text t in canvasRoot.GetComponentsInChildren<TMP_Text>(true))
            {
                // Gaming font wala title/logo mat chhedo — ye scan
                // har 0.6s me use purane font par wapas kar deta tha
                if (t.font != FeatureUi.Font &&
                    t.font != FeatureUi.GamingFont) t.font = FeatureUi.Font;
                float spacing = t.fontStyle == FontStyles.Bold ? 2f : 0f;
                if (Mathf.Abs(t.characterSpacing - spacing) > 0.01f)
                    t.characterSpacing = spacing;
                if (t.transform.parent != null &&
                    t.transform.parent.GetComponent<Button>() != null &&
                    t.textWrappingMode != TextWrappingModes.NoWrap)
                {
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.overflowMode = TextOverflowModes.Ellipsis;
                }
            }
        }
        foreach (Button b in canvasRoot.GetComponentsInChildren<Button>(true))
        {
            var img = b.GetComponent<Image>();
            if (img == null) continue;
            bool round = b.name == "FireButton";
            if (img.sprite == null) FeatureUi.StyleImage(img, round);
            if (b.GetComponent<Shadow>() == null)
            {
                var sh = b.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
                sh.effectDistance = new Vector2(0f, -6f);
            }
        }
        // HUD chips: text ke peeche gehra dabba, camera par padhna aasan
        // HUD saaf rakho (30 Dec 2026: text/icon overload) — sirf
        // timer aur ammo ke peeche chip, baaki seedha text
        ChipBehind("TimerText", new Vector2(340f, 104f));
        ChipBehind("AmmoText", new Vector2(300f, 104f));
        HudIcon("TimerText", "clock", -138f, FeatureUi.NeonCyan);
        HudIcon("AmmoText", "ammo", -138f, FeatureUi.Gold);
        // TAG button par crosshair, RELOAD par reload icon
        Transform fire = FindDeep(canvasRoot, "FireButton");
        if (fire != null && fire.Find("Icon_crosshair") == null)
        {
            FeatureUi.Icon(fire, "crosshair", new Vector2(0.5f, 0.70f),
                92f, Color.white);
            var fireLabel = fire.GetComponentInChildren<TMP_Text>();
            if (fireLabel != null)
                FeatureUi.Place(fireLabel.gameObject, new Vector2(0.5f, 0.30f),
                    new Vector2(240f, 80f));
        }
        Transform reload = FindDeep(canvasRoot, "ReloadButton");
        if (reload != null && reload.Find("Icon_reload") == null)
        {
            FeatureUi.Icon(reload, "reload", new Vector2(0.17f, 0.5f),
                54f, FeatureUi.NeonCyan);
            var reloadLabel = reload.GetComponentInChildren<TMP_Text>();
            if (reloadLabel != null)
                FeatureUi.Place(reloadLabel.gameObject, new Vector2(0.60f, 0.5f),
                    new Vector2(235f, 80f));
        }
        // Coins/Profile ke peeche chip nahi — header bar pehle se hai,
        // bade chips nav buttons par chadh rahe the (overlap)
        // AIM gol ghaira
        Transform aim = FindDeep(canvasRoot, "AimLabel");
        if (aim != null && aim.parent.Find("AimRing") == null)
        {
            var ring = new GameObject("AimRing", typeof(RectTransform), typeof(Image));
            ring.transform.SetParent(aim.parent, false);
            var rt = (RectTransform)ring.transform;
            var art = (RectTransform)aim;
            rt.anchorMin = rt.anchorMax = art.anchorMin;
            rt.sizeDelta = new Vector2(210f, 210f);
            var img = ring.GetComponent<Image>();
            img.sprite = FeatureUi.CircleSprite;
            img.color = new Color(0.05f, 0.08f, 0.14f, 0.55f);
            img.raycastTarget = false;
            ring.transform.SetSiblingIndex(aim.GetSiblingIndex());
            var outline = ring.AddComponent<Outline>();
            outline.effectColor = new Color(0.13f, 0.83f, 0.93f, 0.8f);
            outline.effectDistance = new Vector2(3f, -3f);
            // AIM ghaira ke andar real target icon, label neeche
            Vector2 aimAnchor = art.anchorMin;
            aimAnchor.y += 42f / 1080f;
            FeatureUi.Icon(aim.parent, "practice", aimAnchor, 92f,
                FeatureUi.NeonCyan);
            art.anchoredPosition = new Vector2(0f, -72f);
        }
    }

    /// <summary>HUD text ke baayein real icon (ek hi baar lagta hai).</summary>
    private void HudIcon(string textName, string icon, float dxPx, Color color)
    {
        Transform t = FindDeep(canvasRoot, textName);
        if (t == null || t.parent.Find("Icon_" + icon) != null) return;
        var rt = (RectTransform)t;
        Vector2 anchor = rt.anchorMin;
        anchor.x += dxPx / 1920f;
        FeatureUi.Icon(t.parent, icon, anchor, 48f, color);
    }

    private void ChipBehind(string name, Vector2 size)
    {
        Transform t = FindDeep(canvasRoot, name);
        if (t == null || !chipped.Add(t.GetEntityId())) return;
        var rt = (RectTransform)t;
        var chip = new GameObject(name + "Chip", typeof(RectTransform), typeof(Image));
        chip.transform.SetParent(t.parent, false);
        var crt = (RectTransform)chip.transform;
        crt.anchorMin = crt.anchorMax = rt.anchorMin;
        crt.pivot = rt.pivot;
        crt.anchoredPosition = rt.anchoredPosition;
        crt.sizeDelta = size;
        var img = chip.GetComponent<Image>();
        img.color = new Color(0.03f, 0.05f, 0.09f, 0.72f);
        img.raycastTarget = false;
        FeatureUi.StyleImage(img);
        chip.transform.SetSiblingIndex(t.GetSiblingIndex());
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
