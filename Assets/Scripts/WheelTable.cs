using System;
using UnityEngine;

/// <summary>
/// One fortune wheel's slices, in order clockwise from the top, and the featured prizes its
/// top slice rotates through, one per week (WheelSpin.WithFeatured). The builder creates the
/// daily, level and world tables from GameBuilder.DefaultWheels only if they're missing (and
/// fills an empty featured list), so odds and prizes tuned in the Inspector survive rebuilds.
/// </summary>
[CreateAssetMenu(fileName = "Wheel", menuName = "Word Wheel/Wheel Table")]
public class WheelTable : ScriptableObject
{
    public WheelSlice[] slices = new WheelSlice[0];
    public WheelSlice[] featured = new WheelSlice[0]; // equal-value top prizes, in turn (weights unused)

    /// <summary>The slices on a given day, with that week's featured top prize.</summary>
    public WheelSlice[] SlicesFor(DateTime day) => WheelSpin.WithFeatured(slices, featured, DailySchedule.WeekNumber(day));
}
