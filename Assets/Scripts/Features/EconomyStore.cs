using System;
using UnityEngine;

/// <summary>
/// EconomyStore — local coins, daily login streak, unlocks (weapons/skins).
/// Koi IAP nahi, koi server nahi: sab PlayerPrefs ("gf_econ_*").
/// Coins milte hain: kill par, match jeetne/khelne par, daily reward,
/// practice targets par. Kharch: weapon variants aur gun skins.
/// Daily streak UTC date se ginata hai (phone ki date badalne se
/// thoda cheat ho sakta hai — local economy me ye theek hai).
/// </summary>
public static class EconomyStore
{
    private const string KeyCoins = "gf_econ_coins";
    private const string KeyTotalEarned = "gf_econ_total_earned";
    private const string KeyLastClaimDate = "gf_econ_last_claim"; // yyyy-MM-dd (UTC)
    private const string KeyStreak = "gf_econ_streak";
    private const string KeyUnlockPrefix = "gf_unlock_";

    /// <summary>7 din ke reward, phir cycle repeat. Day 7 sabse bada.</summary>
    public static readonly int[] DailyRewards = { 50, 75, 100, 125, 150, 200, 300 };

    public static int Coins => Mathf.Max(0, PlayerPrefs.GetInt(KeyCoins, 100));
    public static int TotalEarned => Mathf.Max(0, PlayerPrefs.GetInt(KeyTotalEarned, 0));
    public static int Streak => Mathf.Max(0, PlayerPrefs.GetInt(KeyStreak, 0));

    public static void AddCoins(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(KeyCoins, Coins + amount);
        PlayerPrefs.SetInt(KeyTotalEarned, TotalEarned + amount);
        PlayerPrefs.Save();
    }

    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Coins < amount) return false;
        PlayerPrefs.SetInt(KeyCoins, Coins - amount);
        PlayerPrefs.Save();
        return true;
    }

    public static bool IsUnlocked(string itemId)
    {
        return PlayerPrefs.GetInt(KeyUnlockPrefix + itemId, 0) == 1;
    }

    public static void Unlock(string itemId)
    {
        PlayerPrefs.SetInt(KeyUnlockPrefix + itemId, 1);
        PlayerPrefs.Save();
    }

    // ---------- Daily login ----------

    private static string TodayUtc()
    {
        return DateTime.UtcNow.ToString("yyyy-MM-dd");
    }

    /// <summary>Aaj ka reward abhi bacha hai kya?</summary>
    public static bool DailyRewardAvailable
    {
        get { return PlayerPrefs.GetString(KeyLastClaimDate, "") != TodayUtc(); }
    }

    /// <summary>Claim karne par kitne coins milenge (streak ke hisaab se).</summary>
    public static int NextDailyReward
    {
        get
        {
            // Kal claim nahi kiya to streak tootegi — Day-1 reward dikhao,
            // warna popup bada amount bolkar chhota dega
            string yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
            string last = PlayerPrefs.GetString(KeyLastClaimDate, "");
            if (last != yesterday && last != TodayUtc())
                return DailyRewards[0];
            return DailyRewards[Streak % DailyRewards.Length];
        }
    }

    /// <summary>
    /// Aaj ka reward lo. Kal claim kiya tha to streak +1, gap aaya to
    /// streak 1 se dobara. Return: mile coins, 0 = aaj pehle hi le liya.
    /// </summary>
    public static int ClaimDailyReward()
    {
        if (!DailyRewardAvailable) return 0;

        string yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        string last = PlayerPrefs.GetString(KeyLastClaimDate, "");
        int newStreak = last == yesterday ? Streak + 1 : 1;

        int reward = DailyRewards[(newStreak - 1) % DailyRewards.Length];
        PlayerPrefs.SetString(KeyLastClaimDate, TodayUtc());
        PlayerPrefs.SetInt(KeyStreak, newStreak);
        PlayerPrefs.Save();
        AddCoins(reward);
        return reward;
    }
}
