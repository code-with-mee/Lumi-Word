# Audio, haptics, Settings [13] completion, Credits [17] — integration (Phases 8–9)

Features: F-I1 music, F-I2 SFX, F-I3 haptics, F-G1 Settings, F-G3 Credits, F-G4 privacy.
There are no audio assets: every sound and the music loop are original and generated at start-up (`SoundSynth`).
Test-compiled with Mono csc (C# 9) against the 6000.6.10f1 UnityEngine modules + the current project sources
(Editor and `UNITY_ANDROID` defines): 0 errors, 0 warnings in the staged files. Pure tests (TextScale, CuePlanner,
SoundSynth: 15) passed outside Unity. The SaveService tests need Unity's JsonUtility, so they only run in the Test Runner.

## 1. File destinations

| Staging file | Destination | Notes |
|---|---|---|
| `Scripts/Core/SettingsAccessibility.cs` | `Assets/_Project/Scripts/Core/SettingsAccessibility.cs` | partial `Settings` + `reducedMotion` (default false) |
| `Scripts/Gameplay/SoundSynth.cs` | `Assets/_Project/Scripts/Gameplay/SoundSynth.cs` | pure synth (cues + 20 s loop) |
| `Scripts/Gameplay/CuePlanner.cs` | `Assets/_Project/Scripts/Gameplay/CuePlanner.cs` | dedupe / delays / sparks→coin / haptic mapping |
| `Scripts/Gameplay/TextScaleRules.cs` | `Assets/_Project/Scripts/Gameplay/TextScaleRules.cs` | Small/Normal/Large ↔ 0.9/1/1.15 ↔ text-s/m/l |
| `Scripts/UI/AudioService.cs` | `Assets/_Project/Scripts/UI/AudioService.cs` | persistent audio object |
| `Scripts/UI/Haptics.cs` | `Assets/_Project/Scripts/UI/Haptics.cs` | |
| `Scripts/UI/TextScale.cs` | `Assets/_Project/Scripts/UI/TextScale.cs` | `TextScale`, `ReducedMotion`, `DisplayPrefs` |
| `Scripts/UI/PrivacyPopup.cs` | `Assets/_Project/Scripts/UI/PrivacyPopup.cs` | |
| `Scripts/UI/SettingsScreen.cs` | **replace** `Assets/_Project/Scripts/UI/SettingsScreen.cs` | keep the existing .meta (same GUID → Settings scene keeps working) |
| `Scripts/UI/CreditsScreen.cs` | `Assets/_Project/Scripts/UI/CreditsScreen.cs` | |
| `UI/SettingsScreen.uxml` | **replace** `Assets/_Project/UI/SettingsScreen.uxml` | keep the existing .meta |
| `UI/CreditsScreen.uxml` | `Assets/_Project/UI/CreditsScreen.uxml` | |
| `UI/SettingsCredits.uss` | `Assets/_Project/UI/SettingsCredits.uss` | 3rd `<Style>` line in the two UXMLs above |
| `UI/Accessibility.uss` | **append to the end of** `Assets/_Project/UI/Lumi.uss` | text-s/m/l + reduce-motion for every screen |
| `Resources/Licences/OFL.txt` | `Assets/_Project/Resources/Licences/OFL.txt` | full SIL OFL 1.1 text + all 3 font copyright lines (Credits "Read the font licence") |
| `Tests/EditMode/AudioSettingsTests.cs` | `Assets/_Project/Tests/EditMode/AudioSettingsTests.cs` | |

No asmdef changes (Gameplay files use only Core; UI files use Core/Data/Gameplay).

## 2. Scene to add

- **Credits** scene, built like the others: UIDocument with `CreditsScreen.uxml` + LumiPanelSettings, MonoBehaviour
  `Lumi.UI.CreditsScreen`. Add to Build Settings. Name must be exactly `Credits` (`SettingsScreen.CreditsScene`).
  (Optional: add `public const string CreditsScene = "Credits";` to GameBootstrap and point `SettingsScreen.CreditsScene` at it.)
- Settings scene: no change needed (same component, new UXML).

## 3. Code lines to add to existing files

**GameBootstrap.EnsureBooted()** — last line (after `Services.Register<ITimeProvider>(...)`):
```csharp
AudioService.Ensure();
```
(Idempotent; DontDestroyOnLoad. If the early `return` path matters to you, calling it before the `if` also works:
the service reads settings live, so registering SaveService later is fine.)

**Every screen's OnEnable** (Home, Game, StarMap, Shop, Trophies, and the Splash in `GameBootstrap.Start`), next to
`ThemeService.Apply(lumiRoot)`:
```csharp
DisplayPrefs.Apply(lumiRoot);              // = TextScale.Apply + ReducedMotion.Apply on .lumi-root
AudioService.HookButtons(rootVisualElement); // "tap" on every Button click (tiles/slots and ".no-tap" buttons are skipped)
```
Settings and Credits already do both.

**GameScreen** (optional, more cues — the sounds exist already):
- Erase button and returning a slot tile: `EventBus.Publish(new UiCueEvent("erase"));` and add class `no-tap` to the `erase` button.
- Shuffle button: `EventBus.Publish(new UiCueEvent("shuffle"));` and add class `no-tap` to the `shuffle` button.
- Popups (hint sheet, pause, solved card): `UiCueEvent("open")` / `UiCueEvent("close")` where they open/close
  (don't put it inside `UiUtil.Open`, which also runs for toasts).
- Already wired, nothing to do: `place`, `wrong` (+WrongAnswerEvent, deduped), `solved` (+WordSolvedEvent, deduped),
  RankUpEvent → `rankup` (0.85 s later), sparks increase → `coin` (0.5 s later), HintUsedEvent → `hint`/`erase`.

**PauseController**: nothing required — AudioService re-reads music/sfx 4×/s. Optional instant apply:
`pause.SettingsChanged += _ => AudioService.Refresh();`

**Reduced motion in code animations** (optional but recommended; the USS class handles all USS transitions):
- `ScreenTransition.PlayEnter`: `if (ReducedMotion.On) { page.style.opacity = StyleKeyword.Null; page.style.translate = StyleKeyword.Null; return; }` before registering the animation.
- `UiUtil.Shake` / `UiUtil.Stagger`: return early (Stagger: skip adding the class) when `ReducedMotion.On`.
- `LiveBackground`: consider a slower drift or static frame when `ReducedMotion.On`; `LumiOwl.animate = !ReducedMotion.On`.

## 4. How things work

- **AudioService** (`[Lumi Audio]` object): 11 SFX clips synthesised in Awake (~0.1 s), music generated on a worker thread
  (`Task.Run`, ~0.7 s on the Mac) then set on a looping source; 4 pooled AudioSources for SFX. Music fades in/out over
  1.4 s on toggle; SFX stop at once when turned off. Volumes: SFX 0.85 (each cue pre-normalised), music 0.32.
  UI Toolkit scenes have no camera, so the service adds its own AudioListener and disables it if a scene brings one.
  API: `AudioService.Ensure()`, `Refresh()`, `Play("cue")`, `HookButtons(root)`.
- **Haptics**: `Haptics.Light()/Error()/Success()`; Android device builds only (Vibrator service patterns, fallback
  `Handheld.Vibrate` for Error/Success; Light never uses the long fallback). Respects `settings.vibration`.
  Called by AudioService for `place` (Light), `wrong` (Error), `solved` (Success), independent of the SFX toggle.
  Unity adds `android.permission.VIBRATE` because of the `Handheld.Vibrate` reference (no internet permission involved).
- **Settings**: Theme picker, Music, Sound effects, Vibration, Live background, New background scene, Daily reminder
  (saved only — notifications come later), Language list, How to play (`flags.tutorialDone = false` + toast),
  Text size (segmented Small/Normal/Large, applied live to the Settings root), Reduced motion (live), Reset progress
  (ConfirmDialog; afterwards every toggle re-renders and audio refreshes), Credits → Credits scene, Privacy policy popup,
  version label (`Application.version`). Toasts, `ReturnScene` and Android back (privacy → confirm → back) kept.
  Sections enter staggered (`st-enter`), skipped when reduced motion is on.
- **Credits**: owl (LumiOwl), title, version, "[Studio name]" + role placeholders "[Name]" (owner fills in later),
  word lists line, fonts with exact copyright lines + SIL OFL 1.1 + full licence popup, "Made with Unity",
  privacy policy, Back to playing (goes to `SettingsScreen.ReturnScene`, i.e. Game if Settings was opened from Pause,
  else Home). Back → Settings.
- **Text size** affects the root font-size and reading text (clue, fact, settings rows, help text, toast, buttons,
  hint sheet rows, tutorial, dialogs, rank-next line, credits). Tiles, slots, titles, icons keep their size. To scale
  another class, add `.text-s .x {}` / `.text-l .x {}` lines in the Lumi.uss block (×0.9 / ×1.15).

## 5. Verification list

1. Compile: no errors/warnings. Test Runner: `AudioSettingsTests` (TextScaleRules, SettingsPersistence, CuePlanner, SoundSynth) all green, existing tests still green.
2. Press Play on Boot: music fades in after ~1 s; one `[Lumi Audio]` object under DontDestroyOnLoad; no "no audio listener" warning; moving between scenes never restarts the music.
3. Tap any button on Home/Settings: soft tap. Tap a dock tile: wooden pluck (no extra tap).
4. Wrong answer: one low buzz (not two). Solve: one arpeggio, then the coin sparkle; finishing a rank adds the chime after.
5. Settings → Music off: music fades out; on: fades back in from where it stopped. Sound effects off: silence; on: plays a pluck.
6. Pause quick toggles change audio within 0.25 s without opening Settings.
7. Vibration toggle saves (Android device: wrong/solved buzz; Editor: no-op, no errors).
8. Text size Large: Settings text grows at once; reopen Home/Game (after adding `DisplayPrefs.Apply`) → larger clue/fact text; value survives restart.
9. Reduced motion on: Settings sections no longer slide in; popups/toasts snap; survives restart.
10. How to play → toast; next word shows the tutorial.
11. Credits row → Credits scene slides in; "Read the font licence" shows the OFL text (scrolls); Privacy popup; back (button and Escape) → Settings; Back to playing → Home (or Game when Settings came from Pause).
12. Privacy policy row → popup; Escape closes the popup first, then a second Escape leaves Settings.
13. Reset progress → all toggles return to defaults on screen (music back on), languages show 0 solved.
14. All three themes: switches, segmented control, credits cards use theme colours (check Daybreak contrast).

## 6. Notes for the lead / owner

- Credits placeholders: `[Studio name]` and the five `[Name]` roles in `CreditsScreen.uxml` — owner decides.
- Privacy text lives in `PrivacyPopup.Points` (also reusable for the Play listing / a policy URL later, F-G4).
- Daily reminder is stored in `settings.reminder` only; the notification feature should read it.
- Preview WAVs of every cue and the loop (for listening, not for the project):
  `/private/tmp/claude-501/s/737302177653/scratchpad/audiocheck/wav/`
