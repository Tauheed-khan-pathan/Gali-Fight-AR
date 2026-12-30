using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// MatchDirector UI — mode select screen, leaderboard, pause menu,
/// HUD chip/announcement, low-health heartbeat vignette aur respawn
/// shield bubble. Sab runtime par existing Canvas me banta hai
/// (FeatureUi se), SceneBuilder ko chhedna nahi padta. Layout existing
/// HUD/menu se takrata nahi: MODES/RANKS menu ke baayein kinare,
/// pause button HUD ke upar-daayein (K/D ke neeche), mode chip timer
/// ke neeche, announcement crosshair ke upar.
/// </summary>
public partial class MatchDirector
{
    private Transform canvasRoot;
    private GameObject menuPanelGo;
    private GameObject hudPanelGo;

    private GameObject menuRoot;
    private GameObject hudRoot;
    private TMP_Text modeChipText;
    private TMP_Text effectChipText;
    private TMP_Text announcementText;
    private TMP_Text announcementSubText;
    private float announcementHideAt = -1f;
    private Image[] pulseEdges;
    private float effectChipNextRefresh;

    private GameObject panelRoot;
    private Transform panelContent;
    private TMP_Text panelTitle;
    private Image panelTitleIcon;
    private Button panelCloseButton;
    private System.Action panelCloseAction;

    private float heartbeatPhase;
    private int lastBeatIndex = -1;
    private GameObject shieldBubble;
    private Material shieldBubbleMaterial;

    private bool IsPanelOpen => panelRoot != null && panelRoot.activeSelf;

    private bool BuildDirectorUi()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return false;
        canvasRoot = canvas.transform;

        if (FeatureUi.Font == null)
        {
            var anyText = FindFirstObjectByType<TMP_Text>();
            if (anyText != null && anyText.font != null)
                FeatureUi.Font = anyText.font;
        }

        Transform menuT = canvasRoot.Find("MenuPanel");
        Transform hudT = canvasRoot.Find("HudPanel");
        menuPanelGo = menuT != null ? menuT.gameObject : null;
        hudPanelGo = hudT != null ? hudT.gameObject : null;

