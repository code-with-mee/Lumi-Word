# Lumi Words — Game Plan (working title)

Portrait word puzzle for **Android**, built in Unity 6 (6000.6) 2D + URP. Free, offline, no ads or purchases. Languages EN/FR/ES/Khmer. **Current focus: playable gameplay in the Unity Editor.** See [DECISIONS.md](DECISIONS.md).
Docs index: [README.md](README.md) · Features: [FEATURES.md](FEATURES.md) · Checklist: [CHECKLIST.md](CHECKLIST.md)

Reference studied: `Reference/` (1Word! 4.5.2) for genre, flow and screen list only —
all names, art, clues and visuals here are original.

**Mockups (18 screens, clickable):** https://claude.ai/artifact/N3A39uc6rczH2p7Tzh9A95

## 1. Concept
Read a short **definition clue**, spell the **one word** it describes from a dock of letters.
Every solved word lights a star; a set of stars forms a constellation and promotes your rank.
Mascot: **Lumi**, a small blue owl who guides, reacts and celebrates.

Look: night-sky indigo (`#12183A` / `#1E2750` / `#2C3768`), warm amber accent `#FFB547`,
sky blue `#7FB2FF` for hint-revealed letters, off-white `#F3F1EA`.
Fonts: Baloo 2 (display), Nunito (UI). Portrait 1080×1920 reference resolution.

## 2. Core loop
1. Show clue + N empty answer slots (N = word length).
2. Dock shows the word's letters plus distractors (12 tiles, 2×6).
3. Tap a tile → fills the next slot; tap a filled slot → returns the letter.
4. Word complete → auto-check. Correct → star lit, sparks reward. Wrong → shake, slots stay.
5. Next word; every 60 words (one constellation) → Rank Up.

## 3. Economy (sparks — earned only, no real money)
| Item | Value |
|---|---|
| Free hints | 5 per day, refill at local midnight |
| Solve without hints | +25 sparks (streak bonus up to ×3) |
| Rank up | +300 sparks |
| Daily gift | 20 → 200 sparks over 7 days, bonus hints on day 5 & 7 |
| Achievements | +50 to +200 sparks |
| Extra hint after free ones | priced in sparks (reveal / clear wrong / solve) — tune in Phase 4 |
| Rewards shop | spend sparks on extra hints, hint bundles, background scenes |
| Themes | all 3 free |

## 4. Progression
8 ranks × 60 words: Spark, Ember, Lantern, Beacon, Comet, Nova, Aurora, Galaxy (480 words per language × EN/FR/ES/KM at launch; Khmer uses syllable/cluster tiles).
Difficulty rises by word length and clue obscurity per rank.

## 5. Screens (17)
| # | Screen | Purpose |
|---|---|---|
| 01 | Splash | Logo, load word packs |
| 02 | Language | First-launch language pick (EN / FR / ES) |
| 03 | Tutorial | 3 guided tips with Lumi |
| 04 | Home | Rank progress, Play, Map, Gift, Trophies, Shop, Settings |
| 05 | Star Map | Vertical constellation path = level select |
| 06 | Gameplay | Clue, slots, letter dock, Hints / Erase / Shuffle / Check |
| 07 | Hints | Bottom sheet: reveal, clear wrong, solve, video |
| 08 | Word Solved | Star lit, word, fact, reward, next |
| 09 | Rank Up | Constellation complete, new rank, rewards |
| 10 | Out of Hints | Refill countdown, buy a hint with sparks, daily gift |
| 11 | Rewards Shop | Spend sparks: extra hints, bundles, background scenes |
| 12 | Daily Gift | 7-day calendar, claim sparks & bonus hints |
| 13 | Settings | Theme, sound, vibration, live background, reminder, language, reset, about |
| 14 | Trophies | Achievements + personal stats |
| 15 | Pause | Resume, settings, quit to map |
| 16 | ~~No Internet~~ | Not needed (offline game) |
| 17 | Credits | Team, fonts, engine |

