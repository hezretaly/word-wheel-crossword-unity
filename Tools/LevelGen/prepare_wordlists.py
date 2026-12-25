#!/usr/bin/env python3
"""Prepares normalized NFC base-form wordlists for Tools/LevelGen/data/<lang>/.

Writes grid_words.txt (base forms, most common first) and bonus_words.txt (every
accepted spelling, including inflected forms) for make_levels.py. Optional hand lists in
data/<lang>/: blocklist.txt (never accepted) and not_targets.txt (names and the like:
kept out of grids, still bonus words).

Examples (run from the project root):
  # English: data/en/en_50k.txt (FrequencyWords, subtitles, CC BY-SA 4.0) + macOS web2,
  # plus generated plurals:
  python3 Tools/LevelGen/prepare_wordlists.py --lang en

  # Russian: lemma frequencies from a children's-literature corpus for the grid, plus
  # inflected forms from a subtitle frequency list for bonus words:
  python3 Tools/LevelGen/prepare_wordlists.py --lang ru \\
      --freq-file Tools/LevelGen/data/ru/wordlist_detcorpus_50000.csv \\
      --bonus-file Tools/LevelGen/data/ru/ru_50k.txt --spellcheck --spellcheck-bonus

  # Turkmen: Hunspell dictionary expanded with its affix rules, ranked by data/tk/tk_freq.txt:
  python3 Tools/LevelGen/prepare_wordlists.py --lang tk \\
      --dict-file Tools/LevelGen/data/tk/tk_TM.dic --aff-file Tools/LevelGen/data/tk/tk_TM.aff \\
      --freq-file Tools/LevelGen/data/tk/tk_freq.txt --drop-capitalized

  # tk_freq.txt itself was counted from Turkmen Wikipedia (see wiki_text.py). Corpus counts
  # are lemmatized through the Hunspell rules, so KITABY and KITAPLAR count towards KITAP:
  python3 Tools/LevelGen/prepare_wordlists.py --lang tk --dict-file ... --aff-file ... \\
      --corpus-file tk_wiki.txt --write-freq Tools/LevelGen/data/tk/tk_freq.txt --drop-capitalized
"""
from __future__ import annotations

import argparse
import re
import subprocess
from collections import Counter
from functools import cached_property
from pathlib import Path

from make_levels import DATA_DIR, HERE, MAX_WHEEL_LEN, MIN_LEN, normalize_word, read_word_lines

EN_EXTRA_BASE = set("""
online email box women held feet paid catalog desktop heard began became proud cafe
anytime okay modem airline avatar metro bio demo euro laptop byte theatre colour
centre licence pixel cookie analog decor toolbar intro inkjet podcast plugin
artwork combo anymore dialog ebook mega cyber techno nano retro startup seafood
harbour newbie disco makeup rehab condo scuba pasta inbox numeric fridge favour
metre fibre blond toolkit webcam webpage promo expo indie eco reggae prepaid
airfare quiz carb hang mom blog offline website oops knives quizzes
""".split())

EN_NOT_WORDS = set("""
non san mar mon tue est mac pst dev vol des ave con ups ref iso res ing med sri lan
cal lat sur rev aka ins opt dos gen tri alt pos ist das mem gif ons ide geo neo nat
ver dis ser nam foo sig soc sie bon mas kai dom cos pac mil sao pas sas ala cas dow
pix abu leu mae sen cho ids yrs til asp reg rep amp par biz los thats dont hist para
semi meta admin specs setup login
""".split())

EN_NOT_TARGETS = set("""
york june mary mike jack hong dell eric tony jeff jean alan jane char kent ross anna
nova rick marc mars harry peter smith kelly henry james larry roger kerry terry jerry
laura billy nancy jimmy barry ralph carol randy donna colin bobby tommy perry blair
mason lewis clark martin morgan steven nelson carter graham wright collins parker
cooper vincent warner morris rogers turner murphy miller jordan potter warren fisher
sierra tiffany apache paris japan wales chile costa leeds berlin brazil russia boston
canada finland jersey orleans panama guinea angeles montana oracle python yahoo cisco
adobe honda kodak delta gamma alpha sigma omega vista ebony dodge excel poker anime
manga acrobat safari mercury china march may will bill mark rose casino betting
gambling torture suicide killing killed killer kill murder weapon violent crime drunk
drug death dead died dying gun war bomb virgin mature amateur breast teen adult dating
hell damn crap jew satan gay lesbian ass tit bra cox pee gnu thy psi phi chi web blog
email online offline website blogger login post forum user ebook modem pixel cookie
plugin toolbar podcast webcam inkjet laptop proxy cache byte thread server browse
browser admin kernel beta
""".split())


