#!/usr/bin/env python3
"""Generates multi-language word-wheel crossword levels (105 levels = 7 worlds x 15).

Reads per-language inputs from Tools/LevelGen/data/<lang>/:
  grid_words.txt   - base-form words ordered most common first (rank 1 = line 1)
  bonus_words.txt  - larger base-form dictionary for bonus words (3+ letters)
  blocklist.txt    - words excluded from grids, wheels, and bonus dictionary
  themes.json      - 7 world definitions (id, key, name, palette, words)

Writes (default --layout nested):
  Assets/Data/<lang>/levels.json
  Assets/Data/<lang>/words.txt
  Tools/LevelGen/out/<lang>/preview.txt
"""
from __future__ import annotations

import argparse
import json
import random
import sys
import unicodedata
from collections import Counter, defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
DATA_DIR = HERE / "data"
DEFAULT_OUT_DIR = ROOT / "Assets" / "Data"
DEFAULT_PREVIEW_DIR = HERE / "out"

MIN_LEN = 3
MAX_WHEEL_LEN = 7
BOARD_W, BOARD_H = 994, 749
# A rare short word looks like junk (SYA, KRYA, PALP), a rare long word just looks hard, so
# 3- and 4-letter grid words always come from the common end of the list.
SHORT_WORD_RANK_CAP = {3: 2500, 4: 6000}
MAX_CAP_SCALE = 6  # a world's rank cap may widen up to this many times when slots can't be filled

ALPHABETS: dict[str, set[str]] = {
    "en": set("ABCDEFGHIJKLMNOPQRSTUVWXYZ"),
    "ru": set("АБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ"),
    "tk": set("ABÇDEÄFGHIJŽKLMNŇOÖPRSŞTUÜWYÝZ"),
}

VALID_INPUT_CHARS: dict[str, set[str]] = {
    "en": ALPHABETS["en"] | set("abcdefghijklmnopqrstuvwxyz"),
    "ru": ALPHABETS["ru"] | set("абвгдежзийклмнопрстуфхцчшщъыьэюя"),
    "tk": ALPHABETS["tk"] | set("abçdeäfghijžklmnňoöprsştuüwyýz"),
}

# (world_num, level_count, min_wheel, max_wheel, min_words, max_words, rank_cap)
WORLD_SPECS: list[tuple[int, int, int, int, int, int, int]] = [
    (1, 15, 3, 4, 3, 4, 2000),
    (2, 15, 4, 5, 4, 5, 3000),
    (3, 15, 5, 5, 5, 6, 5000),
    (4, 15, 5, 6, 6, 7, 8000),
    (5, 15, 6, 6, 7, 8, 12000),
    (6, 15, 6, 7, 8, 9, 15000),
    (7, 15, 7, 7, 9, 10, 20000),
]


def normalize_word(raw: str, lang: str) -> str | None:
    """Normalize to Unicode NFC, fold ru Ё->Е, verify exact alphabet, return invariant uppercase."""
    w = unicodedata.normalize("NFC", raw.strip())
    if not w:
        return None
    if lang == "ru":
        w = w.replace("ё", "е").replace("Ё", "Е")
    valid = VALID_INPUT_CHARS[lang]
    if any(ch not in valid for ch in w):
        return None
    w = unicodedata.normalize("NFC", w.upper())
    if any(ch not in ALPHABETS[lang] for ch in w):
        return None
    return w


def read_word_lines(path: Path, lang: str, min_len: int = 1, max_len: int = 64) -> tuple[list[str], int]:
    """Read unique normalized words in file order; ignores # comments and trailing rank columns."""
    seen: set[str] = set()
    words: list[str] = []
    rejected = 0
    for line in path.read_text(encoding="utf-8").splitlines():
        s = line.strip()
        if not s or s.startswith("#"):
            continue
        token = s.split()[0]
        norm = normalize_word(token, lang)
        if norm is None:
            rejected += 1
            continue
        if not (min_len <= len(norm) <= max_len):
            continue
        if norm not in seen:
            seen.add(norm)
            words.append(norm)
    return words, rejected


