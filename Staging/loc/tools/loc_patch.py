#!/usr/bin/env python3
"""Exact C# edits that wire Loc into the existing screens (Phase 11, F-L1).

    python3 Staging/loc/tools/loc_patch.py --check  [root]   # report which edits still apply (default root = project)
    python3 Staging/loc/tools/loc_patch.py --apply  [root]   # apply them in place (each OLD must occur exactly once)
    python3 Staging/loc/tools/loc_patch.py --markdown        # print the edit list (used for INTEGRATION.md)

Every OLD text is copied verbatim from Assets/_Project/Scripts as of 2026-12-05. If another feature changed a line
first, --check reports it and the edit must be made by hand (the NEW text shows the intent).
"""
import os, sys

UI = "Assets/_Project/Scripts/UI/"

EDITS = [
    # ------------------------------------------------------------------ GameBootstrap.cs (Splash [01])
    (UI + "GameBootstrap.cs", "Splash: translate the UXML after boot",
     "            EnsureBooted();\n            ThemeService.Apply(lumiRoot);",
     "            EnsureBooted();\n            ThemeService.Apply(lumiRoot);\n            Loc.Apply(lumiRoot);"),
    (UI + "GameBootstrap.cs", "",
     'status.text = "Loading word packs…";', 'status.text = Loc.T("Loading word packs…");'),
    (UI + "GameBootstrap.cs", "",
     'status.text = "Couldn\'t load the word packs.";', 'status.text = Loc.T("Couldn\'t load the word packs.");'),
    (UI + "GameBootstrap.cs", "",
     'status.text = "Ready!";', 'status.text = Loc.T("Ready!");'),

    # ------------------------------------------------------------------ ConfirmDialog.cs (all callers at once)
    (UI + "ConfirmDialog.cs", "ConfirmDialog translates its own texts (callers pass English)",
     "var t = new Label(title);", "var t = new Label(Loc.T(title));"),
    (UI + "ConfirmDialog.cs", "", "var m = new Label(message);", "var m = new Label(Loc.T(message));"),
    (UI + "ConfirmDialog.cs", "", "var yesBtn = new Button { text = yes };", "var yesBtn = new Button { text = Loc.T(yes) };"),
    (UI + "ConfirmDialog.cs", "", "var noBtn = new Button { text = no };", "var noBtn = new Button { text = Loc.T(no) };"),
    (UI + "ConfirmDialog.cs", "Khmer font on the dialog too",
     "            overlay.AddToClassList(\"overlay\");",
     "            overlay.AddToClassList(\"overlay\");\n            overlay.EnableInClassList(Loc.KhmerFontClass, Loc.IsKhmer);"),

    # ------------------------------------------------------------------ HomeScreen.cs (Home [04])
    (UI + "HomeScreen.cs", "Home: translate the UXML once the dynamic texts are set",
     "            Refresh();\n", "            Refresh();\n            Loc.Apply(_lumiRoot);\n"),
    (UI + "HomeScreen.cs", "",
     '_rankName.text = $"RANK 1 · {Ranks.Name(1).ToUpperInvariant()}";',
     '_rankName.text = Loc.F("RANK {0} · {1}", 1, Loc.Rank(1).ToUpperInvariant());'),
    (UI + "HomeScreen.cs", "",
     '_rankNext.text = $"No words for \'{Data.language}\' yet.";',
     '_rankNext.text = Loc.F("No words for \'{0}\' yet.", Data.language);'),
    (UI + "HomeScreen.cs", "(two occurrences: both get the same change)",
     '_playLabel.text = "More coming";', '_playLabel.text = Loc.T("More coming");'),
    (UI + "HomeScreen.cs", "",
     '_rankName.text = $"RANK {rank} · {Ranks.Name(rank).ToUpperInvariant()}";',
     '_rankName.text = Loc.F("RANK {0} · {1}", rank, Loc.Rank(rank).ToUpperInvariant());'),
    (UI + "HomeScreen.cs", "",
     '_rankCount.text = $"{rankSize} of {rankSize}";', '_rankCount.text = Loc.F("{0} of {1}", rankSize, rankSize);'),
    (UI + "HomeScreen.cs", "",
     '_rankNext.text = "Every star is lit. More words are coming soon!";',
     '_rankNext.text = Loc.T("Every star is lit. More words are coming soon!");'),
    (UI + "HomeScreen.cs", "",
     '_rankCount.text = $"Word {doneInRank + 1} of {rankSize}";',
     '_rankCount.text = Loc.F("Word {0} of {1}", doneInRank + 1, rankSize);'),
    (UI + "HomeScreen.cs", "plural handled as whole sentences (no string concatenation)",
     '            string words = left == 1 ? "1 word" : $"{left} words";\n', ""),
    (UI + "HomeScreen.cs", "",
     '_rankNext.text = $"{words} left in the final rank";',
     '_rankNext.text = left == 1 ? Loc.T("1 word left in the final rank") : Loc.F("{0} words left in the final rank", left);'),
    (UI + "HomeScreen.cs", "",
     '_rankNext.text = $"{words} until you reach";',
     '_rankNext.text = left == 1 ? Loc.T("1 word until you reach") : Loc.F("{0} words until you reach", left);'),
    (UI + "HomeScreen.cs", "",
     "_rankNextName.text = Ranks.Name(rank + 1);", "_rankNextName.text = Loc.Rank(rank + 1);"),
    (UI + "HomeScreen.cs", "",
     '_playLabel.text = $"Play word {solved + 1}";', '_playLabel.text = Loc.F("Play word {0}", solved + 1);'),
    (UI + "HomeScreen.cs", "",
     'ShowToast("More words are coming soon");', 'ShowToast(Loc.T("More words are coming soon"));'),
    (UI + "HomeScreen.cs", "",
     'void ComingSoon(string what) => ShowToast($"{what} · coming soon");',
     'void ComingSoon(string what) => ShowToast(Loc.F("{0} · coming soon", Loc.T(what)));'),

    # ------------------------------------------------------------------ StarMapScreen.cs (Star map [05])
    (UI + "StarMapScreen.cs", "",
     '_root.Need<Label>("map-rank").text = finished ? "All stars lit!" : Ranks.Name(rank);',
     '_root.Need<Label>("map-rank").text = finished ? Loc.T("All stars lit!") : Loc.Rank(rank);'),
    (UI + "StarMapScreen.cs", "",
     '_root.Need<Label>("map-progress").text = finished ? $"{_total} of {_total} words" : $"Word {inRank + 1} of {rankSize} in this rank";',
     '_root.Need<Label>("map-progress").text = finished ? Loc.F("{0} of {1} words", _total, _total) : Loc.F("Word {0} of {1} in this rank", inRank + 1, rankSize);'),
    (UI + "StarMapScreen.cs", "",
     'play.text = finished ? "Done" : $"Play {current + 1}";',
     'play.text = finished ? Loc.T("Done") : Loc.F("Play {0}", current + 1);'),
    (UI + "StarMapScreen.cs", "Star map: translate the UXML (title) after the texts are set",
     "            play.SetEnabled(!finished);\n",
     "            play.SetEnabled(!finished);\n            Loc.Apply(_root.Need<VisualElement>(\"root\"));\n"),
    (UI + "StarMapScreen.cs", "",
     'ShowToast($"Solve word {_solved + 1} first");', 'ShowToast(Loc.F("Solve word {0} first", _solved + 1));'),
    (UI + "StarMapScreen.cs", "",
     '_banner.text = first ? $"RANK {rank} · {Ranks.Name(rank).ToUpper()}" + (index > solved ? " · LOCKED" : "") : "";',
     '_banner.text = !first ? "" : Loc.F(index > solved ? "RANK {0} · {1} · LOCKED" : "RANK {0} · {1}", rank, Loc.Rank(rank).ToUpper());'),

    # ------------------------------------------------------------------ SettingsScreen.cs (Settings [13], audio_settings version)
    (UI + "SettingsScreen.cs", "",
     'ShowToast("Theme: " + Array.Find(ThemeService.All, t => t.id == id).name);',
     'ShowToast(Loc.F("Theme: {0}", Loc.T(Array.Find(ThemeService.All, t => t.id == id).name)));'),
    (UI + "SettingsScreen.cs", "",
     'on => ShowToast(on ? "Daily reminder on" : "Daily reminder off"));',
     'on => ShowToast(Loc.T(on ? "Daily reminder on" : "Daily reminder off")));'),
    (UI + "SettingsScreen.cs", "Settings: translate UXML + theme rows + language rows (end of OnEnable)",
     '            if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("settings-stack")',
     '            Loc.Apply(_lumiRoot);\n            if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("settings-stack")'),
    (UI + "SettingsScreen.cs", "",
     'ShowToast("Text size: " + TextScaleRules.LabelOf(size));',
     'ShowToast(Loc.F("Text size: {0}", Loc.T(TextScaleRules.LabelOf(size))));'),
    (UI + "SettingsScreen.cs", "",
     'var sub = new Label(pack == null ? "Coming soon" : $"{pack.words.Count} words · {solved} solved") { pickingMode = PickingMode.Ignore };',
     'var sub = new Label(pack == null ? Loc.T("Coming soon") : Loc.F("{0} words · {1} solved", pack.words.Count, solved)) { pickingMode = PickingMode.Ignore };'),
    (UI + "SettingsScreen.cs", "language switch: re-translate the whole screen live",
     "            Save.Save();\n            foreach (var row in _list.Children()) row.EnableInClassList(\"selected\", row.name == \"lang-\" + code);\n            UiUtil.Pop(_list.Q(\"lang-\" + code));\n            ShowToast($\"Language: {name}\");",
     "            Save.Save();\n            BuildLanguages();\n            Loc.Apply(_lumiRoot);\n            UiUtil.Pop(_list.Q(\"lang-\" + code));\n            ShowToast(Loc.F(\"Language: {0}\", name));"),
    (UI + "SettingsScreen.cs", "",
     'ShowToast("The tutorial will show on your next word");', 'ShowToast(Loc.T("The tutorial will show on your next word"));'),
    (UI + "SettingsScreen.cs", "",
     'ShowToast("Progress reset");', 'ShowToast(Loc.T("Progress reset"));'),

    # ------------------------------------------------------------------ CreditsScreen.cs (Credits [16]) + PrivacyPopup.cs
    (UI + "CreditsScreen.cs", "",
     '_root.Need<Label>("cr-version").text = "Version " + Application.version;',
     '_root.Need<Label>("cr-version").text = Loc.F("Version {0}", Application.version);'),
    (UI + "CreditsScreen.cs", "Credits: translate the UXML (end of OnEnable)",
     '            if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("credits-stack")',
     '            Loc.Apply(_lumiRoot);\n            if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("credits-stack")'),
    (UI + "CreditsScreen.cs", "fallback text only (the OFL.txt body stays English: legal text)",
     '"These fonts are licensed under the SIL Open Font License, Version 1.1. The full licence is available at openfontlicense.org.";',
     'Loc.T("These fonts are licensed under the SIL Open Font License, Version 1.1. The full licence is available at openfontlicense.org.");'),
    (UI + "CreditsScreen.cs", "licence popup: \"Font licence\" / \"Close\" + Khmer font",
     "            _lumiRoot.Add(overlay);", "            Loc.Apply(overlay);\n            _lumiRoot.Add(overlay);"),
    (UI + "PrivacyPopup.cs", "privacy popup: title, the 5 points, \"Got it\" + Khmer font",
     "            lumiRoot.Add(overlay);", "            Loc.Apply(overlay);\n            lumiRoot.Add(overlay);"),

    # ------------------------------------------------------------------ DailyGiftPopup.cs (Daily gift [12]; static texts are in HomeScreen.uxml)
    (UI + "DailyGiftPopup.cs", "",
     'cell.Add(new Label($"DAY {r.Day}")', 'cell.Add(new Label(Loc.F("DAY {0}", r.Day))'),
    (UI + "DailyGiftPopup.cs", "",
     'r.Hints > 0 ? (r.Hints == 1 ? "Sparks + hint" : "Sparks + hints") : "Sparks";',
     'Loc.T(r.Hints > 0 ? (r.Hints == 1 ? "Sparks + hint" : "Sparks + hints") : "Sparks");'),
    (UI + "DailyGiftPopup.cs", "",
     '= isClaimed ? "Claimed" : isToday ? "Today" : isNext ? "Tomorrow" : NoteText(r);',
     '= isClaimed ? Loc.T("Claimed") : isToday ? Loc.T("Today") : isNext ? Loc.T("Tomorrow") : NoteText(r);'),
    (UI + "DailyGiftPopup.cs", "",
     '_claim.text = can ? ClaimText(up) : "Come back tomorrow";', '_claim.text = can ? ClaimText(up) : Loc.T("Come back tomorrow");'),
    (UI + "DailyGiftPopup.cs", "",
     '? "Your device clock looks earlier than your last gift. The next gift unlocks when the date catches up."\n                : "Come back every day. Day 7 is the big one. Missing a day starts again at day 1.";',
     '? Loc.T("Your device clock looks earlier than your last gift. The next gift unlocks when the date catches up.")\n                : Loc.T("Come back every day. Day 7 is the big one. Missing a day starts again at day 1.");'),
    (UI + "DailyGiftPopup.cs", "",
     'if (r.Hints <= 0) return $"Claim {r.Sparks} sparks";', 'if (r.Hints <= 0) return Loc.F("Claim {0} sparks", r.Sparks);'),
    (UI + "DailyGiftPopup.cs", "",
     'return r.Hints == 1 ? $"Claim {r.Sparks} sparks + 1 hint" : $"Claim {r.Sparks} sparks + {r.Hints} hints";',
     'return r.Hints == 1 ? Loc.F("Claim {0} sparks + 1 hint", r.Sparks) : Loc.F("Claim {0} sparks + {1} hints", r.Sparks, r.Hints);'),
    (UI + "DailyGiftPopup.cs", "",
     'if (gift.CanClaim) { _next.text = "Your gift is ready!"; return; }', 'if (gift.CanClaim) { _next.text = Loc.T("Your gift is ready!"); return; }'),
    (UI + "DailyGiftPopup.cs", "",
     '_next.text = "Next gift in " + DailyGiftService.FormatCountdown(gift.TimeUntilNext);',
     '_next.text = Loc.F("Next gift in {0}", Loc.Countdown(gift.TimeUntilNext));'),
    (UI + "DailyGiftPopup.cs", "",
     '? $"+{reward.Sparks} sparks  +{reward.Hints} {(reward.Hints == 1 ? "hint" : "hints")}"\n                : $"+{reward.Sparks} sparks";',
     '? (reward.Hints == 1 ? Loc.F("+{0} sparks  +1 hint", reward.Sparks) : Loc.F("+{0} sparks  +{1} hints", reward.Sparks, reward.Hints))\n                : Loc.F("+{0} sparks", reward.Sparks);'),

    # ------------------------------------------------------------------ ShopScreen.cs (Rewards shop [11])
    (UI + "ShopScreen.cs", "Shop: translate the UXML once the rows are built",
     "            RefreshAll();\n\n            UiUtil.Stagger(hintList",
     "            RefreshAll();\n            Loc.Apply(_lumiRoot);\n\n            UiUtil.Stagger(hintList"),
    (UI + "ShopScreen.cs", "", "new Label(item.Title)", "new Label(Loc.T(item.Title))"),
    (UI + "ShopScreen.cs", "", "row.Sub = new Label(item.Subtitle)", "row.Sub = new Label(Loc.T(item.Subtitle))"),
    (UI + "ShopScreen.cs", "",
     '? $"You have {extra} extra {(extra == 1 ? "hint" : "hints")}. They are used after your free daily hints and never expire."\n                : "Used after your free daily hints. They never expire.";',
     '? (extra == 1 ? Loc.T("You have 1 extra hint. It is used after your free daily hints and never expires.") : Loc.F("You have {0} extra hints. They are used after your free daily hints and never expire.", extra))\n                : Loc.T("Used after your free daily hints. They never expire.");'),
    (UI + "ShopScreen.cs", "",
     'r.PriceLabel.text = r.Item.IsFree ? "Free" : "Owned";', 'r.PriceLabel.text = Loc.T(r.Item.IsFree ? "Free" : "Owned");'),
    (UI + "ShopScreen.cs", "",
     'r.Sub.text = r.Item.Subtitle + " · tap to preview";', 'r.Sub.text = Loc.F("{0} · tap to preview", Loc.T(r.Item.Subtitle));'),
    (UI + "ShopScreen.cs", "",
     'r.Sub.text = $"Earn {_shop.Shortfall(r.Item):N0} more";', 'r.Sub.text = Loc.F("Earn {0:N0} more", _shop.Shortfall(r.Item));'),
    (UI + "ShopScreen.cs", "", "r.Sub.text = r.Item.Subtitle;", "r.Sub.text = Loc.T(r.Item.Subtitle);"),
    (UI + "ShopScreen.cs", "",
     'ShowToast($"Earn {_shop.Shortfall(r.Item):N0} more sparks by solving words");',
     'ShowToast(Loc.F("Earn {0:N0} more sparks by solving words", _shop.Shortfall(r.Item)));'),
    (UI + "ShopScreen.cs", "",
     'ShowToast(r.Item.Hints == 1 ? "1 extra hint added" : $"{r.Item.Hints} extra hints added");',
     'ShowToast(r.Item.Hints == 1 ? Loc.T("1 extra hint added") : Loc.F("{0} extra hints added", r.Item.Hints));'),
    (UI + "ShopScreen.cs", "",
     'ShowToast($"{r.Item.Title} unlocked!");', 'ShowToast(Loc.F("{0} unlocked!", Loc.T(r.Item.Title)));'),
    (UI + "ShopScreen.cs", "",
     'ShowToast($"Unlock {r.Item.Title} for {r.Item.Price:N0} sparks");',
     'ShowToast(Loc.F("Unlock {0} for {1:N0} sparks", Loc.T(r.Item.Title), r.Item.Price));'),
    (UI + "ShopScreen.cs", "",
     'ShowToast("Live background is off in Settings");', 'ShowToast(Loc.T("Live background is off in Settings"));'),

    # ------------------------------------------------------------------ TrophiesScreen.cs (Trophies & stats [14])
    (UI + "TrophiesScreen.cs", "Trophies: translate the UXML (end of OnEnable)",
     "            SelectTab(0, animate: false);\n        }",
     "            SelectTab(0, animate: false);\n            Loc.Apply(_lumiRoot);\n        }"),
    (UI + "TrophiesScreen.cs", "", "var name = new Label(def.Name);", "var name = new Label(Loc.T(def.Name));"),
    (UI + "TrophiesScreen.cs", "", "var desc = new Label(def.Description);", "var desc = new Label(Loc.T(def.Description));"),
    (UI + "TrophiesScreen.cs", "",
     'var claim = new Button { name = "claim", text = "Claim" };', 'var claim = new Button { name = "claim", text = Loc.T("Claim") };'),
    (UI + "TrophiesScreen.cs", "",
     'var done = new Label("DONE") { name = "done" };', 'var done = new Label(Loc.T("DONE")) { name = "done" };'),
    (UI + "TrophiesScreen.cs", "",
     '_summary.text = "Your personal records";', '_summary.text = Loc.T("Your personal records");'),
    (UI + "TrophiesScreen.cs", "",
     'ShowToast($"+{st.Def.Reward} sparks · {st.Def.Name}");', 'ShowToast(Loc.F("+{0} sparks · {1}", st.Def.Reward, Loc.T(st.Def.Name)));'),
    (UI + "TrophiesScreen.cs", "",
     'return claim > 0 ? $"{done} of {total} unlocked · {claim} to claim" : $"{done} of {total} unlocked";',
     'return claim > 0 ? Loc.F("{0} of {1} unlocked · {2} to claim", done, total, claim) : Loc.F("{0} of {1} unlocked", done, total);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(s.wordsSolved, "Words solved", s.solvedNoHints == 1 ? "1 without hints" : $"{s.solvedNoHints} without hints", true);',
     'AddCard(s.wordsSolved, Loc.T("Words solved"), s.solvedNoHints == 1 ? Loc.T("1 without hints") : Loc.F("{0} without hints", s.solvedNoHints), true);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(s.bestStreak, "Best streak", "in a row, no hints", false);',
     'AddCard(s.bestStreak, Loc.T("Best streak"), Loc.T("in a row, no hints"), false);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(s.daysPlayed, "Days played", s.daysPlayed == 1 ? "1 day under the stars" : "under the stars", false);',
     'AddCard(s.daysPlayed, Loc.T("Days played"), Loc.T(s.daysPlayed == 1 ? "1 day under the stars" : "under the stars"), false);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(dayStreak, "Day streak", $"best {s.longestDailyStreak} in a row", false);',
     'AddCard(dayStreak, Loc.T("Day streak"), Loc.F("best {0} in a row", s.longestDailyStreak), false);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(s.HintsUsedTotal(), "Hints used", $"{s.hintsReveal} reveal · {s.hintsClear} clear · {s.hintsSolve} solve", false);',
     'AddCard(s.HintsUsedTotal(), Loc.T("Hints used"), Loc.F("{0} reveal · {1} clear · {2} solve", s.hintsReveal, s.hintsClear, s.hintsSolve), false);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(s.ranksCompleted, "Ranks completed", ranks > 0 ? "best: " + Ranks.Name(ranks) : "first rank ahead", false);',
     'AddCard(s.ranksCompleted, Loc.T("Ranks completed"), ranks > 0 ? Loc.F("best: {0}", Loc.Rank(ranks)) : Loc.T("first rank ahead"), false);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(_ach.CompletedCount, "Trophies", $"of {AchievementDefs.All.Count} unlocked", false);',
     'AddCard(_ach.CompletedCount, Loc.T("Trophies"), Loc.F("of {0} unlocked", AchievementDefs.All.Count), false);'),
    (UI + "TrophiesScreen.cs", "",
     'AddCard(s.wrongAnswers, "Wrong guesses", "every miss is a lesson", false);',
     'AddCard(s.wrongAnswers, Loc.T("Wrong guesses"), Loc.T("every miss is a lesson"), false);'),
    (UI + "TrophiesScreen.cs", "numbers stay a plain $\"\"",
     'var count = new Label(total > 0 ? $"{solved} / {total}" : "Coming soon");',
     'var count = new Label(total > 0 ? $"{solved} / {total}" : Loc.T("Coming soon"));'),
    (UI + "TrophiesScreen.cs", "",
     'if (total <= 0) return "This word pack is on its way";', 'if (total <= 0) return Loc.T("This word pack is on its way");'),
    (UI + "TrophiesScreen.cs", "",
     'if (solved >= total) return "Every star lit!";', 'if (solved >= total) return Loc.T("Every star lit!");'),
    (UI + "TrophiesScreen.cs", "",
     '            string extra = Data.language == code ? " · playing now" : "";\n            return $"Rank {rank} · {Ranks.Name(rank)}{extra}";',
     '            return Loc.F(Data.language == code ? "Rank {0} · {1} · playing now" : "Rank {0} · {1}", rank, Loc.Rank(rank));'),

    # ------------------------------------------------------------------ PauseController.cs (Pause [15])
    (UI + "PauseController.cs", "",
     '? $"Your letters on word {wordNumber} are saved. Hints you used stay used."\n                : "Your letters are saved. Hints you used stay used.";',
     '? Loc.F("Your letters on word {0} are saved. Hints you used stay used.", wordNumber)\n                : Loc.T("Your letters are saved. Hints you used stay used.");'),
    (UI + "PauseController.cs", "",
     '_musicLabel.text = m ? "Music on" : "Music off";', '_musicLabel.text = Loc.T(m ? "Music on" : "Music off");'),
    (UI + "PauseController.cs", "",
     '_soundLabel.text = s ? "Sound on" : "Sound off";', '_soundLabel.text = Loc.T(s ? "Sound on" : "Sound off");'),

    # ------------------------------------------------------------------ GameScreen.cs (Game [06], Tutorial [03], Hints [07], Solved [08], Rank up [09], Out of hints [10])
    (UI + "GameScreen.cs", "Game: translate the UXML (static labels, overlays, pause popup) after the first word is set",
     "            StartWord();\n            if (!Data.flags.tutorialDone",
     "            StartWord();\n            Loc.Apply(_root.Need<VisualElement>(\"root\"));\n            if (!Data.flags.tutorialDone"),
    (UI + "GameScreen.cs", "",
     '_clueTag.text = km ? $"CLUE · {word.tiles.Count} TILES" : $"CLUE · {word.tiles.Count} LETTERS";',
     '_clueTag.text = Loc.F(km ? "CLUE · {0} TILES" : "CLUE · {0} LETTERS", word.tiles.Count);'),
    (UI + "GameScreen.cs", "",
     '_wordNo.text = _replay ? $"Word {_wordIndex + 1} · replay" : $"Word {_wordIndex + 1}";',
     '_wordNo.text = Loc.F(_replay ? "Word {0} · replay" : "Word {0}", _wordIndex + 1);'),
    (UI + "GameScreen.cs", "",
     '_rank.text = $"{word.lang.ToUpper()} · {Ranks.Name(Ranks.RankOfIndex(_wordIndex, _cfg.wordsPerRank)).ToUpper()}";',
     '_rank.text = $"{word.lang.ToUpper()} · {Loc.Rank(Ranks.RankOfIndex(_wordIndex, _cfg.wordsPerRank)).ToUpper()}";'),
    (UI + "GameScreen.cs", "",
     '_nextBtn.text = _replay ? "Back to star map" : "Next word";',
     '_nextBtn.text = Loc.T(_replay ? "Back to star map" : "Next word");'),
    (UI + "GameScreen.cs", "",
     'if (fromButton) ShowToast("Fill every slot first");', 'if (fromButton) ShowToast(Loc.T("Fill every slot first"));'),
    (UI + "GameScreen.cs", "",
     'ShowToast("Not quite, try again");', 'ShowToast(Loc.T("Not quite, try again"));'),
    (UI + "GameScreen.cs", "",
     '_solvedReward.text = _replay ? "Replay · no sparks" : reward > 0 ? $"+{reward} sparks · streak ×{Data.streak}" : "Solved with a hint · no sparks this time";',
     '_solvedReward.text = _replay ? Loc.T("Replay · no sparks") : reward > 0 ? Loc.F("+{0} sparks · streak ×{1}", reward, Data.streak) : Loc.T("Solved with a hint · no sparks this time");'),
    (UI + "GameScreen.cs", "",
     '_root.Q<Label>("rankup-title").text = lastRank ? "All constellations lit!" : $"You are now a {Ranks.Name(next)}";',
     '_root.Q<Label>("rankup-title").text = lastRank ? Loc.T("All constellations lit!") : Loc.F("You are now a {0}", Loc.Rank(next));'),
    (UI + "GameScreen.cs", "",
     '_root.Q<Label>("rankup-sub").text = $"{Ranks.Name(_rankUpRank)} complete · rank {_rankUpRank} of {Ranks.Count}";',
     '_root.Q<Label>("rankup-sub").text = Loc.F("{0} complete · rank {1} of {2}", Loc.Rank(_rankUpRank), _rankUpRank, Ranks.Count);'),
    (UI + "GameScreen.cs", "",
     '_root.Q<Label>("rankup-reward").text = $"+{_cfg.rankUpReward} sparks   ·   +{RewardRules.RankUpExtraHints} hints";',
     '_root.Q<Label>("rankup-reward").text = Loc.F("+{0} sparks   ·   +{1} hints", _cfg.rankUpReward, RewardRules.RankUpExtraHints);'),
    (UI + "GameScreen.cs", "",
     '_root.Q<Label>("tut-text").text = TutorialText[_tutStep];',
     '_root.Q<Label>("tut-text").text = Loc.T(TutorialText[_tutStep]);'),
    (UI + "GameScreen.cs", "",
     '_root.Q<Button>("tut-next").text = _tutStep == TutorialText.Length - 1 ? "Let\'s play" : "Next";',
     '_root.Q<Button>("tut-next").text = Loc.T(_tutStep == TutorialText.Length - 1 ? "Let\'s play" : "Next");'),
    (UI + "GameScreen.cs", "",
     '_hintFree.text = _hints.Unlimited ? "Editor demo · unlimited free hints" : $"{free} of {_cfg.freeHintsPerDay} free hints left today" + (extra > 0 ? $" · +{extra} extra" : "");',
     '_hintFree.text = _hints.Unlimited ? Loc.T("Editor demo · unlimited free hints") : Loc.F("{0} of {1} free hints left today", free, _cfg.freeHintsPerDay) + (extra > 0 ? " · " + Loc.F("+{0} extra", extra) : "");'),
    (UI + "GameScreen.cs", "",
     '_hintBalance.text = $"You have {Data.sparks:N0} sparks";', '_hintBalance.text = Loc.F("You have {0:N0} sparks", Data.sparks);'),
    (UI + "GameScreen.cs", "",
     '_root.Q<Label>("sub-clear").text = _session.State.clearedWrong ? "Already used on this word" : "Removes letters not in the word";',
     '_root.Q<Label>("sub-clear").text = Loc.T(_session.State.clearedWrong ? "Already used on this word" : "Removes letters not in the word");'),
    (UI + "GameScreen.cs", "",
     'price.text = withHints ? (_hints.HintCost(kind) > 1 && !_hints.Unlimited ? $"{_hints.HintCost(kind)} free" : "Free") : $"{_hints.SparkCost(kind)} sparks";',
     'price.text = withHints ? (_hints.HintCost(kind) > 1 && !_hints.Unlimited ? Loc.F("{0} free", _hints.HintCost(kind)) : Loc.T("Free")) : Loc.F("{0} sparks", _hints.SparkCost(kind));'),
    (UI + "GameScreen.cs", "",
     'ShowToast(kind == HintKind.ClearWrong ? "No wrong letters to clear" : "Nothing left to reveal");',
     'ShowToast(Loc.T(kind == HintKind.ClearWrong ? "No wrong letters to clear" : "Nothing left to reveal"));'),
    (UI + "GameScreen.cs", "",
     '_noHintsMsg.text = $"You\'ve used today\'s {_cfg.freeHintsPerDay} free hints.";',
     '_noHintsMsg.text = Loc.F("You\'ve used today\'s {0} free hints.", _cfg.freeHintsPerDay);'),
    (UI + "GameScreen.cs", "",
     '_noHintsBuy.text = $"Buy 1 hint for {_cfg.buyHintCostSparks} sparks";',
     '_noHintsBuy.text = Loc.F("Buy 1 hint for {0} sparks", _cfg.buyHintCostSparks);'),
    (UI + "GameScreen.cs", "",
     '_noHintsEarn.text = canBuy ? $"You have {Data.sparks:N0} sparks" : $"Solve more words to earn sparks ({Data.sparks:N0} / {_cfg.buyHintCostSparks})";',
     '_noHintsEarn.text = canBuy ? Loc.F("You have {0:N0} sparks", Data.sparks) : Loc.F("Solve more words to earn sparks ({0:N0} / {1})", Data.sparks, _cfg.buyHintCostSparks);'),
    (UI + "GameScreen.cs", "",
     '_noHintsTimer.text = $"New free hints in {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";',
     '_noHintsTimer.text = Loc.F("New free hints in {0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);'),
    (UI + "GameScreen.cs", "",
     'ShowToast("+1 hint");', 'ShowToast(Loc.T("+1 hint"));'),
]


