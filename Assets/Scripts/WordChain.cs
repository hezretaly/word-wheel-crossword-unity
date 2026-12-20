using System.Collections.Generic;

/// <summary>
/// Pure C# (no Unity types). Tracks which wheel letters are selected, in order.
/// The wheel UI feeds it "the finger is over letter N" and it decides what that means.
/// </summary>
public class WordChain
{
    public enum Change { None, Added, Removed }

    private readonly List<int> indices = new List<int>();

    public IReadOnlyList<int> Indices => indices;
    public bool IsEmpty => indices.Count == 0;

    /// <summary>True if the letter is the one before the last: going back onto it undoes the last.</summary>
    public bool IsPrevious(int index) => indices.Count >= 2 && indices[indices.Count - 2] == index;

    /// <param name="index">Index of the letter under the finger, or -1 if none.</param>
    public Change Hover(int index)
    {
        if (index < 0) return Change.None;

        int count = indices.Count;

        // Finger moved back onto the previous letter: undo the last one (backtracking).
        if (IsPrevious(index))
        {
            indices.RemoveAt(count - 1);
            return Change.Removed;
        }

        // Already in the chain (including the current last one): ignore.
        if (indices.Contains(index)) return Change.None;

        indices.Add(index);
        return Change.Added;
    }

    public void Clear() => indices.Clear();
}