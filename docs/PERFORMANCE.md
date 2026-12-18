# Performance Architecture — Gali Fight AR

Tauheed ki shartein: **lag bilkul nahi, bug nahi, loading fast, har feature complete.**
Ye document batata hai ki game tez kaise rahega — khaaskar saste phone (2GB RAM) par.
Har naya code likhte waqt ye rules follow karne hain.

---

## 1. Lakshya (targets)

| Cheez | Target | Kyun |
|---|---|---|
| Frame rate | 60 FPS (kam se kam 30, kabhi usse neeche nahi) | 30 se neeche game "atakta" lagta hai |
| Frame time | 16.6 ms se kam (60 FPS) | Ek frame ka kul budget |
| Gameplay allocation | **Zero** (GC Alloc = 0 gameplay ke beech) | Allocation = GC = achanak lag spike |
| Game size | 50–100 MB | Competitor 434 MB hai — halka game = zyada download |
| Loading | Menu 2 second ke andar, match start turant | Lambi loading par log game band kar dete hain |
| RAM | 2GB RAM wale phone par aaram se | India ke zyadatar phone yahi hain |
| Network data | Ek 5-minute match me 1 MB se kam | Mobile data par khelne wale dost |

---

## 2. Golden rules — gameplay me ye KABHI nahi

Ye cheezein menu/loading me theek hain, lekin match ke beech (Update, goli,
hit, HUD update) bilkul band:

1. **Instantiate / Destroy nahi** — ObjectPool se lo, pool me wapas rakho.
2. **String banana nahi** — `$"{ammo} / {mag}"`, `"Score: " + score`, `ToString()`
   sab allocation hai. HUD strings pehle se cache hain (lookup table).
3. **LINQ nahi** — `OrderBy`, `Where`, `Sum`, `ToList` har call par iterator
   aur list banate hain. Manual loop likho.
4. **GetComponent / Find / Camera.main nahi** — reference Awake/Start me
   cache karo, ya PlayerRegistry Dictionary se O(1) lookup lo.
5. **Naya array/List/Dictionary nahi** — buffer pehle se bane rakho, reuse karo.
6. **PhotonNetwork.PlayerList nahi** — ye har call par naya `Player[]` array
   banata hai. `PhotonNetwork.CurrentRoom.Players` Dictionary seedha iterate karo.
7. **RaycastAll nahi** — har baar naya array. Sirf single `Physics.Raycast`.
8. **AudioClipAtPoint nahi** — naya GameObject banata/destroy karta hai. SoundPool use karo.
9. **Har frame RPC / property send nahi** — sirf badlaav par, aur timer 1x/second.
10. **Debug.Log gameplay loop me nahi** — string banata hai, phone par slow bhi hai.
    Sirf khaas events par (match start, disconnect).

---

## 3. Object pooling

**Kahan:** hit effect, tracer, muzzle flash, awaazein — jo cheez baar-baar
banti-mitti hai, wo pool se aayegi.

- `ObjectPool` — `Queue<GameObject>` (FIFO). Get/Release dono **O(1)**.
- **Prewarm:** match se pehle (loading me) cheezein bana kar inactive rakho.
  Khel ke beech sirf `SetActive(true/false)` hota hai, jo sasta hai.
- **Expiry queue:** ek pool ki saari cheezon ki life ek jitni hoti hai, isliye
  jo pehle nikla wo pehle expire hoga. `Update` sirf queue ke front ko dekhta
  hai — poori list scan nahi hoti. Ye FIFO ki khaasiyat ka sahi istemaal hai.
- **maxSize cap:** pool hadd se bada nahi hoga, warna 2GB RAM bhar jayegi.
- `SoundPool` — `Queue<AudioSource>` ring buffer ki tarah: Dequeue karke
  bajao, Enqueue karke peeche laga do. Sab busy hon to sabse purani awaaz
  kategi — nayi goli ki awaaz zyada zaroori hai.

Pool size ka andaza: fire rate 4/second × 6 player = 24 goli/second.
Hit effect life 0.3s → ek pal me zyada se zyada ~8 effect zinda.
Prewarm 8, max 32 kaafi se zyada hai.

