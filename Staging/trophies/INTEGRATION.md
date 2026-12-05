# Trophies [14]: Achievements and My stats (F-F2, F-F3), integration

Test-compiled with Roslyn (C# 9, `-nostdlib` against the 6000.6.10f1 managed DLLs + netstandard 2.1) together with every
current source in Assets/_Project/Scripts and Tests/EditMode: 0 errors, 0 warnings in the staged files.
The 23 new tests that don't need the engine pass when run outside Unity through a small reflection runner. The 24th,
`StatsSurviveJsonRoundTrip`, needs the engine's JsonUtility, so it runs only in the Unity Test Runner.

## 1. Move files

| Staging/trophies/ | Destination | asmdef |
|---|---|---|
| `PlayerData.Stats.cs` | `Assets/_Project/Scripts/Core/PlayerData.Stats.cs` | Lumi.Core (partial PlayerData + `PlayerStats`, `LanguageCount`) |
| `StatsService.cs` | `Assets/_Project/Scripts/Gameplay/StatsService.cs` | Lumi.Gameplay |
| `Achievements.cs` | `Assets/_Project/Scripts/Gameplay/Achievements.cs` | Lumi.Gameplay (`AchievementDefs` table, `AchievementService`) |
| `TrophiesScreen.cs` | `Assets/_Project/Scripts/UI/TrophiesScreen.cs` | Lumi.UI |
| `TrophyIcon.cs` | `Assets/_Project/Scripts/UI/TrophyIcon.cs` | Lumi.UI (Painter2D trophy pictures) |
| `TrophiesScreen.uxml` | `Assets/_Project/UI/TrophiesScreen.uxml` | — |
| `Trophies.uss` | **append** to the end of `Assets/_Project/UI/Lumi.uss` | — |
| `Tests/StatsServiceTests.cs` | `Assets/_Project/Tests/EditMode/StatsServiceTests.cs` | Lumi.Tests.EditMode |
| `Tests/AchievementServiceTests.cs` | `Assets/_Project/Tests/EditMode/AchievementServiceTests.cs` | Lumi.Tests.EditMode |

USS uses theme variables only (`--bg --surface --surface2 --text --muted --accent --accent2 --on-accent`). No `~`/`+` selectors.

## 2. New scene `Trophies`

Use the builder like the StarMap scene: scene name **`Trophies`** (= `TrophiesScreen.SceneName`), one GameObject with
`UIDocument` (Panel Settings `Assets/_Project/UI/LumiPanelSettings.asset`, Source Asset `TrophiesScreen.uxml`) plus the
`TrophiesScreen` component. Add it to Build Settings.
Optional: add `public const string TrophiesScene = "Trophies";` to `GameBootstrap`. Nothing staged needs it.

## 3. GameBootstrap.EnsureBooted (exact edit)

Replace the last line `Services.Register<ITimeProvider>(new SystemTimeProvider());` with:

```csharp
            var time = new SystemTimeProvider();
            Services.Register<ITimeProvider>(time);
            var stats = new Lumi.Gameplay.StatsService(save, time, cfg.wordsPerRank);
            stats.Attach();                          // listens to the EventBus for the whole session
            Services.Register(stats);
            Services.Register(new Lumi.Gameplay.AchievementService(save, cfg.wordsPerRank));
```

(or add `using Lumi.Gameplay;`). Lumi.UI already references Lumi.Gameplay.
The Splash retry calls `Services.Clear()` and then boots again. That is safe: `Attach()` first detaches whichever
StatsService was attached before, because the EventBus is static. The same goes for Play Mode with domain reload off.
TrophiesScreen falls back to `new AchievementService(save)` if the service isn't registered.

Optional: in a MonoBehaviour that lives for the whole session, `OnApplicationPause(true)` →
`if (Services.TryGet<StatsService>(out var s)) s.Flush();`. Today this is not needed (see Saving below).

## 4. Home (exact edits to the current Assets files)

`HomeScreen.uxml`: inside `<ui:Button name="trophies" ...>`, after the label, add

```xml
                            <ui:VisualElement name="trophies-dot" class="hp-dot" picking-mode="Ignore" />
```

`HomeScreen.cs`:

a) Replace

```csharp
            _root.Need<Button>("trophies").clicked += () => ComingSoon("Trophies");    // [14] not built yet
```

with

```csharp
            _root.Need<Button>("trophies").clicked += () =>
            {
                if (Application.CanStreamedLevelBeLoaded(TrophiesScreen.SceneName)) Go(TrophiesScreen.SceneName);
                else ComingSoon("Trophies");
            };
```

b) At the end of `Refresh()`'s first line block (right after `_sparks.text = Data.sparks.ToString("N0");`) add

```csharp
            _root.Need<VisualElement>("trophies-dot").Show(AchievementService.AnyClaimable(Data, Services.Get<GameConfig>().wordsPerRank));
```

(`AchievementService` is in `Lumi.Gameplay`, which HomeScreen.cs already imports.) Home's `OnEnable` runs every time
you come back from Trophies, so the dot clears after you claim.

## Design notes

**Stats (StatsService, pure, Lumi.Gameplay).** It subscribes to `WordSolvedEvent`, `HintUsedEvent`, `RankUpEvent` and
`WrongAnswerEvent` and updates `PlayerData.stats`:
- **Words solved:** the total, a count per language (the `PlayerData.language` at solve time) and a count of solves without hints.
- **Best streak:** the longest run of no-hint solves. It resets the way `PlayerData.streak` does (a hinted solve or a
  wrong check). `PlayerData.streak` itself stops at `maxStreakMultiplier` (3), so the service counts its own uncapped
  run (`currentRun`) and keeps `max(bestStreak, currentRun, PlayerData.streak)`.