        BuildMenuButtons();
        BuildHudExtras();
        BuildPanelRoot();
        BuildShieldBubble();
        return true;
    }

    private void SyncDirectorVisibility()
    {
        bool menuVisible = menuPanelGo != null && menuPanelGo.activeSelf;
        bool hudVisible = hudPanelGo != null && hudPanelGo.activeSelf;
        // FeatureHub ka panel (tutorial waghera) khula ho to MODES/RANKS
        // uske upar nahi dikhne chahiye (pehle APK me overlap yahi tha)
        if (canvasRoot != null)
        {
            Transform featurePanel = canvasRoot.Find("FeaturePanel");
            if (featurePanel != null && featurePanel.gameObject.activeSelf)
                menuVisible = false;
        }
        if (menuRoot != null && menuRoot.activeSelf != menuVisible)
            menuRoot.SetActive(menuVisible);
        if (hudRoot != null && hudRoot.activeSelf != hudVisible)
            hudRoot.SetActive(hudVisible);
    }

    // ------------------------------------------------------------------
    // Menu buttons (baayein kinara — FeatureHub ke daayein column ka saathi)
    // ------------------------------------------------------------------

    private void BuildMenuButtons()
    {
        menuRoot = new GameObject("DirectorMenuRoot", typeof(RectTransform));
        menuRoot.transform.SetParent(canvasRoot, false);
        FeatureUi.Stretch(menuRoot);

        // Bottom nav ke theek upar do bade card-button: mode chuno / ranks
        var modesBtn = FeatureUi.Button(menuRoot.transform, "ModesButton",
            "GAME MODES", new Vector2(0.265f, 0.125f), FeatureUi.FightRed,
            new Vector2(500f, 105f), 40f);
        modesBtn.onClick.AddListener(OpenModesPanel);

        var ranksBtn = FeatureUi.Button(menuRoot.transform, "RanksButton",
            "RANKS", new Vector2(0.735f, 0.125f), FeatureUi.ButtonDark,
            new Vector2(500f, 105f), 40f);
        ranksBtn.onClick.AddListener(OpenLeaderboardPanel);
    }

    // ------------------------------------------------------------------
    // HUD extras
    // ------------------------------------------------------------------

    private void BuildHudExtras()
    {
        hudRoot = new GameObject("DirectorHudRoot", typeof(RectTransform));
        hudRoot.transform.SetParent(canvasRoot, false);
        FeatureUi.Stretch(hudRoot);
        var rootImage = hudRoot.AddComponent<Image>();
        rootImage.color = Color.clear;
        rootImage.raycastTarget = false;

        // Low-health heartbeat vignette (FeatureHub wale se gehra laal)
        pulseEdges = new Image[4];
        var edgeColour = new Color(0.65f, 0.02f, 0.05f, 0f);
        pulseEdges[0] = FeatureUi.Box(hudRoot.transform, "PulseTop",
            new Vector2(0.5f, 0.97f), new Vector2(1920f, 90f), edgeColour);
        pulseEdges[1] = FeatureUi.Box(hudRoot.transform, "PulseBottom",
            new Vector2(0.5f, 0.03f), new Vector2(1920f, 90f), edgeColour);
        pulseEdges[2] = FeatureUi.Box(hudRoot.transform, "PulseLeft",
            new Vector2(0.035f, 0.5f), new Vector2(100f, 1920f), edgeColour);
        pulseEdges[3] = FeatureUi.Box(hudRoot.transform, "PulseRight",
            new Vector2(0.965f, 0.5f), new Vector2(100f, 1920f), edgeColour);

        // Neeche-beech me: upar timer/kill-feed/toast se takraav nahi
        modeChipText = FeatureUi.Text(hudRoot.transform, "ModeChip", "",
            34f, new Vector2(0.5f, 0.87f), new Vector2(760f, 56f),
            FontStyles.Bold, FeatureUi.NeonCyan);

        effectChipText = FeatureUi.Text(hudRoot.transform, "EffectChip", "",
            40f, new Vector2(0.5f, 0.585f), new Vector2(700f, 65f),
            FontStyles.Bold, FeatureUi.Gold);
        effectChipText.gameObject.SetActive(false);

        announcementText = FeatureUi.Text(hudRoot.transform, "Announcement", "",
            84f, new Vector2(0.5f, 0.72f), new Vector2(980f, 135f),
            FontStyles.Bold, FeatureUi.Gold);
        announcementText.gameObject.SetActive(false);
        announcementSubText = FeatureUi.Text(hudRoot.transform, "AnnouncementSub", "",
            42f, new Vector2(0.5f, 0.645f), new Vector2(950f, 70f),
            FontStyles.Bold, Color.white);
        announcementSubText.gameObject.SetActive(false);

        var pauseBtn = FeatureUi.Button(hudRoot.transform, "PauseButton",
            "", new Vector2(0.938f, 0.935f), FeatureUi.ButtonDark,
            new Vector2(104f, 88f), 40f);
        FeatureUi.Icon(pauseBtn.transform, "pause", new Vector2(0.5f, 0.5f),
            52f, Color.white);
        pauseBtn.onClick.AddListener(OpenPause);

        hudRoot.SetActive(false);
    }

    private void RefreshModeChip()
    {
        if (modeChipText == null) return;
        GameModeCatalog.ModeDef def = GameModeCatalog.Modes[(int)effectiveMode];
        if (!matchActive)
        {
            modeChipText.text = GameModeCatalog.SelectedDef.Name;
            return;
        }

        switch (effectiveMode)
        {
            case GaliMode.TeamBattle:
                modeChipText.text = "YOUR TEAM " + teamKills[myTeamIndex] +
                    " - " + teamKills[1 - myTeamIndex] + " RIVAL TEAM" +
                    "  •  First to " + def.KillTarget;
                break;
            case GaliMode.Duel:
                modeChipText.text = "DUEL  •  You " + myKills +
                    " - " + opponentKills + " Rival  •  First to " + def.KillTarget;
                break;
            case GaliMode.BotPractice:
                modeChipText.text = "WAVE " + squad.Wave +
                    "  •  Drones left " + squad.AliveEnemyCount;
                break;
            default:
                modeChipText.text = soloBots
                    ? "FREE FOR ALL  •  You " + MyScore() +
                      "  •  Best drone " + BestBotScore()
                    : "FREE FOR ALL  •  First to " + def.ScoreLimit;
                break;
        }
    }

    private int BestBotScore()
    {
        int best = 0;
        for (int i = 0; i < BotSquad.MaxBots; i++)
            if (BotOpponent.TryGetByActor(BotSquad.ActorBase + i, out BotOpponent bot) &&
                bot.gameObject.activeSelf && bot.Kills * 100 > best)
                best = bot.Kills * 100;
        return best;
    }

    // ------------------------------------------------------------------
    // Announcement (streak / first blood / countdown / wave)
    // ------------------------------------------------------------------

    private void ShowAnnouncement(string title, string sub, float seconds)
    {
        if (announcementText == null) return;
        announcementText.text = title;
        announcementText.gameObject.SetActive(true);
        announcementText.transform.SetAsLastSibling();
        if (announcementSubText != null)
        {
            announcementSubText.text = sub ?? "";
            announcementSubText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            announcementSubText.transform.SetAsLastSibling();
        }
        // Pause me timeScale 0 hai, isliye unscaled time
        announcementHideAt = Time.unscaledTime + seconds;
    }

    private void HideAnnouncement()
    {
        announcementHideAt = -1f;
        if (announcementText != null) announcementText.gameObject.SetActive(false);
        if (announcementSubText != null) announcementSubText.gameObject.SetActive(false);
    }

    private void UpdateAnnouncement()
    {
        if (announcementHideAt >= 0f && Time.unscaledTime >= announcementHideAt)
            HideAnnouncement();
    }

    // ------------------------------------------------------------------
    // Effect chip (rapid fire countdown)
    // ------------------------------------------------------------------

    private void UpdateEffectChip()
    {
        if (Time.unscaledTime < effectChipNextRefresh) return;
        effectChipNextRefresh = Time.unscaledTime + 0.25f;
        RefreshEffectChip(force: false);
    }

    private void RefreshEffectChip(bool force)
    {
        if (effectChipText == null) return;
        float rapid = 0f;
        PlayerHealth local = PlayerRegistry.Local;
        if (local != null)
        {
            var gun = local.GetComponent<ShootingController>();
            if (gun != null) rapid = gun.RapidFireRemaining;
        }
        bool show = matchActive && rapid > 0f;
        if (effectChipText.gameObject.activeSelf != show)
            effectChipText.gameObject.SetActive(show);
        if (show)
            effectChipText.text = "RAPID FIRE " + Mathf.CeilToInt(rapid) + "s";
    }

    // ------------------------------------------------------------------
    // Low-health heartbeat + respawn shield bubble
    // ------------------------------------------------------------------

    private void BuildShieldBubble()
    {
        shieldBubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shieldBubble.name = "RespawnShieldBubble";
        // Negative X scale: gole ki andar wali satah dikhegi (camera
        // andar hai), warna backface culling se kuch nahi dikhega.
        shieldBubble.transform.localScale = new Vector3(-1.5f, 1.5f, 1.5f);
        Destroy(shieldBubble.GetComponent<Collider>());
        // Standard material pardarshi karke (SceneBuilder wala hi tareeka;
        // Sprites/Default build me strip ho sakta hai)
        shieldBubbleMaterial = FeatureUi.WorldMaterial(
            new Color(0.15f, 0.85f, 1f, 0.15f));
        Material mat = shieldBubbleMaterial;
        if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", 0);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        var renderer = shieldBubble.GetComponent<MeshRenderer>();
        renderer.material = shieldBubbleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        shieldBubble.SetActive(false);
    }

    private void UpdateLowHealthAndShield()
    {
        PlayerHealth local = PlayerRegistry.Local;
        bool alive = local != null && local.IsAlive;

        // --- Heartbeat vignette ---
        float alpha = 0f;
        if (matchActive && !paused && alive && local.MaxHealth > 0)
        {
            float fraction = (float)local.CurrentHealth / local.MaxHealth;
            if (fraction < 0.35f)
            {
                if (GameSettings.HideFlashes)
                {
                    // Chamkana band — halka sthir kinara, awaaz phir bhi
                    alpha = 0.14f;
                    heartbeatPhase += Time.unscaledDeltaTime * 1.2f;
                }
                else
                {
                    float rate = Mathf.Lerp(1.9f, 1.05f, fraction / 0.35f);
                    heartbeatPhase += Time.unscaledDeltaTime * rate;
                    float beat = heartbeatPhase - Mathf.Floor(heartbeatPhase);
                    float thump = 1f - beat;
                    alpha = 0.14f + 0.34f * thump * thump;
                }
                int beatIndex = Mathf.FloorToInt(heartbeatPhase);
                if (beatIndex != lastBeatIndex)
                {
                    lastBeatIndex = beatIndex;
                    GameSounds.PlayHeartbeat();
                }
            }
        }
        if (pulseEdges != null)
        {
            for (int i = 0; i < pulseEdges.Length; i++)
            {
                Color c = pulseEdges[i].color;
                if (Mathf.Abs(c.a - alpha) > 0.01f)
                {
                    c.a = alpha;
                    pulseEdges[i].color = c;
                }
            }
        }

        // --- Shield bubble (respawn protection + shield power-up) ---
        // Shield ka gola band (Tauheed 30 Dec 2026: circle/ball
        // cheezein hatao) — protection logic chalti rahegi,
        // sirf gola nahi dikhega.
        bool shieldOn = false;
        if (shieldBubble != null && shieldBubble.activeSelf != shieldOn)
            shieldBubble.SetActive(shieldOn);
        if (shieldOn)
        {
            shieldBubble.transform.position = Camera.main.transform.position;
            float remaining = local.SpawnProtectionRemaining;
            float bubbleAlpha = GameSettings.HideFlashes
                ? 0.10f
                : 0.13f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f);
            if (remaining < 0.6f)
                bubbleAlpha *= remaining / 0.6f; // khatam hone par ghul jao
            Color c = shieldBubbleMaterial.color;
            c.a = Mathf.Max(0f, bubbleAlpha);
            shieldBubbleMaterial.color = c;
        }
    }

    // ------------------------------------------------------------------
    // Shared panel (modes / leaderboard / pause / pause-settings)
    // ------------------------------------------------------------------

    private void BuildPanelRoot()
    {
        panelRoot = FeatureUi.Panel(canvasRoot, "DirectorPanel", FeatureUi.Charcoal);
        FeatureUi.PanelPhotoBackground(panelRoot.transform);
        FeatureUi.PanelDecor(panelRoot.transform);
        panelTitleIcon = FeatureUi.Icon(panelRoot.transform, "modes",
            new Vector2(0.345f, 0.935f), 58f, FeatureUi.NeonCyanExact);
        panelTitle = FeatureUi.Text(panelRoot.transform, "DirectorPanelTitle", "",
            58f, new Vector2(0.60f, 0.935f), new Vector2(860f, 90f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        panelTitle.textWrappingMode = TextWrappingModes.NoWrap;

        var contentGo = new GameObject("DirectorPanelContent", typeof(RectTransform));
        contentGo.transform.SetParent(panelRoot.transform, false);
        FeatureUi.Stretch(contentGo);
        panelContent = contentGo.transform;

        // CLOSE upar-daayein — neeche beech me landscape me screen se
        // bahar jata tha aur dusre buttons se takrata tha
        panelCloseButton = FeatureUi.Button(panelRoot.transform, "DirectorPanelClose",
            "CLOSE", new Vector2(0.925f, 0.935f), FeatureUi.NeonRed,
            new Vector2(240f, 88f), 38f);
        FeatureUi.ButtonIcon(panelCloseButton, "close", Color.white, 42f);
        panelCloseButton.onClick.AddListener(() =>
        {
            System.Action action = panelCloseAction;
            if (action != null) action();
            else ClosePanel();
        });
        panelRoot.SetActive(false);
    }

    private Transform OpenPanel(string title, string closeLabel,
        System.Action closeAction, string icon = "modes")
    {
        panelTitle.text = title;
        if (panelTitleIcon != null)
            panelTitleIcon.sprite = FeatureUi.LoadIcon(icon);
        for (int i = panelContent.childCount - 1; i >= 0; i--)
            Destroy(panelContent.GetChild(i).gameObject);
        FeatureUi.SetButtonLabel(panelCloseButton, closeLabel);
        Transform closeIconT = panelCloseButton.transform.Find("Icon_close");
        if (closeIconT != null)
        {
            var closeIcon = closeIconT.GetComponent<Image>();
            if (closeIcon != null)
                closeIcon.sprite = FeatureUi.LoadIcon(
                    closeLabel == "RESUME" ? "play" :
                    closeLabel == "BACK" ? "chevron" : "close");
            closeIconT.localScale = closeLabel == "BACK"
                ? new Vector3(-1f, 1f, 1f) : Vector3.one;
        }
        panelCloseAction = closeAction;
        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();
        return panelContent;
    }

    private void ClosePanel()
    {
        panelCloseAction = null;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private TMP_Text PanelText(Transform parent, string text, float y,
        float fontSize = 42f, Color? color = null,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        float height = 90f)
    {
        return FeatureUi.Text(parent, "Text", text, fontSize,
            new Vector2(0.5f, y), new Vector2(1400f, height),
            FontStyles.Normal, color, alignment);
    }

    // ------------------------------------------------------------------
    // Mode select screen
    // ------------------------------------------------------------------

    private void OpenModesPanel()
    {
        Transform c = OpenPanel("GAME MODES", "CLOSE", null, "modes");
        GaliMode selected = GameModeCatalog.Selected;
        string[] modeIcons = { "users", "shield", "crosshair", "practice" };

        for (int i = 0; i < GameModeCatalog.Modes.Length; i++)
        {
            GameModeCatalog.ModeDef def = GameModeCatalog.Modes[i];
            GaliMode mode = def.Mode;
            bool isSelected = mode == selected;
            float y = 0.795f - i * 0.125f; // card 116 uncha, gap ~19
            var card = FeatureUi.Button(c, "ModeCard" + i, "",
                new Vector2(0.5f, y),
                isSelected ? new Color(0.30f, 0.02f, 0.05f, 0.95f)
                           : FeatureUi.CardFill,
                new Vector2(1420f, 116f), 34f);
            var outline = card.gameObject.GetComponent<Outline>();
            if (outline == null) outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = isSelected ? FeatureUi.NeonRed
                                             : FeatureUi.NeonCyanExact;
            outline.effectDistance = new Vector2(2f, -2f);
            // Badge/icon/naam card ke CHILD hain — chaudi screen par
            // screen-anchor se ye card ke kinare se bahar nikal
            // jaate the (30 Dec 2026 screenshot)
            Transform cardT = card.transform;
            var badge = FeatureUi.Box(cardT, "ModeBadge" + i,
                new Vector2(0.061f, 0.5f), new Vector2(88f, 88f),
                isSelected ? FeatureUi.NeonRed : FeatureUi.ButtonDark);
            FeatureUi.StyleImage(badge, true);
            FeatureUi.Icon(cardT, modeIcons[i], new Vector2(0.061f, 0.5f), 58f,
                isSelected ? Color.white : FeatureUi.NeonCyanExact);
            var modeName = FeatureUi.Text(cardT, "ModeName" + i, def.Name, 44f,
                new Vector2(0.46f, 0.72f), new Vector2(900f, 58f),
                FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            modeName.textWrappingMode = TextWrappingModes.NoWrap;
            FeatureUi.Text(cardT, "ModeBlurb" + i, def.Blurb, 30f,
                new Vector2(0.46f, 0.26f), new Vector2(900f, 46f),
                FontStyles.Normal, FeatureUi.MutedText, TextAlignmentOptions.Left);
            if (isSelected)
                FeatureUi.Icon(cardT, "check", new Vector2(0.946f, 0.5f), 56f,
                    FeatureUi.NeonRed);
            card.onClick.AddListener(() =>
            {
                GameModeCatalog.Select(mode);
                ApplySelectedConfig();
                RefreshModeChip();
                OpenModesPanel(); // fresh highlight ke saath dobara banao
            });
        }

        FeatureUi.SectionHeader(c, "BOT DIFFICULTY (SOLO PLAY)", "stats",
            new Vector2(0.5f, 0.285f), FeatureUi.NeonAmber, 1420f);
        string[] difficultyNames = { "EASY", "NORMAL", "HARD" };
        for (int i = 0; i < 3; i++)
        {
            int level = i;
            var btn = FeatureUi.Button(c, "Difficulty" + i, difficultyNames[i],
                new Vector2(0.5f + (i - 1) * 0.175f, 0.222f),
                (int)GameModeCatalog.Difficulty == i
                    ? FeatureUi.NeonRed : FeatureUi.ButtonDark,
                new Vector2(300f, 88f), 38f);
            btn.onClick.AddListener(() =>
            {
                GameModeCatalog.SetDifficulty((BotDifficulty)level);
                OpenModesPanel();
            });
        }

        var playBtn = FeatureUi.Button(c, "PlayModeButton",
            "PLAY: " + GameModeCatalog.SelectedDef.Name,
            new Vector2(0.5f, 0.135f), FeatureUi.Success,
            new Vector2(760f, 104f), 40f);
        FeatureUi.ButtonIcon(playBtn, "play", Color.white, 52f);
        playBtn.onClick.AddListener(PlaySelectedMode);
    }

    // ------------------------------------------------------------------
    // Local leaderboard screen
    // ------------------------------------------------------------------

    private void OpenLeaderboardPanel()
    {
        Transform c = OpenPanel("LEADERBOARD", "CLOSE", null, "trophy");

        // Upar summary strip
        var lbSummary = FeatureUi.Card(c, "LbSummary", new Vector2(0.5f, 0.805f),
            new Vector2(1420f, 88f), FeatureUi.NeonAmber);
        FeatureUi.Icon(lbSummary.transform, "trophy", new Vector2(0.061f, 0.5f), 58f,
            FeatureUi.NeonAmber);
        FeatureUi.Text(lbSummary.transform, "LbSummaryText",
            ProgressionStore.RankName + "  •  " + ProgressionStore.Xp + " XP" +
            (ProgressionStore.XpToNextRank > 0
                ? "  •  " + ProgressionStore.XpToNextRank + " XP to next rank" : "  •  Top rank") +
            "  •  Best kills " + LeaderboardStore.BestKills,
            36f, new Vector2(0.554f, 0.5f), new Vector2(1180f, 62f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);

        if (LeaderboardStore.Count == 0)
        {
            FeatureUi.Icon(c, "gamepad", new Vector2(0.5f, 0.60f), 110f,
                FeatureUi.NeonCyanExact);
            PanelText(c, "No matches yet.", 0.50f, 48f, Color.white);
            PanelText(c, "Play a mode and your best scores will show here.",
                0.44f, 36f, FeatureUi.MutedText);
        }
        else
        {
            // Har entry apni card row — 8 tak, gap saaf, katna nahi
            for (int i = 0; i < LeaderboardStore.Count; i++)
            {
                LeaderboardStore.Entry entry = LeaderboardStore.Get(i);
                float y = 0.71f - i * 0.076f;
                bool top = i == 0;
                var lbRow = FeatureUi.Card(c, "LbRow" + i, new Vector2(0.5f, y),
                    new Vector2(1420f, 70f),
                    top ? FeatureUi.NeonAmber : FeatureUi.Gunmetal);
                Transform rowT = lbRow.transform;
                FeatureUi.Icon(rowT, top ? "trophy" : "star",
                    new Vector2(0.061f, 0.5f), 46f,
                    top ? FeatureUi.NeonAmber : FeatureUi.MutedText);
                var rank = FeatureUi.Text(rowT, "LbRank" + i, "#" + (i + 1), 40f,
                    new Vector2(0.155f, 0.5f), new Vector2(110f, 56f),
                    FontStyles.Bold, top ? FeatureUi.NeonAmber : Color.white,
                    TextAlignmentOptions.Left);
                rank.textWrappingMode = TextWrappingModes.NoWrap;
                string detail = entry.Score + " pts   •   " + entry.Kills + " kills";
                if (entry.Wave > 0) detail += "   •   Wave " + entry.Wave;
                var detailT = FeatureUi.Text(rowT, "LbDetail" + i, detail, 38f,
                    new Vector2(0.527f, 0.5f), new Vector2(760f, 56f),
                    FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
                detailT.textWrappingMode = TextWrappingModes.NoWrap;
                var modeT = FeatureUi.Text(rowT, "LbMode" + i, entry.Mode, 32f,
                    new Vector2(0.906f, 0.5f), new Vector2(420f, 52f),
                    FontStyles.Normal, FeatureUi.MutedText,
                    TextAlignmentOptions.Right);
                modeT.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        PanelText(c, "This list lives on your phone only.",
            0.105f, 32f, FeatureUi.MutedText);
    }

    // ------------------------------------------------------------------
    // Pause menu + pause settings
    // ------------------------------------------------------------------

    private void BuildPausePanel()
    {
        Transform c = OpenPanel("PAUSED", "RESUME", ResumeFromPause, "pause");
        GameModeCatalog.ModeDef def = GameModeCatalog.Modes[(int)effectiveMode];
        FeatureUi.Card(c, "PauseCard", new Vector2(0.5f, 0.50f),
            new Vector2(900f, 680f), FeatureUi.NeonCyanExact);
        FeatureUi.Icon(c, "modes", new Vector2(0.5f, 0.755f), 64f,
            FeatureUi.NeonCyanExact);
        var modeT = FeatureUi.Text(c, "PauseMode", def.Name, 46f,
            new Vector2(0.5f, 0.69f), new Vector2(820f, 62f),
            FontStyles.Bold, Color.white);
        modeT.textWrappingMode = TextWrappingModes.NoWrap;
        FeatureUi.Text(c, "PauseObjective", def.Objective, 32f,
            new Vector2(0.5f, 0.635f), new Vector2(820f, 52f),
            FontStyles.Normal, FeatureUi.MutedText);

        var resumeBtn = FeatureUi.Button(c, "ResumeButton", "RESUME",
            new Vector2(0.5f, 0.54f), FeatureUi.NeonRed,
            new Vector2(640f, 104f), 46f);
        FeatureUi.ButtonIcon(resumeBtn, "play", Color.white, 52f);
        resumeBtn.onClick.AddListener(ResumeFromPause);

        var settingsBtn = FeatureUi.Button(c, "PauseSettingsButton", "SETTINGS",
            new Vector2(0.5f, 0.425f), FeatureUi.ButtonDark,
            new Vector2(640f, 104f), 46f);
        FeatureUi.ButtonIcon(settingsBtn, "settings", FeatureUi.NeonCyanExact, 52f);
        settingsBtn.onClick.AddListener(BuildPauseSettings);

        var quitBtn = FeatureUi.Button(c, "QuitButton", "QUIT TO MENU",
            new Vector2(0.5f, 0.31f), FeatureUi.ButtonDark,
            new Vector2(640f, 104f), 46f);
        FeatureUi.ButtonIcon(quitBtn, "exit", FeatureUi.NeonRed, 52f);
        quitBtn.onClick.AddListener(QuitToMenu);

        bool solo = RoomManager.Instance == null ||
                    RoomManager.Instance.PlayerCount <= 1;
        PanelText(c, solo
                ? "Game is paused. Take your time."
                : "Multiplayer match keeps running while you are here.",
            0.225f, 34f, FeatureUi.MutedText);
    }

    private void BuildPauseSettings()
    {
        Transform c = OpenPanel("SETTINGS", "BACK", BuildPausePanel, "settings");

        FeatureUi.Card(c, "PauseSettingsCard", new Vector2(0.5f, 0.55f),
            new Vector2(980f, 620f), FeatureUi.NeonCyanExact);
        FeatureUi.SectionHeader(c, "AUDIO", "play",
            new Vector2(0.5f, 0.795f), FeatureUi.NeonCyanExact, 820f);
        var volume = FeatureUi.Slider(c, "PauseVolumeSlider",
            new Vector2(0.5f, 0.725f), new Vector2(820f, 56f),
            0f, 1f, GameSettings.Volume);
        volume.onValueChanged.AddListener(v => GameSettings.SetVolume(v));

        var hapticsBtn = FeatureUi.Button(c, "PauseHapticsButton",
            "Haptics: " + (GameSettings.HapticsEnabled ? "ON" : "OFF"),
            new Vector2(0.5f, 0.615f), FeatureUi.ButtonDark,
            new Vector2(820f, 96f), 42f);
        FeatureUi.ButtonIcon(hapticsBtn, "shield", FeatureUi.NeonCyanExact);
        hapticsBtn.onClick.AddListener(() =>
        {
            GameSettings.SetHaptics(!GameSettings.HapticsEnabled);
            FeatureUi.SetButtonLabel(hapticsBtn,
                "Haptics: " + (GameSettings.HapticsEnabled ? "ON" : "OFF"));
        });

        var flashesBtn = FeatureUi.Button(c, "PauseFlashesButton",
            "Hide flashes: " + (GameSettings.HideFlashes ? "ON" : "OFF"),
            new Vector2(0.5f, 0.50f), FeatureUi.ButtonDark,
            new Vector2(820f, 96f), 42f);
        FeatureUi.ButtonIcon(flashesBtn, "star", FeatureUi.NeonAmber);
        flashesBtn.onClick.AddListener(() =>
        {
            GameSettings.SetHideFlashes(!GameSettings.HideFlashes);
            FeatureUi.SetButtonLabel(flashesBtn,
                "Hide flashes: " + (GameSettings.HideFlashes ? "ON" : "OFF"));
        });

        var backBtn = FeatureUi.Button(c, "PauseSettingsBack", "BACK TO PAUSE",
            new Vector2(0.5f, 0.385f), FeatureUi.NeonRed,
            new Vector2(820f, 100f), 44f);
        FeatureUi.ButtonIcon(backBtn, "pause", Color.white, 50f);
        backBtn.onClick.AddListener(BuildPausePanel);
    }
}