def load_language_inputs(lang: str) -> tuple[list[str], set[str], set[str], list[dict]]:
    lang_dir = DATA_DIR / lang
    required = ["grid_words.txt", "bonus_words.txt", "blocklist.txt", "themes.json"]
    missing = [f for f in required if not (lang_dir / f).exists()]
    if missing:
        raise SystemExit(
            f"[{lang}] Missing input files in {lang_dir}: {', '.join(missing)}.\n"
            f"Run prepare_wordlists.py --lang {lang} or add the wordlists first."
        )

    block_list, _ = read_word_lines(lang_dir / "blocklist.txt", lang, min_len=1, max_len=64)
    blockset = set(block_list)

    grid_raw, grid_rej = read_word_lines(
        lang_dir / "grid_words.txt", lang, min_len=MIN_LEN, max_len=MAX_WHEEL_LEN
    )
    grid_words = [w for w in grid_raw if w not in blockset]

    bonus_raw, bonus_rej = read_word_lines(
        lang_dir / "bonus_words.txt", lang, min_len=MIN_LEN, max_len=MAX_WHEEL_LEN
    )
    bonus_set = (set(bonus_raw) | set(grid_words)) - blockset

    themes_data = json.loads((lang_dir / "themes.json").read_text(encoding="utf-8"))
    worlds = themes_data.get("worlds", [])
    if len(worlds) != len(WORLD_SPECS):
        raise SystemExit(f"[{lang}] themes.json must define {len(WORLD_SPECS)} worlds, found {len(worlds)}")

    for world in worlds:
        cleaned = []
        seen_t: set[str] = set()
        for raw_w in world.get("words", []):
            norm = normalize_word(raw_w, lang)
            if norm is None:
                raise SystemExit(f"[{lang}] Invalid theme word {raw_w!r} in world {world.get('id')}")
            if norm not in blockset and norm not in seen_t and MIN_LEN <= len(norm) <= MAX_WHEEL_LEN:
                seen_t.add(norm)
                cleaned.append(norm)
        world["words"] = cleaned

    if grid_rej or bonus_rej:
        print(
            f"[{lang}] Rejected out-of-alphabet tokens: grid={grid_rej}, bonus={bonus_rej}",
            file=sys.stderr,
        )

    return grid_words, bonus_set, blockset, worlds


# ---------- Crossword layout ----------

def try_place(
    grid: dict[tuple[int, int], tuple[str, set[bool]]],
    word: str,
    row: int,
    col: int,
    across: bool,
) -> int:
    dr, dc = (0, 1) if across else (1, 0)
    if (row - dr, col - dc) in grid or (row + dr * len(word), col + dc * len(word)) in grid:
        return -1
    crossings = 0
    for i, ch in enumerate(word):
        cell = (row + dr * i, col + dc * i)
        if cell in grid:
            letter, dirs = grid[cell]
            if letter != ch or across in dirs:
                return -1
            crossings += 1
        else:
            side1 = (cell[0] + dc, cell[1] + dr)
            side2 = (cell[0] - dc, cell[1] - dr)
            if side1 in grid or side2 in grid:
                return -1
    return crossings


def place_with_undo(
    grid: dict[tuple[int, int], tuple[str, set[bool]]],
    word: str,
    row: int,
    col: int,
    across: bool,
) -> list[tuple[tuple[int, int], tuple[str, set[bool]] | None]]:
    dr, dc = (0, 1) if across else (1, 0)
    undo: list[tuple[tuple[int, int], tuple[str, set[bool]] | None]] = []
    for i, ch in enumerate(word):
        cell = (row + dr * i, col + dc * i)
        prev = grid.get(cell)
        undo.append((cell, prev))
        if prev is None:
            grid[cell] = (ch, {across})
        else:
            grid[cell] = (prev[0], prev[1] | {across})
    return undo


def undo_place(
    grid: dict[tuple[int, int], tuple[str, set[bool]]],
    undo: list[tuple[tuple[int, int], tuple[str, set[bool]] | None]],
) -> None:
    for cell, prev in undo:
        if prev is None:
            del grid[cell]
        else:
            grid[cell] = prev


def bounds(grid: dict[tuple[int, int], tuple[str, set[bool]]]) -> tuple[int, int, int, int]:
    rows = [r for r, _ in grid]
    cols = [c for _, c in grid]
    min_r, max_r = min(rows), max(rows)
    min_c, max_c = min(cols), max(cols)
    return min_r, min_c, max_r - min_r + 1, max_c - min_c + 1


def layout_score(
    grid: dict[tuple[int, int], tuple[str, set[bool]]],
    max_rows: int,
    max_cols: int,
) -> float | None:
    _, _, rows, cols = bounds(grid)
    if rows > max_rows or cols > max_cols:
        return None
    box = min(BOARD_W / cols, BOARD_H / rows)
    return box - 0.05 * rows * cols


