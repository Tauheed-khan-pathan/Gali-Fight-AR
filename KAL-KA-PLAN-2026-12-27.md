# Gali Fight AR — Kal ka plan (27 Dec 2026)

Tauheed ka order (26 Dec raat): poora game ready rakho, kal sirf apply karke dekhenge. Competitor ki har feature khud add karo, basic nahi proper game.

## Raat bhar kya ban gaya (local, push nahi hua — kal subha uske haan par push)

### Code audit + fixes (12 files)
- 18 Dec ke 5 fix verified lage hue. Naye bade fix: TrackedPoseDriver bindings (camera phone ke saath ghumega), Vulkan hata kar OpenGLES3 (ARCore ke liye zaroori, warna camera kaala), TMP font import synchronous (menu text gayab nahi hoga), ARCore loader load-or-create + camera permission meta-data, null guards, workflow versioning/timeout.

### Feature chunk 1 (11 nayi files, ~2,300 lines)
Settings (volume/haptics/hide flashes/quality/sensitivity), Profile (callsign/avatar/team colour), HUD pack (kill feed, damage vignette, shield timer, weapon chip), eliminated/respawn screen, 4 weapons (Striker, Rapid Viper, Heavy Khanjar, Longshot) + skins, coins + daily streak + shop, XP/8 ranks + stats + 10 achievements, tutorial + Play Safe briefing + practice targets, room code copy/share, results scoreboard/MVP/rematch.

### Feature chunk 2 (6 nayi files, 2,763 lines)
4 modes (FFA, Team Battle 3v3, 1v1 Duel, Bot Practice waves), offline bots (max 5 pooled, difficulty Easy/Normal/Hard, team me saathi bots), power-ups (Heal/Shield/Rapid Fire/Ammo), pause menu, sound hooks, local leaderboard top-8, kill streaks (Double/Triple/Quad/Gali Rampage), first blood, countdown, low-health heartbeat, respawn shield bubble.

### Kya abhi nahi hai aur kyun
- Asli multiplayer sync (bots/power-up position/mode naam doosre phone par) — real Photon import + AppId ke baad.
- Global leaderboard, battle pass, gunsmith attachments, public matchmaking, anti-cheat host validation — pehle update ke baad.
- Naye sound clips — hooks ready, `Assets/Resources/Audio/` me clip rakhte hi chalenge.
- Compile test nahi hua (VM me Unity nahi) — pehla cloud build hi asal test hai.

## Zaroori sudhaar jo research me mile
1. **Unity activation flow badal gaya hai:** `.alf` wala purana tareeka Personal license ke liye supported nahi. Computer par Unity Hub se free personal license lena hoga, phir `C:\ProgramData\Unity\Unity_lic.ulf` ka text `UNITY_LICENSE` secret me. Activation workflow chalana time waste hai.
2. **Photon free PUN sirf 20 CCU hai**, 100 nahi. Testing ke liye kaafi, launch par ~$8/month wala plan lagega.
3. **Target API 36 zaroori hai** (31 Aug 2026 se) Play Store upload ke liye. Unity 2022.3.62f1 use support karta hai; AAB se pehle target badalna hoga (abhi Automatic rakha hai taaki APK build na ruke).

## Kal subha step-by-step (Tauheed ke kaam, direct links)
1. Unity ID banao email+password se (Google-only nahi, password chahiye hoga; special characters avoid karo): https://id.unity.com
2. Computer par Unity Hub: https://unity.com/download → sign in → Preferences > Licenses > Add > Get a free personal license → `C:\ProgramData\Unity\Unity_lic.ulf` file khol kar poora text copy → Hub se sign out.
3. GitHub secrets dalo: https://github.com/Tauheed-khan-pathan/Gali-Fight-AR/settings/secrets/actions — `UNITY_LICENSE` (ulf text), `UNITY_EMAIL`, `UNITY_PASSWORD`. Password chat me mat bhejna.
4. Kasma ko haan bolo code push ke liye (raat wala poora game), phir Build workflow chalao: https://github.com/Tauheed-khan-pathan/Gali-Fight-AR/actions/workflows/build-android.yml → Run workflow.
5. Build log me check: `[CloudBuild] ARCore loader set ho gaya` aur TMP `files likhi gayin`. Laal ✗ aaye to run ka screenshot bhejo, Kasma fix karega.
6. Hara ✓ aaye to run page ke neeche Artifacts → `GaliFightAR-APK` zip download (GitHub sign-in zaroori) → extract → APK install (unknown app Allow) → camera test: MODES → mode + difficulty → PLAY, bots par fire, pause, RANKS.
7. Photon account + PUN AppId bana kar rakho (import baad me, AppId chat me mat bhejna): https://id.photonengine.com/account/signup → https://dashboard.photonengine.com → Create New App → PUN → Gali Fight AR.
8. 12 tester doston ke Gmail ikatthe karo (Play Store closed testing ke liye).

## Honest timeline
- **Kal ho sakta hai:** Unity license + secrets, code push, pehla APK build (error aaye to fix karke dobara), ek phone par poora game test (modes, bots, weapons, shop, settings).
- **Kal nahi hoga:** Play Store launch. Personal account par 12 testers × 14 din closed testing + verification + ~7 din review lazmi hai. Dev account ~₹2,200 (Ammi ke PAN par, paisa aane par). 2-phone asli multiplayer Photon import ke baad hoga.
- Subha 11 baje Aadhaar reminder bhi hai (Monday jaana hai) — game ka kaam uske aas-paas plan karna.
