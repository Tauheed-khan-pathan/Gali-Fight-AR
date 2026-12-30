using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureUi — runtime par UI banane ke chhote helpers (FeatureHub ke liye).
/// SceneBuilder ko chhedne ki jagah feature panels yahin se bante hain,
/// isliye pehle APK ka scene wiring risk nahi badhta. Style SceneBuilder
/// jaisa hi hai: dark panel, neon cyan, fight red, reference 1080x1920
/// (CanvasScaler wahi hai jo SceneBuilder lagata hai).
/// Font: scene ke kisi existing TMP text se copy hota hai (FeatureHub
/// set karta hai), warna TMP default font asset use hoga.
/// </summary>
public static class FeatureUi
{
    public static TMP_FontAsset Font;

    public static readonly Color NeonCyan = new Color(0.13f, 0.83f, 0.93f);
    public static readonly Color FightRed = new Color(0.92f, 0.16f, 0.20f);
    // Poora opaque: halka pardarshi panel menu ke buttons ko peeche se
    // dikhata tha aur tutorial/menu overlap lagta tha (pehle APK screenshot)
    public static readonly Color PanelDark = new Color(0.03f, 0.04f, 0.08f, 1f);
    public static readonly Color ButtonDark = new Color(0.08f, 0.11f, 0.19f, 1f);
    public static readonly Color CardDark = new Color(0.05f, 0.07f, 0.13f, 1f);
    public static readonly Color MutedText = new Color(0.58f, 0.64f, 0.76f);
    public static readonly Color Gold = new Color(0.98f, 0.72f, 0.18f);
    // AAA design tokens (29 Dec 2026): charcoal/gunmetal + red/cyan/gold
    public static readonly Color Charcoal = new Color(0.035f, 0.045f, 0.075f, 1f);
    public static readonly Color Gunmetal = new Color(0.10f, 0.13f, 0.20f, 1f);
    public static readonly Color Surface = new Color(0.065f, 0.085f, 0.14f, 1f);
    public static readonly Color Success = new Color(0.08f, 0.62f, 0.32f, 1f);
    // Tactical reference direction (29 Dec 2026): electric blue + orange
    public static readonly Color ElectricBlue = new Color(0.10f, 0.55f, 1f, 1f);
    public static readonly Color TacticalOrange = new Color(1f, 0.55f, 0.10f, 1f);
    // COMBAT NEON exact tokens (home page jaisi hi quality har page par)
    public static readonly Color NeonRed = new Color(1f, 0.09f, 0.22f, 1f);   // #FF1738
    public static readonly Color NeonCyanExact = new Color(0f, 0.851f, 1f, 1f); // #00D9FF
    public static readonly Color NeonSilver = new Color(0.82f, 0.87f, 0.94f, 1f);
    public static readonly Color NeonAmber = new Color(1f, 0.68f, 0.10f, 1f);
    public static readonly Color CardFill = new Color(0.02f, 0.04f, 0.09f, 0.88f);
    private static Sprite roundedSprite;
    private static Sprite circleSprite;
    public static Sprite RoundedSprite { get { if (roundedSprite == null) roundedSprite = MakeShapeSprite(false); return roundedSprite; } }
    public static Sprite CircleSprite { get { if (circleSprite == null) circleSprite = MakeShapeSprite(true); return circleSprite; } }
    private static Sprite MakeShapeSprite(bool circle)
    {
        const int s=128; var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
        for(int y=0;y<s;y++)for(int x=0;x<s;x++){
            float dx=x-s/2f+0.5f, dy=y-s/2f+0.5f; float a;
            if(circle){ float d=Mathf.Sqrt(dx*dx+dy*dy); a=Mathf.Clamp01(s/2f-d); }
            else { float r=22f; float qx=Mathf.Max(Mathf.Abs(dx)-(s/2f-r),0f), qy=Mathf.Max(Mathf.Abs(dy)-(s/2f-r),0f);
                   a=Mathf.Clamp01(r-Mathf.Sqrt(qx*qx+qy*qy)+0.5f); }
            tex.SetPixel(x,y,new Color(1f,1f,1f,a));
        }
        tex.Apply(); return Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(24,24,24,24));
    }
    public static void StyleImage(Image img,bool circle=false){
        if(img==null)return; img.sprite=circle?CircleSprite:RoundedSprite; img.type=Image.Type.Sliced;
    }

    /// <summary>
    /// 3D cheezon (bot/power-up) ke liye saada rang wala material.
    /// SceneBuilder jaisa hi: URP Lit mile to wo, warna Standard.
    /// Har call naya material banata hai — pool banate waqt hi call karo,
    /// gameplay ke beech nahi.
    /// </summary>
    public static Material WorldMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Standard")
                        ?? Shader.Find("Sprites/Default")
                        ?? Shader.Find("Hidden/InternalErrorShader");
        var material = new Material(shader) { color = color };
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.55f);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.55f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0.65f);
        return material;
    }

    /// <summary>Anchor point par rakho, size fix (SceneBuilder.Place jaisa).</summary>
    public static void Place(GameObject go, Vector2 anchor, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    public static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>Poori screen wala panel (parent ke andar stretch).</summary>
    public static GameObject Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go);
        go.GetComponent<Image>().color = color;
        return go;
    }

    /// <summary>Anchor par fixed-size box (chip / card / bar ke liye).</summary>
    public static Image Box(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go, anchor, size);
        var img = go.GetComponent<Image>();
        img.color = color;
        StyleImage(img);
        img.raycastTarget = false;
        return img;
    }

    /// <summary>
    /// Panel background depth (29 Dec 2026: khaali kaali screen local
    /// lagti thi) — tactical layers: upar accent patti, title ke neeche
    /// hairline, beech me halka surface card, kinaron par glow strips.
    /// Sab decoration hai, raycast band (Box) — touch safe.
    /// </summary>
    public static void PanelDecor(Transform root)
    {
        // Background depth: upar halki neeli roshni, neeche gehra andhera
        // (gradient jaisa asar, bina texture ke)
        Box(root, "PanelGlowTop", new Vector2(0.5f, 0.92f),
            new Vector2(1920f, 260f), new Color(0.10f, 0.30f, 0.55f, 0.20f));
        Box(root, "PanelShadeBottom", new Vector2(0.5f, 0.06f),
            new Vector2(1920f, 220f), new Color(0f, 0f, 0f, 0.35f));
        Box(root, "PanelGlowCentre", new Vector2(0.5f, 0.52f),
            new Vector2(1100f, 620f), new Color(0.10f, 0.55f, 1f, 0.06f));
        // Beech ka surface card — content iske upar baithta hai
        Box(root, "PanelSurface", new Vector2(0.5f, 0.47f),
            new Vector2(1640f, 820f), new Color(0.015f,0.03f,0.07f,0.72f));
        Box(root, "PanelSurfaceEdge", new Vector2(0.5f, 0.852f),
            new Vector2(1640f, 4f), new Color(0f, 0.851f, 1f, 0.55f));
        // Upar tactical accent patti + title hairline
        Box(root, "PanelTopAccent", new Vector2(0.5f, 0.997f),
            new Vector2(1920f, 8f), NeonRed);
        Box(root, "PanelTitleLine", new Vector2(0.5f, 0.878f),
            new Vector2(520f, 3f), new Color(1f, 1f, 1f, 0.18f));
        // Kinare glow strips (depth, bina shor ke)
        Box(root, "PanelGlowLeft", new Vector2(0.012f, 0.5f),
            new Vector2(5f, 900f), new Color(0.13f, 0.83f, 0.93f, 0.35f));
        Box(root, "PanelGlowRight", new Vector2(0.988f, 0.5f),
            new Vector2(5f, 900f), new Color(0.92f, 0.16f, 0.20f, 0.35f));
        // Neeche ki patti
        Box(root, "PanelBottomBar", new Vector2(0.5f, 0.012f),
            new Vector2(1920f, 5f), new Color(1f, 1f, 1f, 0.10f));
    }

    public static TMP_Text Text(Transform parent, string name, string text,
        float fontSize, Vector2 anchor, Vector2 size,
        FontStyles style = FontStyles.Normal, Color? color = null,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        Place(go, anchor, size);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (Font != null) tmp.font = Font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = alignment;
        tmp.color = color ?? Color.white;
        // Typography system: bold heading/label me halki letter-spacing
        // (bade games jaisa), body text normal — padhna aasan rahe.
        tmp.characterSpacing = style == FontStyles.Bold ? 2f : 0f;
        tmp.lineSpacing = 8f;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button Button(Transform parent, string name, string label,
        Vector2 anchor, Color color, Vector2? size = null, float fontSize = 44f)
    {
        Vector2 btnSize = size ?? new Vector2(560f, 120f);
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go, anchor, btnSize);
        go.GetComponent<Image>().color = color;
        StyleImage(go.GetComponent<Image>());
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f,0f,0f,0.45f);
        shadow.effectDistance = new Vector2(0f,-6f);
        var shine = new GameObject("Shine", typeof(RectTransform), typeof(Image));
        shine.transform.SetParent(go.transform,false);
        var srt=(RectTransform)shine.transform;
        srt.anchorMin=new Vector2(0.04f,0.86f); srt.anchorMax=new Vector2(0.96f,0.97f);
        srt.offsetMin=Vector2.zero; srt.offsetMax=Vector2.zero;
        var simg=shine.GetComponent<Image>(); simg.color=new Color(1f,1f,1f,0.14f);
        simg.raycastTarget=false; StyleImage(simg);
        var labelText = Text(go.transform, "Label", label, fontSize,
            new Vector2(0.5f, 0.5f), new Vector2(btnSize.x - 20f, btnSize.y - 10f),
            FontStyles.Bold);
        // Button label kabhi do line me na toote (WEAPONS/PRACTICE kat
        // rahe the) — ek line, zyada lamba ho to ellipsis
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        labelText.overflowMode = TextOverflowModes.Ellipsis;
        var button = go.GetComponent<Button>();
        // Dabane par saaf feedback: rang halka + kinara chamke.
        // Bina feedback ke player ko lagta hai touch kaam nahi kar raha.
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        colors.pressedColor = new Color(0.65f, 0.65f, 0.7f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.8f);
        colors.fadeDuration = 0.06f;
        button.colors = colors;
        button.targetGraphic = go.GetComponent<Image>();
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.22f);
        outline.effectDistance = new Vector2(2f, -2f);
        button.onClick.AddListener(GameSounds.PlayUi); // har button ki click awaaz
        return button;
    }

    /// <summary>
    /// Resources me rakhi base64 JPEG background image ko sprite banao
    /// (binary push nahi ho sakta, isliye image .txt me hai).
    /// Startup aur homepage dono yahi tareeka use karte hain.
    /// </summary>
    private static readonly Dictionary<string, Sprite> bgCache =
        new Dictionary<string, Sprite>();

    private static TMP_FontAsset gamingFont;
    private static bool gamingFontTried;

    /// <summary>
    /// Gaming font (Audiowide) — title/logo ke liye.
    /// 30 Dec 2026 home bigaad ki wajah: cloud build me bana TMP font
    /// asset adhoora tha (atlas/material sub-asset save nahi hue), use
    /// text par lagate hi exception aaya aur poora homepage layout
    /// beech me ruk gaya — purana layout reh gaya. Isliye: asset
    /// adhoora ho to use bilkul mat lagao; pehle Resources wali asal
    /// .ttf se runtime par dynamic font asset banao, wo bhi na bane
    /// to purana font hi chalega. Font kabhi layout nahi rokega.
    /// </summary>
    public static TMP_FontAsset GamingFont
    {
        get
        {
            if (!gamingFontTried)
            {
                gamingFontTried = true;
                try
                {
                    var ttf = Resources.Load<Font>("GamingFont");
                    if (ttf != null)
                    {
                        gamingFont = TMP_FontAsset.CreateFontAsset(ttf);
                        if (gamingFont != null)
                            gamingFont.atlasPopulationMode =
                                AtlasPopulationMode.Dynamic;
                    }
                    if (!IsFontUsable(gamingFont))
                    {
                        var asset = Resources.Load<TMP_FontAsset>("GamingFont");
                        gamingFont = IsFontUsable(asset) ? asset : null;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[FeatureUi] Gaming font load fail: " +
                                     e.Message);
                    gamingFont = null;
                }
            }
            return gamingFont;
        }
    }

    private static bool IsFontUsable(TMP_FontAsset font)
    {
        return font != null && font.material != null &&
               font.atlasTextures != null && font.atlasTextures.Length > 0 &&
               font.atlasTextures[0] != null;
    }

    /// <summary>Text par gaming font + metallic italic style lagao.
    /// Kabhi exception nahi phenkega — style fail ho to text jaisa
    /// hai waisa rahega, layout aage badhega.</summary>
    public static void ApplyGamingStyle(TMP_Text text)
    {
        if (text == null) return;
        try
        {
            if (GamingFont != null) text.font = GamingFont;
            text.fontStyle = FontStyles.Bold | FontStyles.Italic;
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(
                Color.white, Color.white,
                new Color(0.55f, 0.65f, 0.80f), new Color(0.55f, 0.65f, 0.80f));
            if (text.fontMaterial != null)
            {
                text.outlineWidth = 0.18f;
                text.outlineColor = new Color32(4, 10, 24, 255);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[FeatureUi] Gaming style fail: " + e.Message);
        }
    }

    public static Sprite LoadBackgroundSprite(string resourceName)
    {
        Sprite cached;
        if (bgCache.TryGetValue(resourceName, out cached)) return cached;
        try
        {
            var asset = Resources.Load<TextAsset>(resourceName);
            if (asset == null) return null;
            byte[] bytes = System.Convert.FromBase64String(asset.text);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes)) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f);
            bgCache[resourceName] = sprite;
            return sprite;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[FeatureUi] Background load fail (" +
                resourceName + "): " + e.Message);
            return null;
        }
    }

    // ------------------------------------------------------------------
    // Real professional icons (Tauheed 29 Dec 2026: code se bane icon
    // nahi, actual icon image har jagah). Ek hi consistent style ke 32
    // white icon PNG base64 text me Resources/icons.txt me hain
    // (binary push nahi ho sakta); runtime par sprite bante hain aur
    // Image.color se rang badalta hai — safed icon, alpha shape hai.
    // ------------------------------------------------------------------
    private static Dictionary<string, Sprite> iconCache;

    public static Sprite LoadIcon(string name)
    {
        if (iconCache == null)
        {
            iconCache = new Dictionary<string, Sprite>();
            try
            {
                var asset = Resources.Load<TextAsset>("icons");
                if (asset != null)
                {
                    foreach (string line in asset.text.Split('\n'))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        byte[] bytes = System.Convert.FromBase64String(
                            line.Substring(eq + 1).Trim());
                        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (!tex.LoadImage(bytes)) continue;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        tex.filterMode = FilterMode.Bilinear;
                        iconCache[line.Substring(0, eq).Trim()] = Sprite.Create(
                            tex, new Rect(0f, 0f, tex.width, tex.height),
                            new Vector2(0.5f, 0.5f), 100f);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FeatureUi] Icons load fail: " + e.Message);
            }
        }
        Sprite sprite;
        return iconCache.TryGetValue(name, out sprite) ? sprite : null;
    }

    /// <summary>Anchor par real icon image (raycast band — touch safe).</summary>
    public static Image Icon(Transform parent, string iconName, Vector2 anchor,
        float size, Color color)
    {
        var go = new GameObject("Icon_" + iconName,
            typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go, anchor, new Vector2(size, size));
        var img = go.GetComponent<Image>();
        img.sprite = LoadIcon(iconName);
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        var tmp = button.GetComponentInChildren<TMP_Text>();
        if (tmp != null) tmp.text = label;
    }


    /// <summary>Home page jaisa glass card: dark fill, neon kinara, upar accent line.</summary>
    public static Image Card(Transform parent, string name, Vector2 anchor,
        Vector2 size, Color accent)
    {
        var card = Box(parent, name, anchor, size, CardFill);
        var outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.75f);
        outline.effectDistance = new Vector2(2f, -2f);
        Box(card.transform, name + "TopLine", new Vector2(0.5f, 0.985f),
            new Vector2(size.x - 60f, 4f), accent);
        return card;
    }

    /// <summary>Button par real icon baayein + label daayein shift (overlap nahi).</summary>
    public static void ButtonIcon(Button button, string iconName, Color color,
        float iconSize = 48f)
    {
        if (button == null) return;
        Icon(button.transform, iconName, new Vector2(0.14f, 0.5f), iconSize, color);
        var label = button.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            var rt = (RectTransform)button.transform;
            float w = rt.sizeDelta.x;
            Place(label.gameObject, new Vector2(0.60f, 0.5f),
                new Vector2(Mathf.Max(80f, w * 0.76f), rt.sizeDelta.y - 16f));
        }
    }

    /// <summary>Section header: real icon + bold label, left aligned.</summary>
    public static void SectionHeader(Transform parent, string text, string iconName,
        Vector2 anchor, Color accent, float width = 640f)
    {
        Icon(parent, iconName, new Vector2(anchor.x - (width / 2f - 28f) / 1920f, anchor.y),
            44f, accent);
        Text(parent, "Section_" + text, text, 34f,
            new Vector2(anchor.x + 36f / 1920f, anchor.y),
            new Vector2(width - 80f, 54f), FontStyles.Bold, accent,
            TextAlignmentOptions.Left);
    }

    /// <summary>Panel ke peeche home wali photo + gehra overlay (ek hi theme).</summary>
    public static void PanelPhotoBackground(Transform root)
    {
        Sprite sprite = LoadBackgroundSprite("home-bg");
        if (sprite == null) return;
        var go = new GameObject("PanelPhotoBg", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root, false);
        go.transform.SetAsFirstSibling();
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        float aspect = sprite.rect.width / sprite.rect.height;
        float w = 1920f, h = w / aspect;
        if (h < 1080f) { h = 1080f; w = h * aspect; }
        rt.sizeDelta = new Vector2(w, h);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = false;
        img.raycastTarget = false;
        var overlay = Box(root, "PanelPhotoOverlay", new Vector2(0.5f, 0.5f),
            new Vector2(1920f, 1080f), new Color(0.005f, 0.015f, 0.04f, 0.78f));
        overlay.sprite = null;
        overlay.transform.SetSiblingIndex(1);
    }

    /// <summary>Horizontal slider (volume / sensitivity ke liye).</summary>
    public static Slider Slider(Transform parent, string name,
        Vector2 anchor, Vector2 size, float min, float max, float value)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        Place(go, anchor, size);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        Stretch(bg);
        bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        StyleImage(bg.GetComponent<Image>());

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        Stretch(fillArea);
        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        Stretch(fill);
        fill.GetComponent<Image>().color = NeonCyanExact;
        StyleImage(fill.GetComponent<Image>());

        // Handle: bina gole ke slider adhoora lagta tha aur ungli ko
        // pakadne ki jagah nahi milti thi
        var handleArea = new GameObject("Handle Slide Area",
            typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        Stretch(handleArea);
        var handle = new GameObject("Handle", typeof(RectTransform),
            typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        var hrt = (RectTransform)handle.transform;
        hrt.sizeDelta = new Vector2(54f, 54f);
        var himg = handle.GetComponent<Image>();
        himg.color = Color.white;
        StyleImage(himg, true);
        var hout = handle.AddComponent<Outline>();
        hout.effectColor = NeonCyanExact;
        hout.effectDistance = new Vector2(3f, -3f);

        var slider = go.GetComponent<Slider>();
        slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = hrt;
        slider.targetGraphic = himg;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        return slider;
    }

    /// <summary>Naam likhne ka input box (SceneBuilder.CreateInput jaisa).</summary>
    public static TMP_InputField Input(Transform parent, string name, string placeholder,
        Vector2 anchor, int characterLimit, float width = 640f)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image),
            typeof(TMP_InputField));
        go.transform.SetParent(parent, false);
        Place(go, anchor, new Vector2(width, 100f));
        var inputImg = go.GetComponent<Image>();
        inputImg.color = new Color(0.02f, 0.04f, 0.09f, 0.95f);
        StyleImage(inputImg);
        var inputOutline = go.AddComponent<Outline>();
        inputOutline.effectColor = NeonCyanExact;
        inputOutline.effectDistance = new Vector2(2f, -2f);

        var textArea = new GameObject("Text Area", typeof(RectTransform),
            typeof(RectMask2D));
        textArea.transform.SetParent(go.transform, false);
        var areaRt = (RectTransform)textArea.transform;
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = new Vector2(24f, 8f);
        areaRt.offsetMax = new Vector2(-24f, -8f);

        var placeholderText = Text(textArea.transform, "Placeholder", placeholder,
            40f, new Vector2(0.5f, 0.5f), new Vector2(width - 56f, 80f),
            FontStyles.Normal, new Color(0.45f, 0.50f, 0.62f),
            TextAlignmentOptions.Left);
        var inputText = Text(textArea.transform, "Text", "",
            42f, new Vector2(0.5f, 0.5f), new Vector2(width - 56f, 80f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);

        var input = go.GetComponent<TMP_InputField>();
        input.textViewport = areaRt;
        input.textComponent = inputText;
        input.placeholder = placeholderText;
        input.characterLimit = characterLimit;
        return input;
    }
}
