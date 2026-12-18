# Test Checklist — Gali Fight AR

Har feature ki complete testing. **Bug na rahe isliye har release se pehle
ye poori list chalani hai.** Har test ke saath expected result likha hai —
jo hona chahiye wahi ho to tick karo, warna bug note karo.

Test ke liye kam se kam **2 phone** chahiye (host + dost). Team mode aur
full room ke liye 4–6 phone, ya doston ko APK bhej kar test karwao.

---

## 1. Menu & Room

- [ ] Game kholo → 2 second me menu, "Connecting to server..." phir "Connected!"
- [ ] Naam khaali chhod kar room banao → naam "Player" ban jaye, crash na ho
- [ ] Naam me aage-peeche space daalo → trim hokar sahi naam dikhe
- [ ] Create Room → 4-letter code dikhe (0/O, 1/I wale akshar na hon)
- [ ] Dost sahi code daale → room me aa jaye, dono ko player count badha dikhe
- [ ] **Galat code** daalo → "Room not found. Check the code." — crash/hang na ho
- [ ] Code chhota daalo (3 akshar) → "Code must be 4 characters."
- [ ] Code chhote aksharon me daalo (k7px) → join ho jaye (case-insensitive)
- [ ] **Room full** (6 player) me 7th join kare → "Room is full."
- [ ] Match chal raha ho tab join try karo → "Match already started" ya lobby me ruke
- [ ] Start button sirf host ko dikhe, aur sirf jab 2+ player hon
- [ ] Akele room me Start na dikhe (1 player par match shuru nahi hona chahiye)
- [ ] Internet band karke Create/Join dabao → saaf error, hang na ho
- [ ] Room se back/menu → room chhut jaye, dobara naya room ban sake

## 2. Match flow

- [ ] Host Start dabaye → sabke phone par ek saath HUD aaye, timer 5:00 se chale
- [ ] Timer har phone par ek jaisa (1 second se zyada farq na ho)
- [ ] Score sabka 0 se shuru, health full, ammo full
- [ ] Timer 0:00 par match khatam → winner ka naam sabko dikhe
- [ ] Score barabar ho to "Draw!" dikhe
- [ ] Result ke baad Back to Menu → menu aaye, naya match ban sake
- [ ] Dusra match wahi room me → score/health/ammo sab reset
- [ ] Match ke beech FIRE dabane se pehle (menu me) goli na chale

## 3. Shooting & Health

- [ ] Crosshair dost ke hitbox par rakh kar FIRE → hit marker (X) dikhe,
      dost ki health 20 kam ho, uske phone par laal flash + vibration
- [ ] Crosshair hawa me (koi hitbox nahi) FIRE → ammo kam ho, hit marker na aaye
- [ ] 5 hit = dost mare, killer ko +100 score, scoreboard update ho
- [ ] Marne wala 3 second me respawn, health full
- [ ] **Spawn protection:** respawn ke 2 second ke andar goli na lage
- [ ] **Mara hua player goli nahi chala sakta** (respawn tak FIRE band)
- [ ] Respawn par magazine full mile
- [ ] 12 goli ke baad auto-reload, "Reloading" dikhe, 1.5s me ammo full
- [ ] Reload ke beech FIRE dabao → goli na chale, crash na ho
- [ ] Reload button aadhe magazine par → reload ho jaye
- [ ] Full magazine par reload dabao → kuch na ho (time barbaad na ho)
- [ ] FIRE button dabaye rakho / tez-tez dabao → fire rate 4/second se zyada na ho
- [ ] Ammo 0 par FIRE → empty click awaaz + auto-reload shuru
- [ ] Apne aap ko goli na lage (crosshair neeche karke try karo)
- [ ] Bahut door (30m+) ke dost ko goli na lage
- [ ] Goli ki awaaz, muzzle flash, hit effect har baar aaye, atakna na ho

## 4. Team mode (3v3)

- [ ] Team mode me match shuru → teams A/B banti hon, sabko apni team pata ho
- [ ] **Teammate ko goli na lage** (friendly fire band) — hit marker bhi na aaye
- [ ] Dusri team wale ko goli lage, score team ke total me jude
- [ ] Timer khatam par zyada team score wali team jeete ("Team A"/"Team B")
- [ ] Team score barabar → "Draw!"
- [ ] 3 player team mode (2 vs 1) → match chale, crash na ho
- [ ] Free-for-all me sab sabko maar sakein (team check galti se na lage)

## 5. Network problems (sabse zaroori — yahi asli duniya hai)

