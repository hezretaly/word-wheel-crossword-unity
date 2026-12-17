using System;
using System.Linq;
using UnityEngine;

/// <summary>
/// One level: the wheel's letters and the hand-placed crossword words.
/// Create via Assets > Create > Word Wheel > Level. The asset's name is its id in the
/// save file, so renaming a level asset resets players' progress on it.
/// </summary>
[CreateAssetMenu(fileName = "Level", menuName = "Word Wheel/Level")]
public class LevelData : ScriptableObject
{
    public string letters;
    public WordPlacement[] words = new WordPlacement[0];

    // Runs in the editor whenever the asset is changed in the Inspector.
    private void OnValidate()
    {
        if (words == null) return;

        try { new CrosswordLayout(words); }
        catch (ArgumentException e) { Debug.LogError($"{name}: {e.Message}", this); }

        string available = (letters ?? "").ToUpperInvariant();
        foreach (WordPlacement w in words)
        {
            if (w == null || string.IsNullOrWhiteSpace(w.word)) continue;
            string word = w.word.Trim().ToUpperInvariant();
            foreach (char c in word.Distinct())
            {
                if (word.Count(x => x == c) > available.Count(x => x == c))
                    Debug.LogError($"{name}: '{word}' needs more {c}s than the letters '{letters}' have.", this);
            }
        }
    }
}
