using UnityEngine;

/// <summary>
/// The worlds in order, one ThemePalette each. Levels are grouped into worlds of
/// LevelsPerWorld (the level generator makes 7 × 15). Created by the builder.
/// </summary>
[CreateAssetMenu(fileName = "Themes", menuName = "Word Wheel/Theme Catalog")]
public class ThemeCatalog : ScriptableObject
{
    public const int LevelsPerWorld = 15;

    public ThemePalette[] worlds = new ThemePalette[0];

    public static int WorldOf(int levelIndex) => levelIndex / LevelsPerWorld;

    /// <summary>The palette of the world a level belongs to (levels past the last world use the last).</summary>
    public ThemePalette ForLevel(int levelIndex) => worlds[Mathf.Clamp(WorldOf(levelIndex), 0, worlds.Length - 1)];
}
