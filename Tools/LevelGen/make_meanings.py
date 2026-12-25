#!/usr/bin/env python3
"""Writes Assets/Data/<lang>/meanings.txt: a short definition for every findable word that has one.

  python3 Tools/LevelGen/fetch_wiktionary.py                        # tk and ru pages, cached in out/
  python3 Tools/LevelGen/make_meanings.py --wordnet <WNdb-3.0 dict folder> [--lang en|ru|tk|all]

Sources: English WordNet 3.0 (https://wordnetcode.princeton.edu/3.0/WNdb-3.0.tar.gz), Russian
Wiktionary, Turkmen Wiktionary, and enedilim.com. Every language is explained in that language,
never translated: a Turkmen word without a Turkmen definition gets none. Licences are in data/SOURCES.md. Rerun after changing the levels.

One line per word, tab-separated: WORD, part of speech (Strings key "pos_<x>"), base form if the
word is an inflected form of it, an empty field (no longer used), definition.
Hand-written lines in data/<lang>/meanings_extra.txt (same format) win over everything else.

An inflected form without an entry of its own shows its base word's meaning (Russian through
data/ru/forms.txt from lemmatize_ru.py, Turkmen through data/tk/forms.txt from lemmatize_tk.py).

For English and Russian it then rewrites Assets/Data/<lang>/words.txt, the words the game accepts:
grid words plus only those bonus words that have a meaning, so the 1934 Webster list's DAER and
WER, abbreviations and names don't count. (make_levels.py writes that file unfiltered, so always
run this after it.) Words left out are listed in out/<lang>/dropped.txt.

Turkmen keeps every word some wheel can spell, with or without a meaning (all are in its spelling
dictionary, but many have no definition we can use), written as one line per root with its forms:
see write_by_root. Its meanings.txt has each meaning once, at the root. Roots without a meaning,
the ones that explain most words first, are listed in out/tk/missing_roots.txt.
"""
from __future__ import annotations

import argparse
import html
import json
import re
import unicodedata
from collections import Counter
from pathlib import Path

from meanings_common import ASSETS, CACHE, HERE, findable_words, other_spellings, russian_forms

MAX_LENGTH = 170
# GameBuilder.FontCharacters: the font is static, so nothing else would render.
FONT = set(" !\"#%&'()*+,-./0123456789:;<=>?«»·–—…’“”"
           "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÄÇŇÖŞÜÝŽäçňöşüýž"
           "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя")
SWAPS = {"\u00a0": " ", "`": "’", "‘": "’", "„": "“", "−": "–", "°": "", "[": "(", "]": ")", "×": "x"}


def clean(text: str) -> str:
    """Plain text the font can draw, tidied and cut to MAX_LENGTH; "" if it can't be drawn."""
    text = html.unescape(re.sub(r"<[^>]*>", "", text))
    text = unicodedata.normalize("NFC", re.sub("[\u0300\u0301]", "", unicodedata.normalize("NFC", text)))
    out = []
    for ch in text:
        ch = SWAPS.get(ch, ch)
        if ch not in FONT and ch:
            ch = unicodedata.normalize("NFD", ch)[0]  # é -> e
        out.append(ch)
    text = "".join(out)
    if any(ch not in FONT for ch in text):
        return ""
    text = re.sub(r"\(\s*[,;:]*\s*\)", "", text)
    text = re.sub(r"\s+", " ", text)
    text = re.sub(r"\s+([,.;:)])", r"\1", text).strip(" ,;:.–—-")
    if len(text) > MAX_LENGTH:
        text = text[:MAX_LENGTH].rsplit(" ", 1)[0].rstrip(" ,;:(") + "…"
    return text


# ---------- English: WordNet ----------

EN_SUFFIXES = {
    "noun": [("s", ""), ("ses", "s"), ("xes", "x"), ("zes", "z"), ("ches", "ch"), ("shes", "sh"), ("men", "man"), ("ies", "y")],
    "verb": [("s", ""), ("ies", "y"), ("es", "e"), ("es", ""), ("ed", "e"), ("ed", ""), ("ing", "e"), ("ing", ""), ("ied", "y")],
    "adj": [("er", ""), ("est", ""), ("er", "e"), ("est", "e"), ("ier", "y"), ("iest", "y")],
    "adv": [],
}
RUDE = re.compile(r"\b(offensive|obscene|vulgar|disparag|slur|derogatory|slang|sexual|genital|penis|copulat|have sex)", re.I)
EN_POS = {"noun": "n", "verb": "v", "adj": "adj", "adv": "adv"}


