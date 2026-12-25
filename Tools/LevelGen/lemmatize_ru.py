#!/usr/bin/env python3
"""Writes data/ru/forms.txt: the dictionary form of every findable Russian word that has one,
so an inflected word gets its base word's meaning (ВОДЫ -> вода). Tab-separated: FORM, base form(s), best first.

  pip install pymorphy3 && python3 Tools/LevelGen/lemmatize_ru.py

Run after changing the Russian levels, before fetch_wiktionary.py. Names, abbreviations and
words the dictionary (OpenCorpora, through pymorphy3) doesn't know are left out.
"""
import pymorphy3

from meanings_common import HERE, findable_words

NOT_WORDS = {"Name", "Surn", "Patr", "Geox", "Orgn", "Trad", "Abbr", "Init", "Erro"}


def main() -> None:
    morph = pymorphy3.MorphAnalyzer()
    lines = []
    for word in sorted(findable_words("ru")):
        parses = [p for p in morph.parse(word.lower()) if p.is_known and not any(g in p.tag for g in NOT_WORDS)]
        bases = list(dict.fromkeys(p.normal_form for p in parses))
        if bases:
            lines.append("\t".join([word, *bases]))
    (HERE / "data" / "ru" / "forms.txt").write_text("\n".join(lines) + "\n", "utf-8")
    print(f"ru: {len(lines)} words with a dictionary form")


if __name__ == "__main__":
    main()
