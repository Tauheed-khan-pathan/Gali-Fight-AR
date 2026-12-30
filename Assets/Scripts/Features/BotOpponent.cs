using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BotOpponent — offline bot dushman/saathi (floating drone capsule).
/// Asli Photon me bot nahi hote: ye sirf ek phone par chalte hain
/// (solo / practice), isliye inka koi PhotonView nahi hai. Player ki
/// goli ShootingController ke additive hook se yahan aati hai, aur bot
/// ki goli PlayerHealth.RequestDamage se jaati hai (owner = khud
/// player, isliye offline stub aur asli Photon dono me wahi purana
/// damage path chalta hai — naya network call ek bhi nahi).
///
/// Actor number 901+ rakhe hain taaki asli players (1,2,3...) se kabhi
/// takraav na ho; kill feed / score GameManager.RegisterKill se hi
/// jaata hai, bilkul asli kill ki tarah.
///
/// Performance: BotSquad pool se banata hai (match ke beech Instantiate
/// nahi), movement sirf sin/cos hai, collider -> bot lookup Dictionary
/// se O(1) hai (PlayerRegistry jaisa hi pattern).
/// </summary>
public class BotOpponent : MonoBehaviour
{
    // TeamId: 0 = player ki team (saathi), 1 = dushman team,
    // -1 = free-for-all dushman (sabke khilaf)
    public int ActorNumber { get; private set; }
    public string DisplayName { get; private set; }
    public int TeamId { get; private set; }
    public bool IsAlive { get; private set; }
    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public int Kills { get; set; }              // MatchDirector ginata hai
    public bool IsHostileToPlayer => TeamId != 0;
    public Vector3 EyePosition => eye != null ? eye.position : transform.position;

    /// <summary>Bot mara: (bot, killerActorNumber). BotSquad sunta hai.</summary>
    public event Action<BotOpponent, int> OnDied;

    // Collider/actor se O(1) lookup (ShootingController + kill feed)
    private static readonly Dictionary<Collider, BotOpponent> ByCollider =
        new Dictionary<Collider, BotOpponent>(8);
    private static readonly Dictionary<int, BotOpponent> ByActor =
        new Dictionary<int, BotOpponent>(8);

    public static bool TryGetByCollider(Collider collider, out BotOpponent bot)
    {
        bot = null;
        return collider != null && ByCollider.TryGetValue(collider, out bot);
    }

    public static bool TryGetByActor(int actorNumber, out BotOpponent bot)
    {
        return ByActor.TryGetValue(actorNumber, out bot);
    }

    /// <summary>Kill feed ke liye bot ka naam, bot na ho to null.</summary>
    public static string NameOf(int actorNumber)
    {
        return ByActor.TryGetValue(actorNumber, out BotOpponent bot)
            ? bot.DisplayName : null;
    }

    private SphereCollider hitCollider;
    private Transform eye;
    private Transform barFill;
    private Material barFillMaterial;
    private Material bodyMaterial;
    private Material eyeMaterial;
    private Color bodyColour;
    private Color eyeColour;

    // Movement state
    private Vector3 anchor;
    private Vector3 targetAnchor;
    private Vector3 arenaOrigin;
    private float arenaRadius = 8f;
    private float strafePhase;
    private float strafeSpeed = 1f;
    private float strafeAmount = 1.1f;
    private float repositionAt;
    private Transform playerCamera;

    private bool dying;
    private float deathAt;
    private float flashUntil = -1f;
    private bool charging;

    private readonly Transform[] rotors = new Transform[4];

    private static GameObject Part(Transform parent, string name,
        PrimitiveType type, Vector3 pos, Vector3 scale, Material mat,
        Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().material = mat;
        return go;
    }

