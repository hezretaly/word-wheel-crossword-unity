#!/usr/bin/env python3
"""Generates the daily-puzzle pool: 52 weeks x 7 days of word-wheel crosswords per language.

Run from the project root after make_levels.py (no -I: it imports make_levels):
  python3 Tools/LevelGen/make_daily.py [--lang en|ru|tk|all] [--seed 42]

The pool is ordered week by week, Monday to Sunday, and gets harder through the week like a
newspaper crossword (5-letter wheels on Monday up to 7 on Sunday). The game picks the puzzle
for a date from its week (counted from a fixed Monday, wrapping after 52 weeks) and weekday, so
every player gets the same puzzle on the same day, offline. A separate script and random
stream, so the main levels (and players' progress on them) are untouched.

Unlike main levels, daily puzzles may reuse main-level words; within the pool a grid word
doesn't come back for WORD_GAP puzzles, and no wheel's letters repeat a main level or another
daily puzzle.

Writes:
  Assets/Data/<lang>/daily.json              {"puzzles": [{"letters", "words"}, ...]}
  Tools/LevelGen/out/<lang>/daily_preview.txt
"""
from __future__ import annotations

import argparse
import json
import random
import sys
import unicodedata
from collections import Counter
from pathlib import Path

from make_levels import (
    ALPHABETS,
    DEFAULT_OUT_DIR,
    DEFAULT_PREVIEW_DIR,
    MIN_LEN,
    build_word_index,
    fits,
    load_language_inputs,
    try_build_level,
)

WEEKS = 52
WORD_GAP = 42  # puzzles (six weeks) before a grid word may be used again

# Monday..Sunday: (wheel length, preferred word counts, frequency rank cap)
WEEKDAY_SPECS: list[tuple[int, list[int], int]] = [
    (5, [5, 6], 5000),
    (5, [6, 5], 6000),
    (6, [6, 7], 8000),
    (6, [7, 6], 10000),
    (6, [7, 8], 12000),
    (7, [8, 9], 15000),
    (7, [9, 8, 10], 20000),
]
DAY_NAMES = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
MAX_CAP_SCALE = 6


def build_day(lang, weekday, common, rank_map, masks, counts, by_len, recent_words, used_wheels, rng, max_rows, max_cols):
    wheel_len, word_counts, base_cap = WEEKDAY_SPECS[weekday]
    cap = base_cap
    while True:
        for target_words in word_counts:
            built = try_build_level(
                lang=lang,
                world_num=0,
                slot_idx=5,  # mid-world: neither the easiest nor the rarest words
                wheel_len=wheel_len,
                target_words=target_words,
                cap=cap,
                theme_words=set(),
                common=common,
                rank_map=rank_map,
                masks=masks,
                counts=counts,
                by_len=by_len,
                used_words=recent_words,
                used_wheels=used_wheels,
                rng=rng,
                max_rows=max_rows,
                max_cols=max_cols,
            )
            if built is not None:
                built["cap"] = cap
                return built
        if cap >= min(base_cap * MAX_CAP_SCALE, len(common)):
            return None
        cap = min(int(cap * 1.25), len(common))


