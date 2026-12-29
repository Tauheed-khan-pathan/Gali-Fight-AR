using System;
using UnityEngine;

/// <summary>
/// BotSquad — offline bots ka manager: pool, spawn/respawn, goli
/// chalana, practice waves. MatchDirector ise solo match me chalata
/// hai; dost judte hi band kar deta hai (bots network par sync nahi
/// hote, isliye asli multiplayer me kabhi nahi aate).
///
/// Bot ki goli: pehle 0.45s aankh laal chamakti hai (telegraph), phir
/// shot. Hit chance difficulty + player ki movement + doori par hai —
/// bhaagte hue player ko lagna mushkil hai, khade ko aasan.
/// Team mode me saathi bot dushman bots ko maarte hain aur dushman
/// kabhi-kabhi saathiyon ko bhi nishana banate hain, taaki 3 bot
/// ek saath sirf player par na toot padein.
///
/// Performance: 5 bot pehle se bane pool me, tracer LineRenderer bhi
/// pooled, Update me sirf timer compare — Instantiate/Destroy match
/// ke beech bilkul nahi.
/// </summary>
public class BotSquad : MonoBehaviour
{
    public const int MaxBots = 5;
    public const int ActorBase = 901;   // asli player actor 1..6 hote hain

    private static readonly string[] BotNames =
        { "Drone K7", "Drone R2", "Drone V9", "Drone M4", "Drone Z1" };

    private static readonly Color AllyColour = new Color(0.10f, 0.85f, 1.00f);
    private static readonly Color EnemyColour = new Color(0.92f, 0.16f, 0.20f);
    private static readonly Color[] FfaColours =
    {
        new Color(0.85f, 0.25f, 0.95f), new Color(1.00f, 0.70f, 0.10f),
        new Color(0.25f, 0.90f, 0.35f), new Color(1.00f, 0.45f, 0.15f),
        new Color(0.35f, 0.45f, 1.00f),
    };

    public bool IsActive { get; private set; }
    public int Wave { get; private set; }
    public int AliveEnemyCount => AliveEnemies();

    /// <summary>Practice wave saaf hui (wave number ke saath).</summary>
    public event Action<int> OnWaveCleared;
    /// <summary>Nayi practice wave shuru hui.</summary>
    public event Action<int> OnWaveStarted;

    private readonly BotOpponent[] bots = new BotOpponent[MaxBots];
    private readonly float[] respawnAt = new float[MaxBots];
    private readonly float[] nextShotAt = new float[MaxBots];
    private readonly bool[] charging = new bool[MaxBots];
    private readonly int[] targetSlot = new int[MaxBots]; // -1 = player
    private int botCount;
    private bool waveMode;
    private float nextWaveAt = -1f;

    private GameModeCatalog.ModeDef modeDef;
    private GameModeCatalog.BotTuning tuning;
    private Transform playerCamera;
    private Vector3 arenaOrigin;
    private Vector3 lastCameraPos;
    private float playerSpeed;

    // Tracer pool (bot ki goli ki lakeer)
    private const int TracerCount = 8;
    private readonly LineRenderer[] tracers = new LineRenderer[TracerCount];
    private readonly float[] tracerHideAt = new float[TracerCount];
    private int tracerCursor;

    private void Awake()
    {
        var root = new GameObject("BotPool");
        root.transform.SetParent(transform, false);
        for (int i = 0; i < MaxBots; i++)
        {
            bots[i] = BotOpponent.Create(root.transform, i);
            bots[i].OnDied += OnBotDied;
            targetSlot[i] = -1;
        }
        BuildTracers(root.transform);
    }

    private void OnDestroy()
    {
        for (int i = 0; i < MaxBots; i++)
            if (bots[i] != null) bots[i].OnDied -= OnBotDied;
    }