def build_layout(
    words: list[str],
    rng: random.Random,
    max_rows: int = 8,
    max_cols: int = 8,
    attempts: int = 48,
) -> list[tuple[str, int, int, bool]] | None:
    anchor = words[0]
    others = words[1:]
    best: list[tuple[str, int, int, bool]] | None = None
    best_score: float | None = None

    for attempt in range(attempts):
        start_across = (attempt % 2 == 0)
        if attempt < 2:
            order = [anchor] + sorted(others, key=len, reverse=True)
        else:
            order = [anchor] + sorted(
                others,
                key=lambda w: (-len(w) + rng.uniform(-1.5, 1.5), rng.random()),
            )

        grid: dict[tuple[int, int], tuple[str, set[bool]]] = {}
        placed: dict[str, tuple[int, int, bool]] = {}
        place_with_undo(grid, order[0], 0, 0, start_across)
        placed[order[0]] = (0, 0, start_across)
        budget = [200]

        def dfs(idx: int) -> bool:
            if idx == len(order):
                return True
            if budget[0] <= 0:
                return False
            budget[0] -= 1

            word = order[idx]
            options: list[tuple[float, int, int, bool]] = []
            seen_pos: set[tuple[int, int, bool]] = set()
            existing_rows = [gr for gr, _ in grid]
            existing_cols = [gc for _, gc in grid]
            g_min_r, g_max_r = min(existing_rows), max(existing_rows)
            g_min_c, g_max_c = min(existing_cols), max(existing_cols)

            for (r, c), (letter, _) in grid.items():
                for i, ch in enumerate(word):
                    if ch != letter:
                        continue
                    for across in (True, False):
                        row, col = (r, c - i) if across else (r - i, c)
                        if (row, col, across) in seen_pos:
                            continue
                        seen_pos.add((row, col, across))
                        crossings = try_place(grid, word, row, col, across)
                        if crossings <= 0:
                            continue
                        dr, dc = (0, 1) if across else (1, 0)
                        end_r = row + dr * (len(word) - 1)
                        end_c = col + dc * (len(word) - 1)
                        h = max(g_max_r, row, end_r) - min(g_min_r, row, end_r) + 1
                        w = max(g_max_c, col, end_c) - min(g_min_c, col, end_c) + 1
                        if h > max_rows or w > max_cols:
                            continue
                        box = min(BOARD_W / w, BOARD_H / h)
                        sc = box - 0.05 * h * w + crossings * 1.5 + rng.random() * 0.4
                        options.append((sc, row, col, across))

            if not options:
                return False
            options.sort(reverse=True)
            for _, row, col, across in options[:4]:
                undo = place_with_undo(grid, word, row, col, across)
                placed[word] = (row, col, across)
                if dfs(idx + 1):
                    return True
                del placed[word]
                undo_place(grid, undo)
            return False

        if dfs(1):
            sc = layout_score(grid, max_rows, max_cols)
            if sc is not None and (best_score is None or sc > best_score):
                min_r, min_c, _, _ = bounds(grid)
                best = [
                    (w, placed[w][0] - min_r, placed[w][1] - min_c, placed[w][2])
                    for w in words
                ]
                best_score = sc

    return best


# ---------- Word matching & scoring ----------

def build_word_index(
    words: list[str] | set[str], lang: str
) -> tuple[dict[str, int], dict[str, Counter[str]], dict[int, list[tuple[str, int, Counter[str]]]]]:
    char_bit = {ch: 1 << i for i, ch in enumerate(sorted(ALPHABETS[lang]))}
    masks: dict[str, int] = {}
    counts: dict[str, Counter[str]] = {}
    by_len: dict[int, list[tuple[str, int, Counter[str]]]] = defaultdict(list)

    for w in words:
        m = 0
        for ch in w:
            m |= char_bit[ch]
        cnt = Counter(w)
        masks[w] = m
        counts[w] = cnt
        by_len[len(w)].append((w, m, cnt))
    return masks, counts, by_len


def fits(word_cnt: Counter[str], wheel_cnt: Counter[str]) -> bool:
    return all(wheel_cnt.get(ch, 0) >= n for ch, n in word_cnt.items())


def find_subwords(
    wheel_len: int,
    wheel_mask: int,
    wheel_cnt: Counter[str],
    by_len: dict[int, list[tuple[str, int, Counter[str]]]],
    exclude: set[str],
    max_rank: int | None = None,
    rank_map: dict[str, int] | None = None,
) -> list[str]:
    out: list[str] = []
    for length in range(MIN_LEN, wheel_len + 1):
        for w, m, cnt in by_len.get(length, ()):
            if (m & wheel_mask) != m:
                continue
            if w in exclude:
                continue
            if max_rank is not None and rank_map is not None and rank_map[w] >= min(
                max_rank, SHORT_WORD_RANK_CAP.get(length, max_rank)
            ):
                continue
            if fits(cnt, wheel_cnt):
                out.append(w)
    if rank_map is not None:
        out.sort(key=lambda w: rank_map[w])
    return out


