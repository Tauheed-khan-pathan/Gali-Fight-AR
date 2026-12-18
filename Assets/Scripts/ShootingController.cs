using UnityEngine;
using Photon.Pun;
using System;
using System.Collections;

/// <summary>
/// ShootingController — crosshair se raycast karke goli chalata hai.
/// AR me asli dost camera me dikhta hai; uske phone ki position Photon se
/// sync hoti hai, aur us position par ek invisible hitbox (capsule collider)
/// laga hota hai. Crosshair us hitbox par ho aur FIRE dabao = hit.
///
/// Note: hitbox dost ke phone ki jagah par hota hai — matlab nishana
/// dost ke shareer par nahi, uske phone par lagana hoga. Ye is type ke
/// saare AR laser-tag games ki buniyadi seema hai; bada hitbox rakhne se
/// khel aasan aur mazedaar rehta hai.
///
/// PERFORMANCE TECHNIQUE:
/// - Hit player dhundhna teen step me, sabse tez pehle:
///   1) Last-hit cache: lagataar goliyan aksar usi dost ko lagti hain,
///      wahi collider phir aaya to seedha cached reference (O(1), koi search nahi).
///   2) PlayerRegistry Dictionary lookup: collider -> PlayerHealth, O(1).
///   3) GetComponentInParent sirf aakhri upaay (registry miss ho tab).
/// - Physics.Raycast (single hit) — RaycastAll KABHI nahi, wo har baar
///   naya array banata hai. Raycast khud allocation-free hai.
/// - Layer mask sirf "Player" layer par rakho (Inspector me): ray baaki
///   cheezon (AR plane, deewar) ko check hi nahi karega — tez bhi, sahi bhi.
/// - Hit effect ObjectPool se aata hai, Instantiate nahi hota.
/// - WaitForSeconds (reload) cache hai. Fire interval pehle se gin kar rakha
///   hai, har goli par division nahi.
/// - Mara hua player goli nahi chala sakta (pehle ye bug tha).
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class ShootingController : MonoBehaviourPun
{
    [Header("Gun settings")]
    [SerializeField] private int damagePerHit = 20;       // 5 hit = kill (100 health)
    [SerializeField] private float fireRate = 4f;         // goli per second
    [SerializeField] private int magazineSize = 12;       // ek magazine me goliyan
    [SerializeField] private float reloadTime = 1.5f;     // reload seconds
    [SerializeField] private float maxRange = 30f;        // meter — isse door goli nahi lagegi

    [Header("References")]
    [SerializeField] private Camera arCamera;             // AR camera (crosshair = screen center)
    [SerializeField] private LayerMask hitLayers = ~0;    // Inspector me sirf "Player" layer tick karo
    [SerializeField] private AudioSource gunAudio;        // apni goli ki awaaz (2D)
    [SerializeField] private AudioClip shootClip;
    [SerializeField] private AudioClip reloadClip;
    [SerializeField] private AudioClip emptyClip;

    [Header("Effects (pool se — khaali chhoda to effect nahi dikhega)")]
    [SerializeField] private ObjectPool hitEffectPool;
    [SerializeField] private float hitEffectLife = 0.3f;

    public int AmmoInMagazine { get; private set; }
    public int MagazineSize => magazineSize;
    public bool IsReloading { get; private set; }

    public event Action<int, int> OnAmmoChanged;          // (ammo, magazineSize)
    public event Action OnHitConfirmed;                   // hit marker ke liye

    private static readonly Vector3 ScreenCenter = new Vector3(0.5f, 0.5f, 0f);

    private float fireInterval;                           // 1/fireRate, pehle se gina hua
    private float nextFireTime;
    private WaitForSeconds reloadWait;                    // cache — har reload par naya nahi
    private PlayerHealth ownHealth;                       // cache — mara ho to goli nahi

    // Last-hit cache: wahi dost phir hit ho to search hi nahi karna padta
    private Collider lastHitCollider;
    private PlayerHealth lastHitHealth;

    private void Awake()
    {
        AmmoInMagazine = magazineSize;
        fireInterval = 1f / fireRate;
        reloadWait = new WaitForSeconds(reloadTime);
        ownHealth = GetComponent<PlayerHealth>();
        if (arCamera == null)
            arCamera = Camera.main; // Awake me ek baar theek hai, Update me kabhi nahi
    }

    private void Start()
    {
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        if (ownHealth != null)
            ownHealth.OnRespawned += ResetAmmo; // respawn par magazine full
    }

    private void OnDestroy()
    {
        if (ownHealth != null)
            ownHealth.OnRespawned -= ResetAmmo;
    }

    /// <summary>FIRE button dabne par UIManager ye call karta hai.</summary>
    public void TryShoot()
    {
        if (!photonView.IsMine) return;                    // sirf apni gun chalao
        if (ownHealth != null && !ownHealth.IsAlive) return; // mara hua goli nahi chalayega
        if (IsReloading) return;
        if (Time.time < nextFireTime) return;              // fire rate limit
        if (GameManager.Instance != null && !GameManager.Instance.MatchRunning) return;

        if (AmmoInMagazine <= 0)
        {
            PlaySound(emptyClip);
            StartCoroutine(Reload());
            return;
        }

        nextFireTime = Time.time + fireInterval;
        AmmoInMagazine--;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);

        PlaySound(shootClip);
        UIManager.Instance?.PlayShootFeedback();           // muzzle flash / recoil

        // Screen ke center (crosshair) se ray bhejo
        Ray ray = arCamera.ViewportPointToRay(ScreenCenter);
        if (Physics.Raycast(ray, out RaycastHit hit, maxRange, hitLayers,
                QueryTriggerInteraction.Collide))
        {
            // Hit effect pool se (Instantiate nahi)
            if (hitEffectPool != null)
                hitEffectPool.GetForDuration(hit.point, Quaternion.identity, hitEffectLife);

            PlayerHealth targetHealth = ResolveTarget(hit.collider);

            // Apne aap ko goli nahi lagni chahiye; team mode me teammate ko bhi nahi
            if (targetHealth != null && !targetHealth.photonView.IsMine && targetHealth.IsAlive)
            {
                if (GameManager.Instance == null ||
                    !GameManager.Instance.IsTeammate(targetHealth.ActorNumber))
                {
                    targetHealth.RequestDamage(damagePerHit, PhotonNetwork.LocalPlayer.ActorNumber);
                    OnHitConfirmed?.Invoke();
                    UIManager.Instance?.ShowHitMarker();
                }
            }
        }

        if (AmmoInMagazine <= 0)
            StartCoroutine(Reload());
    }

    /// <summary>
    /// Hitbox collider se PlayerHealth nikalo — sabse tez tareeka pehle.
    /// 1) Last-hit cache  2) Registry Dictionary O(1)  3) Component search (rare)
    /// </summary>
    private PlayerHealth ResolveTarget(Collider hitCollider)
    {
        if (hitCollider == lastHitCollider)
            return lastHitHealth;

        PlayerHealth health;
        if (!PlayerRegistry.TryGetByHitbox(hitCollider, out health))
            health = hitCollider.GetComponentInParent<PlayerHealth>();

        lastHitCollider = hitCollider;
        lastHitHealth = health;
        return health;
    }

    /// <summary>Reload button ya magazine khaali hone par.</summary>
    public IEnumerator Reload()
    {
        if (IsReloading || AmmoInMagazine == magazineSize) yield break;
        IsReloading = true;
        PlaySound(reloadClip);
        UIManager.Instance?.ShowReloading(true);

        yield return reloadWait; // cached — allocation nahi

        AmmoInMagazine = magazineSize;
        IsReloading = false;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        UIManager.Instance?.ShowReloading(false);
    }

    public void ReloadButton() => StartCoroutine(Reload());

    /// <summary>Respawn / match shuru par magazine full.</summary>
    public void ResetAmmo(PlayerHealth ignored = null)
    {
        AmmoInMagazine = magazineSize;
        IsReloading = false;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        UIManager.Instance?.ShowReloading(false);
    }

    private void PlaySound(AudioClip clip)
    {
        if (gunAudio != null && clip != null)
            gunAudio.PlayOneShot(clip);
    }
}
