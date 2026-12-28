# Architecture (29 Dec 2026)
Unity 6000.7.1f1 LTS, landscape, code-generated scene (Assets/Scenes/Game.unity bootstrap).
34 scripts ~9,352 lines. FeatureHub (lobby/panels/results), MatchDirector (match/HUD),
BotOpponent/BotSquad, WeaponCatalog/SkinCatalog/EconomyStore, ProgressionStore,
PlayerProfileStore, LeaderboardStore, GameSounds/SoundPool, UiAnimation, PowerUps,
PracticeTarget, GameSettings. Networking: OfflinePhotonStub (asal Photon baaki).
Input: StandaloneInputModule runtime pakka (InputSystem module actions serialize nahi hote the).
Build: GitHub Actions game-ci unity-builder, containerRegistryImageVersion '4',
secrets UNITY_EMAIL/PASSWORD/LICENSE, version code auto-increment.
