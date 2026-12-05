# Lumi Words — Feature List (A to Z)

Every feature in the game, with an ID used by [CHECKLIST.md](CHECKLIST.md).
Status lives in the checklist; this file says **what** each feature is and **when it is done**.
Owner decisions that shape these features: [DECISIONS.md](DECISIONS.md) — free game (no ads/IAP), Android only, EN/FR/ES/KM, offline.

Mockups: https://claude.ai/artifact/N3A39uc6rczH2p7Tzh9A95 (screen numbers in brackets, e.g. [06]).

---

## A. Core gameplay

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-A1 | Clue display [06] | Show one definition clue and a "N LETTERS" tag. | Clue text wraps cleanly for 1–3 lines on all phone sizes. |
| F-A2 | Answer slots [06] | One slot per letter; filled, empty, active and hint-revealed states. | Words of 3–10 letters fit in one row without overlap. |
| F-A3 | Letter dock [06] | 12 tiles (2×6): the answer's letters + distractors. | Every answer can always be spelled from the dock. |
| F-A4 | Place / return letters | Tap tile → next empty slot; tap filled slot → letter returns to dock. | No lost or duplicated letters after any tap sequence. |
| F-A5 | Erase | Clears the last placed (non-hint) letter. | Hint letters are never erased. |
| F-A6 | Shuffle | Re-orders dock tiles with an animation. | Same letters before and after. |
| F-A7 | Check answer | Auto-check when all slots are full (Check button as backup). | Correct → solved flow; wrong → shake + "try again", slots kept. |
| F-A8 | Word solved [08] | Star-lit celebration, full word, word fact, rewards, Next. | Reward applied once only, even on app kill mid-animation. |
| F-A9 | Streak | Consecutive no-hint solves raise a bonus multiplier (max ×3). | Using any hint resets streak; shown on Solved screen. |
| F-A10 | Resume word | Leaving and returning keeps placed letters and used hints. | Survives app restart. |

## B. Hints & economy (no real money — D4, D5, D6)

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-B1 | Sparks currency | Earned-only currency (solving, streaks, rank-ups, daily gift, achievements), shown in top bars, taps → Rewards shop. | Never negative; persists; no way to buy with money. |
| F-B2 | Hints sheet [07] | Bottom sheet: free hints left today, hint types, spark price after free ones are used. | Shows "X of 5 free left" and live spark balance. |
| F-B3 | Reveal a letter | Places one correct letter/tile (blue). | Uses a free hint first, else sparks. |
| F-B4 | Clear wrong letters | Removes dock tiles not in the answer. | Once per word; uses a free hint first, else sparks. |
| F-B5 | Solve word | Fills the whole word, no star / no streak. | Costs 2 free hints or sparks; counts as solved. |
| F-B6 | Daily free hints | **5 free hints per day**, refill at local midnight; counter on Hints button. | Refill correct across midnight, app kill, clock change (no double refill). |
| F-B7 | Out of hints [10] | When free hints are used and sparks are too few: show refill countdown, spark price, "solve more words to earn sparks", daily gift link. | Never mentions money, ads or videos. |
| F-B8 | Rewards table | Solve +25, streak ×1–×3, rank up +300, gift 20–200, achievements +50–200; hint prices in sparks. | All values in one config asset. |
| F-B9 | Rewards shop [11] | Spend sparks on: extra hints (single & bundles), background scenes, Lumi accessories (optional). | Purchase is instant, offline, saved; balance updates with coin animation. |

## C. Progression

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-C1 | Ranks | 8 ranks × 60 words: Spark, Ember, Lantern, Beacon, Comet, Nova, Aurora, Galaxy. | Rank derived from solved count; never lost. |
| F-C2 | Star map [05] | Vertical constellation path; done / current / locked nodes; auto-scroll to current. | Smooth scroll with 480+ nodes (pooled). |
| F-C3 | Replay solved words | Tap a solved node to view/replay (no rewards). | Rewards not granted twice. |
| F-C4 | Rank up [09] | Constellation complete, new rank, rewards, share. | Triggers exactly once per rank. |
| F-C5 | Difficulty curve | Word length & clue difficulty rise per rank. | Content sheet tags each word with rank. |
| F-C6 | End of content | Message after the final word + "more coming". | No crash/blank after last word. |

## D. Onboarding & menus

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-D1 | Splash / loading [01] | Logo, progress bar while word packs and save load. | < 3 s on mid-range phone. |
| F-D2 | Language select [02] | First launch: English, Français, Español, ភាសាខ្មែរ (Khmer). | Choice saved; changeable in Settings. |
| F-D3 | Tutorial [03] | 3 guided tips with Lumi on the first word; skippable. | Shown once; replayable from Settings. |
| F-D4 | Home [04] | Rank card, Play, Star map, Daily gift (badge), Trophies, Shop, Settings. | All buttons route correctly. |
| F-D5 | Pause [15] | Resume, Settings, Quit to map; music/sound quick toggles. | Android back button opens it in-game. |
| F-D6 | Back navigation | Android back / swipe closes popups, then screens, then asks to exit on Home. | Never exits the app unexpectedly. |

## E. Themes & live backgrounds

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-E1 | Theme system | 3 themes, **all free**: Night Sky, Daybreak, Aurora (colour tokens). | Every UI element uses tokens, none hard-coded. |
| F-E2 | Theme switch [13][18] | Settings picker; applies instantly with ~0.5 s colour fade. | No reload; choice persists. |
| F-E3 | Live backgrounds [18] | 5 scenes: Twinkle, Drift, Aurora, Comets, Letters. | 60 fps on target low-end device. |
| F-E4 | New scene per screen | Random scene on each screen open, never same twice in a row, cross-fade ~0.8 s. | Verified across 20 screen opens. |
| F-E5 | Theme-aware scenes | Scenes take colours from the active theme. | All 15 combinations look correct. |
| F-E6 | Live background toggle | Off = static gradient; also honours battery saver. | Toggle persists. |

