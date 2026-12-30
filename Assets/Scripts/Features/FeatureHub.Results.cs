using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureHub results + practice.
/// Results: existing Result panel (winner + back button) ke upar
/// scoreboard, MVP, rewards aur REMATCH button judta hai.
/// Scoreboard GameManager.FillScoreboard se aata hai (sorted, buffer
/// reuse) — koi naya network call nahi. Rematch sirf host shuru kar
/// sakta hai (GameManager.StartMatch ka purana rule), baakiyon ko
/// "waiting for host" dikhta hai.
/// Practice: menu se floating targets, apni raycast, coins milte hain.
/// Match shuru hote hi practice band ho jati hai.
/// </summary>
public partial class FeatureHub
{
    // Results extras
    private GameObject resultsRoot;
    private TMP_Text resultBannerText;
    private TMP_Text scoreboardText;
    private TMP_Text rewardsText;
    private Button rematchButton;
    private TMP_Text rematchStatusText;

    // Practice
    private GameObject practiceRoot;
    private TMP_Text practiceScoreText;
    private readonly GameObject[] practiceTargets = new GameObject[5];
    private bool practiceActive;
    private int practiceScore;

    // ------------------------------------------------------------------
    // Results screen extras
    // ------------------------------------------------------------------
    private void BuildResultsExtras()
    {
        // Existing ResultPanel ko bhi Combat Neon theme do — photo
        // background, winner text aur BACK button nayi jagah par taaki
        // scoreboard/rewards/rematch se overlap na ho
        if (resultPanelGo != null)
        {
            Transform rp = resultPanelGo.transform;
            FeatureUi.PanelPhotoBackground(rp);
            Transform winnerT = rp.Find("WinnerText");
            if (winnerT != null)
            {
                var winner = winnerT.GetComponent<TMP_Text>();
                winner.fontSize = 46f;
                winner.color = FeatureUi.NeonSilver;
                winner.textWrappingMode = TextWrappingModes.NoWrap;
                FeatureUi.Place(winnerT.gameObject, new Vector2(0.5f, 0.50f),
                    new Vector2(1200f, 68f));
            }
            Transform backT = rp.Find("BackToMenuButton");
            if (backT != null)
            {
                FeatureUi.Place(backT.gameObject, new Vector2(0.32f, 0.27f),
                    new Vector2(520f, 108f));
                var backImg = backT.GetComponent<Image>();
                if (backImg != null) backImg.color = FeatureUi.ButtonDark;
                var backBtn = backT.GetComponent<Button>();
                if (backBtn != null)
                    FeatureUi.ButtonIcon(backBtn, "home", FeatureUi.NeonCyanExact, 52f);
            }
        }

        resultsRoot = new GameObject("FeatureResultsRoot", typeof(RectTransform));
        resultsRoot.transform.SetParent(canvasRoot, false);
        FeatureUi.Stretch(resultsRoot);

        resultBannerText = FeatureUi.Text(resultsRoot.transform, "ResultBanner",
            "", 104f, new Vector2(0.5f, 0.90f), new Vector2(1200f, 140f),
            FontStyles.Bold, FeatureUi.NeonAmber);
        resultBannerText.textWrappingMode = TextWrappingModes.NoWrap;
        FeatureUi.Card(resultsRoot.transform, "ScoreboardCard",
            new Vector2(0.5f, 0.685f), new Vector2(1120f, 300f),
            FeatureUi.NeonCyanExact);
        FeatureUi.Icon(resultsRoot.transform, "trophy",
            new Vector2(0.5f, 0.815f), 54f, FeatureUi.NeonAmber);
        scoreboardText = FeatureUi.Text(resultsRoot.transform, "ScoreboardText",
            "", 38f, new Vector2(0.5f, 0.66f), new Vector2(1000f, 260f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        scoreboardText.verticalAlignment = VerticalAlignmentOptions.Middle;

        FeatureUi.Icon(resultsRoot.transform, "coin",
            new Vector2(0.415f, 0.435f), 50f, FeatureUi.NeonAmber);
        rewardsText = FeatureUi.Text(resultsRoot.transform, "RewardsText",
            "", 44f, new Vector2(0.58f, 0.435f), new Vector2(560f, 70f),
            FontStyles.Bold, FeatureUi.NeonAmber, TextAlignmentOptions.Left);
        rewardsText.textWrappingMode = TextWrappingModes.NoWrap;

        rematchButton = FeatureUi.Button(resultsRoot.transform, "RematchButton",
            "REMATCH", new Vector2(0.68f, 0.27f), FeatureUi.NeonRed,
            new Vector2(520f, 108f), 48f);
        FeatureUi.ButtonIcon(rematchButton, "play", Color.white, 54f);
        rematchButton.onClick.AddListener(OnRematchClicked);

        rematchStatusText = FeatureUi.Text(resultsRoot.transform,
            "RematchStatus", "", 34f, new Vector2(0.5f, 0.175f),
            new Vector2(1200f, 56f), FontStyles.Normal, FeatureUi.MutedText);

        resultsRoot.SetActive(false);
    }

    private void SyncResultsVisibility()
    {
        if (resultsRoot == null) return;
        bool show = resultPanelGo != null && resultPanelGo.activeSelf;
        if (resultsRoot.activeSelf != show)
            resultsRoot.SetActive(show);
    }

    /// <summary>Match khatam par scoreboard/MVP/rewards bharo (FeatureHub.OnMatchEnded).</summary>
    private void ShowResultsExtras(string winnerName, bool won)
    {
        if (scoreboardText != null && GameManager.Instance != null)
        {
            Player[] buffer = GameManager.Instance.ScoreboardBuffer;
            int count = GameManager.Instance.FillScoreboard(buffer);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++)
            {
                Player p = buffer[i];
                if (p == null) continue;
                string name = string.IsNullOrEmpty(p.NickName) ? "Player" : p.NickName;
                sb.Append(i + 1).Append(". ").Append(name)
                  .Append("  —  ").Append(GameManager.Instance.GetScore(p));
                if (i == 0 && count > 1) sb.Append("   MVP");
                if (i < count - 1) sb.Append('\n');
            }
            scoreboardText.text = sb.ToString();
        }

        if (resultBannerText != null)
        {
            resultBannerText.text = won ? "VICTORY" : "DEFEAT";
            resultBannerText.color = won ? FeatureUi.NeonAmber : FeatureUi.NeonRed;
        }
        if (rewardsText != null)
            rewardsText.text = won
                ? "+100 coins  •  +150 XP"
                : "+25 coins  •  +50 XP";

        bool isHost = RoomManager.Instance != null && RoomManager.Instance.IsMasterClient;
        if (rematchButton != null)
            rematchButton.interactable = isHost;
        if (rematchStatusText != null)
            rematchStatusText.text = isHost
                ? "Tap REMATCH to play again with the same room."
                : "Waiting for host to start a rematch...";
    }

    private void OnRematchClicked()
    {
        // Sirf host; GameManager.StartMatch khud bhi ye check karta hai
        if (GameManager.Instance != null &&
            RoomManager.Instance != null && RoomManager.Instance.IsMasterClient)
        {
            GameManager.Instance.StartMatch();
        }
    }

    // ------------------------------------------------------------------
    // Practice targets
    // ------------------------------------------------------------------
    private void BuildPracticeUi()
    {
        practiceRoot = FeatureUi.Panel(canvasRoot, "PracticeRoot",
            new Color(0f, 0f, 0f, 0.18f));
        // Panel clicks rokega taaki peeche menu ke button na dab jayein,
        // lekin crosshair/HUD iske upar nahi hai — practice apna FIRE deta hai
        Transform pr = practiceRoot.transform;

        // Upar header card: title + score + hint, camera saaf dikhe
        FeatureUi.Card(pr, "PracticeHeader", new Vector2(0.5f, 0.885f),
            new Vector2(1320f, 190f), FeatureUi.NeonCyanExact);
        FeatureUi.Icon(pr, "practice", new Vector2(0.225f, 0.915f), 64f,
            FeatureUi.NeonCyanExact);
        var title = FeatureUi.Text(pr, "PracticeTitle", "PRACTICE",
            58f, new Vector2(0.40f, 0.915f), new Vector2(520f, 84f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        FeatureUi.Icon(pr, "coin", new Vector2(0.60f, 0.915f), 50f,
            FeatureUi.NeonAmber);
        practiceScoreText = FeatureUi.Text(pr,
            "PracticeScore", "Broken: 0", 40f,
            new Vector2(0.735f, 0.915f), new Vector2(460f, 64f),
            FontStyles.Bold, FeatureUi.NeonAmber, TextAlignmentOptions.Left);
        practiceScoreText.textWrappingMode = TextWrappingModes.NoWrap;
        FeatureUi.Text(pr, "PracticeHint",
            "Aim at a target and tap FIRE.  Each broken target gives 2 coins.",
            31f, new Vector2(0.5f, 0.84f), new Vector2(1240f, 52f),
            FontStyles.Normal, FeatureUi.NeonSilver);

        // Centre aim ring + dot
        var ring = FeatureUi.Box(pr, "PracticeRing",
            new Vector2(0.5f, 0.5f), new Vector2(110f, 110f),
            new Color(0f, 0.851f, 1f, 0.18f));
        FeatureUi.StyleImage(ring, true);
        var ringOutline = ring.gameObject.AddComponent<Outline>();
        ringOutline.effectColor = FeatureUi.NeonCyanExact;
        ringOutline.effectDistance = new Vector2(3f, -3f);
        var dot = FeatureUi.Box(pr, "PracticeDot",
            new Vector2(0.5f, 0.5f), new Vector2(14f, 14f), FeatureUi.NeonRed);
        FeatureUi.StyleImage(dot, true);

        var fireBtn = FeatureUi.Button(pr, "PracticeFireButton",
            "FIRE", new Vector2(0.885f, 0.235f), FeatureUi.NeonRed,
            new Vector2(250f, 250f), 50f);
        var fireImg = fireBtn.GetComponent<Image>();
        if (fireImg != null) FeatureUi.StyleImage(fireImg, true);
        FeatureUi.Icon(fireBtn.transform, "crosshair", new Vector2(0.5f, 0.68f),
            92f, Color.white);
        var fireLabel = fireBtn.GetComponentInChildren<TMP_Text>();
        if (fireLabel != null)
            FeatureUi.Place(fireLabel.gameObject, new Vector2(0.5f, 0.30f),
                new Vector2(220f, 76f));
        fireBtn.onClick.AddListener(PracticeFire);

        var exitBtn = FeatureUi.Button(pr, "PracticeExitButton",
            "EXIT", new Vector2(0.13f, 0.115f), FeatureUi.ButtonDark,
            new Vector2(320f, 104f), 44f);
        FeatureUi.ButtonIcon(exitBtn, "exit", FeatureUi.NeonRed, 52f);
        exitBtn.onClick.AddListener(StopPractice);

        practiceRoot.SetActive(false);
    }

    private void StartPractice()
    {
        if (practiceActive) return;
        practiceActive = true;
        practiceScore = 0;
        UpdatePracticeScore();
        ClosePanel();

        for (int i = 0; i < practiceTargets.Length; i++)
        {
            if (practiceTargets[i] == null)
                practiceTargets[i] = CreatePracticeTarget(i);
            practiceTargets[i].SetActive(true);
            var target = practiceTargets[i].GetComponent<PracticeTarget>();
            if (target != null) target.MoveTo(RandomTargetPosition());
        }
        if (practiceRoot != null)
        {
            practiceRoot.SetActive(true);
            practiceRoot.transform.SetAsLastSibling();
        }
    }

    private void StopPractice()
    {
        if (!practiceActive && (practiceRoot == null || !practiceRoot.activeSelf))
            return;
        practiceActive = false;
        for (int i = 0; i < practiceTargets.Length; i++)
            if (practiceTargets[i] != null)
                practiceTargets[i].SetActive(false);
        if (practiceRoot != null)
            practiceRoot.SetActive(false);
        RefreshMenuChips();
    }

    private GameObject CreatePracticeTarget(int index)
    {
        // Gola nahi — chhota professional drone (Tauheed
        // 30 Dec 2026: circle/ball cheezein hatao). White/black
        // body, laal light, ghumte rotor.
        var go = new GameObject("PracticeTarget" + index);
        var hit = go.AddComponent<SphereCollider>();
        hit.radius = 0.42f;
        Material body = FeatureUi.WorldMaterial(index % 2 == 0
            ? new Color(0.92f, 0.93f, 0.95f)
            : new Color(0.06f, 0.06f, 0.08f));
        Material dark = FeatureUi.WorldMaterial(new Color(0.05f, 0.05f, 0.07f));
        Material red = FeatureUi.WorldMaterial(new Color(1f, 0.08f, 0.08f));
        PracticePart(go.transform, "Body", PrimitiveType.Sphere,
            Vector3.zero, new Vector3(0.52f, 0.28f, 0.62f), body);
        PracticePart(go.transform, "LightStrip", PrimitiveType.Cube,
            new Vector3(0f, -0.05f, 0.30f), new Vector3(0.30f, 0.03f, 0.02f), red);
        PracticePart(go.transform, "Eye", PrimitiveType.Sphere,
            new Vector3(0f, 0.02f, 0.34f), Vector3.one * 0.13f, red);
        float[][] corners = { new[]{-1f,1f}, new[]{1f,1f}, new[]{-1f,-1f}, new[]{1f,-1f} };
        for (int i = 0; i < 4; i++)
        {
            float cx = corners[i][0], cz = corners[i][1];
            var arm = PracticePart(go.transform, "Arm" + i, PrimitiveType.Cube,
                new Vector3(cx * 0.28f, 0.07f, cz * 0.28f),
                new Vector3(0.42f, 0.05f, 0.08f), dark);
            arm.transform.localRotation = Quaternion.Euler(0f, -cx * cz * 45f, 0f);
            var rotor = new GameObject("Rotor" + i);
            rotor.transform.SetParent(go.transform, false);
            rotor.transform.localPosition = new Vector3(cx * 0.42f, 0.16f, cz * 0.42f);
            PracticePart(rotor.transform, "BladeA", PrimitiveType.Cube,
                Vector3.zero, new Vector3(0.48f, 0.01f, 0.05f), dark);
            PracticePart(rotor.transform, "BladeB", PrimitiveType.Cube,
                Vector3.zero, new Vector3(0.05f, 0.01f, 0.48f), dark);
        }
        go.AddComponent<PracticeTarget>();
        return go;
    }

    private static GameObject PracticePart(Transform parent, string name,
        PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().material = mat;
        return go;
    }

    /// <summary>Camera ke saamne, aas-paas ki khaali jagah me target rakho.</summary>
    private Vector3 RandomTargetPosition()
    {
        Camera cam = Camera.main;
        Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        float distance = Random.Range(2.5f, 5f);
        float side = Random.Range(-1.6f, 1.6f);
        float height = Random.Range(-0.4f, 0.9f);
        return origin + forward * distance + right * side + Vector3.up * height;
    }

    private void PracticeFire()
    {
        if (!practiceActive) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        if (GameSettings.HapticsEnabled) Handheld.Vibrate();

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        // Har firing ki awaaz + tracer (Tauheed 30 Dec 2026)
        GameSounds.PlayShoot();
        GunView.Kick();
        // Sensitivity = aim-assist radius: zyada sensitivity, aasan hit
        float radius = 0.04f * GameSettings.Sensitivity;
        bool rayHit = Physics.SphereCast(ray, radius, out RaycastHit hit, 30f);
        Transform gunT = cam.transform.Find("Gun");
        Vector3 muzzle = gunT != null
            ? gunT.TransformPoint(new Vector3(0f, 0.03f, 0.55f))
            : cam.transform.position + cam.transform.forward * 0.4f;
        LaserTracer.Show(muzzle,
            rayHit ? hit.point : ray.GetPoint(30f),
            new Color(0f, 0.85f, 1f));
        if (rayHit)
        {
            var target = hit.collider.GetComponent<PracticeTarget>();
            if (target != null)
            {
                if (target.RegisterHit())
                {
                    practiceScore++;
                    EconomyStore.AddCoins(2);
                    UpdatePracticeScore();
                    target.MoveTo(RandomTargetPosition());
                    CheckAchievementToast();
                }
                return;
            }
        }
    }

    private void UpdatePracticeScore()
    {
        if (practiceScoreText != null)
            practiceScoreText.text = "Broken: " + practiceScore +
                "   •   " + EconomyStore.Coins + " coins";
    }
}
