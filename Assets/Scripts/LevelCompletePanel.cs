using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Level-complete reward: dims the screen, springs the card in, bursts confetti.
/// Finishing a world shows the World complete version: the next world's name and twice the
/// confetti; the daily puzzle shows its coins and streak. When a fortune-wheel spin is owed, a Spin button stands in for Next until
/// SpinsDone. Colours come from the world's theme (ThemeRoles set by the builder).
/// Starts inactive; Show() activates it. Its full-screen Image blocks input behind it.
/// </summary>
public class LevelCompletePanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle; // World complete only: the world that opens next
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject spinButton;
    [SerializeField] private ConfettiBurst confetti;

    [Header("Animation (seconds)")]
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float cardDuration = 0.45f;

    private bool hasNextLevel;

    public void Show(int levelNumber, bool hasNextLevel, bool spin)
    {
        title.text = hasNextLevel ? Strings.Get("level_complete", levelNumber) : Strings.Get("all_complete");
        subtitle.gameObject.SetActive(false);
        Open(hasNextLevel, spin, bursts: 1);
    }

    /// <summary>The last level of a world: next is the world it opens, or null after the last world.</summary>
    public void ShowWorldComplete(ThemePalette finished, ThemePalette next, bool spin)
    {
        title.text = Strings.Get("world_complete", finished.DisplayName);
        subtitle.gameObject.SetActive(next != null);
        if (next != null) subtitle.text = Strings.Get("world_unlocked", next.DisplayName);
        Open(next != null, spin, bursts: 2);
    }

    /// <summary>The daily puzzle: the coins it paid (0 if already done today), the streak and the best streak.</summary>
    public void ShowDaily(int coins, int streak, int best)
    {
        title.text = Strings.Get("daily_complete");
        subtitle.gameObject.SetActive(true);
        subtitle.text = Strings.Get("daily_result", coins, streak, best);
        Open(hasNextLevel: false, spin: false, bursts: 1);
    }

    /// <summary>Every owed spin is used: Next takes the Spin button's place.</summary>
    public void SpinsDone()
    {
        spinButton.SetActive(false);
        nextButton.SetActive(hasNextLevel);
    }

    private void Open(bool hasNextLevel, bool spin, int bursts)
    {
        this.hasNextLevel = hasNextLevel;
        spinButton.SetActive(spin);
        nextButton.SetActive(hasNextLevel && !spin);
        gameObject.SetActive(true); // coroutines only run on active objects
        StartCoroutine(ShowRoutine(bursts));
    }

    private IEnumerator ShowRoutine(int bursts)
    {
        group.alpha = 0f;
        group.interactable = false; // no button presses until the card has landed
        card.localScale = Vector3.zero;

        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            group.alpha = t / fadeDuration;
            yield return null;
        }
        group.alpha = 1f;

        for (int i = 0; i < bursts; i++) confetti.Burst();

        for (float t = 0f; t < cardDuration; t += Time.deltaTime)
        {
            card.localScale = Vector3.one * EaseOutBack(t / cardDuration);
            yield return null;
        }
        card.localScale = Vector3.one;
        group.interactable = true;
    }

    // Goes past 1 and settles back: the springy "pop in" feel.
    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = x - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }
}