def difficulty_score(wheel_len: int, words: list[str], rank_map: dict[str, int]) -> float:
    n = len(words)
    longest = max(len(w) for w in words)
    avg_len = sum(len(w) for w in words) / n
    rarest = max(rank_map[w] for w in words)
    avg_rank = sum(rank_map[w] for w in words) / n
    return (
        wheel_len * 10000.0
        + n * 1200.0
        + longest * 200.0
        + avg_len * 50.0
        + rarest * 0.25
        + avg_rank * 0.15
    )


def slot_pairs(world_num: int, slot_idx: int) -> list[tuple[int, int]]:
    """Return ordered (wheel_len, target_words) preferences inside the world's envelope."""
    if world_num == 1:
        if slot_idx < 3:
            return [(3, 3), (4, 3), (4, 4)]
        if slot_idx < 8:
            return [(4, 3), (4, 4), (3, 3)]
        return [(4, 4), (4, 3)]
    if world_num == 2:
        if slot_idx < 5:
            return [(4, 4), (5, 4), (4, 5)]
        if slot_idx < 10:
            return [(5, 4), (4, 5), (5, 5), (4, 4)]
        return [(5, 5), (5, 4), (4, 5)]
    if world_num == 3:
        if slot_idx < 8:
            return [(5, 5), (5, 6)]
        return [(5, 6), (5, 5)]
    if world_num == 4:
        if slot_idx < 5:
            return [(5, 6), (6, 6), (6, 7)]
        if slot_idx < 10:
            return [(6, 6), (6, 7), (5, 7), (5, 6)]
        return [(6, 7), (6, 6), (5, 7)]
    if world_num == 5:
        if slot_idx < 8:
            return [(6, 7), (6, 8)]
        return [(6, 8), (6, 7)]
    if world_num == 6:
        if slot_idx < 5:
            return [(6, 8), (7, 8), (6, 9)]
        if slot_idx < 10:
            return [(7, 8), (6, 9), (7, 9), (6, 8)]
        return [(7, 9), (7, 8), (6, 9)]
    # world_num == 7
    if slot_idx < 8:
        return [(7, 9), (7, 10)]
    return [(7, 10), (7, 9)]


# ---------- Generation ----------

def try_build_level(
    lang: str,
    world_num: int,
    slot_idx: int,
    wheel_len: int,
    target_words: int,
    cap: int,
    theme_words: set[str],
    common: list[str],
    rank_map: dict[str, int],
    masks: dict[str, int],
    counts: dict[str, Counter[str]],
    by_len: dict[int, list[tuple[str, int, Counter[str]]]],
    used_words: set[str],
    used_wheels: set[str],
    rng: random.Random,
    max_rows: int,
    max_cols: int,
    max_score_exclusive: float | None = None,
) -> dict | None:
    effective_cap = min(cap, len(common))
    # Early slots favor common words; late slots allow moderately rarer words so next world gets a breather.
    if slot_idx <= 2:
        desired_rank = int(effective_cap * 0.12)
    elif slot_idx >= 11:
        desired_rank = int(effective_cap * (0.60 + 0.25 * (slot_idx - 11) / 3.0))
    else:
        desired_rank = int(effective_cap * (0.20 + 0.40 * (slot_idx - 2) / 9.0))

    candidates = [
        w
        for w, _, _ in by_len.get(wheel_len, ())
        if rank_map[w] < cap and w not in used_words and "".join(sorted(w)) not in used_wheels
    ]
    if not candidates:
        return None

    theme_cands = [w for w in candidates if w in theme_words]
    other_cands = [w for w in candidates if w not in theme_words]

    theme_cands.sort(key=lambda w: abs(rank_map[w] - desired_rank))
    other_cands.sort(key=lambda w: abs(rank_map[w] - desired_rank))

    ordered_groups = [
        (True, theme_cands[:60]),
        (False, other_cands[:80]),
    ]

    for is_theme_group, group in ordered_groups:
        best_choice = None
        tested = 0
        for base in group:
            subwords = find_subwords(
                wheel_len=wheel_len,
                wheel_mask=masks[base],
                wheel_cnt=counts[base],
                by_len=by_len,
                exclude=used_words | {base},
                max_rank=cap,
                rank_map=rank_map,
            )
            if len(subwords) < target_words - 1:
                continue

            subwords_ordered = sorted(subwords, key=lambda w: abs(rank_map[w] - desired_rank))
            pool = subwords_ordered[:22]
            candidate_sets: list[list[str]] = [[base] + pool[: target_words - 1]]
            if len(pool) > target_words - 1:
                for _ in range(5):
                    sample = rng.sample(pool, target_words - 1)
                    sample.sort(key=lambda w: rank_map[w])
                    candidate_sets.append([base] + sample)

            placements = None
            chosen_words = None
            for word_set in candidate_sets:
                placements = build_layout(
                    word_set, rng, max_rows=max_rows, max_cols=max_cols, attempts=44
                )
                if placements is not None:
                    chosen_words = [w for w, *_ in placements]
                    break

            tested += 1
            if placements is None or chosen_words is None:
                continue

            sc = difficulty_score(wheel_len, chosen_words, rank_map)
            if max_score_exclusive is not None and sc >= max_score_exclusive:
                continue

            rank_err = abs(
                sum(rank_map[w] for w in chosen_words) / len(chosen_words) - desired_rank
            )
            if best_choice is None or rank_err < best_choice[0]:
                best_choice = (rank_err, sc, base, placements, is_theme_group)

            if tested >= 25 and best_choice is not None:
                break

        if best_choice is not None:
            _, sc, base, placements, used_theme = best_choice
            wheel_chars = list(base)
            target_set = {w for w, *_ in placements}
            for _ in range(80):
                if "".join(wheel_chars) not in target_set:
                    break
                rng.shuffle(wheel_chars)

            return {
                "world": world_num,
                "anchor": base,
                "is_theme": used_theme,
                "score": sc,
                "letters": "".join(wheel_chars),
                "words": [
                    {"word": w, "row": r, "col": c, "across": a}
                    for w, r, c, a in placements
                ],
            }

    return None


