using UnityEngine;

/// <summary>
/// LeaderboardStore — is phone ke best matches ki local list.
/// Har match ke baad score / kills / wave (Bot Practice) PlayerPrefs
/// me save hota hai, score ke hisaab se sorted, zyada se zyada 8 entry.
/// Koi server nahi — ye sirf apne phone ka record hai, doston ke
/// phone se compare nahi hota (uske liye backend chahiye hoga).
/// Keys: "gf_lb_count", "gf_lb_{i}_score/kills/wave/mode".
/// </summary>
public static class LeaderboardStore
{
    public const int MaxEntries = 8;

    private const string KeyCount = "gf_lb_count";

    public struct Entry
    {
        public int Score;
        public int Kills;
        public int Wave;      // 0 = wave wala mode nahi tha
        public string Mode;
    }

    public static int Count =>
        Mathf.Clamp(PlayerPrefs.GetInt(KeyCount, 0), 0, MaxEntries);

    public static Entry Get(int index)
    {
        return new Entry
        {
            Score = Mathf.Max(0, PlayerPrefs.GetInt(Key(index, "score"), 0)),
            Kills = Mathf.Max(0, PlayerPrefs.GetInt(Key(index, "kills"), 0)),
            Wave = Mathf.Max(0, PlayerPrefs.GetInt(Key(index, "wave"), 0)),
            Mode = PlayerPrefs.GetString(Key(index, "mode"), ""),
        };
    }

    public static int BestScore => Count > 0 ? Get(0).Score : 0;

    public static int BestKills
    {
        get
        {
            int best = 0;
            for (int i = 0; i < Count; i++)
                if (Get(i).Kills > best) best = Get(i).Kills;
            return best;
        }
    }

    public static int BestWave
    {
        get
        {
            int best = 0;
            for (int i = 0; i < Count; i++)
                if (Get(i).Wave > best) best = Get(i).Wave;
            return best;
        }
    }

    /// <summary>
    /// Match ka result list me daalo (score se sorted).
    /// Return: kis rank par aaya (0-based), list me jagah na mile to -1.
    /// </summary>
    public static int Record(int score, int kills, int wave, string modeName)
    {
        if (score < 0) score = 0;
        if (kills < 0) kills = 0;
        if (wave < 0) wave = 0;
        if (string.IsNullOrEmpty(modeName)) modeName = "Match";

        int count = Count;
        // Insertion position: pehli entry jisse score zyada ya barabar ho.
        // Barabar score par naya match upar aata hai (taaza record dikhe).
        int pos = count;
        for (int i = 0; i < count; i++)
        {
            if (score >= Get(i).Score) { pos = i; break; }
        }
        if (pos >= MaxEntries) return -1;

        // Neeche wali entries ek-ek khiskao (aakhri wali gir jayegi)
        int last = Mathf.Min(count, MaxEntries - 1);
        for (int i = last; i > pos; i--)
            Save(i, Get(i - 1));

        Save(pos, new Entry
        {
            Score = score, Kills = kills, Wave = wave, Mode = modeName,
        });
        PlayerPrefs.SetInt(KeyCount, Mathf.Min(count + 1, MaxEntries));
        PlayerPrefs.Save();
        return pos;
    }

    private static void Save(int index, Entry entry)
    {
        PlayerPrefs.SetInt(Key(index, "score"), entry.Score);
        PlayerPrefs.SetInt(Key(index, "kills"), entry.Kills);
        PlayerPrefs.SetInt(Key(index, "wave"), entry.Wave);
        PlayerPrefs.SetString(Key(index, "mode"), entry.Mode ?? "");
    }

    private static string Key(int index, string field)
    {
        return "gf_lb_" + index + "_" + field;
    }
}