---

## 4. Zero-allocation gameplay

Allocation ka matlab hai memory me naya object — phir Garbage Collector (GC)
use saaf karne aata hai aur wahi pal game atak jata hai (lag spike).
Isliye gameplay ke garam raaston (goli, hit, HUD, timer) par zero allocation:

| Jagah | Tareeka |
|---|---|
| HUD text (health/ammo/timer/score) | **String cache / lookup table** — saari strings pehle se bani, array se uthao O(1) |
| Timer UI update | Sirf second badalne par (60x/second → 1x/second) |
| Hit marker / damage flash | **Timestamp technique** — coroutine nahi (coroutine har baar enumerator banata hai) |
| Reload / respawn wait | `WaitForSeconds` cache — ek hi object reuse |
| Photon custom properties | Hashtable ek baar banta hai, reuse; sirf badlaav par send |
| Scoreboard | Pehle se bana `Player[6]` buffer + insertion sort, nayi list nahi |
| Player lookup | Dictionary O(1) + last-hit cache |
| Room code buffer | Static `char[4]` reuse |

Menu/loading me allocation chalega — wahan GC spike kisi ko dikhta nahi.
Rule simple hai: **match ke beech kuch naya mat banao.**

Unity setting: **Project Settings → Player → Incremental GC** ON rakho —
GC ka kaam chhote tukdon me bant jata hai, bada spike nahi aata.

---

## 5. Data structures & algorithms — kahan kya aur kyun

| Kaam | Structure / Algorithm | Complexity | Kyun yehi |
|---|---|---|---|
| Actor number → player | `Dictionary<int, PlayerHealth>` | O(1) lookup | Har kill/damage par chahiye |
| Hitbox collider → player | `Dictionary<Collider, PlayerHealth>` | O(1) lookup | GetComponent tree-walk se bachna hai |
| Lagataar hit usi dost par | Last-hit cache (1 entry) | O(1), search hi nahi | Goliyan aksar ek hi dost par padti hain |
| Team check (har goli par) | `Dictionary<int, int>` | O(1) | Friendly-fire check garam raasta hai |
| Effect/sound pool | `Queue<T>` FIFO | O(1) get/release | Sabse purana pehle reuse |
| Effect expiry | Wahi FIFO queue | O(1) front check | Ek jitni life = expiry order = nikalne ka order |
| Scoreboard sort (n ≤ 6) | Insertion sort, buffer me | O(n²) lekin n=6 | Chhote n par quicksort se tez, zero allocation, stable |
| Winner dhundhna | Ek pass max scan | O(n) | Sort karna fizool hai jab sirf sabse bada chahiye |
| HUD strings | Array lookup table | O(1) | String banana hi band |
| Team banana | Actor order sort + baari-baari | O(n²), n≤6, match me 1 baar | Har baar ek jaisi team banti hai |

Dhyaan do: **bada algorithm hamesha behtar nahi hota.** 6 player ke liye
insertion sort hi best hai — kam code, kam allocation, cache-friendly.
Quicksort/heap yahan over-engineering hoga.

---

## 6. Network optimization (Photon)

### Rates
- `PhotonNetwork.SendRate = 20`, `SerializationRate = 10` (RoomManager me set hai).
  Matlab position sync 10 baar/second. Beech ki movement interpolation se
  smooth dikhti hai. Default 30/10 se data ~1/3 bachta hai, battery bhi.
- Position sync ke liye PhotonTransformView me **interpolation ON** rakho,
  teleport threshold bada rakho (dost achanak na ude).

### RPC inventory — har RPC kab jaata hai
| RPC | Kab | Kitni baar |
|---|---|---|
| `RpcTakeDamage` | Goli lagne par, sirf victim ke phone par | Har hit par (zaroori hai) |
| `RpcOnPlayerDied` | Death par, sabko | Match me kuch baar |
| `RpcSyncTimer` | Master se baakiyon ko | 1x/second |
| `RpcStartMatch` / `RpcMatchEnded` | Match shuru/khatam | 1-1 baar |
| `RpcSyncTeams` | Team mode shuru me | 1 baar |

