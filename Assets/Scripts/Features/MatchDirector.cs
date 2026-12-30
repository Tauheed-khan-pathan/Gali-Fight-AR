using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// MatchDirector — dusre feature chunk ka kendra: game modes select,
/// offline bots, power-ups, pause menu, kill streaks, first blood,
/// last-seconds warning, local leaderboard, low-health heartbeat aur
/// respawn shield visual. UI MatchDirector.Ui.cs me hai (runtime par
/// banti hai, FeatureHub jaisa hi pattern — scene wiring nahi chahiye,
/// SceneBuilder component lagata hai aur na ho to ye khud bootstrap
/// ho jata hai).
///
/// Network usool: koi naya Photon call nahi.
/// - Mode/duration GameManager.ConfigureMatch se set hota hai, match
///   purane StartMatch RPC se shuru hota hai.
/// - Kill-target par jeet GameManager.EndMatchWithWinner se jaati hai
///   (wahi purana RpcMatchEnded).
/// - Bots sirf solo match me aate hain (1 player). Dost judte hi bots
///   band — bot network par sync nahi hote, isliye asli multiplayer
///   me unka koi kaam nahi. Host mode chunta hai; doosre phone par
///   mode ka naam sync nahi hota (wahan FFA/Team label dikhta hai).
/// - Power-ups har phone par apne bante hain, effect local lagta hai.
/// </summary>
public partial class MatchDirector : MonoBehaviour
{
    public static MatchDirector Instance { get; private set; }

    private BotSquad squad;
    private PowerUpSpawner powerUps;

    private GaliMode effectiveMode = GaliMode.FreeForAll;
    private bool matchActive;
    private bool soloBots;
    private bool pendingStart;
    private bool paused;
    private bool leaderboardRecorded;

    // Match ke hisaab (har match shuru par zero)
    private int myKills;
    private int opponentKills;          // duel me rival ke kills
    private readonly int[] teamKills = new int[2];
    private int myTeamIndex;
    private int streak;
    private bool firstBloodDone;
    private int lastWarnedSecond = -1;

    /// <summary>
    /// Scene me component na ho (purani scene) to khud ban jao.
    /// SceneBuilder nayi scene me component lagata hi hai.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Object.FindFirstObjectByType<MatchDirector>() == null)
        {
            var go = new GameObject("MatchDirector");
            go.AddComponent<MatchDirector>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        squad = gameObject.AddComponent<BotSquad>();
        powerUps = gameObject.AddComponent<PowerUpSpawner>();
        squad.OnWaveCleared += OnWaveCleared;
        squad.OnWaveStarted += OnWaveStarted;
        powerUps.OnCollected += OnPowerUpCollected;
    }

