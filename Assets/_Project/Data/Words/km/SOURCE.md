# Khmer word source
- `km_test.csv`: 20 simple Khmer test words with clues, written for Lumi Words (2026-12-05) to prove cluster tiles and rendering.
- **Needs native-speaker review** before release (Phase 10). The `tiles` column gives syllable tiles where the automatic cluster split is too fine.

## km_rank1.csv / km_rank2.csv (AI-drafted, 2026-12-05)
- `km_rank1.csv`: km-0021…km-0060 (rank 1, 40 easy everyday nouns). `km_rank2.csv`: km-0061…km-0120 (rank 2, 60 common words).
- Answers, clues and tile splits were **drafted by an AI (Claude)**, not copied from any dictionary or word list. Facts are left empty.
- **REQUIRES native Khmer speaker review before release**: check spelling (e.g. ដ vs ត subscripts, មិត្តភក្តិ/ភក្ដិ), clue naturalness, and that each `|` tile split reads as a natural syllable.
- Checked by script only (tile count 2–4, tiles join back to the answer, Khmer-only tiles, no duplicate answers across km CSVs, sequential ids, clue does not contain its answer).
