using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureHub panels — Settings, Profile, Weapons, Shop, Stats,
/// Tutorial/Play Safe, Daily reward. Ek hi overlay panel hai, har
/// open par content dobara banta hai (fresh coins/unlocks dikhte hain).
/// Sab local PlayerPrefs stores par chalta hai, network bilkul nahi.
/// </summary>
public partial class FeatureHub
{
    private GameObject panelRoot;
    private Transform panelContent;
    private TMP_Text panelTitle;

    // Profile panel ke temp choices (save dabane par hi pakke hote hain)
    private int tempAvatarIndex;
    private int tempTeamIndex;
    private string tempCallsign = "";

    private int tutorialCardIndex;

    private void BuildPanelsRoot()
    {
        panelRoot = FeatureUi.Panel(canvasRoot, "FeaturePanel", FeatureUi.Charcoal);
        FeatureUi.PanelDecor(panelRoot.transform);
        panelTitle = FeatureUi.Text(panelRoot.transform, "PanelTitle", "",
            68f, new Vector2(0.5f, 0.93f), new Vector2(950f, 110f),
            FontStyles.Bold, FeatureUi.NeonCyan);

        var contentGo = new GameObject("PanelContent", typeof(RectTransform));
        contentGo.transform.SetParent(panelRoot.transform, false);
        FeatureUi.Stretch(contentGo);
        panelContent = contentGo.transform;

        // CLOSE upar-daayein kone me — neeche beech me tha to tutorial ke
        // NEXT/BACK se takrata tha aur landscape me aadha screen se bahar
        // chala jata tha (28 Dec 2026 screenshot)
        var closeBtn = FeatureUi.Button(panelRoot.transform, "PanelCloseButton",
            "CLOSE", new Vector2(0.925f, 0.93f), FeatureUi.FightRed,
            new Vector2(250f, 100f), 40f);
        FeatureUi.Icon(closeBtn.transform, "close", new Vector2(0.16f, 0.5f),
            42f, Color.white);
        var closeLabel = closeBtn.GetComponentInChildren<TMP_Text>();
        if (closeLabel != null)
            FeatureUi.Place(closeLabel.gameObject, new Vector2(0.60f, 0.5f),
                new Vector2(180f, 64f));
        closeBtn.onClick.AddListener(ClosePanel);

        panelRoot.SetActive(false);
    }

    /// <summary>Panel kholo, purana content saaf karke naya banane do.</summary>
    private Transform OpenPanel(string title)
    {
        panelTitle.text = title;
        for (int i = panelContent.childCount - 1; i >= 0; i--)
            Destroy(panelContent.GetChild(i).gameObject);
        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling(); // sabse upar
        return panelContent;
    }

