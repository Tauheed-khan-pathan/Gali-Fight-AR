# Gali Fight AR — Unity Setup: Install se APK tak

Project ka Unity version: **6000.7.1f1 LTS (Unity 6.7)**
(`ProjectSettings/ProjectVersion.txt` se liya gaya hai — yahi version lagana,
doosra version project ko badal sakta hai.)

Packages `Packages/manifest.json` me pehle se likhe hain — AR Foundation
5.1.5, ARCore 5.1.5, ARKit 5.1.5, Input System 1.7.0, TextMeshPro 3.0.6.
Project khulte hi Unity inhe khud download kar lega. Sirf **Photon PUN 2**
haath se import karna padega (Step 5).

---

## Step 1 — Free Unity account banao

1. https://id.unity.com par jaakar free account banao (Google se bhi ban jata hai).
2. Unity Personal license free hai (jab tak kamai/funding $200,000 saal se kam hai).

## Step 2 — Unity Hub + Editor install karo

1. https://unity.com/download se **Unity Hub** download karke install karo.
2. Hub kholo, apne Unity account se sign in karo.
3. **Installs > Install Editor** me jaakar **6000.7.1f1 (Unity 6.7 LTS)** chuno.
   Agar list me exact ye version na dikhe to Unity ke download archive
   (https://unity.com/releases/editor/archive) se 6000.7.1f1 ka Hub link lo.
4. Install ke time modules me ye tick karo:
   - **Android Build Support**
     - uske andar **Android SDK & NDK Tools**
     - uske andar **OpenJDK**
   - (Apple/iOS build baad me chahiye hoga — uske liye Mac lagega, abhi nahi.)
5. Install me 10–20 GB jagah aur achha internet lagega. Khatam hone do.

## Step 3 — Project kholo

1. Hub me **Projects > Add > Add project from disk**.
2. `ar-laser-game` folder chuno (jis folder ke andar `Assets`, `Packages`,
   `ProjectSettings` hain).
3. Project kholo. Pehli baar khulne me time lagega — Unity `Library` folder
   banayega aur manifest wale packages download karega. Photon ke error
   nahi aane chahiye: `Assets/Scripts/OfflinePhotonStub.cs` offline badal
   ka kaam karta hai, isliye bina Photon import kiye bhi game chalega
   (sirf ek phone par — menu/camera/gun test ke liye).
4. Check karo: **Edit > Project Settings > Player** me
   - Product Name: `Gali Fight AR`
   - Company Name: `Shaheen Enterprises`
   - Android Package Name: `com.shaheenenterprises.galifightar`
   - Minimum API Level: 24, Target API Level: 34
   - Orientation: Landscape

## Step 4 — Photon account + AppId banao

1. https://dashboard.photonengine.com par free account banao.
2. **Create a new app** → Type: **Photon PUN** → Name: `Gali Fight AR`.
3. Banne ke baad **App ID** copy kar lo. Free plan me 100 log ek saath
   (100 CCU) khel sakte hain — shuruaat ke liye kaafi hai.

## Step 5 — Photon PUN 2 import karo aur AppId dalo

> ⚠️ Import se **pehle** `Assets/Scripts/OfflinePhotonStub.cs` file
> delete kar do — warna asli Photon ke saath duplicate type error
> aayega aur game compile nahi hoga.

1. Unity me **Window > Package Manager** kholo.
2. Upar **My Assets** chuno, **PUN 2 - FREE** search karo
   (pehle browser me Unity Asset Store par apne account se "Add to My Assets"
   karna pad sakta hai — free hai).
3. **Download** phir **Import** karo, saari files tick rehne do.
4. Import ke baad **PUN Wizard / Photon setup window** khulegi — Step 4 wala
   **AppId paste** karke **Setup Project** dabao.
5. Agar window na khule to haath se dalo:
   `Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings`
   asset select karo, Inspector me **App Id PUN** wale khane me AppId paste karo.
6. Console ke laal error ab saaf ho jane chahiye. Agar TextMeshPro ka
   "Import TMP Essentials" popup aaye to **Import** kar do.

## Step 6 — SceneBuilder menu chalao

1. Unity ke upar wale menu me **Gali Fight > Build Game Scene** chalao.
2. Ye AR scene, camera, gun, menu/HUD, managers aur player prefab
   (`Assets/Resources/Player.prefab`) khud jod dega. Player spawn,
   position sync aur gun ki awaazein (shoot/reload/empty,
   `Assets/Audio/`) pehle se wire hain — haath se sirf Photon AppId
   (Step 5) dalna hai.
3. Scene save karo (**Ctrl+S**). Scene ka naam jo bhi bane, use
   **File > Build Settings > Scenes In Build** me add karo
   (scene khula ho to **Add Open Scenes** dabao).

## Step 7 — Phone par test build (USB debugging)

1. Phone me **Settings > About phone** me **Build number** par 7 baar tap karo —
   Developer options khul jayenge.
2. **Settings > Developer options > USB debugging** ON karo.
3. Phone ko USB cable se computer se jodo, phone par "Allow USB debugging?"
   aaye to **Allow** karo. (Phone ARCore support karta ho — zyadatar
   Android 8+ phones karte hain; Play Store se "Google Play Services for AR"
   installed hona chahiye.)
4. Unity me **File > Build Settings > Android** chuno, **Switch Platform** dabao.
5. **Build And Run** dabao. Unity APK bana kar seedha phone me install karke
   chala dega.
6. Camera permission maange to **Allow** karo. Doosre phone par bhi yahi
   build daal kar room code se join karke asli test karo —
   `docs/TEST-CHECKLIST.md` ki list ek-ek karke chalao.

## Step 8 — Play Store ke liye AAB banao

Play Store APK nahi, **AAB (Android App Bundle)** leta hai.

1. **Edit > Project Settings > Player > Android > Publishing Settings**:
   - **Create a new keystore** karke ek keystore file banao, password rakho.
   - ⚠️ **Keystore file aur password sambhal kar rakho** — ye kho gaya to
     game ka update Play Store par kabhi nahi daal paoge. Backup 2 jagah rakho.
   - Key alias banao aur select karo.
2. **Player Settings** me confirm karo:
   - Scripting Backend: **IL2CPP**, Target Architectures: **ARM64** tick
   - Version: `1.0`, Bundle Version Code: `1`
     (har naye upload par version code 1 badhana padega)
3. **File > Build Settings** me **Build App Bundle (Google Play)** tick karo.
4. **Build** dabao — `.aab` file banegi. Yahi file Play Console me
   closed testing track par upload hogi (12 testers × 14 din wala rule).

---

## Is VM (Kasma ke computer) me Unity kyun nahi chal sakta

Sach ye hai ki asal build yahan nahi ban sakta:

- **RAM sirf ~8 GB hai aur lagbhag poori bhari hui hai** — Unity Editor +
  Android build (Gradle, IL2CPP) ko isse kahin zyada chahiye; build beech
  me atak/mar jayega.
- **GUI/screen nahi hai** — Unity Editor graphical hai; scene banana,
  prefab jodna, Play dabakar dekhna yahan mumkin nahi.
- **License activation** — Unity Personal license account sign-in/activation
  mangta hai, jo is band VM me sahi se nahi hoga.
- **AR test asli phone par hota hai** — camera wala game bina phone ke
  test hi nahi ho sakta.

Isliye yahan sirf code, plan aur documents bante hain. Asal build ke liye
do raaste hain:

### Raasta 1 — Tauheed ka computer (sabse sahi)
- Windows/Mac computer, kam se kam 8 GB RAM (16 GB behtar), SSD me
  30 GB khaali jagah.
- Upar wale Step 1–8 wahi par karo. Kasma har step par guide karega,
  error aaye to screenshot bhejna.

### Raasta 2 — Cloud build service
- **Unity Build Automation** (Unity ka apna cloud build) ya
  **GitHub Actions + game-ci** (free minutes milte hain) — code GitHub par
  rakho, build cloud me banta hai, APK/AAB download kar lo.
- Isme bhi ek baar Unity license activation aur Photon AppId ko secret ke
  roop me set karna padta hai, aur scene/prefab ka kaam bina Editor ke
  mushkil rehta hai. Isliye pehle Raasta 1 try karna behtar hai;
  cloud build baad me har update ke liye kaam aayega.
