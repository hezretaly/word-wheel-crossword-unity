using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>What "back" does in a scene; the scene's controller implements it.</summary>
public interface IBackHandler
{
    /// <summary>The full-screen page a back would close, which then slides with the finger; null for anything else.</summary>
    RectTransform BackPage { get; }

    void Back();
}

/// <summary>
/// "Back" on each platform, the way that platform does it:
/// - iPhone: a swipe from the left edge, recognised natively by UIKit's
///   UIScreenEdgePanGestureRecognizer (Assets/Plugins/iOS/BackGesture.mm). iOS handles touches
///   that start at the screen edge specially, so reading Unity's touches misses most of them.
/// - Android: the system owns the edge swipe (and the Back button) and sends Back, which the
///   Input System reports as the Escape key. The app doesn't detect the swipe itself.
/// - Editor: Escape, and an edge drag in the Device Simulator for testing page slides.
/// A full-screen page follows the finger and slides off when released far or fast enough, else
/// springs back; anything else (a card, the game's ☰ sheet) acts once the swipe completes.
/// On the canvas, next to the scene's IBackHandler.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class BackGesture : MonoBehaviour
{
    private const float CompleteDistance = 0.3f; // drag this share of the width to go back...
    private const float FlickSpeed = 1.2f;       // ...or flick faster than this many screen widths per second
    private const float SlideDuration = 0.2f;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void _BackGestureEnable(string receiver);
#endif

    private IBackHandler handler;
    private Canvas canvas;
    private RectTransform page; // the page following the finger, or null
    private bool swiping;
    private bool sliding;

    private void Awake()
    {
        handler = GetComponent<IBackHandler>();
        canvas = GetComponent<Canvas>();
    }

    private void Start()
    {
#if UNITY_IOS && !UNITY_EDITOR
        _BackGestureEnable(gameObject.name); // native swipes arrive in OnNativeEdgeSwipe
#endif
    }

    private void Update()
    {
        if (sliding) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            page = handler.BackPage;
            if (page != null) StartCoroutine(Slide(complete: true));
            else handler.Back();
            return;
        }
#if UNITY_EDITOR
        EditorTouch();
#endif
    }

    /// <summary>From the native recognizer: "&lt;phase&gt; &lt;dx&gt; &lt;vx&gt;" (see BackGesture.mm).</summary>
    public void OnNativeEdgeSwipe(string message)
    {
        string[] parts = message.Split(' ');
        if (parts.Length != 3) return;
        int phase = int.Parse(parts[0], CultureInfo.InvariantCulture);
        float dx = float.Parse(parts[1], CultureInfo.InvariantCulture);
        float vx = float.Parse(parts[2], CultureInfo.InvariantCulture);
        switch (phase)
        {
            case 0: Begin(); break;
            case 1: Move(dx); break;
            case 2: End(dx, vx); break;
            default: End(0f, 0f); break; // cancelled: spring back
        }
    }

    // ---------- The swipe, in screen widths ----------

    private void Begin()
    {
        if (sliding) return;
        swiping = true;
        page = handler.BackPage;
    }

    private void Move(float dx)
    {
        if (swiping && page != null) SetPageX(Mathf.Max(0f, dx) * CanvasWidth);
    }

    private void End(float dx, float vx)
    {
        if (!swiping) return;
        swiping = false;
        bool complete = dx > CompleteDistance || (vx > FlickSpeed && dx > 0.05f);
        if (page != null) StartCoroutine(Slide(complete));
        else if (complete) handler.Back();
    }

    private float CanvasWidth => ((RectTransform)canvas.transform).rect.width;

    // Slides the page off to the right and goes back, or springs it back into place.
    private IEnumerator Slide(bool complete)
    {
        sliding = true;
        RectTransform target = page;
        float from = target.anchoredPosition.x;
        float to = complete ? CanvasWidth : 0f;
        yield return Tween.Run(SlideDuration, p => target.anchoredPosition = new Vector2(Mathf.Lerp(from, to, p), 0f));
        if (complete)
        {
            handler.Back();
            target.anchoredPosition = Vector2.zero; // in place for the next time it opens
        }
        sliding = false;
    }

    private void SetPageX(float x) => page.anchoredPosition = new Vector2(x, 0f);

#if UNITY_EDITOR
    // Device Simulator stand-in for the native recognizer: a drag starting at the left edge.
    private float lastX, speed;

    private void EditorTouch()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null) return;
        var touch = touchscreen.primaryTouch;
        float width = Screen.width;
        Vector2 position = touch.position.ReadValue();

        if (touch.press.wasPressedThisFrame)
        {
            if (touch.startPosition.ReadValue().x > width * 0.06f) return;
            lastX = position.x;
            speed = 0f;
            Begin();
            return;
        }
        if (!swiping) return;

        float dx = (position.x - touch.startPosition.ReadValue().x) / width;
        if (Time.unscaledDeltaTime > 0f) speed = Mathf.Lerp(speed, (position.x - lastX) / width / Time.unscaledDeltaTime, 0.5f);
        lastX = position.x;
        if (touch.press.isPressed) Move(dx);
        else End(dx, speed);
    }
#endif
}
