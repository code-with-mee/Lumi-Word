# Phase 11 — UI localisation (F-L1, F-L2): English, French, Spanish, Khmer

The UI language **is** `PlayerData.language` (the word-pack language picked in Settings). No Unity Localization package:
one static class (`Lumi.UI.Loc`) + one JSON table in Resources. English source strings are the keys.

> **Khmer needs a native review before release.** The Khmer column was written carefully but not by a native speaker.
> Ask a native Khmer reviewer to read every `km` value in `strings.json` (313 rows), especially: rank names
> (e.g. "Lumi Legend" = `វីរជនឆ្នើម Lumi`), achievement names, `CLUE · {0} TILES` (= `ព្យាង្គ`, "syllables"),
> "sparks" (= `ផ្កាភ្លើង`), "hint" (= `ជំនួយ`), "clue" (= `តម្រុយ`) and the Privacy text. Numbers stay in Western digits
> (same as the word data). French and Spanish should get a quick native read too (friendly "tu"/"tú" tone; French uses a
> no-break space before `! ? :` and inside `« »`).

## 1. Files

| Staging/loc/ | Destination | Notes |
|---|---|---|
| `Loc.cs` | `Assets/_Project/Scripts/UI/Loc.cs` | new, namespace `Lumi.UI` (asmdef Lumi.UI, no new references) |
| `strings.json` | `Assets/_Project/Resources/Loc/strings.json` | new folder `Resources/Loc`; loaded with `Resources.Load<TextAsset>("Loc/strings")` |
| `LocTests.cs` | `Assets/_Project/Tests/EditMode/LocTests.cs` | new; **add `"Lumi.UI"` to `references` in `Lumi.Tests.EditMode.asmdef`** |
| `Loc.uss` | append to the **end** of `Assets/_Project/UI/Lumi.uss` | Khmer font on every Label/Button/.display/.btn under `.km-font`, letter-spacing 0 for Khmer |
| `tools/check_loc.py` | `Tools/check_loc.py` (or keep in Staging) | verifies every UXML text + every `Loc.T/F("…")` key has a row |
| `tools/gen_strings.py`, `tools/extra_rows.py` | `Tools/` (optional) | source of `strings.json` (`python3 Tools/gen_strings.py Assets/_Project/Resources/Loc/strings.json`) |
| `tools/loc_patch.py` | run once from the project root | applies section 3 automatically (`--check` first, then `--apply`) |

No scene to add. Nothing else to configure.

## 2. How it works (API)

```csharp
Loc.T("Next word")                     // "Mot suivant" in fr; unknown key or empty cell -> English
Loc.F("Word {0} of {1}", 3, 60)        // translated format; {0:N0} uses fr "1 234" (no-break space), es "1.234", en/km "1,234"
Loc.Rank(rank)                         // translated Ranks.Name(rank) (Ranks is in Lumi.Gameplay and cannot see Loc)
Loc.Countdown(timeSpan)                // translated "3d 4h" / "5h 07m" / "2m 09s" / "8s" / "now" (same rules as DailyGiftService.FormatCountdown)
Loc.Apply(root)                        // translate every Label/Button under root whose text is an English key; adds/removes .km-font on root
Loc.IsKhmer, Loc.Language              // current language (LanguageOverride for tests)
```

* `Apply` stores the English source in the element's `userData` (a private Tag) the first time, so calling it again after
  a language switch re-translates. It never touches elements whose `userData` is used by something else, nor texts set by
  code that are not English keys (numbers, words from the pack, already-translated text).
* A broken translation (bad `{n}`) can't crash a screen: `F` falls back to the English format.
* Rule for new code: **every player-visible literal goes through `Loc.T` / `Loc.F`**, or sits in a UXML that the screen
  passes to `Loc.Apply`. Then add the row to `tools/gen_strings.py` (or `extra_rows.py`), regenerate, run `check_loc.py`.
* Word content (clue, answer, fact, tiles) is already in the pack language: never pass it to `Loc`.
* Language names in the Settings list stay as endonyms (English / Français / Español / ភាសាខ្មែរ). "Lumi" and "Lumi Words"
  are never translated.

## 3. Edits to existing files (current Assets code)

