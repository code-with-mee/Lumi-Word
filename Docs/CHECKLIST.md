# Lumi Words — Build Checklist (Start → Release)

> **Current focus (D12): playable gameplay in the Unity Editor first — no Android builds yet.** Phases 0–5 are done and tested in the Editor (portrait Game view / Device Simulator). Android build steps live in Phase 15. Decisions: [DECISIONS.md](DECISIONS.md).

Work top to bottom. Tick `[x]` as you finish. Each phase ends with **Exit criteria**;
don't start the next phase until they pass. Feature IDs (F-xx) link to [FEATURES.md](FEATURES.md).

**Per-screen tasks:** see [Screen build checklists](#screen-build-checklists-0117) at the end — every screen is ticked off there as well as in its phase.

**Progress:** Phase 0 ☐ · 1 ☐ · 2 ☐ · 3 ☐ · 4 ☐ · 5 ☐ · 6 ☐ · 7 ☐ · 8 ☐ · 9 ☐ · 10 ☐ · 11 ☐ · 12 ☐ · 13 ☐ · 14 ☐ · 15 ☐ · 16 ☐

---

## Phase 0 — Pre-production & setup

### 0.1 Reference & design
- [x] Study reference APK, list its screens and mechanics (`Reference/`)
- [x] Define original concept, mascot (Lumi) and working title
- [x] Mock up all screens (17) — artifact link in PLAN.md
- [x] Theme & live background prototype (screen 18)
- [ ] Review mockups and sign off (note changes in mockup comments)
- [x] Decide final game name — **Lumi Words** (D1)
- [ ] Trademark / Play store name check for "Lumi Words"
- [x] Decide launch languages — **EN, FR, ES, Khmer** (D3)
- [x] Decide money model — **free, no ads, no IAP** (D4)
- [x] Decide platform — **Android only** (D8)

### 0.2 Project setup
- [x] Unity 6000.6 project created (2D, URP)
- [x] Unity Pipeline package installed & Editor connected
- [x] `git init` (local only, D11), add Unity `.gitignore` (exclude `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Reference/`)
- [ ] Set up Git LFS for art/audio (`*.png *.psd *.wav *.ogg *.ttf`)
- [x] First commit; set up a regular folder backup (no remote)
- [x] Create folder structure `Assets/_Project/{Scenes,Scripts,Prefabs,Art,Audio,Data,Fonts}`
- [x] Create assembly definitions (`Lumi.Core`, `Lumi.Data`, `Lumi.Gameplay`, `Lumi.UI`, `Lumi.Services`, `Lumi.Editor`, tests)
- [x] Remove template/Welcome content not needed
- [ ] Install packages: TextMeshPro, Localization, Mobile Notifications (later)
- [x] Import fonts Baloo 2 + Nunito, create TMP font assets (with accented glyphs É È Ê À Ç Ñ Ü Ö…)
- [x] Import a Khmer font (Noto Sans Khmer or Kantumruy Pro); test TMP Khmer shaping with sample clusters

### 0.3 Editor & player settings (Editor-first, D12)
- [x] Company `ftsdm14`, Product `Lumi Words`, Version `0.1.0`
- [x] Package name → `com.ftsdm14.lumi` (D2)
- [x] **Default orientation: Portrait** (currently AutoRotation); Upside Down ✘, Landscape Left ✘, Landscape Right ✘
- [x] Game view: add 1080×1920 portrait and 1080×2400 portrait resolutions
- [ ] Device Simulator presets: 720×1280, 1080×1920, 1080×2340, 1080×2400, 1440×3200, tablet 1536×2048
- [x] Active Input Handling = Input System Package (mouse = touch in Editor)
- [ ] Quality: single "Mobile" level (no shadows, MSAA off); Physics 2D auto-simulation off
- [x] `Application.targetFrameRate = 60` in bootstrap
- [ ] *(Moved to Phase 15: Android Build Support, switch target to Android, IL2CPP/ARM64, AAB, keystore, device build)*

**Exit criteria:** project in local git, opens clean with 0 console errors, folder structure in place, Game view runs in portrait 1080×1920.

---

## Phase 1 — Core architecture

- [x] Scenes: `Boot`, `Main`, `Game` added to Build Settings
- [x] `GameBootstrap` (loads save, config, word packs, then Main)
- [x] `ServiceLocator` / simple DI for services
- [ ] `ScreenManager` with push / pop / replace + popup layer (F-D6)
- [ ] `UIScreen` & `UIPopup` base classes with open/close animations (F-I5)
- [x] Canvas setup: Scale With Screen Size 1080×1920, match 0.5
- [x] `SafeArea` component (F-L4)
- [x] `SaveService`: JSON, versioned, write-temp-then-swap (F-K1)
- [x] `PlayerData` model (progress, sparks, free letters, streak, settings, gift state)
- [x] `GameConfig` ScriptableObject for all tunable numbers (F-B8)
- [x] `EventBus` for decoupled events (WordSolved, SparksChanged, ThemeChanged…)
- [ ] Android back-button handling routed through ScreenManager (F-D6)
- [x] EditMode tests for SaveService & PlayerData

**Exit criteria:** Boot → Main loads; data saves/loads across restarts; tests green.

---

## Phase 2 — Word content pipeline

- [x] `WordEntry` model `{id, clue, answer, rank, lang, fact}` (F-H1)
- [x] `WordPack` ScriptableObject per language × rank (F-H2)
- [x] CSV/JSON → WordPack importer (Editor menu) (F-H2)
- [ ] Content validator: length, letters, duplicates, banned words, empty clues (F-H3)
- [x] Distractor generator using letter frequency per language (F-H4)
- [x] Unit tests: every answer spellable from its generated dock
- [x] Write/license **test pack**: 60 EN words for rank 1 (F-H5)
- [x] Khmer tokeniser: split words into syllable/cluster tiles; validator for clusters (F-H6)
- [x] Small Khmer test pack (20 words) to prove tiles & rendering (F-H6)
- [x] Record source & licence for each pack (F-H5)

**Exit criteria:** test pack imports and validates with 0 errors.

---

## Phase 3 — Core gameplay prototype (Game scene)

- [x] Clue card UI (F-A1)
- [x] Answer slots prefab with states: empty / active / filled / hint (F-A2)
- [x] Letter tile prefab + dock grid 2×6 (F-A3)
- [x] `GameSession`: current word, slot state, dock state
- [x] Tap tile → place; tap slot → return (F-A4)
- [x] Erase button (F-A5)
- [ ] Shuffle button with animation (F-A6)
- [x] Auto-check + Check button; wrong = shake & keep (F-A7)
- [x] Simple solved state → next word
- [x] Save & resume current word mid-play (F-A10)
- [ ] PlayMode tests: place/return/erase never lose letters
- [x] Play 60 test words start to finish **in the Editor**
- [x] Play the Khmer test words with cluster tiles in the Editor

**Exit criteria:** full rank of test words playable in the Editor (portrait Game view), no stuck states.

---

## Phase 4 — Hints & economy (no real money — D4, D5, D6)

- [x] `EconomyService`: sparks earned only, never negative (F-B1)
- [x] `DailyHintService`: 5 free hints/day, refill at local midnight, clock-change safe (F-B6)
- [x] Sparks pill + free-hints counter in top bars (F-B1, F-B6)
- [x] Hints bottom sheet [07]: free hints left, spark price after (F-B2)
- [x] Reveal a letter / tile (F-B3)
- [x] Clear wrong letters (once per word) (F-B4)
- [x] Solve word (2 free hints or sparks; no star/streak) (F-B5)
- [x] Out of hints popup [10]: refill countdown, spark price, daily gift link (F-B7)
- [x] Rewards on solve (+25) and streak ×1–×3 (F-A9, F-B8)
- [x] Word solved screen [08] with rewards & fact (F-A8)
- [x] Guard: rewards granted exactly once (save before animation)
- [x] Tests: free-hint refill, spending order (free first), balance edge cases

**Exit criteria:** in the Editor, free hints refill correctly and sparks are earned/spent correctly after restart.

---

## Phase 5 — Progression

- [x] Rank model: 8 ranks × 60 words (F-C1)
- [x] Star map [05]: vertical path, node states, auto-scroll to current (F-C2)
- [x] Node pooling for 480+ nodes (F-C2)
- [x] Replay solved words without rewards (F-C3)
- [x] Rank up screen [09] + rewards (+300, +3 letters) (F-C4)
- [ ] Difficulty tags per word/rank (F-C5)
- [x] End-of-content screen (F-C6)

**Exit criteria:** in the Editor, play through 2 ranks with rank-up; map reflects progress. ✅ **Editor gameplay milestone complete.**

---

## Phase 6 — Onboarding & menus

- [x] Splash / loading [01] with progress (F-D1)
- [x] Language switch in Settings, English by default (D16, F-D2)
- [x] Tutorial with Lumi, 3 steps, skippable, once only [03] (F-D3)
- [x] Home [04] with all buttons (gift badge comes with Daily gift, Phase 8) (F-D4)
- [x] Pause [15] + quick audio toggles (F-D5)
- [x] Back-navigation rules on every screen built so far (F-D6)
- [x] Confirm dialog (F-G5)

**Exit criteria:** fresh install → language → tutorial → home → play works end to end.

---

## Phase 7 — Themes & live backgrounds

- [x] 3 themes as USS variable sets: Night Sky, Daybreak, Aurora (F-E1, D13)
- [x] `ThemeService` (current theme, save, `ThemeChangedEvent`) (F-E1)
- [x] Theme colour tween 0.5 s via USS transitions (F-E2)
- [x] Replace every hard-coded UI colour with tokens (F-E1)
- [x] Settings theme picker with previews — all 3 themes free (F-E2, D9)
- [x] Live background scenes: Twinkle, Drift, Aurora, Comets, Letters (F-E3)
- [x] `LiveBackground`: random scene per screen open, no repeats, 0.8 s fade, reseed (F-E4)
- [x] Scenes read theme particle palette (F-E5)
- [x] Live background toggle (static gradient when off) (F-E6) — battery-saver hook later
- [ ] Profile on low-end device: 60 fps with backgrounds on (F-E3)
- [ ] Contrast check for all 3 themes (F-L3)

**Exit criteria:** switching theme recolours everything live; 15 theme × scene combos look right.

---

## Phase 8 — Meta, settings & system screens

- [ ] Settings [13]: all toggles persist and apply live (F-G1)
- [ ] Daily gift [12]: 7-day ladder (sparks + bonus hints), clock-cheat guard, reset on miss (F-F1)
- [ ] Achievements list + progress [14] (F-F2)
- [ ] Personal stats tab [14] (replaces online leaderboard, D10) (F-F3)
- [ ] Rewards shop [11]: extra hints, hint bundles, background scenes for sparks (F-B9)
- [ ] Local notifications: reminder + gift ready, opt-in (F-F4)
- [ ] Share rank / word image (F-F5)
- [ ] Credits [17] with licences (F-G3)

**Exit criteria:** all 17 mocked screens exist in game and are reachable.

---

## Phase 9 — Art, audio & feel

- [ ] Final Lumi character art + poses (idle, blink, happy, thinking, sad) (F-I4)
- [ ] UI sprite set: tiles, slots, buttons, icons, panels (9-slice)
- [ ] App icon & splash art
- [ ] Music loop(s) with cross-fade (F-I1)
- [ ] SFX set wired to events (F-I2)
- [ ] Haptics (F-I3)
- [ ] Motion pass: transitions, tile pop, shake, coin fly, star burst (F-I5)
- [ ] Audio mixer with Music / SFX groups bound to Settings

**Exit criteria:** game feels finished with sound on/off, all animations consistent.

---

## Phase 10 — Content production

- [x] Write 480 EN words (8 ranks, original) (F-H5)
- [ ] Write/license 480 FR words (F-H5)
- [ ] Write/license 480 ES words (F-H5)
- [ ] Write/license 480 Khmer words as cluster tiles (F-H5, F-H6)
- [ ] Word facts for each word (optional field) (F-H1)
- [ ] Native-speaker review per language
- [ ] Validator passes all packs (F-H3)
- [ ] Difficulty tuning from playtests (F-C5)

**Exit criteria:** all launch packs validated and reviewed.

---

## Phase 11 — Localisation & accessibility

- [ ] Move all UI strings to Localization tables (F-L1)
- [ ] Translate UI to FR, ES & Khmer (F-L1)
- [ ] Verify fonts render all accented letters and every Khmer cluster (F-L2)
- [ ] Text-size option & reduced-motion setting (F-L3)
- [ ] Safe-area test on notch, punch-hole, tablet (F-L4)
- [ ] Touch targets ≥ 44 px everywhere (F-L3)

**Exit criteria:** game fully playable in all 3 languages; accessibility checks pass.

---

## Phase 12 — Monetisation — removed (D4)

Free game: no ads, IAP, Remove Ads, rewarded video, consent or receipt validation. Nothing to do here.

---

## Phase 13 — Offline data & backup (D10)

- [ ] Android Auto Backup rules for the save file (F-K2)
- [x] Reset progress with confirm dialog (F-K3)
- [ ] Local debug log for testers (F-K4)
- [ ] Revisit online services before beta: crash reporting? (F-K5)

**Exit criteria:** progress survives reinstall via backup; reset works.

---

## Phase 14 — QA & performance

- [ ] Test plan covering every feature ID in FEATURES.md
- [ ] Device matrix: low / mid / high Android phones + 1 Android tablet
- [ ] Performance: 60 fps, RAM < 150 MB, cold start < 3 s (F-M3)
- [ ] Battery & thermal check with live backgrounds (F-E3)
- [ ] Orientation lock: rotate device on every screen → stays portrait
- [ ] Aspect-ratio pass on all Device Simulator presets (9:16 → 9:21, 3:4 tablet)
- [ ] Notch / punch-hole / gesture-bar devices: nothing under cut-outs (F-L4)
- [ ] Split-screen / OS resize doesn't break or crash
- [ ] Android back button on every screen behaves as in SCREENS.md (F-D6)
- [ ] App to background & return on every screen (Pause opens in game)
- [ ] All 3 themes × all screens visual pass (F-E1)
- [ ] Confirm app makes no network calls (offline game)
- [ ] Save corruption / kill-during-save test (F-K1)
- [ ] Time-cheat test on daily gift (F-F1)
- [ ] Localisation screenshot review (F-L1)
- [ ] Closed beta (Play internal / closed testing), collect feedback
- [ ] Fix all blocker & critical bugs; 0 console errors

**Exit criteria:** no open blockers/criticals; beta crash-free rate ≥ 99.5 %.

---

## Phase 15 — Android build & release preparation

- [ ] Install Android Build Support (SDK, NDK, OpenJDK) in Unity Hub
- [ ] Switch active build target to **Android**
- [ ] Min API 26, Target API = latest Play requirement
- [ ] IL2CPP, ARM64, .NET Standard 2.1, Managed stripping Medium + `link.xml`
- [ ] Vulkan + OpenGLES3; ASTC; optimized frame pacing
- [ ] Fullscreen, hide navigation bar, render outside safe area; resizable window off
- [ ] Remove unneeded permissions (no INTERNET, no AD_ID); keep VIBRATE, POST_NOTIFICATIONS (opt-in)
- [ ] Create release keystore; store password safely + offline backup
- [ ] First device build installs & runs in **portrait** on a real phone
- [ ] AAB release build with R8 (F-M1)
- [ ] Privacy policy published (no data collected) (F-M5)
- [ ] Play Data safety form: no data collected / shared (F-M5)
- [ ] Content rating questionnaire (F-M5)
- [ ] Store listing in EN/FR/ES/KM: text, screenshots per theme, feature graphic, video (F-M4)
- [ ] Developer/studio name on Google Play
- [ ] Pre-launch report passed
- [ ] Version 1.0.0, versionCode, release notes

**Exit criteria:** Android build approved and ready to publish.

---

## Phase 16 — Launch & live ops

- [ ] Staged rollout (Android 10 % → 50 % → 100 %)
- [ ] Monitor crashes, reviews, analytics daily for 2 weeks
- [ ] Hotfix process ready (branch, build, submit)
- [ ] Tune hints/sparks in updates (no remote config)
- [ ] Plan content updates: new ranks/word packs, new themes, new background scenes
- [ ] Post-launch roadmap (events, more languages, seasonal themes)

**Exit criteria:** stable live game; first content update scheduled.

---

## Screen build checklists (01–17)

Every screen goes through the same 12 standard steps plus its own specific tasks. Specs: [SCREENS.md](SCREENS.md). Mockups: https://claude.ai/artifact/N3A39uc6rczH2p7Tzh9A95


### [01] Splash / Loading — scene `Boot` · F-D1

**Standard**
- [ ] Prefab `PF_Screen_01_Splash` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (loading, error + retry, consent required)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: ignored
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Load order: config → save → word pack → consent → route
- [ ] Progress bar driven by real load steps
- [ ] Route: Boot → 04 Home (English by default, D16)
- [ ] Cold start ≤ 3 s mid-range / ≤ 5 s low-end
- [ ] ✅ Screen 01 complete & signed off

### [02] Language Select — scene `Main` · F-D2

**Standard**
- [ ] Prefab `PF_Screen_02_Language` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (default = device language, one selected, from-Settings mode)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: exit app on first launch / back to Settings
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Language cards EN / FR / ES with word counts
- [ ] Save choice; reload word pack & UI language live
- [ ] 'Coming soon' card (optional)
- [ ] ✅ Screen 02 complete & signed off

### [03] Tutorial — scene `Game` · F-D3

**Standard**
- [ ] Prefab `PF_Screen_03_Tutorial` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (steps 1–3, completed flag)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: Skip
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Step 1 read clue · Step 2 tap highlighted letter · Step 3 hints & sparks
- [ ] Dim + highlight mask on target
- [ ] Lumi speech bubble + step dots
- [ ] Shown once; replay from Settings
- [ ] ✅ Screen 03 complete & signed off

### [04] Home — scene `Main` · F-D4

**Standard**
- [ ] Prefab `PF_Screen_04_Home` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (normal, gift badge, all content finished)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: confirm exit dialog
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Rank card with live progress
- [ ] Play word N button
- [ ] Grid: Star map, Daily gift (badge), Trophies, Shop
- [ ] Sparks pill + Settings button
- [ ] ✅ Screen 04 complete & signed off

### [05] Star Map — scene `Main` · F-C2, F-C3

**Standard**
- [ ] Prefab `PF_Screen_05_Star` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (solved / current / locked nodes, rank gates)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: → Home
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Vertical constellation path generator
- [ ] Node pooling for 480+ nodes
- [ ] Auto-scroll to current node
- [ ] Tap solved node → replay (no rewards)
- [ ] Bottom rank progress bar + Play
- [ ] ✅ Screen 05 complete & signed off

### [06] Gameplay — scene `Game` · F-A1–F-A10

**Standard**
- [ ] Prefab `PF_Screen_06_Gameplay` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (empty / active / filled / hint slots, used tiles, wrong shake, solved)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: → Pause
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Top bar: pause, word N + rank, sparks
- [ ] Clue card with letter-count tag
- [ ] Answer slots row (3–10 letters fit)
- [ ] Letter dock 2×6
- [ ] Place / return / erase / shuffle / check
- [ ] Auto-check + wrong feedback
- [ ] Resume mid-word after restart
- [ ] Interstitial only between words
- [ ] ✅ Screen 06 complete & signed off

### [07] Hints sheet — scene `Game` · F-B2–F-B6

**Standard**
- [ ] Prefab `PF_Screen_07_Hints` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (free letters, enough / not enough sparks, clear-wrong used)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: close
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Bottom sheet with drag-to-close
- [ ] Reveal a letter 60 / Clear wrong 90 / Solve 200
- [ ] Free letters used first
- [ ] Video for free letter
- [ ] Not enough → 10
- [ ] ✅ Screen 07 complete & signed off

### [08] Word Solved — scene `Game` · F-A8, F-A9

**Standard**
- [ ] Prefab `PF_Screen_08_Word` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (no hints / with hints, streak, fact present / absent)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: = Next word
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Star burst animation
- [ ] Full word tiles + fact
- [ ] Rewards & streak shown
- [ ] Reward saved before animation
- [ ] Rank complete → 09
- [ ] ✅ Screen 08 complete & signed off

### [09] Rank Up — scene `Game` · F-C4, F-F5

**Standard**
- [ ] Prefab `PF_Screen_09_Rank` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (each of 8 ranks, final rank)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: = Claim & continue
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Constellation draw animation
- [ ] Rank ladder 1–8
- [ ] Rewards +300 sparks, +3 letters
- [ ] Share my rank
- [ ] ✅ Screen 09 complete & signed off

### [10] Out of Hints — scene `Game/Main` · F-B7

**Standard**
- [ ] Prefab `PF_Screen_10_Not` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (can afford extra hint / can't, gift claimable / not)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: close
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Free hints used + refill countdown
- [ ] Spark price for an extra hint (buy if affordable)
- [ ] "Solve more words to earn sparks" message
- [ ] Daily gift link when claimable
- [ ] ✅ Screen 10 complete & signed off

### [11] Rewards Shop — scene `Main` · F-J4, F-J5

**Standard**
- [ ] Prefab `PF_Screen_11_Shop` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (can afford, can't afford, owned, purchase success)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: → previous
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Extra hints (single & bundles) priced in sparks
- [ ] Background scenes priced in sparks
- [ ] Owned / can't-afford states
- [ ] Coin-fly on purchase
- [ ] ✅ Screen 11 complete & signed off

### [12] Daily Gift — scene `Main` · F-F1

**Standard**
- [ ] Prefab `PF_Screen_12_Daily` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (claimable, claimed today, missed (reset), day 7)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: close
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] 7-day grid
- [ ] Claim (sparks, bonus hints on day 5 & 7)
- [ ] Clock-cheat guard + reset on missed day
- [ ] Countdown to next gift
- [ ] ✅ Screen 12 complete & signed off

### [13] Settings — scene `Main` · F-G1, F-E2, F-E6

**Standard**
- [ ] Prefab `PF_Screen_13_Settings` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (each toggle on/off, signed in / out)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: → previous
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Theme picker (3 cards, live switch)
- [ ] Music, SFX, Vibration, Live background, Daily reminder
- [ ] Language (EN/FR/ES/KM), How to play, Text size, Reset progress
- [ ] Credits, Privacy policy, version + player ID
- [ ] ✅ Screen 13 complete & signed off

### [14] Trophies — scene `Main` · F-F2, F-F3

**Standard**
- [ ] Prefab `PF_Screen_14_Trophies` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (achievements tab, stats tab, nothing unlocked yet)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: → Home
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Tabs Achievements / My stats
- [ ] Achievement rows with progress & spark rewards
- [ ] Personal stats (words, best streak, days, per language)
- [ ] ✅ Screen 14 complete & signed off

### [15] Pause — scene `Game` · F-D5

**Standard**
- [ ] Prefab `PF_Screen_15_Pause` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (in game, app returned from background)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: Resume
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Resume / Settings / Quit to map
- [ ] Music & sound quick toggles
- [ ] Auto-open when app goes to background
- [ ] ✅ Screen 15 complete & signed off

### [16] No Internet — not needed (offline game, D10)

- [x] Skipped — re-add only if online services are added later

### [17] Credits — scene `Main` · F-G3

**Standard**
- [ ] Prefab `PF_Screen_17_Credits` built from mockup (portrait 1080×1920 reference, inside SafeArea)
- [ ] All elements from SCREENS.md placed and anchored (works 9:16 → 9:21 and 3:4)
- [ ] Buttons wired: navigation targets as in SCREENS.md
- [ ] Every state implemented (default)
- [ ] Themed: all colours use ThemedGraphic tokens; checked in Night Sky, Daybreak, Aurora
- [ ] Live background plays behind it; new scene on open
- [ ] Android back behaviour: → Settings
- [ ] Open/close transition & button press feedback
- [ ] All text in Localization tables (EN/FR/ES/KM); long-text check
- [ ] Sounds & haptics hooked to its actions
- [ ] Analytics events for its actions
- [ ] Tested in Editor on all Device Simulator presets (real phone in Phase 15); 0 console errors; matches mockup

**Specific**
- [ ] Roles & names
- [ ] Font & asset licences
- [ ] Privacy policy link
- [ ] Back to playing
- [ ] ✅ Screen 17 complete & signed off
