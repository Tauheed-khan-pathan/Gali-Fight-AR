using UnityEngine;

/// <summary>
/// PlayerProfileStore — callsign (naam), avatar colour, team colour.
/// Sirf local PlayerPrefs ("gf_profile_*"). Naam menu ke name box me
/// UIManager.SetPlayerName se jaata hai, wahi se Photon NickName banta
/// hai (existing flow, koi naya network call nahi). Colours local UI
/// (profile chip, HUD team chip) par dikhte hain — doosre phone par
/// sync karna real Photon ke baad ka kaam hai, abhi jaan-bujh kar nahi.
/// </summary>
public static class PlayerProfileStore
{
    private const string KeyCallsign = "gf_profile_callsign";
    private const string KeyAvatar = "gf_profile_avatar";
    private const string KeyTeam = "gf_profile_team";

    /// <summary>Avatar/team ke liye apne brand colours (silver/red/black + neon).</summary>
    public static readonly Color[] Palette =
    {
        new Color(0.10f, 0.90f, 1.00f), // Neon Cyan
        new Color(0.90f, 0.10f, 0.15f), // Fight Red
        new Color(0.85f, 0.85f, 0.88f), // Silver
        new Color(1.00f, 0.75f, 0.10f), // Gold
        new Color(0.25f, 0.90f, 0.35f), // Lime
        new Color(0.65f, 0.35f, 1.00f), // Violet
    };

    public static readonly string[] PaletteNames =
        { "Cyan", "Red", "Silver", "Gold", "Lime", "Violet" };

    public static string Callsign
    {
        get { return PlayerPrefs.GetString(KeyCallsign, ""); }
    }

    public static int AvatarColorIndex
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(KeyAvatar, 0), 0, Palette.Length - 1); }
    }

    public static int TeamColorIndex
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(KeyTeam, 1), 0, Palette.Length - 1); }
    }

    public static Color AvatarColor => Palette[AvatarColorIndex];
    public static Color TeamColor => Palette[TeamColorIndex];

    public static void Save(string callsign, int avatarIndex, int teamIndex)
    {
        string clean = string.IsNullOrWhiteSpace(callsign) ? "" : callsign.Trim();
        if (clean.Length > 16) clean = clean.Substring(0, 16);
        PlayerPrefs.SetString(KeyCallsign, clean);
        PlayerPrefs.SetInt(KeyAvatar, Mathf.Clamp(avatarIndex, 0, Palette.Length - 1));
        PlayerPrefs.SetInt(KeyTeam, Mathf.Clamp(teamIndex, 0, Palette.Length - 1));
        PlayerPrefs.Save();
    }
}
