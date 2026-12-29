using UnityEngine;

/// <summary>
/// GameSettings — volume, haptics, hide-flashes, quality, sensitivity.
/// PlayerPrefs me save hota hai (keys "gf_set_*"), koi network nahi.
/// FeatureHub ka Settings panel ise padhta/likhta hai; UIManager aur
/// PlayerHealth sirf HideFlashes/HapticsEnabled check karte hain.
/// Sensitivity AR camera ko nahi ghumati (camera asli phone se chalta
/// hai) — ye aim-assist radius (practice targets) aur crosshair size
/// par lagti hai, taaki setting ka asar dikhe bhi aur AR tracking
/// bigde bhi nahi.
/// </summary>
public static class GameSettings
{
    private const string KeyVolume = "gf_set_volume";
    private const string KeyHaptics = "gf_set_haptics";
    private const string KeyHideFlashes = "gf_set_hide_flashes";
    private const string KeyQuality = "gf_set_quality";       // 0 Low, 1 Medium, 2 High
    private const string KeySensitivity = "gf_set_sensitivity";

    private static bool loaded;
    private static float volume = 1f;
    private static bool haptics = true;
    private static bool hideFlashes;
    private static int quality = 1;
    private static float sensitivity = 1f;

    public static float Volume { get { Load(); return volume; } }
    public static bool HapticsEnabled { get { Load(); return haptics; } }
    public static bool HideFlashes { get { Load(); return hideFlashes; } }
    public static int Quality { get { Load(); return quality; } }
    public static float Sensitivity { get { Load(); return sensitivity; } }

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        volume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVolume, 1f));
        haptics = PlayerPrefs.GetInt(KeyHaptics, 1) == 1;
        hideFlashes = PlayerPrefs.GetInt(KeyHideFlashes, 0) == 1;
        quality = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, 1), 0, 2);
        sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySensitivity, 1f), 0.5f, 2f);
    }

    /// <summary>Game khulte hi ek baar lagao (FeatureHub.Start).</summary>
    public static void ApplyAll()
    {
        Load();
        AudioListener.volume = volume;
        ApplyQuality();
    }

    public static void SetVolume(float value)
    {
        Load();
        volume = Mathf.Clamp01(value);
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(KeyVolume, volume);
        PlayerPrefs.Save();
    }

    public static void SetHaptics(bool on)
    {
        Load();
        haptics = on;
        PlayerPrefs.SetInt(KeyHaptics, on ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetHideFlashes(bool on)
    {
        Load();
        hideFlashes = on;
        PlayerPrefs.SetInt(KeyHideFlashes, on ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetQuality(int level)
    {
        Load();
        quality = Mathf.Clamp(level, 0, 2);
        ApplyQuality();
        PlayerPrefs.SetInt(KeyQuality, quality);
        PlayerPrefs.Save();
    }

    public static void SetSensitivity(float value)
    {
        Load();
        sensitivity = Mathf.Clamp(value, 0.5f, 2f);
        PlayerPrefs.SetFloat(KeySensitivity, sensitivity);
        PlayerPrefs.Save();
    }

    private static void ApplyQuality()
    {
        // Project ke quality levels jitne bhi hon, Low/Med/High ko
        // unke andar map karo — index bahar gaya to Unity error deta hai.
        int count = QualitySettings.names.Length;
        if (count <= 0) return;
        int index = quality == 0 ? 0 : (quality == 2 ? count - 1 : count / 2);
        if (QualitySettings.GetQualityLevel() != index)
            QualitySettings.SetQualityLevel(index, true);
        // Graphics asal me badle: AA + frame rate quality ke saath.
        // AR me camera hi background hai, isliye AA gun/HUD kinaron par
        // sabse zyada farak dikhata hai.
        QualitySettings.antiAliasing = quality == 0 ? 0 : (quality == 2 ? 4 : 2);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = quality == 0 ? 30 : 60;
    }
}
