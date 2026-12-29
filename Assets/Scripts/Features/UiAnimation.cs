using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UiAnimation — lobby/result background + UI animation (v1.5).
/// Khud bootstrap hota hai, scene wiring nahi chahiye.
/// - Animated gali (street) background: gradient aasmaan, building
///   silhouette, street-light glow, upar uthte particles, neon patti
/// - Button press: scale dabta hai, chhodne par spring se wapas
/// - Screen transition: naya panel fade + halka slide se aata hai
/// - Gun showcase: lobby me ghumti/bob karti neon gun (2D shapes)
/// - HUD hit: hitmarker pulse; Result: confetti celebration
/// Saari decoration raycastTarget=false hai — touch kabhi block nahi hoga.
/// </summary>
public class UiAnimation : MonoBehaviour
{
    private static UiAnimation instance;

    private Transform canvasRoot;
    private readonly List<RectTransform> particles = new List<RectTransform>();
    private readonly List<float> particleSpeed = new List<float>();
    private readonly List<Image> glowLights = new List<Image>();
    private RectTransform gunShowcase;
    private RectTransform hitMarker;
    private bool hitWasActive;
    private float hitPulse;
    private GameObject resultPanel;
    private bool resultWasActive;
    private readonly List<RectTransform> confetti = new List<RectTransform>();
    private readonly List<Vector2> confettiVel = new List<Vector2>();
    private readonly Dictionary<GameObject, bool> panelState = new Dictionary<GameObject, bool>();
    private readonly Dictionary<GameObject, float> panelAnim = new Dictionary<GameObject, float>();
    private float scanTimer;
    private float time;

    private static readonly Color Cyan = new Color(0.13f, 0.83f, 0.93f);
    private static readonly Color Red = new Color(0.92f, 0.16f, 0.20f);
    private static readonly Color Gold = new Color(0.98f, 0.72f, 0.18f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("UiAnimation");
        instance = go.AddComponent<UiAnimation>();
        DontDestroyOnLoad(go);
    }

    private void Start()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        canvasRoot = canvas.transform;
        BuildBackground("MenuPanel");
        BuildBackground("ResultPanel");
        BuildGunShowcase();
        Transform hm = FindDeep(canvasRoot, "HitMarker");
        if (hm != null) hitMarker = (RectTransform)hm;
        Transform rp = canvasRoot.Find("ResultPanel");
        if (rp != null) resultPanel = rp.gameObject;
        HookButtons();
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

    // ---------------- Background ----------------
    private void BuildBackground(string panelName)
    {
        Transform panel = canvasRoot.Find(panelName);
        if (panel == null || panel.Find("AnimatedBg") != null) return;

        var bg = new GameObject("AnimatedBg", typeof(RectTransform));
        bg.transform.SetParent(panel, false);
        bg.transform.SetAsFirstSibling();
        Stretch((RectTransform)bg.transform);

        // Gradient aasmaan: upar gehra navy, neeche halka neela-laal
        for (int i = 0; i < 10; i++)
        {
            float t = i / 9f;
            Color c = Color.Lerp(new Color(0.10f, 0.05f, 0.14f),
                                 new Color(0.02f, 0.03f, 0.09f), t);
            var band = Decor(bg.transform, "Sky" + i, c);
            var rt = (RectTransform)band.transform;
            rt.anchorMin = new Vector2(0f, t * 0.9f);
            rt.anchorMax = new Vector2(1f, t * 0.9f + 0.11f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // Gali ke building silhouette (apna style, koi copy nahi)
        float[] heights = { 0.34f, 0.48f, 0.28f, 0.55f, 0.40f, 0.62f, 0.32f, 0.50f, 0.38f, 0.46f };
        for (int i = 0; i < heights.Length; i++)
        {
            float x0 = i / (float)heights.Length;
            var b = Decor(bg.transform, "Building" + i, new Color(0.04f, 0.05f, 0.10f, 0.95f));
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(x0 + 0.004f, 0f);
            rt.anchorMax = new Vector2(x0 + 1f / heights.Length - 0.004f, heights[i]);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            // Khidkiyaan — kuch jalti hui
            for (int w = 0; w < 6; w++)
            {
                bool lit = (i * 7 + w * 3) % 3 == 0;
                var win = Decor(b.transform, "Win" + w,
                    lit ? new Color(1f, 0.80f, 0.35f, 0.85f)
                        : new Color(0.16f, 0.22f, 0.34f, 0.7f));
                var wrt = (RectTransform)win.transform;
                float wx = 0.15f + (w % 3) * 0.3f;
                float wy = 0.55f + (w / 3) * 0.28f;
                wrt.anchorMin = new Vector2(wx, wy);
                wrt.anchorMax = new Vector2(wx + 0.14f, wy + 0.10f);
                wrt.offsetMin = Vector2.zero;
                wrt.offsetMax = Vector2.zero;
            }
        }

        // Street-light glow (saans leti roshni)
        for (int i = 0; i < 4; i++)
        {
            var glow = Decor(bg.transform, "Glow" + i,
                new Color(1f, 0.62f, 0.20f, 0.13f));
            var rt = (RectTransform)glow.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.14f + i * 0.24f, 0.30f);
            rt.sizeDelta = new Vector2(340f, 340f);
            glowLights.Add(glow.GetComponent<Image>());
            var lamp = Decor(bg.transform, "Lamp" + i,
                new Color(1f, 0.78f, 0.35f, 0.95f));
            var lrt = (RectTransform)lamp.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.14f + i * 0.24f, 0.30f);
            lrt.sizeDelta = new Vector2(16f, 16f);
        }

        // Neeche neon patti
        var strip = Decor(bg.transform, "NeonStrip", Red);
        var srt = (RectTransform)strip.transform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0.012f);
        srt.offsetMin = Vector2.zero;
        srt.offsetMax = Vector2.zero;

