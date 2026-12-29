using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;

/// <summary>
/// GameManager — match ka timer, score, team aur jeet-haar sambhalta hai.
/// Master client timer chalata hai aur RPC se sabko sync rakhta hai.
/// Score har player ki Photon custom property ("s") me rehta hai,
/// taaki scoreboard sabke phone par ek jaisa dikhe.
///
/// PERFORMANCE TECHNIQUE (DSA):
/// - LINQ bilkul nahi. OrderBy/Where/Sum har call par iterator + list
///   banate hain (allocation). Yahan sab manual loop hai.
/// - PhotonNetwork.PlayerList KABHI istemaal nahi karte — wo har call par
///   naya Player[] array banata hai. CurrentRoom.Players Dictionary ko
///   seedha iterate karte hain, enumerator struct hai, allocation zero.
/// - Scoreboard: pehle se bane buffer (Player[6] + int[6]) me insertion
///   sort. n zyada se zyada 6 hai, isliye O(n^2) insertion sort yahan
///   sabse tez hai (chhote n par quicksort se bhi tez, aur zero allocation).
/// - Winner dhundhna: ek hi pass me max scan O(n), sort karne ki zaroorat nahi.
/// - Team lookup Dictionary&lt;int,int&gt; se O(1) — har goli par check hota hai.
/// - Timer event sirf second badalne par fire hota hai (pehle har frame
///   fire hota tha, UI har frame text set karta tha — string allocation
///   har frame). Ab UI second me ek baar update hota hai.
/// - Score property: chhoti key "s", Hashtable reuse, sirf badlaav par send.
/// - Host beech match me chala jaye to naya master timer sambhal leta hai
///   (OnMasterClientSwitched). Sirf 1 player bache to match khud khatam.
/// </summary>
public class GameManager : MonoBehaviourPunCallbacks
{
    public static GameManager Instance { get; private set; }

    public enum GameMode { FreeForAll, Team }

    // Custom property key — chhoti rakho, har update me network par jaati hai
    public const string ScoreKey = "s";

    private const int MaxPlayers = 6;

    [Header("Match settings")]
    [SerializeField] private float matchDuration = 300f;   // 5 minute
    [SerializeField] private int pointsPerKill = 100;
    [SerializeField] private GameMode mode = GameMode.FreeForAll;

    public bool MatchRunning { get; private set; }
    public float TimeRemaining { get; private set; }
    public GameMode Mode => mode;
    public float MatchDuration => matchDuration;
    public int PointsPerKill => pointsPerKill;

    /// <summary>
    /// Mode select screen (MatchDirector) match shuru hone se pehle
    /// mode + duration yahan set karta hai. Match chalte hue kuch
    /// nahi badlega. Network par kuch nahi jaata — StartMatch ka
    /// purana RPC hi duration/mode sabko bhejta hai.
    /// </summary>
    public void ConfigureMatch(GameMode newMode, float duration)
    {
        if (MatchRunning) return;
        mode = newMode;
        matchDuration = Mathf.Clamp(duration, 30f, 599f);
        TimeRemaining = matchDuration;
    }

    /// <summary>
    /// Timer khatam hone par winner ka naam bahar se dena ho to
    /// MatchDirector ye set karta hai (bots wale solo match me bot ka
    /// score Photon property me nahi hota, isliye yahan ginna padta
    /// hai). Null/empty return = purana score wala hisaab.
    /// </summary>
    public Func<string> WinnerOverride;

    /// <summary>
    /// Kill-target poora hone par (duel first-to-5, team first-to-15)
    /// host match yahin se khatam karta hai. Wahi purana RpcMatchEnded
    /// sabko jaata hai — naya network path nahi bana.
    /// </summary>
    public void EndMatchWithWinner(string winnerName)
    {
        if (!MatchRunning || !PhotonNetwork.IsMasterClient) return;
        MatchRunning = false;
        photonView.RPC(nameof(RpcMatchEnded), RpcTarget.All,
            string.IsNullOrEmpty(winnerName) ? "Draw!" : winnerName);
    }

