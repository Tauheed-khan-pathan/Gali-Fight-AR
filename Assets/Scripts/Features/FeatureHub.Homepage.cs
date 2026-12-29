using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureHub.Homepage — Design 04 "COMBAT NEON" homepage (Tauheed,
/// 29 Dec 2026 final order). Deep black/midnight navy, electric cyan
/// primary, combat red secondary, amber ranks/rewards, silver.
///
/// Sab kuch runtime par existing MenuPanel/menuRoot ke andar banta hai:
/// arena background + armored laser-tag character original code shapes
/// se (reference screenshot copy nahi), header nav, metallic logo,
/// right side CREATE (cyan) / JOIN (red) panels — ye wahi existing
/// buttons/inputs hain, sirf jagah aur style badli hai, isliye asal
/// create/join logic, validation aur error bilkul waisi hi chalti hai.
/// Bottom cards MODES/RANKS (MatchDirector ke asal buttons, restyle) +
/// STORE/SETTINGS (existing panels). Footer asal Photon connection
/// state dikhata hai — ONLINE hardcode nahi hai.
/// </summary>
public partial class FeatureHub
{
    private static readonly Color NeonBg = new Color(0.012f, 0.02f, 0.045f, 1f);
    private static readonly Color NeonCyanGlow = new Color(0f, 0.851f, 1f, 1f); // #00D9FF
    private static readonly Color NeonRedGlow = new Color(1f, 0.09f, 0.22f, 1f); // #FF1738
    private static readonly Color NeonSilver = new Color(0.82f, 0.87f, 0.94f, 1f);
    private static readonly Color NeonAmber = new Color(1f, 0.68f, 0.10f, 1f);

    private RectTransform neonCharacter;
    private RectTransform neonPhotoBg;
    private RectTransform neonCreatePanel;
    private RectTransform neonJoinPanel;
    private Image neonStatusDot;
    private float neonAnimT;
    private float neonPollTimer;
    private bool neonDirectorStyled;
    private string neonLastStatus = "";

    private void BuildCombatNeonHomepage()
    {
        if (menuPanelGo == null || menuRoot == null) return;
        Transform menu = menuPanelGo.transform;
        menuPanelGo.GetComponent<Image>().color = NeonBg;

        // Tauheed ki select ki hui photo (armored player, laal visor)
        // homepage background hai; photo na mile to purana code-art
        // arena fallback hai taaki screen khaali na dikhe
        if (!BuildPhotoBackground(menu))
        {
            BuildNeonArena(menu);
            BuildNeonCharacter(menu);
        }
        RestyleNeonMenuControls(menu);
        BuildNeonHeaderDecor();
        BuildNeonBottomCards();
        BuildNeonFooter();
        neonAnimT = 0f;
    }

    // ------------------------------------------------------------------
    // Photo background — Tauheed select Photo 2 (29 Dec 2026):
    // armored player laal visor. 1280x720 JPEG base64 text
    // Resources/home-bg.txt me hai (binary push nahi ho sakta).
    // Cover positioning, stretch nahi; halka dark overlay taaki
    // logo/buttons saaf padhen, character beech me dikhta rahe.
    // ------------------------------------------------------------------
    private bool BuildPhotoBackground(Transform menu)
    {
        Sprite sprite = FeatureUi.LoadBackgroundSprite("home-bg");
        if (sprite == null) return false;

        var bg = new GameObject("HomePhotoBg", typeof(RectTransform));
        bg.transform.SetParent(menu, false);
        FeatureUi.Stretch(bg);
        bg.transform.SetAsFirstSibling();
        Transform b = bg.transform;

        var imgGo = new GameObject("HomePhoto", typeof(RectTransform),
            typeof(Image));
        imgGo.transform.SetParent(b, false);
        neonPhotoBg = (RectTransform)imgGo.transform;
        neonPhotoBg.anchorMin = neonPhotoBg.anchorMax = new Vector2(0.5f, 0.5f);
        neonPhotoBg.pivot = new Vector2(0.5f, 0.5f);
        // Cover: 1920x1080 bhare, aspect na bigde (halka crop chalega)
        float imgAspect = sprite.rect.width / sprite.rect.height;
        float w = 1920f;
        float h = w / imgAspect;
        if (h < 1080f) { h = 1080f; w = h * imgAspect; }
        neonPhotoBg.sizeDelta = new Vector2(w, h);
        var img = imgGo.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = false; // size hi cover hisaab se hai
        img.raycastTarget = false;

        // Halka dark overlay poori screen par
        var overlay = Decor(b, "HomePhotoOverlay", new Vector2(0.5f, 0.5f),
            new Vector2(1920f, 1080f), new Color(0.01f, 0.02f, 0.05f, 0.18f));
        overlay.sprite = null;
        // Baayein zyada andhera — logo/naam wahan padhna aasan ho
        for (int i = 0; i < 4; i++)
        {
            var shade = Decor(b, "HomeShadeL" + i,
                new Vector2(0.10f + i * 0.09f, 0.5f), new Vector2(200f, 1080f),
                new Color(0f, 0f, 0.02f, 0.42f - i * 0.10f));
            shade.sprite = null;
        }
        // Neeche gradient — bottom cards/footer saaf dikhen
        for (int i = 0; i < 3; i++)
        {
            var shade = Decor(b, "HomeShadeB" + i,
                new Vector2(0.5f, 0.05f + i * 0.07f), new Vector2(1920f, 90f),
                new Color(0f, 0f, 0.02f, 0.40f - i * 0.12f));
            shade.sprite = null;
        }
        // Daayein halka shade — CREATE/JOIN panels ke peeche
        var shadeR = Decor(b, "HomeShadeR", new Vector2(0.85f, 0.55f),
            new Vector2(700f, 760f), new Color(0f, 0f, 0.02f, 0.22f));
        shadeR.sprite = null;
        return true;
    }

    // ------------------------------------------------------------------
    // Arena background — futuristic indoor laser-tag arena, code shapes
    // ------------------------------------------------------------------
    private void BuildNeonArena(Transform menu)
    {
        var bg = new GameObject("CombatNeonBg", typeof(RectTransform));
        bg.transform.SetParent(menu, false);
        FeatureUi.Stretch(bg);
        bg.transform.SetAsFirstSibling();
        Transform b = bg.transform;

        // Gradient: upar midnight navy, neeche gehra kaala
        for (int i = 0; i < 8; i++)
        {
            float t = i / 7f;
            Color c = Color.Lerp(new Color(0.01f, 0.012f, 0.03f),
                                 new Color(0.03f, 0.06f, 0.13f), t);
            var band = FeatureUi.Box(b, "NeonSky" + i,
                new Vector2(0.5f, t * 0.875f + 0.0625f),
                new Vector2(1920f, 150f), c);
            band.sprite = null; // seedha band, gol kinare nahi
        }

        // Beech peeche central tower silhouette + laal nishan
        Decor(b, "Tower", new Vector2(0.50f, 0.72f), new Vector2(300f, 460f),
            new Color(0.03f, 0.05f, 0.10f, 1f));
        Decor(b, "TowerTop", new Vector2(0.50f, 0.925f), new Vector2(340f, 40f),
            new Color(0.05f, 0.07f, 0.13f, 1f));
        Decor(b, "TowerLight", new Vector2(0.50f, 0.905f), new Vector2(300f, 10f),
            NeonRedGlow);
        var emblem = Decor(b, "TowerEmblem", new Vector2(0.50f, 0.76f),
            new Vector2(64f, 64f), new Color(0.85f, 0.08f, 0.14f, 0.9f));
        emblem.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // Side pillars / industrial structures
        float[] pillarX = { 0.06f, 0.30f, 0.70f, 0.94f };
        for (int i = 0; i < pillarX.Length; i++)
        {
            Decor(b, "Pillar" + i, new Vector2(pillarX[i], 0.62f),
                new Vector2(90f, 640f), new Color(0.025f, 0.04f, 0.085f, 1f));
            Decor(b, "PillarEdge" + i, new Vector2(pillarX[i] + 0.026f, 0.62f),
                new Vector2(5f, 640f),
                i % 2 == 0 ? new Color(1f, 0.1f, 0.16f, 0.55f)
                           : new Color(0.1f, 0.85f, 1f, 0.55f));
        }
        // Upar walkway railings
        Decor(b, "WalkwayL", new Vector2(0.18f, 0.845f), new Vector2(620f, 14f),
            new Color(0.06f, 0.09f, 0.16f, 1f));
        Decor(b, "WalkwayR", new Vector2(0.82f, 0.845f), new Vector2(620f, 14f),
            new Color(0.06f, 0.09f, 0.16f, 1f));

        // Diagonal neon light strips (cyan / red)
        NeonStrip(b, new Vector2(0.10f, 0.86f), 420f, -24f, NeonRedGlow);
        NeonStrip(b, new Vector2(0.34f, 0.88f), 300f, -24f, NeonCyanGlow);
        NeonStrip(b, new Vector2(0.68f, 0.88f), 320f, -24f, NeonCyanGlow);
        NeonStrip(b, new Vector2(0.92f, 0.86f), 420f, -24f, NeonRedGlow);
        NeonStrip(b, new Vector2(0.50f, 0.60f), 180f, 90f, NeonRedGlow);

        // Reflective floor + perspective lakeerein
        Decor(b, "Floor", new Vector2(0.5f, 0.14f), new Vector2(1920f, 300f),
            new Color(0.015f, 0.03f, 0.07f, 1f));
        for (int i = 0; i < 7; i++)
        {
            float x = 0.08f + i * 0.14f;
            var line = Decor(b, "FloorLine" + i, new Vector2(x, 0.14f),
                new Vector2(4f, 300f),
                i % 2 == 0 ? new Color(1f, 0.1f, 0.16f, 0.30f)
                           : new Color(0.1f, 0.85f, 1f, 0.30f));
            line.transform.localRotation =
                Quaternion.Euler(0f, 0f, (x - 0.5f) * 55f);
        }
        Decor(b, "FloorGlowRed", new Vector2(0.22f, 0.16f),
            new Vector2(560f, 90f), new Color(1f, 0.08f, 0.14f, 0.16f), true);
        Decor(b, "FloorGlowCyan", new Vector2(0.80f, 0.16f),
            new Vector2(560f, 90f), new Color(0.1f, 0.85f, 1f, 0.14f), true);

        // Arena crates (cover blocks)
        float[] crateX = { 0.36f, 0.55f, 0.66f };
        for (int i = 0; i < crateX.Length; i++)
        {
            Decor(b, "Crate" + i, new Vector2(crateX[i], 0.255f),
                new Vector2(130f, 95f), new Color(0.04f, 0.06f, 0.11f, 1f));
            Decor(b, "CrateEdge" + i, new Vector2(crateX[i], 0.302f),
                new Vector2(130f, 5f),
                i % 2 == 0 ? NeonRedGlow : NeonCyanGlow);
        }

        // Halke particles
        for (int i = 0; i < 26; i++)
        {
            float x = (i * 0.173f) % 1f;
            float y = 0.25f + (i * 0.211f) % 0.65f;
            Color c = i % 3 == 0 ? NeonRedGlow : NeonCyanGlow;
            c.a = 0.35f;
            Decor(b, "NeonParticle" + i, new Vector2(x, y),
                new Vector2(5f, 5f), c, true);
        }
    }

    private void NeonStrip(Transform parent, Vector2 anchor, float length,
        float angle, Color color)
    {
        var glow = Decor(parent, "NeonStripGlow", anchor,
            new Vector2(length, 26f), new Color(color.r, color.g, color.b, 0.18f));
        glow.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        var core = Decor(parent, "NeonStrip", anchor,
            new Vector2(length, 7f), color);
        core.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ------------------------------------------------------------------
    // Armored laser-tag character (baayein) — original code shapes
    // ------------------------------------------------------------------
    private void BuildNeonCharacter(Transform menu)
    {
        var root = new GameObject("CombatNeonCharacter", typeof(RectTransform));
        root.transform.SetParent(menu, false);
        FeatureUi.Stretch(root);
        neonCharacter = (RectTransform)root.transform;
        Transform c = root.transform;

        Color armor = new Color(0.05f, 0.06f, 0.10f, 1f);
        Color armorLight = new Color(0.11f, 0.13f, 0.20f, 1f);
        Color armorEdge = new Color(0.35f, 0.42f, 0.55f, 1f);

        // Peeche laal glow
        Decor(c, "CharGlow", new Vector2(0.145f, 0.52f), new Vector2(560f, 760f),
            new Color(1f, 0.06f, 0.12f, 0.20f), true);
        Decor(c, "CharShadow", new Vector2(0.145f, 0.155f), new Vector2(420f, 60f),
            new Color(0f, 0f, 0f, 0.55f), true);

        // Pair / kamar
        var legL = Decor(c, "LegL", new Vector2(0.105f, 0.27f),
            new Vector2(95f, 300f), armor);
        legL.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
        var legR = Decor(c, "LegR", new Vector2(0.195f, 0.27f),
            new Vector2(95f, 300f), armorLight);
        legR.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
        Decor(c, "LegLight", new Vector2(0.085f, 0.24f), new Vector2(10f, 110f),
            NeonRedGlow);
        Decor(c, "Belt", new Vector2(0.15f, 0.415f), new Vector2(250f, 46f),
            armorLight);
        Decor(c, "BeltLight", new Vector2(0.15f, 0.415f), new Vector2(60f, 12f),
            NeonCyanGlow);

        // Torso armor (chaudi chhaati)
        var torso = Decor(c, "Torso", new Vector2(0.15f, 0.565f),
            new Vector2(300f, 300f), armor);
        torso.transform.localRotation = Quaternion.Euler(0f, 0f, -3f);
        Decor(c, "ChestPlate", new Vector2(0.5f, 0.70f), new Vector2(240f, 150f),
            armorLight);
        Decor(c, "ChestCore", new Vector2(0.15f, 0.60f), new Vector2(46f, 46f),
            NeonCyanGlow, true);
        var chestStripe = Decor(c, "ChestStripe", new Vector2(0.115f, 0.545f),
            new Vector2(12f, 120f), NeonRedGlow);
        chestStripe.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
        Decor(c, "AbsPlate", new Vector2(0.15f, 0.475f), new Vector2(200f, 60f),
            armorLight);

        // Kandhe (shoulder pads) + baahen
        Decor(c, "ShoulderL", new Vector2(0.062f, 0.665f), new Vector2(150f, 130f),
            armorLight, true);
        Decor(c, "ShoulderR", new Vector2(0.238f, 0.655f), new Vector2(140f, 120f),
            armor, true);
        Decor(c, "ShoulderMark", new Vector2(0.062f, 0.675f),
            new Vector2(34f, 34f), NeonRedGlow);
        var armL = Decor(c, "ArmL", new Vector2(0.055f, 0.50f),
            new Vector2(85f, 270f), armor);
        armL.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
        var armR = Decor(c, "ArmR", new Vector2(0.25f, 0.50f),
            new Vector2(85f, 260f), armorLight);
        armR.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        Decor(c, "ArmLight", new Vector2(0.042f, 0.47f), new Vector2(10f, 100f),
            NeonRedGlow);

        // Laser-tag gun (daayein haath ki taraf, diagonal)
        var gun = Decor(c, "CharGun", new Vector2(0.265f, 0.46f),
            new Vector2(230f, 52f), new Color(0.07f, 0.09f, 0.14f, 1f));
        gun.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        var gunCore = Decor(c, "CharGunCore", new Vector2(0.265f, 0.475f),
            new Vector2(190f, 12f), NeonCyanGlow);
        gunCore.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

        // Helmet + laal visor
        Decor(c, "Helmet", new Vector2(0.16f, 0.785f), new Vector2(185f, 200f),
            armorLight, true);
        Decor(c, "HelmetTop", new Vector2(0.16f, 0.855f), new Vector2(150f, 70f),
            armor, true);
        var visor = Decor(c, "Visor", new Vector2(0.175f, 0.80f),
            new Vector2(140f, 34f), NeonRedGlow);
        visor.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
        Decor(c, "VisorGlow", new Vector2(0.175f, 0.80f), new Vector2(190f, 70f),
            new Color(1f, 0.08f, 0.14f, 0.25f), true);
        Decor(c, "JawGuard", new Vector2(0.165f, 0.725f), new Vector2(130f, 60f),
            armor);
        Decor(c, "EarCup", new Vector2(0.105f, 0.785f), new Vector2(52f, 72f),
            armor, true);
        Decor(c, "EarLight", new Vector2(0.105f, 0.785f), new Vector2(20f, 20f),
            NeonRedGlow, true);
        Decor(c, "NeckGuard", new Vector2(0.155f, 0.695f), new Vector2(120f, 36f),
            armorEdge);
    }

    // ------------------------------------------------------------------
    // Existing menu controls — nayi jagah + Combat Neon style
    // ------------------------------------------------------------------
    private void RestyleNeonMenuControls(Transform menu)
    {
        // Logo beech me, metallic safed + laal AR
        Transform titleT = menu.Find("Title");
        if (titleT != null)
        {
            var title = titleT.GetComponent<TMP_Text>();
            title.text = "GALI\nFIGHT <color=#FF1A26>AR</color>";
            FeatureUi.ApplyGamingStyle(title);
            title.fontSize = 118f;
            title.color = NeonSilver;
            title.alignment = TextAlignmentOptions.Center;
            title.lineSpacing = -12f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            // Baayein dark hisse me logo, character beech me saaf dikhe
            FeatureUi.Place(titleT.gameObject, new Vector2(0.205f, 0.685f),
                new Vector2(700f, 260f));
            var shadow = titleT.gameObject.GetComponent<Shadow>();
            if (shadow == null) shadow = titleT.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0.6f, 0.9f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -5f);
        }
        Transform tagT = menu.Find("Tagline");
        if (tagT != null)
        {
            var tag = tagT.GetComponent<TMP_Text>();
            tag.text = "REAL ROOM. REAL FRIENDS.";
            tag.fontSize = 27f;
            tag.color = Color.white;
            tag.textWrappingMode = TextWrappingModes.NoWrap;
            FeatureUi.Place(tagT.gameObject, new Vector2(0.205f, 0.535f),
                new Vector2(640f, 48f));
        }
        // Logo ke upar/neeche neon lakeerein
        Decor(menu, "LogoLineTop", new Vector2(0.205f, 0.825f),
            new Vector2(520f, 5f), NeonRedGlow);
        Decor(menu, "LogoLineBottom", new Vector2(0.205f, 0.50f),
            new Vector2(480f, 4f), NeonRedGlow);

        // Naam input logo ke neeche beech me
        Transform nameT = menu.Find("NameInput");
        if (nameT != null)
        {
            FeatureUi.Place(nameT.gameObject, new Vector2(0.205f, 0.44f),
                new Vector2(520f, 80f));
            StyleInput(nameT, NeonCyanGlow, 520f);
        }

        // CREATE ROOM — cyan panel JOIN ke neeche (reference)
        Transform createT = menu.Find("CreateRoomButton");
        if (createT != null)
        {
            FeatureUi.Place(createT.gameObject, new Vector2(0.815f, 0.455f),
                new Vector2(620f, 140f));
            StyleNeonPanel(createT, new Color(0.01f, 0.08f, 0.14f, 0.84f),
                NeonCyanGlow, "CREATE ROOM", "Start a new room");
            neonCreatePanel = (RectTransform)createT;
        }

        // JOIN ROOM — laal panel uske neeche; code input panel ke andar
        // upar ki taraf chhota box (asal input wahi hai)
        Transform joinT = menu.Find("JoinRoomButton");
        if (joinT != null)
        {
            FeatureUi.Place(joinT.gameObject, new Vector2(0.815f, 0.685f),
                new Vector2(620f, 140f));
            StyleNeonPanel(joinT, new Color(0.16f, 0.01f, 0.03f, 0.84f),
                NeonRedGlow, "JOIN ROOM", "Enter room code");
            neonJoinPanel = (RectTransform)joinT;
        }
        Transform codeT = menu.Find("CodeInput");
        if (codeT != null)
        {
            FeatureUi.Place(codeT.gameObject, new Vector2(0.815f, 0.572f),
                new Vector2(520f, 76f));
            StyleInput(codeT, NeonRedGlow, 520f);
            var codeInput = codeT.GetComponent<TMP_InputField>();
            if (codeInput != null)
            {
                // Code hamesha bade aksharon me (paste bhi)
                codeInput.onValueChanged.AddListener(v =>
                {
                    string upper = v.ToUpperInvariant();
                    if (upper != v) codeInput.text = upper;
                });
            }
        }
        Transform orT = menu.Find("OrText");
        if (orT != null) orT.gameObject.SetActive(false);

        // START MATCH (host) — join ke neeche cyan
        Transform startT = menu.Find("StartMatchButton");
        if (startT != null)
        {
            FeatureUi.Place(startT.gameObject, new Vector2(0.815f, 0.33f),
                new Vector2(620f, 92f));
            var img = startT.GetComponent<Image>();
            if (img != null) img.color = new Color(0.02f, 0.35f, 0.28f, 1f);
            AddOutline(startT.gameObject, NeonCyanGlow);
        }

        // Room code + player count beech me naam ke neeche
        Transform roomCodeT = menu.Find("RoomCodeText");
        if (roomCodeT != null)
            FeatureUi.Place(roomCodeT.gameObject, new Vector2(0.205f, 0.27f),
                new Vector2(620f, 60f));
        Transform countT = menu.Find("PlayerCountText");
        if (countT != null)
            FeatureUi.Place(countT.gameObject, new Vector2(0.205f, 0.222f),
                new Vector2(620f, 48f));

        // Status footer me chala gaya (BuildNeonFooter use uthata hai)
        Transform statusT = menu.Find("MenuStatusText");
        if (statusT != null)
        {
            var status = statusT.GetComponent<TMP_Text>();
            status.fontSize = 30f;
            status.alignment = TextAlignmentOptions.Center;
            status.color = NeonSilver;
            status.textWrappingMode = TextWrappingModes.NoWrap;
            // Footer line hati — status/error cards ke upar beech me
            FeatureUi.Place(statusT.gameObject, new Vector2(0.5f, 0.205f),
                new Vector2(1100f, 48f));
        }
    }

    private void StyleInput(Transform inputT, Color accent, float width)
    {
        var img = inputT.GetComponent<Image>();
        if (img != null)
        {
            img.color = new Color(0.02f, 0.04f, 0.09f, 0.95f);
            FeatureUi.StyleImage(img);
        }
        AddOutline(inputT.gameObject, accent);
        // Andar ka text purani 760 chaudi size par atka tha, isliye
        // "Your name" ka "ame" aur "Room code" ka aadha hissa kat
        // raha tha — input ki asal chaudai ke hisaab se karo
        foreach (TMP_Text inner in inputT.GetComponentsInChildren<TMP_Text>(true))
        {
            var rt = (RectTransform)inner.transform;
            rt.sizeDelta = new Vector2(width - 56f, 64f);
            inner.fontSize = 36f;
            inner.textWrappingMode = TextWrappingModes.NoWrap;
            inner.overflowMode = TextOverflowModes.Ellipsis;
        }
    }

    private void StyleNeonPanel(Transform btnT, Color fill, Color accent,
        string heading, string sub)
    {
        var img = btnT.GetComponent<Image>();
        if (img != null)
        {
            img.color = fill;
            FeatureUi.StyleImage(img);
        }
        AddOutline(btnT.gameObject, accent);
        // Bahari glow parat
        var glow = Decor(btnT, "PanelGlow", new Vector2(0.5f, 0.5f),
            new Vector2(660f, 195f),
            new Color(accent.r, accent.g, accent.b, 0.16f));
        glow.transform.SetAsFirstSibling();

        var label = btnT.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = heading + "\n<size=26><color=#C7D2E4>" + sub +
                         "</color></size>";
            label.fontSize = 48f;
            label.alignment = TextAlignmentOptions.Left;
            label.lineSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // Icon (baayein ~135px) aur chevron (daayein) ke beech
            // saaf gap ke saath
            FeatureUi.Place(label.gameObject, new Vector2(0.575f, 0.5f),
                new Vector2(370f, 130f));
        }
        // Daayein real chevron icon
        FeatureUi.Icon(btnT, "chevron", new Vector2(0.945f, 0.5f), 52f, accent);
        // Baayein real icon: join = players group, create = gamepad
        FeatureUi.Icon(btnT, heading.StartsWith("JOIN") ? "users" : "gamepad",
            new Vector2(0.115f, 0.5f), 104f, Color.white);
    }

    private static void AddOutline(GameObject go, Color color)
    {
        var outline = go.GetComponent<Outline>();
        if (outline == null) outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(3f, -3f);
    }

    // ------------------------------------------------------------------
    // Header decor: logo, gear icon, laal/cyan kinare
    // ------------------------------------------------------------------
    private void BuildNeonHeaderDecor()
    {
        Transform root = menuRoot.transform;
        // Do line ka logo — ek line me "GALI FIGH..." kat raha tha
        var headerLogo = FeatureUi.Text(root, "HeaderLogo",
            "GALI FIGHT <color=#FF1738>AR</color>", 36f,
            new Vector2(0.155f, 0.948f), new Vector2(560f, 56f),
            FontStyles.Bold, NeonSilver, TextAlignmentOptions.Left);
        FeatureUi.ApplyGamingStyle(headerLogo);
        headerLogo.textWrappingMode = TextWrappingModes.NoWrap;
        headerLogo.lineSpacing = -6f;
        // Crowded top nav hatao: HOME band, baaki 6 chhote icon
        // buttons header beech me — functionality kahin nahi khoyi
        Transform homeBtn = root.Find("HOMEButton");
        if (homeBtn != null) homeBtn.gameObject.SetActive(false);
        string[] navNames = { "PROFILE", "WEAPONS", "SHOP", "STATS",
                              "GUIDE", "PRACTICE" };
        for (int i = 0; i < navNames.Length; i++)
        {
            Transform navT = root.Find(navNames[i] + "Button");
            if (navT == null) continue;
            FeatureUi.Place(navT.gameObject,
                new Vector2(0.365f + i * 0.047f, 0.948f),
                new Vector2(84f, 76f));
            var navImg = navT.GetComponent<Image>();
            if (navImg != null)
                navImg.color = new Color(0.02f, 0.04f, 0.09f, 0.72f);
            var navLabel = navT.GetComponentInChildren<TMP_Text>();
            if (navLabel != null) navLabel.fontSize = 14f;
        }
        // Daily badge naam input ke neeche, cards se door
        Transform dailyT = root.Find("DailyRewardBadge");
        if (dailyT != null)
            FeatureUi.Place(dailyT.gameObject, new Vector2(0.205f, 0.345f),
                new Vector2(340f, 68f));
        FeatureUi.Icon(root, "coin", new Vector2(0.833f, 0.948f), 44f, NeonAmber);
        Decor(root, "HeaderEdgeRed", new Vector2(0.5f, 0.888f),
            new Vector2(1920f, 4f), new Color(1f, 0.1f, 0.16f, 0.7f));
        Decor(root, "HeaderEdgeCyan", new Vector2(0.5f, 0.883f),
            new Vector2(1920f, 2f), new Color(0.1f, 0.85f, 1f, 0.5f));

        // Settings gear — real professional icon image
        Transform settingsT = root.Find("SettingsButton");
        if (settingsT != null)
        {
            var label = settingsT.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = "";
            FeatureUi.Icon(settingsT, "settings", new Vector2(0.5f, 0.5f),
                56f, NeonSilver);
        }
    }

    // ------------------------------------------------------------------
    // Bottom cards: STORE / SETTINGS yahan, MODES/RANKS MatchDirector ke
    // ------------------------------------------------------------------
    private void BuildNeonBottomCards()
    {
        Transform root = menuRoot.transform;
        var storeBtn = FeatureUi.Button(root, "StoreCardButton", "",
            new Vector2(0.50f, 0.10f), new Color(0.01f, 0.05f, 0.10f, 0.88f),
            new Vector2(340f, 125f), 40f);
        StyleNeonCard(storeBtn.transform, NeonCyanGlow, "STORE",
            "Get Exclusive Items");
        storeBtn.onClick.AddListener(OpenShop);

        var settingsBtn = FeatureUi.Button(root, "SettingsCardButton", "",
            new Vector2(0.69f, 0.10f), new Color(0.02f, 0.04f, 0.09f, 0.88f),
            new Vector2(340f, 125f), 40f);
        StyleNeonCard(settingsBtn.transform, NeonSilver, "SETTINGS",
            "Adjust Game Settings");
        settingsBtn.onClick.AddListener(OpenSettings);

        // EXIT — confirmation ke baad asal exit
        var exitBtn = FeatureUi.Button(root, "ExitCardButton", "",
            new Vector2(0.879f, 0.10f), new Color(0.08f, 0.01f, 0.03f, 0.88f),
            new Vector2(340f, 125f), 40f);
        StyleNeonCard(exitBtn.transform, NeonRedGlow, "EXIT", "Leave game");
        exitBtn.onClick.AddListener(ShowExitConfirm);
    }

    private void StyleNeonCard(Transform btnT, Color accent, string heading,
        string sub)
    {
        AddOutline(btnT.gameObject, accent);
        Decor(btnT, "CardTopLine", new Vector2(0.5f, 0.985f),
            new Vector2(300f, 4f), accent);
        DrawCardIcon(btnT, heading, accent);
        var label = btnT.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = heading;
            label.fontSize = 32f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            FeatureUi.Place(label.gameObject, new Vector2(0.5f, 0.34f),
                new Vector2(320f, 48f));
        }
        var subText = FeatureUi.Text(btnT, "CardSub", sub, 23f,
            new Vector2(0.5f, 0.13f), new Vector2(320f, 36f),
            FontStyles.Normal, FeatureUi.MutedText);
        subText.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// <summary>Bottom card ka real professional icon image.</summary>
    private static void DrawCardIcon(Transform btnT, string heading, Color accent)
    {
        string icon = heading == "MODES" ? "modes"
                    : heading == "RANKS" ? "trophy"
                    : heading == "STORE" ? "store"
                    : heading == "EXIT" ? "exit" : "settings";
        FeatureUi.Icon(btnT, icon, new Vector2(0.5f, 0.66f), 62f, accent);
    }

    // ------------------------------------------------------------------
    // Neeche ki line poori hati (Tauheed 29 Dec 2026): "ONLINE |
    // Ready to Play" aur "FIGHT CONNECT WIN" wali footer bar nahi.
    // Connection status sirf header me chhota sa dot hai — hara =
    // online, amber = connecting, cyan = room me.
    // ------------------------------------------------------------------
    private void BuildNeonFooter()
    {
        Transform root = menuRoot.transform;
        neonStatusDot = Decor(root, "StatusDot", new Vector2(0.333f, 0.948f),
            new Vector2(18f, 18f), NeonAmber, true);
    }

    // ------------------------------------------------------------------
    // Update: entrance animation, status poll, purani decor chhupao,
    // MatchDirector ke MODES/RANKS cards restyle (ek baar)
    // ------------------------------------------------------------------
    private void UpdateCombatNeonHomepage()
    {
        // Entrance: character baayein se, panels halke scale se
        if (neonAnimT < 1f)
        {
            neonAnimT = Mathf.Min(1f, neonAnimT + Time.unscaledDeltaTime * 1.6f);
            float ease = 1f - Mathf.Pow(1f - neonAnimT, 3f);
            if (neonCharacter != null)
                neonCharacter.anchoredPosition =
                    new Vector2((1f - ease) * -90f, 0f);
            if (neonPhotoBg != null)
            {
                float zoom = 1.04f - 0.04f * ease;
                neonPhotoBg.localScale = new Vector3(zoom, zoom, 1f);
            }
            float s = 0.96f + 0.04f * ease;
            if (neonCreatePanel != null)
                neonCreatePanel.localScale = new Vector3(s, s, 1f);
            if (neonJoinPanel != null)
                neonJoinPanel.localScale = new Vector3(s, s, 1f);
        }

        neonPollTimer -= Time.unscaledDeltaTime;
        if (neonPollTimer > 0f) return;
        neonPollTimer = 0.3f;

        // Asal connection state
        string status;
        Color dot;
        if (PhotonNetwork.InRoom)
        {
            status = "IN ROOM";
            dot = NeonCyanGlow;
        }
        else if (PhotonNetwork.IsConnected)
        {
            status = "ONLINE";
            dot = new Color(0.15f, 0.95f, 0.35f, 1f);
        }
        else
        {
            status = "CONNECTING...";
            dot = NeonAmber;
        }
        if (status != neonLastStatus)
        {
            neonLastStatus = status;
            if (neonStatusDot != null) neonStatusDot.color = dot;
        }

        if (menuPanelGo == null) return;
        Transform menu = menuPanelGo.transform;
        // Purani gali background / gun showcase Combat Neon ke neeche
        // na jhaanke — chhupa do (UiAnimation baad me bhi bana sakta hai)
        Transform oldBg = menu.Find("AnimatedBg");
        if (oldBg != null && oldBg.gameObject.activeSelf)
            oldBg.gameObject.SetActive(false);
        Transform oldGun = menu.Find("GunShowcase");
        if (oldGun != null && oldGun.gameObject.activeSelf)
            oldGun.gameObject.SetActive(false);

        // MODES / RANKS cards (MatchDirector ke asal buttons)
        if (!neonDirectorStyled && canvasRoot != null)
        {
            Transform modesT = canvasRoot.Find("DirectorMenuRoot/ModesButton");
            Transform ranksT = canvasRoot.Find("DirectorMenuRoot/RanksButton");
            if (modesT != null && ranksT != null)
            {
                FeatureUi.Place(modesT.gameObject, new Vector2(0.121f, 0.10f),
                    new Vector2(340f, 125f));
                var modesImg = modesT.GetComponent<Image>();
                if (modesImg != null)
                    modesImg.color = new Color(0.13f, 0.015f, 0.03f, 0.96f);
                StyleNeonCard(modesT, NeonRedGlow, "MODES", "Play Different Modes");

                FeatureUi.Place(ranksT.gameObject, new Vector2(0.310f, 0.10f),
                    new Vector2(340f, 125f));
                var ranksImg = ranksT.GetComponent<Image>();
                if (ranksImg != null)
                    ranksImg.color = new Color(0.13f, 0.09f, 0.01f, 0.96f);
                StyleNeonCard(ranksT, NeonAmber, "RANKS", "Check Leaderboard");
                neonDirectorStyled = true;
            }
        }
    }

    private GameObject exitConfirmPanel;

    /// <summary>EXIT confirmation — galti se game band na ho.</summary>
    private void ShowExitConfirm()
    {
        if (exitConfirmPanel != null)
        {
            exitConfirmPanel.SetActive(true);
            exitConfirmPanel.transform.SetAsLastSibling();
            return;
        }
        Transform root = menuRoot.transform;
        var dim = FeatureUi.Box(root, "ExitConfirmDim",
            new Vector2(0.5f, 0.5f), new Vector2(1920f, 1080f),
            new Color(0f, 0f, 0.02f, 0.72f));
        dim.sprite = null;
        dim.raycastTarget = true; // peeche ke buttons band
        exitConfirmPanel = dim.gameObject;
        Transform d = dim.transform;
        var panel = FeatureUi.Box(d, "ExitPanel", new Vector2(0.5f, 0.5f),
            new Vector2(720f, 380f), new Color(0.02f, 0.04f, 0.09f, 0.97f));
        AddOutline(panel.gameObject, NeonRedGlow);
        FeatureUi.Text(d, "ExitTitle", "EXIT GAME?", 52f,
            new Vector2(0.5f, 0.60f), new Vector2(640f, 80f),
            FontStyles.Bold, Color.white);
        FeatureUi.Text(d, "ExitSub", "Are you sure you want to leave?", 30f,
            new Vector2(0.5f, 0.535f), new Vector2(640f, 56f),
            FontStyles.Normal, NeonSilver);
        var cancel = FeatureUi.Button(d, "ExitCancelButton", "CANCEL",
            new Vector2(0.415f, 0.425f), new Color(0.03f, 0.10f, 0.16f, 1f),
            new Vector2(280f, 92f), 36f);
        AddOutline(cancel.gameObject, NeonCyanGlow);
        FeatureUi.Icon(cancel.transform, "close", new Vector2(0.18f, 0.5f),
            40f, NeonCyanGlow);
        cancel.onClick.AddListener(() => exitConfirmPanel.SetActive(false));
        var confirm = FeatureUi.Button(d, "ExitConfirmButton", "EXIT",
            new Vector2(0.585f, 0.425f), new Color(0.45f, 0.02f, 0.06f, 1f),
            new Vector2(280f, 92f), 36f);
        AddOutline(confirm.gameObject, NeonRedGlow);
        FeatureUi.Icon(confirm.transform, "exit", new Vector2(0.18f, 0.5f),
            42f, Color.white);
        confirm.onClick.AddListener(() =>
        {
            if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
            Application.Quit();
        });
        exitConfirmPanel.transform.SetAsLastSibling();
    }

    /// <summary>Decoration box (raycast band — touch kabhi block nahi).</summary>
    private static Image Decor(Transform parent, string name, Vector2 anchor,
        Vector2 size, Color color, bool circle = false)
    {
        var img = FeatureUi.Box(parent, name, anchor, size, color);
        if (circle) FeatureUi.StyleImage(img, true);
        return img;
    }
}
