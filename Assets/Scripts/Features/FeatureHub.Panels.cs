using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureHub panels — Settings, Profile, Weapons, Shop, Stats,
/// Tutorial/Play Safe, Daily reward. Home page (COMBAT NEON) jaisi
/// hi quality har page par (Tauheed 29 Dec 2026): wahi photo
/// background + gehra overlay, glass cards, real professional icons,
/// sahi gap, overlap/clipping bilkul nahi, ek hi font.
/// Reference canvas 1920x1080 landscape. Title band y 0.89-0.98,
/// content y 0.06-0.87 ke andar rehta hai.
/// Sab local PlayerPrefs stores par chalta hai, network bilkul nahi.
/// </summary>
public partial class FeatureHub
{
    private GameObject panelRoot;
    private Transform panelContent;
    private TMP_Text panelTitle;
    private Image panelTitleIcon;

    // Profile panel ke temp choices (save dabane par hi pakke hote hain)
    private int tempAvatarIndex;
    private int tempTeamIndex;
    private string tempCallsign = "";

    private int tutorialCardIndex;

    private void BuildPanelsRoot()
    {
        panelRoot = FeatureUi.Panel(canvasRoot, "FeaturePanel", FeatureUi.Charcoal);
        FeatureUi.PanelPhotoBackground(panelRoot.transform);
        FeatureUi.PanelDecor(panelRoot.transform);
        panelTitleIcon = FeatureUi.Icon(panelRoot.transform, "settings",
            new Vector2(0.345f, 0.935f), 58f, FeatureUi.NeonCyanExact);
        panelTitle = FeatureUi.Text(panelRoot.transform, "PanelTitle", "",
            58f, new Vector2(0.60f, 0.935f), new Vector2(860f, 90f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        panelTitle.textWrappingMode = TextWrappingModes.NoWrap;

        var contentGo = new GameObject("PanelContent", typeof(RectTransform));
        contentGo.transform.SetParent(panelRoot.transform, false);
        FeatureUi.Stretch(contentGo);
        panelContent = contentGo.transform;

        // CLOSE upar-daayein kone me, title se saaf gap ke saath
        var closeBtn = FeatureUi.Button(panelRoot.transform, "PanelCloseButton",
            "CLOSE", new Vector2(0.925f, 0.935f), FeatureUi.NeonRed,
            new Vector2(240f, 88f), 38f);
        FeatureUi.ButtonIcon(closeBtn, "close", Color.white, 42f);
        closeBtn.onClick.AddListener(ClosePanel);

        panelRoot.SetActive(false);
    }

    /// <summary>Panel kholo, purana content saaf karke naya banane do.</summary>
    private Transform OpenPanel(string title, string icon = "settings")
    {
        // Panel root na bana ho to yahi bana lo — icon click par
        // kuch na khulna sabse bura hai (30 Dec 2026)
        if (panelRoot == null) BuildPanelsRoot();
        panelTitle.text = title;
        if (panelTitleIcon != null)
            panelTitleIcon.sprite = FeatureUi.LoadIcon(icon);
        for (int i = panelContent.childCount - 1; i >= 0; i--)
            Destroy(panelContent.GetChild(i).gameObject);
        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling(); // sabse upar
        if (toastText != null && toastText.gameObject.activeSelf)
            toastText.transform.SetAsLastSibling();
        return panelContent;
    }

    private void ClosePanel()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        RefreshMenuChips();
    }

    private TMP_Text PanelText(Transform parent, string text, float y,
        float fontSize = 40f, Color? color = null,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        return FeatureUi.Text(parent, "Text", text, fontSize,
            new Vector2(0.5f, y), new Vector2(1400f, 64f),
            FontStyles.Normal, color, alignment);
    }

    /// <summary>Upar-daayein coin balance (real coin icon ke saath).</summary>
    private void CoinsHeader(Transform c)
    {
        FeatureUi.Icon(c, "coin", new Vector2(0.782f, 0.855f), 46f,
            FeatureUi.NeonAmber);
        var t = FeatureUi.Text(c, "CoinsHeader", EconomyStore.Coins.ToString("N0"),
            42f, new Vector2(0.855f, 0.855f), new Vector2(240f, 60f),
            FontStyles.Bold, FeatureUi.NeonAmber, TextAlignmentOptions.Left);
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    // ------------------------------------------------------------------
    // Settings: do glass cards — baayein audio/controls, daayein
    // display + toggles. Har row ke beech saaf gap.
    // ------------------------------------------------------------------
    private void OpenSettings()
    {
        Transform c = OpenPanel("SETTINGS", "settings");
        FeatureUi.Card(c, "SettingsCardL", new Vector2(0.285f, 0.50f),
            new Vector2(780f, 700f), FeatureUi.NeonCyanExact);
        FeatureUi.Card(c, "SettingsCardR", new Vector2(0.715f, 0.50f),
            new Vector2(780f, 700f), FeatureUi.NeonRed);

        // Baayein card (x 157-937)
        FeatureUi.SectionHeader(c, "AUDIO", "play",
            new Vector2(0.285f, 0.785f), FeatureUi.NeonCyanExact, 680f);
        FeatureUi.Text(c, "VolumeLabel", "Volume", 38f,
            new Vector2(0.285f, 0.725f), new Vector2(680f, 54f),
            FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
        var volumeValue = FeatureUi.Text(c, "VolumeValue",
            Mathf.RoundToInt(GameSettings.Volume * 100f) + "%", 38f,
            new Vector2(0.285f, 0.725f), new Vector2(680f, 54f),
            FontStyles.Bold, FeatureUi.NeonCyanExact, TextAlignmentOptions.Right);
        var volume = FeatureUi.Slider(c, "VolumeSlider",
            new Vector2(0.285f, 0.665f), new Vector2(680f, 56f),
            0f, 1f, GameSettings.Volume);
        volume.onValueChanged.AddListener(v =>
        {
            GameSettings.SetVolume(v);
            volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
        });

        FeatureUi.SectionHeader(c, "CONTROLS", "practice",
            new Vector2(0.285f, 0.575f), FeatureUi.NeonCyanExact, 680f);
        FeatureUi.Text(c, "SensitivityLabel", "Aim sensitivity", 38f,
            new Vector2(0.285f, 0.515f), new Vector2(680f, 54f),
            FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
        var sensValue = FeatureUi.Text(c, "SensitivityValue",
            GameSettings.Sensitivity.ToString("0.0") + "x", 38f,
            new Vector2(0.285f, 0.515f), new Vector2(680f, 54f),
            FontStyles.Bold, FeatureUi.NeonCyanExact, TextAlignmentOptions.Right);
        var sensitivity = FeatureUi.Slider(c, "SensitivitySlider",
            new Vector2(0.285f, 0.455f), new Vector2(680f, 56f),
            0.5f, 2f, GameSettings.Sensitivity);
        sensitivity.onValueChanged.AddListener(v =>
        {
            GameSettings.SetSensitivity(v);
            sensValue.text = v.ToString("0.0") + "x";
            ApplyCrosshairScale();
        });
        FeatureUi.Text(c, "SettingsNote",
            "Settings save automatically\non this phone.", 32f,
            new Vector2(0.285f, 0.32f), new Vector2(680f, 110f),
            FontStyles.Normal, FeatureUi.MutedText, TextAlignmentOptions.Left);

        // Daayein card (x 983-1763)
        FeatureUi.SectionHeader(c, "DISPLAY", "stats",
            new Vector2(0.715f, 0.785f), FeatureUi.NeonRed, 680f);
        FeatureUi.Text(c, "QualityLabel", "Graphics quality", 38f,
            new Vector2(0.715f, 0.725f), new Vector2(680f, 54f),
            FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
        string[] qualityNames = { "LOW", "MEDIUM", "HIGH" };
        var qualityButtons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            int level = i;
            qualityButtons[i] = FeatureUi.Button(c, "Quality" + i, qualityNames[i],
                new Vector2(0.715f + (i - 1) * 0.122f, 0.655f),
                GameSettings.Quality == i ? FeatureUi.NeonRed : FeatureUi.ButtonDark,
                new Vector2(214f, 92f), 34f);
            qualityButtons[i].onClick.AddListener(() =>
            {
                GameSettings.SetQuality(level);
                for (int j = 0; j < 3; j++)
                    qualityButtons[j].GetComponent<Image>().color =
                        j == level ? FeatureUi.NeonRed : FeatureUi.ButtonDark;
            });
        }

        var hapticsBtn = FeatureUi.Button(c, "HapticsButton",
            "Haptics: " + (GameSettings.HapticsEnabled ? "ON" : "OFF"),
            new Vector2(0.715f, 0.535f), FeatureUi.ButtonDark,
            new Vector2(680f, 96f), 40f);
        FeatureUi.ButtonIcon(hapticsBtn, "shield", FeatureUi.NeonCyanExact);
        hapticsBtn.onClick.AddListener(() =>
        {
            GameSettings.SetHaptics(!GameSettings.HapticsEnabled);
            FeatureUi.SetButtonLabel(hapticsBtn,
                "Haptics: " + (GameSettings.HapticsEnabled ? "ON" : "OFF"));
            if (GameSettings.HapticsEnabled) Handheld.Vibrate();
        });

        var flashesBtn = FeatureUi.Button(c, "FlashesButton",
            "Hide flashes: " + (GameSettings.HideFlashes ? "ON" : "OFF"),
            new Vector2(0.715f, 0.42f), FeatureUi.ButtonDark,
            new Vector2(680f, 96f), 40f);
        FeatureUi.ButtonIcon(flashesBtn, "star", FeatureUi.NeonAmber);
        flashesBtn.onClick.AddListener(() =>
        {
            GameSettings.SetHideFlashes(!GameSettings.HideFlashes);
            FeatureUi.SetButtonLabel(flashesBtn,
                "Hide flashes: " + (GameSettings.HideFlashes ? "ON" : "OFF"));
        });

        FeatureUi.Text(c, "QualityNote",
            "HIGH = smooth edges + 60 FPS.\nLOW = battery saver.", 32f,
            new Vector2(0.715f, 0.30f), new Vector2(680f, 110f),
            FontStyles.Normal, FeatureUi.MutedText, TextAlignmentOptions.Left);
    }

    // ------------------------------------------------------------------
    // Profile: baayein avatar preview card, daayein form card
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
        Transform c = OpenPanel("PROFILE", "profile");

        // Baayein preview card
        FeatureUi.Card(c, "ProfilePreview", new Vector2(0.245f, 0.50f),
            new Vector2(620f, 700f), FeatureUi.NeonCyanExact);
        var avatarCircle = FeatureUi.Box(c, "AvatarPreview",
            new Vector2(0.245f, 0.66f), new Vector2(230f, 230f),
            PlayerProfileStore.Palette[tempAvatarIndex]);
        FeatureUi.StyleImage(avatarCircle, true);
        FeatureUi.Icon(c, "profile", new Vector2(0.245f, 0.66f), 150f, Color.white);
        string shownName = string.IsNullOrEmpty(tempCallsign) ? "Player" : tempCallsign;
        var nameText = FeatureUi.Text(c, "PreviewName", shownName, 52f,
            new Vector2(0.245f, 0.475f), new Vector2(560f, 76f),
            FontStyles.Bold, Color.white);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        FeatureUi.Text(c, "PreviewRank",
            "Lv. " + (ProgressionStore.RankIndex + 1) + "  •  " +
            ProgressionStore.RankName, 36f,
            new Vector2(0.245f, 0.415f), new Vector2(560f, 56f),
            FontStyles.Bold, FeatureUi.NeonAmber);
        var teamChip = FeatureUi.Box(c, "TeamChip", new Vector2(0.245f, 0.335f),
            new Vector2(360f, 64f), PlayerProfileStore.Palette[tempTeamIndex]);
        FeatureUi.Text(c, "TeamChipText",
            "TEAM  " + PlayerProfileStore.PaletteNames[tempTeamIndex], 32f,
            new Vector2(0.245f, 0.335f), new Vector2(340f, 56f),
            FontStyles.Bold, Color.black);
        FeatureUi.Text(c, "PreviewNote",
            "Colours show on your phone.\nName shows to everyone\nin the match.",
            30f, new Vector2(0.245f, 0.24f), new Vector2(540f, 120f),
            FontStyles.Normal, FeatureUi.MutedText);

        // Daayein form card
        FeatureUi.Card(c, "ProfileForm", new Vector2(0.68f, 0.50f),
            new Vector2(900f, 700f), FeatureUi.NeonRed);
        FeatureUi.SectionHeader(c, "CALLSIGN", "profile",
            new Vector2(0.685f, 0.785f), FeatureUi.NeonRed, 800f);
        var nameInput = FeatureUi.Input(c, "CallsignInput", "Your name",
            new Vector2(0.685f, 0.715f), 16, 800f);
        nameInput.text = tempCallsign;
        nameInput.onValueChanged.AddListener(v =>
        {
            tempCallsign = v;
            if (nameText != null)
                nameText.text = string.IsNullOrEmpty(v) ? "Player" : v;
        });

        FeatureUi.SectionHeader(c, "AVATAR COLOUR", "star",
            new Vector2(0.685f, 0.62f), FeatureUi.NeonCyanExact, 800f);
        BuildColourRow(c, 0.685f, 0.555f, tempAvatarIndex, i =>
        {
            tempAvatarIndex = i;
            BuildProfilePanel();
        });

        FeatureUi.SectionHeader(c, "TEAM COLOUR", "users",
            new Vector2(0.685f, 0.465f), FeatureUi.NeonCyanExact, 800f);
        BuildColourRow(c, 0.685f, 0.40f, tempTeamIndex, i =>
        {
            tempTeamIndex = i;
            BuildProfilePanel();
        });

        var saveBtn = FeatureUi.Button(c, "ProfileSaveButton", "SAVE PROFILE",
            new Vector2(0.685f, 0.27f), FeatureUi.NeonRed,
            new Vector2(560f, 104f), 42f);
        FeatureUi.ButtonIcon(saveBtn, "check", Color.white);
        saveBtn.onClick.AddListener(() =>
        {
            PlayerProfileStore.Save(tempCallsign, tempAvatarIndex, tempTeamIndex);
            if (UIManager.Instance != null)
                UIManager.Instance.SetPlayerName(PlayerProfileStore.Callsign);
            RefreshMenuChips();
            ClosePanel();
            ShowToast("Profile saved");
        });
    }

    private void BuildColourRow(Transform parent, float centerX, float y,
        int selectedIndex, System.Action<int> onPick)
    {
        // 6 rang, 96 chaudi, 18 gap — kul 666, card ke andar saaf
        for (int i = 0; i < PlayerProfileStore.Palette.Length; i++)
        {
            int index = i;
            float x = centerX + (i - 2.5f) * 114f / 1920f;
            var btn = FeatureUi.Button(parent, "Colour" + i, "",
                new Vector2(x, y), PlayerProfileStore.Palette[i],
                new Vector2(96f, 84f), 34f);
            if (i == selectedIndex)
            {
                FeatureUi.Icon(btn.transform, "check", new Vector2(0.5f, 0.5f),
                    52f, Color.black);
                var outline = btn.gameObject.GetComponent<Outline>();
                if (outline == null) outline = btn.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(4f, -4f);
            }
            btn.onClick.AddListener(() => onPick(index));
        }
    }

    // ------------------------------------------------------------------
    // Weapons: har gun ek glass card row, real icon, stat bars, button
    // ------------------------------------------------------------------
    private void OpenWeapons()
    {
        Transform c = OpenPanel("WEAPONS", "weapons");
        CoinsHeader(c);
        FeatureUi.Text(c, "WeaponsHint", "Pick your blaster", 36f,
            new Vector2(0.27f, 0.855f), new Vector2(760f, 56f),
            FontStyles.Bold, FeatureUi.NeonSilver, TextAlignmentOptions.Left);

        for (int i = 0; i < WeaponCatalog.Weapons.Length; i++)
        {
            int index = i;
            WeaponCatalog.WeaponDef w = WeaponCatalog.Weapons[i];
            float y = 0.775f - i * 0.132f; // 5 card, gap saaf

            // Card ke andar ki cheezein card ki CHILD hain — chaudi
            // screen par screen-anchor se kinare se bahar nikalti thi
            var weaponCard = FeatureUi.Card(c, "WeaponCard" + i,
                new Vector2(0.5f, y), new Vector2(1560f, 118f), w.Colour);
            Transform cardT = weaponCard.transform;
            var badge = FeatureUi.Box(cardT, "WeaponBadge" + i,
                new Vector2(0.051f, 0.5f), new Vector2(88f, 88f), w.Colour);
            FeatureUi.StyleImage(badge, true);
            FeatureUi.Icon(cardT, "weapons", new Vector2(0.051f, 0.5f), 56f, Color.black);

            var nameT = FeatureUi.Text(cardT, "WeaponName" + i, w.Name, 42f,
                new Vector2(0.272f, 0.74f), new Vector2(460f, 56f),
                FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            nameT.textWrappingMode = TextWrappingModes.NoWrap;
            FeatureUi.Text(cardT, "WeaponBlurb" + i, w.Blurb, 27f,
                new Vector2(0.272f, 0.28f), new Vector2(460f, 42f),
                FontStyles.Normal, FeatureUi.MutedText, TextAlignmentOptions.Left);

            // Stat bars beech me (asal catalog values)
            StatBar(cardT, i, "DMG", w.Damage / 60f, 0.81f);
            StatBar(cardT, i, "RATE", w.FireRate / 12f, 0.56f);
            StatBar(cardT, i, "MAG", w.Magazine / 24f, 0.31f);
            FeatureUi.Text(cardT, "WeaponNums" + i,
                w.Damage + " dmg  •  " + w.FireRate + "/s  •  " + w.Magazine + " mag",
                26f, new Vector2(0.605f, 0.10f), new Vector2(520f, 36f),
                FontStyles.Normal, FeatureUi.NeonSilver);

            bool unlocked = WeaponCatalog.IsUnlocked(i);
            bool selected = WeaponCatalog.SelectedIndex == i;
            string label = selected ? "SELECTED"
                : unlocked ? "SELECT"
                : w.Cost.ToString();
            var btn = FeatureUi.Button(cardT, "WeaponButton" + i, label,
                new Vector2(0.912f, 0.5f),
                selected ? FeatureUi.Success
                    : unlocked ? FeatureUi.ButtonDark : FeatureUi.NeonRed,
                new Vector2(260f, 88f), 33f);
            FeatureUi.ButtonIcon(btn,
                selected ? "check" : unlocked ? "play" : "coin",
                selected || !unlocked ? Color.white : FeatureUi.NeonCyanExact, 44f);
            btn.onClick.AddListener(() =>
            {
                if (WeaponCatalog.SelectedIndex == index) return;
                if (WeaponCatalog.IsUnlocked(index))
                {
                    WeaponCatalog.Select(index);
                }
                else if (!WeaponCatalog.TryBuy(index))
                {
                    ShowToast("Not enough coins");
                    return;
                }
                else
                {
                    WeaponCatalog.Select(index);
                    CheckAchievementToast();
                }
                if (boundGun != null) WeaponCatalog.ApplyTo(boundGun);
                RefreshWeaponChip();
                ApplyGunColour();
                OpenWeapons(); // fresh state ke saath dobara banao
            });
        }

        PanelText(c, "Earn coins from kills, wins, daily rewards and practice.",
            0.135f, 30f, FeatureUi.MutedText);
    }

    private static void StatBar(Transform parent, int row, string label,
        float fraction, float y)
    {
        FeatureUi.Text(parent, "StatLabel" + row + label, label, 26f,
            new Vector2(0.457f, y), new Vector2(100f, 38f),
            FontStyles.Bold, FeatureUi.MutedText, TextAlignmentOptions.Left);
        FeatureUi.Box(parent, "StatBg" + row + label, new Vector2(0.605f, y),
            new Vector2(340f, 14f), new Color(0f, 0f, 0f, 0.55f));
        float w = Mathf.Max(8f, 340f * Mathf.Clamp01(fraction));
        FeatureUi.Box(parent, "StatFill" + row + label,
            new Vector2(0.605f - (340f - w) / 2f / 1560f, y),
            new Vector2(w, 14f), FeatureUi.NeonAmber);
    }

    // ------------------------------------------------------------------
    // Shop: daily banner + skins 2-column card grid
    // ------------------------------------------------------------------
    private void OpenShop()
    {
        Transform c = OpenPanel("SHOP", "shop");
        CoinsHeader(c);
        FeatureUi.Text(c, "ShopHint", "Gun skins  •  5 guns in WEAPONS", 36f,
            new Vector2(0.27f, 0.855f), new Vector2(760f, 56f),
            FontStyles.Bold, FeatureUi.NeonSilver, TextAlignmentOptions.Left);

        // Daily reward banner
        var dailyBanner = FeatureUi.Card(c, "DailyBanner",
            new Vector2(0.5f, 0.775f), new Vector2(1560f, 118f),
            FeatureUi.NeonAmber);
        Transform bannerT = dailyBanner.transform;
        FeatureUi.Icon(bannerT, "gift", new Vector2(0.051f, 0.5f), 72f,
            FeatureUi.NeonAmber);
        if (EconomyStore.DailyRewardAvailable)
        {
            FeatureUi.Text(bannerT, "DailyBannerText",
                "Daily reward ready  •  Day " + (EconomyStore.Streak + 1) + " streak",
                38f, new Vector2(0.426f, 0.5f), new Vector2(880f, 60f),
                FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            var dailyBtn = FeatureUi.Button(bannerT, "DailyClaimButton",
                "CLAIM +" + EconomyStore.NextDailyReward,
                new Vector2(0.912f, 0.5f), FeatureUi.Success,
                new Vector2(300f, 92f), 38f);
            FeatureUi.ButtonIcon(dailyBtn, "coin", Color.white, 44f);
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
            FeatureUi.Text(bannerT, "DailyBannerText",
                "Daily reward claimed  •  Streak: " + EconomyStore.Streak +
                " day(s)  •  Come back tomorrow!",
                34f, new Vector2(0.537f, 0.5f), new Vector2(1220f, 60f),
                FontStyles.Bold, new Color(0.75f, 0.9f, 0.75f),
                TextAlignmentOptions.Left);
        }

        // Skins grid: 2 column x 3 row, card 760x128, gap saaf
        for (int i = 0; i < SkinCatalog.Skins.Length; i++)
        {
            int index = i;
            SkinCatalog.SkinDef s = SkinCatalog.Skins[i];
            float x = i % 2 == 0 ? 0.295f : 0.705f;
            float y = 0.645f - (i / 2) * 0.145f;

            Color swatch = i == 0 ? WeaponCatalog.Selected.Colour : s.Colour;
            FeatureUi.Card(c, "SkinCard" + i, new Vector2(x, y),
                new Vector2(760f, 128f), swatch);
            var badge = FeatureUi.Box(c, "SkinBadge" + i,
                new Vector2(x - 0.155f, y), new Vector2(88f, 88f), swatch);
            FeatureUi.StyleImage(badge, true);
            FeatureUi.Icon(c, "weapons", new Vector2(x - 0.155f, y), 56f,
                Color.black);
            var nameT = FeatureUi.Text(c, "SkinName" + i, s.Name, 40f,
                new Vector2(x - 0.015f, y + 0.018f), new Vector2(340f, 56f),
                FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            nameT.textWrappingMode = TextWrappingModes.NoWrap;
            FeatureUi.Text(c, "SkinSub" + i,
                SkinCatalog.IsUnlocked(i) ? "Unlocked" : s.Cost + " coins",
                28f, new Vector2(x - 0.015f, y - 0.032f), new Vector2(340f, 42f),
                FontStyles.Normal, FeatureUi.MutedText, TextAlignmentOptions.Left);

            bool unlocked = SkinCatalog.IsUnlocked(i);
            bool selected = SkinCatalog.SelectedIndex == i;
            string label = selected ? "IN USE" : unlocked ? "USE" : "BUY";
            var btn = FeatureUi.Button(c, "SkinButton" + i, label,
                new Vector2(x + 0.135f, y),
                selected ? FeatureUi.Success
                    : unlocked ? FeatureUi.ButtonDark : FeatureUi.NeonRed,
                new Vector2(210f, 92f), 36f);
            FeatureUi.ButtonIcon(btn,
                selected ? "check" : unlocked ? "play" : "coin",
                Color.white, 42f);
            btn.onClick.AddListener(() =>
            {
                if (SkinCatalog.SelectedIndex == index) return;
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

        PanelText(c, "Earn coins: kills +10  •  win +100  •  daily reward  •  practice targets.  No real money.",
            0.13f, 30f, FeatureUi.MutedText);
    }

    // ------------------------------------------------------------------
    // Stats: profile strip, XP bar, 6 stat tiles, achievements grid
    // ------------------------------------------------------------------
    private void OpenStats()
    {
        Transform c = OpenPanel("STATS", "stats");

        string name = PlayerProfileStore.Callsign;
        if (string.IsNullOrEmpty(name)) name = "Player";
        var avatarCircle = FeatureUi.Box(c, "StatsAvatar",
            new Vector2(0.135f, 0.825f), new Vector2(92f, 92f),
            PlayerProfileStore.AvatarColor);
        FeatureUi.StyleImage(avatarCircle, true);
        FeatureUi.Icon(c, "profile", new Vector2(0.135f, 0.825f), 62f, Color.white);
        var nameT = FeatureUi.Text(c, "StatsName",
            name + "   •   " + ProgressionStore.RankName, 48f,
            new Vector2(0.44f, 0.825f), new Vector2(1000f, 70f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        nameT.textWrappingMode = TextWrappingModes.NoWrap;
        FeatureUi.Icon(c, "trophy", new Vector2(0.815f, 0.825f), 52f,
            FeatureUi.NeonAmber);
        FeatureUi.Text(c, "StatsLevel", "Lv. " + (ProgressionStore.RankIndex + 1),
            42f, new Vector2(0.875f, 0.825f), new Vector2(180f, 62f),
            FontStyles.Bold, FeatureUi.NeonAmber, TextAlignmentOptions.Left);

        // XP progress bar
        FeatureUi.Box(c, "XpBarBg", new Vector2(0.5f, 0.755f),
            new Vector2(1560f, 34f), new Color(0f, 0f, 0f, 0.6f));
        float progress = ProgressionStore.RankProgress;
        float fillWidth = Mathf.Max(8f, 1560f * progress);
        FeatureUi.Box(c, "XpBarFill",
            new Vector2(0.5f - (1560f - fillWidth) / 2f / 1920f, 0.755f),
            new Vector2(fillWidth, 34f), FeatureUi.NeonCyanExact);
        PanelText(c, ProgressionStore.XpToNextRank > 0
                ? "XP " + ProgressionStore.Xp + "  •  " +
                  ProgressionStore.XpToNextRank + " XP to next rank"
                : "XP " + ProgressionStore.Xp + "  •  Max rank!",
            0.71f, 34f, FeatureUi.NeonSilver);

        // 6 stat tiles ek line me
        float kd = ProgressionStore.Deaths > 0
            ? (float)ProgressionStore.Kills / ProgressionStore.Deaths
            : ProgressionStore.Kills;
        string[] tileIcons = { "crosshair", "skull", "stats", "trophy", "gamepad", "star" };
        string[] tileLabels = { "KILLS", "DEATHS", "K/D", "WINS", "MATCHES", "BEST" };
        string[] tileValues =
        {
            ProgressionStore.Kills.ToString(), ProgressionStore.Deaths.ToString(),
            kd.ToString("0.00"), ProgressionStore.Wins.ToString(),
            ProgressionStore.Matches.ToString(), ProgressionStore.BestScore.ToString(),
        };
        for (int i = 0; i < 6; i++)
        {
            float x = 0.5f + (i - 2.5f) * 262f / 1920f;
            FeatureUi.Card(c, "StatTile" + i, new Vector2(x, 0.615f),
                new Vector2(242f, 128f),
                i % 2 == 0 ? FeatureUi.NeonCyanExact : FeatureUi.NeonRed);
            FeatureUi.Icon(c, tileIcons[i], new Vector2(x, 0.648f), 42f,
                FeatureUi.NeonAmber);
            FeatureUi.Text(c, "StatValue" + i, tileValues[i], 44f,
                new Vector2(x, 0.608f), new Vector2(230f, 56f),
                FontStyles.Bold, Color.white);
            FeatureUi.Text(c, "StatLabel" + i, tileLabels[i], 25f,
                new Vector2(x, 0.572f), new Vector2(230f, 36f),
                FontStyles.Bold, FeatureUi.MutedText);
        }

        FeatureUi.SectionHeader(c, "ACHIEVEMENTS", "trophy",
            new Vector2(0.5f, 0.50f), FeatureUi.NeonAmber, 1560f);
        // 2 column x 5 row — har achievement apni card row, check/lock icon
        for (int i = 0; i < ProgressionStore.Achievements.Length; i++)
        {
            var a = ProgressionStore.Achievements[i];
            bool done = ProgressionStore.IsAchievementUnlocked(i);
            float x = i % 2 == 0 ? 0.295f : 0.705f;
            float y = 0.44f - (i / 2) * 0.078f;
            FeatureUi.Card(c, "AchCard" + i, new Vector2(x, y),
                new Vector2(760f, 74f),
                done ? FeatureUi.NeonAmber : FeatureUi.Gunmetal);
            FeatureUi.Icon(c, done ? "check" : "lock",
                new Vector2(x - 0.18f, y), 46f,
                done ? FeatureUi.NeonAmber : FeatureUi.MutedText);
            var achName = FeatureUi.Text(c, "AchName" + i, a.Name, 34f,
                new Vector2(x - 0.005f, y + 0.014f), new Vector2(560f, 46f),
                FontStyles.Bold, done ? Color.white : FeatureUi.MutedText,
                TextAlignmentOptions.Left);
            achName.textWrappingMode = TextWrappingModes.NoWrap;
            FeatureUi.Text(c, "AchGoal" + i, a.Goal, 26f,
                new Vector2(x - 0.005f, y - 0.022f), new Vector2(560f, 36f),
                FontStyles.Normal, FeatureUi.MutedText, TextAlignmentOptions.Left);
        }
    }

    // ------------------------------------------------------------------
    // Guide (Tutorial + Play Safe) — step icon, card, dots, buttons
    // ------------------------------------------------------------------
    private static readonly string[] TutorialTitles =
    {
        "HOW TO PLAY",
        "AIM AND FIRE",
        "PLAY SAFE",
        "COINS AND WEAPONS",
    };

    private static readonly string[] TutorialIcons =
        { "users", "crosshair", "shield", "coin" };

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
        Transform c = OpenPanel(TutorialTitles[tutorialCardIndex], "guide");

        PanelText(c, "GUIDE  •  STEP " + (tutorialCardIndex + 1) + " OF " +
            TutorialTitles.Length, 0.862f, 32f, FeatureUi.NeonAmber);
        FeatureUi.Card(c, "TutorialCard", new Vector2(0.5f, 0.565f),
            new Vector2(1360f, 560f), FeatureUi.NeonCyanExact);
        var stepBadge = FeatureUi.Box(c, "TutorialBadge",
            new Vector2(0.5f, 0.765f), new Vector2(96f, 96f), FeatureUi.NeonRed);
        FeatureUi.StyleImage(stepBadge, true);
        FeatureUi.Icon(c, TutorialIcons[tutorialCardIndex],
            new Vector2(0.5f, 0.765f), 64f, Color.white);
        var body = FeatureUi.Text(c, "TutorialBody", TutorialBodies[tutorialCardIndex],
            33f, new Vector2(0.5f, 0.525f), new Vector2(1220f, 430f),
            FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
        body.lineSpacing = 2f;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.verticalAlignment = VerticalAlignmentOptions.Middle;

        // Dots: asal gol nishan, text wale nahi
        for (int i = 0; i < TutorialTitles.Length; i++)
        {
            float x = 0.5f + (i - 1.5f) * 54f / 1920f;
            var dot = FeatureUi.Box(c, "GuideDot" + i, new Vector2(x, 0.27f),
                new Vector2(i == tutorialCardIndex ? 26f : 18f,
                            i == tutorialCardIndex ? 26f : 18f),
                i == tutorialCardIndex ? FeatureUi.NeonCyanExact
                                       : new Color(1f, 1f, 1f, 0.30f));
            FeatureUi.StyleImage(dot, true);
        }

        bool last = tutorialCardIndex >= TutorialTitles.Length - 1;
        bool hasBack = tutorialCardIndex > 0;
        var nextBtn = FeatureUi.Button(c, "TutorialNextButton",
            last ? "LET'S PLAY" : "NEXT",
            new Vector2(hasBack ? 0.635f : 0.5f, 0.145f), FeatureUi.NeonRed,
            new Vector2(460f, 118f), 46f);
        FeatureUi.ButtonIcon(nextBtn, last ? "play" : "chevron", Color.white, 52f);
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

        if (hasBack)
        {
            var backBtn = FeatureUi.Button(c, "TutorialBackButton", "BACK",
                new Vector2(0.365f, 0.145f), FeatureUi.ButtonDark,
                new Vector2(340f, 118f), 46f);
            var backIcon = FeatureUi.Icon(backBtn.transform, "chevron",
                new Vector2(0.14f, 0.5f), 46f, FeatureUi.NeonCyanExact);
            backIcon.transform.localScale = new Vector3(-1f, 1f, 1f);
            var backLabel = backBtn.GetComponentInChildren<TMP_Text>();
            if (backLabel != null)
                FeatureUi.Place(backLabel.gameObject, new Vector2(0.60f, 0.5f),
                    new Vector2(258f, 102f));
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
        Transform c = OpenPanel("DAILY REWARD", "gift");
        FeatureUi.Card(c, "DailyCard", new Vector2(0.5f, 0.52f),
            new Vector2(1400f, 660f), FeatureUi.NeonAmber);
        var giftBadge = FeatureUi.Box(c, "DailyGiftBadge",
            new Vector2(0.5f, 0.745f), new Vector2(130f, 130f), FeatureUi.NeonAmber);
        FeatureUi.StyleImage(giftBadge, true);
        FeatureUi.Icon(c, "gift", new Vector2(0.5f, 0.745f), 88f, Color.black);
        PanelText(c, "Welcome back, fighter!", 0.655f, 46f);
        PanelText(c, "+" + EconomyStore.NextDailyReward + " coins",
            0.585f, 80f, FeatureUi.NeonAmber);
        PanelText(c, "Login every day to grow your streak. Day 7: 300 coins.",
            0.515f, 34f, FeatureUi.MutedText);
        for (int d = 0; d < EconomyStore.DailyRewards.Length; d++)
        {
            bool today = d == System.Array.IndexOf(
                EconomyStore.DailyRewards, EconomyStore.NextDailyReward);
            float x = 0.5f + (d - 3f) * 180f / 1920f;
            FeatureUi.Card(c, "StreakCard" + d, new Vector2(x, 0.415f),
                new Vector2(162f, 118f),
                today ? FeatureUi.NeonAmber : FeatureUi.Gunmetal);
            FeatureUi.Icon(c, "coin", new Vector2(x, 0.448f), 40f,
                today ? FeatureUi.NeonAmber : FeatureUi.MutedText);
            FeatureUi.Text(c, "StreakText" + d,
                (today ? "TODAY" : "DAY " + (d + 1)) + "\n" +
                EconomyStore.DailyRewards[d],
                27f, new Vector2(x, 0.398f), new Vector2(162f, 66f),
                FontStyles.Bold, today ? Color.white : FeatureUi.MutedText);
        }

        var claimBtn = FeatureUi.Button(c, "DailyClaimPopupButton", "CLAIM",
            new Vector2(0.5f, 0.275f), FeatureUi.Success,
            new Vector2(520f, 112f), 48f);
        FeatureUi.ButtonIcon(claimBtn, "check", Color.white, 52f);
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
