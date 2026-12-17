using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Carries the chosen level from the Menu scene to the Game scene. Static fields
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
}
