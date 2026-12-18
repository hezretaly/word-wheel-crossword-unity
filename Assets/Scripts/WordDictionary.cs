using System;
using System.Collections.Generic;

/// <summary>
/// Pure C# (no Unity types). The set of valid English words, used to accept bonus words
/// that aren't in the crossword. Built from a word list with one word per line.
/// </summary>
public class WordDictionary
{
    private readonly HashSet<string> words = new HashSet<string>();

    public int Count => words.Count;

    public WordDictionary(string wordList)
    {
        if (string.IsNullOrEmpty(wordList)) return;
        foreach (string line in wordList.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            words.Add(line.Trim().ToUpperInvariant());
    }

    public bool Contains(string word) => words.Contains(word.ToUpperInvariant());
}
