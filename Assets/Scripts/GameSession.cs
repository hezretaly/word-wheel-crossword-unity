using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// Carries the chosen level (or today's daily puzzle) from the Menu scene to the Game scene. Static fields
/// survive scene loads (but not app restarts — saved progress lives in ProgressStore).
/// </summary>
// Domain reload is disabled in this project's Play Mode settings, so statics would keep
// their values between Play sessions in the editor. [AutoStaticsCleanup] makes Unity reset
// them on every Play; it needs the class to be partial.
public static partial class GameSession
{
    public const string MenuScene = "Menu";
    public const string GameScene = "Game";

    [AutoStaticsCleanup] public static int LevelIndex;
    // The daily puzzle's day ("yyyy-MM-dd") when playing it, else null. LevelIndex then only
    // picks the world whose theme the puzzle wears (the player's current one).
    [AutoStaticsCleanup] public static string DailyDay;

    // Mobile builds run at 30 fps unless asked otherwise, which makes moving UI look choppy
    // on a 60 Hz screen. Runs once at app start, before the first scene loads.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SetFrameRate() => Application.targetFrameRate = 60;
}
