using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Pure C# (no Unity types). The level's target words and which have been found.
/// Words are stored upper-case, in the order given, so indices match the level's placements.
/// </summary>
public class WordTargets
{
    public enum Result { Found, AlreadyFound, NotATarget }

    private readonly List<string> words;
    private readonly bool[] found;

    public IReadOnlyList<string> Words => words;
    public int FoundCount { get; private set; }
    public bool AllFound => FoundCount == words.Count;

    public WordTargets(IEnumerable<string> targets)
    {
        words = targets.Select(w => (w ?? "").Trim().ToUpperInvariant()).ToList();
        found = new bool[words.Count];
    }

    /// <param name="index">Index into Words of the matched word, or -1 if none.</param>
    public Result Submit(string word, out int index)
    {
        index = words.IndexOf(word.ToUpperInvariant());
        if (index < 0) return Result.NotATarget;
        if (found[index]) return Result.AlreadyFound;

        found[index] = true;
        FoundCount++;
        return Result.Found;
    }

    public bool IsFound(int index) => found[index];
}