## F. Meta & retention

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-F1 | Daily gift [12] | 7-day ladder of sparks (+ bonus hints on day 5 and 7), claim, countdown. | Device-time cheat guard (monotonic clock + last-claim check); missed day resets to day 1. |
| F-F2 | Achievements [14] | In-game list with progress bars and spark rewards (First light, On a roll, Night owl, Galaxy brain…). | Unlocks fire once; reward granted once. |
| F-F3 | Personal stats [14] | Replaces online leaderboard (D10): words solved, best streak, days played, hints used, per-language progress. | Accurate after restart. |
| F-F4 | Local notifications | Daily reminder & gift-ready ping (opt-in). | Respects OS permission and Settings toggle. |
| F-F5 | Share | Share rank / solved word as image + link. | Uses native share sheet. |

## G. Settings & system screens

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-G1 | Settings [13] | Theme, music, SFX, vibration, live background, daily reminder, language, text size, how to play, reset progress, credits, privacy. | All toggles persist and apply live. |
| F-G2 | ~~No internet [16]~~ | **Not needed** — the game is fully offline (D10). Screen kept only if online services are added later. | — |
| F-G3 | Credits [17] | Team, fonts, licences, engine. | Licences complete. |
| F-G4 | Privacy | Privacy policy (states: no data collected, no ads, offline). | Policy URL in Settings, Credits and Play listing. |
| F-G5 | Confirm dialogs | Reusable yes/no dialog. | Used for quit, reset progress, purchases. |

## H. Content & data

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-H1 | Word data model | `{id, clue, answer, tiles[], rank, lang, fact}` — `tiles` = letters (EN/FR/ES) or syllable clusters (Khmer). | Validated on import. |
| F-H2 | Word packs | ScriptableObject packs per language & rank, imported from CSV/JSON. | One-click import tool in Editor. |
| F-H3 | Content validator | Checks length 3–10, allowed letters, duplicates, banned words, missing clue. | Runs in CI / Editor menu. |
| F-H4 | Distractor generator | Picks distractor letters (or Khmer clusters) by frequency per language, avoiding alternative answers. | No second valid word obvious from the dock (spot-check). |
| F-H5 | Original content | 480 words × 4 languages (EN, FR, ES, KM) written/licensed by us. **No reuse of reference data.** |
| F-H6 | Khmer tiles | Khmer answers split into syllable/cluster tiles (D7); answers 2–5 tiles; dock 8–10 cluster tiles. | Every Khmer cluster renders correctly in TMP (shaping), never broken apart. | Source & licence recorded per pack. |

## I. Audio, animation & feel

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-I1 | Music | Calm loop per theme (or one track), fades between scenes. | Toggle in Settings. |
| F-I2 | SFX | Tap, place, erase, wrong, solved, rank up, coin, button. | Volume balanced; toggle in Settings. |
| F-I3 | Haptics | Light taps, success, error. | Toggle in Settings. |
| F-I4 | Lumi the owl | Idle, blink, happy, thinking, sad poses/animations. | Appears on splash, tutorial, popups, solved. |
| F-I5 | UI motion | Screen transitions, button press, tile pop, slot shake, coin fly. | Consistent durations/easing. |

## J. Monetisation — **removed (D4)**

Free game: no ads, no in-app purchases, no Remove Ads, no rewarded video, no receipt validation, no ad consent.
Sparks are earned only and spent in the Rewards shop (F-B9).

## K. Data & services (offline — D10)

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-K1 | Local save | JSON in persistentDataPath, versioned, corruption-safe (write temp → swap, keep backup). | Survives crash during save. |
| F-K2 | Android Auto Backup | Use Android's built-in backup of app data so a reinstall/new phone can restore progress (no SDK). | Restore tested on a second device. |
| F-K3 | Reset progress | Settings option with confirm dialog. | Clears save fully. |
| F-K4 | Local debug log | Errors written to a local log file (no upload) for testers to share. | Log rotates; < 1 MB. |
| F-K5 | Online services | Cloud save, Play Games, analytics, crash reporting — **skipped for now**, revisit before beta. | Decision recorded. |

## L. Localisation & accessibility

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-L1 | UI localisation | All UI strings in string tables (EN, FR, ES, KM). | No hard-coded strings. |
| F-L2 | Font coverage | Latin fonts cover é, ñ, ç…; Khmer font (e.g. Noto Sans Khmer / Kantumruy Pro) with correct shaping. | Every word in every pack renders correctly. |
| F-L3 | Accessibility | Contrast ≥ 4.5:1 in all themes, 44 px+ touch targets, text size option, reduced motion. | Checked on all screens & themes. |
| F-L4 | Safe area | Notches/cut-outs and gesture bars handled. | Tested on tall & short phones and tablets. |

## M. Platform & release (Android only — D8)

| ID | Feature | Description | Done when |
|---|---|---|---|
| F-M1 | Android build | `com.ftsdm14.lumi`, portrait, IL2CPP, ARM64, AAB, target API per Play policy, no INTERNET permission. | Passes Play pre-launch report. |
| F-M2 | ~~iOS build~~ | **Removed (D8).** | — |
| F-M3 | Performance | 60 fps, < 150 MB RAM, fast cold start, small download. | Profiled on low-end device. |
| F-M4 | Store presence | Icon, feature graphic, screenshots per theme, short video, description in EN/FR/ES/KM. | Approved listing. |
| F-M5 | Legal | Privacy policy, Data safety form ("no data collected"), content rating. | Published. |
