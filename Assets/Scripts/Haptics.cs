using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Short taps of vibration: Haptics.Light(), Medium(), Heavy(). Unity's Handheld.Vibrate()
/// only gives one long buzz, so this talks to the phone directly: on iOS a tiny native
/// plugin (Assets/Plugins/iOS/Haptics.mm, Apple's UIImpactFeedbackGenerator), on Android the
/// system Vibrator through JNI. Does nothing in the editor. Off when the player turns
/// Vibration off in Settings (PlayerPrefs, a device preference).
/// </summary>
public static partial class Haptics
{
    private const string EnabledKey = "set.vib";

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(EnabledKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void Light() => Play(0);
    public static void Medium() => Play(1);
    public static void Heavy() => Play(2);

    private static void Play(int strength)
    {
        if (!Enabled) return;
#if UNITY_IOS && !UNITY_EDITOR
        _HapticImpact(strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(strength);
#endif
    }

#if UNITY_IOS && !UNITY_EDITOR
    // Implemented in Assets/Plugins/iOS/Haptics.mm; "__Internal" = linked into the app itself.
    [DllImport("__Internal")] private static extern void _HapticImpact(int strength);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] private static AndroidJavaObject vibrator;
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] private static int sdk;

    private static void PlayAndroid(int strength)
    {
        if (vibrator == null)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            sdk = version.GetStatic<int>("SDK_INT");
        }
        if (vibrator == null) return;

        if (sdk >= 29)
        {
            // Predefined effects: EFFECT_TICK = 2, EFFECT_CLICK = 0, EFFECT_HEAVY_CLICK = 5.
            int effectId = strength == 0 ? 2 : strength == 1 ? 0 : 5;
            using var effects = new AndroidJavaClass("android.os.VibrationEffect");
            using var effect = effects.CallStatic<AndroidJavaObject>("createPredefined", effectId);
            vibrator.Call("vibrate", effect);
        }
        else
        {
            vibrator.Call("vibrate", (long)(strength == 0 ? 10 : strength == 1 ? 20 : 40));
        }
    }
#endif

    // Never called. Referencing Handheld.Vibrate makes Unity add Android's VIBRATE permission.
    private static void RequestVibratePermission() => Handheld.Vibrate();
}
