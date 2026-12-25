using System.Collections.Generic;

/// <summary>
/// Every word the player has ever found, per language, shown on the My words page. A level's
/// own lists are cleared when it's completed, so this is kept separately in the save file.
/// </summary>
public static class WordCollection
{
    public static IReadOnlyList<string> Words(string languageCode) => ProgressStore.WordsOf(languageCode);

    /// <summary>Remembers a found word (once). The caller saves.</summary>
    public static void Add(string languageCode, string word)
    {
        List<string> words = ProgressStore.WordsOf(languageCode);
        if (!words.Contains(word)) words.Add(word);
    }

    /// <summary>
    /// Once per save: collects the words found before this list existed, namely the grid words of
    /// completed levels and the words of levels in progress. (Bonus words of completed levels
    /// weren't kept, so those can't be recovered.)
    /// </summary>
    public static void CollectEarlierWords(LanguageCatalog languages)
    {
        if (ProgressStore.EarlierWordsCollected) return;
        foreach (LanguageCatalog.Language language in languages.languages)
        {
            foreach (LevelData level in language.levels.levels)
            {
                LevelProgress progress = ProgressStore.Find(level);
                if (progress == null) continue;
                if (progress.completed)
                    foreach (WordPlacement placement in level.words) Add(language.code, placement.word.Trim().ToUpperInvariant());
                foreach (string word in progress.foundWords) Add(language.code, word);
                foreach (string word in progress.bonusWords) Add(language.code, word);
            }
        }
        ProgressStore.EarlierWordsCollected = true;
        ProgressStore.Save();
    }
}