def english(words: set[str], folder: Path) -> dict[str, tuple]:
    counts = {}  # (lemma, synset offset, pos) -> how often that sense was used in WordNet's tagged texts
    kinds = {"1": "noun", "2": "verb", "3": "adj", "4": "adv", "5": "adj"}
    for line in (folder / "index.sense").read_text("utf-8").splitlines():
        key, offset, _, uses = line.split()
        lemma, rest = key.split("%")
        counts[lemma, offset, kinds[rest[0]]] = int(uses)

    index, irregular, data = {}, {}, {}
    for pos in EN_POS:
        for line in (folder / f"index.{pos}").read_text("utf-8").splitlines():
            if not line.startswith(" "):
                parts = line.split()
                index[pos, parts[0]] = parts[-int(parts[2]):]
        for line in (folder / f"data.{pos}").read_text("utf-8").splitlines():
            if not line.startswith(" "):
                data[pos, line[:8]] = line

    for line in (HERE / "data" / "en" / "irregular.txt").read_text("utf-8").splitlines():
        if line and not line.startswith("#"):
            pos, base, *forms = line.split()
            for form in forms:
                irregular.setdefault((pos, form), []).append(base)

    result = {}
    for word in words:
        form, best = word.lower(), None
        for pos in EN_POS:
            bases = [form] + irregular.get((pos, form), [])
            if (pos, form) not in irregular:
                bases += [form[:-len(a)] + b for a, b in EN_SUFFIXES[pos] if form.endswith(a) and len(form) - len(a) >= 2]
                bases += [b[:-1] for b in bases if b != form and len(b) > 3 and b[-1] == b[-2] and b[-1] not in "aeiou"]  # SNAPPED -> snap
            for base in dict.fromkeys(bases):
                for order, offset in enumerate(index.get((pos, base), [])):
                    head, gloss = data[pos, offset].split(" | ", 1)
                    spelled = [w for w in head.split()[4::2] if w.lower().split("(")[0] == base]
                    is_name = bool(spelled) and spelled[0][0].isupper()
                    # Common words before names, clean senses before rude ones, then the most used sense, the word itself before
                    # its base form, WordNet's own order.
                    score = (not is_name, not RUDE.search(gloss), counts.get((base, offset, pos), 0), base == form, -order)
                    if best is None or score > best[0]:
                        best = (score, pos, base, gloss)
        if best:
            _, pos, base, gloss = best
            text = clean(re.split(r';\s*"', gloss)[0])
            if text:
                result[word] = (EN_POS[pos], "" if base == form else base, "", text)
    return result


# ---------- Wiktionaries ----------

def plain(text: str, keep: dict[str, int], phrases: dict[str, str] = {}) -> str:
    """Wikitext to text. Templates are dropped, except those in keep (name -> which argument to
    show) and in phrases (name -> text with the linked word as {})."""
    text = re.sub(r"<!--.*?-->|<ref[^>]*/>|<ref.*?</ref>", "", text, flags=re.S)
    def template(match):
        parts = match.group(1).split("|")
        name = parts[0].strip()
        arg = keep.get(name)
        plain_args = [p for p in parts[1:] if "=" not in p]
        if name in phrases:
            linked = [a.strip() for a in plain_args if a.strip() not in ("", "ru", "-")]
            return phrases[name].format(linked[0]) if linked else ""
        if name == "помета" and plain_args and len(plain_args[0]) > 25:
            return plain_args[0]  # a whole explanation, not a label
        return plain_args[arg] if arg is not None and arg < len(plain_args) else ""
    # Links first, since their | would split template arguments.
    text = re.sub(r"\[\[(?:[^\[\]|]*\|)?([^\[\]|]*)\]\]", r"\1", text)
    while (shorter := re.sub(r"\{\{([^{}]*)\}\}", template, text)) != text:
        text = shorter
    return re.sub(r"'{2,}", "", text)


