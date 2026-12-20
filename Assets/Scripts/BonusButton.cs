using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// The star button above Hint: a badge counts the level's bonus words (hidden at 0), and
/// when a bonus word arrives the star bounces and "+N" coins float up from it.
/// Tapping it opens the bonus-words list (wired by the builder).
/// </summary>
public class BonusButton : MonoBehaviour
{
    [SerializeField] private GameObject badge;
    [SerializeField] private TMP_Text badgeText;
    [SerializeField] private TMP_Text gainText; // the floating "+N", child of the star

    private Vector2 gainHome;
    private Coroutine bounce;
    private Coroutine gain;

    private void Awake()
    {
        gainHome = gainText.rectTransform.anchoredPosition;
        gainText.alpha = 0f;
    }

    public void SetCount(int count)
    {
        badge.SetActive(count > 0);
        badgeText.text = count.ToString();
    }

    /// <summary>A bonus word landed: bounce, show the new count, and float "+coins" if any were earned.</summary>
    public void Receive(int count, int coins)
    {
        SetCount(count);
        if (bounce != null) StopCoroutine(bounce);
        bounce = StartCoroutine(BounceRoutine());
        if (coins <= 0) return;
        if (gain != null) StopCoroutine(gain);
        gain = StartCoroutine(GainRoutine(coins));
    }

    private IEnumerator BounceRoutine()
    {
        // Up to 1.2 and back, like a letter landing in the grid.
        yield return Tween.Run(0.3f, p => transform.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(p * Mathf.PI)), Tween.Linear);
    }

    private IEnumerator GainRoutine(int coins)
    {
        gainText.text = $"+{coins}";
        RectTransform rect = gainText.rectTransform;
        yield return Tween.Run(0.8f, p =>
        {
            rect.anchoredPosition = gainHome + new Vector2(0f, 90f * p);
            gainText.alpha = p < 0.6f ? 1f : (1f - p) / 0.4f; // hold, then fade
        });
        gainText.alpha = 0f;
    }
}
