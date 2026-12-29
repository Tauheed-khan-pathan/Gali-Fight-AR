using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// FeatureHub — competitor feature bundle ka ek hi hook.
/// SceneBuilder Managers par sirf ye component lagata hai; baaki saari
/// UI runtime par existing Canvas ke andar banti hai (FeatureUi se),
/// isliye scene wiring / pehla APK build risk nahi badhta.
///
/// Is file me: menu ke extra buttons, HUD pack (kill feed, damage
/// vignette, shield timer, weapon/K-D chip), eliminated + respawn
/// countdown, room code copy/share, daily reward, toast.
/// Panels FeatureHub.Panels.cs me, results/practice FeatureHub.Results.cs me.
///
/// Network: koi naya Photon call nahi. Sirf existing events sunta hai
/// (GameManager/RoomManager/PlayerHealth/ShootingController) aur
/// scoreboard ke liye GameManager.FillScoreboard use karta hai.
/// </summary>
public partial class FeatureHub : MonoBehaviour
{
    public static FeatureHub Instance { get; private set; }

    private Transform canvasRoot;
    private GameObject menuPanelGo;
    private GameObject hudPanelGo;
    private GameObject resultPanelGo;
    private GameObject crosshairGo;

    // Menu extras
    private GameObject menuRoot;
    private TMP_Text coinsText;
    private TMP_Text profileChipText;
    private Image avatarChip;
    private GameObject shareRow;
    private TMP_Text shareStatusText;

    // HUD extras
    private GameObject hudRoot;
    private TMP_Text weaponChipText;
    private TMP_Text kdText;
    private TMP_Text shieldText;
    private Image[] vignetteEdges;
    private TMP_Text[] killFeedLines;
    private float[] killFeedExpiry;
    private TMP_Text toastText;
    private float toastHideTime = -1f;

    // Eliminated / respawn
    private GameObject eliminatedRoot;
    private TMP_Text eliminatedSubText;
    private float respawnAtTime = -1f;
    private int lastShownRespawnSecond = -1;

    // Local player binding (spawn ke baad milta hai, poll se pakadte hain)
    private PlayerHealth boundHealth;
    private ShootingController boundGun;
    private int lastHealth = -1;
    private float damagePulseUntil = -1f;

    private bool resultRecorded;
    private GameObject dailyBadge;
    private Image homeXpFill;
    private TMP_Text dailyBadgeLabel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Touch pakka karo — ASAL WAJAH (28 Dec 2026, teesra APK bhi fail):
    /// SceneBuilder editor me InputSystemUIInputModule par
    /// AssignDefaultActions() karta tha, lekin wo actions asset kisi file
    /// me save nahi hota, isliye build wale scene me module ke paas koi
    /// actions bachte hi nahi. Runtime par Start() me dobara assign karne
    /// se bhi kaam nahi bana, kyunki module ka OnEnable pehle hi guzar
    /// chuka hota hai aur naye actions kabhi Enable() nahi hote — phone
    /// ka touch buttons tak pahunchta hi nahi tha.
    /// Pakka ilaaj: purana StandaloneInputModule use karo. ProjectSettings
    /// me activeInputHandler = 2 (Both) hai, isliye purana Input Manager
    /// touch/mouse dono deta hai aur use kisi actions asset ki zaroorat
    /// nahi. InputSystem module mile to hata do, warna do module takrayenge.
    /// </summary>
    private static void EnsureTouchInput()
    {
        var eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            var go = new GameObject("EventSystem");
            eventSystem = go.AddComponent<EventSystem>();
        }
        var newModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (newModule != null)
        {
            newModule.enabled = false;
            Destroy(newModule);
        }
        if (eventSystem.GetComponent<StandaloneInputModule>() == null)
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        eventSystem.enabled = true;