RU_POS = [("сущ", "n"), ("гл", "v"), ("прил", "adj"), ("adv", "adv"), ("нареч", "adv"), ("числ", "num"), ("мест", "pron"),
          ("предлог", "prep"), ("prep", "prep"), ("союз", "conj"), ("conj", "conj"), ("част", "part"), ("межд", "int"), ("interj", "int"),
          ("прич", "adj"), ("part", "part")]
RU_KEEP = {"выдел": 0, "t:=": 0, "l": 0, "+": 0}
RU_PHRASES = {
    "действие": "действие по значению глагола «{}»", "состояние": "состояние по значению глагола «{}»",
    "свойство": "свойство по значению прилагательного «{}»", "наречие": "наречие к прилагательному «{}»",
    "нареч.": "наречие к прилагательному «{}»", "уменьш.": "уменьшительное к «{}»", "умласк.": "уменьшительно-ласкательное к «{}»",
    "ласк.": "ласкательное к «{}»", "увелич.": "увеличительное к «{}»", "уничиж.": "уничижительное к «{}»",
    "соотн.": "связанный с «{}»", "женск.": "женское к «{}»", "однокр.": "однократное к глаголу «{}»", "совершить": "совершить действие: «{}»",
}


def russian_page(word: str, pages: dict[str, str]) -> str:
    """The page with the word's Russian entry: its own, the one it redirects to, or the one
    spelled with Ё (the game writes Е)."""
    for title in [word.lower(), *other_spellings(word.lower(), pages)]:
        page = pages.get(title, "")
        if "{{-ru-}}" in page:
            return page
    return ""


RU_NAME = re.compile(r"фамилия|(мужское|женское|личное) имя|^имя ")


def russian(words: set[str], extra: dict[str, tuple]) -> dict[str, tuple]:
    """Each word's own entry, else its base word's. A name's entry loses to a base word
    (БЛОХ is a surname, but first of all a form of «блоха»)."""
    forms = russian_forms()
    entries = russian_entries(words | {base.upper() for bases in forms.values() for base in bases})
    entries.update(extra)
    result = {}
    for word in words:
        own = entries.get(word)
        if own and not RU_NAME.search(own[3]):
            result[word] = own
            continue
        for base in forms.get(word, []):
            entry = entries.get(base.upper())
            if entry and not RU_NAME.search(entry[3]):
                result[word] = (entry[0], "" if base.upper().replace("Ё", "Е") == word else base, *entry[2:])
                break
    return result


def russian_entries(words: set[str]) -> dict[str, tuple]:
    pages, result = json.loads((CACHE / "ru_ru.json").read_text("utf-8")), {}
    for word in words:
        page = russian_page(word, pages)
        # Only the Russian entry: other languages have their own "= {{-xx-}} =" heading.
        match = re.search(r"^=\s*\{\{-ru-\}\}\s*=\s*$(.*?)(?=^=\s*\{\{-|\Z)", page, re.S | re.M)
        if not match:
            continue
        entry = match.group(1)
        for block in re.finditer(r"^=+\s*Значение\s*=+\s*$(.*?)(?=^=|\Z)", entry, re.S | re.M):
            texts = [clean(re.sub(r"^\W*результат такого действия;\s*", "", plain(line[1:], RU_KEEP, RU_PHRASES))) for line in block.group(1).splitlines() if re.match(r"#(?![:*#])", line)]
            # "и" or "или" left at the start by a template that was dropped.
            texts = [re.sub(r"^(?:и|или)\b[\s,:;]+", "", t) for t in texts]
            texts = [t for t in texts if len(t) > 2 and t.lower() != word.lower()]
            if texts:
                before = entry[:block.start()]
                heads = re.findall(r"\{\{\s*([^|{}\n]+?)[ \-]ru\b|\{\{\s*([^|{}\n]+?)\s+ru ", before)
                name = next((a or b for a, b in reversed(heads) if any((a or b).lower().startswith(k) for k, _ in RU_POS)), "").lower()
                pos = next((code for start, code in RU_POS if name.startswith(start)), "")
                # A sense of its own beats "action of the verb «…»".
                derived = tuple(p.split("«")[0] for p in RU_PHRASES.values())
                result[word] = (pos, "", "", next((s for s in texts if not s.startswith(derived)), texts[0]))
                break
    return result


