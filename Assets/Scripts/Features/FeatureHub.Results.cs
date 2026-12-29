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
        resultsRoot = new GameObject("FeatureResultsRoot", typeof(RectTransform));
        resultsRoot.transform.SetParent(canvasRoot, false);
        FeatureUi.Stretch(resultsRoot);

        resultBannerText = FeatureUi.Text(resultsRoot.transform, "ResultBanner",
            "", 110f, new Vector2(0.5f, 0.93f), new Vector2(1200f, 150f),
            FontStyles.Bold, FeatureUi.Gold);
        scoreboardText = FeatureUi.Text(resultsRoot.transform, "ScoreboardText",
            "", 44f, new Vector2(0.5f, 0.80f), new Vector2(900f, 300f),
            FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        rewardsText = FeatureUi.Text(resultsRoot.transform, "RewardsText",
            "", 42f, new Vector2(0.5f, 0.505f), new Vector2(900f, 80f),
            FontStyles.Bold, FeatureUi.Gold);

        rematchButton = FeatureUi.Button(resultsRoot.transform, "RematchButton",
            "REMATCH", new Vector2(0.5f, 0.30f), FeatureUi.FightRed,
            new Vector2(560f, 120f), 48f);
        rematchButton.onClick.AddListener(OnRematchClicked);

        rematchStatusText = FeatureUi.Text(resultsRoot.transform,
            "RematchStatus", "", 36f, new Vector2(0.5f, 0.225f),
            new Vector2(900f, 70f), FontStyles.Normal,
            new Color(0.85f, 0.85f, 0.9f));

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
            resultBannerText.color = won ? FeatureUi.Gold : FeatureUi.FightRed;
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

        FeatureUi.Text(practiceRoot.transform, "PracticeTitle", "PRACTICE",
            64f, new Vector2(0.5f, 0.93f), new Vector2(700f, 100f),
            FontStyles.Bold, FeatureUi.NeonCyan);
        practiceScoreText = FeatureUi.Text(practiceRoot.transform,
            "PracticeScore", "Targets broken: 0", 44f,
            new Vector2(0.5f, 0.875f), new Vector2(800f, 80f), FontStyles.Bold);
        FeatureUi.Text(practiceRoot.transform, "PracticeHint",
            "Aim the centre of your screen at a target and tap FIRE.\n" +
            "Each broken target gives 2 coins.",
            38f, new Vector2(0.5f, 0.80f), new Vector2(950f, 130f));

        // Centre aim dot
        FeatureUi.Box(practiceRoot.transform, "PracticeDot",
            new Vector2(0.5f, 0.5f), new Vector2(14f, 14f), FeatureUi.FightRed);

        var fireBtn = FeatureUi.Button(practiceRoot.transform, "PracticeFireButton",
            "FIRE", new Vector2(0.83f, 0.24f), FeatureUi.FightRed,
            new Vector2(240f, 240f), 52f);
        fireBtn.onClick.AddListener(PracticeFire);

        var exitBtn = FeatureUi.Button(practiceRoot.transform, "PracticeExitButton",
            "EXIT", new Vector2(0.17f, 0.10f), FeatureUi.ButtonDark,
            new Vector2(300f, 110f), 44f);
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
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "PracticeTarget" + index;
        go.transform.localScale = Vector3.one * 0.35f;
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material.color = index % 2 == 0
                ? FeatureUi.NeonCyan : FeatureUi.Gold;
        go.AddComponent<PracticeTarget>();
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
        // Sensitivity = aim-assist radius: zyada sensitivity, aasan hit
        float radius = 0.04f * GameSettings.Sensitivity;
        if (Physics.SphereCast(ray, radius, out RaycastHit hit, 30f))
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
            practiceScoreText.text = "Targets broken: " + practiceScore +
                "   •   Coins: " + EconomyStore.Coins;
    }
}
