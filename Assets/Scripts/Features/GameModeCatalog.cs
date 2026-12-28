using UnityEngine;

/// <summary>
/// GameModeCatalog — 4 game modes ki definition aur saved selection.
/// FFA / Team Battle / 1v1 Duel / Bot Practice (waves).
///
/// Network note: GameManager ke paas sirf 2 mode hain (FreeForAll, Team)
/// aur wahi RPC se sync hote hain. Duel aur Practice bhi GameManager me
/// FreeForAll hi chalte hain — unke khaas rules (first-to-5, waves)
/// MatchDirector local par lagata hai aur jeet GameManager ke existing
/// match-end RPC se hi ghoshit hoti hai. Koi naya Photon call nahi.
/// Host jo mode chunta hai wahi match banta hai; doosre phone par mode
/// ka naam sync nahi hota (uske liye network chahiye hoga) — wahan
/// GameManager wala FFA/Team label dikhta hai.
/// </summary>
public enum GaliMode
{
    FreeForAll = 0,
    TeamBattle = 1,
    Duel = 2,
    BotPractice = 3,
}

public enum BotDifficulty
{
    Easy = 0,
    Normal = 1,
    Hard = 2,
}

public static class GameModeCatalog
{
    public struct ModeDef
    {
        public GaliMode Mode;
        public string Name;
        public string Blurb;
        public string Objective;
        public float Duration;        // seconds
        public int KillTarget;        // 0 = sirf timer/score
        public int ScoreLimit;        // 0 = koi limit nahi
        public int EnemyBots;         // solo me kitne dushman bot
        public int AllyBots;          // solo team mode me saathi bot
    }

    public static readonly ModeDef[] Modes =
    {
        new ModeDef
        {
            Mode = GaliMode.FreeForAll, Name = "FREE FOR ALL",
            Blurb = "Everyone against everyone. Most points wins.",
            Objective = "Most points wins - first to 1000 ends it early",
            Duration = 300f, KillTarget = 0, ScoreLimit = 1000,
            EnemyBots = 4, AllyBots = 0,
        },
        new ModeDef
        {
            Mode = GaliMode.TeamBattle, Name = "TEAM BATTLE 3v3",
            Blurb = "Cyan team vs Red team. No friendly fire.",
            Objective = "First team to 15 eliminations wins",
            Duration = 300f, KillTarget = 15, ScoreLimit = 0,
            EnemyBots = 3, AllyBots = 2,
        },
        new ModeDef
        {
            Mode = GaliMode.Duel, Name = "1v1 DUEL",
            Blurb = "One rival, nowhere to hide.",
            Objective = "First to 5 eliminations wins",
            Duration = 180f, KillTarget = 5, ScoreLimit = 0,
            EnemyBots = 1, AllyBots = 0,
        },
        new ModeDef
        {
            Mode = GaliMode.BotPractice, Name = "BOT PRACTICE",
            Blurb = "Waves of training drones. Survive and score.",
            Objective = "Clear waves - how far can you go?",
            // 9:59 — HUD timer ki string cache 9:59 tak hi hai,
            // isse zyada rakha to timer text update hi nahi hoga.
            Duration = 599f, KillTarget = 0, ScoreLimit = 0,
            EnemyBots = 3, AllyBots = 0,
        },
    };

    private const string KeyMode = "gf_mode_selected";
    private const string KeyDifficulty = "gf_bot_difficulty";

    public static GaliMode Selected
    {
        get
        {
            int i = Mathf.Clamp(PlayerPrefs.GetInt(KeyMode, 0), 0, Modes.Length - 1);
            return (GaliMode)i;
        }
    }

    public static ModeDef SelectedDef => Modes[(int)Selected];

    public static void Select(GaliMode mode)
    {
        PlayerPrefs.SetInt(KeyMode, (int)mode);
        PlayerPrefs.Save();
    }

    public static BotDifficulty Difficulty
    {
        get
        {
            int i = Mathf.Clamp(PlayerPrefs.GetInt(KeyDifficulty, 1), 0, 2);
            return (BotDifficulty)i;
        }
    }

    public static void SetDifficulty(BotDifficulty difficulty)
    {
        PlayerPrefs.SetInt(KeyDifficulty, (int)difficulty);
        PlayerPrefs.Save();
    }

    public static string DifficultyName(BotDifficulty difficulty)
    {
        switch (difficulty)
        {
            case BotDifficulty.Easy: return "EASY";
            case BotDifficulty.Hard: return "HARD";
            default: return "NORMAL";
        }
    }

    /// <summary>GameManager ke 2-mode system me ye mode kaise chalega.</summary>
    public static GameManager.GameMode ToGameManagerMode(GaliMode mode)
    {
        return mode == GaliMode.TeamBattle
            ? GameManager.GameMode.Team
            : GameManager.GameMode.FreeForAll;
    }

    // ---------- Bot tuning (difficulty ke hisaab se) ----------

    public struct BotTuning
    {
        public int Health;
        public int Damage;          // ek hit par player ko kitna
        public float ShotInterval;  // do goliyon ke beech seconds
        public float HitChance;     // 0..1, player khada ho tab
        public float MoveSpeed;     // strafe speed multiplier
    }

    public static BotTuning TuningFor(BotDifficulty difficulty)
    {
        switch (difficulty)
        {
            case BotDifficulty.Easy:
                return new BotTuning
                {
                    Health = 60, Damage = 6, ShotInterval = 3.6f,
                    HitChance = 0.42f, MoveSpeed = 0.7f,
                };
            case BotDifficulty.Hard:
                return new BotTuning
                {
                    Health = 110, Damage = 14, ShotInterval = 1.7f,
                    HitChance = 0.82f, MoveSpeed = 1.35f,
                };
            default:
                return new BotTuning
                {
                    Health = 80, Damage = 10, ShotInterval = 2.5f,
                    HitChance = 0.62f, MoveSpeed = 1f,
                };
        }
    }
}
