#!/usr/bin/env python3
"""Build Docs/tools/out/checklist.html from Docs/CHECKLIST.md.

Usage: python3 Docs/tools/build_checklist_page.py
Then publish out/checklist.html to the checklist artifact.
"""
import html, json, re, pathlib

ROOT = pathlib.Path(__file__).resolve().parent
SRC = ROOT.parent / "CHECKLIST.md"
OUT = ROOT / "out" / "checklist.html"


def fmt(t):
    t = html.escape(t, quote=False)
    t = re.sub(r"`([^`]+)`", r"<code>\1</code>", t)
    t = re.sub(r"\*\*([^*]+)\*\*", r"<b>\1</b>", t)
    t = re.sub(r"\b(F-[A-M]\d+(?:[–-]F-[A-M]\d+)?)", r'<span class="chip">\1</span>', t)
    t = re.sub(r"\[(\d\d)\]", r'<span class="chip scr">\1</span>', t)
    return t


def parse(md):
    phases, screens = [], []
    cur = sub = None
    mode = "phase"
    group = None
    for line in md.splitlines():
        m = re.match(r"^## Phase (\d+) — (.+)$", line)
        if m:
            cur = {"n": int(m[1]), "title": html.escape(m[2], quote=False), "subs": [], "exit": ""}
            sub = {"title": "", "tasks": []}
            cur["subs"].append(sub)
            phases.append(cur)
            mode = "phase"
            continue
        if line.startswith("## Screen build checklists"):
            mode = "screen"
            continue
        if mode == "phase" and cur:
            m = re.match(r"^### (.+)$", line)
            if m:
                if not sub["tasks"]:
                    cur["subs"].remove(sub)
                sub = {"title": fmt(m[1]), "tasks": []}
                cur["subs"].append(sub)
                continue
            m = re.match(r"^- \[( |x)\] (.+)$", line)
            if m:
                sub["tasks"].append({"d": m[1] == "x", "t": fmt(m[2])})
                continue
            m = re.match(r"^\*\*Exit criteria:\*\* (.+)$", line)
            if m:
                cur["exit"] = fmt(m[1])
        if mode == "screen":
            m = re.match(r"^### \[(\d\d)\] (.+?) — scene `([^`]+)` · (.+)$", line)
            if m:
                cur = {"n": m[1], "name": html.escape(m[2], quote=False), "scene": m[3], "feat": fmt(m[4]), "std": [], "spec": [], "states": "", "back": ""}
                screens.append(cur)
                continue
            if line.startswith("**Standard**"):
                group = "std"; continue
            if line.startswith("**Specific**"):
                group = "spec"; continue
            m = re.match(r"^- \[( |x)\] (.+)$", line)
            if m and screens:
                txt = m[2]
                s = re.match(r"Every state implemented \((.+)\)$", txt)
                if s: cur["states"] = fmt(s[1])
                b = re.match(r"Android back behaviour: (.+)$", txt)
                if b: cur["back"] = fmt(b[1])
                cur[group].append({"d": m[1] == "x", "t": fmt(txt.replace("✅ ", ""))})
    return phases, screens


phases, screens = parse(SRC.read_text())
std_steps = ["Build the screen prefab from its mockup (portrait, inside safe area)",
             "Place & anchor every element (9:16 to 9:21 and tablets)",
             "Wire buttons and navigation", "Build every state", "Theme colours (check all 3 themes)",
             "Live background behind it", "Android back button", "Open/close transitions & press feedback",
             "Text in localisation tables (EN/FR/ES/KM)", "Sounds & haptics", "Analytics events",
             "Test in Editor on all simulator presets"]
data = {"phases": phases, "screens": screens, "std": std_steps}
page = (ROOT / "checklist_template.html").read_text().replace("/*DATA*/null", json.dumps(data, ensure_ascii=False))
OUT.parent.mkdir(exist_ok=True)
OUT.write_text(page)
n = sum(len(s["tasks"]) for p in phases for s in p["subs"]) + sum(len(s["std"]) + len(s["spec"]) for s in screens)
d = sum(t["d"] for p in phases for s in p["subs"] for t in s["tasks"]) + sum(t["d"] for s in screens for t in s["std"] + s["spec"])
print(f"phases={len(phases)} screens={len(screens)} tasks={n} done={d} -> {OUT}")
