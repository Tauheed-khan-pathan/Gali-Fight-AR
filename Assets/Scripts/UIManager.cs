using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Photon.Pun;

/// <summary>
/// UIManager — menu screen (name, room code, create/join) aur game HUD
/// (health bar, ammo, score, timer, hit marker, damage flash) sambhalta hai.
/// Saara player-facing text English me hai (game English-only hai).
///
/// PERFORMANCE TECHNIQUE:
/// - String cache (lookup table): HUD par dikhne wali har value ki string
///   pehle se bani hui hai — health "0".."200", timer "0:00".."9:59",
///   ammo "a / magazine", score 100 ke step me, player count.
///   HUD update matlab sirf array se string uthana, O(1), zero allocation.
///   String interpolation ($"{ammo} / {mag}") har update par nayi string
///   banata tha — gameplay me wo bilkul band hai.
/// - Timer text sirf second badalne par set hota hai (GameManager bhi
///   event second me ek baar bhejta hai — dohari hifazat).
/// - Hit marker / damage flash / muzzle flash coroutine se nahi,
///   timestamp se chalte hain: "kab band karna hai" note kar lo,
///   Update sirf time compare karta hai. Coroutine har hit par
///   enumerator object banata tha.
/// - Events sahi se subscribe/unsubscribe hote hain. Pehle BindLocalPlayer
///   har baar naye listener jod deta tha (duplicate fire = bug) aur
///   GameManager ke timer/score/result event wire hi nahi hue the.
/// - Canvas ke liye note (Inspector me karna hai): Menu, HUD aur Result
///   ke alag Canvas rakho. Ek Canvas me kuch bhi badle to poora Canvas
///   dobara banta hai (rebuild) — HUD alag rakhne se menu ka kharcha
///   gameplay me nahi aata. HUD Canvas par "Pixel Perfect" band rakho.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Menu panel")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button joinRoomButton;
    [SerializeField] private TMP_Text menuStatusText;     // "Connecting..." / error
    [SerializeField] private TMP_Text roomCodeText;       // "Room Code: K7PX"
    [SerializeField] private TMP_Text playerCountText;    // "Players: 3/6"
    [SerializeField] private Button startMatchButton;     // sirf master client ko dikhega

    [Header("HUD panel")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private GameObject reloadingText;
    [SerializeField] private Image hitMarker;             // crosshair par X
    [SerializeField] private Image damageFlash;           // screen kinare laal flash
    [SerializeField] private GameObject muzzleFlash;      // gun ke munh par chamak (optional)
    [SerializeField] private Button fireButton;
    [SerializeField] private Button reloadButton;

    [Header("Result panel")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private Button backToMenuButton;

    private ShootingController myGun;
    private PlayerHealth myHealth;

    // Flash band hone ka time (timestamp technique — coroutine nahi)
    private float hitMarkerHideTime = -1f;
    private float damageFlashHideTime = -1f;
    private float muzzleFlashHideTime = -1f;

    private int lastTimerSecond = -1;

    // ---------- String caches (lookup table, zero allocation) ----------
    private string[] healthStrings;        // "0" .. "200"
    private string[] timerStrings;         // "0:00" .. "9:59"
    private string[] playerCountStrings;   // "Players: 0/6" .. "Players: 6/6"
    private string[] scoreStrings;         // "0", "100", ... "10000"
    private string[] ammoStrings;          // magazine ke hisaab se bind par banta hai

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildStringCaches();
    }

    /// <summary>
    /// HUD ki saari strings pehle se bana lo (menu load ke time par).
    /// Gameplay me string banana bilkul band — sirf table se uthao.
    /// </summary>
    private void BuildStringCaches()
    {
        healthStrings = new string[201];
        for (int i = 0; i < healthStrings.Length; i++)
            healthStrings[i] = i.ToString();

        timerStrings = new string[600]; // 0:00 se 9:59 tak
        for (int totalSeconds = 0; totalSeconds < timerStrings.Length; totalSeconds++)
            timerStrings[totalSeconds] = (totalSeconds / 60) + ":" + (totalSeconds % 60).ToString("00");

        playerCountStrings = new string[7];
        for (int i = 0; i < playerCountStrings.Length; i++)
            playerCountStrings[i] = "Players: " + i + "/6";

        scoreStrings = new string[101]; // 0 se 10000, 100 ke step me
        for (int i = 0; i < scoreStrings.Length; i++)
            scoreStrings[i] = (i * 100).ToString();
    }

    private void Start()
    {
        ShowMenu();
        SetMenuStatus("Connecting to server...");
        createRoomButton.interactable = false;
        joinRoomButton.interactable = false;

        // RoomManager ke events suno
        RoomManager.Instance.OnConnectedToServer += OnConnected;
        RoomManager.Instance.OnRoomCreated += OnRoomCreated;
        RoomManager.Instance.OnJoinedRoomEvent += OnJoinedRoom;
        RoomManager.Instance.OnLeftRoomEvent += OnLeftRoom;
        RoomManager.Instance.OnRoomError += OnRoomError;
        RoomManager.Instance.OnPlayerCountChanged += RefreshPlayerCount;

        // GameManager ke events suno (timer / score / result / HUD dikhana)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchStarted += ShowHud;
            GameManager.Instance.OnTimerChanged += UpdateTimer;
            GameManager.Instance.OnScoreboardChanged += RefreshScore;
            GameManager.Instance.OnMatchEnded += ShowResult;
        }

        createRoomButton.onClick.AddListener(OnCreateRoomClicked);
        joinRoomButton.onClick.AddListener(OnJoinRoomClicked);
        startMatchButton.onClick.AddListener(OnStartMatchClicked);
        backToMenuButton.onClick.AddListener(BackToMenu);

        // Fire/reload listener ek hi baar lagte hain; myGun badle to bhi
        // yehi listener naye gun ko call karega (field padha jaata hai)
        // Hold-to-fire: TAG dabaye rakho to lagatar goli (Rapid Viper
        // 8/s tap se kabhi nahi chalti thi — AI review 29 Dec 2026).
        // TryShoot ka fireInterval khud speed rokta hai.
        var fireTrigger = fireButton.gameObject.AddComponent<EventTrigger>();
        var down = new EventTrigger.Entry
            { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ => { fireHeld = true; OnFireClicked(); });
        fireTrigger.triggers.Add(down);
        var up = new EventTrigger.Entry
            { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ => fireHeld = false);
        fireTrigger.triggers.Add(up);
        var exit = new EventTrigger.Entry
            { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => fireHeld = false);
        fireTrigger.triggers.Add(exit);
        var cancel = new EventTrigger.Entry
            { eventID = EventTriggerType.Cancel };
        cancel.callback.AddListener(_ => fireHeld = false);
        fireTrigger.triggers.Add(cancel);
        reloadButton.onClick.AddListener(OnReloadClicked);
        // onClick NAHI: PointerDown hi fire karta hai, onClick
        // release par ek extra goli chala deta tha (30 Dec review)

        RoomManager.Instance.ConnectToServer(nameInput != null ? nameInput.text : "Player");
    }

    private void OnDestroy()
    {
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnConnectedToServer -= OnConnected;
            RoomManager.Instance.OnRoomCreated -= OnRoomCreated;
            RoomManager.Instance.OnJoinedRoomEvent -= OnJoinedRoom;
            RoomManager.Instance.OnLeftRoomEvent -= OnLeftRoom;
            RoomManager.Instance.OnRoomError -= OnRoomError;
            RoomManager.Instance.OnPlayerCountChanged -= RefreshPlayerCount;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMatchStarted -= ShowHud;
            GameManager.Instance.OnTimerChanged -= UpdateTimer;
            GameManager.Instance.OnScoreboardChanged -= RefreshScore;
            GameManager.Instance.OnMatchEnded -= ShowResult;
        }

        UnbindLocalPlayer();
    }

    private bool fireHeld;

    private void Update()
    {
        if (fireHeld) { ShootingController g = EnsureGun(); if (g != null) g.TryShoot(); }
        // Flash band karne ka time aa gaya kya? Sirf float compare — sasta kaam.
        float now = Time.time;

        if (hitMarkerHideTime >= 0f && now >= hitMarkerHideTime)
        {
            hitMarkerHideTime = -1f;
            if (hitMarker != null) hitMarker.gameObject.SetActive(false);
        }
        if (damageFlashHideTime >= 0f && now >= damageFlashHideTime)
        {
            damageFlashHideTime = -1f;
            if (damageFlash != null) damageFlash.gameObject.SetActive(false);
        }
        if (muzzleFlashHideTime >= 0f && now >= muzzleFlashHideTime)
        {
            muzzleFlashHideTime = -1f;
            if (muzzleFlash != null) muzzleFlash.SetActive(false);
        }
    }

    // ---------- Button handlers ----------

    private void OnCreateRoomClicked()
    {
        // Alag CREATE ROOM page kholo (Tauheed 29 Dec 2026) — naam,
        // mode, code sab usi page par. Page na ho to purana rasta.
        if (FeatureHub.Instance != null)
        {
            FeatureHub.Instance.OpenCreateRoomPage();
            return;
        }
        createRoomButton.interactable = false;
        joinRoomButton.interactable = false;
        SetMenuStatus("Creating room...");
        RoomManager.Instance.ConnectToServer(nameInput.text);
        RoomManager.Instance.CreateRoom();
    }

    private void OnJoinRoomClicked()
    {
        if (FeatureHub.Instance != null)
        {
            FeatureHub.Instance.OpenJoinRoomPage();
            return;
        }
        createRoomButton.interactable = false;
        joinRoomButton.interactable = false;
        SetMenuStatus("Joining room...");
        RoomManager.Instance.ConnectToServer(nameInput.text);
        RoomManager.Instance.JoinRoom(codeInput.text);
    }

    private void OnRoomError(string message)
    {
        SetMenuStatus(message);
        // Room ke andar nahi hain to dobara try karne do
        if (!PhotonNetwork.InRoom)
        {
            createRoomButton.interactable = true;
            joinRoomButton.interactable = true;
        }
    }

    private void OnStartMatchClicked()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StartMatch();
    }

    /// <summary>
    /// Gun bandhi na ho to khud dhoondh kar bandho (30 Dec 2026:
    /// firing dead thi — binding chain kahin tooti to TAG khaali
    /// reh jaata tha). Registry ka local player sabse pakka rasta.
    /// </summary>
    private ShootingController EnsureGun()
    {
        if (myGun != null) return myGun;
        PlayerHealth local = PlayerRegistry.Local;
        if (local != null)
        {
            var gun = local.GetComponent<ShootingController>();
            if (gun != null) BindLocalPlayer(gun, local);
        }
        if (myGun == null)
        {
            // Player spawn hi na hua ho to pehle spawn pakka karo
            var spawner = FindFirstObjectByType<PlayerSpawner>();
            if (spawner != null) spawner.ForceSpawn();
            local = PlayerRegistry.Local;
            if (local != null)
            {
                var g2 = local.GetComponent<ShootingController>();
                if (g2 != null) BindLocalPlayer(g2, local);
            }
        }
        if (myGun == null)
        {
            foreach (ShootingController gun in
                     FindObjectsByType<ShootingController>(
                         FindObjectsSortMode.None))
            {
                if (gun.photonView == null || gun.photonView.IsMine)
                {
                    var health = gun.GetComponent<PlayerHealth>();
                    if (health != null) BindLocalPlayer(gun, health);
                    else myGun = gun;
                    break;
                }
            }
        }
        return myGun;
    }

    private void OnFireClicked()
    {
        ShootingController gun = EnsureGun();
        if (gun != null)
            gun.TryShoot();
        else
            GameSounds.PlayUi(); // touch pahuncha, gun nahi mili — awaaz se pata chale
    }

    private void OnReloadClicked()
    {
        ShootingController gun = EnsureGun();
        if (gun != null)
            gun.ReloadButton();
    }

    // ---------- Menu ----------

    private void OnConnected()
    {
        SetMenuStatus("Connected! Create a room or join with a code.");
        createRoomButton.interactable = true;
        joinRoomButton.interactable = true;
    }

    private void OnRoomCreated(string code)
    {
        roomCodeText.text = "Room Code: " + code;
        SetMenuStatus("Share this code with your friends. Press Start when everyone is in.");
        RefreshPlayerCount();
    }

    private void OnJoinedRoom()
    {
        // Beech match me reconnect hua hai to seedha HUD dikhao
        if (GameManager.Instance != null && GameManager.Instance.MatchRunning)
        {
            ShowHud();
            return;
        }

        roomCodeText.text = "Room Code: " + RoomManager.Instance.CurrentRoomCode;
        SetMenuStatus(RoomManager.Instance.IsMasterClient
            ? "Press Start when everyone is in."
            : "You are in the room. Waiting for host to start.");
        // Room ke andar hote hue dobara Create/Join dabane se doosra room
        // banne / state bigadne ka khatra hai — dono button band kar do
        createRoomButton.interactable = false;
        joinRoomButton.interactable = false;
        RefreshPlayerCount();
    }

    private void OnLeftRoom()
    {
        ShowMenu();
        createRoomButton.interactable = true;
        joinRoomButton.interactable = true;
        SetMenuStatus("Create a room or join with a code.");
    }

    private void RefreshPlayerCount()
    {
        int count = RoomManager.Instance.PlayerCount;
        if (count >= 0 && count < playerCountStrings.Length)
            playerCountText.text = playerCountStrings[count];

        // Start button sirf room banane wale (master client) ko. Solo test
        // (offline stub / akele practice) me bhi chalna chahiye, isliye >= 1.
        startMatchButton.gameObject.SetActive(
            RoomManager.Instance.IsMasterClient && count >= 1);
    }

    private void SetMenuStatus(string message)
    {
        if (menuStatusText != null)
            menuStatusText.text = message;
    }

    // ---------- HUD ----------

    /// <summary>Apne player ke gun/health ko HUD se jodo (spawn ke baad call hota hai).</summary>
    public void BindLocalPlayer(ShootingController gun, PlayerHealth health)
    {
        if (gun == null || health == null) return;
        UnbindLocalPlayer(); // purane listener pehle hatao — duplicate fire bug nahi hoga

        myGun = gun;
        myHealth = health;

        // Ammo strings is magazine size ke hisaab se ek baar banao
        ammoStrings = new string[myGun.MagazineSize + 1];
        for (int i = 0; i < ammoStrings.Length; i++)
            ammoStrings[i] = i + " / " + myGun.MagazineSize;

        myHealth.OnHealthChanged += UpdateHealth;
        myGun.OnAmmoChanged += UpdateAmmo;

        UpdateHealth(myHealth.CurrentHealth, myHealth.MaxHealth);
        UpdateAmmo(myGun.AmmoInMagazine, myGun.MagazineSize);
        RefreshScore();
    }

    private void UnbindLocalPlayer()
    {
        if (myHealth != null)
            myHealth.OnHealthChanged -= UpdateHealth;
        if (myGun != null)
            myGun.OnAmmoChanged -= UpdateAmmo;
        myGun = null;
        myHealth = null;
    }

    private void UpdateHealth(int current, int max)
    {
        // healthBar 0-1 fraction par chalta hai (SceneBuilder maxValue = 1)
        if (healthBar != null)
            healthBar.value = max > 0 ? (float)current / max : 0f;
        if (healthText != null)
            healthText.text = current >= 0 && current < healthStrings.Length
                ? healthStrings[current]
                : current.ToString(); // cache se bahar ki value (rare)
    }

    private void UpdateAmmo(int ammo, int magazineSize)
    {
        if (ammoText == null) return;
        // Weapon variant ka magazine cache se bada ho sakta hai — tab seedha string banao
        ammoText.text = ammoStrings != null && ammo >= 0 && ammo < ammoStrings.Length
            ? ammoStrings[ammo]
            : ammo + " / " + magazineSize;
    }

    /// <summary>Profile (Features) se saved naam menu ke name box me daalo.</summary>
    public void SetPlayerName(string playerName)
    {
        if (nameInput != null && !string.IsNullOrWhiteSpace(playerName))
            nameInput.text = playerName;
    }

    public void UpdateTimer(float secondsRemaining)
    {
        int totalSeconds = Mathf.CeilToInt(secondsRemaining);
        if (totalSeconds == lastTimerSecond) return; // wahi second, text mat badlo
        lastTimerSecond = totalSeconds;

        if (timerText != null && totalSeconds >= 0 && totalSeconds < timerStrings.Length)
            timerText.text = timerStrings[totalSeconds];
    }

    private void RefreshScore()
    {
        if (GameManager.Instance == null || PhotonNetwork.LocalPlayer == null) return;
        UpdateScore(GameManager.Instance.GetScore(PhotonNetwork.LocalPlayer));
    }

    public void UpdateScore(int score)
    {
        if (scoreText == null) return;
        int index = score / 100;
        scoreText.text = score % 100 == 0 && index >= 0 && index < scoreStrings.Length
            ? scoreStrings[index]
            : score.ToString(); // cache se bahar (rare)
    }

    public void ShowReloading(bool show)
    {
        if (reloadingText != null)
            reloadingText.SetActive(show);
    }

    /// <summary>Goli lagne par crosshair par X thodi der dikhao.</summary>
    public void ShowHitMarker()
    {
        if (hitMarker == null) return;
        hitMarker.gameObject.SetActive(true);
        hitMarkerHideTime = Time.time + 0.15f;
    }

    /// <summary>Khud ko goli lage to screen par laal flash.</summary>
    public void ShowDamageFlash()
    {
        if (damageFlash == null || GameSettings.HideFlashes) return;
        // Halka hi rakho — corners wala blood effect HudPolish
        // deta hai, poori screen laal nahi honi chahiye
        Color flashColour = damageFlash.color;
        flashColour.a = 0.10f;
        damageFlash.color = flashColour;
        damageFlash.gameObject.SetActive(true);
        damageFlashHideTime = Time.time + 0.25f;
    }

    /// <summary>Goli chalane par muzzle flash (gun recoil animation baad me judega).</summary>
    public void PlayShootFeedback()
    {
        if (muzzleFlash == null || GameSettings.HideFlashes) return;
        muzzleFlash.SetActive(true);
        muzzleFlashHideTime = Time.time + 0.05f;
    }

    // ---------- Panels ----------

    public void ShowMenu()
    {
        fireHeld = false; // TAG atka na rahe, menu me auto-fire na ho
        menuPanel.SetActive(true);
        // Room join hue bina START dikhna hi nahi chahiye
        if (startMatchButton != null) startMatchButton.gameObject.SetActive(false);
        hudPanel.SetActive(false);
        resultPanel.SetActive(false);
        lastTimerSecond = -1;
    }

    public void ShowHud()
    {
        EnsureGun(); // match shuru = gun pakki
        menuPanel.SetActive(false);
        hudPanel.SetActive(true);
        resultPanel.SetActive(false);
        lastTimerSecond = -1;
    }

    public void ShowResult(string winnerName)
    {
        fireHeld = false;
        hudPanel.SetActive(false);
        resultPanel.SetActive(true);
        winnerText.text = winnerName == "Draw!" ? "Draw!" : "Winner: " + winnerName;
    }

    private void BackToMenu()
    {
        RoomManager.Instance.LeaveRoom();
        ShowMenu();
    }
}