TK_POS = {"at": "n", "sypat": "adj", "ümlük": "int", "işlik": "v", "hal": "adv", "san": "num", "çalyşma": "pron",
          "baglaýjy": "conj", "giriş sözi": "part", "sözsoňy": "prep", "ownuk bölek": "part"}


# The spelling dictionary gives every stem both noun and verb endings, so a form is only traced
# to a noun through noun endings (plural, possessive, case, -dyr, -ly) and to a verb through verb
# ones: ÝATYP is "lying down" (ýatmak), not a form of ÝAT, "strange".
TK_NOUN_END = re.compile(
    r"(ç[ae]|j[ae]|l[yiuü]|l[yiuü]k|l[yiuü]g(?=[yiae])|s[yiuü]z)?"         # -ly, -lyk, -syz, -ça
    r"(l[ae]r)?([yiuü]?[mň]|s?[yi]|[yiuü]?m[yi]z|[yiuü]?ň[yi]z)?"          # plural, whose
    r"(n?[yi]ň|n?[yi]|n?[aeä]|n?d[ae]n?|[yi]n)?"                             # case
    r"(d[yi]r|d[yi]([mkň]|l[ae]r)?|m[yi](d[yi]r|k[ae])?|k[ae]|[ae]m)?$")    # is, was, question, "too"
TK_VERB_END = re.compile(r"(d[yiuü]|ý[aä]r|[ae]r|r|ý?[ae]n|ýän|l?m[ae]|[yiuü]?p|s[ae]|[yiuü]?ň$|j[ae]k|[ae]ý|ý|m[yi]ş|[yiuü]?ş)")


def turkmen_form_of(form: str, base: str, pos: str) -> bool:
    same = next((i for i, (a, b) in enumerate(zip(form, base)) if a != b), min(len(form), len(base)))
    if same < len(base) - 1:  # a final consonant may soften: kitap, kitaby
        return False
    if pos == "v" and base[-1] in "aäeoöuüyi" and form[len(base):] == "n":
        return True  # AGLAN, "who cried"
    return bool((TK_VERB_END if pos == "v" else TK_NOUN_END).match(form[len(base):]))


def turkmen_roots() -> dict[str, str]:
    """FORM -> its root, from lemmatize_tk.py."""
    lines = (HERE / "data" / "tk" / "forms.txt").read_text("utf-8").splitlines()
    return dict(line.split("\t") for line in lines)


def by_root(words: set[str], found: dict[str, tuple], roots: dict[str, str]) -> dict[str, tuple]:
    """The meanings with each one written once, at its root; the game finds a form's through
    words.txt. A form keeps a line of its own only if it means something else."""
    result = {}
    for word in sorted(words & found.keys(), key=lambda w: (len(w), w)):
        pos, base, *rest = found[word]
        root = (roots.get(word) or base or word).upper()
        entry = found[root] if root in found else (pos, "", *rest)
        if root not in result:
            result[root] = entry
    for word in words & found.keys():
        root = roots.get(word, "").upper()
        if word not in result and found[word][2:] != result[root][2:]:
            result[word] = found[word]
    return result


def write_by_root(path: Path, words: set[str], roots: dict[str, str]) -> int:
    """words.txt with a line per root: ROOT<TAB>FORM FORM. "-ROOT" is a root that isn't itself an
    accepted word (too long for any wheel, or blocked)."""
    groups: dict[str, list[str]] = {}
    for word in sorted(words):
        group = groups.setdefault(roots.get(word, word).upper(), [])
        if word in roots:
            group.append(word)
    lines = [("" if root in words else "-") + root + ("\t" + " ".join(forms) if forms else "") for root, forms in sorted(groups.items())]
    path.write_text("\n".join(lines) + "\n", "utf-8")
    return len(lines)


def turkmen(words: set[str]) -> dict[str, tuple]:
    own = json.loads((CACHE / "tk_tk.json").read_text("utf-8"))
    result = {}
    for word in words:
        page = own.get(word.lower(), "")
        pos = re.search(r"\{\{Söztopary\|([^|}]*)", page)
        for sense in re.findall(r"^:+\s*\[\d+\](.*)$", page.partition("{{Manylar}}")[2].split("{{Idiomalar}}")[0].split("{{Terjimeler}}")[0], re.M):
            text = clean(plain(sense, {}))
            if len(text) > 2 and text.lower() != word.lower():
                result[word] = (TK_POS.get(pos.group(1).strip().lower(), "") if pos else "", "", "", text)
                break
    return result


