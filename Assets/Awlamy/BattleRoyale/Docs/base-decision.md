# Battle-royale Unity base — decision record (31 Dec 2026)

Chosen base: **Mishalbhasim/Zone-Zero** (MIT, "Copyright (c) 2026 Mishal Bhasim")
- repo: https://github.com/Mishalbhasim/Zone-Zero
- commit: 927dd94fa267731330a643ba9e418f9321402bdb (2026-07-22)
- Unity editor: 2022.3.62f3, URP, Linear, IL2CPP, ARM64, minSdk 26, package com.Mishal.ZoneZero
- measured on clone: 3225 files, 467 .cs (61 own), 50 scenes (6 own), 26 own prefabs, Assets/_Project 354 MB
- Arena_01.unity: 6.6 MB scene, 4589 objects, Terrain + 30 spawn points
- runtime deps: Photon PUN (repo ships author's AppId c0248a53-…, free tier 20 CCU), PlayFab SDK, Addressables, Input System, Cinemachine, AI Navigation
- donor repo for inventory/loot: https://github.com/aeyonblack/epic-legends-mobile-game-unity (MIT, Unity 2020.3.15f2, 72 own scripts)
  caveat: bundles paid Asset Store packs (Assets/Feel ~143 MB) — licence check before selling

Re-clone:
  git clone --depth 1 https://github.com/Mishalbhasim/Zone-Zero.git
  git clone --depth 1 https://github.com/aeyonblack/epic-legends-mobile-game-unity.git

Build environment on this box: no Unity editor, no Android SDK/NDK, 2 GB RAM, 1 vCPU → cannot build an APK here.