- **Days played, daily streak and longest daily streak:** based on the local date from `ITimeProvider`. A day counts
  when the player solves a word, uses a hint or checks a wrong answer. Rank-up alone does not count, and neither does
  opening the app. If the clock goes backwards, nothing changes. `StatsService.LiveDailyStreak` shows 0 once a day has
  been missed.
- **Hints by kind** (reveal / clear / solve), **wrong answers**, **ranks completed** and **highest rank**.
- **Older saves:** they have no stats block. `StatsService.Ensure` creates one and, once (`seeded`), takes words per
  language and full ranks from `LanguageProgress`, so earlier progress still counts.
- **Reset progress:** the service reads `PlayerData` through `() => save.Data` on every event, so Settings → Reset
  progress (which replaces `SaveService.Data`) starts fresh stats automatically.

**Saving.** GameScreen calls `_save.Save()` right after it publishes `HintUsedEvent` (UseHint), `WrongAnswerEvent`
(Evaluate) and `RankUpEvent` (Solved). StatsService therefore only marks those changes dirty, and they are written by
that save. `WordSolvedEvent` is published after the solve has already been saved, so StatsService saves once itself on
that event (`Flush`). Net cost: one extra small write per solved word. Nothing is written twice for hints or wrong
answers. If a future publisher doesn't save after publishing, call `Flush()`.

**Achievements (AchievementService, pure).** There are 16 entries in `AchievementDefs.All`, rewards 50–200 sparks:
- First Light (1 word), Night Owl (10), Stardust Collector (50), Galaxy Brain (200)
- Clear Skies (10 without hints)
- On a Roll, Shooting Star and Supernova (3, 5 and 10 in a row without hints)
- Guiding Lights (use each hint type)
- First Constellation (rank 1), Halfway to the Heavens (rank 4), Legend of the Sky (all 8 ranks)
- Rising Moon and Seven Sisters (3 and 7 days in a row), Steady Orbit (14 different days)
- Star Traveller (a word in each of en/fr/es/km)

Progress is worked out from the stats each time, so it is always correct after a restart and nothing has to unlock when
an event fires. States are Locked, InProgress, Claimable and Claimed. `TryClaim(id)` grants the sparks through
`Economy.Add` (which publishes `SparksChangedEvent`), stores the id in `stats.claimed` and saves. It works only once per
id. For the Home badge there are two static helpers: `AchievementService.ClaimableCountOf(data)` and `AnyClaimable(data)`.
Ids are saved, so never rename one after release.

**UI.**
- Top: Back, the title and the sparks pill. When you claim, the pill counts up with a pop.
- Tabs: a sliding indicator (translate, ease-out-back). The Achievements tab carries a badge with the number of rewards
  waiting to be claimed. The two panes slide and fade when you switch.
- Achievement rows: a drawn icon on an accent or accent2 tile (surface2 while locked), name, description, a progress
  bar that fills on entrance, `x/target`, `+reward`, and a Claim button or a DONE chip. Rows with a reward waiting get
  an accent border and are sorted first; claimed rows go last.
- Empty state (no achievement has any progress yet): a card with a "Play now" button that opens the next word.
- My stats: 8 big-number cards that count up (words solved, best streak, days played, day streak, hints used, ranks
  completed, trophies, wrong guesses). Below them, a progress card per language: solved out of the pack's
  `words.Count` from WordDatabase, rank name, "playing now" on the current language, Khmer drawn with `km-font`.
  A missing pack shows "Coming soon".
- Staggered entrance through `UiUtil.Stagger` with a `tr-enter` class (animates `top`/opacity). Back / Escape → Home.

## Verification list

1. Unity compiles with no errors. In the Test Runner, EditMode `StatsServiceTests` (13) and `AchievementServiceTests` (11) all pass.
2. Fresh save → Home: no red dot on Trophies. Trophies opens with the page slide. The "No trophies yet" card and 16
   locked rows appear one after another; the summary reads "0 of 16 unlocked".
3. Tap My stats: the indicator slides, the panes cross-slide, the cards count up from 0, and the language bars fill
   (EN shows 0 / 480 with an accent2 border).
4. Play and solve 1 word without hints → Home shows the red dot → Trophies: First Light sits at the top with an accent
   border and a Claim button, the tab badge shows 1 and the summary shows "1 to claim".
5. Tap Claim: the row pops and shows DONE, the pill counts up by 50 with a pop, and a toast shows "+50 sparks · First
   Light". Go back: the dot is gone and Home's sparks show the new balance. Reopen: First Light is last and claimed;
   tapping Claim again is impossible.
6. Use reveal, clear and solve hints across words → Guiding Lights becomes claimable, and the Hints used card shows
   the split by kind.
7. Stop Play Mode and play again (or restart): every number on My stats is unchanged (F-F3 "accurate after restart").
8. Switch language to French in Settings and solve a word → Star Traveller shows 2/4, and the French bar shows 1 / N.
9. Settings → Reset progress → Trophies shows everything at 0 again, with nothing claimed.
10. Android back / Escape on Trophies → Home (slides back from the left).
11. Switch themes (Daybreak, Aurora): every Trophies colour follows the theme.