    private void BuildTracers(Transform parent)
    {
        // Sprites/Default build me strip ho sakta hai (Shader.Find null),
        // isliye Standard material hai; rang material se badalta hai
        // (Standard vertex colour nahi padhta).
        for (int i = 0; i < TracerCount; i++)
        {
            var go = new GameObject("BotTracer" + i);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = 0.022f;
            line.endWidth = 0.022f;
            line.material = FeatureUi.WorldMaterial(Color.red);
            line.startColor = Color.white;
            line.endColor = Color.white;
            go.SetActive(false);
            tracers[i] = line;
        }
    }

    // ------------------------------------------------------------------
    // Match setup
    // ------------------------------------------------------------------

    public void StartMatch(GameModeCatalog.ModeDef def, BotDifficulty difficulty,
        Transform camera)
    {
        Stop();
        modeDef = def;
        tuning = GameModeCatalog.TuningFor(difficulty);
        playerCamera = camera != null ? camera
            : (Camera.main != null ? Camera.main.transform : null);
        waveMode = def.Mode == GaliMode.BotPractice;
        Wave = 0;
        nextWaveAt = -1f;
        IsActive = true;

        Vector3 camPos = playerCamera != null ? playerCamera.position : Vector3.zero;
        arenaOrigin = new Vector3(camPos.x, camPos.y - 0.35f, camPos.z);
        lastCameraPos = camPos;
        playerSpeed = 0f;

        if (waveMode)
        {
            StartNextWave();
            return;
        }

        botCount = Mathf.Clamp(def.EnemyBots + def.AllyBots, 0, MaxBots);
        for (int i = 0; i < botCount; i++)
        {
            bool ally = i >= def.EnemyBots;
            int teamId = def.Mode == GaliMode.TeamBattle ? (ally ? 0 : 1) : -1;
            Color colour = def.Mode == GaliMode.TeamBattle
                ? (ally ? AllyColour : EnemyColour)
                : FfaColours[i % FfaColours.Length];
            bots[i].Configure(ActorBase + i, BotNames[i], teamId, colour,
                arenaOrigin, 8f, playerCamera);
            SpawnBot(i, BotHealth());
        }
    }

    public void Stop()
    {
        IsActive = false;
        nextWaveAt = -1f;
        for (int i = 0; i < MaxBots; i++)
        {
            charging[i] = false;
            if (bots[i] != null) bots[i].Deactivate();
        }
        for (int i = 0; i < TracerCount; i++)
            if (tracers[i] != null) tracers[i].gameObject.SetActive(false);
    }

    private int BotHealth()
    {
        int health = tuning.Health;
        if (modeDef.Mode == GaliMode.Duel)
            health = Mathf.RoundToInt(health * 1.5f); // duel rival sakht hai
        if (waveMode && Wave > 1)
            health = Mathf.RoundToInt(health * (1f + (Wave - 1) * 0.12f));
        return health;
    }

    private Vector3 SpawnPosition(int slot, int total)
    {
        Vector3 forward = playerCamera != null ? playerCamera.forward : Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        // Camera ke saamne chaap (arc) me faila kar rakho
        float spread = total > 1 ? (slot / (float)(total - 1) - 0.5f) * 5.2f : 0f;
        float distance = 3.9f + (slot % 3) * 0.8f;
        Vector3 pos = arenaOrigin + forward * distance + right * spread;
        pos.y = arenaOrigin.y + UnityEngine.Random.Range(-0.15f, 0.3f);
        return pos;
    }

    private void SpawnBot(int slot, int health)
    {
        bots[slot].Activate(SpawnPosition(slot, Mathf.Max(1, botCount)),
            health, tuning.MoveSpeed);
        // Pehli goli thoda ruk kar — spawn hote hi maar nahi padegi
        nextShotAt[slot] = Time.time + tuning.ShotInterval *
            UnityEngine.Random.Range(0.9f, 1.6f);
        charging[slot] = false;
        targetSlot[slot] = -1;
    }

    // ------------------------------------------------------------------
    // Practice waves
    // ------------------------------------------------------------------