def generate_daily(lang: str, seed: int, max_rows: int, max_cols: int, main_levels: list[dict]):
    common, _, _, _ = load_language_inputs(lang)
    rank_map = {w: i for i, w in enumerate(common)}
    masks, counts, by_len = build_word_index(common, lang)
    rng = random.Random(f"daily-{lang}-{seed}")

    used_wheels = {"".join(sorted(lv["letters"])) for lv in main_levels}
    history: list[list[str]] = []  # grid words of each puzzle so far
    puzzles: list[dict] = []
    for week in range(WEEKS):
        for weekday in range(7):
            recent = {w for words in history[-WORD_GAP:] for w in words}
            built = build_day(lang, weekday, common, rank_map, masks, counts, by_len, recent, used_wheels, rng, max_rows, max_cols)
            if built is None:
                # Running out of fresh words: allow ones from earlier in the gap rather than fail.
                recent = {w for words in history[-WORD_GAP // 3:] for w in words}
                built = build_day(lang, weekday, common, rank_map, masks, counts, by_len, recent, used_wheels, rng, max_rows, max_cols)
            if built is None:
                raise SystemExit(f"[{lang}] Failed generating daily week {week + 1} {DAY_NAMES[weekday]}")
            used_wheels.add("".join(sorted(built["letters"])))
            history.append([item["word"] for item in built["words"]])
            puzzles.append(built)
        print(f"[{lang}] daily week {week + 1}/{WEEKS}", file=sys.stderr)
    return puzzles, rank_map


def validate(lang: str, puzzles: list[dict], rank_map: dict[str, int], max_rows: int, max_cols: int) -> None:
    """The main validator's per-level checks: letters, counts, clashes, stray runs, connectedness."""
    assert len(puzzles) == WEEKS * 7
    alphabet = ALPHABETS[lang]
    seen_wheels: set[str] = set()
    for i, pz in enumerate(puzzles):
        name = f"[{lang}] daily {i + 1} ({DAY_NAMES[i % 7]})"
        wheel = pz["letters"]
        wheel_len, word_counts, _ = WEEKDAY_SPECS[i % 7]
        assert wheel == unicodedata.normalize("NFC", wheel) and all(ch in alphabet for ch in wheel), f"{name}: bad wheel"
        assert len(wheel) == wheel_len, f"{name}: wheel length {len(wheel)}"
        sig = "".join(sorted(wheel))
        assert sig not in seen_wheels, f"{name}: repeated wheel {sig}"
        seen_wheels.add(sig)
        assert len(pz["words"]) in word_counts, f"{name}: {len(pz['words'])} words"

        wheel_cnt = Counter(wheel)
        grid: dict[tuple[int, int], str] = {}
        expected: set[tuple[str, int, int, bool]] = set()
        local: set[str] = set()
        for item in pz["words"]:
            w, r, c, across = item["word"], item["row"], item["col"], item["across"]
            assert len(w) >= MIN_LEN and w in rank_map and rank_map[w] < pz["cap"], f"{name}: word {w}"
            assert w not in local and fits(Counter(w), wheel_cnt), f"{name}: word {w}"
            local.add(w)
            expected.add((w, r, c, across))
            for k, ch in enumerate(w):
                cell = (r, c + k) if across else (r + k, c)
                assert grid.get(cell, ch) == ch, f"{name}: clash at {cell}"
                grid[cell] = ch
        assert any(Counter(item["word"]) == wheel_cnt for item in pz["words"]), f"{name}: no word uses every letter"

        rows = [r for r, _ in grid]
        cols = [c for _, c in grid]
        assert max(rows) - min(rows) < max_rows and max(cols) - min(cols) < max_cols, f"{name}: grid too big"

        found: set[tuple[str, int, int, bool]] = set()
        for across in (True, False):
            for r, c in grid:
                if ((r, c - 1) if across else (r - 1, c)) in grid:
                    continue
                run, rr, cc = [], r, c
                while (rr, cc) in grid:
                    run.append(grid[(rr, cc)])
                    rr, cc = (rr, cc + 1) if across else (rr + 1, cc)
                if len(run) >= 2:
                    found.add(("".join(run), r, c, across))
        assert found == expected, f"{name}: stray or missing words {found ^ expected}"

        start = next(iter(grid))
        seen, stack = {start}, [start]
        while stack:
            cr, cc = stack.pop()
            for nb in ((cr + 1, cc), (cr - 1, cc), (cr, cc + 1), (cr, cc - 1)):
                if nb in grid and nb not in seen:
                    seen.add(nb)
                    stack.append(nb)
        assert len(seen) == len(grid), f"{name}: disconnected grid"


def render_preview(puzzles: list[dict], rank_map: dict[str, int]) -> str:
    lines: list[str] = []
    for i, pz in enumerate(puzzles):
        grid: dict[tuple[int, int], str] = {}
        for item in pz["words"]:
            for k, ch in enumerate(item["word"]):
                grid[(item["row"], item["col"] + k) if item["across"] else (item["row"] + k, item["col"])] = ch
        max_r = max(r for r, _ in grid)
        max_c = max(c for _, c in grid)
        lines.append(f"--- Week {i // 7 + 1:2} {DAY_NAMES[i % 7]} | Wheel: {'-'.join(pz['letters'])} | Anchor: {pz['anchor']} ---")
        for r in range(max_r + 1):
            lines.append("  " + " ".join(grid.get((r, c), ".") for c in range(max_c + 1)))
        lines.append("Grid words: " + ", ".join(f"{it['word']}(#{rank_map[it['word']] + 1})" for it in pz["words"]))
        lines.append("")
    return "\n".join(lines)


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate the daily-puzzle pool for en/ru/tk.")
    parser.add_argument("--lang", choices=["en", "ru", "tk", "all"], default="all")
    parser.add_argument("--seed", type=int, default=42)
    parser.add_argument("--max-rows", type=int, default=8)
    parser.add_argument("--max-cols", type=int, default=8)
    args = parser.parse_args()

    for lang in ["en", "ru", "tk"] if args.lang == "all" else [args.lang]:
        levels_path = DEFAULT_OUT_DIR / lang / "levels.json"
        main_levels = json.loads(levels_path.read_text(encoding="utf-8"))["levels"]
        puzzles, rank_map = generate_daily(lang, args.seed, args.max_rows, args.max_cols, main_levels)
        validate(lang, puzzles, rank_map, args.max_rows, args.max_cols)

        out = DEFAULT_OUT_DIR / lang / "daily.json"
        out.write_text(
            json.dumps({"puzzles": [{"letters": p["letters"], "words": p["words"]} for p in puzzles]},
                       indent=1, ensure_ascii=False) + "\n",
            encoding="utf-8",
        )
        preview = DEFAULT_PREVIEW_DIR / lang / "daily_preview.txt"
        preview.parent.mkdir(parents=True, exist_ok=True)
        preview.write_text(render_preview(puzzles, rank_map), encoding="utf-8")
        print(f"[{lang}] OK: {len(puzzles)} daily puzzles -> {out}, preview: {preview}")


if __name__ == "__main__":
    main()
