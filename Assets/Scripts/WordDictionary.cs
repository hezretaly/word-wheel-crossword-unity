using System;
using System.Collections.Generic;

/// <summary>
/// Pure C# (no Unity types). The set of valid words in one language, used to accept bonus
/// words that aren't in the crossword. Built from words.txt: a word per line, or (Turkmen, where one
/// word has dozens of forms) a line per root: ROOT, a tab, then its forms separated by spaces.
/// "-ROOT" is a root that isn't accepted itself: it only says what its forms come from.
/// ToUpperInvariant matches the generator's uppercasing (Turkmen i -> I, not İ).
/// </summary>
public class WordDictionary
{
    private readonly HashSet<string> words = new HashSet<string>();
    private readonly Dictionary<string, string> roots = new Dictionary<string, string>(); // form -> root

    public int Count => words.Count;

    public WordDictionary(string wordList)
    {
        if (string.IsNullOrEmpty(wordList)) return;
        foreach (string line in wordList.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Trim().ToUpperInvariant().Split('\t');
            string root = parts[0].TrimStart('-');
            if (root == parts[0]) words.Add(root);
            if (parts.Length < 2) continue;
            foreach (string form in parts[1].Split(' '))
            {
                words.Add(form);
                roots[form] = root;
            }
        }
    }

    public bool Contains(string word) => words.Contains(word.ToUpperInvariant());

    /// <summary>The word this one is a form of (AKMAK for AKDY), or null if it's a root or that isn't known.</summary>
    public string RootOf(string word) => roots.TryGetValue(word.ToUpperInvariant(), out string root) ? root : null;
}