def check_turkmen(entries: dict[str, tuple]) -> None:
    """Stops if a definition isn't in Turkmen: a letter Turkmen doesn't have, or English words
    ("in" is left out: it is Turkmen for "width")."""
    foreign = re.compile(r"[cqvx\u0400-\u04ff]|\b(the|of|to|and|an|with|for|or|is|by|from|that)\b", re.I)
    wrong = [f"{word}: {entry[3]}" for word, entry in sorted(entries.items()) if entry[2] or foreign.search(entry[3])]
    if wrong:
        raise SystemExit("Not explained in Turkmen:\n" + "\n".join(wrong))


def hand_written(lang: str, name: str = "meanings_extra.txt") -> dict[str, tuple]:
    path, found = HERE / "data" / lang / name, {}
    for line in path.read_text("utf-8").splitlines() if path.exists() else []:
        if line.strip() and not line.startswith("#"):
            word, *fields = line.split("\t")
            found[word.strip().upper()] = tuple(fields)
    return found


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--lang", default="all", choices=["en", "ru", "tk", "all"])
    parser.add_argument("--wordnet", type=Path, help="the unpacked WNdb-3.0 'dict' folder (needed for en)")
    args = parser.parse_args()
    for lang in ["en", "ru", "tk"] if args.lang == "all" else [args.lang]:
        words = findable_words(lang)
        if lang == "en" and not args.wordnet:
            parser.error("--wordnet is needed for English")
        extra = hand_written(lang)
        found = english(words, args.wordnet) if lang == "en" else russian(words, extra) if lang == "ru" else turkmen(words)
        found.update(extra)
        if lang == "tk":
            roots = turkmen_roots()
            found = {**hand_written(lang, "meanings_enedilim.txt"), **found}
            count = write_by_root(ASSETS / lang / "words.txt", words, roots)
            print(f"tk: {len(words)} words on {count} lines, one per root")
        grid = findable_words(lang, grid_only=True)
        if lang != "tk":
            dropped = words - found.keys() - grid
            (HERE / "out" / lang).mkdir(parents=True, exist_ok=True)
            (HERE / "out" / lang / "dropped.txt").write_text("\n".join(sorted(dropped)) + "\n", "utf-8")
            (ASSETS / lang / "words.txt").write_text("\n".join(sorted(words - dropped)) + "\n", "utf-8")
            print(f"{lang}: accepts {len(words - dropped)} words, left out {len(dropped)} without a meaning")
        kept = words | {root.upper() for root in roots.values()} if lang == "tk" else words
        entries = {word: entry for word, entry in found.items() if word in kept}
        if lang == "tk":
            entries = by_root(kept, entries, roots)
        found = {word: entry for word, entry in entries.items() if word in words}
        if lang == "tk":
            check_turkmen(entries)
        lines = ["\t".join((word, *entries[word])) for word in sorted(entries)]
        (ASSETS / lang / "meanings.txt").write_text("\n".join(lines) + "\n", "utf-8")
        if lang == "tk":  # count the forms too: their root explains them
            found.update({w: entries[r.upper()] for w, r in roots.items() if w not in found and r.upper() in entries})
            missing = Counter(roots.get(w, w.lower()) for w in words - found.keys())
            (HERE / "out" / lang).mkdir(parents=True, exist_ok=True)
            (HERE / "out" / lang / "missing_roots.txt").write_text(
                "".join(f"{root}\t{count}\n" for root, count in sorted(missing.items(), key=lambda m: (-m[1], m[0]))), "utf-8")
        main_grid = {w["word"] for l in json.loads((ASSETS / lang / "levels.json").read_text("utf-8"))["levels"] for w in l["words"]}
        print(f"{lang}: {len(found)} of {len(words)} words; grid {len(grid & found.keys())}/{len(grid)}, "
              f"main levels {len(main_grid & found.keys())}/{len(main_grid)}; "
              f"{dict(Counter(f[0] for f in found.values()))}")
        (HERE / "out" / lang).mkdir(parents=True, exist_ok=True)
        (HERE / "out" / lang / "no_meaning.txt").write_text("\n".join(sorted(main_grid - found.keys())) + "\n", "utf-8")


if __name__ == "__main__":
    main()
