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
        BuildSplash();
        StartMusic();
        Restyle();
    }

    // ---------------- Splash / loading ----------------
    private void BuildSplash()
    {
        splash = FeatureUi.Panel(canvasRoot, "SplashPanel", FeatureUi.Charcoal);
        splashGroup = splash.AddComponent<CanvasGroup>();
        // Laal upar patti + beech title block
        FeatureUi.Box(splash.transform, "SplashTopBar", new Vector2(0.5f, 0.985f),
            new Vector2(1920f, 10f), FeatureUi.FightRed);
        // Cinematic layers: skyline silhouette + orange frame ring
        for (int i = 0; i < 9; i++)
            FeatureUi.Box(splash.transform, "SplashSkyline" + i,
                new Vector2(0.06f + i * 0.11f, 0.10f),
                new Vector2(180f, 120f + (i % 4) * 70f),
                new Color(0.05f, 0.07f, 0.13f, 1f));
        FeatureUi.Box(splash.transform, "SplashFrame", new Vector2(0.5f, 0.66f),
            new Vector2(340f, 240f), new Color(1f, 0.55f, 0.10f, 0.16f));
        FeatureUi.Box(splash.transform, "SplashFrameEdge", new Vector2(0.5f, 0.775f),
            new Vector2(340f, 5f), FeatureUi.TacticalOrange);
        FeatureUi.Text(splash.transform, "SplashLogo", "GF", 150f,
            new Vector2(0.5f, 0.66f), new Vector2(500f, 220f),
            FontStyles.Bold, FeatureUi.FightRed);
        FeatureUi.Text(splash.transform, "SplashTitle", "GALI FIGHT AR", 96f,
            new Vector2(0.5f, 0.50f), new Vector2(1400f, 150f), FontStyles.Bold);
        FeatureUi.Text(splash.transform, "SplashTag", "REAL ROOM. REAL FRIENDS. LASER TAG.", 38f,
            new Vector2(0.5f, 0.415f), new Vector2(1300f, 70f),
            FontStyles.Bold, FeatureUi.NeonCyan);
        FeatureUi.Box(splash.transform, "SplashBarBg", new Vector2(0.5f, 0.30f),
            new Vector2(760f, 22f), new Color(1f, 1f, 1f, 0.14f));
        var bar = FeatureUi.Box(splash.transform, "SplashBar", new Vector2(0.5f, 0.30f),
            new Vector2(760f, 22f), FeatureUi.TacticalOrange);
        splashBar = (RectTransform)bar.transform;
        splashBar.pivot = new Vector2(0f, 0.5f);
        splashBar.anchorMin = splashBar.anchorMax = new Vector2(0.302f, 0.30f);
        splashBar.sizeDelta = new Vector2(10f, 22f);
        FeatureUi.Text(splash.transform, "SplashHint", "Loading arena...", 34f,
            new Vector2(0.5f, 0.24f), new Vector2(900f, 60f),
            FontStyles.Normal, FeatureUi.MutedText);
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
            float t = Mathf.Clamp01(splashTime / 1.5f);
            if (splashBar != null)
                splashBar.sizeDelta = new Vector2(10f + 750f * (1f - Mathf.Pow(1f - t, 3f)), 22f);
            if (splashTime > 1.5f)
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
        ChipBehind("TimerText", new Vector2(340f, 104f));
        ChipBehind("ScoreText", new Vector2(300f, 100f));
        ChipBehind("AmmoText", new Vector2(330f, 104f));
        ChipBehind("KdText", new Vector2(330f, 88f));
        ChipBehind("HealthText", new Vector2(250f, 96f));
        ChipBehind("ModeChip", new Vector2(980f, 76f));
        ChipBehind("CoinsText", new Vector2(430f, 84f));
        ChipBehind("ProfileChip", new Vector2(560f, 84f));
        // AIM gol ghaira
        Transform aim = FindDeep(canvasRoot, "AimLabel");
        if (aim != null && aim.parent.Find("AimRing") == null)
        {
            var ring = new GameObject("AimRing", typeof(RectTransform), typeof(Image));
            ring.transform.SetParent(aim.parent, false);
            var rt = (RectTransform)ring.transform;
            var art = (RectTransform)aim;
            rt.anchorMin = rt.anchorMax = art.anchorMin;
            rt.sizeDelta = new Vector2(250f, 250f);
            var img = ring.GetComponent<Image>();
            img.sprite = FeatureUi.CircleSprite;
            img.color = new Color(0.05f, 0.08f, 0.14f, 0.55f);
            img.raycastTarget = false;
            ring.transform.SetSiblingIndex(aim.GetSiblingIndex());
            var outline = ring.AddComponent<Outline>();
            outline.effectColor = new Color(0.13f, 0.83f, 0.93f, 0.8f);
            outline.effectDistance = new Vector2(3f, -3f);
        }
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