Rule: **RPC sirf event par, har frame kabhi nahi.** Position ke liye
PhotonTransformView (serialization) hai, RPC nahi.

### Custom properties
- Keys chhoti: `"s"` (score), `"h"` (health), `"a"` (alive).
  Key har update me network par jaati hai — chhoti key = kam data.
- Sirf badlaav par send (lastSynced check har jagah hai).
- Health property scoreboard ke liye hai; asal damage RPC se jaata hai.

### Disconnect / slow internet
- `PlayerTtl = 60s`: net katne par jagah + score 60 second reserved.
  `ReconnectAndRejoin` se khud wapas judta hai (ek auto-try).
- 2G/3G par bhi chalna chahiye: data itna kam hai (position 10x/s,
  chhote RPC) ki slow net par sirf thoda delay aayega, match nahi rukega.
- Host chala jaye to Photon naya master bana deta hai; GameManager ka
  timer naya master sambhal leta hai (`OnMasterClientSwitched`).

---

## 7. Rendering & AR — saste phone ke liye

### Frame rate
```csharp
Application.targetFrameRate = 60;   // game shuru me ek baar
QualitySettings.vSyncCount = 0;     // mobile par vSync band (targetFrameRate hi kaafi)
```
60 na mile to game khud 30 par girna chahiye, atakna nahi chahiye.
(Adaptive quality baad me: FPS lagataar kam ho to quality ghata do.)

### Quality settings (2GB RAM profile)
| Setting | Value | Kyun |
|---|---|---|
| Texture Quality | Half Res | RAM aadhi, dikhne me farq kam |
| Anti Aliasing | Disabled / 2x MSAA max | AA saste GPU ko maarta hai |
| Shadows | Disabled (ya sirf Hard, chhota distance) | AR game me asli duniya hi dikhti hai, shadow ki zaroorat kam |
| Anisotropic Textures | Disabled | Chhoti bachat, har jagah |
| Pixel Light Count | 1 | Ek directional light kaafi |
| Soft Particles | Off | — |
| Realtime Reflection Probes | Off | — |

### AR Foundation settings
- **Plane detection:** match shuru hone ke baad band kar do — CPU bachega.
  Hamara game camera + hitbox par hai, plane ki zaroorat hi nahi.
  Asal me plane detection shuru se hi OFF rakha ja sakta hai.
- **Light estimation:** Off (sasta phone) / sirf ambient intensity (achha phone).
- **Occlusion:** Off — mehenga hai, laser-tag me zaroorat nahi.
- **Camera resolution:** AR camera ki sabse chhoti kaafi resolution chuno
  (ARCameraManager par). Badi resolution = GPU par bojh, fayda kuch nahi.
- **Face/body tracking:** Bilkul nahi — hamara hitbox phone ki position par hai.

### Canvas (UI)
- Menu, HUD, Result ke **alag Canvas** rakho. Ek Canvas me ek text badle
  to poora Canvas rebuild hota hai. HUD alag = menu ka kharcha gameplay me nahi.
- HUD Canvas par Pixel Perfect OFF.
- Raycast Target sirf buttons par ON, baaki images/text par OFF
  (touch check sasta hoga).

---

## 8. Texture & audio compression

### Textures
| Cheez | Setting |
|---|---|
| Format | **ASTC** (Android) — ETC2 se behtar quality, wahi size |
| Gun texture | Max 1024px (512 bhi chalega — gun screen par chhoti dikhti hai) |
| UI icons | Max 512px, ek atlas/sprite sheet me saare icons |
| Muzzle/hit effect | Max 256px |
| Mipmaps | 3D cheezon par ON, UI par OFF |
| Read/Write Enabled | OFF (RAM double ho jaati hai warna) |
| Crunch compression | ON (download size kam) |

### Audio
| Cheez | Setting |
|---|---|
| Format | OGG Vorbis (WAV kabhi ship nahi karna) |
| Goli/hit/reload (chhoti awaaz) | Load Type: Decompress On Load, Quality ~70% |
| Background music (agar ho) | Load Type: Streaming, Quality ~50% |
| Force To Mono | Chhoti SFX par ON (size aadha) |
| Sample rate | 22050 Hz SFX ke liye kaafi |

