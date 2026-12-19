# Word list and sound sources

Everything the level generator reads, where it came from, and its licence. The game ships
derived files (`Assets/Data/<lang>/levels.json`, `words.txt`), so the attributions below
also belong on the game's Credits screen.

| File | Source | Licence |
|---|---|---|
| `en/en_50k.txt` | [FrequencyWords](https://github.com/hermitdave/FrequencyWords) by Hermit Dave, 2018, from OpenSubtitles | CC BY-SA 4.0 (attribution, share-alike) |
| `ru/ru_50k.txt` | [FrequencyWords](https://github.com/hermitdave/FrequencyWords) by Hermit Dave, 2018, from OpenSubtitles | CC BY-SA 4.0 (attribution, share-alike) |
| `ru/wordlist_detcorpus_50000.csv` | [Деткорпус](https://detcorpus.ru/), corpus of Russian prose for children and young adults ([dataset](https://doi.org/10.31860/openlit-2021.4-C001)) | CC0 |
| `tk/tk_TM.dic`, `tk/tk_TM.aff` | [turkmen-spell-check-dictionary](https://github.com/nazartm/turkmen-spell-check-dictionary) by Nazar Annagurban | Apache 2.0 (see `tk/LICENSE`) |
| `tk/tk_freq.txt` | Word counts from the [Turkmen Wikipedia](https://tk.wikipedia.org/) dump (December 2026), lemmatized with the dictionary above | Counted from CC BY-SA 4.0 text |
| macOS `/usr/share/dict/web2`, `propernames` | Webster's Second International Dictionary (1934) | Public domain |
| macOS spell checker | Used at build time to filter words; nothing of it is shipped | — |
| `Assets/Audio/kenney_*` | [Kenney](https://kenney.nl) Interface Sounds, Impact Sounds, Music Jingles | CC0 |

`themes.json`, `blocklist.txt` and `not_targets.txt` are hand-written for this project.

The English list used to be `10000-english.txt` (google-10000-english, derived from the
Google Web Trillion Word Corpus). Its licence advises against commercial use, so it was
replaced by FrequencyWords.