    private void Start()
    {
        if (!BuildDirectorUi())
        {
            Debug.LogWarning("[MatchDirector] Canvas nahi mila — modes band.");
            enabled = false;
            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchStarted += OnMatchStarted;
            GameManager.Instance.OnMatchEnded += OnMatchEnded;
            GameManager.Instance.OnKillRegistered += OnKillRegistered;
            GameManager.Instance.OnTimerChanged += OnTimerChanged;
            GameManager.Instance.OnScoreboardChanged += OnScoreboardChanged;
        }
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnJoinedRoomEvent += OnJoinedRoom;
            RoomManager.Instance.OnLeftRoomEvent += OnLeftRoom;
            RoomManager.Instance.OnPlayerCountChanged += OnPlayerCountChanged;
            RoomManager.Instance.OnRoomError += OnRoomError;
        }
        ApplySelectedConfig();
        RefreshModeChip();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchStarted -= OnMatchStarted;
            GameManager.Instance.OnMatchEnded -= OnMatchEnded;
            GameManager.Instance.OnKillRegistered -= OnKillRegistered;
            GameManager.Instance.OnTimerChanged -= OnTimerChanged;
            GameManager.Instance.OnScoreboardChanged -= OnScoreboardChanged;
            GameManager.Instance.WinnerOverride = null;
        }
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnJoinedRoomEvent -= OnJoinedRoom;
            RoomManager.Instance.OnLeftRoomEvent -= OnLeftRoom;
            RoomManager.Instance.OnPlayerCountChanged -= OnPlayerCountChanged;
            RoomManager.Instance.OnRoomError -= OnRoomError;
        }
        if (squad != null)
        {
            squad.OnWaveCleared -= OnWaveCleared;
            squad.OnWaveStarted -= OnWaveStarted;
        }
        if (powerUps != null)
            powerUps.OnCollected -= OnPowerUpCollected;
        Time.timeScale = 1f;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        SyncDirectorVisibility();
        ApplySelectedConfig();       // purana START button bhi chuna mode chalaye
        UpdateAnnouncement();
        UpdateEffectChip();
        UpdateLowHealthAndShield();

        // Android back button: panel band karo, warna pause kholo/band karo
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPanelOpen && !paused) ClosePanel();
            else if (matchActive) TogglePause();
        }
    }

    // ------------------------------------------------------------------
    // Mode config + play flow
    // ------------------------------------------------------------------

    /// <summary>Chuna mode GameManager me daalo (match na chal raha ho tab).</summary>
    private void ApplySelectedConfig()
    {
        if (GameManager.Instance == null || GameManager.Instance.MatchRunning) return;
        GameModeCatalog.ModeDef def = GameModeCatalog.SelectedDef;
        GameManager.GameMode mapped = GameModeCatalog.ToGameManagerMode(def.Mode);
        if (GameManager.Instance.Mode != mapped ||
            Mathf.Abs(GameManager.Instance.MatchDuration - def.Duration) > 0.01f)
        {
            GameManager.Instance.ConfigureMatch(mapped, def.Duration);
        }
    }

    /// <summary>Mode screen ka PLAY button.</summary>
    public void PlaySelectedMode()
    {
        if (matchActive)
        {
            ShowToast("Match already running");
            return;
        }
        ClosePanel();
        ApplySelectedConfig();

        if (PhotonNetwork.InRoom)
        {
            if (RoomManager.Instance != null && RoomManager.Instance.IsMasterClient)
                GameManager.Instance.StartMatch();
            else
                ShowToast("Host starts the match - your mode pick is saved");
            return;
        }

        // Room nahi hai: khud banao, judte hi match shuru (solo bots ke saath).
        // Offline stub me ye turant hota hai — ek phone par poora test.
        pendingStart = true;
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.ConnectToServer(PlayerProfileStore.Callsign);
            RoomManager.Instance.CreateRoom();
        }
    }

    private void OnJoinedRoom()
    {
        if (!pendingStart) return;
        pendingStart = false;
        ApplySelectedConfig();
        if (GameManager.Instance != null)
            GameManager.Instance.StartMatch();
    }

    private void OnRoomError(string message)
    {
        // Room banna fail hua to pending auto-start bhool jao, warna
        // agli baar join karte hi bina kahe match shuru ho jayega
        pendingStart = false;
    }

    /// <summary>
    /// FFA score-limit asli multiplayer me: killer ka score property
    /// RPC ke baad bhi aa sakta hai, isliye scoreboard badalne par
    /// bhi check karo (host hi match khatam karega).
    /// </summary>
    private void OnScoreboardChanged()
    {
        if (!matchActive || effectiveMode != GaliMode.FreeForAll) return;
        if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null) return;
        int limit = GameModeCatalog.Modes[(int)effectiveMode].ScoreLimit;
        if (limit <= 0) return;
        foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (GameManager.Instance.GetScore(player) >= limit)
            {
                GameManager.Instance.EndMatchWithWinner(
                    string.IsNullOrEmpty(player.NickName) ? "Player" : player.NickName);
                return;
            }
        }
        RefreshModeChip();
    }

    private void OnLeftRoom()
    {
        pendingStart = false;
        matchActive = false;
        soloBots = false;
        if (squad != null) squad.Stop();
        if (powerUps != null) powerUps.StopSpawning();
        ClosePause(restoreTime: true);
        ClosePanel();
        if (GameManager.Instance != null)
            GameManager.Instance.AbortMatch(); // timer menu me na chale
    }

    private void OnPlayerCountChanged()
    {
        // Beech match me dost jud gaya: bots band (sync nahi hote),
        // match asli players ke saath aage badhega.
        if (matchActive && soloBots && RoomManager.Instance != null &&
            RoomManager.Instance.PlayerCount > 1)
        {
            soloBots = false;
            squad.Stop();
            ShowToast("Friend joined - bots off");
            RefreshModeChip();
        }
    }

    // ------------------------------------------------------------------
    // Match lifecycle
    // ------------------------------------------------------------------

    private void OnMatchStarted()
    {
        bool isHost = RoomManager.Instance != null && RoomManager.Instance.IsMasterClient;
        int playerCount = RoomManager.Instance != null ? RoomManager.Instance.PlayerCount : 1;
        soloBots = playerCount <= 1;

        // Host/solo par chuna mode pakka hai. Doosre phone par mode sync
        // nahi hota, isliye wahan GameManager wala FFA/Team hi sach hai.
        if (isHost || soloBots)
            effectiveMode = GameModeCatalog.Selected;
        else
            effectiveMode = GameManager.Instance != null &&
                            GameManager.Instance.Mode == GameManager.GameMode.Team
                ? GaliMode.TeamBattle
                : GaliMode.FreeForAll;

        matchActive = true;
        leaderboardRecorded = false;
        myKills = 0;
        opponentKills = 0;
        teamKills[0] = 0;
        teamKills[1] = 0;
        streak = 0;
        firstBloodDone = false;
        lastWarnedSecond = -1;
        int myActor = MyActor();
        myTeamIndex = GameManager.Instance != null
            ? GameManager.Instance.GetTeam(myActor) : -1;
        if (myTeamIndex < 0) myTeamIndex = 0;

        ClosePanel();
        ClosePause(restoreTime: true);

        Transform camera = Camera.main != null ? Camera.main.transform : null;
        GameModeCatalog.ModeDef def = GameModeCatalog.Modes[(int)effectiveMode];
        if (soloBots)
            squad.StartMatch(def, GameModeCatalog.Difficulty, camera);
        else
            squad.Stop();
        // Power-up gole/dabbe band (Tauheed 30 Dec 2026: drones ke
        // alawa circle/square cheezein hatao, sirf professional
        // drone dikhen). Code rakha hai, spawn nahi hoga.
        powerUps.StopSpawning();

        if (GameManager.Instance != null)
            GameManager.Instance.WinnerOverride = ComputeWinnerOverride;

        RefreshModeChip();
        ShowAnnouncement(def.Name, def.Objective, 2.6f);
        GameSounds.PlayAnnouncement(1);
    }

    private void OnMatchEnded(string winnerName)
    {
        RecordLeaderboardOnce();
        matchActive = false;
        soloBots = false;
        squad.Stop();
        powerUps.StopSpawning();
        ClosePause(restoreTime: true);
        ClosePanel();
        HideAnnouncement();
        if (GameManager.Instance != null)
            GameManager.Instance.WinnerOverride = null;

        if (!string.IsNullOrEmpty(winnerName) && winnerName == MyName())
            GameSounds.PlayAnnouncement(4);
    }

    /// <summary>
    /// Timer khatam par winner (GameManager poochta hai). Jahan purana
    /// score hisaab sahi hai wahan null — wahi chalega.
    /// </summary>
    private string ComputeWinnerOverride()
    {
        if (!matchActive) return null;
        switch (effectiveMode)
        {
            case GaliMode.FreeForAll:
            {
                if (!soloBots) return null;
                int myScore = MyScore();
                string bestBot = null;
                int bestBotScore = 0;
                for (int i = 0; i < BotSquad.MaxBots; i++)
                {
                    if (BotOpponent.TryGetByActor(BotSquad.ActorBase + i, out BotOpponent bot) &&
                        bot.gameObject.activeSelf && bot.Kills * 100 > bestBotScore)
                    {
                        bestBotScore = bot.Kills * 100;
                        bestBot = bot.DisplayName;
                    }
                }
                if (bestBot != null && bestBotScore > myScore) return bestBot;
                if (bestBot != null && bestBotScore == myScore && myScore > 0) return "Draw!";
                return null;
            }
            case GaliMode.TeamBattle:
            {
                if (!soloBots) return null; // asli MP me team score sahi hai
                if (teamKills[0] == teamKills[1]) return "Draw!";
                return teamKills[0] > teamKills[1] ? "Team A" : "Team B";
            }
            case GaliMode.Duel:
            {
                if (myKills == opponentKills) return "Draw!";
                return myKills > opponentKills ? MyName() : RivalName();
            }
            case GaliMode.BotPractice:
                return MyName(); // practice poori — result apna score/wave hai
            default:
                return null;
        }
    }

    // ------------------------------------------------------------------
    // Kills: streaks, first blood, win conditions
    // ------------------------------------------------------------------

    private void OnKillRegistered(int victimActor, int killerActor)
    {
        if (!matchActive) return;
        int myActor = MyActor();

        if (BotOpponent.TryGetByActor(killerActor, out BotOpponent killerBot))
            killerBot.Kills++;

        if (!firstBloodDone && killerActor != victimActor)
        {
            firstBloodDone = true;
            ShowAnnouncement("FIRST BLOOD",
                NameOf(killerActor) + " strikes first", 2f);
            GameSounds.PlayAnnouncement(2);
        }

        if (killerActor == myActor && victimActor != myActor)
        {
            myKills++;
            streak++;
            GameSounds.PlayKill();
            if (streak >= 2)
            {
                ShowAnnouncement(StreakTitle(streak),
                    streak + " eliminations in a row", 2f);
                GameSounds.PlayAnnouncement(Mathf.Min(streak, 5));
            }
        }
        if (victimActor == myActor)
        {
            streak = 0;
            if (killerActor != myActor) opponentKills++;
        }

        if (effectiveMode == GaliMode.TeamBattle && killerActor != victimActor)
        {
            int team = TeamIndexOf(killerActor);
            if (team >= 0) teamKills[team]++;
        }

        RefreshModeChip();
        CheckWinConditions(killerActor);
    }

    private static string StreakTitle(int streak)
    {
        switch (streak)
        {
            case 2: return "DOUBLE STRIKE";
            case 3: return "TRIPLE STRIKE";
            case 4: return "QUAD STRIKE";
            default: return "GALI RAMPAGE";
        }
    }

    /// <summary>Kill-target / score-limit poora hua to host match khatam kare.</summary>
    private void CheckWinConditions(int lastKillerActor)
    {
        if (!PhotonNetwork.IsMasterClient) return;
        GameModeCatalog.ModeDef def = GameModeCatalog.Modes[(int)effectiveMode];

        switch (effectiveMode)
        {
            case GaliMode.Duel:
                if (myKills >= def.KillTarget)
                    GameManager.Instance.EndMatchWithWinner(MyName());
                else if (opponentKills >= def.KillTarget)
                    GameManager.Instance.EndMatchWithWinner(RivalName());
                break;

            case GaliMode.TeamBattle:
                if (teamKills[0] >= def.KillTarget)
                    GameManager.Instance.EndMatchWithWinner("Team A");
                else if (teamKills[1] >= def.KillTarget)
                    GameManager.Instance.EndMatchWithWinner("Team B");
                break;

            case GaliMode.FreeForAll:
                if (def.ScoreLimit > 0 && MyScore() >= def.ScoreLimit)
                {
                    GameManager.Instance.EndMatchWithWinner(MyName());
                }
                else if (soloBots && def.ScoreLimit > 0 &&
                         BotOpponent.TryGetByActor(lastKillerActor, out BotOpponent bot) &&
                         bot.Kills * 100 >= def.ScoreLimit)
                {
                    GameManager.Instance.EndMatchWithWinner(bot.DisplayName);
                }
                break;
        }
    }

    /// <summary>Killer kis team ka hai (bot saathi/dushman bhi ginna hai).</summary>
    private int TeamIndexOf(int actorNumber)
    {
        if (BotOpponent.TryGetByActor(actorNumber, out BotOpponent bot))
            return bot.TeamId == 0 ? myTeamIndex : 1 - myTeamIndex;
        return GameManager.Instance != null
            ? GameManager.Instance.GetTeam(actorNumber) : -1;
    }

    // ------------------------------------------------------------------
    // Timer warning, waves, power-ups
    // ------------------------------------------------------------------

    private void OnTimerChanged(float remaining)
    {
        if (!matchActive) return;
        int seconds = Mathf.CeilToInt(remaining);
        if (seconds <= 0 || seconds > 10 || seconds == lastWarnedSecond) return;
        lastWarnedSecond = seconds;

        if (seconds == 10)
        {
            ShowAnnouncement("10 SECONDS LEFT",
                GameModeCatalog.Modes[(int)effectiveMode].Objective, 1.8f);
            GameSounds.PlayCountdownTick(false);
        }
        else if (seconds <= 3)
        {
            ShowAnnouncement(seconds.ToString(), "", 0.9f);
            GameSounds.PlayCountdownTick(seconds == 1);
        }
        else if (seconds <= 5)
        {
            GameSounds.PlayCountdownTick(false);
        }
    }

    private void OnWaveStarted(int wave)
    {
        RefreshModeChip();
        if (wave > 1 && matchActive)
        {
            ShowAnnouncement("WAVE " + wave, "Drones incoming", 1.8f);
            GameSounds.PlayAnnouncement(1);
        }
    }

    private void OnWaveCleared(int wave)
    {
        if (!matchActive) return;
        EconomyStore.AddCoins(20);
        PlayerHealth local = PlayerRegistry.Local;
        if (local != null) local.Heal(25);
        ShowAnnouncement("WAVE " + wave + " CLEAR", "+20 coins  -  +25 health", 2.2f);
        GameSounds.PlayWaveClear();
        RefreshModeChip();
    }

    private void OnPowerUpCollected(PowerUpKind kind)
    {
        ShowToast(PowerUpSpawner.LabelFor(kind));
        GameSounds.PlayPowerUp();
        RefreshEffectChip(force: true);
    }

    // ------------------------------------------------------------------
    // Pause (UI MatchDirector.Ui.cs me, haalat yahan)
    // ------------------------------------------------------------------

    public void TogglePause()
    {
        if (paused) ResumeFromPause();
        else OpenPause();
    }

    public void OpenPause()
    {
        if (!matchActive || paused) return;
        paused = true;
        // Solo/bots me duniya rukegi. Asli multiplayer me match sabke
        // liye chalta rahega — wahan time rokna timer bigaad dega.
        if (RoomManager.Instance == null || RoomManager.Instance.PlayerCount <= 1)
            Time.timeScale = 0f;
        BuildPausePanel();
    }

    public void ResumeFromPause()
    {
        ClosePause(restoreTime: true);
        ClosePanel();
    }

    private void ClosePause(bool restoreTime)
    {
        paused = false;
        if (restoreTime) Time.timeScale = 1f;
    }

    /// <summary>Pause se menu: match chhodo, record save karo, saaf-suthra bahar.</summary>
    public void QuitToMenu()
    {
        RecordLeaderboardOnce(); // beech me chhoda match bhi record me aaye
        matchActive = false;
        soloBots = false;
        squad.Stop();
        powerUps.StopSpawning();
        ClosePause(restoreTime: true);
        ClosePanel();
        HideAnnouncement();
        if (GameManager.Instance != null)
            GameManager.Instance.AbortMatch(); // timer menu me na chale

        if (PhotonNetwork.InRoom && RoomManager.Instance != null)
            RoomManager.Instance.LeaveRoom(); // UIManager menu khud dikhayega
        else if (UIManager.Instance != null)
            UIManager.Instance.ShowMenu();
    }

    // ------------------------------------------------------------------
    // Leaderboard + chhote helpers
    // ------------------------------------------------------------------

    private void RecordLeaderboardOnce()
    {
        if (!matchActive || leaderboardRecorded) return;
        leaderboardRecorded = true;
        int wave = effectiveMode == GaliMode.BotPractice ? squad.Wave : 0;
        int rank = LeaderboardStore.Record(MyScore(), myKills, wave,
            GameModeCatalog.Modes[(int)effectiveMode].Name);
        if (rank >= 0 && MyScore() > 0)
            ShowToast("Leaderboard rank #" + (rank + 1) + " on this phone");
    }

    private static int MyActor()
    {
        return PhotonNetwork.LocalPlayer != null
            ? PhotonNetwork.LocalPlayer.ActorNumber : -1;
    }

    private static string MyName()
    {
        string name = PhotonNetwork.NickName;
        if (string.IsNullOrEmpty(name)) name = PlayerProfileStore.Callsign;
        return string.IsNullOrEmpty(name) ? "Player" : name;
    }

    private int MyScore()
    {
        if (GameManager.Instance == null || PhotonNetwork.LocalPlayer == null) return 0;
        return GameManager.Instance.GetScore(PhotonNetwork.LocalPlayer);
    }

    private string NameOf(int actorNumber)
    {
        string botName = BotOpponent.NameOf(actorNumber);
        if (botName != null) return botName;
        if (PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.Players.TryGetValue(actorNumber, out Player player) &&
            !string.IsNullOrEmpty(player.NickName))
            return player.NickName;
        return "Player " + actorNumber;
    }

    /// <summary>Duel ka rival: solo me bot, warna room ka doosra player.</summary>
    private string RivalName()
    {
        if (soloBots)
        {
            for (int i = 0; i < BotSquad.MaxBots; i++)
                if (BotOpponent.TryGetByActor(BotSquad.ActorBase + i, out BotOpponent bot) &&
                    bot.IsHostileToPlayer)
                    return bot.DisplayName;
        }
        if (PhotonNetwork.CurrentRoom != null)
        {
            foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
                if (player.ActorNumber != MyActor() && !string.IsNullOrEmpty(player.NickName))
                    return player.NickName;
        }
        return "Rival";
    }

    private void ShowToast(string message)
    {
        if (FeatureHub.Instance != null)
            FeatureHub.Instance.ShowToast(message);
    }
}