SPELL_SRC = HERE / "spellcheck.swift"
SPELL_BIN = HERE / "out" / "spellcheck"


def spellcheck(words: set[str], lang: str) -> set[str]:
    """The words the macOS spell checker accepts (compiles spellcheck.swift on first use)."""
    if not SPELL_BIN.exists() or SPELL_BIN.stat().st_mtime < SPELL_SRC.stat().st_mtime:
        SPELL_BIN.parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(["swiftc", "-O", str(SPELL_SRC), "-o", str(SPELL_BIN)], check=True)
    lower = {w.lower(): w for w in words}
    result = subprocess.run(
        [str(SPELL_BIN), lang], input="\n".join(lower) + "\n",
        capture_output=True, text=True, encoding="utf-8",
    )
    if result.returncode != 0:
        raise SystemExit(result.stderr.strip())
    return {lower[line[2:]] for line in result.stdout.splitlines() if line.startswith("1 ") and line[2:] in lower}


def upper_set(words: set[str]) -> set[str]:
    return {w.upper() for w in words}


# ---------- English inflections ----------
# web2 (Webster's 2nd, 1934) lists base forms only, so inflected words need these rules.

def en_stems(word: str) -> list[str]:
    """Possible base forms of an inflected word: BOOKS -> BOOK, USED -> USE, STOPPED -> STOP."""
    out = []
    if word.endswith("IES"):
        out.append(word[:-3] + "Y")
    if word.endswith("ES"):
        out.append(word[:-2])
    if word.endswith("S"):
        out.append(word[:-1])
    for suffix in ("ED", "ING", "ER", "EST"):
        if word.endswith(suffix):
            base = word[: -len(suffix)]
            out += [base, base + "E"]
            if len(base) > 2 and base[-1] == base[-2]:
                out.append(base[:-1])
            if base.endswith("I"):
                out.append(base[:-1] + "Y")
    return out


def en_plural(word: str) -> str:
    if word.endswith(("S", "X", "Z", "CH", "SH")):
        return word + "ES"
    if word.endswith("Y") and word[-2:-1] not in ("A", "E", "I", "O", "U"):
        return word[:-1] + "IES"
    return word + "S"


# ---------- Input parsers ----------

def parse_dict_file(path: Path, lang: str, hunspell: bool, drop_capitalized: bool) -> set[str]:
    out: set[str] = set()
    lines = path.read_text(encoding="utf-8", errors="ignore").splitlines()
    for idx, line in enumerate(lines):
        s = line.strip()
        if not s or s.startswith("#"):
            continue
        if hunspell and idx == 0 and s.isdigit():
            continue
        token = s.split("/", 1)[0].split()[0] if hunspell else s.split()[0]
        if drop_capitalized and token and token[0].isupper():
            continue
        norm = normalize_word(token, lang)
        if norm and MIN_LEN <= len(norm) <= MAX_WHEEL_LEN:
            out.add(norm)
    return out


