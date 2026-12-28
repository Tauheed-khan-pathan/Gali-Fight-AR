using UnityEngine;

/// <summary>
/// ProgressionStore — XP/rank, lifetime stats (kills/deaths/wins/matches/
/// best score) aur achievements. Sab local PlayerPrefs ("gf_prog_*").
/// Achievements stats se hi compute hote hain (alag save nahi), sirf
/// "toast dikhaya gaya" flag save hota hai taaki ek hi baar pop ho.
/// </summary>
public static class ProgressionStore
{
    private const string KeyXp = "gf_prog_xp";
    private const string KeyKills = "gf_prog_kills";
    private const string KeyDeaths = "gf_prog_deaths";
    private const string KeyWins = "gf_prog_wins";
    private const string KeyMatches = "gf_prog_matches";
    private const string KeyBestScore = "gf_prog_best_score";
    private const string KeyToastPrefix = "gf_ach_toast_";

    public static int Xp => Mathf.Max(0, PlayerPrefs.GetInt(KeyXp, 0));
    public static int Kills => Mathf.Max(0, PlayerPrefs.GetInt(KeyKills, 0));
    public static int Deaths => Mathf.Max(0, PlayerPrefs.GetInt(KeyDeaths, 0));
    public static int Wins => Mathf.Max(0, PlayerPrefs.GetInt(KeyWins, 0));
    public static int Matches => Mathf.Max(0, PlayerPrefs.GetInt(KeyMatches, 0));
    public static int BestScore => Mathf.Max(0, PlayerPrefs.GetInt(KeyBestScore, 0));

    // ---------- Rank ----------
    // Rank naam apne hain. Har rank ke liye chahiye total XP:
    private static readonly int[] RankXp = { 0, 200, 500, 1000, 2000, 3500, 5500, 8000 };
    private static readonly string[] RankNames =
    {
        "Rookie", "Street Fighter", "Gali Guard", "Sharp Shooter",
        "Arena Pro", "Night Hunter", "Gali Legend", "Champion",
    };

    public static int RankIndex
    {
        get
        {
            int xp = Xp;
            int rank = 0;
            for (int i = 0; i < RankXp.Length; i++)
                if (xp >= RankXp[i]) rank = i;
            return rank;
        }
    }

    public static string RankName => RankNames[RankIndex];

    /// <summary>Agale rank tak kitna XP bacha (max rank par 0).</summary>
    public static int XpToNextRank
    {
        get
        {
            int rank = RankIndex;
            if (rank >= RankXp.Length - 1) return 0;
            return RankXp[rank + 1] - Xp;
        }
    }

    /// <summary>Is rank ke andar progress 0..1 (progress bar ke liye).</summary>
    public static float RankProgress
    {
        get
        {
            int rank = RankIndex;
            if (rank >= RankXp.Length - 1) return 1f;
            int span = RankXp[rank + 1] - RankXp[rank];
            return span > 0 ? Mathf.Clamp01((float)(Xp - RankXp[rank]) / span) : 1f;
        }
    }

    // ---------- Record ----------

    public static void AddXp(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(KeyXp, Xp + amount);
        PlayerPrefs.Save();
    }

    public static void RecordKill()
    {
        PlayerPrefs.SetInt(KeyKills, Kills + 1);
        PlayerPrefs.Save();
        AddXp(25);
    }

    public static void RecordDeath()
    {
        PlayerPrefs.SetInt(KeyDeaths, Deaths + 1);
        PlayerPrefs.Save();
    }

    /// <summary>Match khatam: jeet/haar, apna score. XP: khelne ke 50, jeet ke +100.</summary>
    public static void RecordMatch(bool won, int myScore)
    {
        PlayerPrefs.SetInt(KeyMatches, Matches + 1);
        if (won) PlayerPrefs.SetInt(KeyWins, Wins + 1);
        if (myScore > BestScore) PlayerPrefs.SetInt(KeyBestScore, myScore);
        PlayerPrefs.Save();
        AddXp(won ? 150 : 50);
    }

    // ---------- Achievements ----------

    public struct AchievementDef
    {
        public string Id;
        public string Name;
        public string Goal;
    }

    public static readonly AchievementDef[] Achievements =
    {
        new AchievementDef { Id = "first_blood", Name = "First Blood", Goal = "Get 1 kill" },
        new AchievementDef { Id = "sharpshooter", Name = "Sharpshooter", Goal = "Get 25 kills" },
        new AchievementDef { Id = "century", Name = "Century Club", Goal = "Get 100 kills" },
        new AchievementDef { Id = "first_win", Name = "First Win", Goal = "Win 1 match" },
        new AchievementDef { Id = "winner", Name = "Winner", Goal = "Win 5 matches" },
        new AchievementDef { Id = "veteran", Name = "Veteran", Goal = "Play 10 matches" },
        new AchievementDef { Id = "high_scorer", Name = "High Scorer", Goal = "Score 500 in one match" },
        new AchievementDef { Id = "rich", Name = "Coin Collector", Goal = "Earn 1000 coins total" },
        new AchievementDef { Id = "streak7", Name = "Daily Fighter", Goal = "7-day login streak" },
        new AchievementDef { Id = "ranked", Name = "Ranked Up", Goal = "Reach Sharp Shooter rank" },
    };

    public static bool IsAchievementUnlocked(int index)
    {
        switch (Achievements[index].Id)
        {
            case "first_blood": return Kills >= 1;
            case "sharpshooter": return Kills >= 25;
            case "century": return Kills >= 100;
            case "first_win": return Wins >= 1;
            case "winner": return Wins >= 5;
            case "veteran": return Matches >= 10;
            case "high_scorer": return BestScore >= 500;
            case "rich": return EconomyStore.TotalEarned >= 1000;
            case "streak7": return EconomyStore.Streak >= 7;
            case "ranked": return RankIndex >= 3;
            default: return false;
        }
    }

    /// <summary>
    /// Naye unlock hue achievements ke naam ek-ek karke do (toast ke liye).
    /// Har achievement sirf ek baar return hota hai.
    /// </summary>
    public static string ConsumeNewAchievementToast()
    {
        for (int i = 0; i < Achievements.Length; i++)
        {
            string key = KeyToastPrefix + Achievements[i].Id;
            if (IsAchievementUnlocked(i) && PlayerPrefs.GetInt(key, 0) == 0)
            {
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
                return Achievements[i].Name;
            }
        }
        return null;
    }
}
