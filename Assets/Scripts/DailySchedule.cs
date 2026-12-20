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
    /// Days in a row with the puzzle done, ending today, or yesterday while today's isn't done
    /// yet (the streak isn't broken until a whole day passes without one).
    /// </summary>
    public static int Streak(ICollection<string> doneDays, DateTime today)
    {
        DateTime day = today.Date;
        if (!doneDays.Contains(WheelSpin.DayKey(day))) day = day.AddDays(-1);
        int streak = 0;
        while (doneDays.Contains(WheelSpin.DayKey(day)))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }

    private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
}