`python3 Staging/loc/tools/loc_patch.py --check` lists each edit as `ok` / `done` / `NO MATCH`; `--apply` makes them.
All **112 edits** apply cleanly to `Assets/_Project/Scripts/UI` as it is now (2026-12-05 ~11:01, i.e. **after** you
integrated Shop / Daily gift / Trophies / Credits / Privacy / the new Settings). After applying them to a copy, all of
Lumi.Core, Lumi.Data, Lumi.Gameplay and Lumi.UI (+ Loc.cs) and LocTests compile from source with Roslyn (C# 9) against the
6000.6.10f1 engine DLLs, and `check_loc.py` reports 0 problems. If a file changes before you apply, `--check` names the
exact edit to make by hand (the NEW text below shows the intent). No `using` line is needed (everything is in `Lumi.UI`).
`Lumi.Gameplay` data (rank names, shop items, achievement defs, TextScaleRules labels) stays English and is wrapped with
`Loc.T` / `Loc.Rank` where the UI shows it. The OFL licence body stays English (legal text).

Per-screen `Loc.Apply` lines added by the patch (one per screen, after the UI is built and the dynamic texts are set):

| Screen | Where | Line |
|---|---|---|
| Splash (`GameBootstrap.Start`) | after `ThemeService.Apply(lumiRoot);` | `Loc.Apply(lumiRoot);` |
| Home (`HomeScreen.OnEnable`) | after `Refresh();` | `Loc.Apply(_lumiRoot);` |
| Star map (`StarMapScreen.OnEnable`) | after `play.SetEnabled(!finished);` | `Loc.Apply(_root.Need<VisualElement>("root"));` |
| Game (`GameScreen.OnEnable`) | after `StartWord();` | `Loc.Apply(_root.Need<VisualElement>("root"));` (also covers the Pause popup) |
| Shop (`ShopScreen.OnEnable`) | after `RefreshAll();` | `Loc.Apply(_lumiRoot);` |
| Trophies (`TrophiesScreen.OnEnable`) | after `SelectTab(0, animate: false);` | `Loc.Apply(_lumiRoot);` |
| Credits (`CreditsScreen.OnEnable`) | before the final `Stagger` | `Loc.Apply(_lumiRoot);` |
| Settings (`OnEnable`, end) | before the final `Stagger` | `Loc.Apply(_lumiRoot);` |
| Settings (`Pick`, language switch) | after `Save.Save();` | `BuildLanguages(); Loc.Apply(_lumiRoot);` (live re-translation) |
| Font licence / Privacy popups | just before adding the overlay | `Loc.Apply(overlay);` |
| Daily gift popup | static texts are in HomeScreen.uxml | covered by Home's `Loc.Apply`; dynamic texts via `Loc.T/F/Countdown` |
| ConfirmDialog | inside `Show` | texts via `Loc.T`, `.km-font` on the overlay (callers keep passing English) |

Every C# line that changes (`$"…"` -> `Loc.F(...)`, literals -> `Loc.T(...)`):

#### `GameBootstrap.cs`

- Splash: translate the UXML after boot
```diff
- EnsureBooted();
- ThemeService.Apply(lumiRoot);
+ EnsureBooted();
+ ThemeService.Apply(lumiRoot);
+ Loc.Apply(lumiRoot);
```
```diff
- status.text = "Loading word packs…";
+ status.text = Loc.T("Loading word packs…");
```
```diff
- status.text = "Couldn't load the word packs.";
+ status.text = Loc.T("Couldn't load the word packs.");
```
```diff
- status.text = "Ready!";
+ status.text = Loc.T("Ready!");
```

#### `ConfirmDialog.cs`

- ConfirmDialog translates its own texts (callers pass English)
```diff
- var t = new Label(title);
+ var t = new Label(Loc.T(title));
```
```diff
- var m = new Label(message);
+ var m = new Label(Loc.T(message));
```
```diff
- var yesBtn = new Button { text = yes };
+ var yesBtn = new Button { text = Loc.T(yes) };
```
```diff
- var noBtn = new Button { text = no };
+ var noBtn = new Button { text = Loc.T(no) };
```
- Khmer font on the dialog too
```diff
- overlay.AddToClassList("overlay");
+ overlay.AddToClassList("overlay");
+ overlay.EnableInClassList(Loc.KhmerFontClass, Loc.IsKhmer);
```

#### `HomeScreen.cs`

- Home: translate the UXML once the dynamic texts are set
```diff
- Refresh();
+ Refresh();
+ Loc.Apply(_lumiRoot);
```
```diff
- _rankName.text = $"RANK 1 · {Ranks.Name(1).ToUpperInvariant()}";
+ _rankName.text = Loc.F("RANK {0} · {1}", 1, Loc.Rank(1).ToUpperInvariant());
```
```diff
- _rankNext.text = $"No words for '{Data.language}' yet.";
+ _rankNext.text = Loc.F("No words for '{0}' yet.", Data.language);
```
- (two occurrences: both get the same change)
```diff
- _playLabel.text = "More coming";
+ _playLabel.text = Loc.T("More coming");
```
```diff
- _rankName.text = $"RANK {rank} · {Ranks.Name(rank).ToUpperInvariant()}";
+ _rankName.text = Loc.F("RANK {0} · {1}", rank, Loc.Rank(rank).ToUpperInvariant());
```
```diff
- _rankCount.text = $"{rankSize} of {rankSize}";
+ _rankCount.text = Loc.F("{0} of {1}", rankSize, rankSize);
```
```diff
- _rankNext.text = "Every star is lit. More words are coming soon!";
+ _rankNext.text = Loc.T("Every star is lit. More words are coming soon!");
```
```diff
- _rankCount.text = $"Word {doneInRank + 1} of {rankSize}";
+ _rankCount.text = Loc.F("Word {0} of {1}", doneInRank + 1, rankSize);
```
- plural handled as whole sentences (no string concatenation)
```diff
- string words = left == 1 ? "1 word" : $"{left} words";
+ (delete the line)
```
```diff
- _rankNext.text = $"{words} left in the final rank";
+ _rankNext.text = left == 1 ? Loc.T("1 word left in the final rank") : Loc.F("{0} words left in the final rank", left);
```
```diff
- _rankNext.text = $"{words} until you reach";
+ _rankNext.text = left == 1 ? Loc.T("1 word until you reach") : Loc.F("{0} words until you reach", left);
```
```diff
- _rankNextName.text = Ranks.Name(rank + 1);
+ _rankNextName.text = Loc.Rank(rank + 1);
```
```diff
- _playLabel.text = $"Play word {solved + 1}";
+ _playLabel.text = Loc.F("Play word {0}", solved + 1);
```
```diff
- ShowToast("More words are coming soon");
+ ShowToast(Loc.T("More words are coming soon"));
```
```diff
- void ComingSoon(string what) => ShowToast($"{what} · coming soon");
+ void ComingSoon(string what) => ShowToast(Loc.F("{0} · coming soon", Loc.T(what)));
```

#### `StarMapScreen.cs`

```diff
- _root.Need<Label>("map-rank").text = finished ? "All stars lit!" : Ranks.Name(rank);
+ _root.Need<Label>("map-rank").text = finished ? Loc.T("All stars lit!") : Loc.Rank(rank);
```
```diff
- _root.Need<Label>("map-progress").text = finished ? $"{_total} of {_total} words" : $"Word {inRank + 1} of {rankSize} in this rank";
+ _root.Need<Label>("map-progress").text = finished ? Loc.F("{0} of {1} words", _total, _total) : Loc.F("Word {0} of {1} in this rank", inRank + 1, rankSize);
```
```diff
- play.text = finished ? "Done" : $"Play {current + 1}";
+ play.text = finished ? Loc.T("Done") : Loc.F("Play {0}", current + 1);
```
- Star map: translate the UXML (title) after the texts are set
```diff
- play.SetEnabled(!finished);
+ play.SetEnabled(!finished);
+ Loc.Apply(_root.Need<VisualElement>("root"));
```
```diff
- ShowToast($"Solve word {_solved + 1} first");
+ ShowToast(Loc.F("Solve word {0} first", _solved + 1));
```
```diff
- _banner.text = first ? $"RANK {rank} · {Ranks.Name(rank).ToUpper()}" + (index > solved ? " · LOCKED" : "") : "";
+ _banner.text = !first ? "" : Loc.F(index > solved ? "RANK {0} · {1} · LOCKED" : "RANK {0} · {1}", rank, Loc.Rank(rank).ToUpper());
```

#### `SettingsScreen.cs`

```diff
- ShowToast("Theme: " + Array.Find(ThemeService.All, t => t.id == id).name);
+ ShowToast(Loc.F("Theme: {0}", Loc.T(Array.Find(ThemeService.All, t => t.id == id).name)));
```
```diff
- on => ShowToast(on ? "Daily reminder on" : "Daily reminder off"));
+ on => ShowToast(Loc.T(on ? "Daily reminder on" : "Daily reminder off")));
```
- Settings: translate UXML + theme rows + language rows (end of OnEnable)
```diff
- if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("settings-stack")
+ Loc.Apply(_lumiRoot);
+ if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("settings-stack")
```
```diff
- ShowToast("Text size: " + TextScaleRules.LabelOf(size));
+ ShowToast(Loc.F("Text size: {0}", Loc.T(TextScaleRules.LabelOf(size))));
```
```diff
- var sub = new Label(pack == null ? "Coming soon" : $"{pack.words.Count} words · {solved} solved") { pickingMode = PickingMode.Ignore };
+ var sub = new Label(pack == null ? Loc.T("Coming soon") : Loc.F("{0} words · {1} solved", pack.words.Count, solved)) { pickingMode = PickingMode.Ignore };
```
- language switch: re-translate the whole screen live
```diff
- Save.Save();
- foreach (var row in _list.Children()) row.EnableInClassList("selected", row.name == "lang-" + code);
- UiUtil.Pop(_list.Q("lang-" + code));
- ShowToast($"Language: {name}");
+ Save.Save();
+ BuildLanguages();
+ Loc.Apply(_lumiRoot);
+ UiUtil.Pop(_list.Q("lang-" + code));
+ ShowToast(Loc.F("Language: {0}", name));
```
```diff
- ShowToast("The tutorial will show on your next word");
+ ShowToast(Loc.T("The tutorial will show on your next word"));
```
```diff
- ShowToast("Progress reset");
+ ShowToast(Loc.T("Progress reset"));
```

#### `CreditsScreen.cs`

```diff
- _root.Need<Label>("cr-version").text = "Version " + Application.version;
+ _root.Need<Label>("cr-version").text = Loc.F("Version {0}", Application.version);
```
- Credits: translate the UXML (end of OnEnable)
```diff
- if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("credits-stack")
+ Loc.Apply(_lumiRoot);
+ if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("credits-stack")
```
- fallback text only (the OFL.txt body stays English: legal text)
```diff
- "These fonts are licensed under the SIL Open Font License, Version 1.1. The full licence is available at openfontlicense.org.";
+ Loc.T("These fonts are licensed under the SIL Open Font License, Version 1.1. The full licence is available at openfontlicense.org.");
```
- licence popup: "Font licence" / "Close" + Khmer font
```diff
- _lumiRoot.Add(overlay);
+ Loc.Apply(overlay);
+ _lumiRoot.Add(overlay);
```

#### `PrivacyPopup.cs`

- privacy popup: title, the 5 points, "Got it" + Khmer font
```diff
- lumiRoot.Add(overlay);
+ Loc.Apply(overlay);
+ lumiRoot.Add(overlay);
```

#### `DailyGiftPopup.cs`

```diff
- cell.Add(new Label($"DAY {r.Day}")
+ cell.Add(new Label(Loc.F("DAY {0}", r.Day))
```
```diff
- r.Hints > 0 ? (r.Hints == 1 ? "Sparks + hint" : "Sparks + hints") : "Sparks";
+ Loc.T(r.Hints > 0 ? (r.Hints == 1 ? "Sparks + hint" : "Sparks + hints") : "Sparks");
```
```diff
- = isClaimed ? "Claimed" : isToday ? "Today" : isNext ? "Tomorrow" : NoteText(r);
+ = isClaimed ? Loc.T("Claimed") : isToday ? Loc.T("Today") : isNext ? Loc.T("Tomorrow") : NoteText(r);
```
```diff
- _claim.text = can ? ClaimText(up) : "Come back tomorrow";
+ _claim.text = can ? ClaimText(up) : Loc.T("Come back tomorrow");
```
```diff
- ? "Your device clock looks earlier than your last gift. The next gift unlocks when the date catches up."
- : "Come back every day. Day 7 is the big one. Missing a day starts again at day 1.";
+ ? Loc.T("Your device clock looks earlier than your last gift. The next gift unlocks when the date catches up.")
+ : Loc.T("Come back every day. Day 7 is the big one. Missing a day starts again at day 1.");
```
```diff
- if (r.Hints <= 0) return $"Claim {r.Sparks} sparks";
+ if (r.Hints <= 0) return Loc.F("Claim {0} sparks", r.Sparks);
```
```diff
- return r.Hints == 1 ? $"Claim {r.Sparks} sparks + 1 hint" : $"Claim {r.Sparks} sparks + {r.Hints} hints";
+ return r.Hints == 1 ? Loc.F("Claim {0} sparks + 1 hint", r.Sparks) : Loc.F("Claim {0} sparks + {1} hints", r.Sparks, r.Hints);
```
```diff
- if (gift.CanClaim) { _next.text = "Your gift is ready!"; return; }
+ if (gift.CanClaim) { _next.text = Loc.T("Your gift is ready!"); return; }
```
```diff
- _next.text = "Next gift in " + DailyGiftService.FormatCountdown(gift.TimeUntilNext);
+ _next.text = Loc.F("Next gift in {0}", Loc.Countdown(gift.TimeUntilNext));
```
```diff
- ? $"+{reward.Sparks} sparks  +{reward.Hints} {(reward.Hints == 1 ? "hint" : "hints")}"
- : $"+{reward.Sparks} sparks";
+ ? (reward.Hints == 1 ? Loc.F("+{0} sparks  +1 hint", reward.Sparks) : Loc.F("+{0} sparks  +{1} hints", reward.Sparks, reward.Hints))
+ : Loc.F("+{0} sparks", reward.Sparks);
```

#### `ShopScreen.cs`

- Shop: translate the UXML once the rows are built
```diff
- RefreshAll();
- 
- UiUtil.Stagger(hintList
+ RefreshAll();
+ Loc.Apply(_lumiRoot);
+ 
+ UiUtil.Stagger(hintList
```
```diff
- new Label(item.Title)
+ new Label(Loc.T(item.Title))
```
```diff
- row.Sub = new Label(item.Subtitle)
+ row.Sub = new Label(Loc.T(item.Subtitle))
```
```diff
- ? $"You have {extra} extra {(extra == 1 ? "hint" : "hints")}. They are used after your free daily hints and never expire."
- : "Used after your free daily hints. They never expire.";
+ ? (extra == 1 ? Loc.T("You have 1 extra hint. It is used after your free daily hints and never expires.") : Loc.F("You have {0} extra hints. They are used after your free daily hints and never expire.", extra))
+ : Loc.T("Used after your free daily hints. They never expire.");
```
```diff
- r.PriceLabel.text = r.Item.IsFree ? "Free" : "Owned";
+ r.PriceLabel.text = Loc.T(r.Item.IsFree ? "Free" : "Owned");
```
```diff
- r.Sub.text = r.Item.Subtitle + " · tap to preview";
+ r.Sub.text = Loc.F("{0} · tap to preview", Loc.T(r.Item.Subtitle));
```
```diff
- r.Sub.text = $"Earn {_shop.Shortfall(r.Item):N0} more";
+ r.Sub.text = Loc.F("Earn {0:N0} more", _shop.Shortfall(r.Item));
```
```diff
- r.Sub.text = r.Item.Subtitle;
+ r.Sub.text = Loc.T(r.Item.Subtitle);
```
```diff
- ShowToast($"Earn {_shop.Shortfall(r.Item):N0} more sparks by solving words");
+ ShowToast(Loc.F("Earn {0:N0} more sparks by solving words", _shop.Shortfall(r.Item)));
```
```diff
- ShowToast(r.Item.Hints == 1 ? "1 extra hint added" : $"{r.Item.Hints} extra hints added");
+ ShowToast(r.Item.Hints == 1 ? Loc.T("1 extra hint added") : Loc.F("{0} extra hints added", r.Item.Hints));
```
```diff
- ShowToast($"{r.Item.Title} unlocked!");
+ ShowToast(Loc.F("{0} unlocked!", Loc.T(r.Item.Title)));
```
```diff
- ShowToast($"Unlock {r.Item.Title} for {r.Item.Price:N0} sparks");
+ ShowToast(Loc.F("Unlock {0} for {1:N0} sparks", Loc.T(r.Item.Title), r.Item.Price));
```
```diff
- ShowToast("Live background is off in Settings");
+ ShowToast(Loc.T("Live background is off in Settings"));
```

#### `TrophiesScreen.cs`

- Trophies: translate the UXML (end of OnEnable)
```diff
- SelectTab(0, animate: false);
- }
+ SelectTab(0, animate: false);
+ Loc.Apply(_lumiRoot);
+ }
```
```diff
- var name = new Label(def.Name);
+ var name = new Label(Loc.T(def.Name));
```
```diff
- var desc = new Label(def.Description);
+ var desc = new Label(Loc.T(def.Description));
```
```diff
- var claim = new Button { name = "claim", text = "Claim" };
+ var claim = new Button { name = "claim", text = Loc.T("Claim") };
```
```diff
- var done = new Label("DONE") { name = "done" };
+ var done = new Label(Loc.T("DONE")) { name = "done" };
```
```diff
- _summary.text = "Your personal records";
+ _summary.text = Loc.T("Your personal records");
```
```diff
- ShowToast($"+{st.Def.Reward} sparks · {st.Def.Name}");
+ ShowToast(Loc.F("+{0} sparks · {1}", st.Def.Reward, Loc.T(st.Def.Name)));
```
```diff
- return claim > 0 ? $"{done} of {total} unlocked · {claim} to claim" : $"{done} of {total} unlocked";
+ return claim > 0 ? Loc.F("{0} of {1} unlocked · {2} to claim", done, total, claim) : Loc.F("{0} of {1} unlocked", done, total);
```
```diff
- AddCard(s.wordsSolved, "Words solved", s.solvedNoHints == 1 ? "1 without hints" : $"{s.solvedNoHints} without hints", true);
+ AddCard(s.wordsSolved, Loc.T("Words solved"), s.solvedNoHints == 1 ? Loc.T("1 without hints") : Loc.F("{0} without hints", s.solvedNoHints), true);
```
```diff
- AddCard(s.bestStreak, "Best streak", "in a row, no hints", false);
+ AddCard(s.bestStreak, Loc.T("Best streak"), Loc.T("in a row, no hints"), false);
```
```diff
- AddCard(s.daysPlayed, "Days played", s.daysPlayed == 1 ? "1 day under the stars" : "under the stars", false);
+ AddCard(s.daysPlayed, Loc.T("Days played"), Loc.T(s.daysPlayed == 1 ? "1 day under the stars" : "under the stars"), false);
```
```diff
- AddCard(dayStreak, "Day streak", $"best {s.longestDailyStreak} in a row", false);
+ AddCard(dayStreak, Loc.T("Day streak"), Loc.F("best {0} in a row", s.longestDailyStreak), false);
```
```diff
- AddCard(s.HintsUsedTotal(), "Hints used", $"{s.hintsReveal} reveal · {s.hintsClear} clear · {s.hintsSolve} solve", false);
+ AddCard(s.HintsUsedTotal(), Loc.T("Hints used"), Loc.F("{0} reveal · {1} clear · {2} solve", s.hintsReveal, s.hintsClear, s.hintsSolve), false);
```
```diff
- AddCard(s.ranksCompleted, "Ranks completed", ranks > 0 ? "best: " + Ranks.Name(ranks) : "first rank ahead", false);
+ AddCard(s.ranksCompleted, Loc.T("Ranks completed"), ranks > 0 ? Loc.F("best: {0}", Loc.Rank(ranks)) : Loc.T("first rank ahead"), false);
```
```diff
- AddCard(_ach.CompletedCount, "Trophies", $"of {AchievementDefs.All.Count} unlocked", false);
+ AddCard(_ach.CompletedCount, Loc.T("Trophies"), Loc.F("of {0} unlocked", AchievementDefs.All.Count), false);
```
```diff
- AddCard(s.wrongAnswers, "Wrong guesses", "every miss is a lesson", false);
+ AddCard(s.wrongAnswers, Loc.T("Wrong guesses"), Loc.T("every miss is a lesson"), false);
```
- numbers stay a plain $""
```diff
- var count = new Label(total > 0 ? $"{solved} / {total}" : "Coming soon");
+ var count = new Label(total > 0 ? $"{solved} / {total}" : Loc.T("Coming soon"));
```
```diff
- if (total <= 0) return "This word pack is on its way";
+ if (total <= 0) return Loc.T("This word pack is on its way");
```
```diff
- if (solved >= total) return "Every star lit!";
+ if (solved >= total) return Loc.T("Every star lit!");
```
```diff
- string extra = Data.language == code ? " · playing now" : "";
- return $"Rank {rank} · {Ranks.Name(rank)}{extra}";
+ return Loc.F(Data.language == code ? "Rank {0} · {1} · playing now" : "Rank {0} · {1}", rank, Loc.Rank(rank));
```

#### `PauseController.cs`

```diff
- ? $"Your letters on word {wordNumber} are saved. Hints you used stay used."
- : "Your letters are saved. Hints you used stay used.";
+ ? Loc.F("Your letters on word {0} are saved. Hints you used stay used.", wordNumber)
+ : Loc.T("Your letters are saved. Hints you used stay used.");
```
```diff
- _musicLabel.text = m ? "Music on" : "Music off";
+ _musicLabel.text = Loc.T(m ? "Music on" : "Music off");
```
```diff
- _soundLabel.text = s ? "Sound on" : "Sound off";
+ _soundLabel.text = Loc.T(s ? "Sound on" : "Sound off");
```

#### `GameScreen.cs`

- Game: translate the UXML (static labels, overlays, pause popup) after the first word is set
```diff
- StartWord();
- if (!Data.flags.tutorialDone
+ StartWord();
+ Loc.Apply(_root.Need<VisualElement>("root"));
+ if (!Data.flags.tutorialDone
```
```diff
- _clueTag.text = km ? $"CLUE · {word.tiles.Count} TILES" : $"CLUE · {word.tiles.Count} LETTERS";
+ _clueTag.text = Loc.F(km ? "CLUE · {0} TILES" : "CLUE · {0} LETTERS", word.tiles.Count);
```
```diff
- _wordNo.text = _replay ? $"Word {_wordIndex + 1} · replay" : $"Word {_wordIndex + 1}";
+ _wordNo.text = Loc.F(_replay ? "Word {0} · replay" : "Word {0}", _wordIndex + 1);
```
```diff
- _rank.text = $"{word.lang.ToUpper()} · {Ranks.Name(Ranks.RankOfIndex(_wordIndex, _cfg.wordsPerRank)).ToUpper()}";
+ _rank.text = $"{word.lang.ToUpper()} · {Loc.Rank(Ranks.RankOfIndex(_wordIndex, _cfg.wordsPerRank)).ToUpper()}";
```
```diff
- _nextBtn.text = _replay ? "Back to star map" : "Next word";
+ _nextBtn.text = Loc.T(_replay ? "Back to star map" : "Next word");
```
```diff
- if (fromButton) ShowToast("Fill every slot first");
+ if (fromButton) ShowToast(Loc.T("Fill every slot first"));
```
```diff
- ShowToast("Not quite, try again");
+ ShowToast(Loc.T("Not quite, try again"));
```
```diff
- _solvedReward.text = _replay ? "Replay · no sparks" : reward > 0 ? $"+{reward} sparks · streak ×{Data.streak}" : "Solved with a hint · no sparks this time";
+ _solvedReward.text = _replay ? Loc.T("Replay · no sparks") : reward > 0 ? Loc.F("+{0} sparks · streak ×{1}", reward, Data.streak) : Loc.T("Solved with a hint · no sparks this time");
```
```diff
- _root.Q<Label>("rankup-title").text = lastRank ? "All constellations lit!" : $"You are now a {Ranks.Name(next)}";
+ _root.Q<Label>("rankup-title").text = lastRank ? Loc.T("All constellations lit!") : Loc.F("You are now a {0}", Loc.Rank(next));
```
```diff
- _root.Q<Label>("rankup-sub").text = $"{Ranks.Name(_rankUpRank)} complete · rank {_rankUpRank} of {Ranks.Count}";
+ _root.Q<Label>("rankup-sub").text = Loc.F("{0} complete · rank {1} of {2}", Loc.Rank(_rankUpRank), _rankUpRank, Ranks.Count);
```
```diff
- _root.Q<Label>("rankup-reward").text = $"+{_cfg.rankUpReward} sparks   ·   +{RewardRules.RankUpExtraHints} hints";
+ _root.Q<Label>("rankup-reward").text = Loc.F("+{0} sparks   ·   +{1} hints", _cfg.rankUpReward, RewardRules.RankUpExtraHints);
```
```diff
- _root.Q<Label>("tut-text").text = TutorialText[_tutStep];
+ _root.Q<Label>("tut-text").text = Loc.T(TutorialText[_tutStep]);
```
```diff
- _root.Q<Button>("tut-next").text = _tutStep == TutorialText.Length - 1 ? "Let's play" : "Next";
+ _root.Q<Button>("tut-next").text = Loc.T(_tutStep == TutorialText.Length - 1 ? "Let's play" : "Next");
```
```diff
- _hintFree.text = _hints.Unlimited ? "Editor demo · unlimited free hints" : $"{free} of {_cfg.freeHintsPerDay} free hints left today" + (extra > 0 ? $" · +{extra} extra" : "");
+ _hintFree.text = _hints.Unlimited ? Loc.T("Editor demo · unlimited free hints") : Loc.F("{0} of {1} free hints left today", free, _cfg.freeHintsPerDay) + (extra > 0 ? " · " + Loc.F("+{0} extra", extra) : "");
```
```diff
- _hintBalance.text = $"You have {Data.sparks:N0} sparks";
+ _hintBalance.text = Loc.F("You have {0:N0} sparks", Data.sparks);
```
```diff
- _root.Q<Label>("sub-clear").text = _session.State.clearedWrong ? "Already used on this word" : "Removes letters not in the word";
+ _root.Q<Label>("sub-clear").text = Loc.T(_session.State.clearedWrong ? "Already used on this word" : "Removes letters not in the word");
```
```diff
- price.text = withHints ? (_hints.HintCost(kind) > 1 && !_hints.Unlimited ? $"{_hints.HintCost(kind)} free" : "Free") : $"{_hints.SparkCost(kind)} sparks";
+ price.text = withHints ? (_hints.HintCost(kind) > 1 && !_hints.Unlimited ? Loc.F("{0} free", _hints.HintCost(kind)) : Loc.T("Free")) : Loc.F("{0} sparks", _hints.SparkCost(kind));
```
```diff
- ShowToast(kind == HintKind.ClearWrong ? "No wrong letters to clear" : "Nothing left to reveal");
+ ShowToast(Loc.T(kind == HintKind.ClearWrong ? "No wrong letters to clear" : "Nothing left to reveal"));
```
```diff
- _noHintsMsg.text = $"You've used today's {_cfg.freeHintsPerDay} free hints.";
+ _noHintsMsg.text = Loc.F("You've used today's {0} free hints.", _cfg.freeHintsPerDay);
```
```diff
- _noHintsBuy.text = $"Buy 1 hint for {_cfg.buyHintCostSparks} sparks";
+ _noHintsBuy.text = Loc.F("Buy 1 hint for {0} sparks", _cfg.buyHintCostSparks);
```
```diff
- _noHintsEarn.text = canBuy ? $"You have {Data.sparks:N0} sparks" : $"Solve more words to earn sparks ({Data.sparks:N0} / {_cfg.buyHintCostSparks})";
+ _noHintsEarn.text = canBuy ? Loc.F("You have {0:N0} sparks", Data.sparks) : Loc.F("Solve more words to earn sparks ({0:N0} / {1})", Data.sparks, _cfg.buyHintCostSparks);
```
```diff
- _noHintsTimer.text = $"New free hints in {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
+ _noHintsTimer.text = Loc.F("New free hints in {0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
```
```diff
- ShowToast("+1 hint");
+ ShowToast(Loc.T("+1 hint"));
```

## 4. Features built in parallel

Shop, Daily gift, Trophies & stats, Credits, Privacy and the Settings toggles (Staging/meta_shop, /trophies,
/audio_settings) are covered: their UXML texts and C# strings are in `strings.json` (re-checked at the end of this task
against both their Staging folders and the integrated copies in Assets) and their C# edits are part of section 3.
Language names in the Settings and Trophies language lists stay as endonyms. Font names, copyright lines, `[Name]` /
`[Studio name]` and version labels are intentionally not translated. `HomeScreen.ComingSoon` is still patched although
nothing calls it any more.

