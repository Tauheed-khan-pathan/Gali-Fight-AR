# Cloud Build — Phone Se Game Banana (Tauheed ke liye)

Computer ghar par hai, tum bahar ho — koi baat nahi. Game GitHub ke
computer (cloud) par banega. Tumhe phone se sirf **ek baar** setup karna
hai (lagbhag 15 minute), uske baad har baar ek button dabane se naya
APK banega jo tum phone par download karke test kar sakte ho.

> **Pehle ye chahiye:** GitHub par repo `Gali-Fight-AR` bana ho aur game
> ka code usme push ho chuka ho. Ye Kasma tumhe bata degi kab ho gaya.

---

## Step 1 — Unity ka free account banao (5 minute)

1. Phone browser me **unity.com** kholo
2. Upar **Sign in → Create account** dabao
3. Apna email, naam aur password bharo, email par aaya link khol kar
   account confirm karo
4. Plan poochhe to **Personal (Free)** chuno — paisa nahi lagega

> Email aur password yaad rakho, Step 3 me lagenge.

## Step 2 — Unity license file lo (5 minute)

Cloud wale computer ko Unity chalane ki ijazat (license) chahiye. Ye
do hisso me milti hai:

1. GitHub app/browser me repo `Gali-Fight-AR` kholo → **Actions** tab
2. Left side **"Unity Activation File"** chuno → **Run workflow** dabao
3. 2–3 minute me run khatam hoga. Run kholo, neeche **Artifacts** me
   `Unity-Activation-File` milega — download karo, andar `.alf` file hai
4. Browser me **license.unity3d.com** kholo, apne Unity account se
   sign in karo
5. Wahi `.alf` file wahan upload karo → **Unity Personal** chuno →
   survey ke 2–3 sawaal (student/hobbyist jaisa option) → **Download
   license** dabao. `.ulf` file download hogi

## Step 3 — GitHub me 3 secrets dalo (3 minute)

1. Repo kholo → **Settings** → **Secrets and variables** → **Actions**
2. **New repository secret** dabakar ek-ek karke ye 3 banao:

   | Name | Value me kya dalna hai |
   |---|---|
   | `UNITY_LICENSE` | `.ulf` file ka **poora text** (file khol kar sab copy-paste) |
   | `UNITY_EMAIL` | Tumhare Unity account wala email |
   | `UNITY_PASSWORD` | Tumhare Unity account wala password |

> Ye secrets sirf GitHub ko dikhte hain, kisi aur ko nahi — repo public
> ho tab bhi. Password kisi ko bhejna mat, seedha yahi dalna hai.

## Step 4 — Build chalao aur APK download karo

1. Repo → **Actions** tab → **"Build Android APK"** → **Run workflow**
2. Pehli baar 15–30 minute lag sakte hain (Unity pehli baar setup hota
   hai). Baad wale build cache ki wajah se tez honge
3. Run ke aage **hara ✓** aaye to run kholo → neeche **Artifacts** me
   `GaliFightAR-APK` download karo
4. Zip kholo, andar `GaliFightAR.apk` hai — use tap karke phone me
   install karo (phone "unknown app" poochhe to **Allow** karna)
5. Game kholo, camera ki ijazat do, aur test karo

**Laal ✗ aaye to ghabrana mat** — run khol kar screenshot Kasma ko bhej
do, galti wahi se pakad kar theek kar degi. Pehle build me 1–2 galti
aana normal hai.

---

## Roz ka kaam (setup ke baad)

- Kasma code me jo bhi change push karegi, naya APK **khud ban jayega**
  (Actions tab me dikhega)
- Tum phone se Actions tab khol kar progress dekh sakte ho — kaunsa
  build chal raha hai, kaunsa ho gaya
- Har build ka APK 30 din tak artifact me rehta hai

## Ek sach baat

Multiplayer wala asli hissa (Photon) abhi import nahi hua hai, lekin
uska offline badal (`OfflinePhotonStub.cs`) laga diya hai — isliye
pehla APK bina Photon ke bhi ban jayega. Us APK me menu, camera, gun,
room code aur player spawn ek phone par test hoga; do phone wala
asli multiplayer Photon import + AppId ke baad hi chalega. Ye Kasma
ka kaam hai, tumhara nahi. Tum bas upar ke 4 step kar do, baaki
Kasma sambhalegi.
