#!/usr/bin/env python3
"""Generates the game's word data from 10000-english.txt (most common words first).

Writes:
  Assets/Data/words.txt   - every word the game accepts (grid words and bonus words)
  Assets/Data/levels.json - the levels; Tools > Build Game turns them into level assets

Difficulty comes from the list's frequency order: a word near the top is one most players
know. Levels get more letters and more words as they go, and may use rarer words. A word
is a grid word in at most one level; it can still be a bonus word anywhere.

Run from the project root:  python3 Tools/LevelGen/make_levels.py [--levels 20]
The output is deterministic, so re-running without changes produces the same levels.
"""
import argparse
import json
import random
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
FREQUENCY_LIST = HERE / "10000-english.txt"
SYSTEM_DICT = Path("/usr/share/dict/web2")  # Webster's 2nd (macOS): many words, but no plurals
PROPER_NAMES = Path("/usr/share/dict/propernames")
WORDS_OUT = ROOT / "Assets/Data/words.txt"
LEVELS_OUT = ROOT / "Assets/Data/levels.json"

MIN_LEN, MAX_LEN = 3, 7

# Real words from the frequency list that the system dictionary lacks (it's from 1934).
EXTRA_WORDS = set("""
online email emails box boxes boxed women held feet paid catalog desktop heard began became
proud cafe anytime okay modem airline avatar metro bio demo euro euros laptop laptops byte bytes
theatre colour colours centre centres licence pixel pixels cookie analog decor toolbar intro
inkjet podcast plugin plugins artwork combo anymore dialog ebook ebooks mega cyber techno nano
retro startup seafood harbour knives newbie disco makeup rehab condo condos scuba pasta inbox
numeric fridge favour metres fibre blond toolkit webcam webpage promo expo indie eco reggae
prepaid airfare quizzes carb hang mom moms blog blogs blogger offline website oops
""".split())

# Never accepted, as grid words or bonus words.
BLOCKED = set("""
porn porno xxx milf milfs fuck fucked fucking shit cunt sex sexy sexo sexual nude nudes naked
anal hentai shemale blowjob cumshot bukkake tranny upskirt busty dicke nutten titten bbw bdsm
handjob livesex sexcam slut sluts whore cock cocks dick dicks pussy tits boob boobs penis
vagina erotic orgy dildo dildos horny booty butt butts babe babes bondage fetish fisting voyeur
incest thongs panties nipples pissing piss sucking suck deviant cum viagra cialis xanax valium
adipex ambien prozac zoloft levitra ultram paxil rape raped nazi nazis bitch bastard negro
""".split())

# Abbreviations and fragments the system dictionary happens to list. Not words in this game.
NOT_WORDS = set("""
non san mar mon tue est mac pst dev vol des ave con ups ref iso res ing med sri lan cal lat sur
rev aka ins opt dos gen tri alt pos ist das mem gif ons ide geo neo nat ver dis ser nam foo sig
soc sie bon mas kai dom cos pac mil sao pas sas ala cas dow pix abu leu mae sen cho ids yrs til
asp reg rep amp par biz los thats dont hist para semi meta admin specs setup login
""".split())

# Real words that make poor grid words: names, brands, places, web jargon, grim topics.
# They still count as bonus words.
NOT_TARGETS = set("""
york june mary mike jack hong dell eric tony jeff jean alan jane char kent ross anna nova rick
marc mars harry peter smith kelly henry james larry roger kerry terry jerry laura billy nancy
jimmy barry ralph carol randy donna colin bobby tommy perry blair mason lewis clark martin
morgan steven nelson carter graham wright collins parker cooper vincent warner morris rogers
turner murphy miller jordan potter warren fisher sierra tiffany apache paris japan wales chile
costa leeds berlin brazil russia boston canada finland jersey orleans panama guinea angeles
montana oracle python yahoo cisco adobe honda kodak delta gamma alpha sigma omega vista ebony
dodge excel poker anime manga acrobat safari mercury china march may will bill mark rose
casino casinos betting gambling torture suicide killing killed killer kill murder weapon weapons
violent crime crimes drunk drug drugs death deaths dead died dying gun guns war wars bomb
virgin mature amateur breast breasts teen teens adult adults dating hell damn crap jew jews
satan gay gays lesbian lesbians ass tit tits bra cox pee gnu thy psi phi chi web blog blogs
email emails online offline website blogger login post posts forum forums user users ebook
ebooks modem pixel pixels cookie cookies plugin plugins toolbar podcast webcam inkjet laptop
laptops proxy cache byte bytes thread threads server servers browse browser admin kernel
""".split())


def stems(word):
    """Possible base forms of an inflected word (books -> book, used -> use, ...)."""
    out = []
    if word.endswith("ies"):
        out.append(word[:-3] + "y")
    if word.endswith("es"):
        out.append(word[:-2])
    if word.endswith("s"):
        out.append(word[:-1])
    for suffix in ("ed", "ing", "er", "est"):
        if word.endswith(suffix):
            base = word[: -len(suffix)]
            out += [base, base + "e"]
            if len(base) > 2 and base[-1] == base[-2]:
                out.append(base[:-1])  # stopped -> stop
            if base.endswith("i"):
                out.append(base[:-1] + "y")  # tried -> try
    return out


