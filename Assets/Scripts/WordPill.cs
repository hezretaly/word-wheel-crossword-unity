using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// The rounded label above the wheel: shows the word being spelled and short messages,
/// and animates the outcome of a swipe (shake, fade, fly into the bonus star).
/// Sizes itself to its text; text wider than maxWidth shrinks to fit.
/// Requirements: a background Image on this object, a CanvasGroup, and a child TMP text.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class WordPill : MonoBehaviour
{
    public const float FlyDuration = 0.45f; // FlyTo, so others can react when it arrives

    [SerializeField] private TMP_Text label;
    [SerializeField] private Vector2 padding = new Vector2(44f, 14f);
    [SerializeField] private float maxWidth = 960f;
    [SerializeField] private float messageSeconds = 1.4f; // how long a message stays before fading

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 homePosition;
    private float baseFontSize;
    private Coroutine running;

    private void Awake()
    {
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false; // never in the way of the wheel or the board
        homePosition = rect.anchoredPosition;
        baseFontSize = label.fontSize;
        Hide();
    }

    /// <summary>The word being spelled; empty hides the pill.</summary>
    public void SetWord(string word)
    {
        Stop();
        if (string.IsNullOrEmpty(word)) Hide();
        else Show(word);
    }

    /// <summary>Shows a message, then fades it out.</summary>
    public void ShowMessage(string message)
    {
        Stop();
        Show(message);
        running = StartCoroutine(FadeOutRoutine(messageSeconds));
    }

    public void FadeOut() => Run(FadeOutRoutine(0f));

    /// <summary>"Not a word": shakes side to side three times, then fades.</summary>
    public void Shake() => Run(ShakeRoutine());

    /// <summary>Flies (shrinking) to target, e.g. the bonus star for a bonus word.</summary>
    public void FlyTo(RectTransform target) => Run(FlyRoutine(target));

    // ---------- Internals ----------

    private void Show(string text)
    {
        label.fontSize = baseFontSize;
        label.text = text;
        // Measure the text unwrapped; shrink the font if it's wider than the screen allows.
        Vector2 size = label.GetPreferredValues(text);
        float available = maxWidth - padding.x * 2f;
        if (size.x > available)
        {
            label.fontSize = baseFontSize * available / size.x;
            size = label.GetPreferredValues(text);
        }
        rect.sizeDelta = size + padding * 2f;
        rect.anchoredPosition = homePosition;
        rect.localScale = Vector3.one;
        group.alpha = 1f;
    }

    private void Hide()
    {
        group.alpha = 0f;
        rect.anchoredPosition = homePosition;
        rect.localScale = Vector3.one;
    }

    private void Run(IEnumerator routine)
    {
        Stop();
        if (group.alpha > 0f) running = StartCoroutine(routine);
    }

    private void Stop()
    {
        if (running != null) StopCoroutine(running);
        running = null;
    }

    private IEnumerator FadeOutRoutine(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        float start = group.alpha;
        yield return Tween.Run(0.25f, p => group.alpha = Mathf.Lerp(start, 0f, p));
        Hide();
    }

    private IEnumerator ShakeRoutine()
    {
        // Three full swings that die away: x = sin(6πp) * 8 * (1 - p).
        yield return Tween.Run(0.3f, p =>
            rect.anchoredPosition = homePosition + new Vector2(Mathf.Sin(p * Mathf.PI * 6f) * 8f * (1f - p), 0f),
            Tween.Linear);
        yield return FadeOutRoutine(0.1f);
    }

    private IEnumerator FlyRoutine(RectTransform target)
    {
        Vector3 from = rect.position;
        yield return Tween.Run(FlyDuration, p =>
        {
            rect.position = Vector3.LerpUnclamped(from, target.position, p);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, p);
            group.alpha = Mathf.Lerp(1f, 0.2f, p);
        }, Tween.EaseInOut);
        Hide();
    }
}
