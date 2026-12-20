using UnityEngine;

/// <summary>
/// A testing switch that opens every world and level on the world map, so any of them can be
/// played without finishing the ones before, and lets the daily fortune wheel spin any number
/// of times. Toggled with Tools > Test Mode in the editor, or on a phone by tapping the version
/// line in Settings TapsToToggle times. Kept in PlayerPrefs, so Reset Progress leaves it on.
/// </summary>
public static class TestMode
{
    public const int TapsToToggle = 7;

    private const string Key = "debug.unlockAll";

    // Before the store release, set this to Debug.isDebugBuild so players can't find it.
    public static bool Available => true;

    public static bool Enabled
    {
        get => Available && PlayerPrefs.GetInt(Key, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
