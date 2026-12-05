#!/usr/bin/env python3
"""Tick checklist tasks: python3 Docs/tools/tick.py "substring" ["substring" ...]"""
import sys, pathlib
p = pathlib.Path(__file__).resolve().parent.parent / "CHECKLIST.md"
lines = p.read_text().splitlines()
for key in sys.argv[1:]:
    hits = [i for i, l in enumerate(lines) if l.startswith("- [ ]") and key in l]
    if not hits: print("NO MATCH:", key); continue
    for i in hits[:1]:
        lines[i] = lines[i].replace("- [ ]", "- [x]", 1); print("ticked:", lines[i][6:80])
p.write_text("\n".join(lines) + "\n")
