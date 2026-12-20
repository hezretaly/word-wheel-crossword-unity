using System;

/// <summary>Which wheel a spin is for. Each has its own WheelTable.</summary>
public enum WheelKind { Daily, Level, World }

/// <summary>
/// The fortune wheel's rules (design and reasons in Assets/Research/fortune_wheel_plan.md):
/// - Level spins: the first completion of every LevelsPerSpin-th level earns a spin, from the
///   richer world table on a world's last level; once per level number, whichever language
///   finishes it first (each language is new words, but the same journey). Spins are owed in the save until spun, so
///   leaving before spinning doesn't lose them.
/// - Daily spin: one free spin per local calendar day, once DailyUnlockLevels levels are done.
/// - The first spin ever is the welcome spin: labelled, and always WelcomeHints free hints.
/// The prize is chosen and saved before the wheel animates, so closing the app mid-spin
/// neither loses the prize nor allows a re-roll.
/// </summary>
public static class FortuneWheel
{
    public const int LevelsPerSpin = 5;
    public const int DailyUnlockLevels = 5;
    public const int WelcomeHints = 2;

    public static bool IsSpinLevel(int levelIndex) => (levelIndex + 1) % LevelsPerSpin == 0;

    /// <summary>
    /// True while a spin level's spin hasn't been earned in any language. Ask before marking the
    /// level completed, since its own completion would count.
    /// </summary>
    public static bool SpinStillToEarn(int spinLevelIndex) => !ProgressStore.CompletedInAnyLanguage(spinLevelIndex + 1);

    /// <summary>Levels done toward the next spin once this level is done: 1..LevelsPerSpin (a spin level).</summary>
    public static int SpinProgress(int levelIndex) => levelIndex % LevelsPerSpin + 1;

    /// <summary>Records a spin earned on a level's first completion (the caller saves).</summary>
    public static void EarnSpin(bool worldEnd)
    {
        if (worldEnd) ProgressStore.Wheel.owedWorldSpins++;
        else ProgressStore.Wheel.owedLevelSpins++;
    }

    public static int OwedSpins => ProgressStore.Wheel.owedLevelSpins + ProgressStore.Wheel.owedWorldSpins;

    /// <summary>The owed spin to use next: world spins first.</summary>
    public static WheelKind NextOwed => ProgressStore.Wheel.owedWorldSpins > 0 ? WheelKind.World : WheelKind.Level;

    // TestMode opens the daily wheel and lets it spin again and again, for testing.
    public static bool DailyUnlocked => TestMode.Enabled || ProgressStore.CompletedCount >= DailyUnlockLevels;

    public static bool DailyReady => DailyUnlocked
        && (TestMode.Enabled || WheelSpin.DailyReady(ProgressStore.Wheel.lastDailySpin, DateTime.Now));

    /// <summary>Time until the next daily spin: it opens at local midnight.</summary>
    public static TimeSpan UntilDaily => DateTime.Today.AddDays(1) - DateTime.Now;

    public static bool IsWelcome => !ProgressStore.Wheel.welcomeSpun;

    public static bool CanSpin(WheelKind kind) => kind switch
    {
        WheelKind.Daily => DailyReady,
        WheelKind.Level => ProgressStore.Wheel.owedLevelSpins > 0,
        _ => ProgressStore.Wheel.owedWorldSpins > 0,
    };

    /// <summary>
    /// Uses up the spin, picks the slice (the welcome spin lands on its hint prize), pays the
    /// prize and saves. slices: the wheel as shown (WheelTable.SlicesFor, with this week's top
    /// prize). Returns the slice index for the wheel to stop on. Check CanSpin first.
    /// </summary>
    public static int Spin(WheelKind kind, WheelSlice[] slices)
    {
        WheelState wheel = ProgressStore.Wheel;
        int index = wheel.welcomeSpun ? -1 : WheelSpin.Find(slices, PrizeKind.Hint, WelcomeHints);
        if (index < 0) index = WheelSpin.Pick(slices, UnityEngine.Random.value);

        switch (kind)
        {
            case WheelKind.Daily: wheel.lastDailySpin = WheelSpin.DayKey(DateTime.Now); break;
            case WheelKind.Level: wheel.owedLevelSpins--; break;
            default: wheel.owedWorldSpins--; break;
        }
        wheel.welcomeSpun = true;

        WheelSlice prize = slices[index];
        switch (prize.kind)
        {
            case PrizeKind.Coins: ProgressStore.Coins += prize.amount; break;
            case PrizeKind.Hint: ProgressStore.HintStock += prize.amount; break;
            default: ProgressStore.PickStock += prize.amount; break;
        }
        ProgressStore.Save();
        return index;
    }

    /// <summary>A prize as text, e.g. "Coins: +250".</summary>
    public static string PrizeText(WheelSlice slice) => Strings.Get("wheel_prize", PrizeName(slice.kind), slice.amount);

    public static string PrizeName(PrizeKind kind) => Strings.Get(kind switch
    {
        PrizeKind.Coins => "prize_coins",
        PrizeKind.Hint => "prize_hint",
        _ => "prize_pick",
    });
}