Anything added later: add a row to `tools/extra_rows.py`, run `python3 tools/gen_strings.py <Resources/Loc/strings.json>`,
then `check_loc.py`. A string missing from the table simply shows in English (never an error).

## 5. Verification

1. `python3 Staging/loc/tools/check_loc.py` from the project root (after copying `strings.json` to Resources):
   expected `0 problem(s)`. It checks every UXML `text="…"` (Assets/_Project/UI) and every `Loc.T("…")` / `Loc.F("…")`
   literal in Assets/_Project/Scripts, plus fr/es/km present and `{n}` placeholders identical in every language.
   Brand names, numbers/symbols and the placeholders code always overwrites are listed at the top of the script.
   Note: keys passed through a ternary (`Loc.T(a ? "x" : "y")`) are not seen by the script; all current ones are in the table.
2. EditMode tests: `LocTests` (13 tests: fallback to English for unknown key / empty cell / unknown language, format args,
   per-language number separators, broken-translation fallback, rank names, Apply + re-apply across fr -> km -> en with
   `.km-font` toggling, texts set by code after Apply left alone, foreign `userData` left alone, shipped table loads and
   covers fr/es/km). Requires the `Lumi.UI` reference in the test asmdef.
3. Play Mode, English: every screen looks exactly as before (Apply only re-sets the same English text).
4. Settings -> Français: the Settings screen re-translates live (headers, rows, theme names, language-row subtitles, toast
   "Langue : Français"). Back -> Home, Star map, Game, Hints sheet, Out of hints, Solved, Rank up, Tutorial (reset progress
   to see it), Pause, Reset dialog, Daily gift, Shop, Trophies (both tabs), Credits, Privacy, font licence: all French. Repeat for Español.
5. Settings -> ភាសាខ្មែរ: all text in Noto Sans Khmer (including Baloo-styled titles and buttons), clusters never broken
   (no letter-spacing), nothing clipped on the action buttons / rank banner / clue tag. Check that digits, "·", "×", "+",
   "∞" and Latin "Lumi" render under the Khmer font; if a glyph is missing, add Nunito as a fallback font asset in the
   PanelSettings Text Settings.
6. Long strings: French/Spanish button labels fit ("Récupérer et continuer", "Siguiente palabra", "Retirer les mauvaises lettres").
7. Switch back to English: everything returns to English (re-apply works).
