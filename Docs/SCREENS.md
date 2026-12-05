# Lumi Words — Screen Specifications

All screens are **portrait**, designed at 390 × 844 pt (mockup) = 1080 × 1920 px reference.
Every screen: themed colours (3 themes), live background behind UI (new scene on open), safe-area layout,
Android back behaviour defined. Follows [DECISIONS.md](DECISIONS.md): free/offline game, no ads or purchases, EN/FR/ES/KM. Mockups: https://claude.ai/artifact/N3A39uc6rczH2p7Tzh9A95

Legend — **Type**: Screen (full) / Popup (modal over a screen) / Sheet (bottom sheet).
**Back**: what the Android back button / gesture does.

---

## 01 Splash / Loading
- **Type:** Screen (Boot scene) · **Features:** F-D1
- **Elements:** Lumi logo (animated blink), title, tagline, progress bar + "Loading word packs… %", version text
- **Logic:** load config → save → word pack for language → go to 02 (first launch) or 04
- **States:** loading · error (retry button if packs fail to load)
- **Back:** ignored
- **Exit:** → 04 Home (English by default, D16)

## 02 Language Select (inside Settings — D16)
- **Type:** Section of Settings [13] · **Features:** F-D2
- **D16:** the game starts in **English**; there is no language screen on first launch. Players switch language in Settings → Language.
- **Elements:** Lumi, heading, explanation, language cards English / Français / Español / ភាសាខ្មែរ with word counts, Continue button
- **States:** one selected (default = device language if supported, else EN)
- **Back:** exits app (first launch) / returns to Settings (when opened from Settings)
- **Exit:** Continue → 03 (first launch) or back to Settings

## 03 Tutorial
- **Type:** Screen overlay on first word · **Features:** F-D3
- **Steps:** 1 read the clue → 2 tap letters (highlight correct tile) → 3 hints & sparks (point at Hints button)
- **Elements:** dimmed game, highlighted target, Lumi speech bubble, step dots, Next / Skip
- **States:** step 1–3 · completed (flag saved)
- **Back:** Skip (asks nothing)
- **Exit:** finish/skip → 06 with first real word (or 04)

## 04 Home
- **Type:** Screen · **Features:** F-D4
- **Elements:** Settings button, sparks pill (+ opens 11), Lumi, title, rank card (rank name, word X/60, progress bar, words to next rank), **Play word N** button, grid: Star map, Daily gift (red dot when claimable), Trophies, Shop
- **States:** normal · gift available (badge) · all content finished (Play shows "More coming")
- **Back:** confirm exit dialog
- **Navigation:** Play → 06 · Star map → 05 · Gift → 12 · Trophies → 14 · Shop → 11 · Settings → 13

## 05 Star Map (level select)
- **Type:** Screen · **Features:** F-C2, F-C3
- **Elements:** back, title, sparks, scrollable vertical constellation path; nodes: solved (filled), current (glow ring, tap to play), locked (outline); rank labels between sections; locked rank gate; bottom bar with rank progress + Play
- **Logic:** auto-scroll to current node on open; pooled nodes; tap solved node → replay (no rewards)
- **Back:** → 04

## 06 Gameplay
- **Type:** Screen (Game scene) · **Features:** F-A1…F-A10, F-B1
- **Top bar:** Pause (→ 15), "Word N" + rank name, sparks pill (→ 11)
- **Clue card:** "CLUE · N LETTERS" tag, clue text (1–3 lines), Lumi peeking
- **Answer slots:** N slots; states empty / active (outline) / filled / hint (accent 2, locked)
- **Hint note:** "Blue letters were revealed by a hint" (only when a hint was used)
- **Letter dock:** 12 tiles 2×6; used tiles dimmed
- **Action bar:** Hints (→ 07, badge "X left today"), Erase, Shuffle, Check
- **Khmer:** slots and dock use syllable/cluster tiles (2–5 slots, 8–10 dock tiles)
- **Feedback:** correct → 08 · wrong → slots shake, haptic error, "Not quite" toast
- **Back:** → 15 Pause

## 07 Hints
- **Type:** Sheet over 06 · **Features:** F-B2…F-B6
- **Elements:** handle, "Need a hand?", **free hints left today (X of 5)**, spark balance, rows: Reveal a letter, Clear wrong letters (disabled after use), Solve this word (2 hints) — each shows "Free" while free hints remain, else its spark price
- **Logic:** free hints used first; then sparks; if neither → 10
- **Back / tap outside / swipe down:** close

## 08 Word Solved
- **Type:** Screen/Popup over 06 · **Features:** F-A8, F-A9
- **Elements:** star burst animation, "Star lit!", subtitle (no hints / with hints), full word tiles, Did you know? fact, rewards (+sparks, streak ×N), Next word, Back to star map
- **Logic:** reward saved **before** animation; if the word completes a rank → 09 after this
- **Back:** = Next word

