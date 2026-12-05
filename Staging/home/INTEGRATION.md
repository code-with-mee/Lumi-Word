# Home [04] + Pause [15] — integration

Everything here compiles against the current code plus the lead's `Lumi.Gameplay.Ranks`
(`Name`, `RankOfIndex`, `FirstIndexOfRank`, `Count`), `GameBootstrap.StarMapScene` and `GameLaunch.Next()`, which are already in Assets.
No RankNames.cs (the lead's `Ranks` replaces it). No image assets: the owl and icons are drawn with Painter2D.

## 1. Move files

| Staging/home/ | Destination | Action |
|---|---|---|
| `HomeScreen.uxml` | `Assets/_Project/UI/HomeScreen.uxml` | replace (keep the existing .meta) |
| `HomeScreen.cs` | `Assets/_Project/Scripts/UI/HomeScreen.cs` | replace (keep the existing .meta) |
| `LumiOwl.cs` | `Assets/_Project/Scripts/UI/LumiOwl.cs` | new |
| `LumiIcon.cs` | `Assets/_Project/Scripts/UI/LumiIcon.cs` | new (stroke icons: gear, play, plus, star map, gift, trophy, bag, music, sound) |
| `PauseController.cs` | `Assets/_Project/Scripts/UI/PauseController.cs` | new |
| `Home.uss` | append to the end of `Assets/_Project/UI/Lumi.uss` | append |
| `PauseOverlay.uxml.fragment` | paste into `Assets/_Project/UI/GameScreen.uxml` | paste (step 3) |

Optional cleanup in Lumi.uss: the old `/* Home */` block (`.home-title`, `.home-title-accent`, `.home-sub`, `.lang-row`, `.lang-btn*`)
is no longer used by any UXML.

`LumiOwl` and `LumiIcon` are `[UxmlElement] partial` classes, so they can also be placed in UXML / UI Builder as
`<Lumi.UI.LumiOwl />` and `<Lumi.UI.LumiIcon shape="Gear" />`. The staged UXML does not rely on that: they are added from code.

## 2. Main scene

Nothing to change: the Main scene's UIDocument keeps `HomeScreen.uxml` + the `HomeScreen` component.
Make sure the scene named `StarMap` is in Build Settings once it exists (Star map button calls
`ScreenTransition.Go(root, GameBootstrap.StarMapScene)`; until the scene is in Build Settings it shows a "Star map · coming soon"
toast instead, guarded by `Application.CanStreamedLevelBeLoaded`). Heads-up: `ScreenTransition.Go` adds `screen-exit` before
checking `LoadSceneAsync` for null, so a Go to a missing scene leaves the page faded out; you may want to reset
`screen-exit` / `pickingMode` in that `op == null` branch.

Home behaviour: Settings -> Settings scene; Play -> `GameLaunch.Next()` then Game scene; Star map -> StarMap scene;
Daily gift / Trophies / Shop / sparks pill -> "X · coming soon" toast; Android back / Escape -> confirm exit dialog
(Back again or tapping outside closes it; "Exit game" saves and quits, stops Play Mode in the Editor). Gift red dot
(`gift-dot`) is hidden until the Daily gift exists: call `_giftDot.Show(claimable)` in `Refresh()` then.
When the pack is finished, Play reads "More coming" and shows a toast instead of opening the Game.

## 3. GameScreen.uxml

Paste the whole content of `PauseOverlay.uxml.fragment` inside `<ui:VisualElement name="root" ...>`, after the
`done` overlay (so it is the last child and draws on top), i.e. just before the closing `</ui:VisualElement>` of root.

## 4. GameScreen.cs (exact edits)

a) Field (next to the other fields):

```csharp
PauseController _pause;
```

b) In `OnEnable()`, after `_noHintsBuy = _root.Need<Button>("nohints-buy");` add:

```csharp
_pause = new PauseController(_root,
    onQuit: GoBack,
    onSettings: () => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.SettingsScene));
```

c) Replace

```csharp
_root.Need<Button>("pause").clicked += GoBack;
```

with

```csharp
_root.Need<Button>("pause").clicked += OpenPause;
```

d) Add this method (e.g. above `OnBack`):

```csharp
void OpenPause()
{
    if (_solved.IsOpen() || _done.IsOpen()) return;          // nothing to pause on those overlays
    if (_noHints.IsOpen()) _noHints.Close();
    if (_sheet.IsOpen()) CloseHintSheet();
    _pause.Open(_progress.Progress.solved + 1);              // "Your letters on word N are saved."
}
```

e) Replace `OnBack()` (SCREENS.md #06: Back -> Pause; #15: Back while paused -> Resume):

```csharp
void OnBack()
{
    if (_pause.IsOpen) _pause.Close();
    else if (_noHints.IsOpen()) _noHints.Close();
    else if (_sheet.IsOpen()) CloseHintSheet();
    else if (_solved.IsOpen()) NextWord();
    else if (_done.IsOpen()) GoBack();
    else OpenPause();
}
```

f) In `Update()`, right after `BackButton.Poll(OnBack);` add (stops typing letters behind the popup):

```csharp
if (_pause.IsOpen) return;
```

g) App going to background also opens Pause (SCREENS.md #15). Add:

```csharp
void OnApplicationPause(bool paused)
{
    if (paused && _pause != null && _session != null) OpenPause();
}
```

The current word is already saved on every change (`OnChanged` -> `_save.Save()`), so Quit / Settings lose nothing.

## 5. Notes / follow-ups for the lead

- **Settings return:** `SettingsScreen.GoBack()` always goes to Main. From Pause that lands on Home (word progress is kept,
  Play resumes it). If you want Settings -> back to Game, add e.g. `public static string ReturnScene = GameBootstrap.MainScene;`
  to SettingsScreen, set it to `GameBootstrap.GameScene` in the `onSettings` lambda above, and use it in `GoBack()`.
- **Quit target:** the mockup says "Quit to star map"; per the brief the button reads "Quit to home" and calls `onQuit`
  (`GoBack` = Main). When StarMap is ready, change the button text in the fragment and pass
  `() => ScreenTransition.Go(root, GameBootstrap.StarMapScene, back: true)` as `onQuit`.
- **Audio:** the Music / Sound toggles only flip `PlayerData.settings.music` / `.sfx` and save. `PauseController.SettingsChanged`
  (and `Resumed`) events are there for the future audio manager.
- **Themes:** all new styles use the theme variables; the owl reads `--owl-body/--owl-face/--owl-eye/--owl-beak` from
  `.hp-owl` (mapped to `--accent2/--text/--bg/--accent`), icons use the inherited `color` of their host element.
  The Pause card is the inverse (light card on dark: `--text` background, `--bg` text) as in the mockup; the toggle greys
  (#E2E4EE, #4A5170, #6B7290) and the quit red (#B23A1E) are literal mockup colours and may need theme variables for Daybreak.
- **Motion:** Home rows enter with `UiUtil.Stagger(home-stack, "hp-enter", 70ms)`, then the four grid tiles, then the rank bar
  fills (0.9 s ease-out). The entrance animates `top`/`opacity` so it never fights the button press `scale`/`translate`.
  Popups reuse `.overlay` / `.open` (fade + scale-in). Owl: 3 s bob, slight tilt, random blink (sometimes double), eye glances;
  tapping the owl makes it blink.