def plural(word):
    if word.endswith(("s", "x", "z", "ch", "sh")):
        return word + "es"
    if word.endswith("y") and word[-2:-1] not in ("a", "e", "i", "o", "u"):
        return word[:-1] + "ies"
    return word + "s"


def load_words():
    """Returns (grid word candidates, easiest first; every accepted word)."""
    system = SYSTEM_DICT.read_text().split()
    lowercase = {w for w in system if w.isalpha() and w.islower()} - NOT_WORDS
    names = {w.lower() for w in PROPER_NAMES.read_text().split()}

    common = []
    for line in FREQUENCY_LIST.read_text().split():
        w = line.strip().lower()
        if not (MIN_LEN <= len(w) <= MAX_LEN and w.isalpha()) or w in BLOCKED or w in NOT_WORDS:
            continue
        # Names and abbreviations (usa, pdf, john) aren't in the dictionary in lowercase.
        if w in EXTRA_WORDS or w in lowercase or any(s in lowercase for s in stems(w)):
            common.append(w)

    accepted = set(common)
    for w in lowercase:
        if MIN_LEN <= len(w) <= MAX_LEN:
            accepted.add(w)
        p = plural(w)
        if len(w) >= 2 and MIN_LEN <= len(p) <= MAX_LEN:
            accepted.add(p)  # the system dictionary has no plurals; "nets" should count
    accepted -= BLOCKED | NOT_WORDS

    targets = [w for w in common if w not in NOT_TARGETS and w not in names]
    return targets, accepted


# ---------- Crossword layout ----------

def try_place(grid, word, row, col, across):
    """Returns the number of crossings if the word fits without touching other words
    side by side, else -1. grid maps (row, col) -> (letter, set of directions)."""
    dr, dc = (0, 1) if across else (1, 0)
    if (row - dr, col - dc) in grid or (row + dr * len(word), col + dc * len(word)) in grid:
        return -1  # would extend another word
    crossings = 0
    for i, ch in enumerate(word):
        cell = (row + dr * i, col + dc * i)
        if cell in grid:
            letter, dirs = grid[cell]
            if letter != ch or across in dirs:
                return -1
            crossings += 1
        else:
            # A new letter must not sit beside another letter, or it would form a stray word.
            side1 = (cell[0] + dc, cell[1] + dr)
            side2 = (cell[0] - dc, cell[1] - dr)
            if side1 in grid or side2 in grid:
                return -1
    return crossings


def place(grid, word, row, col, across):
    dr, dc = (0, 1) if across else (1, 0)
    for i, ch in enumerate(word):
        cell = (row + dr * i, col + dc * i)
        letter, dirs = grid.get(cell, (ch, set()))
        grid[cell] = (letter, dirs | {across})


def bounds(grid):
    rows = [r for r, _ in grid]
    cols = [c for _, c in grid]
    return min(rows), min(cols), max(rows) - min(rows) + 1, max(cols) - min(cols) + 1


# The board area is about 994 x 749 canvas units, so wider layouts get bigger boxes.
BOARD_W, BOARD_H = 994, 749
MAX_ROWS, MAX_COLS = 8, 9


def layout_score(grid):
    _, _, rows, cols = bounds(grid)
    if rows > MAX_ROWS or cols > MAX_COLS:
        return None
    box = min(BOARD_W / cols, BOARD_H / rows)
    return box - 0.01 * rows * cols  # bigger boxes first, then the more compact grid


def build_layout(words, rng, attempts=60):
    """Greedy crossword builder: longest word first, every other word crossing one already
    placed. Several shuffled attempts; returns the placements with the biggest boxes."""
    best, best_score = None, None
    for attempt in range(attempts):
        order = sorted(words, key=lambda w: (-len(w), rng.random())) if attempt else sorted(words, key=len, reverse=True)
        grid = {}
        placed = {}
        place(grid, order[0], 0, 0, True)
        placed[order[0]] = (0, 0, True)
        ok = True
        for word in order[1:]:
            options = []
            for (r, c), (letter, _) in list(grid.items()):
                for i, ch in enumerate(word):
                    if ch != letter:
                        continue
                    for across in (True, False):
                        row, col = (r, c - i) if across else (r - i, c)
                        crossings = try_place(grid, word, row, col, across)
                        if crossings > 0:
                            trial = dict(grid)
                            place(trial, word, row, col, across)
                            score = layout_score(trial)
                            if score is not None:
                                options.append((score + crossings + rng.random() * 0.5, row, col, across))
            if not options:
                ok = False
                break
            _, row, col, across = max(options)
            place(grid, word, row, col, across)
            placed[word] = (row, col, across)
        if not ok:
            continue
        score = layout_score(grid)
        if best_score is None or score > best_score:
            min_r, min_c, _, _ = bounds(grid)
            # Keep the caller's word order (easiest first); normalise to a top-left of (0, 0).
            best = [(w, placed[w][0] - min_r, placed[w][1] - min_c, placed[w][2]) for w in words]
            best_score = score
    return best


