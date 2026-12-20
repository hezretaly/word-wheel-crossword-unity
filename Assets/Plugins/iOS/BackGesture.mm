// Native side of BackGesture.cs: the left-edge "swipe to go back" through Apple's own
// UIScreenEdgePanGestureRecognizer, the recognizer UIKit apps use for this. iOS treats touches
// that start at the screen edge specially, so polling Unity's touches misses most edge swipes;
// this recognizer is built for them. It reports each step to Unity with UnitySendMessage as
// "<phase> <dx> <vx>": phase 0 began, 1 moved, 2 ended, 3 cancelled; dx (distance) and vx
// (speed per second) in screen widths. Once it recognizes a swipe, iOS cancels that touch for
// Unity's view (cancelsTouchesInView), so the swipe doesn't also press a button or scroll a list.
#import <UIKit/UIKit.h>

extern UIViewController *UnityGetGLViewController();
extern "C" void UnitySendMessage(const char *obj, const char *method, const char *msg);

@interface SozBackGestureTarget : NSObject
@property (nonatomic, copy) NSString *receiver; // the GameObject with BackGesture
- (void)handle:(UIScreenEdgePanGestureRecognizer *)recognizer;
@end

@implementation SozBackGestureTarget
- (void)handle:(UIScreenEdgePanGestureRecognizer *)recognizer
{
    int phase;
    switch (recognizer.state)
    {
        case UIGestureRecognizerStateBegan: phase = 0; break;
        case UIGestureRecognizerStateChanged: phase = 1; break;
        case UIGestureRecognizerStateEnded: phase = 2; break;
        case UIGestureRecognizerStateCancelled:
        case UIGestureRecognizerStateFailed: phase = 3; break;
        default: return;
    }
    UIView *view = recognizer.view;
    CGFloat width = view.bounds.size.width;
    if (width <= 0 || self.receiver == nil) return;
    CGFloat dx = [recognizer translationInView:view].x / width;
    CGFloat vx = [recognizer velocityInView:view].x / width;
    NSString *message = [NSString stringWithFormat:@"%d %f %f", phase, dx, vx];
    UnitySendMessage(self.receiver.UTF8String, "OnNativeEdgeSwipe", message.UTF8String);
}
@end

static SozBackGestureTarget *target;
static UIScreenEdgePanGestureRecognizer *recognizer;

// Called by each scene's BackGesture; the recognizer is added to Unity's view once and kept.
extern "C" void _BackGestureEnable(const char *receiver)
{
    if (recognizer == nil)
    {
        target = [[SozBackGestureTarget alloc] init];
        recognizer = [[UIScreenEdgePanGestureRecognizer alloc] initWithTarget:target action:@selector(handle:)];
        recognizer.edges = UIRectEdgeLeft;
        [UnityGetGLViewController().view addGestureRecognizer:recognizer];
    }
    target.receiver = [NSString stringWithUTF8String:receiver];
}