        // Upar uthte particles (dhool/chingari)
        if (panelName == "MenuPanel")
        {
            for (int i = 0; i < 36; i++)
            {
                Color c = i % 5 == 0 ? Gold : (i % 3 == 0 ? Red : Cyan);
                c.a = 0.55f;
                var p = Decor(bg.transform, "Particle" + i, c);
                var rt = (RectTransform)p.transform;
                rt.anchorMin = rt.anchorMax =
                    new Vector2(Random.value, Random.value);
                float s = Random.Range(4f, 10f);
                rt.sizeDelta = new Vector2(s, s);
                particles.Add(rt);
                particleSpeed.Add(Random.Range(0.015f, 0.05f));
            }
        }
    }

    private GameObject Decor(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ---------------- Gun showcase ----------------
    private void BuildGunShowcase()
    {
        Transform menu = canvasRoot.Find("MenuPanel");
        if (menu == null) return;
        var root = new GameObject("GunShowcase", typeof(RectTransform));
        root.transform.SetParent(menu, false);
        gunShowcase = (RectTransform)root.transform;
        gunShowcase.anchorMin = gunShowcase.anchorMax = new Vector2(0.5f, 0.155f);
        gunShowcase.sizeDelta = new Vector2(520f, 150f);

        // Neon gun shapes (apni design)
        Part(root.transform, new Vector2(0f, 0f), new Vector2(360f, 62f), new Color(0.10f,0.13f,0.20f)); // gunmetal body
        Part(root.transform, new Vector2(0f, 10f), new Vector2(300f, 16f), Cyan); // energy core
        Part(root.transform, new Vector2(0f, -24f), new Vector2(320f, 12f), Red); // accent
        Part(root.transform, new Vector2(245f, 8f), new Vector2(150f, 26f), Color.white); // barrel
        Part(root.transform, new Vector2(-70f, -62f), new Vector2(46f, 84f), Red);        // grip
        Part(root.transform, new Vector2(30f, 48f), new Vector2(90f, 26f), Gold);         // sight
        Part(root.transform, new Vector2(-205f, 4f), new Vector2(60f, 44f), Red);         // stock
        // Neeche halki parchaai / roshni
        var shadow = Decor(root.transform, "Shadow", new Color(0.13f, 0.83f, 0.93f, 0.18f));
        var srt = (RectTransform)shadow.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(0f, -95f);
        srt.sizeDelta = new Vector2(420f, 26f);
    }

    private void Part(Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = Decor(parent, "GunPart", color);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    // ---------------- Button press animation ----------------
    private void HookButtons()
    {
        if (canvasRoot == null) return;
        foreach (Button b in canvasRoot.GetComponentsInChildren<Button>(true))
        {
            if (b.GetComponent<ButtonPulse>() != null) continue;
            b.gameObject.AddComponent<ButtonPulse>();
        }
    }

    // ---------------- Update ----------------
    private void Update()
    {
        time += Time.unscaledDeltaTime;
        float dt = Time.unscaledDeltaTime;

        for (int i = 0; i < particles.Count; i++)
        {
            if (particles[i] == null) continue;
            Vector2 a = particles[i].anchorMin;
            a.y += particleSpeed[i] * dt;
            a.x += Mathf.Sin(time * 1.4f + i) * 0.0006f;
            if (a.y > 1.02f) { a.y = -0.02f; a.x = Random.value; }
            particles[i].anchorMin = particles[i].anchorMax = a;
        }

        for (int i = 0; i < glowLights.Count; i++)
        {
            if (glowLights[i] == null) continue;
            Color c = glowLights[i].color;
            c.a = 0.10f + 0.05f * (0.5f + 0.5f * Mathf.Sin(time * 2f + i * 1.7f));
            glowLights[i].color = c;
        }

        if (gunShowcase != null && gunShowcase.gameObject.activeInHierarchy)
        {
            float bob = Mathf.Sin(time * 1.8f) * 12f;
            gunShowcase.anchoredPosition = new Vector2(0f, bob);
            gunShowcase.localRotation =
                Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.9f) * 4f);
            float s = 1f + Mathf.Sin(time * 1.8f) * 0.02f;
            gunShowcase.localScale = new Vector3(s, s, 1f);
        }

        // HUD hit pulse
        if (hitMarker != null)
        {
            bool active = hitMarker.gameObject.activeSelf;
            if (active && !hitWasActive) hitPulse = 1f;
            hitWasActive = active;
            if (hitPulse > 0f)
            {
                hitPulse = Mathf.Max(0f, hitPulse - dt * 5f);
                float s = 1f + hitPulse * 0.9f;
                hitMarker.localScale = new Vector3(s, s, 1f);
                hitMarker.localRotation =
                    Quaternion.Euler(0f, 0f, hitPulse * 18f);
            }
        }

        // Result celebration confetti
        if (resultPanel != null)
        {
            bool active = resultPanel.activeSelf;
            if (active && !resultWasActive) SpawnConfetti();
            resultWasActive = active;
        }
        for (int i = confetti.Count - 1; i >= 0; i--)
        {
            if (confetti[i] == null) { confetti.RemoveAt(i); confettiVel.RemoveAt(i); continue; }
            Vector2 v = confettiVel[i];
            v.y -= 0.55f * dt;
            confettiVel[i] = v;
            Vector2 a = confetti[i].anchorMin + v * dt;
            confetti[i].anchorMin = confetti[i].anchorMax = a;
            confetti[i].Rotate(0f, 0f, 240f * dt);
            if (a.y < -0.05f)
            {
                Destroy(confetti[i].gameObject);
                confetti.RemoveAt(i);
                confettiVel.RemoveAt(i);
            }
        }

        // Screen transition + naye buttons hook (har 0.5s scan)
        scanTimer -= dt;
        if (scanTimer <= 0f)
        {
            scanTimer = 0.5f;
            HookButtons();
            if (canvasRoot != null)
            {
                foreach (Transform child in canvasRoot)
                {
                    GameObject go = child.gameObject;
                    bool active = go.activeSelf;
                    bool was;
                    if (panelState.TryGetValue(go, out was) && active && !was)
                        panelAnim[go] = 0f;
                    panelState[go] = active;
                }
            }
        }
        var done = new List<GameObject>();
        // Snapshot: loop ke andar panelAnim badalna InvalidOperation
        // de sakta hai (AI review 29 Dec 2026, P0)
        foreach (KeyValuePair<GameObject, float> kv in
                 new List<KeyValuePair<GameObject, float>>(panelAnim))
        {
            if (kv.Key == null) { done.Add(kv.Key); continue; }
            float t = kv.Value + dt * 3.2f;
            if (t >= 1f) t = 1f;
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            var cg = kv.Key.GetComponent<CanvasGroup>();
            if (cg == null) cg = kv.Key.AddComponent<CanvasGroup>();
            cg.alpha = ease;
            var rt = kv.Key.transform as RectTransform;
            if (rt != null)
                rt.anchoredPosition = new Vector2(0f, (1f - ease) * -36f);
            if (t >= 1f)
            {
                cg.alpha = 1f;
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                done.Add(kv.Key);
            }
            else panelAnim[kv.Key] = t;
        }
        foreach (GameObject go in done) panelAnim.Remove(go);
    }

    private void SpawnConfetti()
    {
        if (resultPanel == null) return;
        Color[] colors = { Cyan, Red, Gold, Color.white };
        for (int i = 0; i < 70; i++)
        {
            var p = Decor(resultPanel.transform, "Confetti", colors[i % colors.Length]);
            var rt = (RectTransform)p.transform;
            rt.anchorMin = rt.anchorMax =
                new Vector2(Random.Range(0.15f, 0.85f), Random.Range(0.85f, 1.05f));
            rt.sizeDelta = new Vector2(Random.Range(10f, 20f), Random.Range(6f, 12f));
            confetti.Add(rt);
            confettiVel.Add(new Vector2(Random.Range(-0.08f, 0.08f),
                                        Random.Range(-0.05f, 0.15f)));
        }
    }
}

/// <summary>Button dabane par scale animation (spring wapas).</summary>
public class ButtonPulse : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private float target = 1f;
    private float current = 1f;

    public void OnPointerDown(PointerEventData e) { target = 0.92f; }
    public void OnPointerUp(PointerEventData e) { target = 1f; }

    private void Update()
    {
        current = Mathf.Lerp(current, target, Time.unscaledDeltaTime * 18f);
        transform.localScale = new Vector3(current, current, 1f);
    }

    private void OnDisable()
    {
        target = 1f;
        current = 1f;
        transform.localScale = Vector3.one;
    }
}
