using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Level-complete reward: dims the screen, springs the card in, bursts confetti.
/// Starts inactive; Show() activates it. Its full-screen Image blocks input behind it.
/// </summary>
public class LevelCompletePanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text title;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private ConfettiBurst confetti;

    [Header("Animation (seconds)")]
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float cardDuration = 0.45f;

    public void Show(int levelNumber, bool hasNextLevel)
    {
        title.text = hasNextLevel ? Strings.Get("level_complete", levelNumber) : Strings.Get("all_complete");
        nextButton.SetActive(hasNextLevel);
        gameObject.SetActive(true); // coroutines only run on active objects
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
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

        confetti.Burst();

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
