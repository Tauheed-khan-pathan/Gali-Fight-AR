using UnityEngine;

/// <summary>
/// GameSounds — hit / kill / UI / power-up / announcement awaazon ke
/// hooks, existing SoundPool se bajte hain (pool = allocation nahi).
///
/// Clip ki haalat: project me sirf shoot/reload/empty wav hain
/// (SceneBuilder SoundPool ko bhi wahi deta hai). Nayi awaazein code se
/// synthesize nahi hoti, isliye har hook unhi teen clips ko alag pitch/
/// volume par bajata hai — kaam chalega, crash kabhi nahi hoga.
/// Jab asli clips banein, bas in jagahon par rakh do, code khud utha
/// lega (Resources se): Assets/Resources/Audio/hit.wav, kill.wav,
/// ui.wav, powerup.wav, announce.wav, heartbeat.wav, hurt.wav.
/// Missing clip = fallback pitch wala purana clip, ya chup-chaap kuch
/// nahi — dono haal me game rukta nahi.
/// </summary>
public static class GameSounds
{
    private static SoundPool pool;
    private static bool triedResources;
    private static AudioClip hitClip, killClip, uiClip, powerUpClip;
    private static AudioClip announceClip, heartbeatClip, hurtClip;

    private static SoundPool Pool
    {
        get
        {
            if (pool == null)
                pool = Object.FindFirstObjectByType<SoundPool>();
            return pool;
        }
    }

    private static void LoadOptionalClips()
    {
        if (triedResources) return;
        triedResources = true;
        // Ye files abhi project me nahi hain — Load null dega, koi error nahi.
        hitClip = Resources.Load<AudioClip>("Audio/hit");
        killClip = Resources.Load<AudioClip>("Audio/kill");
        uiClip = Resources.Load<AudioClip>("Audio/ui");
        powerUpClip = Resources.Load<AudioClip>("Audio/powerup");
        announceClip = Resources.Load<AudioClip>("Audio/announce");
        heartbeatClip = Resources.Load<AudioClip>("Audio/heartbeat");
        hurtClip = Resources.Load<AudioClip>("Audio/hurt");
    }

    private static AudioClip Shoot => Pool != null ? Pool.ShootClip : null;
    private static AudioClip Reload => Pool != null ? Pool.ReloadClip : null;
    private static AudioClip Empty => Pool != null ? Pool.EmptyClip : null;

    private static void Play2D(AudioClip clip, float volume, float pitch)
    {
        if (clip == null || Pool == null) return;
        Pool.Play2D(clip, volume, pitch);
    }

    private static void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch)
    {
        if (clip == null || Pool == null) return;
        Pool.PlayAt(clip, position, volume, pitch);
    }

    // ---------- Hooks ----------

    /// <summary>Apni goli ki halki awaaz (har shot par).</summary>
    public static void PlayShoot()
    {
        Play2D(Shoot, 0.75f, 1f);
    }

    /// <summary>Reload ki awaaz.</summary>
    public static void PlayReload()
    {
        Play2D(Reload, 0.8f, 1f);
    }

    /// <summary>Khaali magazine par click.</summary>
    public static void PlayEmpty()
    {
        Play2D(Empty, 0.8f, 1f);
    }

    /// <summary>Button dabne ki awaaz (FeatureUi ke har button par).</summary>
    public static void PlayUi()
    {
        LoadOptionalClips();
        Play2D(uiClip != null ? uiClip : Empty, 0.55f, 1.25f);
    }

    /// <summary>Goli lagi (hit confirm) — jagah se awaaz aati hai.</summary>
    public static void PlayHit(Vector3 position)
    {
        LoadOptionalClips();
        PlayAt(hitClip != null ? hitClip : Shoot, position, 0.5f, 1.8f);
    }

    /// <summary>Bot ki goli ki awaaz (halki, neechi pitch — apni goli se alag).</summary>
    public static void PlayBotShoot(Vector3 position)
    {
        PlayAt(Shoot, position, 0.45f, 0.72f);
    }

    /// <summary>Bot goli chalane wala hai — telegraph warning tick.</summary>
    public static void PlayBotCharge(Vector3 position)
    {
        PlayAt(Empty, position, 0.35f, 1.9f);
    }

    /// <summary>Apna kill pakka hua.</summary>
    public static void PlayKill()
    {
        LoadOptionalClips();
        Play2D(killClip != null ? killClip : Reload, 0.8f, 1.45f);
    }

    /// <summary>Khud ko goli lagi.</summary>
    public static void PlayHurt()
    {
        LoadOptionalClips();
        Play2D(hurtClip != null ? hurtClip : Empty, 0.7f, 0.65f);
    }

    /// <summary>Power-up uthaya.</summary>
    public static void PlayPowerUp()
    {
        LoadOptionalClips();
        Play2D(powerUpClip != null ? powerUpClip : Reload, 0.85f, 1.85f);
    }

    /// <summary>Streak / first blood announcement. Level zyada = pitch zyada.</summary>
    public static void PlayAnnouncement(int level = 1)
    {
        LoadOptionalClips();
        float pitch = 0.85f + Mathf.Clamp(level, 1, 5) * 0.14f;
        Play2D(announceClip != null ? announceClip : Reload, 0.9f, pitch);
    }

    /// <summary>Low health par dil ki dhadkan (director timing sambhalta hai).</summary>
    public static void PlayHeartbeat()
    {
        LoadOptionalClips();
        Play2D(heartbeatClip != null ? heartbeatClip : Empty, 0.85f, 0.45f);
    }

    /// <summary>Aakhri seconds ki countdown tick. Final = lambi/oonchi.</summary>
    public static void PlayCountdownTick(bool final)
    {
        Play2D(Empty, final ? 1f : 0.7f, final ? 2.1f : 1.55f);
    }

    /// <summary>Practice wave saaf hui.</summary>
    public static void PlayWaveClear()
    {
        LoadOptionalClips();
        Play2D(announceClip != null ? announceClip : Reload, 0.9f, 1.25f);
    }
}