class Hunspell:
    """A Hunspell dictionary (.dic stems + .aff affix rules), read just well enough for
    word lists: flag aliases (AF), numeric/long/char flags, SFX/PFX with strip and
    condition, one level of continuation classes, and NEEDAFFIX (stems that are not
    words on their own). Words stay in the dictionary's own (lowercase) spelling.
    """

    def __init__(self, dic_path: Path, aff_path: Path, drop_capitalized: bool):
        flag_mode = "char"
        aliases: list[list[str]] = []  # AF lines; a word's "/26" then means aliases[25]
        alias_count: int | None = None
        self.need_affix: str | None = None
        self.rules: dict[str, tuple[str, list[tuple[str, str, list[str], re.Pattern]]]] = {}

        def parse_flags(s: str) -> list[str]:
            if flag_mode == "num":
                return [f for f in s.split(",") if f]
            if flag_mode == "long":
                return [s[i:i + 2] for i in range(0, len(s), 2)]
            return list(s)

        def split_flags(s: str) -> list[str]:
            if aliases and s.isdigit():
                return aliases[int(s) - 1]
            return parse_flags(s)

        lines = aff_path.read_text(encoding="utf-8", errors="ignore").splitlines()
        i = 0
        while i < len(lines):
            parts = lines[i].split()
            i += 1
            if not parts:
                continue
            key = parts[0]
            if key == "FLAG" and len(parts) > 1:
                flag_mode = parts[1]
            elif key == "AF" and len(parts) > 1:
                if alias_count is None:
                    alias_count = int(parts[1])  # the first AF line is the number of aliases
                else:
                    aliases.append(parse_flags(parts[1]))
            elif key == "NEEDAFFIX" and len(parts) > 1:
                self.need_affix = parts[1]
            elif key in ("SFX", "PFX") and len(parts) == 4 and parts[3].isdigit():
                flag, count = parts[1], int(parts[3])
                entries = []
                for _ in range(count):
                    r = lines[i].split()
                    i += 1
                    strip = "" if r[2] == "0" else r[2]
                    add, _, cont = r[3].partition("/")
                    add = "" if add == "0" else add
                    cond = r[4] if len(r) > 4 else "."
                    pattern = re.compile(("^" + cond) if key == "PFX" else (cond + "$"))
                    entries.append((strip, add, split_flags(cont) if cont else [], pattern))
                self.rules[flag] = (key, entries)

        # Stem -> flags. A stem can be listed more than once (gün/55, gün/96); it's a word
        # on its own if any of its entries lacks NEEDAFFIX.
        self.words: dict[str, set[str]] = {}
        self.standalone: set[str] = set()
        dic_lines = dic_path.read_text(encoding="utf-8", errors="ignore").splitlines()
        for idx, line in enumerate(dic_lines):
            s = line.strip()
            if not s or (idx == 0 and s.isdigit()):
                continue
            token, _, flag_str = s.split()[0].partition("/")
            if drop_capitalized and token[:1].isupper():
                continue
            flags = split_flags(flag_str) if flag_str else []
            self.words.setdefault(token, set()).update(flags)
            if self.need_affix not in flags:
                self.standalone.add(token)

    def is_standalone(self, stem: str) -> bool:
        return stem in self.standalone

    def expand(self, lang: str) -> tuple[set[str], set[str]]:
        """Returns (standalone stems, every form incl. stems), normalized, 3..MAX_WHEEL_LEN letters."""
        def apply(word: str, flags, depth: int, out: set[str]) -> None:
            for flag in flags:
                rule = self.rules.get(flag)
                if rule is None:
                    continue
                kind, entries = rule
                for strip, add, cont, pattern in entries:
                    if not pattern.search(word):
                        continue
                    if kind == "SFX":
                        if strip and not word.endswith(strip):
                            continue
                        form = (word[: -len(strip)] if strip else word) + add
                    else:
                        if strip and not word.startswith(strip):
                            continue
                        form = add + (word[len(strip):] if strip else word)
                    if len(form) <= MAX_WHEEL_LEN + 2:
                        if self.need_affix not in cont:
                            out.add(form)
                        if cont and depth == 0:
                            apply(form, cont, 1, out)

        stems: set[str] = set()
        forms: set[str] = set()
        for token, flags in self.words.items():
            raw: set[str] = set()
            if token in self.standalone:
                raw.add(token)
                norm = normalize_word(token, lang)
                if norm and MIN_LEN <= len(norm) <= MAX_WHEEL_LEN:
                    stems.add(norm)
            apply(token, flags, 0, raw)
            for w in raw:
                norm = normalize_word(w, lang)
                if norm and MIN_LEN <= len(norm) <= MAX_WHEEL_LEN:
                    forms.add(norm)
        return stems, forms

    @cached_property
    def suffixes(self) -> dict[str, list[tuple[str, str, re.Pattern]]]:
        """Added ending -> (flag, what it replaces, condition) of the suffix rules that add it."""
        by_suffix: dict[str, list[tuple[str, str, re.Pattern]]] = {}
        for flag, (kind, entries) in self.rules.items():
            if kind == "SFX":
                for strip, add, _, pattern in entries:
                    by_suffix.setdefault(add, []).append((flag, strip, pattern))
        return by_suffix

    def stems_of(self, token: str) -> set[str]:
        """The dictionary stems a (lowercase) word is a form of, itself included if it's one."""
        stems = {token} if token in self.words else set()
        for cut in range(1, len(token) + 1):
            for flag, strip, pattern in self.suffixes.get(token[cut:], ()):
                base = token[:cut] + strip
                flags = self.words.get(base)
                if flags and flag in flags and pattern.search(base):
                    stems.add(base)
        return stems

    def lemma_counts(self, token_counts: Counter[str]) -> Counter[str]:
        """Adds each corpus word's count to the dictionary stem(s) it is a form of.

        Works backwards through the suffix rules (KITAPLARY -> KITAP + LARY), so every
        inflection of a word counts towards it. Words no stem explains (typos, names,
        text typed without the language's letters) are dropped.
        """
        lemmas: Counter[str] = Counter()
        for token, n in token_counts.items():
            for stem in self.stems_of(token):
                lemmas[stem] += n
        return lemmas