def generate_language(
    lang: str,
    seed: int,
    max_rows: int,
    max_cols: int,
) -> tuple[list[dict], list[dict], set[str], set[str], dict[str, int], list[dict]]:
    common, bonus_dict, blockset, worlds_meta = load_language_inputs(lang)
    rank_map = {w: i for i, w in enumerate(common)}
    masks, counts, by_len = build_word_index(common, lang)
    _, bonus_counts, bonus_by_len = build_word_index(bonus_dict, lang)
    rng = random.Random(seed)

    used_words: set[str] = set()
    used_wheels: set[str] = set()
    world_buckets: list[list[dict]] = []
    prev_world_max_score: float | None = None

    def build_slot(world_num, slot_idx, min_w, max_w, min_n, max_n, cap, need_breather):
        for wheel_len, target_words in slot_pairs(world_num, slot_idx):
            if not (min_w <= wheel_len <= max_w and min_n <= target_words <= max_n):
                continue
            built = try_build_level(
                lang=lang,
                world_num=world_num,
                slot_idx=slot_idx,
                wheel_len=wheel_len,
                target_words=target_words,
                cap=cap,
                theme_words=theme_words,
                common=common,
                rank_map=rank_map,
                masks=masks,
                counts=counts,
                by_len=by_len,
                used_words=used_words,
                used_wheels=used_wheels,
                rng=rng,
                max_rows=max_rows,
                max_cols=max_cols,
                max_score_exclusive=prev_world_max_score if need_breather else None,
            )
            if built is not None:
                return built
        return None

    for w_idx, (world_num, count, min_w, max_w, min_n, max_n, base_cap) in enumerate(WORLD_SPECS):
        theme_words = set(worlds_meta[w_idx]["words"])
        bucket: list[dict] = []
        cap = base_cap

        for slot_idx in range(count):
            need_breather = (w_idx > 0 and slot_idx == 0)
            built = None
            while True:
                built = build_slot(world_num, slot_idx, min_w, max_w, min_n, max_n, cap, need_breather)
                if built is None and need_breather:
                    # The breather (easier than the previous world's finale) is a preference;
                    # widening the cap can't help it, since rarer words only raise the score.
                    built = build_slot(world_num, slot_idx, min_w, max_w, min_n, max_n, cap, False)
                # Languages with fewer short anagrams (only base forms count) run out of
                # common candidates; widen the pool for the rest of this world and retry.
                if built is not None or cap >= min(base_cap * MAX_CAP_SCALE, len(common)):
                    break
                cap = min(int(cap * 1.25), len(common))
                print(f"[{lang}] World {world_num} slot {slot_idx + 1}: widening rank cap to {cap}", file=sys.stderr)

            if built is None:
                raise SystemExit(
                    f"[{lang}] Failed generating World {world_num} slot {slot_idx + 1}/{count} "
                    f"(wheel {min_w}-{max_w}, words {min_n}-{max_n}, pool cap {cap}, "
                    f"available words in cap: {min(cap, len(common))}).\n"
                    f"Expand grid_words.txt for {lang} or verify base-form coverage."
                )

            built["cap"] = cap
            for item in built["words"]:
                used_words.add(item["word"])
            used_wheels.add("".join(sorted(built["letters"])))
            bucket.append(built)

        bucket.sort(key=lambda lv: lv["score"])
        prev_world_max_score = bucket[-1]["score"]
        world_buckets.append(bucket)

    # Attach bonus words for validation & preview, and flatten to 105 levels
    char_bit = {ch: 1 << i for i, ch in enumerate(sorted(ALPHABETS[lang]))}
    all_meta_levels: list[dict] = []
    for bucket in world_buckets:
        for lv in bucket:
            wheel = lv["letters"]
            w_mask = 0
            for ch in wheel:
                w_mask |= char_bit[ch]
            w_cnt = Counter(wheel)
            grid_word_set = {item["word"] for item in lv["words"]}
            bonus = find_subwords(
                wheel_len=len(wheel),
                wheel_mask=w_mask,
                wheel_cnt=w_cnt,
                by_len=bonus_by_len,
                exclude=grid_word_set | blockset,
            )
            bonus.sort()
            lv["bonus"] = bonus
            all_meta_levels.append(lv)

    public_levels = [
        {"letters": lv["letters"], "words": lv["words"]}
        for lv in all_meta_levels
    ]
    accepted_words = (bonus_dict | used_words) - blockset
    return public_levels, all_meta_levels, accepted_words, blockset, rank_map, worlds_meta


