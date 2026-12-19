"""Extracts plain article text from a MediaWiki XML dump, as a corpus for
prepare_wordlists.py --corpus-file (used to build data/tk/tk_freq.txt).

Usage:
  curl -O https://dumps.wikimedia.org/tkwiki/latest/tkwiki-latest-pages-articles.xml.bz2
  bunzip2 tkwiki-latest-pages-articles.xml.bz2
  python3 Tools/LevelGen/wiki_text.py tkwiki-latest-pages-articles.xml tk_wiki.txt
"""
import re
import sys
import xml.etree.ElementTree as ET


def strip_nested(text, open_tok, close_tok):
    """Removes {{...}} / {|...|} blocks, including nested ones."""
    out, depth, i = [], 0, 0
    while i < len(text):
        if text.startswith(open_tok, i):
            depth += 1
            i += len(open_tok)
        elif depth and text.startswith(close_tok, i):
            depth -= 1
            i += len(close_tok)
        else:
            if not depth:
                out.append(text[i])
            i += 1
    return "".join(out)


LINK_FILE = re.compile(r"\[\[(?:Faýl|Surat|File|Image|Kategoriýa|Category|Şekil)[^\]]*(?:\[\[[^\]]*\]\][^\]]*)*\]\]", re.I)
LINK = re.compile(r"\[\[(?:[^|\]]*\|)?([^\]]*)\]\]")
EXT_LINK = re.compile(r"\[https?://[^\s\]]+\s?([^\]]*)\]")
REF = re.compile(r"<ref[^>/]*/>|<ref[^>]*>.*?</ref>", re.S)
TAG = re.compile(r"<[^>]+>")
COMMENT = re.compile(r"<!--.*?-->", re.S)
HEADING = re.compile(r"^=+.*?=+\s*$", re.M)


def clean(wikitext):
    t = COMMENT.sub(" ", wikitext)
    t = REF.sub(" ", t)
    t = strip_nested(t, "{{", "}}")
    t = strip_nested(t, "{|", "|}")
    t = LINK_FILE.sub(" ", t)
    t = LINK.sub(r"\1", t)
    t = EXT_LINK.sub(r"\1", t)
    t = TAG.sub(" ", t)
    t = HEADING.sub(" ", t)
    t = t.replace("'''", "").replace("''", "")
    lines = [ln.strip() for ln in t.splitlines()]
    # Keep prose lines; drop list/table leftovers that are mostly markup.
    return "\n".join(ln for ln in lines if len(ln) > 20 and not ln.startswith(("*", "#", "|", "!", ":", ";")))


def main(src, dst):
    pages = kept = 0
    with open(dst, "w", encoding="utf-8") as out:
        for _, el in ET.iterparse(src, events=("end",)):
            if not el.tag.endswith("}page"):
                continue
            pages += 1
            ns = el.find("./{*}ns")
            text_el = el.find("./{*}revision/{*}text")
            redirect = el.find("./{*}redirect") is not None
            if ns is not None and ns.text == "0" and not redirect and text_el is not None and text_el.text:
                body = clean(text_el.text)
                if body:
                    out.write(body + "\n")
                    kept += 1
            el.clear()
    print(f"{pages} pages, {kept} articles with text")


main(sys.argv[1], sys.argv[2])
