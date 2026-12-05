# Lumi Words — Decision Log

Decisions made by the project owner. Docs (PLAN, FEATURES, SCREENS, TECH_SPEC, CHECKLIST) follow these.

| # | Date | Topic | Decision | Effect on the plan |
|---|---|---|---|---|
| D1 | 2026-12-05 | Game name | **Lumi Words** | Title, logo, store name. Trademark/store-name check still to do. |
| D2 | 2026-12-05 | Bundle ID | **`com.ftsdm14.lumi`** | Android package name. Never change after the first Play upload. |
| D3 | 2026-12-05 | Launch languages | **English, French, Spanish, Khmer** | 4 word packs × 480 words; UI in 4 languages; Khmer fonts. |
| D4 | 2026-12-05 | Money | **Free, no ads, no in-app purchases** | No ad SDK, no IAP, no Remove Ads, no rewarded videos, no consent/ATT flow. |
| D5 | 2026-12-05 | Hints | **5 free hints per day**, refill daily at local midnight; **extra hints bought with earned sparks** | Hint costs in sparks apply only after the 5 free ones are used. |
| D6 | 2026-12-05 | Shop | **Rewards shop**: spend earned sparks (extra hints, hint bundles, background scenes) | Screen 11 becomes the Rewards shop; no real money anywhere. |
| D7 | 2026-12-05 | Khmer tiles | **Syllable / cluster tiles** (e.g. ក្រុម as one tile) | Khmer answers are 2–5 tiles; separate tokeniser and validator. |
| D8 | 2026-12-05 | Platforms | **Android only** | All iOS tasks removed. |
| D9 | 2026-12-05 | Themes | **All 3 themes free** (Night Sky, Daybreak, Aurora) | No theme unlocks in the shop. |
| D10 | 2026-12-05 | Online services | **Skipped for now** (no cloud save, Play Games leaderboard, analytics or crash reporting at launch) | Game is fully offline; no INTERNET permission needed. Revisit before beta. |
| D11 | 2026-12-05 | Source control | **Local git only** (no remote) | git + LFS on this Mac; make regular backups of the folder. |
| D12 | 2026-12-05 | Priority | **Finish playable gameplay in the Unity Editor first; no Android builds yet** | Work order: setup → architecture → words → gameplay → hints → progression, all tested in the Editor (Game view / Device Simulator, portrait 1080×1920). Android build, keystore and device tests move to Phase 15. |
| D13 | 2026-12-05 | UI system | **UI Toolkit** (UXML/USS) with the **Advanced text generator** | Needed for Khmer shaping; themes as USS variables; replaces uGUI/TMP in the plan. |
| D14 | 2026-12-05 | Git LFS | **Skipped for now** | Plain local git; add LFS when art/audio grows. |
| D15 | 2026-12-05 | Fonts | **Baloo 2, Nunito, Noto Sans Khmer** (SIL OFL) from google/fonts | Stored in Assets/_Project/Fonts with OFL licence files. |
| D16 | 2026-12-05 | Default language | **English by default; other languages are switched only in Settings** | No language screen on first launch: Boot → Home in English. Screen [02] becomes the Language section of Settings [13]. |
| D17 | 2026-12-05 | Editor demo | **Unlimited free hints while playing in the Unity Editor** | `GameConfig.unlimitedHintsInEditor` (on). Builds always use 5/day + sparks. |
| D18 | 2026-12-05 | Accents | **FR/ES answers drop accents (crossword rule); Spanish keeps Ñ** | Clues keep normal accents; dock decoys never show accented letters. |
| D19 | 2026-12-05 | Motion | **Smooth UI animation and screen-to-screen transitions everywhere** | Page fade+slide between scenes (0.2 s out / 0.32 s in), popups scale-in, sheet slide-up, tile pop, slot pop, solve wave. |
| D20 | 2026-12-05 | Hint prices | **Cheap**: Reveal 30 · Clear wrong 45 · Solve 100 · buy 1 extra hint 30 sparks | Solve reward stays +25 (×1–×3 streak). Values in GameConfig. |
| D21 | 2026-12-05 | Visual style | **Clean, professional, tactile**: raised 3D buttons (gloss face, light top rim, darker lip, soft drop shadow), cream letter keys, recessed answer wells, refined palettes for all 3 themes, real Bold/ExtraBold fonts | `UI/Polish.uss` loads last on every screen. Press = sink into the lip in 0.07 s; release = spring back (ease-out-back 0.34 s). Pages enter with fade + slide + 0.96→1 scale (0.42 s). Reduced motion turns it all off. |
| D22 | 2026-12-05 | Music | **"Starlit lullaby"**: original 48 s procedural loop (80 BPM, F major): warm pad, soft bass, harp arpeggio, celesta melody, sparkles, light reverb | Still no audio files (SoundSynth.MusicLoop). Calm enough for thinking; fades in when ready. Preview: Docs/audio/starlit_lullaby_preview.wav (not in git). |
| D23 | 2026-12-05 | Default theme | **Daybreak (light) is the default** for new players; listed first in Settings | PlayerData.theme default, ThemeService fallback and every screen's starting class use Daybreak. Night Sky and Aurora stay free in Settings. |
| D24 | 2026-12-05 | Source control | **GitHub remote added** (replaces D11 local-only): https://github.com/code-with-mee/Lumi-Word | Push `main` there. `Reference/` (third-party APK) and `*.apk` stay gitignored and are never pushed. |

## Open decisions
| Topic | Needed by |
|---|---|
| Studio / developer name shown on Google Play | Phase 15 |
| Mockup sign-off & requested changes | Phase 0 |
| Background scene & hint bundle prices in the Rewards shop | Phase 8 |
| Revisit online services (crash reporting strongly suggested) | Before beta (Phase 14) |
| Who writes / reviews word lists for each language (esp. Khmer) | Phase 10 |