# ---------- Strict Validator ----------

def validate_levels(
    lang: str,
    public_levels: list[dict],
    meta_levels: list[dict],
    accepted_words: set[str],
    bonus_dict: set[str],
    blockset: set[str],
    rank_map: dict[str, int],
    max_rows: int,
    max_cols: int,
) -> None:
    expected_total = sum(spec[1] for spec in WORLD_SPECS)
    assert len(public_levels) == expected_total, f"[{lang}] Expected {expected_total} levels, got {len(public_levels)}"
    assert len(meta_levels) == expected_total

    alphabet = ALPHABETS[lang]
    seen_grid_words: set[str] = set()
    seen_wheel_sets: set[str] = set()

    # Check words.txt alphabet & normalization
    for w in accepted_words:
        assert w == unicodedata.normalize("NFC", w), f"[{lang}] Non-NFC accepted word: {w!r}"
        assert len(w) >= MIN_LEN, f"[{lang}] Accepted word too short: {w!r}"
        assert w not in blockset, f"[{lang}] Blocklisted word in accepted list: {w!r}"
        assert all(ch in alphabet for ch in w), f"[{lang}] Invalid chars in accepted word: {w!r}"
        if lang == "ru":
            assert "Ё" not in w and "ё" not in w, f"[{lang}] Unnormalized Ё in accepted word: {w!r}"

    idx = 0
    prev_world_end_score: float | None = None

    for world_num, count, min_w, max_w, min_n, max_n, cap in WORLD_SPECS:
        world_scores: list[float] = []

        for _ in range(count):
            pub = public_levels[idx]
            meta = meta_levels[idx]
            lv_num = idx + 1
            idx += 1

            wheel = pub["letters"]
            assert wheel == unicodedata.normalize("NFC", wheel), f"[{lang}] L{lv_num}: non-NFC wheel"
            assert all(ch in alphabet for ch in wheel), f"[{lang}] L{lv_num}: invalid wheel chars {wheel!r}"
            assert min_w <= len(wheel) <= max_w, (
                f"[{lang}] L{lv_num}: wheel len {len(wheel)} outside [{min_w}, {max_w}]"
            )

            wheel_sig = "".join(sorted(wheel))
            assert wheel_sig not in seen_wheel_sets, f"[{lang}] L{lv_num}: duplicate wheel letter set {wheel_sig}"
            seen_wheel_sets.add(wheel_sig)
            wheel_cnt = Counter(wheel)

            words_info = pub["words"]
            assert min_n <= len(words_info) <= max_n, (
                f"[{lang}] L{lv_num}: word count {len(words_info)} outside [{min_n}, {max_n}]"
            )

            local_words: set[str] = set()
            grid: dict[tuple[int, int], str] = {}
            expected_runs: set[tuple[str, int, int, bool]] = set()
            has_full_wheel_word = False

            for item in words_info:
                w = item["word"]
                r = item["row"]
                c = item["col"]
                across = item["across"]

                assert w == unicodedata.normalize("NFC", w), f"[{lang}] L{lv_num}: non-NFC word {w!r}"
                assert all(ch in alphabet for ch in w), f"[{lang}] L{lv_num}: invalid chars in {w!r}"
                assert len(w) >= MIN_LEN, f"[{lang}] L{lv_num}: word too short {w!r}"
                assert w not in blockset, f"[{lang}] L{lv_num}: blocklisted word {w!r}"
                assert w in rank_map and rank_map[w] < meta["cap"], (
                    f"[{lang}] L{lv_num}: word {w!r} outside frequency cap {meta['cap']}"
                )
                assert w not in local_words, f"[{lang}] L{lv_num}: duplicate word {w!r} in grid"
                assert w not in seen_grid_words, f"[{lang}] L{lv_num}: grid word {w!r} reused across levels"
                assert fits(Counter(w), wheel_cnt), f"[{lang}] L{lv_num}: {w!r} cannot be formed from {wheel!r}"
                assert r >= 0 and c >= 0 and isinstance(across, bool), f"[{lang}] L{lv_num}: invalid placement"

                if len(w) == len(wheel) and Counter(w) == wheel_cnt:
                    has_full_wheel_word = True

                local_words.add(w)
                seen_grid_words.add(w)
                expected_runs.add((w, r, c, across))

                for i, ch in enumerate(w):
                    cell = (r, c + i) if across else (r + i, c)
                    if cell in grid:
                        assert grid[cell] == ch, f"[{lang}] L{lv_num}: clash at {cell}: {grid[cell]} vs {ch}"
                    grid[cell] = ch

            assert has_full_wheel_word, f"[{lang}] L{lv_num}: missing anchor using all wheel letters"

            # Bounding box check (e.g., 8x8)
            rows = [r for r, _ in grid]
            cols = [c for _, c in grid]
            h = max(rows) - min(rows) + 1
            w_span = max(cols) - min(cols) + 1
            assert h <= max_rows and w_span <= max_cols, (
                f"[{lang}] L{lv_num}: grid {h}x{w_span} exceeds {max_rows}x{max_cols}"
            )

            # Stray adjacent-letter / extra-word check
            found_runs: set[tuple[str, int, int, bool]] = set()
            for across in (True, False):
                for r, c in grid:
                    prev = (r, c - 1) if across else (r - 1, c)
                    if prev in grid:
                        continue
                    run_chars = []
                    rr, cc = r, c
                    while (rr, cc) in grid:
                        run_chars.append(grid[(rr, cc)])
                        rr, cc = (rr, cc + 1) if across else (rr + 1, cc)
                    if len(run_chars) >= 2:
                        found_runs.add(("".join(run_chars), r, c, across))
            assert found_runs == expected_runs, (
                f"[{lang}] L{lv_num}: stray or missing words {found_runs ^ expected_runs}"
            )

            # Connectedness check
            start = next(iter(grid))
            seen_cells = {start}
            stack = [start]
            while stack:
                cr, cc = stack.pop()
                for nb in ((cr + 1, cc), (cr - 1, cc), (cr, cc + 1), (cr, cc - 1)):
                    if nb in grid and nb not in seen_cells:
                        seen_cells.add(nb)
                        stack.append(nb)
            assert len(seen_cells) == len(grid), f"[{lang}] L{lv_num}: disconnected grid"

            # Bonus words check
            for bw in meta["bonus"]:
                assert len(bw) >= MIN_LEN
                assert bw in bonus_dict and bw in accepted_words
                assert bw not in local_words and bw not in blockset
                assert fits(Counter(bw), wheel_cnt)

            world_scores.append(meta["score"])

        # Smooth ramp inside world & breather between worlds
        for i in range(1, len(world_scores)):
            assert world_scores[i - 1] <= world_scores[i], (
                f"[{lang}] World {world_num}: difficulty decreased at slot {i + 1}"
            )
        if prev_world_end_score is not None and world_scores[0] >= prev_world_end_score:
            print(
                f"[{lang}] Note: World {world_num} L1 ({world_scores[0]:.1f}) is not easier than "
                f"World {world_num - 1} L{count} ({prev_world_end_score:.1f})",
                file=sys.stderr,
            )
        prev_world_end_score = world_scores[-1]