    private void StartNextWave()
    {
        Wave++;
        botCount = Mathf.Clamp(1 + Wave, 2, MaxBots); // wave1=2 ... wave4+=5
        for (int i = 0; i < botCount; i++)
        {
            bots[i].Configure(ActorBase + i, BotNames[i], -1,
                FfaColours[i % FfaColours.Length], arenaOrigin, 8f, playerCamera);
            SpawnBot(i, BotHealth());
        }
        OnWaveStarted?.Invoke(Wave);
    }

    private int AliveEnemies()
    {
        int alive = 0;
        for (int i = 0; i < botCount; i++)
            if (bots[i].IsAlive && bots[i].IsHostileToPlayer) alive++;
        return alive;
    }

    // ------------------------------------------------------------------
    // Bot death -> score/feed (GameManager ka purana rasta) + respawn
    // ------------------------------------------------------------------

    private void OnBotDied(BotOpponent bot, int killerActorNumber)
    {
        if (!IsActive) return;
        int slot = bot.ActorNumber - ActorBase;
        if (slot >= 0 && slot < MaxBots)
        {
            charging[slot] = false;
            if (!waveMode)
                respawnAt[slot] = Time.time + 2f; // mara to naya drone 2s me
        }

        // Kill feed / score / stats — bilkul asli kill jaisa.
        // (Isse MatchDirector ka win-check bhi chal sakta hai aur match
        // khatam ho sakta hai, isliye iske baad IsActive phir check karo.)
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterKill(bot.ActorNumber, killerActorNumber);
        if (!IsActive) return;

        if (waveMode && AliveEnemies() == 0)
        {
            OnWaveCleared?.Invoke(Wave);
            nextWaveAt = Time.time + 2.5f;
        }
    }

    // ------------------------------------------------------------------
    // Shooting
    // ------------------------------------------------------------------

    private void Update()
    {
        // Tracer band karo (pool, timestamp technique)
        float now = Time.time;
        for (int i = 0; i < TracerCount; i++)
        {
            if (tracers[i].gameObject.activeSelf && now >= tracerHideAt[i])
                tracers[i].gameObject.SetActive(false);
        }

        if (!IsActive) return;
        if (GameManager.Instance != null && !GameManager.Instance.MatchRunning) return;
        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;

        // Player ki raftaar (hit chance ke liye) — halka smooth
        if (playerCamera != null)
        {
            Vector3 camPos = playerCamera.position;
            float instant = Time.deltaTime > 0f
                ? (camPos - lastCameraPos).magnitude / Time.deltaTime : 0f;
            playerSpeed = Mathf.Lerp(playerSpeed, instant, 0.12f);
            lastCameraPos = camPos;
        }

        if (waveMode && nextWaveAt > 0f && now >= nextWaveAt)
        {
            nextWaveAt = -1f;
            StartNextWave();
        }

        for (int i = 0; i < botCount; i++)
        {
            // Bot ki goli se match khatam ho gaya ho to Stop() chal chuka
            // hoga — aage respawn/shot karke bot wapas zinda mat karo
            if (!IsActive) return;
            BotOpponent bot = bots[i];
            if (!bot.IsAlive)
            {
                if (!waveMode && respawnAt[i] > 0f && now >= respawnAt[i])
                {
                    respawnAt[i] = 0f;
                    SpawnBot(i, BotHealth());
                }
                continue;
            }

            // Telegraph: goli se 0.45s pehle aankh chamke + tick awaaz
            if (!charging[i] && now >= nextShotAt[i] - 0.45f)
            {
                if (!PickTarget(i))
                {
                    // Nishana hi nahi (player mara hai / dushman khatam) —
                    // thoda ruk kar phir dekho
                    nextShotAt[i] = now + 0.6f;
                    continue;
                }
                charging[i] = true;
                bot.SetCharging(true);
                if (bot.IsHostileToPlayer)
                    GameSounds.PlayBotCharge(bot.EyePosition);
            }

            if (charging[i] && now >= nextShotAt[i])
            {
                charging[i] = false;
                bot.SetCharging(false);
                Fire(i);
                float interval = tuning.ShotInterval;
                if (waveMode)
                    interval *= Mathf.Max(0.72f, 1f - (Wave - 1) * 0.04f);
                nextShotAt[i] = now + interval * UnityEngine.Random.Range(0.85f, 1.25f);
            }
        }
    }

