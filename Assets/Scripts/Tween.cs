using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Minimal tweening for coroutines, so animations need no package:
/// StartCoroutine(Tween.Run(0.25f, p => rect.localScale = Vector3.one * Mathf.Lerp(1.2f, 1f, p)));
/// step receives progress 0..1 (eased), and always gets a final call with 1.
/// </summary>
public static class Tween
{
    public static IEnumerator Run(float duration, Action<float> step, Func<float, float> ease = null)
    {
        ease ??= EaseOut;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            step(ease(t / duration));
            yield return null;
        }
        step(1f);
    }

    /// <summary>Fast start, gentle stop (cubic).</summary>
    public static float EaseOut(float p) => 1f - (1f - p) * (1f - p) * (1f - p);

    public static float EaseInOut(float p) => p < 0.5f ? 4f * p * p * p : 1f - Mathf.Pow(-2f * p + 2f, 3f) / 2f;

    public static float Linear(float p) => p;
}
