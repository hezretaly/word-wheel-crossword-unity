using System.Collections.Generic;

/// <summary>
/// Pure C# (no Unity types). Alphabetical order for upper-case words in a language.
/// English and Russian (the word lists write Ё as Е) sort by character code; Turkmen
/// has its own order, where Ä comes after E, Ž after J and so on.
/// </summary>
public class WordOrder : IComparer<string>
{
    private const string TurkmenAlphabet = "ABÇDEÄFGHIJŽKLMNŇOÖPRSŞTUÜWYÝZ";

    private readonly string alphabet; // null: by character code

    public WordOrder(string languageCode) => alphabet = languageCode == "tk" ? TurkmenAlphabet : null;

    public int Compare(string a, string b)
    {
        if (alphabet == null) return string.CompareOrdinal(a, b);
        for (int i = 0; i < a.Length && i < b.Length; i++)
        {
            int difference = alphabet.IndexOf(a[i]) - alphabet.IndexOf(b[i]);
            if (difference != 0) return difference;
        }
        return a.Length - b.Length;
    }
}