    public event Action OnMatchStarted;
    public event Action<float> OnTimerChanged;             // bacha hua time (seconds, 1x/second)
    public event Action OnScoreboardChanged;
    public event Action<string> OnMatchEnded;              // winner ka naam
    public event Action<int, int> OnKillRegistered;        // (victimActor, killerActor) — kill feed/stats

    // Team mode: actorNumber -> team (0 ya 1), lookup O(1)
    private readonly Dictionary<int, int> playerTeams = new Dictionary<int, int>(MaxPlayers);

    // Scoreboard ke pehle se bane buffer — har call par nayi list nahi banti
    private readonly Player[] scoreboardPlayers = new Player[MaxPlayers];
    private readonly int[] scoreboardScores = new int[MaxPlayers];

    // Team sync ke buffer (RPC ko array chahiye, lekin har baar naya nahi banayenge
    // jitna ho sake — Photon array ko serialize karta hai, size exact hona chahiye,
    // isliye ye match me ek baar bante hain, gameplay loop me nahi)
    private int lastShownSecond = -1;

    // Reuse hone wala Hashtable + aakhri bheja score
    private readonly ExitGames.Client.Photon.Hashtable scoreProps =
        new ExitGames.Client.Photon.Hashtable();
    private int lastSyncedScore = int.MinValue;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        TimeRemaining = matchDuration;
    }

    /// <summary>
    /// Match shuru karo. Sirf master client (room banane wala) call karega;
    /// RPC se sabke phone par ek saath shuru hoga.
    /// </summary>
    public void StartMatch()
    {
        if (MatchRunning) return; // double-tap START se score reset na ho
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
        AssignTeams();
        photonView.RPC(nameof(RpcStartMatch), RpcTarget.All, matchDuration, (int)mode);
    }

    [PunRPC]
    private void RpcStartMatch(float duration, int modeInt)
    {
        mode = (GameMode)modeInt;
        TimeRemaining = duration;
        MatchRunning = true;
        lastShownSecond = -1;

        // Apna score zero se shuru karo, health full karo
        SetMyScore(0);
        if (PlayerRegistry.Local != null)
            PlayerRegistry.Local.ResetHealth();

        OnMatchStarted?.Invoke();
        OnTimerChanged?.Invoke(TimeRemaining);
        OnScoreboardChanged?.Invoke();
        Debug.Log($"[GameManager] Match shuru! Mode: {mode}, Time: {duration}s");
    }

    private void Update()
    {
        if (!MatchRunning) return;

        TimeRemaining -= Time.deltaTime;

        if (PhotonNetwork.IsMasterClient)
        {
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                EndMatch();
                return;
            }
        }
        else if (TimeRemaining < 0f)
        {
            // Master ka sync aane tak 0 par roko (negative timer nahi dikhega)
            TimeRemaining = 0f;
        }

        // UI ko sirf second badalne par khabar do — har frame nahi.
        // Master usi pal baakiyon ko timer sync bhejta hai (1 RPC/second).
        int shownSecond = Mathf.CeilToInt(TimeRemaining);
        if (shownSecond != lastShownSecond)
        {
            lastShownSecond = shownSecond;
            OnTimerChanged?.Invoke(TimeRemaining);

            if (PhotonNetwork.IsMasterClient)
                photonView.RPC(nameof(RpcSyncTimer), RpcTarget.Others, TimeRemaining);
        }
    }

    [PunRPC]
    private void RpcSyncTimer(float remaining)
    {
        TimeRemaining = remaining;
    }

    /// <summary>PlayerHealth batata hai: victim mara, killer ne maara.</summary>
    /// <summary>Match beech me chhoda: timer/result menu par na khule.</summary>
    public void AbortMatch()
    {
        MatchRunning = false;
        WinnerOverride = null;
    }

    public void RegisterKill(int victimActorNumber, int killerActorNumber)
    {
        if (!MatchRunning || PhotonNetwork.LocalPlayer == null) return;
        // Score sirf killer ke apne phone par badhega (uska property hai)
        if (killerActorNumber == PhotonNetwork.LocalPlayer.ActorNumber &&
            killerActorNumber != victimActorNumber)
        {
            SetMyScore(GetScore(PhotonNetwork.LocalPlayer) + pointsPerKill);
        }
        OnScoreboardChanged?.Invoke();
        OnKillRegistered?.Invoke(victimActorNumber, killerActorNumber);
    }

    private void EndMatch()
    {
        MatchRunning = false;

        // Bots wale solo match me winner bahar se aata hai (upar dekho)
        string overrideWinner = WinnerOverride != null ? WinnerOverride() : null;
        if (!string.IsNullOrEmpty(overrideWinner))
        {
            photonView.RPC(nameof(RpcMatchEnded), RpcTarget.All, overrideWinner);
            return;
        }

        string winnerName;
        if (mode == GameMode.Team)
        {
            int team0 = TeamScore(0), team1 = TeamScore(1);
            winnerName = team0 == team1 ? "Draw!" : (team0 > team1 ? "Team A" : "Team B");
        }
        else
        {
            // Ek hi pass me sabse zyada score wala — sort ki zaroorat nahi, O(n)
            Player best = null;
            int bestScore = int.MinValue;
            bool tie = false;

            foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
            {
                int score = GetScore(player);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = player;
                    tie = false;
                }
                else if (score == bestScore)
                {
                    tie = true;
                }
            }

            winnerName = best == null ? "—" : (tie ? "Draw!" : best.NickName);
        }

        photonView.RPC(nameof(RpcMatchEnded), RpcTarget.All, winnerName);
    }

    [PunRPC]
    private void RpcMatchEnded(string winnerName)
    {
        MatchRunning = false;
        Debug.Log($"[GameManager] Match khatam. Winner: {winnerName}");
        OnMatchEnded?.Invoke(winnerName);
    }

    // ---------- Host chala jaye / player chala jaye ----------

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        // Naya host timer sambhalega — turant ek sync bhej do taaki
        // sabke timer ek line par aa jayein
        if (MatchRunning && PhotonNetwork.IsMasterClient)
        {
            Debug.Log("[GameManager] Naya host bana, timer sambhal liya.");
            photonView.RPC(nameof(RpcSyncTimer), RpcTarget.Others, TimeRemaining);
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        OnScoreboardChanged?.Invoke();

        // Match ke beech sirf 1 player bacha to match khatam kar do,
        // warna wo akela timer khatam hone ka intezaar karta rahega
        if (MatchRunning && PhotonNetwork.IsMasterClient &&
            PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount < 2)
        {
            EndMatch();
        }
    }

    // ---------- Score helpers ----------

    public int GetScore(Player player)
    {
        if (player.CustomProperties.TryGetValue(ScoreKey, out object value) && value is int score)
            return score;
        return 0;
    }

    private void SetMyScore(int score)
    {
        if (score == lastSyncedScore) return; // badlaav nahi to network par kuch nahi
        lastSyncedScore = score;
        scoreProps[ScoreKey] = score;
        PhotonNetwork.LocalPlayer.SetCustomProperties(scoreProps);
        OnScoreboardChanged?.Invoke();
    }

    /// <summary>
    /// Scoreboard ko diye hue buffer me score ke hisaab se sorted bharo.
    /// Return: kitne player bhare. Buffer kam se kam 6 ka hona chahiye.
    /// Insertion sort: n ≤ 6 par sabse tez, aur nayi list nahi banti.
    /// </summary>
    public int FillScoreboard(Player[] buffer)
    {
        if (buffer == null || PhotonNetwork.CurrentRoom == null) return 0;
        int count = 0;
        foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (count >= buffer.Length) break;
            buffer[count] = player;
            scoreboardScores[count] = GetScore(player);
            count++;
        }

        // Insertion sort (descending) — scores saath-saath ghumte hain
        // taaki sort ke beech Dictionary lookup dobara na ho
        for (int i = 1; i < count; i++)
        {
            Player player = buffer[i];
            int score = scoreboardScores[i];
            int j = i - 1;
            while (j >= 0 && scoreboardScores[j] < score)
            {
                buffer[j + 1] = buffer[j];
                scoreboardScores[j + 1] = scoreboardScores[j];
                j--;
            }
            buffer[j + 1] = player;
            scoreboardScores[j + 1] = score;
        }

        return count;
    }

    /// <summary>Apna ready-made buffer chahiye to ye istemaal karo.</summary>
    public Player[] ScoreboardBuffer => scoreboardPlayers;

    // ---------- Team helpers ----------

    private void AssignTeams()
    {
        playerTeams.Clear();
        if (mode != GameMode.Team || PhotonNetwork.CurrentRoom == null) return;

        // Players ko actor number ke order me rakho (taaki team har baar
        // ek jaisi bane), phir baari-baari A, B, A, B.
        // Buffer reuse hota hai, LINQ OrderBy nahi.
        int count = 0;
        foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (count >= MaxPlayers) break;
            scoreboardPlayers[count++] = player;
        }

        // Insertion sort by ActorNumber (n ≤ 6)
        for (int i = 1; i < count; i++)
        {
            Player player = scoreboardPlayers[i];
            int j = i - 1;
            while (j >= 0 && scoreboardPlayers[j].ActorNumber > player.ActorNumber)
            {
                scoreboardPlayers[j + 1] = scoreboardPlayers[j];
                j--;
            }
            scoreboardPlayers[j + 1] = player;
        }

        int[] actorNumbers = new int[count];
        int[] teams = new int[count];
        for (int i = 0; i < count; i++)
        {
            int actor = scoreboardPlayers[i].ActorNumber;
            int team = i % 2;
            playerTeams[actor] = team;
            actorNumbers[i] = actor;
            teams[i] = team;
        }

        // Teams sabko bhejo (match me ek baar ka RPC hai)
        photonView.RPC(nameof(RpcSyncTeams), RpcTarget.All, actorNumbers, teams);
    }

    [PunRPC]
    private void RpcSyncTeams(int[] actorNumbers, int[] teams)
    {
        playerTeams.Clear();
        for (int i = 0; i < actorNumbers.Length; i++)
            playerTeams[actorNumbers[i]] = teams[i];
    }

    /// <summary>Team mode me ye player mera teammate hai kya? (goli nahi lagegi) — O(1)</summary>
    public bool IsTeammate(int otherActorNumber)
    {
        if (mode != GameMode.Team) return false;
        int myActor = PhotonNetwork.LocalPlayer.ActorNumber;
        return playerTeams.TryGetValue(myActor, out int myTeam) &&
               playerTeams.TryGetValue(otherActorNumber, out int otherTeam) &&
               myTeam == otherTeam;
    }

    /// <summary>Is player ki team (0/1), team mode na ho ya pata na ho to -1.</summary>
    public int GetTeam(int actorNumber)
    {
        if (mode != GameMode.Team) return -1;
        return playerTeams.TryGetValue(actorNumber, out int team) ? team : -1;
    }

    /// <summary>Team ka kul score (HUD/mode rules ke liye).</summary>
    public int TeamScoreOf(int team) => TeamScore(team);

    private int TeamScore(int team)
    {
        if (PhotonNetwork.CurrentRoom == null) return 0;
        int total = 0;
        foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (playerTeams.TryGetValue(player.ActorNumber, out int t) && t == team)
                total += GetScore(player);
        }
        return total;
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey(ScoreKey))
            OnScoreboardChanged?.Invoke();
    }
}