    /// <summary>Is bot ka nishana chuno. False = abhi koi nishana nahi.</summary>
    private bool PickTarget(int slot)
    {
        BotOpponent bot = bots[slot];
        if (bot.TeamId == 0)
        {
            // Saathi bot: koi zinda dushman bot
            targetSlot[slot] = RandomAliveBot(hostile: true);
            return targetSlot[slot] >= 0;
        }

        PlayerHealth local = PlayerRegistry.Local;
        bool playerTargetable = local != null && local.IsAlive;

        // Team mode ka dushman kabhi-kabhi saathi bot ko maarta hai
        if (modeDef.Mode == GaliMode.TeamBattle &&
            UnityEngine.Random.value < 0.35f)
        {
            int ally = RandomAliveBot(hostile: false);
            if (ally >= 0)
            {
                targetSlot[slot] = ally;
                return true;
            }
        }

        targetSlot[slot] = -1;
        return playerTargetable;
    }

    private int RandomAliveBot(bool hostile)
    {
        int start = UnityEngine.Random.Range(0, Mathf.Max(1, botCount));
        for (int n = 0; n < botCount; n++)
        {
            int i = (start + n) % botCount;
            if (bots[i].IsAlive && bots[i].IsHostileToPlayer == hostile)
                return i;
        }
        return -1;
    }

    private void Fire(int slot)
    {
        BotOpponent bot = bots[slot];
        if (targetSlot[slot] >= 0 && !bots[targetSlot[slot]].IsAlive) return;
        GameSounds.PlayBotShoot(bot.EyePosition);
        Color tracerColour = bot.TeamId == 0 ? AllyColour : EnemyColour;

        if (targetSlot[slot] >= 0)
        {
            // Bot vs bot
            BotOpponent target = bots[targetSlot[slot]];
            if (!target.IsAlive) return;
            bool hit = UnityEngine.Random.value < tuning.HitChance + 0.12f;
            Vector3 end = target.EyePosition;
            if (!hit) end += UnityEngine.Random.insideUnitSphere * 0.55f;
            ShowTracer(bot.EyePosition, end, tracerColour);
            if (hit)
                target.TakeDamage(Mathf.Max(8, tuning.Damage * 2), bot.ActorNumber);
            return;
        }

        // Bot vs player
        PlayerHealth local = PlayerRegistry.Local;
        if (local == null || !local.IsAlive || playerCamera == null) return;

        float chance = tuning.HitChance;
        if (playerSpeed > 1.2f) chance *= 0.55f;       // bhaag raha hai
        else if (playerSpeed > 0.4f) chance *= 0.8f;   // hil raha hai
        float distance = Vector3.Distance(bot.transform.position, playerCamera.position);
        if (distance > 9f) chance *= 0.6f;

        bool playerHit = UnityEngine.Random.value < chance;
        Vector3 aimPoint = playerCamera.position + Vector3.down * 0.25f;
        if (!playerHit)
            aimPoint += UnityEngine.Random.insideUnitSphere * 0.7f;
        ShowTracer(bot.EyePosition, aimPoint, tracerColour);

        if (playerHit)
        {
            int damage = tuning.Damage;
            if (waveMode) damage += Mathf.Min(6, (Wave - 1) / 2);
            if (distance > 9f) damage = Mathf.Max(2, damage / 2);
            // Purana damage rasta: owner (khud player) ke phone par
            // apply hota hai, spawn shield bhi wahi rokta hai.
            local.RequestDamage(damage, bot.ActorNumber);
        }
    }

    private void ShowTracer(Vector3 from, Vector3 to, Color colour)
    {
        LineRenderer line = tracers[tracerCursor];
        tracerCursor = (tracerCursor + 1) % TracerCount;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        if (line.material != null) line.material.color = colour;
        line.gameObject.SetActive(true);
        tracerHideAt[(tracerCursor + TracerCount - 1) % TracerCount] = Time.time + 0.08f;
    }
}