## 6. Unity architecture
- **Scenes:** `Boot` (splash/loading), `Main` (all menu screens as UI panels), `Game` (gameplay + its popups).
- **UI:** uGUI Canvas (Scale With Screen Size, 1080×1920, match 0.5), safe-area wrapper; one `UIScreen` base class + `ScreenManager` stack for push/pop and popups.
- **Data:** `WordEntry {id, clue, answer}`; `WordPack` ScriptableObject per language & rank, imported from JSON/CSV in `Assets/Data/Words/<lang>/`.
- **Game state:** `GameSession` (current word, slots, dock), `LetterDockGenerator` (answer letters + weighted distractors), `HintService`, `EconomyService`.
- **Save:** JSON in `Application.persistentDataPath` (progress, sparks, streak, gift day); cloud save later.
- **Services:** local notifications only; no ads, IAP, cloud or analytics (D4, D10).
- **Input:** Input System package (already installed).

```
Assets/
  _Project/
    Scenes/        Boot, Main, Game
    Scripts/       Core/, UI/, Gameplay/, Data/, Services/
    Prefabs/UI/    LetterTile, AnswerSlot, buttons, popups
    Art/           Lumi/, UI/, Backgrounds/
    Audio/
    Data/Words/    en/, fr/, es/, km/
    Fonts/         Baloo2, Nunito
```

## 6b. Themes (3, switchable in Settings)
| Theme | Background | Surface | Text | Accent | Accent 2 |
|---|---|---|---|---|---|
| Night Sky (default) | `#12183A` | `#1E2750` / `#2C3768` | `#F3F1EA` | `#FFB547` | `#7FB2FF` |
| Daybreak (light) | `#FFF4E8` | `#FFFFFF` / `#F6E3D3` | `#2A1E3B` | `#FF6F59` | `#3E8E9E` |
| Aurora | `#062A2E` | `#0D3B40` / `#155159` | `#EAFBF6` | `#6EF0B5` | `#B794FF` |

- `ThemeData` ScriptableObject per theme: colour tokens (bg, surface, surface2, text, muted, accent, accentShadow, onAccent, accent2), particle palette, optional sprite overrides (Lumi tint, tile frames).
- `ThemeManager` singleton: holds the current theme, saves the choice (`PlayerPrefs`), raises `OnThemeChanged`.
- `ThemedGraphic` component on every Image/TMP text: picks a token (e.g. `Surface`, `Accent`) and tweens to the new colour over ~0.5 s when the theme changes, so the switch is smooth and live (no reload).
- Settings → Theme: 3 cards with a mini preview; selection applies instantly.

## 6c. Live animated backgrounds
- 5 scenes, each a prefab behind the UI canvas: **Twinkle** (stars pulse), **Drift** (particles float up), **Aurora** (large blurred colour blobs moving slowly), **Comets** (shooting stars over a starfield), **Letters** (faint letters rising and swaying).
- `BackgroundDirector`: on every `ScreenManager` screen open, picks a random scene that is **not the same as the last one**, cross-fades over ~0.8 s, and reseeds positions so even a repeat looks different.
- Colours come from the active theme's particle palette, so all 5 scenes work in all 3 themes.
- Build with the Particle System (or UI shader for Aurora blobs) on a separate camera / Screen Space-Camera canvas; animate only position, scale, alpha so it stays at 60 fps on low-end phones.
- Settings toggle **Live background** (off = static gradient). Also respect a battery-saver / reduced-motion setting.
- Prototype: mockup artboard **18 Theme & Live Background** (press Play).

## 7. Milestones
1. **Prototype** — Game scene: clue, slots, dock, check, next word from a test pack.
2. **Vertical slice** — Home, Map, Hints, Solved, Rank Up, save/load, sparks economy; 1 rank EN.
3. **Content** — 8 ranks × 3 languages, clue writing & review, difficulty tuning.
4. **Meta** — Daily gift, achievements, leaderboard, settings, tutorial.
5. **Rewards & retention** — daily hints, Rewards shop, daily gift, achievements.
6. **Polish & Android release** — Lumi animations, SFX/music, accessibility, Android build, store assets.

## 8. Risks / open questions
- Word lists & clues must be **our own or properly licensed** (do not reuse reference data).
- Final title & name trademark check.
- Distractor quality decides difficulty; needs tuning tools.
- Khmer cluster tiles: tokeniser accuracy and font shaping in TextMeshPro.
- Who writes and reviews 480 words per language (especially Khmer).