    private void ClosePanel()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        RefreshMenuChips();
    }

    private TMP_Text PanelText(Transform parent, string text, float y,
        float fontSize = 42f, Color? color = null,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        return FeatureUi.Text(parent, "Text", text, fontSize,
            new Vector2(0.5f, y), new Vector2(950f, 90f),
            FontStyles.Normal, color, alignment);
    }

    // ------------------------------------------------------------------
    // Settings: volume, sensitivity, haptics, hide flashes, quality
    // ------------------------------------------------------------------
    private void OpenSettings()
    {
        Transform c = OpenPanel("SETTINGS");

        PanelText(c, "AUDIO", 0.875f, 34f, FeatureUi.TacticalOrange);
        PanelText(c, "Volume", 0.845f);
        var volume = FeatureUi.Slider(c, "VolumeSlider",
            new Vector2(0.5f, 0.79f), new Vector2(760f, 60f),
            0f, 1f, GameSettings.Volume);
        volume.onValueChanged.AddListener(v => GameSettings.SetVolume(v));

        PanelText(c, "CONTROLS", 0.735f, 34f, FeatureUi.TacticalOrange);
        PanelText(c, "Aim sensitivity", 0.71f);
        var sensitivity = FeatureUi.Slider(c, "SensitivitySlider",
            new Vector2(0.5f, 0.655f), new Vector2(760f, 60f),
            0.5f, 2f, GameSettings.Sensitivity);
        sensitivity.onValueChanged.AddListener(v =>
        {
            GameSettings.SetSensitivity(v);
            ApplyCrosshairScale();
        });

        var hapticsBtn = FeatureUi.Button(c, "HapticsButton",
            "Haptics: " + (GameSettings.HapticsEnabled ? "ON" : "OFF"),
            new Vector2(0.5f, 0.56f), FeatureUi.ButtonDark, new Vector2(620f, 105f), 42f);
        hapticsBtn.onClick.AddListener(() =>
        {
            GameSettings.SetHaptics(!GameSettings.HapticsEnabled);
            FeatureUi.SetButtonLabel(hapticsBtn,
                "Haptics: " + (GameSettings.HapticsEnabled ? "ON" : "OFF"));
            if (GameSettings.HapticsEnabled) Handheld.Vibrate();
        });

        var flashesBtn = FeatureUi.Button(c, "FlashesButton",
            "Hide flashes: " + (GameSettings.HideFlashes ? "ON" : "OFF"),
            new Vector2(0.5f, 0.475f), FeatureUi.ButtonDark, new Vector2(620f, 105f), 42f);
        flashesBtn.onClick.AddListener(() =>
        {
            GameSettings.SetHideFlashes(!GameSettings.HideFlashes);
            FeatureUi.SetButtonLabel(flashesBtn,
                "Hide flashes: " + (GameSettings.HideFlashes ? "ON" : "OFF"));
        });

        PanelText(c, "DISPLAY", 0.425f, 34f, FeatureUi.TacticalOrange);
        PanelText(c, "Graphics quality", 0.395f);
        string[] qualityNames = { "LOW", "MEDIUM", "HIGH" };
        var qualityButtons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            int level = i;
            qualityButtons[i] = FeatureUi.Button(c, "Quality" + i, qualityNames[i],
                new Vector2(0.22f + i * 0.28f, 0.325f),
                GameSettings.Quality == i ? FeatureUi.FightRed : FeatureUi.ButtonDark,
                new Vector2(280f, 105f), 40f);
            qualityButtons[i].onClick.AddListener(() =>
            {
                GameSettings.SetQuality(level);
                for (int j = 0; j < 3; j++)
                    qualityButtons[j].GetComponent<Image>().color =
                        j == level ? FeatureUi.FightRed : FeatureUi.ButtonDark;
            });
        }

        PanelText(c, "Settings save automatically on this phone.",
            0.22f, 36f, new Color(0.75f, 0.75f, 0.8f));
    }

    // ------------------------------------------------------------------
    // Profile: callsign, avatar colour, team colour
    // ------------------------------------------------------------------
    private void OpenProfile()
    {
        tempAvatarIndex = PlayerProfileStore.AvatarColorIndex;
        tempTeamIndex = PlayerProfileStore.TeamColorIndex;
        tempCallsign = PlayerProfileStore.Callsign;
        BuildProfilePanel();
    }

    private void BuildProfilePanel()
    {
        Transform c = OpenPanel("PROFILE");

        PanelText(c, "Your callsign (name in match)", 0.855f);
        var nameInput = FeatureUi.Input(c, "CallsignInput", "Your name",
            new Vector2(0.5f, 0.795f), 16);
        nameInput.text = tempCallsign;
        nameInput.onValueChanged.AddListener(v => tempCallsign = v);

        PanelText(c, "Avatar colour", 0.715f);
        BuildColourRow(c, 0.655f, tempAvatarIndex, i =>
        {
            tempAvatarIndex = i;
            BuildProfilePanel();
        });

        PanelText(c, "Team colour", 0.565f);
        BuildColourRow(c, 0.505f, tempTeamIndex, i =>
        {
            tempTeamIndex = i;
            BuildProfilePanel();
        });

        PanelText(c,
            "Avatar: " + PlayerProfileStore.PaletteNames[tempAvatarIndex] +
            "    Team: " + PlayerProfileStore.PaletteNames[tempTeamIndex],
            0.425f, 40f, FeatureUi.NeonCyan);

        var saveBtn = FeatureUi.Button(c, "ProfileSaveButton", "SAVE PROFILE",
            new Vector2(0.5f, 0.33f), FeatureUi.FightRed, new Vector2(560f, 115f), 44f);
        saveBtn.onClick.AddListener(() =>
        {
            PlayerProfileStore.Save(tempCallsign, tempAvatarIndex, tempTeamIndex);
            if (UIManager.Instance != null)
                UIManager.Instance.SetPlayerName(PlayerProfileStore.Callsign);
            RefreshMenuChips();
            ClosePanel();
            ShowToast("Profile saved");
        });

        PanelText(c, "Colours show on your phone. Name shows to everyone in the match.",
            0.23f, 34f, new Color(0.75f, 0.75f, 0.8f));
    }

    private void BuildColourRow(Transform parent, float y, int selectedIndex,
        System.Action<int> onPick)
    {
        for (int i = 0; i < PlayerProfileStore.Palette.Length; i++)
        {
            int index = i;
            var btn = FeatureUi.Button(parent, "Colour" + i,
                i == selectedIndex ? "OK" : "",
                new Vector2(0.14f + i * 0.144f, y),
                PlayerProfileStore.Palette[i], new Vector2(125f, 95f), 36f);
            btn.onClick.AddListener(() => onPick(index));
        }
    }

    // ------------------------------------------------------------------
    // Weapons: 4 variants, stats, buy/select
    // ------------------------------------------------------------------
    private void OpenWeapons()
    {
        Transform c = OpenPanel("WEAPONS");
        PanelText(c, "Coins: " + EconomyStore.Coins, 0.865f, 44f, FeatureUi.Gold);

        for (int i = 0; i < WeaponCatalog.Weapons.Length; i++)
        {
            int index = i;
            WeaponCatalog.WeaponDef w = WeaponCatalog.Weapons[i];
            float y = 0.79f - i * 0.155f;

            FeatureUi.Box(c, "WeaponColour" + i, new Vector2(0.08f, y),
                new Vector2(55f, 150f), w.Colour);
            FeatureUi.Text(c, "WeaponName" + i, w.Name, 48f,
                new Vector2(0.40f, y + 0.048f), new Vector2(560f, 70f),
                FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            FeatureUi.Text(c, "WeaponStats" + i,
                "DMG " + w.Damage + "  •  " + w.FireRate + "/s  •  MAG " + w.Magazine +
                "\n" + w.Blurb,
                34f, new Vector2(0.40f, y + 0.002f), new Vector2(560f, 90f),
                FontStyles.Normal, new Color(0.8f, 0.8f, 0.85f),
                TextAlignmentOptions.Left);

            // Stat bars (asal catalog values, normalized)
            StatBar(c, i, "DMG", w.Damage / 60f, y - 0.045f);
            StatBar(c, i, "RATE", w.FireRate / 12f, y - 0.072f);

            bool unlocked = WeaponCatalog.IsUnlocked(i);
            bool selected = WeaponCatalog.SelectedIndex == i;
            string label = selected ? "SELECTED"
                : unlocked ? "SELECT"
                : w.Cost + " coins";
            var btn = FeatureUi.Button(c, "WeaponButton" + i, label,
                new Vector2(0.845f, y),
                selected ? new Color(0.1f, 0.55f, 0.2f, 0.95f)
                    : unlocked ? FeatureUi.ButtonDark : FeatureUi.FightRed,
                new Vector2(270f, 105f), 38f);
            btn.interactable = !selected;
            btn.onClick.AddListener(() =>
            {
                if (WeaponCatalog.IsUnlocked(index))
                {
                    WeaponCatalog.Select(index);
                    if (boundGun != null) WeaponCatalog.ApplyTo(boundGun);
                    RefreshWeaponChip();
                    ApplyGunColour();
                }
                else if (!WeaponCatalog.TryBuy(index))
                {
                    ShowToast("Not enough coins");
                    return;
                }
                else
                {
                    WeaponCatalog.Select(index);
                    if (boundGun != null) WeaponCatalog.ApplyTo(boundGun);
                    RefreshWeaponChip();
                    ApplyGunColour();
                    CheckAchievementToast();
                }
                OpenWeapons(); // fresh state ke saath dobara banao
            });
        }

        PanelText(c, "Earn coins from kills, wins, daily rewards and practice.",
            0.155f, 34f, new Color(0.75f, 0.75f, 0.8f));
    }

    private static void StatBar(Transform parent, int row, string label,
        float fraction, float y)
    {
        FeatureUi.Text(parent, "StatLabel" + row + label, label, 26f,
            new Vector2(0.16f, y), new Vector2(110f, 40f),
            FontStyles.Bold, FeatureUi.MutedText, TextAlignmentOptions.Left);
        FeatureUi.Box(parent, "StatBg" + row + label, new Vector2(0.33f, y),
            new Vector2(360f, 14f), new Color(0f, 0f, 0f, 0.55f));
        float w = Mathf.Max(8f, 360f * Mathf.Clamp01(fraction));
        FeatureUi.Box(parent, "StatFill" + row + label,
            new Vector2(0.33f - (360f - w) / 2f / 1920f, y),
            new Vector2(w, 14f), FeatureUi.TacticalOrange);
    }

    // ------------------------------------------------------------------
    // Shop: gun skins + daily reward (coins only, no real money)
    // ------------------------------------------------------------------
    private void OpenShop()
    {
        Transform c = OpenPanel("SHOP");
        PanelText(c, "Coins: " + EconomyStore.Coins, 0.865f, 46f, FeatureUi.Gold);

        if (EconomyStore.DailyRewardAvailable)
        {
            var dailyBtn = FeatureUi.Button(c, "DailyClaimButton",
                "DAILY REWARD: +" + EconomyStore.NextDailyReward + " coins",
                new Vector2(0.5f, 0.795f), new Color(0.1f, 0.55f, 0.2f, 0.95f),
                new Vector2(760f, 105f), 40f);
            dailyBtn.onClick.AddListener(() =>
            {
                int got = EconomyStore.ClaimDailyReward();
                if (got > 0) ShowToast("+" + got + " coins (Day " +
                    EconomyStore.Streak + " streak)");
                CheckAchievementToast();
                OpenShop();
            });
        }
        else
        {
            PanelText(c, "Daily reward claimed. Streak: " + EconomyStore.Streak +
                " day(s). Come back tomorrow!",
                0.795f, 36f, new Color(0.75f, 0.9f, 0.75f));
        }

        PanelText(c, "Gun skins", 0.725f, 44f, FeatureUi.NeonCyan);
        for (int i = 0; i < SkinCatalog.Skins.Length; i++)
        {
            int index = i;
            SkinCatalog.SkinDef s = SkinCatalog.Skins[i];
            float y = 0.66f - i * 0.082f;

            Color swatch = i == 0 ? WeaponCatalog.Selected.Colour : s.Colour;
            FeatureUi.Box(c, "SkinColour" + i, new Vector2(0.10f, y),
                new Vector2(70f, 80f), swatch);
            FeatureUi.Text(c, "SkinName" + i, s.Name, 42f,
                new Vector2(0.42f, y), new Vector2(520f, 80f),
                FontStyles.Bold, Color.white, TextAlignmentOptions.Left);

            bool unlocked = SkinCatalog.IsUnlocked(i);
            bool selected = SkinCatalog.SelectedIndex == i;
            string label = selected ? "IN USE" : unlocked ? "USE" : s.Cost + " coins";
            var btn = FeatureUi.Button(c, "SkinButton" + i, label,
                new Vector2(0.845f, y),
                selected ? new Color(0.1f, 0.55f, 0.2f, 0.95f)
                    : unlocked ? FeatureUi.ButtonDark : FeatureUi.FightRed,
                new Vector2(270f, 90f), 36f);
            btn.interactable = !selected;
            btn.onClick.AddListener(() =>
            {
                if (!SkinCatalog.IsUnlocked(index) && !SkinCatalog.TryBuy(index))
                {
                    ShowToast("Not enough coins");
                    return;
                }
                SkinCatalog.Select(index);
                ApplyGunColour();
                CheckAchievementToast();
                OpenShop();
            });
        }
    }

    // ------------------------------------------------------------------
    // Stats: rank/XP, lifetime stats, achievements
    // ------------------------------------------------------------------
    private void OpenStats()
    {
        Transform c = OpenPanel("STATS");

        string name = PlayerProfileStore.Callsign;
        if (string.IsNullOrEmpty(name)) name = "Player";
        PanelText(c, name + "  •  " + ProgressionStore.RankName,
            0.86f, 52f, FeatureUi.NeonCyan);

        // XP progress bar
        FeatureUi.Box(c, "XpBarBg", new Vector2(0.5f, 0.81f),
            new Vector2(800f, 42f), new Color(0f, 0f, 0f, 0.6f));
        float progress = ProgressionStore.RankProgress;
        float fillWidth = Mathf.Max(8f, 800f * progress);
        FeatureUi.Box(c, "XpBarFill",
            new Vector2(0.5f - (800f - fillWidth) / 2f / 1920f, 0.81f),
            new Vector2(fillWidth, 42f), FeatureUi.NeonCyan);
        PanelText(c, ProgressionStore.XpToNextRank > 0
                ? "XP " + ProgressionStore.Xp + "  •  " +
                  ProgressionStore.XpToNextRank + " XP to next rank"
                : "XP " + ProgressionStore.Xp + "  •  Max rank!",
            0.765f, 38f);

        float kd = ProgressionStore.Deaths > 0
            ? (float)ProgressionStore.Kills / ProgressionStore.Deaths
            : ProgressionStore.Kills;
        PanelText(c,
            "Kills " + ProgressionStore.Kills +
            "   Deaths " + ProgressionStore.Deaths +
            "   K/D " + kd.ToString("0.00") + "\n" +
            "Wins " + ProgressionStore.Wins +
            "   Matches " + ProgressionStore.Matches +
            "   Best score " + ProgressionStore.BestScore,
            0.69f, 42f);

        PanelText(c, "ACHIEVEMENTS", 0.615f, 44f, FeatureUi.Gold);
        var lines = new System.Text.StringBuilder();
        for (int i = 0; i < ProgressionStore.Achievements.Length; i++)
        {
            var a = ProgressionStore.Achievements[i];
            bool done = ProgressionStore.IsAchievementUnlocked(i);
            lines.Append(done ? "[DONE] " : "[    ] ");
            lines.Append(a.Name).Append(" — ").Append(a.Goal);
            if (i < ProgressionStore.Achievements.Length - 1) lines.Append('\n');
        }
        FeatureUi.Text(c, "AchievementList", lines.ToString(), 37f,
            new Vector2(0.5f, 0.375f), new Vector2(950f, 740f),
            FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
    }

    // ------------------------------------------------------------------
    // Tutorial + Play Safe briefing (first launch cards)
    // ------------------------------------------------------------------
    private static readonly string[] TutorialTitles =
    {
        "HOW TO PLAY",
        "AIM AND FIRE",
        "PLAY SAFE",
        "COINS AND WEAPONS",
    };

    private static readonly string[] TutorialBodies =
    {
        "One friend taps CREATE ROOM\nand shares the 4-letter code.\n" +
        "Everyone else taps JOIN ROOM\nand types that code.\n" +
        "The host presses START MATCH\nwhen everyone is in.\n\n" +
        "Most points when the timer ends wins.\nEach elimination is 100 points.",
        "Your phone is your blaster.\nPoint the crosshair at a friend\n" +
        "and tap FIRE.\nWatch your ammo and tap RELOAD\nbefore it runs out.\n\n" +
        "After you are eliminated\nyou respawn in a few seconds\n" +
        "with a short shield.\nUse it to move to a safer spot.",
        "This game uses your real surroundings. Please play safe:\n\n" +
        "• Watch where you walk — never play near roads or traffic\n" +
        "• Stay in an open, familiar area and mind steps and holes\n" +
        "• Hold your phone firmly with both hands\n" +
        "• Take a break if your eyes or arms feel tired\n" +
        "• Respect people around you — ask before playing near them",
        "Earn coins from eliminations, wins,\ndaily rewards and practice targets.\n" +
        "Spend them on new weapons\nand gun skins.\n\n" +
        "Gain XP to raise your rank,\nand check STATS for achievements.\n" +
        "No real money — coins are\nearned only by playing.",
    };

    private void OpenTutorial()
    {
        tutorialCardIndex = 0;
        BuildTutorialCard();
    }

    private void BuildTutorialCard()
    {
        Transform c = OpenPanel(TutorialTitles[tutorialCardIndex]);

        PanelText(c, "GUIDE  •  STEP " + (tutorialCardIndex + 1) + " OF " +
            TutorialTitles.Length, 0.845f, 32f, FeatureUi.Gold);
        FeatureUi.Box(c, "TutorialCard", new Vector2(0.5f, 0.585f),
            new Vector2(1240f, 500f), FeatureUi.Gunmetal);
        FeatureUi.Box(c, "TutorialCardAccent", new Vector2(0.5f, 0.815f),
            new Vector2(1240f, 5f), FeatureUi.NeonCyan);
        var body = FeatureUi.Text(c, "TutorialBody", TutorialBodies[tutorialCardIndex],
            40f, new Vector2(0.5f, 0.60f), new Vector2(1100f, 560f),
            FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
        body.textWrappingMode = TextWrappingModes.Normal; // lambi line screen se bahar na kate

        string dots = "";
        for (int i = 0; i < TutorialTitles.Length; i++)
            dots += i == tutorialCardIndex ? "● " : "○ ";
        PanelText(c, dots.Trim(), 0.255f, 44f, FeatureUi.NeonCyan);

        // NEXT/BACK ek hi line me side by side, screen ke andar, bade
        // touch area ke saath (landscape 1920x1080 reference)
        bool last = tutorialCardIndex >= TutorialTitles.Length - 1;
        bool hasBack = tutorialCardIndex > 0;
        var nextBtn = FeatureUi.Button(c, "TutorialNextButton",
            last ? "LET'S PLAY" : "NEXT",
            new Vector2(hasBack ? 0.635f : 0.5f, 0.13f), FeatureUi.FightRed,
            new Vector2(460f, 125f), 46f);
        nextBtn.onClick.AddListener(() =>
        {
            if (last)
            {
                PlayerPrefs.SetInt("gf_tutorial_seen", 1);
                PlayerPrefs.Save();
                ClosePanel(); // seedha home — koi popup chain nahi
            }
            else
            {
                tutorialCardIndex++;
                BuildTutorialCard();
            }
        });

        if (tutorialCardIndex > 0)
        {
            var backBtn = FeatureUi.Button(c, "TutorialBackButton", "BACK",
                new Vector2(0.365f, 0.13f), FeatureUi.ButtonDark,
                new Vector2(340f, 125f), 46f);
            backBtn.onClick.AddListener(() =>
            {
                tutorialCardIndex--;
                BuildTutorialCard();
            });
        }
    }

    // ------------------------------------------------------------------
    // Daily reward popup
    // ------------------------------------------------------------------
    private void OpenDailyReward()
    {
        Transform c = OpenPanel("DAILY REWARD");
        PanelText(c, "Welcome back, fighter!", 0.74f, 52f);
        PanelText(c, "+" + EconomyStore.NextDailyReward + " coins",
            0.64f, 84f, FeatureUi.Gold);
        PanelText(c, "Login every day to grow your streak. Day 7: 300 coins.",
            0.545f, 38f, new Color(0.85f, 0.85f, 0.9f));
        for (int d = 0; d < EconomyStore.DailyRewards.Length; d++)
        {
            bool today = EconomyStore.DailyRewards[d] == EconomyStore.NextDailyReward &&
                d == System.Array.IndexOf(EconomyStore.DailyRewards, EconomyStore.NextDailyReward);
            FeatureUi.Box(c, "StreakCard" + d,
                new Vector2(0.20f + d * 0.10f, 0.455f), new Vector2(165f, 105f),
                today ? FeatureUi.Gold : FeatureUi.ButtonDark);
            FeatureUi.Text(c, "StreakText" + d,
                "DAY " + (d + 1) + "\n" + EconomyStore.DailyRewards[d],
                32f, new Vector2(0.20f + d * 0.10f, 0.455f),
                new Vector2(165f, 105f), FontStyles.Bold,
                today ? Color.black : Color.white);
        }

        var claimBtn = FeatureUi.Button(c, "DailyClaimPopupButton", "CLAIM",
            new Vector2(0.5f, 0.335f), new Color(0.1f, 0.55f, 0.2f, 0.95f),
            new Vector2(520f, 120f), 48f);
        claimBtn.onClick.AddListener(() =>
        {
            int got = EconomyStore.ClaimDailyReward();
            if (got > 0) ShowToast("+" + got + " coins (Day " +
                EconomyStore.Streak + " streak)");
            CheckAchievementToast();
            ClosePanel();
        });
    }
}