# ---------- Output & Plain-Text Previews ----------

def render_preview(
    lang: str,
    meta_levels: list[dict],
    rank_map: dict[str, int],
    worlds_meta: list[dict],
) -> str:
    lines: list[str] = []
    idx = 0
    for w_idx, (world_num, count, *_rest) in enumerate(WORLD_SPECS):
        w_name = worlds_meta[w_idx]["name"]
        lines.append("=" * 76)
        lines.append(f"LANGUAGE: {lang.upper()} | WORLD {world_num}/{len(WORLD_SPECS)}: {w_name} ({count} levels)")
        lines.append("=" * 76)
        lines.append("")

        for slot_idx in range(count):
            lv = meta_levels[idx]
            lv_num = idx + 1
            idx += 1

            grid: dict[tuple[int, int], str] = {}
            for item in lv["words"]:
                r, c, across, word = item["row"], item["col"], item["across"], item["word"]
                for i, ch in enumerate(word):
                    grid[(r, c + i) if across else (r + i, c)] = ch

            max_r = max(r for r, _ in grid)
            max_c = max(c for _, c in grid)
            tag = "THEME" if lv["is_theme"] else "POOL"
            wheel_disp = "-".join(lv["letters"])
            lines.append(
                f"--- Level {lv_num:3} (W{world_num}.{slot_idx + 1:02}) | Wheel: {wheel_disp} | "
                f"Anchor: {lv['anchor']} [{tag}] | Grid: {max_r + 1}x{max_c + 1} | "
                f"Score: {lv['score']:.1f} ---"
            )
            for r in range(max_r + 1):
                row_str = " ".join(grid.get((r, c), ".") for c in range(max_c + 1))
                lines.append("  " + row_str)
            grid_desc = ", ".join(f"{it['word']}(#{rank_map[it['word']] + 1})" for it in lv["words"])
            lines.append(f"Grid words ({len(lv['words'])}): {grid_desc}")
            bonus_list = lv["bonus"]
            lines.append(
                f"Bonus words ({len(bonus_list)}): "
                + (", ".join(bonus_list) if bonus_list else "(none)")
            )
            lines.append("")

    return "\n".join(lines)