def apply(root, write):
    by_file = {}
    for f, note, old, new in EDITS: by_file.setdefault(f, []).append((note, old, new))
    bad = 0
    for f, edits in by_file.items():
        path = os.path.join(root, f)
        if not os.path.exists(path): print(f"MISSING FILE {f}"); bad += len(edits); continue
        src = open(path, encoding="utf-8").read()
        for note, old, new in edits:
            n = src.count(old)
            allow_many = "occurrences" in note
            if n == 0 and new and new in src: print(f"done     {f}: {old.splitlines()[0].strip()[:70]}"); continue
            if n == 0 or (n > 1 and not allow_many):
                print(f"NO MATCH {f} (found {n}x): {old.splitlines()[0].strip()[:90]}"); bad += 1; continue
            src = src.replace(old, new)
            print(f"ok       {f}: {old.splitlines()[0].strip()[:70]}")
        if write: open(path, "w", encoding="utf-8").write(src)
    print(f"{len(EDITS)} edits, {bad} need manual work")
    return bad


def markdown():
    cur = None
    for f, note, old, new in EDITS:
        if f != cur:
            print(f"\n#### `{f.split('/')[-1]}`\n"); cur = f
        if note: print(f"- {note}")
        print("```diff")
        for l in old.splitlines(): print("- " + l.strip())
        for l in new.splitlines(): print("+ " + l.strip())
        if not new: print("+ (delete the line)")
        print("```")


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "--check"
    root = sys.argv[2] if len(sys.argv) > 2 else "."
    if mode == "--markdown": markdown()
    else: sys.exit(1 if apply(root, mode == "--apply") else 0)