- [ ] **Beech match me ek dost ka net band** (airplane mode 10s) → baakiyon ka
      match chalta rahe; net wapas aane par wo khud reconnect hokar match me
      wapas aaye, score/health bache hon (60s ke andar)
- [ ] Net 60 second se zyada band → player room se bahar, baakiyon ka match
      chalta rahe, crash na ho
- [ ] **Host beech match me chala jaye** (app band) → naya host bane, timer
      chalta rahe, match sahi se khatam ho, winner sahi nikle
- [ ] Host lobby me chala jaye (match shuru se pehle) → Start button naye
      host ko dikhe
- [ ] Sirf 1 player bache (baaki sab chale jayein) → match khud khatam,
      bacha hua winner
- [ ] **Slow internet (2G/3G speed limit karke)** → match chale, thoda delay
      chalega lekin atakna/disconnect nahi hona chahiye
- [ ] WiFi se mobile data par switch beech match me → reconnect ho jaye
- [ ] Do dost ek hi naam rakhein → dono alag player dikhein, score alag rahe
- [ ] Ek dost baar-baar join/leave kare → player count sahi rahe, crash na ho

## 6. Phone & device

- [ ] **2GB RAM wale saste phone** par poora match — FPS 30 se neeche na gire,
      game band (crash/kill) na ho
- [ ] **Camera permission deny** karo → saaf message aaye ki camera kyun
      chahiye, settings me jaane ka raasta dikhe, kaali screen par atke nahi
- [ ] Permission baad me settings se do → game bina reinstall chale
- [ ] ARCore na ho jis phone me → saaf message, crash na ho
- [ ] Beech match me **incoming call** → call ke baad game wapas aaye,
      match se bahar na phenke (ya reconnect ho jaye)
- [ ] Beech match me home button / dusri app, phir wapas → game resume ho
- [ ] Battery saver ON karke khelo → chale, bahut zyada slow na ho
- [ ] Phone garam hone par (15–20 min khel) FPS achanak na gire
- [ ] Screen lock karke kholo beech match me → wapas jud jaye
- [ ] Alag-alag screen size (chhota/bada phone, notch wala) → HUD sahi dikhe,
      button dabne me dikkat na ho, crosshair bilkul center me ho
- [ ] Volume band / silent mode → crash na ho, vibration phir bhi aaye

## 7. HUD & UI

- [ ] Health bar aur number dono sahi ghatein (100 → 80 → 60...)
- [ ] Ammo "12 / 12" se "0 / 12" tak sahi gine
- [ ] Score kill par turant badhe
- [ ] Timer "5:00" → "0:00" sahi format me (4:59, 0:09 jaise number sahi)
- [ ] Hit marker sirf hit par, 0.15s me gayab
- [ ] Damage flash sirf khud ko goli lagne par
- [ ] Saara text English me ho (koi Hinglish text na bacha ho)
- [ ] Bade naam wala player → UI toote nahi, text bahar na nikle

## 8. Performance (docs/PERFORMANCE.md ke targets)

- [ ] Profiler: gameplay me **GC Alloc = 0** (goli, hit, HUD update par)
- [ ] Saste phone par FPS 60 ke paas, kam se kam 30 se upar hamesha
- [ ] Pehli goli par atakna (spike) na ho
- [ ] Menu loading 2 second se kam (thanda start)
- [ ] Game size 100 MB se kam
- [ ] 30 minute khelne par RAM badhti na jaye (leak check)
- [ ] Ek 5-minute match ka mobile data 1 MB se kam

## 9. Edge cases (ajeeb lekin mumkin)

- [ ] Timer ke aakhri second me kill → score jude, winner sahi nikle
- [ ] Dono dost ek dusre ko ek hi pal me maarein → dono ko score mile,
      dono respawn hon, crash na ho
- [ ] Respawn ke exact pal par goli → protection ki wajah se na lage
- [ ] Match khatam hone ke baad goli chalao → damage na ho
- [ ] Room code bol kar batane par dost sahi samjhe (confusion wale akshar nahi)
- [ ] Game ko beech match me force-stop karke dobara kholo → menu saaf aaye,
      purana room/score chipka na rahe

---

## Bug mile to

1. Bug ko yahan note karo: kya kiya, kya hua, kya hona chahiye tha,
   kaunsa phone, kitne player the.
2. Fix ke baad **sirf wahi test nahi, uske aas-paas ke test bhi** dobara chalao
   (ek fix dusri cheez tod sakta hai).
3. Release se pehle poori list ek baar saaf chalni chahiye — ek bhi
   khaali checkbox matlab release nahi.
