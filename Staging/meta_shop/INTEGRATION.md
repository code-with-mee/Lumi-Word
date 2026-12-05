# Phase 8: Daily gift [12] (F-F1) + Rewards shop [11] (F-B9): integration

Compile check (offline, C# 9, Mono `csc`): built against the Unity 6000.6.10f1 module DLLs and the project sources, as separate Lumi.Core / Lumi.Gameplay / Lumi.UI / Tests assemblies. No errors and no warnings. The staged files compile against the existing code **unchanged**. The three edits below (LiveBackground, HomeScreen, GameBootstrap) were also applied to copies and compiled with no errors.
EditMode tests: all 25 new tests pass (13 gift, 12 shop), run offline with a reflection runner. Unity itself has not run any of this yet.

## 1. Copy files

| Staged file | Destination |
|---|---|
| `Core/PlayerData.Meta.cs` | `Assets/_Project/Scripts/Core/PlayerData.Meta.cs` |
| `Gameplay/DailyGiftService.cs` | `Assets/_Project/Scripts/Gameplay/DailyGiftService.cs` |
| `Gameplay/ShopService.cs` | `Assets/_Project/Scripts/Gameplay/ShopService.cs` |
| `UI/DailyGiftPopup.cs` | `Assets/_Project/Scripts/UI/DailyGiftPopup.cs` |
| `UI/ShopScreen.cs` | `Assets/_Project/Scripts/UI/ShopScreen.cs` |
| `UI/ShopScenes.cs` | `Assets/_Project/Scripts/UI/ShopScenes.cs` |
| `UI/SparkCountUp.cs` | `Assets/_Project/Scripts/UI/SparkCountUp.cs` |
| `Uxml/ShopScreen.uxml` | `Assets/_Project/UI/ShopScreen.uxml` |
| `Uxml/Meta.uss` | `Assets/_Project/UI/Meta.uss` |
| `Tests/DailyGiftServiceTests.cs` | `Assets/_Project/Tests/EditMode/DailyGiftServiceTests.cs` |
| `Tests/ShopServiceTests.cs` | `Assets/_Project/Tests/EditMode/ShopServiceTests.cs` |

`Uxml/DailyGift.uxml.fragment` is pasted into HomeScreen.uxml (step 3). It is not a file of its own.

## 2. New scene "Shop"

- Scene name **`Shop`**, built from `Assets/_Project/UI/ShopScreen.uxml` with the MonoBehaviour **`Lumi.UI.ShopScreen`** on the UIDocument object, using the same PanelSettings as the other screens.
- Add it to Build Settings.
- `ShopScreen.SceneName == "Shop"`. You may also add `public const string ShopScene = "Shop";` to GameBootstrap (see the GameBootstrap patch).
- Back returns to the screen that opened the shop: `ShopScreen.Open(lumiRoot, returnTo)` (default Main). Later the Game screen or the Out of hints popup can call `ShopScreen.Open(_lumiRoot, GameBootstrap.GameScene)`.

## 3. HomeScreen.uxml

1. Add the stylesheet after the two existing Style lines:
   `<Style src="project://database/Assets/_Project/UI/Meta.uss" />`
2. Paste the contents of `Uxml/DailyGift.uxml.fragment` as a child of `root`, **just before** `<ui:Label name="toast" ... />`. That way the toast draws above the popup and the exit dialog stays on top.

## 4. HomeScreen.cs (full diff: `Patches/HomeScreen.patch`, made against the 10:42 version)

```csharp
// fields
DailyGiftPopup _gift;

// OnEnable, navigation block: replace the gift / shop / sparks-pill ComingSoon lines with
_gift = new DailyGiftPopup(_root);
_root.Need<Button>("gift").clicked += _gift.Open;
_root.Need<Button>("shop").clicked += OpenShop;
_root.Need<Button>("sparks-pill").clicked += OpenShop;

// replace  _giftDot.Show(false);  with
_giftDot.Show(DailyGiftPopup.ShouldShowBadge());

// OnDisable
_gift?.Stop();

// new method
void OpenShop() => ShopScreen.Open(_lumiRoot, GameBootstrap.MainScene);

// OnBack: first line
if (_gift != null && _gift.HandleBack()) return;
```
After a claim, the popup itself counts up the Home `sparks` label, pops `sparks-pill` and hides `gift-dot`. There is also a `Claimed` event if Home wants to react.

## 5. Live background scenes: locked until bought (proposed minimal LiveBackground change)

`Patches/LiveBackground.patch`. It touches only `PickScene()` and adds one static hook. Nothing else changes:

```csharp
/// Which scenes may be picked at random (Rewards shop: locked scenes are skipped until bought). Null = every scene.
public static Func<Scene, bool> SceneFilter;
static readonly int[] s_Pool = new int[SceneCount];

static Scene PickScene()
{
    int count = 0;
    for (int i = 0; i < SceneCount; i++)
        if (SceneFilter == null || SceneFilter((Scene)i)) s_Pool[count++] = i;
    if (count == 0) s_Pool[count++] = (int)Scene.Twinkle;      // always keep one scene
    int n = s_Pool[Rng.Next(count)];
    if (count > 1)
        while (n == s_LastScene) n = s_Pool[Rng.Next(count)];  // never the same twice in a row
    s_LastScene = n;
    return (Scene)n;
}
```
Then in `GameBootstrap.EnsureBooted()`, after `Services.Register<ITimeProvider>(...)`:
```csharp
LiveBackground.SceneFilter = ShopScenes.IsUnlocked;      // Rewards shop: locked scenes are skipped
```
(`Patches/GameBootstrap.patch`). Free by default: **Twinkle, Drift**. Priced: **Aurora 150, Comets 200, Letters 300**. Scene ids are the enum names in lower case. A scene that is not in the catalogue counts as unlocked, so a new scene is never hidden by mistake. With only the two free scenes, the old rule "never the same twice in a row" means they take turns. The old `do/while` loop would never end with a single allowed scene; the pool version handles that case. `ShowScene()` (used by the shop preview and QA) ignores the filter on purpose.

## 6. SaveService.Migrate (recommended, old saves)

```csharp
d.gift ??= new();
d.shop ??= new();
d.shop.ownedScenes ??= new();
```
Both services also repair null state themselves, so this is a safety net only.

## Design / numbers

- **Gift ladder** (`DailyGiftTable`): 20, 30, 40, 50, 60 + 1 hint, 80, 200 + 2 hints. A week gives 480 sparks + 3 hints, about 19 solved words' worth. Bonus hints go to `hints.extra`.
- **Rules**: one claim per local date. The next day climbs the ladder. A gap of 2 or more days resets to day 1. After day 7 the ladder starts again at day 1. **Cheat guard**: if today is earlier than `gift.lastClaimDate`, nothing can be claimed until the date passes the last claim date again, and the popup explains this. Because the claim date is stored, the same date can never pay twice. Known effect: someone who claims with the clock set far in the future and then sets it back is locked out until that date arrives (this matches the spec).
- **Shop hints**: 1 = 30, 5 = 135 (save 10%), 10 = 250 (save 17%). They go to `hints.extra`, which HintService already uses after the free hints.
- `Claim()` and `Buy()` publish `UiCueEvent("coin")`. The UI calls `SaveService.Save()` right after each claim or purchase.
- No money, ads or videos anywhere. The mockup's "watch a video", spark packs, remove ads and restore purchases were all left out.

## Verification list

1. Fresh save: Home shows the red dot on Daily gift. Open it: Day 1 is highlighted, Claim says "Claim 20 sparks", the countdown says "Your gift is ready!".
2. Claim: the cell bursts and shows Claimed, "+20 sparks" appears, the Home pill counts up and pops, the dot disappears, and the countdown shows the time to midnight, ticking every second. Close and reopen: still claimed. Restart the app: still claimed (saved).
3. Close without claiming (X, tapping the scrim, or Android back): the gift stays available and the dot stays. Back with the popup open closes it and does not show the exit dialog.
4. Set the device date +1 day: Day 2 is claimable. Set +2 more days: back to Day 1. Set the date earlier than the last claim: nothing claimable and the clock message shows.
5. Day 5 grants 1 extra hint and day 7 grants 2. In Game, the hint badge reflects the extra hints.
6. Shop: the shop tile and the sparks pill both open Shop with a slide. Back (button or Android) returns to Home with the reverse slide.
7. With enough sparks, buying a hint pack takes the price off at once, the balance counts down, a toast says "N extra hints added", and the extra-hint line updates. Restart: everything is saved.
8. Without enough sparks, rows show the dimmed price and "Earn N more". Tapping shakes the price and shows a toast. Nothing is spent.
9. Twinkle and Drift show "Free". Aurora, Comets and Letters show prices and a lock mark. Buying Aurora shows "Aurora unlocked!", the row turns Owned, and the shop background switches to Aurora. Tapping an owned row previews it, and its swatch gets the accent border.
10. Before buying, other screens only ever show Twinkle or Drift. After buying Aurora, it joins the rotation.
11. Check all three themes (Night Sky, Daybreak, Aurora): the popup and shop use theme variables only.
12. Test Runner: DailyGiftServiceTests and ShopServiceTests pass.
