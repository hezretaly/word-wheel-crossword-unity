using UnityEngine;

/// <summary>
/// One fortune wheel's slices, in order clockwise from the top. The builder creates the
/// daily, level and world tables from GameBuilder.DefaultWheels only if they're missing,
/// so odds and prizes tuned in the Inspector survive rebuilds.
/// </summary>
[CreateAssetMenu(fileName = "Wheel", menuName = "Word Wheel/Wheel Table")]
public class WheelTable : ScriptableObject
{
    public WheelSlice[] slices = new WheelSlice[0];
}
