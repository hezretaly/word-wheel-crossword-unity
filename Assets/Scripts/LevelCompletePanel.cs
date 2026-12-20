using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Level-complete reward: dims the screen, springs the card in, bursts confetti.
/// Finishing a world shows the World complete version: the next world's name and twice the
/// confetti; the daily puzzle shows its coins and streak. A main level's first completion shows
/// progress toward the next wheel spin, five pips that fill level by level: seeing a reward come
/// closer keeps people going, and right after a reward is when they're likeliest to stop
/// (Assets/Research/fortune_wheel_evidence.md). When a spin is owed, a Spin button stands in
/// for Next until SpinsDone. Colours come from the world's theme.
/// Starts inactive; Show() activates it. Its full-screen Image blocks input behind it.
/// </summary>
public class LevelCompletePanel : MonoBehaviour, IThemed
{
    [Header("References")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle; // the next spin, the world that opens next, or the daily result
    [SerializeField] private GameObject spinPipsRow;
    [SerializeField] private Image[] spinPips; // FortuneWheel.LevelsPerSpin of them
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject spinButton;
    [SerializeField] private ConfettiBurst confetti;

    [Header("Animation (seconds)")]
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float cardDuration = 0.45f;

    private bool hasNextLevel;
    private ThemePalette palette;
    private int filledPips; // 0 hides the row

    public void ApplyTheme(ThemePalette palette) => this.palette = palette;

    /// <summary>
    /// spinProgress: levels done toward the next wheel spin, 1..LevelsPerSpin (all of them = a
    /// spin earned now), or 0 to hide the row (replays, which earn no spins).
    /// </summary>
    public void Show(int levelNumber, bool hasNextLevel, bool spin, int spinProgress)
    {
        title.text = hasNextLevel ? Strings.Get("level_complete", levelNumber) : Strings.Get("all_complete");
        subtitle.gameObject.SetActive(spinProgress > 0);
        if (spinProgress >= spinPips.Length) subtitle.text = Strings.Get("spin_earned");
        else if (spinProgress > 0) subtitle.text = Strings.Get("next_spin", levelNumber + spinPips.Length - spinProgress);
        SetPips(spinProgress);
        Open(hasNextLevel, spin, bursts: 1);
    }

    /// <summary>The last level of a world: next is the world it opens, or null after the last world.</summary>
    public void ShowWorldComplete(ThemePalette finished, ThemePalette next, bool spin)
    {
        title.text = Strings.Get("world_complete", finished.DisplayName);
        subtitle.gameObject.SetActive(next != null);
        if (next != null) subtitle.text = Strings.Get("world_unlocked", next.DisplayName);
        SetPips(0);
        Open(next != null, spin, bursts: 2);
    }

    /// <summary>The daily puzzle: the coins it paid (0 if already done today), the streak and the best streak.</summary>
    public void ShowDaily(int coins, int streak, int best)
    {
        title.text = Strings.Get("daily_complete");
        subtitle.gameObject.SetActive(true);
        subtitle.text = Strings.Get("daily_result", coins, streak, best);
        SetPips(0);
        Open(hasNextLevel: false, spin: false, bursts: 1);
    }

    /// <summary>Every owed spin is used: Next takes the Spin button's place.</summary>
    public void SpinsDone()
    {
        spinButton.SetActive(false);
        nextButton.SetActive(hasNextLevel);
    }

    // Fills the first `filled` pips; the newest pops in once the card has landed (PopPips).
    private void SetPips(int filled)
    {
        filledPips = filled;
        spinPipsRow.SetActive(filled > 0);
        for (int i = 0; i < spinPips.Length; i++)
        {
            spinPips[i].color = i < filled ? palette.select : palette.tileEmptyBorder;
            spinPips[i].transform.localScale = Vector3.one;
        }
    }

    // The pip this level filled pops; with all of them full, they all pop in a quick wave.
    private IEnumerator PopPips()
    {
        if (filledPips <= 0) yield break;
        bool full = filledPips >= spinPips.Length;
        int first = full ? 0 : filledPips - 1;
        for (int i = first; i < filledPips; i++)
        {
            Transform pip = spinPips[i].transform;
            StartCoroutine(Tween.Run(0.3f, p => pip.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, p)));
            if (full) yield return new WaitForSeconds(0.06f);
        }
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
        StartCoroutine(PopPips());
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
