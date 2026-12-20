using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>What a fortune-wheel slice pays: coins, or free hints for the Hint or Pick button.</summary>
public enum PrizeKind { Coins, Hint, Pick }

[Serializable]
public class WheelSlice
{
    public PrizeKind kind;
    public int amount;
    public float weight; // relative odds: a slice with twice the weight comes up twice as often
}

/// <summary>
/// Fortune-wheel rules with no Unity types, so they stay unit-testable: weighted picks,
/// the daily reset and the wheel angles. Slices sit clockwise from the top, all the same size;
/// their odds come from the weights, not from their size (the odds are shown to the player).
/// </summary>
public static class WheelSpin
{
    public static float TotalWeight(IReadOnlyList<WheelSlice> slices)
    {
        float total = 0f;
        foreach (WheelSlice slice in slices) total += Math.Max(0f, slice.weight);
        return total;
    }

    /// <summary>A slice's chance, 0..1.</summary>
    public static float Chance(IReadOnlyList<WheelSlice> slices, int index)
    {
        float total = TotalWeight(slices);
        return total > 0f ? Math.Max(0f, slices[index].weight) / total : 0f;
    }

    /// <summary>The slice a roll in [0, 1] lands on: each slice owns a stretch of the roll as long as its weight.</summary>
    public static int Pick(IReadOnlyList<WheelSlice> slices, double roll)
    {
        double target = roll * TotalWeight(slices);
        double end = 0;
        int last = -1;
        for (int i = 0; i < slices.Count; i++)
        {
            if (slices[i].weight <= 0f) continue;
            end += slices[i].weight;
            last = i;
            if (target < end) return i;
        }
        return last; // roll == 1, or rounding at the very end
    }

    /// <summary>The first slice paying exactly this prize, or -1.</summary>
    public static int Find(IReadOnlyList<WheelSlice> slices, PrizeKind kind, int amount)
    {
        for (int i = 0; i < slices.Count; i++)
            if (slices[i].kind == kind && slices[i].amount == amount) return i;
        return -1;
    }

    /// <summary>The rarest slice (the top prize), which the wheel highlights.</summary>
    public static int Rarest(IReadOnlyList<WheelSlice> slices)
    {
        int rarest = 0;
        for (int i = 1; i < slices.Count; i++)
            if (slices[i].weight < slices[rarest].weight) rarest = i;
        return rarest;
    }

    /// <summary>
    /// The slices with the top prize (the rarest slice) swapped for this week's featured prize,
    /// taking the featured prizes in turn, one per week. The slice keeps its weight, so the odds
    /// don't change; featured prizes should be worth the same, so the economy doesn't either.
    /// Varied rewards hold their appeal longer than the same one every time (see
    /// Assets/Research/fortune_wheel_evidence.md). No featured prizes: the slices unchanged.
    /// </summary>
    public static WheelSlice[] WithFeatured(IReadOnlyList<WheelSlice> slices, IReadOnlyList<WheelSlice> featured, int week)
    {
        var result = new WheelSlice[slices.Count];
        for (int i = 0; i < slices.Count; i++) result[i] = slices[i];
        if (featured == null || featured.Count == 0 || slices.Count == 0) return result;

        int top = Rarest(slices);
        WheelSlice pick = featured[((week % featured.Count) + featured.Count) % featured.Count];
        result[top] = new WheelSlice { kind = pick.kind, amount = pick.amount, weight = slices[top].weight };
        return result;
    }

    // ---------- Daily wheel ----------

    /// <summary>A local calendar day as "yyyy-MM-dd", which sorts in date order as plain text.</summary>
    public static string DayKey(DateTime time) => time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// True once the calendar day is later than the day of the last daily spin. If the clock
    /// was turned back (lastDay is in the future), the wheel waits rather than paying again.
    /// </summary>
    public static bool DailyReady(string lastDay, DateTime now) =>
        string.IsNullOrEmpty(lastDay) || string.CompareOrdinal(DayKey(now), lastDay) > 0;

    // ---------- Angles ----------
    // Rotations are z angles in degrees (counter-clockwise positive, as in Unity). The wheel
    // spins clockwise, so its rotation decreases. At rotation R, the slice under a pointer at
    // the top is floor((R mod 360) / sliceAngle).

    /// <summary>
    /// The rotation that stops slice index under the top pointer after at least `turns` full
    /// clockwise turns from current. offset (-0.5..0.5) is where in the slice it stops: 0 is the middle.
    /// </summary>
    public static float StopRotation(int index, int count, float current, int turns, float offset)
    {
        float slice = 360f / count;
        double target = (index + 0.5 + offset) * slice;
        double limit = current - 360.0 * turns;
        target -= 360.0 * Math.Ceiling((target - limit) / 360.0); // the first such angle at or past limit
        return (float)target;
    }

    /// <summary>Counts slice edges: changes by one each time an edge passes the pointer.</summary>
    public static int EdgeCount(float rotation, int count) => (int)Math.Floor(rotation / (360.0 / count));
}
