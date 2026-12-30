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
    public int DamagePerHit => damagePerHit;
    public float FireRate => fireRate;

    /// <summary>Weapon variant (Features/WeaponCatalog) ke stats lagao. Sirf local gun par call hota hai.</summary>
    public void ApplyWeaponStats(int damage, float rate, int magazine, float reload, float range)
    {
        damagePerHit = Mathf.Max(1, damage);
        fireRate = Mathf.Max(0.1f, rate);
        magazineSize = Mathf.Max(1, magazine);
        reloadTime = Mathf.Max(0.1f, reload);
        maxRange = Mathf.Max(1f, range);
        fireInterval = 1f / fireRate;
        reloadWait = new WaitForSecondsRealtime(reloadTime);
        if (!IsReloading)
        {
            AmmoInMagazine = magazineSize;
            OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        }
    }
    public int MagazineSize => magazineSize;
    public bool IsReloading { get; private set; }

    public event Action<int, int> OnAmmoChanged;          // (ammo, magazineSize)
    public event Action OnHitConfirmed;                   // hit marker ke liye

    private static readonly Vector3 ScreenCenter = new Vector3(0.5f, 0.5f, 0f);

    private float fireInterval;                           // 1/fireRate, pehle se gina hua
    private float nextFireTime;
    private float rapidFireUntil = -1f;                   // power-up: kab tak tez goli
    private float rapidFireMultiplier = 1f;

    /// <summary>Rapid-fire power-up kitni der aur chalega (HUD chip).</summary>
    public float RapidFireRemaining => Mathf.Max(0f, rapidFireUntil - Time.time);

    /// <summary>Power-up: kuch seconds fire rate guna kar do.</summary>
    public void ApplyRapidFire(float seconds, float multiplier)
    {
        if (seconds <= 0f || multiplier <= 1f) return;
        rapidFireUntil = Mathf.Max(rapidFireUntil, Time.time + seconds);
        rapidFireMultiplier = multiplier;
    }

    /// <summary>Power-up: magazine turant full (reload ka intezaar nahi).</summary>
    public void RefillAmmo()
    {
        reloadGeneration++; // chal raha reload coroutine ab purana hai
        GunView.CancelReload();
        AmmoInMagazine = magazineSize;
        IsReloading = false;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        UIManager.Instance?.ShowReloading(false);
    }

    private float EffectiveFireInterval =>
        Time.time < rapidFireUntil ? fireInterval / rapidFireMultiplier : fireInterval;
    private WaitForSecondsRealtime reloadWait;                    // cache — har reload par naya nahi
    private int reloadGeneration;                         // purana reload coroutine pehchano
    private PlayerHealth ownHealth;                       // cache — mara ho to goli nahi

    // Last-hit cache: wahi dost phir hit ho to search hi nahi karna padta
    private Collider lastHitCollider;
    private PlayerHealth lastHitHealth;

    private void Awake()
    {
        AmmoInMagazine = magazineSize;
        fireInterval = 1f / fireRate;
        reloadWait = new WaitForSecondsRealtime(reloadTime);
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
        if (photonView != null && !photonView.IsMine) return; // sirf apni gun chalao
        if (ownHealth != null && !ownHealth.IsAlive) return; // mara hua goli nahi chalayega
        if (IsReloading) return;
        if (Time.time < nextFireTime) return;              // fire rate limit
        // MatchRunning guard HATAYA (30 Dec 2026 v1.26: solo wave me
        // timer chal raha tha phir bhi firing dead thi — HUD dikh
        // raha hai matlab match chal raha hai, TAG dabne par goli
        // chalni hi chahiye. Menu me TAG dikhta hi nahi.)

        if (AmmoInMagazine <= 0)
        {
            if (emptyClip != null) PlaySound(emptyClip);
            else GameSounds.PlayEmpty();
            StartCoroutine(Reload());
            return;
        }

        nextFireTime = Time.time + EffectiveFireInterval;
        AmmoInMagazine--;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);

        // Har goli ki halki awaaz pakki — clip na ho to pool wala
        // fallback (Tauheed 30 Dec 2026: goli nikalti dikhe + awaaz)
        if (shootClip != null) PlaySound(shootClip, 0.75f); // halki awaaz
        else GameSounds.PlayShoot();
        UIManager.Instance?.PlayShootFeedback();           // muzzle flash / recoil
        GunView.Kick();                                    // gun peeche jhatka khaye

        // AR camera Awake me na mila ho to yahan dobara dhoondho;
        // phir bhi na mile to goli mat chalao (crash se behtar hai)
        if (arCamera == null)
            arCamera = Camera.main;
        if (arCamera == null) return;

        // Screen ke center (crosshair) se ray bhejo
        Ray ray = arCamera.ViewportPointToRay(ScreenCenter);
        // Laser tracer: gun ke munh se nishane tak — goli chali hai
        // ye saaf dikhe (pehle kuch dikhta hi nahi tha)
        Transform gunT = arCamera.transform.Find("Gun");
        Vector3 muzzle = gunT != null
            ? gunT.TransformPoint(new Vector3(0f, 0.03f, 0.55f))
            : arCamera.transform.position + arCamera.transform.forward * 0.4f;
        bool rayHit = Physics.Raycast(ray, out RaycastHit hit, maxRange,
            hitLayers, QueryTriggerInteraction.Collide);
        LaserTracer.Show(muzzle,
            rayHit ? hit.point : ray.GetPoint(maxRange),
            new Color(0f, 0.85f, 1f));
        if (rayHit)
        {
            // Goli lagti hui dikhe: impact chamak hamesha (pool ho
            // ya na ho), uske upar pool wala effect bhi
            ImpactFlash.Show(hit.point, new Color(0f, 0.85f, 1f));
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
                    GameSounds.PlayHit(hit.point);
                }
            }
            else if (targetHealth == null)
            {
                // Offline bot ya power-up? Dono ka lookup Dictionary se
                // O(1) hai. Saathi bot ko goli nahi lagegi (no friendly fire).
                if (BotOpponent.TryGetByCollider(hit.collider, out BotOpponent bot) &&
                    bot.IsAlive && bot.IsHostileToPlayer)
                {
                    // Drone health 100, hamari har goli par 10% kam
                    // (Tauheed 30 Dec 2026) — hamesha 10 damage,
                    // 10 goliyan = drone khatam, mare to naya aayega
                    bot.TakeDamage(10, PhotonNetwork.LocalPlayer.ActorNumber, hit.point);
                    OnHitConfirmed?.Invoke();
                    UIManager.Instance?.ShowHitMarker();
                    GameSounds.PlayHit(hit.point);
                }
                else if (PowerUpPickup.TryGetByCollider(hit.collider, out PowerUpPickup pickup))
                {
                    pickup.CollectByShot();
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

    /// <summary>
    /// Reload button ya magazine khaali hone par. Reload kabhi bhi
    /// ho sakta hai (Tauheed 30 Dec 2026): aadhi goliyan bachi hon,
    /// ek goli khatam hui ho, ya saari khatam — sirf magazine
    /// poori full ho tab reload ka koi matlab nahi.
    /// </summary>
    public IEnumerator Reload()
    {
        if (IsReloading || AmmoInMagazine == magazineSize) yield break;
        IsReloading = true;
        int generation = ++reloadGeneration;
        if (reloadClip != null) PlaySound(reloadClip);
        else GameSounds.PlayReload();
        GunView.PlayReload(reloadTime); // magazine nikalne-lagne ka animation
        UIManager.Instance?.ShowReloading(true);

        yield return reloadWait; // cached — allocation nahi

        // Beech me ammo power-up/respawn se full ho gaya tha —
        // ye purana reload ab kuch na kare (naya reload chal sakta hai)
        if (generation != reloadGeneration) yield break;

        AmmoInMagazine = magazineSize;
        IsReloading = false;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        UIManager.Instance?.ShowReloading(false);
    }

    public void ReloadButton() => StartCoroutine(Reload());

    /// <summary>Respawn / match shuru par magazine full.</summary>
    public void ResetAmmo(PlayerHealth ignored = null)
    {
        reloadGeneration++;
        GunView.CancelReload();
        AmmoInMagazine = magazineSize;
        IsReloading = false;
        OnAmmoChanged?.Invoke(AmmoInMagazine, magazineSize);
        UIManager.Instance?.ShowReloading(false);
    }

    private void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (gunAudio != null && clip != null)
            gunAudio.PlayOneShot(clip, volume);
    }
}
