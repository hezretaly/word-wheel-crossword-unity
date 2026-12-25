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
| `Assets/Data/en/meanings.txt` | [WordNet 3.0](https://wordnet.princeton.edu/) definitions, first gloss only | WordNet licence: keep the copyright notice (`en/WORDNET_LICENSE.txt`, and the short form in the credits) |
| `Assets/Data/ru/meanings.txt` | [Russian Wiktionary](https://ru.wiktionary.org/) definitions, shortened | CC BY-SA 4.0 (the file itself is under the same licence) |
| `Assets/Data/tk/meanings.txt` | [Turkmen Wiktionary](https://tk.wiktionary.org/) definitions, shortened (always in Turkmen, never translations) | CC BY-SA 4.0 (the file itself is under the same licence). Many Turkmen entries cite the 1962 explanatory dictionary |
| `Assets/Art/Worlds/garden, home, coast, desert, mountain, city .jpg` | Pexels photos [29443342](https://www.pexels.com/photo/serene-green-meadow-in-misty-light-29443342/), [36178818](https://www.pexels.com/photo/modern-living-room-with-leather-sofa-and-plant-36178818/), [5326901](https://www.pexels.com/photo/magnificent-view-of-ocean-beneath-light-pink-sky-5326901/), [22484265](https://www.pexels.com/photo/dune-ridge-in-the-desert-from-a-birds-eye-view-22484265/), [1530216](https://www.pexels.com/photo/grayscale-photo-of-mountain-peak-and-clouds-1530216/), [9360522](https://www.pexels.com/photo/new-york-city-cityscape-under-a-pink-sky-9360522/), cropped | [Pexels licence](https://www.pexels.com/license/) (free use, no credit required) |
| `Assets/Art/Worlds/cosmos.jpg` | [Milky Way over Paranal](https://www.eso.org/public/images/mw_vertical_ut4_pano-cc/), Juan Carlos Muñoz-Mateos/ESO, cropped | CC BY 4.0: the full credit line must be visible (Settings credits) |
| `Assets/Audio/kenney_*` | [Kenney](https://kenney.nl) Interface Sounds, Impact Sounds, Music Jingles | CC0 |

`themes.json`, `blocklist.txt` and `not_targets.txt` are hand-written for this project.

The English list used to be `10000-english.txt` (google-10000-english, derived from the
Google Web Trillion Word Corpus). Its licence advises against commercial use, so it was
replaced by FrequencyWords.

`tk/meanings_extra.txt`: Turkmen meanings written for this game, not copied from a dictionary. enedilim.com (the 1962 Academy dictionary) was not used: its word pages refuse automated requests, its offline database is encrypted, and it gives no licence for reuse.

`ru/forms.txt` (inflected form to base word) was made with [pymorphy3](https://github.com/no-plagiarism/pymorphy3) (MIT) from the [OpenCorpora](https://opencorpora.org/) dictionary (CC BY-SA 3.0); `ru/meanings.txt` shows those base words, so OpenCorpora is in the credits.

`tk/forms.txt` (Turkmen form to root) was made by `lemmatize_tk.py` from the Hunspell dictionary's rules. Which roots exist was checked against the alphabetical word lists on [enedilim.com](https://enedilim.com/sozluk). `tk/meanings_enedilim.txt` (about 1,300 definitions) and `tk/roots_enedilim.txt` come from the same site: the project's owner asked, and the site was glad to have them used (2026-12-24) and doesn't mind them being public in this repository (2026-12-25).
