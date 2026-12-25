#!/usr/bin/env python3
"""Downloads the Wiktionary pages make_meanings.py reads into out/meanings_cache/ (gitignored).

  python3 Tools/LevelGen/fetch_wiktionary.py            # tk, then ru: a few minutes

Only words that can be made from a wheel (main levels and daily puzzles) are fetched. Requests
go one at a time with a pause, as Wikimedia asks, and every batch is cached as it arrives, so
an interrupted run carries on where it stopped.
"""
from __future__ import annotations

import json
import subprocess
import sys
import time
import urllib.parse

from meanings_common import CACHE, findable_words, other_spellings, russian_forms

PAUSE = 0.6  # seconds between requests


def api(host: str, params: dict) -> dict:
    query = urllib.parse.urlencode({**params, "action": "query", "format": "json", "formatversion": 2, "maxlag": 5})
    for attempt in range(6):
        run = subprocess.run(["curl", "-s", "--compressed", "-m", "40", "-A", "wordlist-builder/1.0",
                              f"https://{host}/w/api.php?{query}"], capture_output=True)
        time.sleep(PAUSE)
        try:
            data = json.loads(run.stdout)
            if "error" not in data:
                return data
        except ValueError:
            pass  # throttled or no connection: wait and try again
        time.sleep(5 * (attempt + 1))
    raise SystemExit(f"{host} keeps refusing; run again later to continue.")


def listing(host: str, params: dict, key: str) -> set[str]:
    titles, params = set(), dict(params)
    while True:
        data = api(host, params)
        titles |= {page["title"] for page in data["query"][key]}
        if "continue" not in data:
            return titles
        params.update(data["continue"])


def fetch_pages(name: str, host: str, titles: list[str]) -> None:
    """Page texts into <name>.json: {title: wikitext, or "" if there's no such page}."""
    path = CACHE / f"{name}.json"
    pages = json.loads(path.read_text("utf-8")) if path.exists() else {}
    todo = [t for t in titles if t not in pages]
    for start in range(0, len(todo), 50):
        batch = todo[start:start + 50]
        params = {"prop": "revisions", "rvprop": "content", "rvslots": "main", "titles": "|".join(batch)}
        got = {}
        while True:
            data = api(host, params)
            for page in data["query"]["pages"]:
                if page.get("revisions"):
                    got[page["title"]] = page["revisions"][0]["slots"]["main"]["content"]
            if "continue" not in data:
                break
            params.update(data["continue"])
        pages.update({title: got.get(title, "") for title in batch})
        path.write_text(json.dumps(pages, ensure_ascii=False), "utf-8")
        print(f"{name}: {start + len(batch)}/{len(todo)}", flush=True)
    print(f"{name}: done, {sum(1 for t in titles if pages.get(t))} of {len(titles)} have a page", flush=True)


def main() -> None:
    CACHE.mkdir(parents=True, exist_ok=True)
    langs = sys.argv[1:] or ["tk", "ru"]
    if "tk" in langs:
        words = {w.lower() for w in findable_words("tk")}
        listed = listing("tk.wiktionary.org", {"list": "allpages", "aplimit": 500, "apfilterredir": "nonredirects"}, "allpages")
        fetch_pages("tk_tk", "tk.wiktionary.org", sorted(words & listed))
    if "ru" in langs:
        grid = findable_words("ru", grid_only=True)
        rest = findable_words("ru") - grid
        fetch_pages("ru_ru", "ru.wiktionary.org", [w.lower() for w in sorted(grid) + sorted(rest)])  # grid words first
        # Words whose page has no Russian entry: follow redirects and try Ё for Е.
        pages = json.loads((CACHE / "ru_ru.json").read_text("utf-8"))
        more = {t for w in grid | rest if "{{-ru-}}" not in pages[w.lower()] for t in other_spellings(w.lower(), pages)}
        fetch_pages("ru_ru", "ru.wiktionary.org", sorted(more))
        # Base words of inflected forms (ВОДЫ -> вода), whose meaning the forms show.
        fetch_pages("ru_ru", "ru.wiktionary.org", sorted({b for bases in russian_forms().values() for b in bases}))


if __name__ == "__main__":
    main()