    /// <summary>
    /// Pool ke liye bot banao (BotSquad ek baar banata hai).
    /// Asal quadcopter drone model (29 Dec 2026): beech me body,
    /// chaar baanh (arm), chaar ghumte rotor + motor pod, saamne
    /// badi aankh (camera lens), neeche glow ring, upar antenna.
    /// Pehle sirf capsule + gola tha — Tauheed ne bola drone ki
    /// jagah square/circle dikh rahe hain.
    /// </summary>
    public static BotOpponent Create(Transform parent, int slot)
    {
        var go = new GameObject("BotDrone" + slot);
        go.transform.SetParent(parent, false);

        var bot = go.AddComponent<BotOpponent>();
        var hit = go.AddComponent<SphereCollider>();
        hit.radius = 0.62f;              // bada hitbox — nishana aasan
        hit.center = Vector3.zero;

        Material dark = FeatureUi.WorldMaterial(new Color(0.08f, 0.10f, 0.15f));
        Material silver = FeatureUi.WorldMaterial(new Color(0.55f, 0.60f, 0.68f));
        bot.bodyMaterial = FeatureUi.WorldMaterial(Color.magenta);

        // Body: chapta gola (drone ka shareer) + upar ki plate
        Part(go.transform, "Body", PrimitiveType.Sphere,
            Vector3.zero, new Vector3(0.78f, 0.42f, 0.92f), bot.bodyMaterial);
        Part(go.transform, "TopPlate", PrimitiveType.Cylinder,
            new Vector3(0f, 0.20f, 0f), new Vector3(0.52f, 0.05f, 0.52f), dark);
        Part(go.transform, "Belly", PrimitiveType.Cylinder,
            new Vector3(0f, -0.22f, 0f), new Vector3(0.44f, 0.06f, 0.44f), dark);
        // Neeche glow ring (hover light)
        Part(go.transform, "GlowRing", PrimitiveType.Cylinder,
            new Vector3(0f, -0.27f, 0f), new Vector3(0.40f, 0.025f, 0.40f),
            bot.bodyMaterial);

        // Chaar arm + motor pod + ghumta rotor (X shape)
        float[][] corners = { new[]{-1f,1f}, new[]{1f,1f}, new[]{-1f,-1f}, new[]{1f,-1f} };
        for (int i = 0; i < 4; i++)
        {
            float cx = corners[i][0], cz = corners[i][1];
            var arm = Part(go.transform, "Arm" + i, PrimitiveType.Cube,
                new Vector3(cx * 0.42f, 0.10f, cz * 0.42f),
                new Vector3(0.62f, 0.07f, 0.11f), dark);
            arm.transform.localRotation = Quaternion.Euler(0f, -cx * cz * 45f, 0f);
            Part(go.transform, "Motor" + i, PrimitiveType.Cylinder,
                new Vector3(cx * 0.62f, 0.16f, cz * 0.62f),
                new Vector3(0.16f, 0.10f, 0.16f), silver);
            // Rotor: do patli patti (blade) — Update me ghumta hai
            var rotor = new GameObject("Rotor" + i);
            rotor.transform.SetParent(go.transform, false);
            rotor.transform.localPosition = new Vector3(cx * 0.62f, 0.24f, cz * 0.62f);
            Part(rotor.transform, "BladeA", PrimitiveType.Cube,
                Vector3.zero, new Vector3(0.72f, 0.012f, 0.07f), silver);
            Part(rotor.transform, "BladeB", PrimitiveType.Cube,
                Vector3.zero, new Vector3(0.07f, 0.012f, 0.72f), silver);
            Part(rotor.transform, "Hub", PrimitiveType.Sphere,
                Vector3.zero, Vector3.one * 0.09f, bot.bodyMaterial);
            bot.rotors[i] = rotor.transform;
            // Pair (landing leg)
            Part(go.transform, "Leg" + i, PrimitiveType.Cylinder,
                new Vector3(cx * 0.30f, -0.34f, cz * 0.30f),
                new Vector3(0.045f, 0.16f, 0.045f), dark);
        }

        // Aankh: kaala lens gola + chamakti pupil (charge telegraph)
        Part(go.transform, "EyeSocket", PrimitiveType.Sphere,
            new Vector3(0f, 0.02f, 0.40f), Vector3.one * 0.34f, dark);
        var eyeGo = Part(go.transform, "Eye", PrimitiveType.Sphere,
            new Vector3(0f, 0.02f, 0.52f), Vector3.one * 0.20f,
            FeatureUi.WorldMaterial(Color.white));
        bot.eye = eyeGo.transform;
        bot.eyeMaterial = eyeGo.GetComponent<MeshRenderer>().material;
        // Antenna
        Part(go.transform, "Antenna", PrimitiveType.Cylinder,
            new Vector3(0.18f, 0.38f, -0.25f), new Vector3(0.02f, 0.22f, 0.02f),
            silver, new Vector3(18f, 0f, -12f));
        Part(go.transform, "AntennaTip", PrimitiveType.Sphere,
            new Vector3(0.23f, 0.56f, -0.32f), Vector3.one * 0.055f,
            bot.bodyMaterial);

        // Health bar (sir ke upar): peeche kaala, aage hara->laal
        Part(go.transform, "HealthBarBg", PrimitiveType.Cube,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.98f, 0.11f, 0.03f),
            FeatureUi.WorldMaterial(new Color(0.05f, 0.05f, 0.08f)));
        var barFillGo = Part(go.transform, "HealthBarFill", PrimitiveType.Cube,
            new Vector3(0f, 0.72f, 0.03f), new Vector3(0.94f, 0.08f, 0.03f),
            FeatureUi.WorldMaterial(new Color(0.2f, 0.95f, 0.35f)));
        bot.barFillMaterial = barFillGo.GetComponent<MeshRenderer>().material;
        bot.barFill = barFillGo.transform;

