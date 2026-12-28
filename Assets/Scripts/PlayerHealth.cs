using UnityEngine;
using Photon.Pun;
using System;
using System.Collections;

/// <summary>
/// PlayerHealth — har player ki health, damage sync aur respawn.
/// Jab goli lagti hai, shooter RPC bhejta hai; damage us player ke
/// apne phone par apply hota hai (owner-authoritative, simple aur cheat-resistant
/// utna hi jitna doston ke beech khelne ke liye chahiye).
/// Health Photon custom property me bhi sync hoti hai taaki HUD/scoreboard
/// sabko sahi dikhe.
///
/// PERFORMANCE TECHNIQUE:
/// - Custom property ki key chhoti hai ("h", "a" — "health"/"alive" nahi).
///   Har update me key network par jaati hai; chhoti key = kam data.
/// - Hashtable ek hi baar banta hai aur reuse hota hai. Pehle har hit par
///   naya Hashtable banta tha — har goli par allocation.
/// - Property sirf tab bhejte hain jab value asal me badli ho
///   (lastSynced check). Bina badlaav ke network traffic zero.
/// - WaitForSeconds cache hai — respawn par naya object nahi banta.
/// - PlayerRegistry me khud ko register karta hai taaki shooter ko
///   hitbox se player O(1) me mile, component search na karna pade.
/// - Spawn protection (2 second): respawn hote hi goli nahi lagegi,
///   warna dost khada hokar baar-baar maar dega (spawn-kill).
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class PlayerHealth : MonoBehaviourPun
{
    // Custom property keys — chhoti rakho, har update me network par jaati hain
    public const string HealthKey = "h";
    public const string AliveKey = "a";

    [Header("Health settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float respawnDelay = 3f;          // marne ke baad kitni der me wapas
    [SerializeField] private float spawnProtection = 2f;       // respawn ke baad kitni der goli nahi lagegi

    [Header("Hitbox (khaali chhoda to child colliders khud dhundh lega)")]
    [SerializeField] private Collider[] hitboxColliders;

    public int CurrentHealth { get; private set; }
    public bool IsAlive { get; private set; } = true;
    public int MaxHealth => maxHealth;
    public Collider[] HitboxColliders => hitboxColliders;
    public int ActorNumber => photonView.Owner != null ? photonView.Owner.ActorNumber : -1;

    /// <summary>Respawn ke turant baad wali protection chal rahi hai kya?</summary>
    public bool IsProtected => Time.time < protectedUntil;
    public float RespawnDelay => respawnDelay;
    public float SpawnProtectionRemaining => Mathf.Max(0f, protectedUntil - Time.time);

    // UI / GameManager ke liye events
    public event Action<int, int> OnHealthChanged;        // (current, max)
    public event Action<PlayerHealth> OnDied;             // ye player mara
    public event Action<PlayerHealth> OnRespawned;

    private float protectedUntil;
    private WaitForSeconds respawnWait;                   // cache — har death par naya nahi

    // Reuse hone wala Hashtable + aakhri bheji hui values (duplicate send rokne ke liye)
    private readonly ExitGames.Client.Photon.Hashtable syncProps =
        new ExitGames.Client.Photon.Hashtable();
    private int lastSyncedHealth = -1;
    private bool lastSyncedAlive;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        respawnWait = new WaitForSeconds(respawnDelay);

        // Hitbox cache ek hi baar banta hai (Awake me), gameplay me search nahi
        if (hitboxColliders == null || hitboxColliders.Length == 0)
            hitboxColliders = GetComponentsInChildren<Collider>(true);
    }

    private void Start()
    {
        // Apna hitbox apne phone par band rakho: warna apni goli ki ray
        // sabse pehle apne hi capsule se takrayegi aur dost tak jayegi
        // hi nahi, aur apna pardarshi capsule camera me dikhega bhi.
        // Doston ke phone par yehi hitbox chalu rehta hai — wahi asli
        // nishana hai.
        if (photonView.IsMine && hitboxColliders != null)
        {
            for (int i = 0; i < hitboxColliders.Length; i++)
                if (hitboxColliders[i] != null)
                    hitboxColliders[i].enabled = false;
            // Sirf apna capsule chhupao — child hit-effect pool ke
            // renderer chalu rehne chahiye.
            var ownRenderer = GetComponent<MeshRenderer>();
            if (ownRenderer != null) ownRenderer.enabled = false;
        }

        // Registry me daal do — shooter ko hitbox se O(1) lookup milega
        PlayerRegistry.Register(this);

        // Apni health property me daal do taaki baaki sabko dikhe
        if (photonView.IsMine)
            SyncHealthProperty();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void OnDestroy()
    {
        PlayerRegistry.Unregister(this);
    }

    /// <summary>
    /// Shooter ye call karta hai jab uski goli is player ko lage.
    /// RPC is player ke owner ke phone par jaata hai.
    /// </summary>
    public void RequestDamage(int damage, int shooterActorNumber)
    {
        if (!IsAlive) return;
        photonView.RPC(nameof(RpcTakeDamage), photonView.Owner, damage, shooterActorNumber);
    }

    [PunRPC]
    private void RpcTakeDamage(int damage, int shooterActorNumber)
    {
        // Sirf owner ka phone hi apni health kam karega.
        // Spawn protection me goli nahi lagegi.
        if (!photonView.IsMine || !IsAlive || IsProtected) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        SyncHealthProperty();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        // Hit flash / vibration UI ko batao
        UIManager.Instance?.ShowDamageFlash();
        GameSounds.PlayHurt();
        if (GameSettings.HapticsEnabled) Handheld.Vibrate();

        if (CurrentHealth <= 0)
            Die(shooterActorNumber);
    }

    private void Die(int killerActorNumber)
    {
        IsAlive = false;
        SyncHealthProperty();
        OnDied?.Invoke(this);

        // Sabko batao kaun mara, kisne maara (score + kill feed ke liye).
        // Ye RPC sirf death par jaata hai (match me kuch baar), isliye
        // broadcast theek hai — har goli par broadcast nahi hota.
        photonView.RPC(nameof(RpcOnPlayerDied), RpcTarget.All, ActorNumber, killerActorNumber);

        StartCoroutine(RespawnAfterDelay());
    }

    [PunRPC]
    private void RpcOnPlayerDied(int victimActorNumber, int killerActorNumber)
    {
        GameManager.Instance?.RegisterKill(victimActorNumber, killerActorNumber);
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return respawnWait; // cached — allocation nahi

        CurrentHealth = maxHealth;
        IsAlive = true;
        protectedUntil = Time.time + spawnProtection; // spawn-kill se bachao
        SyncHealthProperty();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnRespawned?.Invoke(this);

        Debug.Log("[PlayerHealth] Respawn ho gaya, health full, 2s protection.");
    }

    /// <summary>
    /// Health ko Photon custom property me sync karo (scoreboard ke liye).
    /// Sirf tab bhejta hai jab value asal me badli ho.
    /// </summary>
    private void SyncHealthProperty()
    {
        if (!photonView.IsMine) return;
        if (CurrentHealth == lastSyncedHealth && IsAlive == lastSyncedAlive) return;

        lastSyncedHealth = CurrentHealth;
        lastSyncedAlive = IsAlive;
        syncProps[HealthKey] = CurrentHealth;
        syncProps[AliveKey] = IsAlive;
        PhotonNetwork.LocalPlayer.SetCustomProperties(syncProps);
    }

    /// <summary>
    /// Power-up heal. Sirf apne phone par (owner), health property
    /// purane raste se sync ho jaati hai — naya network call nahi.
    /// </summary>
    public void Heal(int amount)
    {
        if (!photonView.IsMine || !IsAlive || amount <= 0) return;
        int healed = Mathf.Min(maxHealth, CurrentHealth + amount);
        if (healed == CurrentHealth) return;
        CurrentHealth = healed;
        SyncHealthProperty();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    /// <summary>
    /// Power-up shield: kuch seconds goli nahi lagegi. Wahi
    /// spawn-protection wala timer hai, isliye HUD ka shield countdown
    /// khud dikh jata hai.
    /// </summary>
    public void GrantShield(float seconds)
    {
        if (!photonView.IsMine || !IsAlive || seconds <= 0f) return;
        protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);
    }

    /// <summary>Match shuru/reset par health full karo.</summary>
    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        IsAlive = true;
        protectedUntil = Time.time + spawnProtection; // match shuru me bhi fair start
        if (photonView.IsMine)
            SyncHealthProperty();
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
