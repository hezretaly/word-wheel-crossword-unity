using UnityEngine;

/// <summary>
/// The language the player picked, as a code like "en" (LanguageCatalog maps it to levels
/// and words). Stored in PlayerPrefs: it's a device preference, so Reset Progress keeps it.
/// </summary>
public static class GameLanguage
{
    private const string Key = "set.lang";

    public static string Code
    {
        get => PlayerPrefs.GetString(Key, DefaultCode());
        set
        {
            PlayerPrefs.SetString(Key, value);
            PlayerPrefs.Save();
        }
    }

    // First launch follows the phone's language where we have it. (SystemLanguage has no
    // Turkmen entry, so Turkmen players pick it in the menu.)
    private static string DefaultCode() =>
        Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en";
}
