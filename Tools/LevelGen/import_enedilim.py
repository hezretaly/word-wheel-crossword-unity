#!/usr/bin/env python3
"""Turns out/enedilim/definitions.tsv (word, status, root_word, syllables, pos, pronun, note, meaning,
examples, forms) into data/tk/meanings_enedilim.txt and data/tk/roots_enedilim.txt. The definitions
are enedilim.com's, used with the site's agreement and credited in the game; the tsv isn't in git.

The tsv has one sense per word, and for common words that is often an idiom listed last on the page
("iç", inside: "to tell everything on your mind"). So a definition is left out when
- a noun's is worded like a verb's or the other way round (verbs are defined by -mak/-mek forms), or
- it is in WRONG_SENSE, found by reading them all.
Run it, then lemmatize_tk.py, then make_meanings.py --lang tk.
"""
import re
from pathlib import Path

from make_meanings import clean

HERE = Path(__file__).resolve().parent
DATA = HERE / "data" / "tk"

# Not the word's main meaning: an idiom, a narrow sense or a grammar label.
WRONG_SENSE = set("""
a aý raý at et ir it iç il em en ar ekmek asmak ysmak iýmek dagamak sap tok ýarylmak dert dolamak köklemek
orun saň top geýinmek damak dyrnak dyrmanmak eňek howa indirmek maňlaý maşynlamak nagra nowa oýnatmak salam saralmak
saýlaw taýak urba uruş ýaýmak ýalaň ýalaw ýitirmek ýiti ýörmek şor öý öz özlük ödemek bolmak gürlemek dok gut emme
suratda agartmak akytmak agdarmak agyrtmak abraý adam adat ga agram agyr agyz agza agtarmak agşam
ala ba ef gol har lu mal nä ogul san sanly şa ybaly
""".split())
# Right, though the wording test says otherwise.
RIGHT_SENSE = set("aýanmak dişelmek emmek gyrpak kömek ýetimek".split())
NOUNS = {"gyrpak", "kömek"}
# "See X" entries where X really is a synonym; the others point to an idiom under X.
SYNONYMS = set("""
itmek yşlamak epmek nan gam osal sol uşamak leb sylmak typmak yşanmak gyran myh syhamak gülşen hyslamak itişmek kent
künç mürt orum owal ryswa tal taň tirmek bekemek beketmek daragt degre galdyramak gatyşmak geňeşçi heýle hona kememek
leçek mekir melek mydama nesip oýatmak peşe soňky tirişmek towuş uşaklamak uşatmak öwgi öýermek ýyrak goraýjy
lagşarmak dargatmak tyrpmak gäne keman deý pök
""".split())
NOTES = {"Dialektal söz": "şiwe", "Könelişen söz": "köne", "Gepleşik dili": "gepleşik"}


def is_verb(word: str) -> bool:
    return len(word) > 4 and word.endswith(("mak", "mek")) and word not in NOUNS


def usable(word: str, note: str, text: str) -> bool:
    if word in WRONG_SENSE or not text:
        return False
    if "seret" in note:
        return word in SYNONYMS
    if word in RIGHT_SENSE:
        return True
    last = re.sub(r"\([^)]*\)", "", text).strip(" .;,").split(" ")[-1]
    return is_verb(word) == is_verb(last)


def main() -> None:
    meanings, roots = {}, {}
    for line in (HERE / "out" / "enedilim" / "definitions.tsv").read_text("utf-8").splitlines()[1:]:
        word, status, root, _, _, _, note, text, *_ = line.split("\t")
        if status == "NOT_FOUND":
            continue
        base = (root or word).lower()
        if status == "ROOT" and len(base) > 2:
            roots[word.upper()] = base
        if usable(base, note, text):
            text = clean(re.sub(r"\s+\d$", "", text.strip().rstrip(".")).replace("ş. m", "ş.m"))
            label = next((short for long, short in NOTES.items() if long in note), "")
            if text:
                meanings[base.upper()] = ("v" if is_verb(base) else "", f"({label}) {text}" if label else text)
    (DATA / "meanings_enedilim.txt").write_text(
        "# From enedilim.com by import_enedilim.py, used with the site's agreement. Don't edit: a line in\n"
        "# meanings_extra.txt wins over one here. Same format.\n"
        + "".join(f"{word}\t{pos}\t\t\t{text}\n" for word, (pos, text) in sorted(meanings.items())), "utf-8")
    (DATA / "roots_enedilim.txt").write_text("".join(f"{word}\t{root}\n" for word, root in sorted(roots.items())), "utf-8")
    print(f"{len(meanings)} definitions, {len(roots)} words with a root")


if __name__ == "__main__":
    main()
