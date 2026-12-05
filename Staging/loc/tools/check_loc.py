#!/usr/bin/env python3
"""Lumi Words localisation check (F-L1).

1. Every text="..." in the UXML files has an entry in strings.json (except brand names, pure numbers/symbols and
   placeholders that code always overwrites before display: see IGNORE / PLACEHOLDERS).
2. Every literal key used as Loc.T("...") / Loc.F("...") in C# has an entry.
3. Every entry has fr, es and km, and keeps the same {n} placeholders as the English source.

Usage (from the project root):
    python3 Staging/loc/tools/check_loc.py [--json Assets/_Project/Resources/Loc/strings.json] [paths...]
Paths default to Assets/_Project/UI and Assets/_Project/Scripts. Directories are scanned for *.uxml,
*.uxml.fragment and *.cs. Exit code 1 when something is missing.
"""
import argparse, html, json, os, re, sys

# Never translated: product name / logo parts, version label.
IGNORE = {
    "Lumi", "Words", "Lumi Words", "v1.0",
    # Credits: font names, copyright notices (legal text stays as written) and credit-name placeholders
    "Baloo 2", "Nunito", "Noto Sans Khmer", "[Name]", "[Studio name]",
    "Copyright 2014 The Nunito Project Authors (github.com/googlefonts/nunito)",
    "Copyright 2019 The Baloo 2 Project Authors (github.com/EkType/Baloo2)",
    "Copyright 2022 The Noto Project Authors (github.com/notofonts/khmer)",
}

# UXML placeholder texts that the screen's C# always replaces (with Loc.T / Loc.F) before the player sees them.
PLACEHOLDERS = {
    "Word 1", "RANK 1", "CLUE · 6 LETTERS", "Clue text", "WORD", "Read the clue.",
    "5 of 5 free hints left today", "You have 0 sparks", "You've used today's 5 free hints.",
    "New free hints in 05:12:40", "Buy 1 hint for 60 sparks", "+25 sparks", "+300 sparks",
    "You are now a Moonwatcher", "Stargazer complete",
    "RANK 1 · STARGAZER", "Word 1 of 60", "60 words until you reach", "Play word 1", "v0.1.0",
    "Claim 20 sparks", "Next gift in 14h 22m", "0 of 16 unlocked",
}

TEXT_ATTR = re.compile(r'\btext="([^"]*)"')
CS_KEY = re.compile(r'\bLoc\.[TF]\(\s*"((?:[^"\\]|\\.)*)"')
PH = re.compile(r"\{\d+(?::[^}]*)?\}")
HAS_LETTER = re.compile(r"[^\W\d_]", re.UNICODE)


def iter_files(paths, exts):
    for p in paths:
        if os.path.isfile(p):
            if p.endswith(exts): yield p
            continue
        for d, _, files in os.walk(p):
            for f in sorted(files):
                if f.endswith(exts): yield os.path.join(d, f)


def cs_unescape(s):
    return s.encode("utf-8").decode("unicode_escape").encode("latin-1").decode("utf-8") if "\\" in s else s


def main():
    ap = argparse.ArgumentParser()
    here = os.path.dirname(os.path.abspath(__file__))
    ap.add_argument("--json", default=None, help="strings.json (default: Assets/_Project/Resources/Loc/strings.json, else Staging/loc/strings.json)")
    ap.add_argument("paths", nargs="*", default=["Assets/_Project/UI", "Assets/_Project/Scripts"])
    a = ap.parse_args()

    jpath = a.json
    if jpath is None:
        jpath = "Assets/_Project/Resources/Loc/strings.json"
        if not os.path.exists(jpath): jpath = os.path.join(here, "..", "strings.json")
    with open(jpath, encoding="utf-8") as f:
        entries = json.load(f)["entries"]

    problems = 0
    keys = {}
    for e in entries:
        en = e.get("en", "")
        if en in keys: print(f"DUPLICATE  {en!r}"); problems += 1
        keys[en] = e
        for lang in ("fr", "es", "km"):
            t = e.get(lang, "")
            if not t: print(f"MISSING {lang}  {en!r}"); problems += 1
            elif sorted(set(PH.findall(t))) != sorted(set(PH.findall(en))):
                print(f"PLACEHOLDER {lang}  {en!r} -> {t!r}"); problems += 1

    uxml_count = cs_count = 0
    for path in iter_files(a.paths, (".uxml", ".uxml.fragment")):
        with open(path, encoding="utf-8") as f:
            for n, line in enumerate(f, 1):
                for raw in TEXT_ATTR.findall(line):
                    text = html.unescape(raw)
                    if not text.strip() or not HAS_LETTER.search(text) or len(text) <= 2: continue  # "", "0", "<", "II", "X"
                    if text in IGNORE or text in PLACEHOLDERS: continue
                    uxml_count += 1
                    if text not in keys: print(f"UXML  {path}:{n}  {text!r}"); problems += 1

    for path in iter_files(a.paths, (".cs",)):
        with open(path, encoding="utf-8") as f:
            for n, line in enumerate(f, 1):
                for raw in CS_KEY.findall(line):
                    text = cs_unescape(raw)
                    cs_count += 1
                    if text not in keys: print(f"CS    {path}:{n}  {text!r}"); problems += 1

    print(f"{len(entries)} entries in {jpath}; checked {uxml_count} UXML texts, {cs_count} Loc.T/F keys; {problems} problem(s).")
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
