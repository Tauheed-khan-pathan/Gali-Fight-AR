# Build Notes — AR Laser Game

## Zaroori Unity packages
Unity Editor me **Window → Package Manager** se install karo:

| Package | Kaam |
|---|---|
| **AR Foundation** | AR camera, plane detection (Android/iOS dono) |
| **ARCore XR Plugin** | Android par AR chalane ke liye |
| **ARKit XR Plugin** | iPhone par AR chalane ke liye (Phase 4) |
| **Photon PUN 2** | Multiplayer — Unity Asset Store se free import |
| **TextMeshPro** | Saaf, bada UI text (Unity ke saath aata hai) |

### Photon setup (ek baar)
1. photonengine.com par free account banao
2. Dashboard me naya app banao — type **PUN**, naam game ka naam
3. **AppId** copy karo
4. Unity me PUN import karne ke baad jo setup window khule, usme AppId paste karo
   (ya `Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings` me daalo)
5. Free tier: **100 concurrent users** — 100 log ek saath online. Shuru ke liye kaafi se zyada.
   Usse aage badhe to paid plan (users ke hisaab se, sasta hai).

## Phone requirements
- **Android:** Android 8.0+ aur phone me **ARCore support** hona chahiye
  (Google Play Services for AR). Zyadatar 2019 ke baad ke phones me hai.
  Saste phones me kuch me ARCore nahi hota — aise phone par game nahi chalega,
  ye baat store listing me saaf likhna.
- **iPhone:** iOS 13+ (ARKit). Purane iPhone bhi chalenge — ye hamara fayda hai,
  competitor iOS 18+ maangta hai.
- Camera permission zaroori hai (game ki buniyad hi camera hai).
- Internet chahiye multiplayer ke liye (mobile data par bhi chalega, data kam lagega).

## Android build ke steps
1. Unity Hub se **Unity 2022 LTS ya usse naya** install karo, Android Build Support module ke saath
   (Android SDK + OpenJDK bhi saath tick karo)
2. Naya 3D project banao, is scaffold ke `Assets/Scripts/` wale scripts project me copy karo
3. Upar wale packages install karo, Photon AppId daalo
4. **File → Build Settings → Android → Switch Platform**
5. **Project Settings → XR Plug-in Management → Android tab → ARCore** tick karo
6. **Project Settings → Player:**
   - Company Name / Product Name: apna naam
   - Package Name: `com.<company>.<game>` format (ek baar set ho gaya to badalna mushkil — soch kar rakho)
   - Minimum API Level: Android 8.0 (API 26) ya upar
   - Scripting Backend: IL2CPP, Target Architectures: ARM64 (Play Store ke liye zaroori)
7. Scenes build list me add karo (Menu scene pehle)
8. **Build** dabao → APK banegi. Doston ko seedha bhej kar test kar sakte ho.
9. Play Store ke liye **Build App Bundle (AAB)** tick karke build karo — store AAB maangta hai, APK nahi.

### Size 50–100 MB rakhne ke liye
- Gun models low-poly rakho, textures 1024px se bade nahi, compression on
- Audio OGG format, chhoti files
- Jo asset use nahi ho raha, project me mat rakho
- Player Settings me **Strip Engine Code** on

## Assets jo chahiye honge (sab free / CC0 — copyright-safe)
Kisi ki paid ya chori ki asset bilkul nahi. Ye sources free hain, lekin
har asset ka license download karte waqt ek baar padh lena:

| Cheez | Free sources |
|---|---|
| Gun 3D models | Unity Asset Store ke free packs, Sketchfab (CC0 filter), Kenney.nl (CC0) |
| Goli / reload sounds | Freesound.org (CC0 filter), Kenney audio packs (CC0) |
| UI icons / buttons | Kenney.nl UI packs (CC0), game-icons.net (CC BY — credit dena hoga) |
| Fonts | Google Fonts (Hindi: Noto Sans Devanagari, Urdu: Noto Nastaliq Urdu) |
| Logo / icon | Khud banana hai (apna design) |

## Play Store par live karne ka sach (time lagega)
- Developer account: **$25 (~₹2,200) ek baar**, Ammi ke PAN par (unki razamandi zaroori;
  kamai aur tax unke naam par jayega)
- Naye personal account ke liye Google ka rule: pehle **closed testing —
  12 testers, 14 din** tak test karna padega, tabhi production (sabke liye live) milega
- Matlab: game tayyar hone ke baad bhi live hone me kam se kam 2–3 hafte lagenge.
  2–3 din me Play Store live mumkin nahi hai — lekin 2–3 din me doston ke
  phone par test version (APK) zaroor chal sakta hai.
- Apple: Developer account **$99/saal**, phir App Store review (kuch din).
  Isliye Android pehle, Apple baad me.

## Agle kadam (Phase 1 checklist)
- [ ] Game ka naam decide karna (Tauheed)
- [ ] Unity project banana + packages + Photon AppId
- [ ] AR camera scene + gun model screen par
- [ ] Player prefab: PhotonView + PlayerHealth + hitbox collider, position sync
- [ ] Menu scene UIManager se jodna
- [ ] 2 phone par pehla test match
