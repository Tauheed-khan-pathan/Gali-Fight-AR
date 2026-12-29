# Gali Fight AR — Master Roadmap (29 Dec 2026)

Owner: Chief Game Architect (Kasma). Tauheed ka master instruction 29 Dec 2026:
poora ownership, audit pehle, P0 critical pehle, har feature implement+test+verify,
root cause fix, fake claim kabhi nahi, preview = real game.

## Audit (29 Dec 2026, code padh kar)
- Unity 6000.7.1f1 LTS, LANDSCAPE lock, Canvas 1920x1080 ScaleWithScreenSize.
- 34 C# scripts, ~9,350 lines. Scene code se banti hai (SceneBuilder editor me,
  CloudBuild build se pehle chalata hai). Repo ki Game.unity bootstrap placeholder hai.
- Systems maujood: lobby/menu, modes (FFA/Team/Duel/Bot Practice), 4 weapons+skins,
  shop/coins/daily reward, XP/ranks/stats/achievements/local leaderboard, HUD,
  kill feed, power-ups, tutorial, settings, profile, results/rematch.
- Touch: StandaloneInputModule + activeInputHandler=2 (Both). InputSystem UI module
  hata diya jata hai runtime par — yahi asal touch bug ka ilaaj tha.
- Multiplayer: OfflinePhotonStub hai, asal Photon package/AppId NAHI hai.
  Matlab abhi 2-phone asal match nahi chal sakta; bot practice offline chal sakta hai.
- AR: AR Foundation/ARCore 6.7.1 packages hain, CloudBuild OpenGLES3 + ARCore loader
  pakka karta hai. Asal phone par camera/AR abhi verify nahi hua.
- Build: GitHub Actions game-ci unity-builder, secrets Tauheed ne add kiye.
  Build #15 fail: Unity 6 me TMP `enableWordWrapping` hata diya gaya tha.
  Fix v1.6 push hua, Build #16 se verify hoga.
- Version: CloudBuild har build me versionCode (UTC minutes) + bundleVersion
  1.6.<date-time> khud badhata hai, naya APK purane ko replace karega.
  Screen par version label dikhta hai.

## Roadmap
### P0 — Critical (abhi)
- [ ] Build green pakka verify, APK link Tauheed ko
- [ ] Phone par asal game khule, touch chale, tutorial NEXT/CLOSE chale
- [ ] Lobby preview jaisa dikhe (animation/background samet)
- [ ] Bot Practice ek phone par poora match chale

### P1 — Core systems
- [ ] Asal Photon PUN import + AppId (Tauheed ka Photon account chahiye), stub delete
- [ ] 2-phone room create/join, damage sync, host leave/rejoin
- [ ] AR camera asal phone par verify (permission deny, tracking lost fallback)
- [ ] Editor Play bina error (Tauheed ke computer par)

### P2 — Gameplay + UI/UX
- [ ] HUD/lobby polish preview ke barabar, gun showcase 3D
- [ ] Sound/music asal assets, hit feedback (vibration/flash)
- [ ] Modes balance, bot difficulty

### P3 — Performance
- [ ] Low-end phone FPS test, pooling verify, APK size check (target 50-100MB)
- [ ] Battery/heat, frame pacing

### P4 — Release
- [ ] Play Store dev account (Ammi PAN), 12 testers x 14 din closed testing
- [ ] Store listing, privacy policy, screenshots
- [ ] iOS baad me

## Sach ki seema
- Jo phone par test nahi hua, use "chal raha hai" nahi kahenge.
- Multiplayer/AR tabhi complete jab 2 asal phone par chale.
