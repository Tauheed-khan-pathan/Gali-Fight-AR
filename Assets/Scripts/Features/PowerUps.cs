using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PowerUps — AR me tairte hue pickups: Heal, Shield, Rapid Fire, Ammo.
/// Timer par camera ke saamne spawn hote hain; goli maar kar ya paas
/// jaakar uthao. Effect sirf apne phone par lagta hai (health/shield
/// purane sync raste se doston ko dikh bhi jaata hai) — isliye asli
/// multiplayer me bhi bina naye Photon call ke chalta hai, har phone
/// par apne pickups bante hain.
///
/// Rang pehchan: Hara = Heal, Cyan = Shield, Narangi = Rapid Fire,
/// Sunehra = Ammo. Pool se bante hain, match ke beech Instantiate nahi.
/// </summary>
public enum PowerUpKind
{
    Heal = 0,
    Shield = 1,
    RapidFire = 2,
    Ammo = 3,
}

public class PowerUpPickup : MonoBehaviour
{
    public PowerUpKind Kind { get; private set; }
    public bool IsActivePickup { get; private set; }
    public float ExpireAt { get; private set; }

    /// <summary>Spawner set karta hai — goli lagne par ye chalta hai.</summary>
    public Action<PowerUpPickup> CollectHandler;

    private static readonly Dictionary<Collider, PowerUpPickup> ByCollider =
        new Dictionary<Collider, PowerUpPickup>(8);

    public static bool TryGetByCollider(Collider collider, out PowerUpPickup pickup)
    {
        pickup = null;
        return collider != null && ByCollider.TryGetValue(collider, out pickup);
    }

    private readonly GameObject[] shapes = new GameObject[4];
    private SphereCollider trigger;
    private Vector3 basePosition;
    private float bobPhase;

    public static PowerUpPickup Create(Transform parent, int slot)
    {
        var go = new GameObject("PowerUp" + slot);
        go.transform.SetParent(parent, false);
        var pickup = go.AddComponent<PowerUpPickup>();
        pickup.trigger = go.AddComponent<SphereCollider>();
        pickup.trigger.radius = 0.52f;
        pickup.trigger.isTrigger = true;
        ByCollider[pickup.trigger] = pickup;

        // Har kind ki apni shakal + rang, spawn par sirf wahi dikhta hai
        pickup.shapes[(int)PowerUpKind.Heal] = Shape(go.transform, "HealShape",
            PrimitiveType.Sphere, new Color(0.20f, 0.95f, 0.35f), 0.42f);
        pickup.shapes[(int)PowerUpKind.Shield] = Shape(go.transform, "ShieldShape",
            PrimitiveType.Cube, FeatureUi.NeonCyan, 0.40f);
        pickup.shapes[(int)PowerUpKind.RapidFire] = Shape(go.transform, "RapidShape",
            PrimitiveType.Capsule, new Color(1.00f, 0.50f, 0.10f), 0.34f);
        pickup.shapes[(int)PowerUpKind.Ammo] = Shape(go.transform, "AmmoShape",
            PrimitiveType.Cylinder, FeatureUi.Gold, 0.36f);

        // Neeche halki disc — pickup zameen se juda lage, hawa me khoye nahi
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "BaseDisc";
        disc.transform.SetParent(go.transform, false);
        disc.transform.localPosition = new Vector3(0f, -0.42f, 0f);
        disc.transform.localScale = new Vector3(0.62f, 0.035f, 0.62f);
        Destroy(disc.GetComponent<Collider>());
        disc.GetComponent<MeshRenderer>().material =
            FeatureUi.WorldMaterial(new Color(0.12f, 0.12f, 0.16f));

        go.SetActive(false);
        return pickup;
    }

    private static GameObject Shape(Transform parent, string name,
        PrimitiveType type, Color colour, float scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;
        Destroy(go.GetComponent<Collider>()); // hit sirf root trigger par
        go.GetComponent<MeshRenderer>().material = FeatureUi.WorldMaterial(colour);
        go.SetActive(false);
        return go;
    }

    public void Activate(PowerUpKind kind, Vector3 position, float lifetime)
    {
        Kind = kind;
        IsActivePickup = true;
        ExpireAt = Time.time + lifetime;
        basePosition = position;
        bobPhase = UnityEngine.Random.Range(0f, 6.28f);
        transform.position = position;
        for (int i = 0; i < shapes.Length; i++)
            shapes[i].SetActive(i == (int)kind);
        gameObject.SetActive(true);
    }

    public void Deactivate()
    {
        IsActivePickup = false;
        gameObject.SetActive(false);
    }

    /// <summary>ShootingController ka hook: goli lagi, pickup uthao.</summary>
    public void CollectByShot()
    {
        if (IsActivePickup)
            CollectHandler?.Invoke(this);
    }

    private void Update()
    {
        if (!IsActivePickup) return;
        // Tairna + ghoomna — door se dikhe ki ye uthane wali cheez hai
        Vector3 pos = basePosition;
        pos.y += Mathf.Sin(Time.time * 2.4f + bobPhase) * 0.10f;
        transform.position = pos;
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);