def verify(placements):
    """Independent check: every run of 2+ letters in the grid must be exactly one of the
    words, and the grid must be connected."""
    grid = {}
    for word, row, col, across in placements:
        for i, ch in enumerate(word):
            cell = (row, col + i) if across else (row + i, col)
            assert grid.get(cell, ch) == ch, f"clash at {cell}"
            grid[cell] = ch
    expected = {(w, r, c, a) for w, r, c, a in placements}
    found = set()
    for across in (True, False):
        for (r, c) in grid:
            prev = (r, c - 1) if across else (r - 1, c)
            if prev in grid:
                continue
            run = ""
            rr, cc = r, c
            while (rr, cc) in grid:
                run += grid[(rr, cc)]
                rr, cc = (rr, cc + 1) if across else (rr + 1, cc)
            if len(run) >= 2:
                found.add((run, r, c, across))
    assert found == expected, f"stray or missing words: {found ^ expected}"
    start = next(iter(grid))
    seen, stack = {start}, [start]
    while stack:
        r, c = stack.pop()
        for n in ((r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1)):
            if n in grid and n not in seen:
                seen.add(n)
                stack.append(n)
    assert len(seen) == len(grid), "grid isn't connected"


# ---------- Levels ----------

def level_plan(index, count):
    """(wheel letters, min words, max words, rarest rank allowed) for level index of count."""
    t = index / max(1, count - 1)  # 0 at the first level, 1 at the last
    letters = 3 if t < 0.1 else 4 if t < 0.25 else 5 if t < 0.45 else 6 if t < 0.7 else 7
    min_words = {3: 2, 4: 3, 5: 4, 6: 5, 7: 6}[letters]
    rank_cap = int(1500 + t * 6500)
    return letters, min_words, min_words + 1, rank_cap


CANDIDATES_PER_LEVEL = 40  # wheel words to compare per level; more is slower but finds easier sets


def fits(word_counts, letters_counts):
    return all(letters_counts[ch] >= n for ch, n in word_counts.items())


def make_levels(common, count, rng):
    """common: grid word candidates, easiest first."""
    rank = {w: i for i, w in enumerate(common)}
    counts = {w: Counter(w) for w in common}
    used = set()
    levels = []
    for index in range(count):
        size, min_words, max_words, cap = level_plan(index, count)
        best = None
        tried = 0
        for base in common:
            if len(base) != size or base in used or rank[base] > cap:
                continue
            letters = counts[base]
            subwords = [w for w in common
                        if w != base and w not in used and len(w) <= size
                        and rank[w] <= cap and fits(counts[w], letters)]
            words = [base] + subwords[: max_words - 1]
            if len(words) < min_words:
                continue
            placements = None
            while len(words) >= min_words:
                placements = build_layout(words, rng)
                if placements:
                    break
                words = words[:-1]  # drop the rarest word and try again
            tried += 1
            if not placements:
                continue
            score = sum(rank[w] for w in words) / len(words) - 400 * len(words)
            if best is None or score < best[0]:
                best = (score, base, placements)
            if tried >= CANDIDATES_PER_LEVEL:
                break
        if best is None:
            raise SystemExit(f"Couldn't make level {index + 1} with {size} letters")
        _, base, placements = best
        verify(placements)
        for word, *_ in placements:
            used.add(word)

        wheel = list(base.upper())
        targets = {w.upper() for w, *_ in placements}
        while "".join(wheel) in targets:  # don't spell a word on the wheel
            rng.shuffle(wheel)
        levels.append({
            "letters": "".join(wheel),
            "words": [{"word": w.upper(), "row": r, "col": c, "across": a} for w, r, c, a in placements],
        })
    return levels


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--levels", type=int, default=20)
    parser.add_argument("--seed", type=int, default=1)
    args = parser.parse_args()

    targets, accepted = load_words()
    levels = make_levels(targets, args.levels, random.Random(args.seed))

    WORDS_OUT.parent.mkdir(parents=True, exist_ok=True)
    WORDS_OUT.write_text("\n".join(sorted(w.upper() for w in accepted)) + "\n")
    LEVELS_OUT.write_text(json.dumps({"levels": levels}, indent=1) + "\n")

    print(f"{len(targets)} grid word candidates, {len(accepted)} accepted words -> {WORDS_OUT.relative_to(ROOT)}")
    for i, level in enumerate(levels):
        print(f"Level {i + 1:2}: {level['letters']:8} " + " ".join(w["word"] for w in level["words"]))
    print(f"-> {LEVELS_OUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
