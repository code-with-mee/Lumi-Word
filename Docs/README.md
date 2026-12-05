# Lumi Words — Docs

| File | What's in it |
|---|---|
| [DECISIONS.md](DECISIONS.md) | Owner decisions D1–D12 (name, bundle id, languages, free/offline, Android only, Editor-first) and open questions |
| [PLAN.md](PLAN.md) | Concept, core loop, economy, screens, themes, live backgrounds, Unity architecture |
| [FEATURES.md](FEATURES.md) | Every feature (A–M) with an ID and a "done when" rule |
| [CHECKLIST.md](CHECKLIST.md) | Phase 0 → 16 task checklist from setup to launch |
| [TECH_SPEC.md](TECH_SPEC.md) | Platforms, **portrait** orientation, resolutions & aspect ratios, Unity/Android/iOS settings, permissions, performance budgets, save format, analytics, conventions, build pipeline |
| [SCREENS.md](SCREENS.md) | All 18 screens in detail: elements, states, logic, navigation, Android back behaviour, shared components, animation timings |
| [../Reference/README.md](../Reference/README.md) | Notes on the reference APK (study only) |

**Mockups (18 screens):** https://claude.ai/artifact/N3A39uc6rczH2p7Tzh9A95
**Checklist page:** https://claude.ai/artifact/YQLbe1CqGu4pocapzu6QHp (rebuild with `python3 Docs/tools/build_checklist_page.py`)

**Current focus:** playable gameplay in the Unity Editor (Phases 0–5). No Android builds yet.

## How to use
1. Pick the first unticked task in [CHECKLIST.md](CHECKLIST.md).
2. Read its feature row (F-xx) in [FEATURES.md](FEATURES.md) for the "done when" rule.
3. Build it, test it, tick `[x]`.
4. When every task in a phase is ticked and its exit criteria pass, tick the phase in the Progress line.
