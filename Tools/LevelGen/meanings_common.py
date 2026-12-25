"""Shared by fetch_wiktionary.py and make_meanings.py: paths and the words that need a meaning."""
from __future__ import annotations

import json
import re
from collections import Counter
from pathlib import Path

from make_levels import load_language_inputs

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parent.parent / "Assets" / "Data"
CACHE = HERE / "out" / "meanings_cache"


def findable_words(lang: str, grid_only: bool = False) -> set[str]:
    """Upper-case words a player could find: every grid word, and (unless grid_only) every word of
    the language's source lists that some main or daily wheel can spell. (Not from words.txt:
    make_meanings.py leaves the unexplained ones out of that.)"""
    levels = json.loads((ASSETS / lang / "levels.json").read_text("utf-8"))["levels"]
    levels += json.loads((ASSETS / lang / "daily.json").read_text("utf-8"))["puzzles"]
    words = {w["word"] for level in levels for w in level["words"]}
    if grid_only:
        return words
    letters = {c: 1 << i for i, c in enumerate(sorted({c for level in levels for c in level["letters"]}))}
    def mask(text: str) -> int:
        return sum(letters[c] for c in set(text))
    wheels = [(mask(key), Counter(key)) for key in {"".join(sorted(level["letters"])) for level in levels}]
    longest = max(sum(w.values()) for _, w in wheels)
    for word in load_language_inputs(lang)[1]:
        if not 3 <= len(word) <= longest or any(c not in letters for c in word):
            continue
        need, bits = Counter(word), mask(word)
        # The mask rules out most wheels at once; only the rest need their letters counted.
        if any(bits & ~m == 0 and all(w[c] >= n for c, n in need.items()) for m, w in wheels):
            words.add(word)
    return words


def russian_forms() -> dict[str, list[str]]:
    """FORM -> its dictionary form(s), from lemmatize_ru.py."""
    lines = (HERE / "data" / "ru" / "forms.txt").read_text("utf-8").splitlines()
    return {form: bases for form, *bases in (line.split("\t") for line in lines)}


def other_spellings(title: str, pages: dict[str, str]) -> list[str]:
    """Where a Russian word's entry may be if its own page has none: the page it redirects to,
    and the spellings with one Е as Ё."""
    redirect = re.match(r"#\S+\s*\[\[([^\]|#]+)", pages.get(title, ""))
    return ([redirect.group(1)] if redirect else []) + [title[:i] + "ё" + title[i + 1:] for i, c in enumerate(title) if c == "е"]
