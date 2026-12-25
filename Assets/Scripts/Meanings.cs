using System.Collections.Generic;

/// <summary>What a word means, from meanings.txt.</summary>
public class Meaning
{
    public string PartOfSpeech; // "n", "adj"...: the Strings key is "pos_" + this; "" if unknown
    public string BaseForm;     // "cat" for CATS; "" when the word is the base form
    public string Text;         // "" when only the base form is known
}

/// <summary>
/// Pure C# (no Unity types). One language's word meanings, parsed from
/// Assets/Data/&lt;code&gt;/meanings.txt (written by Tools/LevelGen/make_meanings.py): a word per
/// line, tab-separated: WORD, part of speech, base form, an unused field, definition. A form without a
/// line of its own (Turkmen) gets its root's meaning, through the WordDictionary.
/// </summary>
public class Meanings
{
    private readonly Dictionary<string, Meaning> meanings = new Dictionary<string, Meaning>();

    private readonly WordDictionary dictionary;

    public int Count => meanings.Count;

    public Meanings(string file, WordDictionary dictionary)
    {
        this.dictionary = dictionary;
        if (string.IsNullOrEmpty(file)) return;
        foreach (string line in file.Split('\n'))
        {
            string[] parts = line.TrimEnd('\r').Split('\t');
            if (parts.Length != 5) continue;
            meanings[parts[0]] = new Meaning { PartOfSpeech = parts[1], BaseForm = parts[2], Text = parts[4] };
        }
    }

    /// <summary>The word's meaning, or its root's; null if neither a meaning nor a root is known.</summary>
    public Meaning Find(string word)
    {
        if (meanings.TryGetValue(word, out Meaning meaning)) return meaning;
        string root = dictionary.RootOf(word);
        if (root == null) return null;
        meanings.TryGetValue(root, out Meaning rootMeaning);
        return new Meaning
        {
            PartOfSpeech = rootMeaning?.PartOfSpeech ?? "",
            BaseForm = root.ToLowerInvariant(),
            Text = rootMeaning?.Text ?? "",
        };
    }
}
