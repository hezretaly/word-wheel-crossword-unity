using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The daily puzzle's rules: one puzzle per local day from the language's pool
/// (Assets/Data/&lt;code&gt;/daily.json), playable today only, Reward coins the first time it's
/// done, and a streak of days in a row (one missed day a week is forgiven, see
/// DailySchedule.Streak). Done days are shared by all languages, so switching language
/// doesn't pay twice. Opens with the fortune wheel's daily spin, after UnlockLevels
/// levels (always in TestMode, which also allows replays, without coins).
/// </summary>
public static class DailyPuzzle
{
    public const int UnlockLevels = 5;
    public const int Reward = 100;
    public const string IdPrefix = "daily-"; // save ids: daily-<code>-<yyyy-MM-dd>

    [Serializable]
    private class PoolFile
    {
        public Puzzle[] puzzles;
    }

    [Serializable]
    private class Puzzle
    {
        public string letters;
        public WordPlacement[] words;
    }

    public static string TodayKey => WheelSpin.DayKey(DateTime.Now);

    public static bool Available(LanguageCatalog.Language language) => language.daily != null;

    public static bool Unlocked => TestMode.Enabled || ProgressStore.CompletedCount >= UnlockLevels;

    public static bool IsDone(string dayKey) => ProgressStore.Daily.doneDays.Contains(dayKey);

    public static bool CanPlayToday => Unlocked && (!IsDone(TodayKey) || TestMode.Enabled);

    public static int Streak => DailySchedule.Streak(ProgressStore.Daily.doneDays, DateTime.Now);

    /// <summary>Missed days the streak freeze forgave (one a week), shown with a snowflake.</summary>
    public static HashSet<string> FrozenDays => DailySchedule.FrozenDays(ProgressStore.Daily.doneDays, DateTime.Now);

    public static int BestStreak => ProgressStore.Daily.bestStreak;

    /// <summary>Time until the next puzzle: a new one starts at local midnight.</summary>
    public static TimeSpan UntilNext => DateTime.Today.AddDays(1) - DateTime.Now;

    /// <summary>
    /// The puzzle for a day ("yyyy-MM-dd") as a LevelData made at runtime, named with its save id.
    /// Returns null when the language has no pool.
    /// </summary>
    public static LevelData Load(LanguageCatalog.Language language, string dayKey)
    {
        if (!Available(language)) return null;
        Puzzle[] pool = JsonUtility.FromJson<PoolFile>(language.daily.text).puzzles;
        DateTime day = DateTime.ParseExact(dayKey, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Puzzle puzzle = pool[DailySchedule.PuzzleIndex(day, pool.Length)];

        var level = ScriptableObject.CreateInstance<LevelData>();
        level.name = $"{IdPrefix}{language.code}-{dayKey}";
        level.letters = puzzle.letters;
        level.words = puzzle.words;
        return level;
    }

    /// <summary>Marks the day done; pays Reward the first time (returns the coins paid). The caller saves.</summary>
    public static int Complete(string dayKey)
    {
        DailyState daily = ProgressStore.Daily;
        if (daily.doneDays.Contains(dayKey)) return 0;
        daily.doneDays.Add(dayKey);
        daily.bestStreak = Mathf.Max(daily.bestStreak, Streak);
        ProgressStore.Coins += Reward;
        return Reward;
    }

    /// <summary>A date as the card shows it, e.g. "Sat, Dec 19", in the player's language.</summary>
    public static string FormatDate(DateTime day)
    {
        string weekday = Strings.Get("weekdays").Split(',')[DailySchedule.Weekday(day)];
        string month = Strings.Get("months").Split(',')[day.Month - 1];
        return Strings.Get("date_format", weekday, month, day.Day);
    }
}
