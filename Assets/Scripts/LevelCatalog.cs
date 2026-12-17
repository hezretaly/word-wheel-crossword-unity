using UnityEngine;

/// <summary>The ordered list of levels shown in the menu. Level numbers are positions in this list.</summary>
[CreateAssetMenu(fileName = "LevelCatalog", menuName = "Word Wheel/Level Catalog")]
public class LevelCatalog : ScriptableObject
{
    public LevelData[] levels = new LevelData[0];

    public int Count => levels.Length;
    public LevelData this[int index] => levels[index];
}
