// Native side of Haptics.cs: Unity calls _HapticImpact through [DllImport("__Internal")].
// Files in Assets/Plugins/iOS are copied into the Xcode project and compiled with the app.
#import <UIKit/UIKit.h>

extern "C" void _HapticImpact(int strength)
{
    // One generator per strength, created on first use and kept, so taps start instantly.
    static UIImpactFeedbackGenerator *generators[3];
    int index = strength < 0 ? 0 : (strength > 2 ? 2 : strength);
    if (generators[index] == nil)
    {
        UIImpactFeedbackStyle styles[3] = { UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy };
        generators[index] = [[UIImpactFeedbackGenerator alloc] initWithStyle:styles[index]];
    }
    [generators[index] impactOccurred];
    [generators[index] prepare]; // warms the Taptic Engine for the next tap
}