        ByCollider[hit] = bot;
        bot.hitCollider = hit;
        go.SetActive(false);
        return bot;
    }

    /// <summary>Match setup: pehchan, team, rang, arena.</summary>
    public void Configure(int actorNumber, string displayName, int teamId,
        Color colour, Vector3 arenaCentre, float radius, Transform camera)
    {
        ActorNumber = actorNumber;
        DisplayName = displayName;
        TeamId = teamId;
        bodyColour = colour;
        eyeColour = teamId == 0
            ? new Color(0.4f, 1f, 1f)
            : new Color(1f, 0.35f, 0.3f);
        arenaOrigin = arenaCentre;
        arenaRadius = Mathf.Max(3f, radius);
        playerCamera = camera;
        Kills = 0;
        ByActor[actorNumber] = this;
        ApplyColours();
    }

    /// <summary>Pool se zinda karke arena me rakho (spawn/respawn).</summary>
    public void Activate(Vector3 position, int health, float moveSpeed)
    {
        MaxHealth = Mathf.Max(1, health);
        Health = MaxHealth;
        IsAlive = true;
        dying = false;
        charging = false;
        flashUntil = -1f;
        strafeSpeed = Mathf.Max(0.2f, moveSpeed);
        strafePhase = UnityEngine.Random.Range(0f, 6.28f);
        strafeAmount = UnityEngine.Random.Range(0.18f, 0.32f);
        anchor = position;
        targetAnchor = position;
        transform.position = position;
        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.identity;
        // Saathi drone goli nahi rokega — peeche wale dushman ko
        // nishana lage (30 Dec review)
        if (hitCollider != null) hitCollider.enabled = TeamId != 0;
        ApplyColours();
        UpdateHealthBar();
        gameObject.SetActive(true);
        ScheduleReposition();
    }

    /// <summary>Match khatam / bots band — pool me wapas.</summary>
    public void Deactivate()
    {
        IsAlive = false;
        dying = false;
        charging = false;
        gameObject.SetActive(false);
    }

    /// <summary>Player ya saathi bot ki goli lagi.</summary>
    public void TakeDamage(int damage, int shooterActorNumber)
    {
        if (!IsAlive || damage <= 0) return;
        Health = Mathf.Max(0, Health - damage);
        flashUntil = Time.time + 0.09f;
        UpdateHealthBar();
        if (Health <= 0)
            Die(shooterActorNumber);
    }

    private void Die(int killerActorNumber)
    {
        IsAlive = false;
        dying = true;
        deathAt = Time.time;
        charging = false;
        if (hitCollider != null) hitCollider.enabled = false; // goli paar jaayegi
        OnDied?.Invoke(this, killerActorNumber);
    }

    /// <summary>Goli chalane se pehle aankh laal + badi (fair warning).</summary>
    public void SetCharging(bool on)
    {
        if (charging == on) return;
        charging = on;
        if (eye != null)
            eye.localScale = Vector3.one * (on ? 0.30f : 0.20f);
        if (eyeMaterial != null)
            eyeMaterial.color = on ? new Color(1f, 0.15f, 0.1f) : eyeColour;
    }

    private void Update()
    {
        if (dying)
        {
            // Girta-ghoomta chhota hota hai, phir pool me wapas
            float t = (Time.time - deathAt) / 0.55f;
            if (t >= 1f)
            {
                dying = false;
                gameObject.SetActive(false);
                return;
            }
            transform.Rotate(0f, 540f * Time.deltaTime, 0f);
            Vector3 p = transform.position;
            p.y -= 1.6f * Time.deltaTime;
            transform.position = p;
            float s = 1f - t * 0.8f;
            transform.localScale = Vector3.one * s;
            return;
        }
        if (!IsAlive) return;

        // Rotor ghumao (asal drone lage)
        for (int i = 0; i < rotors.Length; i++)
            if (rotors[i] != null)
                rotors[i].Rotate(0f, (i % 2 == 0 ? 1440f : -1440f) * Time.deltaTime, 0f);

        // Hit flash khatam ho to asli rang wapas
        if (flashUntil > 0f && Time.time >= flashUntil)
        {
            flashUntil = -1f;
            if (bodyMaterial != null) bodyMaterial.color = bodyColour;
        }
        else if (flashUntil > 0f && bodyMaterial != null)
        {
            bodyMaterial.color = Color.white;
        }

        if (Time.time >= repositionAt)
        {
            PickNewAnchor();
            ScheduleReposition();
        }

        // Nayi jagah ki taraf dheere-dheere sarako (teleport nahi)
        anchor = Vector3.Lerp(anchor, targetAnchor,
            Time.deltaTime * 0.55f);

        // Strafe + door-nazdeek movement (Tauheed 30 Dec 2026:
        // drone khud door jaye aur nazdeek aaye) + halka bob
        float sway = Mathf.Sin(Time.time * strafeSpeed + strafePhase);
        float inOut = Mathf.Sin(Time.time * 0.38f + strafePhase * 1.7f);
        Vector3 right = Vector3.right;
        Vector3 toward = Vector3.forward;
        if (playerCamera != null)
        {
            Vector3 toPlayer = playerCamera.position - anchor;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
            {
                toward = toPlayer.normalized;
                right = Vector3.Cross(Vector3.up, toward);
            }
        }
        Vector3 pos = anchor + right * (sway * strafeAmount)
                    + toward * (inOut * 1.15f);
        // Player se na chipke, na bahut door gayab ho
        if (playerCamera != null)
        {
            Vector3 flat = pos - playerCamera.position;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist < 2.1f && dist > 0.01f)
                pos = playerCamera.position + flat / dist * 2.1f;
            else if (dist > 9.5f)
                pos = playerCamera.position + flat / dist * 9.5f;
            pos.y = anchor.y + Mathf.Sin(Time.time * 2.1f + strafePhase) * 0.07f;
        }
        transform.position = pos;

        // Drone hamesha SEEDHA rahe (tedha nahi): sirf yaw ghumao,
        // pitch/roll hamesha zero — munh player ki taraf
        if (playerCamera != null)
        {
            Vector3 look = playerCamera.position - pos;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
            {
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
        else
        {
            Vector3 e = transform.rotation.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, e.y, 0f);
        }
    }

    private void ScheduleReposition()
    {
        // Har 7-11 second me nayi jagah (door/nazdeek, side me)
        repositionAt = Time.time + UnityEngine.Random.Range(7f, 11f);
    }

    private void PickNewAnchor()
    {
        // Arena ke andar nayi jagah; player se na chipke, na gayab ho
        for (int attempt = 0; attempt < 4; attempt++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * arenaRadius;
            Vector3 candidate = arenaOrigin + new Vector3(offset.x, 0f, offset.y);
            candidate.y = Mathf.Clamp(
                anchor.y + UnityEngine.Random.Range(-0.25f, 0.35f),
                arenaOrigin.y - 0.5f, arenaOrigin.y + 0.55f);
            if (playerCamera != null)
            {
                Vector3 flat = candidate - playerCamera.position;
                flat.y = 0f;
                float dist = flat.magnitude;
                if (dist < 2.6f || dist > 10.5f) continue;
            }
            targetAnchor = candidate; // anchor dheere-dheere wahan jayega
            return;
        }
    }

    private void ApplyColours()
    {
        if (bodyMaterial != null) bodyMaterial.color = bodyColour;
        if (eyeMaterial != null) eyeMaterial.color = eyeColour;
        if (eye != null) eye.localScale = Vector3.one * 0.20f;
    }

    private void UpdateHealthBar()
    {
        if (barFill == null) return;
        float fraction = MaxHealth > 0 ? (float)Health / MaxHealth : 0f;
        Vector3 scale = barFill.localScale;
        scale.x = Mathf.Max(0.001f, 0.94f * fraction);
        barFill.localScale = scale;
        Vector3 pos = barFill.localPosition;
        pos.x = -0.47f * (1f - fraction); // baayein se ghatega
        barFill.localPosition = pos;
        if (barFillMaterial != null)
            barFillMaterial.color = fraction > 0.5f
                ? new Color(0.2f, 0.95f, 0.35f)
                : fraction > 0.25f
                    ? new Color(1f, 0.75f, 0.1f)
                    : new Color(0.95f, 0.15f, 0.15f);
    }

    private void OnDestroy()
    {
        if (hitCollider != null &&
            ByCollider.TryGetValue(hitCollider, out BotOpponent current) && current == this)
            ByCollider.Remove(hitCollider);
        if (ByActor.TryGetValue(ActorNumber, out BotOpponent byActor) && byActor == this)
            ByActor.Remove(ActorNumber);
    }
}
