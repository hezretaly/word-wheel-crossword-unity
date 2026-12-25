using System;
using UnityEngine;

/// <summary>
/// The languages the game ships with, each with its own levels and bonus word list.
/// Filled by the builder from Assets/Data/&lt;code&gt;/.
/// </summary>
[CreateAssetMenu(fileName = "Languages", menuName = "Word Wheel/Language Catalog")]
public class LanguageCatalog : ScriptableObject
{
    [Serializable]
    public class Language
    {
        public string code;        // "en"; also prefixes its level asset names, so saves stay separate
        public string displayName; // in the language itself: "Русский"
        public LevelCatalog levels;
        public TextAsset words;    // bonus words, one per line
        public TextAsset daily;    // the daily-puzzle pool (daily.json), or null
        public TextAsset meanings; // word meanings (meanings.txt), or null
    }

    public Language[] languages = new Language[0];

    /// <summary>The player's language, or the first one if their code isn't listed.</summary>
    public Language Current => Array.Find(languages, l => l.code == GameLanguage.Code) ?? languages[0];

    /// <summary>The language after the current one, wrapping around.</summary>
    public Language Next() => languages[(Array.IndexOf(languages, Current) + 1) % languages.Length];
}