        // Canvas par GraphicRaycaster na ho to touch hit hi nahi hoga
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();
    }

    private void Start()
    {
        EnsureTouchInput();
        GameSettings.ApplyAll();

        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[FeatureHub] Canvas nahi mila — features band.");
            enabled = false;
            return;
        }
        canvasRoot = canvas.transform;

        // Font scene ke existing TMP text se copy — warna runtime text
        // bina font ke khaali dikh sakta hai (SceneBuilder bhi yahi karta hai)
        var anyText = FindFirstObjectByType<TMP_Text>();
        if (anyText != null && anyText.font != null)
            FeatureUi.Font = anyText.font;

        // HudPanel/ResultPanel scene me band (inactive) hain — GameObject.Find
        // unhe nahi dhundh sakta, isliye Canvas ke child naam se uthao
        Transform menuT = canvasRoot.Find("MenuPanel");
        Transform hudT = canvasRoot.Find("HudPanel");
        Transform resultT = canvasRoot.Find("ResultPanel");
        menuPanelGo = menuT != null ? menuT.gameObject : null;
        hudPanelGo = hudT != null ? hudT.gameObject : null;
        resultPanelGo = resultT != null ? resultT.gameObject : null;
        if (hudT != null)
        {
            Transform crosshairT = hudT.Find("Crosshair");
            crosshairGo = crosshairT != null ? crosshairT.gameObject : null;
        }

        BuildMenuExtras();
        BuildCombatNeonHomepage();
        // Version label — screen ke upar-baayein kone me hamesha dikhe,
        // taaki Tauheed ko pakka pata chale phone par naya build chala
        // hai ya purana (29 Dec 2026: purana APK install hone ka shak).
        // Footer ke andar daayein kone me, right-aligned — pehle ye
        // SETTINGS card par chadh kar kat raha tha
        var versionLabel = FeatureUi.Text(canvasRoot, "VersionLabel",
            "v" + Application.version, 22f, new Vector2(0.955f, 0.033f),
            new Vector2(150f, 38f), FontStyles.Bold, FeatureUi.MutedText,
            TextAlignmentOptions.Right);
        versionLabel.transform.SetAsLastSibling();
        BuildHudExtras();
        BuildEliminatedOverlay();
        BuildPanelsRoot();
        BuildResultsExtras();
        BuildPracticeUi();

        // Saved profile naam menu me daal do
        if (UIManager.Instance != null)
            UIManager.Instance.SetPlayerName(PlayerProfileStore.Callsign);
        RefreshMenuChips();
        ApplyGunColour();
        ApplyCrosshairScale();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchStarted += OnMatchStarted;
            GameManager.Instance.OnMatchEnded += OnMatchEnded;
            GameManager.Instance.OnKillRegistered += OnKillRegistered;
        }
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnRoomCreated += OnRoomCodeReady;
            RoomManager.Instance.OnJoinedRoomEvent += OnJoinedRoom;
            RoomManager.Instance.OnLeftRoomEvent += OnLeftRoom;
        }

        // Tauheed 29 Dec 2026: game khulte hi HOW TO PLAY / daily popup
        // user experience kharab karta hai. Home pehle dikhega; guide
        // sirf GUIDE button se, daily reward home ke badge se khulega.
        RefreshDailyBadge();
        if (homeXpFill != null)
        {
            float w = Mathf.Max(10f, 240f * ProgressionStore.RankProgress);
            var rt = (RectTransform)homeXpFill.transform;
            rt.sizeDelta = new Vector2(w, 10f);
            rt.anchorMin = rt.anchorMax = new Vector2(
                0.723f - (240f - w) / 2f / 1920f, 0.900f);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchStarted -= OnMatchStarted;
            GameManager.Instance.OnMatchEnded -= OnMatchEnded;
            GameManager.Instance.OnKillRegistered -= OnKillRegistered;
        }
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnRoomCreated -= OnRoomCodeReady;
            RoomManager.Instance.OnJoinedRoomEvent -= OnJoinedRoom;
            RoomManager.Instance.OnLeftRoomEvent -= OnLeftRoom;
        }
        UnbindLocalPlayer();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        SyncVisibility();
        UpdateCombatNeonHomepage();
        TryBindLocalPlayer();
        UpdateRespawnCountdown();
        UpdateShieldTimer();
        UpdateVignette();
        UpdateKillFeedFade();

        if (toastHideTime >= 0f && Time.time >= toastHideTime)
        {
            toastHideTime = -1f;
            if (toastText != null) toastText.gameObject.SetActive(false);
        }
    }

    // ------------------------------------------------------------------
    // Visibility: existing panels ki haalat dekh kar apne roots on/off.
    // UIManager ko chheda nahi — sirf activeSelf padhte hain.
    // ------------------------------------------------------------------
    private void SyncVisibility()
    {
        bool menuVisible = menuPanelGo != null && menuPanelGo.activeSelf;
        bool hudVisible = hudPanelGo != null && hudPanelGo.activeSelf;
        // Panel (tutorial/settings/...) khula ho to menu ke side buttons
        // panel ke upar/peeche nahi dikhne chahiye — overlap yahi tha
        if (panelRoot != null && panelRoot.activeSelf)
            menuVisible = false;

        if (menuRoot != null && menuRoot.activeSelf != menuVisible)
        {
            menuRoot.SetActive(menuVisible);
            if (menuVisible) RefreshMenuChips();
        }
        if (hudRoot != null && hudRoot.activeSelf != hudVisible)
            hudRoot.SetActive(hudVisible);
        if (!hudVisible && eliminatedRoot != null && eliminatedRoot.activeSelf)
            eliminatedRoot.SetActive(false);
        SyncResultsVisibility();
    }

    // ------------------------------------------------------------------
    // Menu extras: coins, profile chip, side buttons, copy/share
    // ------------------------------------------------------------------
    private void BuildMenuExtras()
    {
        menuRoot = new GameObject("FeatureMenuRoot", typeof(RectTransform));
        menuRoot.transform.SetParent(canvasRoot, false);
        FeatureUi.Stretch(menuRoot);

        // Header bar sabse peeche (baad me bane to avatar/coins ko
        // dhak deta tha)
        var topBar = FeatureUi.Box(menuRoot.transform, "TopNavBar",
            new Vector2(0.5f, 0.945f), new Vector2(1920f, 120f),
            new Color(0.02f, 0.03f, 0.07f, 0.94f));
        topBar.sprite = null;

        // Daayein: avatar + naam/level, coins, settings gear.
        // Har cheez ke beech saaf gap — pehle sab ek dusre par tha.
        avatarChip = FeatureUi.Box(menuRoot.transform, "AvatarChip",
            new Vector2(0.669f, 0.948f), new Vector2(64f, 64f), PlayerProfileStore.AvatarColor);
        profileChipText = FeatureUi.Text(menuRoot.transform, "ProfileChip", "",
            27f, new Vector2(0.743f, 0.957f), new Vector2(200f, 64f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        profileChipText.textWrappingMode = TextWrappingModes.NoWrap;
        coinsText = FeatureUi.Text(menuRoot.transform, "CoinsText", "",
            32f, new Vector2(0.881f, 0.948f), new Vector2(140f, 56f),
            FontStyles.Bold, FeatureUi.Gold, TextAlignmentOptions.Left);
        coinsText.textWrappingMode = TextWrappingModes.NoWrap;

        // XP bar profile ke neeche, header ke andar
        FeatureUi.Box(menuRoot.transform, "HomeXpBg", new Vector2(0.723f, 0.900f),
            new Vector2(240f, 10f), new Color(0f, 0f, 0f, 0.55f));
        homeXpFill = FeatureUi.Box(menuRoot.transform, "HomeXpFill",
            new Vector2(0.723f, 0.900f), new Vector2(10f, 10f),
            FeatureUi.ElectricBlue);

        // Upar-daayein: settings gear (icon Homepage decor se banta hai)
        var settingsBtn = FeatureUi.Button(menuRoot.transform, "SettingsButton",
            "", new Vector2(0.956f, 0.945f), FeatureUi.ButtonDark,
            new Vector2(84f, 84f), 32f);
        settingsBtn.onClick.AddListener(OpenSettings);

        // Top navigation: icon upar, chhota label neeche — text ki
        // jagah icon (Tauheed 29 Dec 2026). Button 128 chauda, beech
        // me 12px gap, WEAPONS/PRACTICE ab nahi kat-te.
        string[] labels = { "HOME", "PROFILE", "WEAPONS", "SHOP", "STATS", "GUIDE", "PRACTICE" };
        for (int i = 0; i < labels.Length; i++)
        {
            float x = 0.173f + i * 0.0729f;
            var btn = FeatureUi.Button(menuRoot.transform, labels[i] + "Button",
                labels[i], new Vector2(x, 0.945f),
                i == 0 ? FeatureUi.FightRed : FeatureUi.ButtonDark,
                new Vector2(128f, 92f), 19f);
            var navLabel = btn.GetComponentInChildren<TMP_Text>();
            if (navLabel != null)
                FeatureUi.Place(navLabel.gameObject, new Vector2(0.5f, 0.24f),
                    new Vector2(124f, 32f));
            BuildNavIcon(btn.transform, i,
                i == 0 ? Color.white : FeatureUi.NeonCyan);
            int index = i;
            btn.onClick.AddListener(() => OnMenuSideButton(index));
        }

        // Daily reward badge — auto popup nahi, home par chhota gold
        // button; dabane par hi reward panel khulta hai
        // Baayein column me naam input ke neeche — pehle ye bottom
        // cards (RANKS/STORE) par chadha hua tha
        var dailyBtn = FeatureUi.Button(menuRoot.transform, "DailyRewardBadge",
            "DAILY REWARD", new Vector2(0.20f, 0.385f), FeatureUi.TacticalOrange,
            new Vector2(340f, 68f), 28f);
        var dailyLabel = dailyBtn.GetComponentInChildren<TMP_Text>();
        if (dailyLabel != null)
            FeatureUi.Place(dailyLabel.gameObject, new Vector2(0.58f, 0.5f),
                new Vector2(260f, 56f));
        // Gift icon: dabba + dhakkan + ribbon
        FeatureUi.Box(dailyBtn.transform, "GiftBox", new Vector2(0.14f, 0.42f),
            new Vector2(40f, 34f), Color.black);
        FeatureUi.Box(dailyBtn.transform, "GiftLid", new Vector2(0.14f, 0.68f),
            new Vector2(48f, 12f), Color.black);
        FeatureUi.Box(dailyBtn.transform, "GiftRibbon", new Vector2(0.14f, 0.5f),
            new Vector2(8f, 44f), FeatureUi.TacticalOrange);
        dailyBadge = dailyBtn.gameObject;
        dailyBadgeLabel = dailyBtn.GetComponentInChildren<TMP_Text>();
        if (dailyBadgeLabel != null) dailyBadgeLabel.color = Color.black;
        dailyBtn.onClick.AddListener(OpenDailyReward);

        // Room code copy/share — room banne/join hone par dikhta hai
        shareRow = new GameObject("ShareRow", typeof(RectTransform));
        shareRow.transform.SetParent(menuRoot.transform, false);
        FeatureUi.Stretch(shareRow);
        // Daily badge wali hi jagah (room khulne par daily chhup
        // jata hai) — dono kabhi saath nahi dikhte
        var copyBtn = FeatureUi.Button(shareRow.transform, "CopyCodeButton",
            "COPY CODE", new Vector2(0.117f, 0.385f), FeatureUi.ButtonDark,
            new Vector2(300f, 68f), 30f);
        copyBtn.onClick.AddListener(CopyRoomCode);
        var shareBtn = FeatureUi.Button(shareRow.transform, "ShareCodeButton",
            "SHARE", new Vector2(0.283f, 0.385f), FeatureUi.FightRed,
            new Vector2(300f, 68f), 30f);
        shareBtn.onClick.AddListener(ShareRoomCode);
        shareStatusText = FeatureUi.Text(shareRow.transform, "ShareStatus", "",
            28f, new Vector2(0.20f, 0.21f), new Vector2(620f, 40f));
        shareRow.SetActive(false);
    }

    /// <summary>Nav button ke upar chhota drawn icon (font glyph nahi).</summary>
    private static void BuildNavIcon(Transform btn, int index, Color color)
    {
        switch (index)
        {
            case 0: // HOME: ghar
                FeatureUi.Box(btn, "IconHouse", new Vector2(0.5f, 0.62f),
                    new Vector2(34f, 28f), color);
                var roof = FeatureUi.Box(btn, "IconRoof", new Vector2(0.5f, 0.80f),
                    new Vector2(34f, 34f), color);
                roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                break;
            case 1: // PROFILE: sir + kandhe
                var head = FeatureUi.Box(btn, "IconHead", new Vector2(0.5f, 0.78f),
                    new Vector2(26f, 26f), color);
                FeatureUi.StyleImage(head, true);
                var body = FeatureUi.Box(btn, "IconBody", new Vector2(0.5f, 0.56f),
                    new Vector2(44f, 26f), color);
                FeatureUi.StyleImage(body, true);
                break;
            case 2: // WEAPONS: blaster
                FeatureUi.Box(btn, "IconGunBody", new Vector2(0.46f, 0.72f),
                    new Vector2(56f, 16f), color);
                FeatureUi.Box(btn, "IconGunBarrel", new Vector2(0.80f, 0.72f),
                    new Vector2(20f, 8f), color);
                var grip = FeatureUi.Box(btn, "IconGunGrip", new Vector2(0.40f, 0.55f),
                    new Vector2(14f, 24f), color);
                grip.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                break;
            case 3: // SHOP: cart
                FeatureUi.Box(btn, "IconCart", new Vector2(0.52f, 0.70f),
                    new Vector2(46f, 28f), color);
                var wheelL = FeatureUi.Box(btn, "IconWheelL", new Vector2(0.40f, 0.50f),
                    new Vector2(12f, 12f), color);
                FeatureUi.StyleImage(wheelL, true);
                var wheelR = FeatureUi.Box(btn, "IconWheelR", new Vector2(0.66f, 0.50f),
                    new Vector2(12f, 12f), color);
                FeatureUi.StyleImage(wheelR, true);
                break;
            case 4: // STATS: bars
                FeatureUi.Box(btn, "IconBar1", new Vector2(0.34f, 0.60f),
                    new Vector2(12f, 24f), color);
                FeatureUi.Box(btn, "IconBar2", new Vector2(0.5f, 0.68f),
                    new Vector2(12f, 40f), color);
                FeatureUi.Box(btn, "IconBar3", new Vector2(0.66f, 0.64f),
                    new Vector2(12f, 32f), color);
                break;
            case 5: // GUIDE: khuli kitaab
                var pageL = FeatureUi.Box(btn, "IconPageL", new Vector2(0.40f, 0.68f),
                    new Vector2(26f, 36f), color);
                pageL.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
                var pageR = FeatureUi.Box(btn, "IconPageR", new Vector2(0.60f, 0.68f),
                    new Vector2(26f, 36f), color);
                pageR.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                break;
            default: // PRACTICE: nishana (target)
                var outer = FeatureUi.Box(btn, "IconTarget", new Vector2(0.5f, 0.68f),
                    new Vector2(42f, 42f), color);
                FeatureUi.StyleImage(outer, true);
                var inner = FeatureUi.Box(btn, "IconTargetIn", new Vector2(0.5f, 0.68f),
                    new Vector2(24f, 24f), FeatureUi.ButtonDark);
                FeatureUi.StyleImage(inner, true);
                var dot = FeatureUi.Box(btn, "IconTargetDot", new Vector2(0.5f, 0.68f),
                    new Vector2(10f, 10f), FeatureUi.FightRed);
                FeatureUi.StyleImage(dot, true);
                break;
        }
    }

    private void OnMenuSideButton(int index)
    {
        switch (index)
        {
            case 0: RefreshMenuChips(); break; // HOME — yahi homepage hai
            case 1: OpenProfile(); break;
            case 2: OpenWeapons(); break;
            case 3: OpenShop(); break;
            case 4: OpenStats(); break;
            case 5: OpenTutorial(); break;
            case 6: StartPractice(); break;
        }
    }

    private void RefreshMenuChips()
    {
        if (coinsText != null)
            coinsText.text = EconomyStore.Coins.ToString("N0");
        if (profileChipText != null)
        {
            string name = PlayerProfileStore.Callsign;
            if (string.IsNullOrEmpty(name)) name = "Player";
            profileChipText.text = name + "\n<size=24><color=#A9B7CC>Lv. " +
                (ProgressionStore.RankIndex + 1) + "  •  " +
                ProgressionStore.RankName + "</color></size>";
        }
        if (avatarChip != null)
            avatarChip.color = PlayerProfileStore.AvatarColor;
        RefreshDailyBadge();
    }

    // ------------------------------------------------------------------
    // HUD extras: kill feed, vignette, shield, weapon/K-D chip, toast
    // (hitmarker, damage flash, timer, score, ammo pehle se UIManager me hain)
    // ------------------------------------------------------------------
    private void BuildHudExtras()
    {
        hudRoot = new GameObject("FeatureHudRoot", typeof(RectTransform));
        hudRoot.transform.SetParent(canvasRoot, false);
        FeatureUi.Stretch(hudRoot);
        // HUD root clicks nahi rokega — sirf dikhane ke liye hai
        var rootImage = hudRoot.AddComponent<Image>();
        rootImage.color = Color.clear;
        rootImage.raycastTarget = false;

        // Damage vignette: chaar kinare, health kam/damage par laal
        vignetteEdges = new Image[4];
        var edgeColour = new Color(0.85f, 0.05f, 0.08f, 0f);
        vignetteEdges[0] = FeatureUi.Box(hudRoot.transform, "VignetteTop",
            new Vector2(0.5f, 0.985f), new Vector2(1920f, 60f), edgeColour);
        vignetteEdges[1] = FeatureUi.Box(hudRoot.transform, "VignetteBottom",
            new Vector2(0.5f, 0.015f), new Vector2(1920f, 60f), edgeColour);
        vignetteEdges[2] = FeatureUi.Box(hudRoot.transform, "VignetteLeft",
            new Vector2(0.01f, 0.5f), new Vector2(50f, 1080f), edgeColour);
        vignetteEdges[3] = FeatureUi.Box(hudRoot.transform, "VignetteRight",
            new Vector2(0.99f, 0.5f), new Vector2(50f, 1080f), edgeColour);

        // Kill feed: upar-baayein, 4 lines
        killFeedLines = new TMP_Text[4];
        killFeedExpiry = new float[4];
        for (int i = 0; i < killFeedLines.Length; i++)
        {
            killFeedLines[i] = FeatureUi.Text(hudRoot.transform, "KillFeed" + i, "",
                36f, new Vector2(0.30f, 0.90f - i * 0.035f),
                new Vector2(600f, 60f), FontStyles.Bold, Color.white,
                TextAlignmentOptions.Left);
            killFeedLines[i].gameObject.SetActive(false);
        }

        // Weapon + team chip (neeche ammo ke upar), K/D chip upar-daayein
        weaponChipText = FeatureUi.Text(hudRoot.transform, "WeaponChip", "",
            38f, new Vector2(0.72f, 0.175f), new Vector2(420f, 70f),
            FontStyles.Bold, FeatureUi.NeonCyan);
        kdText = FeatureUi.Text(hudRoot.transform, "KdText", "K 0  D 0",
            40f, new Vector2(0.85f, 0.95f), new Vector2(300f, 80f), FontStyles.Bold);

        // Spawn shield timer (crosshair ke neeche)
        shieldText = FeatureUi.Text(hudRoot.transform, "ShieldText", "",
            42f, new Vector2(0.5f, 0.42f), new Vector2(600f, 80f),
            FontStyles.Bold, FeatureUi.NeonCyan);
        shieldText.gameObject.SetActive(false);

        // Toast (achievement / reward) — HUD root ke bahar hai taaki
        // menu par (profile save, daily claim) bhi dikhe
        toastText = FeatureUi.Text(canvasRoot, "ToastText", "",
            44f, new Vector2(0.5f, 0.86f), new Vector2(950f, 90f),
            FontStyles.Bold, FeatureUi.Gold);
        toastText.gameObject.SetActive(false);

        hudRoot.SetActive(false);
    }

    private void BuildEliminatedOverlay()
    {
        eliminatedRoot = FeatureUi.Panel(canvasRoot, "EliminatedOverlay",
            new Color(0.25f, 0f, 0f, 0.55f));
        eliminatedRoot.GetComponent<Image>().raycastTarget = false;
        FeatureUi.Text(eliminatedRoot.transform, "EliminatedTitle", "ELIMINATED",
            96f, new Vector2(0.5f, 0.60f), new Vector2(950f, 150f),
            FontStyles.Bold, FeatureUi.FightRed);
        eliminatedSubText = FeatureUi.Text(eliminatedRoot.transform,
            "EliminatedSub", "", 48f, new Vector2(0.5f, 0.50f),
            new Vector2(950f, 200f));
        eliminatedRoot.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Local player binding — spawn kab hoga pata nahi, isliye halka poll
    // (reference compare, allocation nahi). Bind par weapon lagta hai.
    // ------------------------------------------------------------------
    private void TryBindLocalPlayer()
    {
        PlayerHealth local = PlayerRegistry.Local;
        if (local == boundHealth) return;
        UnbindLocalPlayer();
        if (local == null) return;

        boundHealth = local;
        boundGun = local.GetComponent<ShootingController>();
        lastHealth = boundHealth.CurrentHealth;

        boundHealth.OnHealthChanged += OnLocalHealthChanged;
        boundHealth.OnDied += OnLocalDied;
        boundHealth.OnRespawned += OnLocalRespawned;
        if (boundGun != null)
            boundGun.OnAmmoChanged += OnLocalAmmoChanged;

        // Selected weapon variant apni gun par lagao
        WeaponCatalog.ApplyTo(boundGun);
        RefreshWeaponChip();
        ApplyGunColour();
    }

    private void UnbindLocalPlayer()
    {
        if (boundHealth != null)
        {
            boundHealth.OnHealthChanged -= OnLocalHealthChanged;
            boundHealth.OnDied -= OnLocalDied;
            boundHealth.OnRespawned -= OnLocalRespawned;
        }
        if (boundGun != null)
            boundGun.OnAmmoChanged -= OnLocalAmmoChanged;
        boundHealth = null;
        boundGun = null;
    }

    private void OnLocalHealthChanged(int current, int max)
    {
        if (current < lastHealth)
            damagePulseUntil = Time.time + 0.35f;
        lastHealth = current;
    }

    private void OnLocalAmmoChanged(int ammo, int magazine)
    {
        // Low ammo par weapon chip laal — reload yaad aaye
        if (weaponChipText != null)
            weaponChipText.color = ammo <= 3 ? FeatureUi.FightRed : FeatureUi.NeonCyan;
    }

    private void OnLocalDied(PlayerHealth health)
    {
        respawnAtTime = Time.time + health.RespawnDelay;
        lastShownRespawnSecond = -1;
        if (eliminatedSubText != null)
            eliminatedSubText.text = "Respawning in " +
                Mathf.CeilToInt(health.RespawnDelay) + "...";
        if (eliminatedRoot != null)
            eliminatedRoot.SetActive(true);
    }

    private void OnLocalRespawned(PlayerHealth health)
    {
        respawnAtTime = -1f;
        if (eliminatedRoot != null)
            eliminatedRoot.SetActive(false);
    }

    private void UpdateRespawnCountdown()
    {
        if (respawnAtTime < 0f || eliminatedSubText == null) return;
        int seconds = Mathf.Max(0, Mathf.CeilToInt(respawnAtTime - Time.time));
        if (seconds == lastShownRespawnSecond) return;
        lastShownRespawnSecond = seconds;
        eliminatedSubText.text = seconds > 0
            ? "Respawning in " + seconds + "..."
            : "Get ready...";
    }

    private void UpdateShieldTimer()
    {
        if (shieldText == null) return;
        bool show = boundHealth != null && boundHealth.IsAlive &&
                    boundHealth.IsProtected &&
                    GameManager.Instance != null && GameManager.Instance.MatchRunning;
        if (shieldText.gameObject.activeSelf != show)
            shieldText.gameObject.SetActive(show);
        if (show)
            shieldText.text = "SHIELD " +
                boundHealth.SpawnProtectionRemaining.ToString("0.0") + "s";
    }

    private void UpdateVignette()
    {
        if (vignetteEdges == null) return;
        float alpha = 0f;
        if (boundHealth != null && boundHealth.IsAlive && !GameSettings.HideFlashes)
        {
            float fraction = boundHealth.MaxHealth > 0
                ? (float)boundHealth.CurrentHealth / boundHealth.MaxHealth : 1f;
            if (fraction < 0.4f)
                alpha = (0.4f - fraction) * 0.9f;          // health kam = zyada laal
            if (Time.time < damagePulseUntil)
                alpha = Mathf.Max(alpha, 0.45f);           // hit par ek pulse
        }
        for (int i = 0; i < vignetteEdges.Length; i++)
        {
            Color c = vignetteEdges[i].color;
            if (Mathf.Abs(c.a - alpha) > 0.01f)
            {
                c.a = alpha;
                vignetteEdges[i].color = c;
            }
        }
    }

    // ------------------------------------------------------------------
    // Kill feed + stats
    // ------------------------------------------------------------------
    private int matchKills;
    private int matchDeaths;

    private string PlayerName(int actorNumber)
    {
        string botName = BotOpponent.NameOf(actorNumber); // offline bot (901+)
        if (botName != null) return botName;
        if (PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.Players.TryGetValue(actorNumber, out Player p) &&
            !string.IsNullOrEmpty(p.NickName))
            return p.NickName;
        return "Player " + actorNumber;
    }

    private void OnKillRegistered(int victimActor, int killerActor)
    {
        int myActor = PhotonNetwork.LocalPlayer != null
            ? PhotonNetwork.LocalPlayer.ActorNumber : -1;

        if (killerActor == victimActor)
            PushKillFeed(PlayerName(victimActor) + " is out");
        else
            PushKillFeed(PlayerName(killerActor) + "  >>  " + PlayerName(victimActor));

        if (killerActor == myActor && killerActor != victimActor)
        {
            matchKills++;
            ProgressionStore.RecordKill();
            EconomyStore.AddCoins(10);
            ShowToast("+10 coins");
            CheckAchievementToast();
        }
        if (victimActor == myActor)
        {
            matchDeaths++;
            ProgressionStore.RecordDeath();
            if (eliminatedSubText != null && killerActor != victimActor)
                eliminatedSubText.text = "Taken out by " + PlayerName(killerActor) +
                    "\nRespawning...";
        }
        if (kdText != null)
            kdText.text = "K " + matchKills + "  D " + matchDeaths;
    }

    private void PushKillFeed(string line)
    {
        if (killFeedLines == null) return;
        // Purani lines neeche khiskao, nayi sabse upar
        for (int i = killFeedLines.Length - 1; i > 0; i--)
        {
            killFeedLines[i].text = killFeedLines[i - 1].text;
            killFeedExpiry[i] = killFeedExpiry[i - 1];
            killFeedLines[i].gameObject.SetActive(
                killFeedLines[i - 1].gameObject.activeSelf);
        }
        killFeedLines[0].text = line;
        killFeedExpiry[0] = Time.time + 4f;
        killFeedLines[0].gameObject.SetActive(true);
    }

    private void UpdateKillFeedFade()
    {
        if (killFeedLines == null) return;
        for (int i = 0; i < killFeedLines.Length; i++)
        {
            if (killFeedLines[i].gameObject.activeSelf &&
                Time.time >= killFeedExpiry[i])
                killFeedLines[i].gameObject.SetActive(false);
        }
    }

    public void ShowToast(string message)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastText.gameObject.SetActive(true);
        toastText.transform.SetAsLastSibling(); // panel ke upar bhi dikhe
        toastHideTime = Time.time + 2.5f;
    }

    private void CheckAchievementToast()
    {
        string unlocked = ProgressionStore.ConsumeNewAchievementToast();
        if (unlocked != null)
            ShowToast("Achievement: " + unlocked);
    }

    // ------------------------------------------------------------------
    // Match / room events
    // ------------------------------------------------------------------
    private void OnMatchStarted()
    {
        matchKills = 0;
        matchDeaths = 0;
        resultRecorded = false;
        respawnAtTime = -1f;
        if (eliminatedRoot != null) eliminatedRoot.SetActive(false);
        if (kdText != null) kdText.text = "K 0  D 0";
        ClosePanel();
        StopPractice();
        // Match ke beech weapon dobara pakka lagao (respawn/reset ke baad)
        if (boundGun != null) WeaponCatalog.ApplyTo(boundGun);
        RefreshWeaponChip();
    }

    private void OnMatchEnded(string winnerName)
    {
        if (resultRecorded) return;
        resultRecorded = true;

        string myName = PhotonNetwork.NickName;
        bool won = !string.IsNullOrEmpty(myName) && winnerName == myName;
        // Team mode me winner "Team A/B" hota hai, naam nahi — apni team
        // jeeti ho to bhi jeet ginni chahiye (coins/XP/stats ke liye)
        if (!won && GameManager.Instance != null &&
            PhotonNetwork.LocalPlayer != null)
        {
            int myTeam = GameManager.Instance.GetTeam(
                PhotonNetwork.LocalPlayer.ActorNumber);
            if (myTeam >= 0)
                won = winnerName == (myTeam == 0 ? "Team A" : "Team B");
        }
        int myScore = GameManager.Instance != null && PhotonNetwork.LocalPlayer != null
            ? GameManager.Instance.GetScore(PhotonNetwork.LocalPlayer) : 0;

        ProgressionStore.RecordMatch(won, myScore);
        EconomyStore.AddCoins(won ? 100 : 25);
        RefreshMenuChips();
        CheckAchievementToast();
        ShowResultsExtras(winnerName, won);
    }

    private void OnRoomCodeReady(string code)
    {
        if (shareRow != null) shareRow.SetActive(true);
        RefreshDailyBadge();
        if (shareStatusText != null) shareStatusText.text = "";
    }

    private void OnJoinedRoom()
    {
        if (shareRow != null) shareRow.SetActive(true);
    }

    private void OnLeftRoom()
    {
        if (shareRow != null) shareRow.SetActive(false);
        RefreshDailyBadge();
    }

    // ------------------------------------------------------------------
    // Room code copy + Android share sheet
    // ------------------------------------------------------------------
    private string CurrentCode()
    {
        return RoomManager.Instance != null ? RoomManager.Instance.CurrentRoomCode : null;
    }

    private void CopyRoomCode()
    {
        string code = CurrentCode();
        if (string.IsNullOrEmpty(code)) return;
        GUIUtility.systemCopyBuffer = code;
        if (shareStatusText != null) shareStatusText.text = "Code copied!";
    }

    private void ShareRoomCode()
    {
        string code = CurrentCode();
        if (string.IsNullOrEmpty(code)) return;
        string message = "Join my Gali Fight AR match! Room code: " + code;

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var intentClass = new AndroidJavaClass("android.content.Intent"))
            using (var intent = new AndroidJavaObject("android.content.Intent"))
            {
                intent.Call<AndroidJavaObject>("setAction",
                    intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain");
                intent.Call<AndroidJavaObject>("putExtra",
                    intentClass.GetStatic<string>("EXTRA_TEXT"), message);
                using (var chooser = intentClass.CallStatic<AndroidJavaObject>(
                           "createChooser", intent, "Share room code"))
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("startActivity", chooser);
                }
            }
            return;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[FeatureHub] Share sheet fail, clipboard use hoga: " + e.Message);
        }
#endif
        // Editor / iOS / share fail: clipboard hi sahi fallback hai
        GUIUtility.systemCopyBuffer = message;
        if (shareStatusText != null) shareStatusText.text = "Invite copied!";
    }

    // ------------------------------------------------------------------
    // Gun colour (weapon/skin) + crosshair size (sensitivity)
    // ------------------------------------------------------------------
    private void RefreshWeaponChip()
    {
        if (weaponChipText != null)
            weaponChipText.text = WeaponCatalog.Selected.Name.ToUpperInvariant();
    }

    /// <summary>Skin chuna hai to skin colour, warna weapon colour.</summary>
    public void ApplyGunColour()
    {
        var gunGo = GameObject.Find("Gun");
        if (gunGo == null) return;
        Color colour = SkinCatalog.SelectedColour(WeaponCatalog.Selected.Colour);
        var renderers = gunGo.GetComponentsInChildren<Renderer>(true);
        // Sirf energy/accent hisse skin rang lete hain — poori gun ek rang
        // karne se gunmetal/silver design mit jata tha aur gun local
        // plastic jaisi lagti thi (29 Dec 2026 graphics check).
        var dark = new Color(0.07f, 0.09f, 0.13f);
        var silver = new Color(0.62f, 0.68f, 0.76f);
        for (int i = 0; i < renderers.Length; i++)
        {
            string part = renderers[i].gameObject.name;
            if (part == "MuzzleFlash") continue;
            Material mat = renderers[i].material;
            if (part == "EnergyCore" || part == "EnergyCoreL" ||
                part == "SightDot" || part == "AccentStripe" ||
                part == "GripAccent")
            {
                mat.color = colour;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", colour * 1.6f);
                }
            }
            else if (part == "TopRail" || part == "Barrel" || part == "Magazine")
                mat.color = silver;
            else
                mat.color = dark;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.85f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.55f);
        }
    }

    public void ApplyCrosshairScale()
    {
        if (crosshairGo == null) return;
        float scale = 0.75f + GameSettings.Sensitivity * 0.25f;
        crosshairGo.transform.localScale = Vector3.one * scale;
    }

    // ------------------------------------------------------------------
    // Daily reward popup (menu par, ek baar per session)
    // ------------------------------------------------------------------
    /// <summary>Daily badge sirf tab dikhe jab reward claim baaki ho.</summary>
    public void RefreshDailyBadge()
    {
        if (dailyBadge == null) return;
        bool available = EconomyStore.DailyRewardAvailable &&
            (shareRow == null || !shareRow.activeSelf);
        dailyBadge.SetActive(available);
        if (available && dailyBadgeLabel != null)
            dailyBadgeLabel.text = "DAILY +" + EconomyStore.NextDailyReward;
    }
}