def resolve_output_paths(
    lang: str, out_dir: Path, preview_dir: Path, layout: str
) -> tuple[Path, Path, Path]:
    if layout == "nested":
        return (
            out_dir / lang / "levels.json",
            out_dir / lang / "words.txt",
            preview_dir / lang / "preview.txt",
        )
    if layout == "flat":
        return (
            out_dir / f"levels_{lang}.json",
            out_dir / f"words_{lang}.txt",
            preview_dir / f"preview_{lang}.txt",
        )
    return (
        out_dir / "levels.json",
        out_dir / "words.txt",
        preview_dir / "preview.txt",
    )


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate en/ru/tk word-wheel crossword levels.")
    parser.add_argument("--lang", choices=["en", "ru", "tk", "all"], default="all")
    parser.add_argument("--seed", type=int, default=42)
    parser.add_argument("--max-rows", type=int, default=8)
    parser.add_argument("--max-cols", type=int, default=8)
    parser.add_argument("--layout", choices=["nested", "flat", "legacy"], default="nested")
    parser.add_argument("--out-dir", type=Path, default=DEFAULT_OUT_DIR)
    parser.add_argument("--preview-dir", type=Path, default=DEFAULT_PREVIEW_DIR)
    args = parser.parse_args()

    langs = ["en", "ru", "tk"] if args.lang == "all" else [args.lang]
    if args.layout == "legacy" and len(langs) > 1:
        raise SystemExit("--layout legacy only supports a single --lang at a time")

    for lang in langs:
        _, bonus_dict, _, _ = load_language_inputs(lang)
        public_levels, meta_levels, accepted_words, blockset, rank_map, worlds_meta = generate_language(
            lang=lang,
            seed=args.seed,
            max_rows=args.max_rows,
            max_cols=args.max_cols,
        )
        validate_levels(
            lang=lang,
            public_levels=public_levels,
            meta_levels=meta_levels,
            accepted_words=accepted_words,
            bonus_dict=bonus_dict,
            blockset=blockset,
            rank_map=rank_map,
            max_rows=args.max_rows,
            max_cols=args.max_cols,
        )

        levels_out, words_out, preview_out = resolve_output_paths(
            lang, args.out_dir, args.preview_dir, args.layout
        )
        levels_out.parent.mkdir(parents=True, exist_ok=True)
        words_out.parent.mkdir(parents=True, exist_ok=True)
        preview_out.parent.mkdir(parents=True, exist_ok=True)

        words_out.write_text("\n".join(sorted(accepted_words)) + "\n", encoding="utf-8")
        levels_out.write_text(
            json.dumps({"levels": public_levels}, indent=1, ensure_ascii=False) + "\n",
            encoding="utf-8",
        )
        preview_out.write_text(
            render_preview(lang, meta_levels, rank_map, worlds_meta),
            encoding="utf-8",
        )

        theme_hits = sum(1 for lv in meta_levels if lv["is_theme"])
        print(
            f"[{lang}] OK: {len(public_levels)} levels ({theme_hits} theme anchors), "
            f"{len(accepted_words)} words -> {levels_out}, {words_out}, preview: {preview_out}"
        )


if __name__ == "__main__":
    main()