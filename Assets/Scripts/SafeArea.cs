using UnityEngine;

/// <summary>
/// Fits this RectTransform to Screen.safeArea: the part of the screen not covered by a
/// notch, rounded corners or the home indicator. Put the UI inside it and keep full-screen
/// backgrounds outside, so colour still reaches the edges. Re-applies if the safe area
/// changes (e.g. switching devices in the Device Simulator).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect applied;
    private Vector2Int appliedScreen;

    private void Awake() => Apply();

    private void Update()
    {
        if (Screen.safeArea != applied || Screen.width != appliedScreen.x || Screen.height != appliedScreen.y)
            Apply();
    }

    private void Apply()
    {
        applied = Screen.safeArea;
        appliedScreen = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width == 0 || Screen.height == 0) return;

        // Anchors are fractions of the parent (the full screen), so the safe area in pixels
        // divided by the screen size gives the anchors directly.
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(applied.xMin / Screen.width, applied.yMin / Screen.height);
        rect.anchorMax = new Vector2(applied.xMax / Screen.width, applied.yMax / Screen.height);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
