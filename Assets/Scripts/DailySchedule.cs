using System;
using System.Collections.Generic;

/// <summary>
/// Daily-puzzle calendar rules with no Unity types, so they stay unit-testable. The pool
/// (Tools/LevelGen/make_daily.py) is whole weeks, Monday to Sunday, getting harder through the
/// week; a date's puzzle is its weekday in its week, counted from a fixed Monday and wrapping
/// around the pool. Every player gets the same puzzle on the same local date, offline.
/// </summary>
public static class DailySchedule
{
    private static readonly DateTime Epoch = new DateTime(2024, 1, 1); // a Monday

    /// <summary>Monday = 0 … Sunday = 6.</summary>
    public static int Weekday(DateTime day) => ((int)day.DayOfWeek + 6) % 7;

    public static DateTime WeekStart(DateTime day) => day.Date.AddDays(-Weekday(day));

    /// <summary>Weeks since the epoch Monday (negative before it); changes each Monday.</summary>
    public static int WeekNumber(DateTime day) => FloorDiv((day.Date - Epoch).Days, 7);

    /// <summary>The pool index of a date's puzzle; poolSize is a whole number of weeks.</summary>
    public static int PuzzleIndex(DateTime day, int poolSize)
    {
        int weeks = Math.Max(1, poolSize / 7);
        int week = WeekNumber(day) % weeks;
        if (week < 0) week += weeks; // dates before the epoch
        return week * 7 + Weekday(day);
    }

    /// <summary>
    /// Days with the puzzle done in an unbroken run, ending today, or yesterday while today's
    /// isn't done yet (the streak isn't broken until a whole day passes without one).
    /// A streak freeze bridges a single missed day, once per calendar week: missing one day
    /// doesn't undo a forming habit, but missing many does (Lally et al. 2010, see
    /// Assets/Research/fortune_wheel_evidence.md). A bridged day keeps the run going but
    /// doesn't count in it; two misses in a row, or a second in the same week, end it.
    /// </summary>
    public static int Streak(ICollection<string> doneDays, DateTime today) => Walk(doneDays, today, null);

    /// <summary>The missed days the current streak's freezes bridged ("yyyy-MM-dd").</summary>
    public static HashSet<string> FrozenDays(ICollection<string> doneDays, DateTime today)
    {
        var frozen = new HashSet<string>();
        Walk(doneDays, today, frozen);
        return frozen;
    }

    // Walks back from today counting done days, bridging allowed misses (added to frozen if given).
    private static int Walk(ICollection<string> doneDays, DateTime today, ISet<string> frozen)
    {
        DateTime day = today.Date;
        if (!doneDays.Contains(WheelSpin.DayKey(day))) day = day.AddDays(-1);
        int streak = 0;
        var weeksFrozen = new HashSet<int>();
        while (true)
        {
            if (doneDays.Contains(WheelSpin.DayKey(day)))
            {
                streak++;
            }
            else if (doneDays.Contains(WheelSpin.DayKey(day.AddDays(-1))) && weeksFrozen.Add(WeekNumber(day)))
            {
                frozen?.Add(WheelSpin.DayKey(day)); // a single missed day, this week's freeze still unused
            }
            else
            {
                return streak;
            }
            day = day.AddDays(-1);
        }
    }

    private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
}