        // Khatam hone se pehle blink (hide-flashes on ho to bilkul nahi)
        float remaining = ExpireAt - Time.time;
        GameObject shape = shapes[(int)Kind];
        if (remaining < 3f && !GameSettings.HideFlashes)
        {
            bool visible = Mathf.FloorToInt(Time.time * 5f) % 2 == 0;
            if (shape.activeSelf != visible) shape.SetActive(visible);
        }
        else if (!shape.activeSelf)
        {
            shape.SetActive(true);
        }
    }

    private void OnDestroy()
    {
        if (trigger != null &&
            ByCollider.TryGetValue(trigger, out PowerUpPickup current) && current == this)
            ByCollider.Remove(trigger);
    }
}

/// <summary>
/// PowerUpSpawner — timer par pickup rakhta hai, uthane par effect
/// lagata hai. MatchDirector match shuru par Start, khatam par Stop
/// karta hai.
/// </summary>
public class PowerUpSpawner : MonoBehaviour
{
    private const int PoolSize = 4;
    private const int MaxActive = 2;
    private const float SpawnEvery = 12f;
    private const float Lifetime = 22f;
    private const float CollectDistance = 1.35f;

    public const int HealAmount = 40;
    public const float ShieldSeconds = 5f;
    public const float RapidSeconds = 8f;
    public const float RapidMultiplier = 1.8f;

    /// <summary>Pickup utha: (kind) — director toast/awaaz dikhata hai.</summary>
    public event Action<PowerUpKind> OnCollected;

    private readonly PowerUpPickup[] pool = new PowerUpPickup[PoolSize];
    private bool running;
    private float nextSpawnAt;
    private Transform playerCamera;

    public static string LabelFor(PowerUpKind kind)
    {
        switch (kind)
        {
            case PowerUpKind.Heal: return "HEAL +" + HealAmount;
            case PowerUpKind.Shield: return "SHIELD " + (int)ShieldSeconds + "s";
            case PowerUpKind.RapidFire: return "RAPID FIRE " + (int)RapidSeconds + "s";
            default: return "AMMO FULL";
        }
    }

    private void Awake()
    {
        var root = new GameObject("PowerUpPool");
        root.transform.SetParent(transform, false);
        for (int i = 0; i < PoolSize; i++)
        {
            pool[i] = PowerUpPickup.Create(root.transform, i);
            pool[i].CollectHandler = Collect;
        }
    }

    public void StartSpawning(Transform camera)
    {
        StopSpawning();
        playerCamera = camera;
        running = true;
        nextSpawnAt = Time.time + 6f; // pehla pickup jald, phir har 12s
    }

    public void StopSpawning()
    {
        running = false;
        for (int i = 0; i < PoolSize; i++)
            if (pool[i] != null) pool[i].Deactivate();
    }

    private void Update()
    {
        if (!running) return;
        if (GameManager.Instance != null && !GameManager.Instance.MatchRunning) return;
        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;
        if (playerCamera == null) return;

        float now = Time.time;
        int active = 0;
        for (int i = 0; i < PoolSize; i++)
        {
            PowerUpPickup pickup = pool[i];
            if (!pickup.IsActivePickup) continue;
            if (now >= pickup.ExpireAt)
            {
                pickup.Deactivate();
                continue;
            }
            active++;

            // Paas jaakar uthao (goli se uthana ShootingController se hai).
            // Heal full health par paas jaane se nahi uthega — bacha kar rakho.
            PlayerHealth local = PlayerRegistry.Local;
            if (local != null && local.IsAlive &&
                Vector3.Distance(playerCamera.position, pickup.transform.position)
                    <= CollectDistance &&
                !(pickup.Kind == PowerUpKind.Heal &&
                  local.CurrentHealth >= local.MaxHealth))
            {
                Collect(pickup);
                active--;
            }
        }

        if (now >= nextSpawnAt)
        {
            nextSpawnAt = now + SpawnEvery;
            if (active < MaxActive)
                SpawnOne();
        }
    }

    private void SpawnOne()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            if (pool[i].IsActivePickup) continue;
            var kind = (PowerUpKind)UnityEngine.Random.Range(0, 4);

            Vector3 forward = playerCamera.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 pos = playerCamera.position
                + forward * UnityEngine.Random.Range(2.6f, 4.2f)
                + right * UnityEngine.Random.Range(-1.8f, 1.8f);
            pos.y = playerCamera.position.y + UnityEngine.Random.Range(-0.25f, 0.45f);

            pool[i].Activate(kind, pos, Lifetime);
            return;
        }
    }

    private void Collect(PowerUpPickup pickup)
    {
        if (!running || pickup == null || !pickup.IsActivePickup) return;
        PowerUpKind kind = pickup.Kind;
        pickup.Deactivate();

        PlayerHealth local = PlayerRegistry.Local;
        ShootingController gun = local != null
            ? local.GetComponent<ShootingController>() : null;

        switch (kind)
        {
            case PowerUpKind.Heal:
                if (local != null) local.Heal(HealAmount);
                break;
            case PowerUpKind.Shield:
                if (local != null) local.GrantShield(ShieldSeconds);
                break;
            case PowerUpKind.RapidFire:
                if (gun != null) gun.ApplyRapidFire(RapidSeconds, RapidMultiplier);
                break;
            case PowerUpKind.Ammo:
                if (gun != null) gun.RefillAmmo();
                break;
        }
        OnCollected?.Invoke(kind);
    }
}