### Models
- Gun low-poly: 5,000 triangles se kam. Screen par chhoti dikhti hai,
  zyada detail dikhegi hi nahi.
- Jo asset use nahi ho raha, project se bahar rakho — build me ghus jayega.
- Player Settings: **Strip Engine Code ON**, Managed Stripping Level: Medium/High
  (IL2CPP ke saath size kam hota hai; reflection wale code ka dhyaan rakho).

---

## 9. Loading fast rakhna

1. **Ek hi scene + panels** (Menu/HUD/Result) — scene load ka kharcha hi nahi.
   Match shuru = panel badlo, turant. Ye sabse tez tareeka hai.
2. Agar alag scene chahiye to `SceneManager.LoadSceneAsync` — loading screen
   ke peeche load karo, game freeze nahi hoga.
3. **Prewarm loading ke time par:** pools, string caches, shader warmup
   (`Shader.WarmupAllShaders` ya ShaderVariantCollection) menu me kar lo,
   taaki pehli goli par shader compile ka spike na aaye.
4. Pehli baar ki cheezein (Photon connect) game khulte hi shuru kar do —
   player naam likh raha hoga, tab tak connect ho jayega.
5. **Addressables baad ke liye plan:** jab gun skins/season content aayega,
   wo Addressables se alag download hoga — base game halka rahega,
   Play Store par "install size chhota" dikhega. Abhi zaroorat nahi.
6. Splash screen halki rakho; Unity logo ke baad seedha menu.

---

## 10. Memory (2GB RAM)

- Pool caps lage hain (ObjectPool maxSize) — memory hadd se nahi badhegi.
- Textures Half Res profile par RAM aadhi.
- Ek match me zinda cheezein gin kar rakho: 6 player prefab + pools + HUD.
  Isse zyada kuch zinda nahi hona chahiye.
- Room chhodne par `PlayerRegistry.Clear()` hota hai — purane reference
  memory roke nahi rakhte.
- Event unsubscribe har jagah hai (UIManager.OnDestroy, ShootingController) —
  leak aur duplicate-call dono band.

---

## 11. Verify kaise karein (profiling checklist)

Har bade change ke baad ye check karo:

- [ ] Unity Profiler me match chalao: **GC Alloc column gameplay me 0** hona chahiye
      (goli chalate, hit lete, HUD update hote waqt)
- [ ] CPU frame time 16.6ms se kam (60 FPS) saste phone par bhi
- [ ] Memory Profiler: match ke beech RAM badhti to nahi ja rahi (leak check)
- [ ] Pehli goli par spike to nahi (shader warmup check)
- [ ] APK/AAB size 100 MB se kam
- [ ] Menu khulne ka time 2 second se kam (thande start par)
- [ ] 30 minute lagataar khelne par phone garam / FPS girna to nahi

Asli test hamesha **sabse saste phone par** karo jo mil sake.
Achhe phone par sab tez chalta hai — wahi test hai jo fail hona chahiye to hoga.

---

## 12. Har script me technique — map

| Script | Technique |
|---|---|
| `ObjectPool.cs` | Queue FIFO pool O(1), prewarm, expiry queue, maxSize cap |
| `SoundPool.cs` | Queue ring buffer, AudioClipAtPoint ka badal |
| `PlayerRegistry.cs` | Dictionary O(1) lookup (actor + hitbox), static, capacity pehle se |
| `RoomManager.cs` | SendRate 20/Serialization 10, PlayerTtl rejoin, retry hadd, code buffer reuse |
| `PlayerHealth.cs` | Chhoti property keys, Hashtable reuse, sirf badlaav par send, WaitForSeconds cache, spawn protection |
| `ShootingController.cs` | Last-hit cache → Registry O(1) → component search (rare), single Raycast, pool effect, mara player goli nahi chalayega |
| `GameManager.cs` | LINQ zero, PlayerList zero, insertion sort buffer me, max scan, timer event 1x/second, host migration |
| `UIManager.cs` | String cache lookup table, timestamp flash (coroutine nahi), event subscribe/unsubscribe sahi, English text |
