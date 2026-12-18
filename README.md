# Gali Fight AR

## Status (18 Dec 2026)
**Tayyar hai:**
- Game plan, naam, logo final (silver-red GF, `logos/logo-final.png`)
- Poora multiplayer code: room code join, player spawn, health/damage sync, score, timer
- Performance-first code: object/sound pooling, Dictionary player registry, zero-alloc HUD
- Ek-click scene builder (`Assets/Editor/SceneBuilder.cs`) — AR camera, gun, menu, HUD sab khud banata hai
- Gun ki awaazein (khud synthesize ki, copyright-safe)
- Cloud build tayyari: GitHub Actions workflows (`.github/workflows/`) — APK online banega
- Offline Photon stub (`Assets/Scripts/OfflinePhotonStub.cs`, 18 Dec raat):
  asli Photon import hue bina bhi pehla APK banega — menu, AR camera, gun,
  room code aur player spawn ek phone par test hoga

**Baaki hai:**
- Asli Photon PUN 2 import + Photon AppId (multiplayer ki chabi) —
  import se pehle `OfflinePhotonStub.cs` delete karna hai, warna
  duplicate type error aayega (2-phone multiplayer usi ke baad chalega)
- Pehla cloud build chalana aur galtiyan theek karna (code abhi Unity me compile-test nahi hua)
- 2 phones par asli test, phir Play Store (12 testers × 14 din closed testing)

**Phone se progress kaise dekhein:** GitHub repo `Gali-Fight-AR` kholo →
**Actions** tab = har build ki halat (chal raha hai / ho gaya / fail) →
ho gaye build ke neeche **Artifacts** se `GaliFightAR-APK` download karke
phone par test karo. Setup ke steps: `docs/CLOUD-BUILD.md`.

---

Camera on karo, asli dost screen par dikhega, gun se shoot karo, damage uske phone par sync hoga.
Real duniya hi map hai — koi virtual map nahi.

## Features (v1)
- **Room code se join:** 4-letter code banao, dost wahi code daal kar join karega (private room)
- **2–6 player** ek match me
- **Modes:** Free-for-all (sab sabke dushman) + Team mode (3v3)
- **Health / Ammo / Score** HUD, hit marker, damage flash
- **Match timer** (default 5 minute), time khatam par sabse zyada score wala jeetega
- **Language:** English only (Tauheed ka faisla, 17 Dec 2026)
- Solo practice mode (drone targets) — baad me, v1.1

## Tech
- **Engine:** Unity (Personal, free) + **AR Foundation** (Android ARCore / iOS ARKit)
- **Multiplayer:** Photon PUN 2 (free tier: 100 concurrent users — shuru ke liye kaafi)
- **Target size:** 50–100 MB (halke gun models, compressed textures, map hai hi nahi)
- **Platforms:** Android pehle, Apple (iOS) baad me

## Copyright-safe rules (hamesha follow karna)
Idea copyright nahi hota, lekin unki cheezein copy karna hota hai. Isliye:
- Apna **naam**, apna **logo**, apni **gun design**, apne **sound**, apna **text/UI style**
- Light Wars AR ki koi asset, image, sound, naam ya text copy NAHI karna
- Sirf free/CC0 ya khud banayi assets use karna (sources: docs/BUILD-NOTES.md)
- Store listing (title, description, screenshots) bilkul apni likhna

## Roadmap
1. **Phase 1 — Core (abhi):** Unity project, AR camera, gun + shooting, Photon room code join, health/damage sync, HUD
2. **Phase 2 — Test:** APK bana kar doston ke phone par test, bug fix, size optimize
3. **Phase 3 — Play Store:** Developer account (Ammi ke PAN par — unki razamandi zaroori), closed testing: **12 testers × 14 din** (Google ka rule naye personal account ke liye), phir production release
4. **Phase 4 — Apple:** Apple Developer account ($99/saal) + App Store review, iOS build
5. **Phase 5 — Growth:** Ads + in-app purchases (gun skins, season pass), naye modes, leaderboard

## Folder structure
```
ar-laser-game/
├── README.md
├── Assets/
│   └── Scripts/        ← core C# scripts (Photon PUN 2 style, performance-first)
│       ├── RoomManager.cs
│       ├── PlayerHealth.cs
│       ├── ShootingController.cs
│       ├── GameManager.cs
│       ├── UIManager.cs
│       ├── ObjectPool.cs      ← Queue-based pool (effect/tracer)
│       ├── SoundPool.cs       ← Queue ring buffer (awaazein)
│       └── PlayerRegistry.cs  ← Dictionary O(1) player lookup
└── docs/
    ├── BUILD-NOTES.md     ← build steps, packages, assets list
    ├── PERFORMANCE.md     ← lag-free architecture, DSA, saste phone settings
    └── TEST-CHECKLIST.md  ← har feature ki complete testing list
```

## Note
Ye scaffold hai — scripts Unity editor me project banakar in files ko Assets/Scripts me rakhne se kaam karenge.
Photon AppId aur Unity packages setup ke steps docs/BUILD-NOTES.md me hain.
