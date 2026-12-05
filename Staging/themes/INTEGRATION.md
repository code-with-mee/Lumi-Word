# Themes + live background: integration (F-E1 to F-E6)

Staged files: `Themes.uss`, `ThemeService.cs`, `LiveBackground.cs`.
Palettes come from mockup artboard 18 (ThemeLab), and so do the 5 scenes: Twinkle, Drift, Aurora, Comets, Letters.
The scripts were compile-checked offline (C# 9, `csc`) against the Unity 6000.6.10f1 UIElements/Core DLLs and `Scripts/Core/*.cs`. They compile with no errors. Unity has not run them yet.

## 1. Move the files

| Staging file | Goes to |
|---|---|
| `ThemeService.cs` | `Assets/_Project/Scripts/UI/ThemeService.cs` (asmdef Lumi.UI, no changes needed) |
| `LiveBackground.cs` | `Assets/_Project/Scripts/UI/LiveBackground.cs` |
| `Themes.uss` | `Assets/_Project/UI/Themes.uss` |

## 2. Load the USS after Lumi.uss

In **every** screen UXML (`HomeScreen.uxml`, `GameScreen.uxml`, `SettingsScreen.uxml`, and any new ones), add a second line right under the existing `<Style>`:

```xml
<Style src="project://database/Assets/_Project/UI/Lumi.uss" />
<Style src="project://database/Assets/_Project/UI/Themes.uss" />
```

You can also paste the whole of `Themes.uss` at the end of `Lumi.uss`. Either way it must come **after** Lumi.uss, because the per-theme hover and overlay overrides depend on that order.
The `theme-night-sky` class in the UXMLs can stay. `ThemeService.Apply` replaces it at runtime.

## 3. One-line calls in each screen's OnEnable

Add these right after `ScreenTransition.PlayEnter(...)`. `"root"` is the `.lumi-root` element, not the UIDocument root:

```csharp
ScreenTransition.PlayEnter(_root.Need<VisualElement>("root"));
ThemeService.Apply(_root.Need<VisualElement>("root"));        // F-E1: saved theme, live updates later
LiveBackground.AttachTo(_root.Need<VisualElement>("root"));   // F-E3/F-E4: new random scene, 0.8 s fade-in
```

Add them to `HomeScreen.cs`, `GameScreen.cs`, `SettingsScreen.cs`, and every future screen. Popups and overlays that live inside a screen need nothing.

## 4. Settings [13]: theme picker + live background toggle

UXML: add a theme section above LANGUAGE:

```xml
<ui:Label text="THEME" class="section-label" />
<ui:VisualElement name="theme-list" class="settings-card" />
```

Add a row for the live background in a "SOUND & FEEL" card. The `settings-row` and `check` styles already exist:

```xml
<ui:Button name="live-bg" class="settings-row">
    <ui:Label text="Live background" class="settings-row-title" picking-mode="Ignore" />
    <ui:VisualElement class="check" picking-mode="Ignore" />
</ui:Button>
```

SettingsScreen.cs, in OnEnable (after the calls in step 3):

```csharp
ThemeService.BuildPicker(_root.Need<VisualElement>("theme-list"), id =>
{
    UiUtil.Pop(_root.Q("theme-" + id));
    ShowToast("Theme: " + System.Array.Find(ThemeService.All, t => t.id == id).name);
});
var live = _root.Need<Button>("live-bg");
live.EnableInClassList("selected", ThemeService.LiveBackgroundOn);
live.clicked += () =>
{
    ThemeService.SetLiveBackground(!ThemeService.LiveBackgroundOn);
    live.EnableInClassList("selected", ThemeService.LiveBackgroundOn);
};
```

You can also add an optional "Shuffle background now" row: keep the result of `LiveBackground.AttachTo(...)` in a field and call `bg.Shuffle()`. It cross-fades to a different scene.

## 5. API summary

- `ThemeService.Current`: the saved id (`"night_sky"`, `"daybreak"` or `"aurora"`). Unknown ids fall back to night_sky.
- `ThemeService.Apply(root)`: sets the `theme-*` class with no fade and registers the root. The root unregisters itself on DetachFromPanel.
- `ThemeService.Set(id)`: saves `PlayerData.theme` through `SaveService`, adds `.theme-fade` to registered roots (0.5 s USS colour transition), swaps the class 34 ms later, then publishes `ThemeChangedEvent { id, previousId }`.
- `ThemeService.SetLiveBackground(bool)`: saves `Settings.liveBackground` and publishes `LiveBackgroundToggledEvent { on }`.
- `ThemeService.Palette(id)`: the scene colours used as a C# fallback. **Keep them in sync** with the `--bg-a/--bg-b/--star/--fx-a/--fx-b/--fx-alpha` tokens in Themes.uss.
- `LiveBackground.AttachTo(root)`: inserts the background at index 0 (behind `.safe`), replaces any old one, and fades in over 0.8 s.
- `LiveBackground.Shuffle()` and `ShowScene(Scene)`: for the Settings shuffle and for QA or store screenshots.

How it works: scene choice uses a static last index, so the same scene never plays twice in a row, and positions are reseeded on every open. It ticks every 33 ms only while attached and live. The particle budget is at most 64 dots, 3 comets, 4 blobs, 2 ribbons and 16 letter labels. With the setting off it draws only the gradient and stops ticking. When the theme changes, the scene colours blend over 0.5 s.

## 6. Verify in the Editor or on device

1. Compile. There should be no errors, and no edits to existing code are needed.
2. Open screens 20 times (Home, Game, Settings, back and forth). The scene changes every time and never repeats twice in a row (F-E4).
3. In Settings, switch through all 3 themes. Colours fade in about 0.5 s with no flash, and the background colours blend too. Restart the app and the choice is kept (F-E2).
4. Check all 15 combinations (3 themes x 5 scenes) with `ShowScene`. On Daybreak in particular, the particles must stay visible on the light gradient (F-E5).
5. Turn Live background off. You should see a static gradient and the Profiler should show no repaint every frame. Turn it on again and a new scene fades in. The setting persists (F-E6).
6. Taps still reach buttons, because every background element uses `PickingMode.Ignore`.
7. `ScreenTransition` still works: the page slides while the background stays put.
8. Profile on a low-end Android device and confirm 60 fps (F-E3). If Aurora is heavy, lower `Seg` in `Blob` or `Cols` in `Ribbon`.

## 7. Notes and follow-ups

- Lumi.uss hard-codes a few Night Sky colours: `.btn-primary:hover #FFC26A`, `.tile:hover` and `.hint-row:hover #36427A`, the overlay and scrim rgba values, and `.danger #FF8A7A`. Themes.uss overrides them for Daybreak and Aurora. A cleaner long-term fix is to add tokens such as `--accent-hover`, `--surface-hover` and `--scrim` and use them in Lumi.uss.
- While `.theme-fade` is on the root (about 0.65 s), it replaces the other `transition-property` rules (button press, tile pop) inside that root. This only happens right after a theme tap and is intended.
- Letters: Latin A-Z (Baloo through `.display`). Khmer consonants (`.km-font`) are used when the language is `km`.
- Battery saver and reduced motion (F-E6, F-L3) are not wired up, because `Settings` has no field for them yet. When one is added, AND it into `ThemeService.LiveBackgroundOn`.
- `ThemeService` and `LiveBackground` use static state (the root list, the last scene). If "Enter Play Mode without domain reload" is enabled, that state carries over between Play sessions. This is harmless.