def parse_freq_file(path: Path, lang: str, word_col: int) -> list[str]:
    seen: set[str] = set()
    ranked: list[str] = []
    for line in path.read_text(encoding="utf-8", errors="ignore").splitlines():
        s = line.strip()
        if not s or s.startswith("#"):
            continue
        parts = s.replace("\t", " ").replace(",", " ").split()
        if word_col >= len(parts):
            continue
        raw = parts[word_col]
        norm = normalize_word(raw, lang)
        if norm and MIN_LEN <= len(norm) <= MAX_WHEEL_LEN and norm not in seen:
            seen.add(norm)
            ranked.append(norm)
    return ranked


def count_corpus(path: Path) -> Counter[str]:
    """Counts the words in plain text that are written in lowercase.

    Capitalized words are skipped: that drops names and places (Eýran, Moskwa), at the
    cost of the first word of each sentence, which barely moves common words' ranks.
    """
    counts: Counter[str] = Counter()
    token_re = re.compile(r"[^\W\d_]+(?:['’-][^\W\d_]+)*")
    with path.open(encoding="utf-8", errors="ignore") as f:
        for line in f:
            counts.update(tok for tok in token_re.findall(line) if tok.islower())
    return counts


def rank_counts(counts: Counter[str], lang: str) -> list[str]:
    """Normalized words most frequent first; one-off words (mostly typos) are dropped."""
    merged: Counter[str] = Counter()
    for w, n in counts.items():
        norm = normalize_word(w, lang)
        if norm:
            merged[norm] += n
    return [w for w, n in merged.most_common() if n >= 2 and MIN_LEN <= len(w) <= MAX_WHEEL_LEN]


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--lang", choices=["en", "ru", "tk"], required=True)
    parser.add_argument("--freq-file", type=Path, default=None, help="Word frequency list, most common first")
    parser.add_argument("--word-col", type=int, default=0, help="0-based column of the word in --freq-file")
    parser.add_argument("--corpus-file", type=Path, default=None,
                        help="Plain text to count word frequencies from (instead of --freq-file)")
    parser.add_argument("--write-freq", type=Path, default=None,
                        help="Save the ranking counted from --corpus-file (word<TAB>count), for --freq-file later")
    parser.add_argument("--dict-file", type=Path, default=None, help="Base-form dictionary or Hunspell .dic")
    parser.add_argument("--aff-file", type=Path, default=None,
                        help="Hunspell .aff for --dict-file: expands stems into inflected forms")
    parser.add_argument("--hunspell", action="store_true", help="Strip /flags from --dict-file (no .aff)")
    parser.add_argument("--bonus-file", type=Path, action="append", default=[],
                        help="Extra accepted word forms (first column), bonus words only; repeatable")
    parser.add_argument("--drop-capitalized", action="store_true", help="Skip capitalized proper nouns")
    parser.add_argument("--spellcheck", action="store_true",
                        help="Keep only grid words the macOS spell checker accepts (no Turkmen)")
    parser.add_argument("--spellcheck-bonus", action="store_true",
                        help="Also filter bonus words with the macOS spell checker")
    parser.add_argument("--proper-names", type=Path, default=Path("/usr/share/dict/propernames"))
    parser.add_argument("--max-grid-words", type=int, default=20000)
    args = parser.parse_args()

    lang_dir = DATA_DIR / args.lang
    lang_dir.mkdir(parents=True, exist_ok=True)
    block_path = lang_dir / "blocklist.txt"
    blockset: set[str] = set()
    if block_path.exists():
        bl, _ = read_word_lines(block_path, args.lang, min_len=1, max_len=64)
        blockset = set(bl)
    # Real words that make poor grid words (mostly names); still accepted as bonus words.
    not_targets: set[str] = set()
    nt_path = lang_dir / "not_targets.txt"
    if nt_path.exists():
        nt, _ = read_word_lines(nt_path, args.lang, min_len=1, max_len=64)
        not_targets = set(nt)

    # Dictionary: base forms (for grid words) and all accepted forms (for bonus words).
    dict_path = args.dict_file
    if dict_path is None and args.lang == "en":
        mac_web2 = Path("/usr/share/dict/web2")
        if mac_web2.exists():
            dict_path = mac_web2

    base_dict: set[str] | None = None
    all_forms: set[str] = set()
    hunspell: Hunspell | None = None
    if dict_path is not None and dict_path.exists():
        drop_caps = args.drop_capitalized or (args.lang == "en")
        if args.aff_file is not None:
            hunspell = Hunspell(dict_path, args.aff_file, drop_caps)
            base_dict, all_forms = hunspell.expand(args.lang)
        else:
            base_dict = parse_dict_file(dict_path, args.lang, hunspell=args.hunspell, drop_capitalized=drop_caps)
            all_forms = set(base_dict)

    # Frequency ranking: a list, or counted from a corpus. With a Hunspell dictionary the
    # corpus counts are lemmatized, so inflected forms count towards their stem.
    if args.corpus_file is not None:
        if not args.corpus_file.exists():
            raise SystemExit(f"--corpus-file not found: {args.corpus_file}")
        counts = count_corpus(args.corpus_file)
        if hunspell is not None:
            lemmas = hunspell.lemma_counts(counts)
            counts = Counter({w: n for w, n in lemmas.items() if hunspell.is_standalone(w)})
        ranked_freq = rank_counts(counts, args.lang)
        if args.write_freq is not None:
            merged: Counter[str] = Counter()
            for w, n in counts.items():
                if (norm := normalize_word(w, args.lang)) and n >= 2 and norm not in blockset:
                    merged[norm] += n
            args.write_freq.write_text(
                f"# Word frequencies counted from {args.corpus_file.name}"
                + (" (inflected forms added to their stem)" if hunspell else "")
                + "\n" + "".join(f"{w.lower()}\t{n}\n" for w, n in merged.most_common()),
                encoding="utf-8",
            )
            print(f"[{args.lang}] Wrote {len(merged)} ranked words to {args.write_freq}")
    else:
        freq_path = args.freq_file
        if freq_path is None and args.lang == "en":
            freq_path = lang_dir / "en_50k.txt"
        if freq_path is None or not freq_path.exists():
            raise SystemExit(f"Provide an existing --freq-file or --corpus-file for lang={args.lang}")
        ranked_freq = parse_freq_file(freq_path, args.lang, args.word_col)

    extra_forms: set[str] = set()
    for bonus_path in args.bonus_file:
        extra_forms |= set(parse_freq_file(bonus_path, args.lang, 0))

    names: set[str] = set()
    if args.lang == "en" and args.proper_names.exists():
        names = parse_dict_file(args.proper_names, "en", hunspell=False, drop_capitalized=False)

    en_extra = upper_set(EN_EXTRA_BASE)
    en_not_words = upper_set(EN_NOT_WORDS)
    en_not_targets = upper_set(EN_NOT_TARGETS)

    grid_words: list[str] = []
    seen_grid: set[str] = set()
    for w in ranked_freq:
        if w in blockset or w in not_targets or w in seen_grid:
            continue
        if args.lang == "en":
            if w in en_not_words or w in en_not_targets or w in names:
                continue
            if base_dict is not None and w not in base_dict and w not in en_extra:
                continue
        else:
            if base_dict is not None and w not in base_dict:
                continue
        seen_grid.add(w)
        grid_words.append(w)
        if len(grid_words) >= args.max_grid_words:
            break

    if args.spellcheck:
        ok = spellcheck(set(grid_words), args.lang)
        grid_words = [w for w in grid_words if w in ok]

    bonus_set: set[str] = set(grid_words) | all_forms | extra_forms
    if args.lang == "en":
        base = base_dict or set()
        # Frequency-list words count only if they're real words or inflect one; this keeps
        # names and abbreviations (MBA, SEO) out.
        bonus_set |= {
            w for w in ranked_freq
            if w in base or w in en_extra or any(s in base for s in en_stems(w))
        }
        bonus_set |= en_extra
        bonus_set |= {en_plural(w) for w in base | en_extra if len(w) >= 2}
        bonus_set -= en_not_words
    elif base_dict is None:
        bonus_set |= set(ranked_freq)
    bonus_set = {w for w in bonus_set if MIN_LEN <= len(w) <= MAX_WHEEL_LEN} - blockset
    if args.spellcheck_bonus:
        bonus_set = spellcheck(bonus_set, args.lang) | set(grid_words)

    (lang_dir / "grid_words.txt").write_text("\n".join(grid_words) + "\n", encoding="utf-8")
    (lang_dir / "bonus_words.txt").write_text("\n".join(sorted(bonus_set)) + "\n", encoding="utf-8")
    print(
        f"[{args.lang}] Wrote {len(grid_words)} grid words and {len(bonus_set)} bonus words to {lang_dir}"
    )


if __name__ == "__main__":
    main()
