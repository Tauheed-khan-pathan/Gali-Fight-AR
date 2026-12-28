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

    private CapsuleCollider hitbox;
    private Transform eye;
    private Transform barFill;
    private Material barFillMaterial;
    private Material bodyMaterial;
    private Material eyeMaterial;
    private Color bodyColour;
    private Color eyeColour;

    // Movement state
    private Vector3 anchor;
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

    /// <summary>Pool ke liye bot banao (BotSquad ek baar banata hai).</summary>
    public static BotOpponent Create(Transform parent, int slot)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "BotDrone" + slot;
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(0.62f, 0.8f, 0.62f); // ~1.6m uncha

        var bot = go.AddComponent<BotOpponent>();
        bot.hitbox = go.GetComponent<CapsuleCollider>();
        bot.bodyMaterial = FeatureUi.WorldMaterial(Color.magenta);
        go.GetComponent<MeshRenderer>().material = bot.bodyMaterial;

        // Aankh (charge telegraph yahin chamakta hai)
        var eyeGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        eyeGo.name = "Eye";
        eyeGo.transform.SetParent(go.transform, false);
        eyeGo.transform.localPosition = new Vector3(0f, 0.42f, 0.40f);
        eyeGo.transform.localScale = Vector3.one * 0.30f;
        Destroy(eyeGo.GetComponent<Collider>());
        bot.eye = eyeGo.transform;
        bot.eyeMaterial = FeatureUi.WorldMaterial(Color.white);
        eyeGo.GetComponent<MeshRenderer>().material = bot.eyeMaterial;

        // Neeche hover disc — drone hawa me tairta lage
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "HoverDisc";
        disc.transform.SetParent(go.transform, false);
        disc.transform.localPosition = new Vector3(0f, -1.08f, 0f);
        disc.transform.localScale = new Vector3(1.15f, 0.05f, 1.15f);
        Destroy(disc.GetComponent<Collider>());
        disc.GetComponent<MeshRenderer>().material = bot.bodyMaterial;

        // Health bar (sir ke upar): peeche kaala, aage hara->laal
        var barBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barBg.name = "HealthBarBg";
        barBg.transform.SetParent(go.transform, false);
        barBg.transform.localPosition = new Vector3(0f, 1.18f, 0f);
        barBg.transform.localScale = new Vector3(0.98f, 0.11f, 0.03f);
        Destroy(barBg.GetComponent<Collider>());
        barBg.GetComponent<MeshRenderer>().material =
            FeatureUi.WorldMaterial(new Color(0.05f, 0.05f, 0.08f));

        var barFillGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barFillGo.name = "HealthBarFill";
        barFillGo.transform.SetParent(go.transform, false);
        barFillGo.transform.localPosition = new Vector3(0f, 1.18f, 0.03f);
        barFillGo.transform.localScale = new Vector3(0.94f, 0.08f, 0.03f);
        Destroy(barFillGo.GetComponent<Collider>());
        bot.barFillMaterial = FeatureUi.WorldMaterial(new Color(0.2f, 0.95f, 0.35f));
        barFillGo.GetComponent<MeshRenderer>().material = bot.barFillMaterial;
        bot.barFill = barFillGo.transform;

        if (bot.hitbox != null)
            ByCollider[bot.hitbox] = bot;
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
        strafeAmount = UnityEngine.Random.Range(0.8f, 1.4f);
        anchor = position;
        transform.position = position;
        transform.localScale = new Vector3(0.62f, 0.8f, 0.62f);
        transform.rotation = Quaternion.identity;
        if (hitbox != null) hitbox.enabled = true;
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
        if (hitbox != null) hitbox.enabled = false; // goli paar jaayegi
        OnDied?.Invoke(this, killerActorNumber);
    }

    /// <summary>Goli chalane se pehle aankh laal + badi (fair warning).</summary>
    public void SetCharging(bool on)
    {
        if (charging == on) return;
        charging = on;
        if (eye != null)
            eye.localScale = Vector3.one * (on ? 0.44f : 0.30f);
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
            transform.localScale = new Vector3(0.62f, 0.8f, 0.62f) * s;
            return;
        }
        if (!IsAlive) return;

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

        // Anchor ke aas-paas strafe + halka bob — nishana mushkil, lag nahi
        float sway = Mathf.Sin(Time.time * strafeSpeed + strafePhase);
        Vector3 right = Vector3.right;
        if (playerCamera != null)
        {
            Vector3 toPlayer = playerCamera.position - anchor;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
                right = Vector3.Cross(Vector3.up, toPlayer.normalized);
        }
        Vector3 pos = anchor + right * (sway * strafeAmount);
        pos.y = anchor.y + Mathf.Sin(Time.time * 2.1f + strafePhase) * 0.14f;
        transform.position = pos;

        // Player ki taraf munh rakho (sirf yaw — drone ulta nahi hoga)
        if (playerCamera != null)
        {
            Vector3 look = playerCamera.position - pos;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        }
    }

    private void ScheduleReposition()
    {
        repositionAt = Time.time + UnityEngine.Random.Range(3.5f, 6.5f);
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
            anchor = candidate;
            return;
        }
    }

    private void ApplyColours()
    {
        if (bodyMaterial != null) bodyMaterial.color = bodyColour;
        if (eyeMaterial != null) eyeMaterial.color = eyeColour;
        if (eye != null) eye.localScale = Vector3.one * 0.30f;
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
        if (hitbox != null &&
            ByCollider.TryGetValue(hitbox, out BotOpponent current) && current == this)
            ByCollider.Remove(hitbox);
        if (ByActor.TryGetValue(ActorNumber, out BotOpponent byActor) && byActor == this)
            ByActor.Remove(ActorNumber);
    }
}
