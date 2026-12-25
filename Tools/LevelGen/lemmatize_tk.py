#!/usr/bin/env python3
"""Writes data/tk/forms.txt: every findable Turkmen word that is a form of another one, with its
root (WORD<TAB>root, a verb's root being its -mak/-mek form): AKDY -> akmak, DAGLARA -> dag.

The Hunspell rules say which stems a word can come from. A stem only counts when the ending fits
(noun endings on nouns, verb endings on verbs) and the root is a known word: it has a meaning here,
is a headword in out/enedilim/headwords.json (the word lists enedilim.com serves openly; words only,
no definitions), or is a spelling-dictionary word that is accepted itself or used in Turkmen Wikipedia. Words that are
headwords themselves (ALMA, "apple", also "don't take") stay their own root, and so does anything
without a sure root, unless enedilim.com gives one (roots_enedilim.txt, from import_enedilim.py).
Run before make_meanings.py.
"""
from __future__ import annotations

import json
import re
import unicodedata

from make_meanings import hand_written, turkmen, turkmen_form_of
from meanings_common import HERE, findable_words
from prepare_wordlists import Hunspell

DATA = HERE / "data" / "tk"
SOFTENED = {"b": "p", "d": "t", "g": "k", "j": "ç"}
VOWELS = "aäeoöuüyi"
# The two-letter words that take endings; the other headwords that short are particles (GA, BA, ÇA).
SHORT_ROOTS = set("ah ak al ar at aw az aç aý aň aş el em en et il in ir it iç iň iş ok on ot oý un uz uç yk ys yz yş öz öç öý öň üç".split())


def restored(stem: str) -> set[str]:
    """What a stem was before its ending changed it: kitab- kitap, ogl- ogul, sygr- sygyr."""
    result = {stem[:-1] + SOFTENED[stem[-1]]} if stem[-1] in SOFTENED else set()
    if len(stem) >= 3 and stem[-1] not in VOWELS and stem[-2] not in VOWELS:
        result |= {stem[:-1] + vowel + stem[-1] for vowel in "yiuü"}
    return result


def main() -> None:
    pages = json.loads((HERE / "out" / "enedilim" / "headwords.json").read_text("utf-8"))
    headwords = {unicodedata.normalize("NFC", w).lower() for key, page in pages.items() if "/" in key for w in page}
    uses = {}
    for line in (DATA / "tk_freq.txt").read_text("utf-8").splitlines():
        if line.startswith("#"):
            continue
        word, count = line.split()[:2]
        uses[word.lower()] = int(count)
    hunspell = Hunspell(DATA / "tk_TM.dic", DATA / "tk_TM.aff", drop_capitalized=True)
    words = findable_words("tk")
    # Not meanings_enedilim.txt: it has AÇ, "hungry", but not açmak, and AÇDY would go to the wrong one.
    explained = {**turkmen(words), **hand_written("tk")}
    linked = dict(line.split("\t") for line in (DATA / "roots_enedilim.txt").read_text("utf-8").splitlines())
    blocked = {w.strip().upper() for w in (DATA / "blocklist.txt").read_text("utf-8").splitlines()}

    def noun(stem: str) -> bool:
        if len(stem) < 3 and stem not in SHORT_ROOTS:
            return False
        entry = explained.get(stem.upper())
        return stem in headwords or bool(entry and entry[0] != "v")

    def root(form: str) -> str:
        entry = explained.get(form.upper())
        if entry:
            return entry[1] or form
        # KESELLI, "ill", is a headword without a meaning here: its stem's (kesel, "illness") will do.
        if len(form) > 5 and form.endswith(("ly", "li")) and form[:-2].upper() in explained and noun(form[:-2]):
            return root(form[:-2])
        if form in headwords or len(form) > 4 and form.endswith(("mak", "mek")):
            return form
        stems = [s for s in hunspell.stems_of(form) if s]
        found = []
        for stem in stems:
            for verb in (stem + "mak", stem + "mek"):
                if len(stem) > 1 and verb in headwords and (stem == form or turkmen_form_of(form, stem, "v")):
                    # On a tie, -ma is far more often "don't" than "to my", and -dy "did" than "was a".
                    known = verb.upper() in explained or explained.get(stem.upper(), ("",))[0] == "v"
                    # BOLAN is bol-an or bola-n: on a par, so the commoner verb wins.
                    size = len(stem) - (form == stem + "n")
                    found.append((size, known or form[len(stem):] == verb[-3:-1] or re.match("d[yiuü]", form[len(stem):]) is not None, uses.get(stem, 0), verb))
            if stem != form and noun(stem) and turkmen_form_of(form, stem, "n"):
                # DAGLAR is "mountains" before it's a form of daglamak, "to brand".
                plural = stem.upper() in explained and form[len(stem):].startswith(("lar", "ler"))
                found.append((len(stem) + 2 * plural, stem.upper() in explained, uses.get(stem, 0), stem))
        if not found:
            found = [(len(s), True, uses.get(r, 0), r) for s in stems if s != form and turkmen_form_of(form, s, "n") for r in restored(s) if noun(r)]
        if not found:
            found = [(len(s), True, uses.get(s, 0), s) for s in stems if s != form and len(s) > 2 and hunspell.is_standalone(s)
                     and (s.upper() in words and any(turkmen_form_of(form, s, pos) for pos in "nv")
                          or uses.get(s, 0) >= 5 and turkmen_form_of(form, s, "n"))]
        found = [f for f in found if f[-1].upper() not in blocked]
        if not found:
            return linked.get(form.upper(), form)  # AÝDAR -> aýtmak: more than an ending changed
        base = max(found)[-1]
        return root(base) if len(base) < len(form) else base  # AGLAM -> agla -> aglamak

    forms = {word: root(word.lower()) for word in sorted(words)}
    lines = [f"{word}\t{base}" for word, base in forms.items() if base.upper() != word]
    (DATA / "forms.txt").write_text("\n".join(lines) + "\n", "utf-8")
    print(f"{len(words)} words, {len(lines)} linked to a root, {len(set(forms.values()))} roots")


if __name__ == "__main__":
    main()