## 09 Rank Up
- **Type:** Screen · **Features:** F-C4, F-F5
- **Elements:** "CONSTELLATION COMPLETE", constellation drawing animation, "You are now a [Rank]", rank X of 8, rank ladder, reward tiles (+300 sparks, +3 letters, 60 new words), Claim & continue, Share my rank
- **Back:** = Claim & continue (rewards always granted)

## 10 Out of Hints
- **Type:** Popup · **Features:** F-B7
- **Elements:** thinking Lumi, close, title, "You've used today's 5 free hints", refill countdown, **Buy 1 hint for N sparks** (disabled if not affordable), "Solve more words to earn sparks", Check your daily gift (only if claimable)
- **Never** mentions money, ads or videos
- **Back:** close

## 11 Rewards Shop
- **Type:** Screen · **Features:** F-B9
- **Elements:** back, title, spark balance, Extra hints (1 / 5 / 10), Background scenes (unlock individual live scenes), optional Lumi accessories; every price in sparks
- **States:** can afford · can't afford (price dimmed, "earn X more") · owned · purchase success (coin fly)
- **Back:** → previous screen

## 12 Daily Gift
- **Type:** Screen/Popup · **Features:** F-F1
- **Elements:** close, gift illustration, title, explanation, 7-day grid (claimed / today / upcoming / day 7 big), Claim, next gift countdown
- **Rewards:** sparks each day; bonus free hints on day 5 and day 7
- **Logic:** device clock with cheat guard; missing a day resets to day 1
- **Back:** close (unclaimed gift stays available)

## 13 Settings
- **Type:** Screen · **Features:** F-G1, F-E2, F-E6
- **Sections:** Theme (Night Sky / Daybreak / Aurora — all free) · Sound & feel (Music, Sound effects, Vibration, Live background, Daily reminder) · Game (Language → 02, How to play → 03, Text size, Reset progress) · About (Credits → 17, Privacy policy, version)
- **Logic:** every toggle applies instantly and saves
- **Back:** → previous screen

## 14 Trophies (Achievements & My stats)
- **Type:** Screen · **Features:** F-F2, F-F3
- **Elements:** back, title, tabs Achievements / My stats; achievement rows (icon, name, description, progress bar, spark reward, DONE); stats (words solved, best streak, days played, hints used, progress per language)
- **States:** nothing unlocked yet · normal
- **Back:** → 04

## 15 Pause
- **Type:** Popup over 06 · **Features:** F-D5
- **Elements:** "Paused", saved-progress note, Resume, Settings, Quit to star map, Music & Sound quick toggles
- **Logic:** game timer (if any) paused; app going to background also opens Pause
- **Back:** Resume

## 16 No Internet — not needed
The game is fully offline (D10). Keep the mockup for later if online services are added.

## 17 Credits
- **Type:** Screen · **Features:** F-G3
- **Elements:** back, Lumi, title, studio, roles & names, font licences (SIL OFL), "Built with Unity", privacy policy link, Back to playing
- **Back:** → 13

## 18 Theme & Live Background (prototype)
- Mockup-only interactive demo of F-E1…F-E6: Home, Gameplay and Settings sharing one theme state; new background scene on every screen open.

---

## Shared components

| Component | Used on | Notes |
|---|---|---|
| Top bar (back / title / sparks) | 05, 11, 13, 14, 17 | Back 44 pt, sparks pill taps → 11 |
| Sparks pill | 04, 05, 06, 11 | Animates count changes (coin fly); taps → Rewards shop |
| Free-hints badge | 06, 07 | "X left today" on the Hints button |
| Primary button | all | Accent fill, 5 pt bottom shadow, press = shadow 0 + 2 pt down |
| Secondary button | all | Surface fill |
| Letter tile | 03, 06 | States: idle / pressed / used / highlighted (tutorial) |
| Answer slot | 03, 06, 08 | States: empty / active / filled / hint / solved |
| Toggle switch | 13, 15 | Accent when on |
| Popup frame | 07, 10, 12, 15 | Dim background 60 %, scale-in 0.2 s |
| Toast | 06 | "Not quite", "Copied", etc., 1.5 s |
| Confirm dialog | exit, quit, reset | Title, message, 2 buttons |

## Transitions & timing

| Transition | Duration / easing |
|---|---|
| Screen push / pop | 0.25 s slide + fade, ease-out cubic |
| Popup open / close | 0.2 s scale 0.9→1 + fade / 0.15 s |
| Sheet | 0.3 s slide up, ease-out back (small overshoot) |
| Theme change | 0.5 s colour tween on every themed element |
| Background scene change | 0.8 s cross-fade |
| Tile place | 0.12 s move + 0.1 s pop |
| Wrong answer shake | 0.35 s, 3 oscillations |
| Coin fly | 0.6 s, staggered 0.05 s |
