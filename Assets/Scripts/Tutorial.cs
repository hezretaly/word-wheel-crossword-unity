using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Teaches each thing the first time it matters (from the design drafts), without blocking play:
/// - Swipe: on level 1 a hand traces the first word on the wheel until the player touches it,
///   and again after a few idle seconds, until a word is found.
/// - Hint: from level 2, after a while without finding a word, points at the bulb and gives
///   one free hint. Pick: the same from level 3, once the player can afford it.
/// - Bonus: the first bonus word explains that extra words earn coins.
/// Each step shows once, remembered in PlayerPrefs; Reset Progress brings them back.
/// LevelController tells it what the player does. Nothing here catches touches.
/// </summary>
public class Tutorial : MonoBehaviour
{
    private enum Step { Swipe, Hint, Pick, Bonus }

    private const float SwipeStartDelay = 0.8f;
    private const float SwipeIdleDelay = 4f;   // the hand comes back after this long without a touch
    private const float NudgeDelay = 15f;      // stuck: this long without a word or a tap
    private const float SecondsPerLetter = 0.35f;

    [SerializeField] private LetterWheel wheel;
    [SerializeField] private RectTransform hand; // its pivot is the fingertip
    [SerializeField] private CanvasGroup handGroup;
    [SerializeField] private CanvasGroup bubble;
    [SerializeField] private TMP_Text bubbleText;
    [SerializeField] private RectTransform hintButton;
    [SerializeField] private RectTransform pickButton;
    [SerializeField] private RectTransform bonusButton;

    /// <summary>The Hint step added a free hint to the stock.</summary>
    public event Action FreeHintGiven;

    private bool running;
    private Step? waiting;       // the step that shows once the player has been idle long enough
    private string swipeWord;
    private int pickCost;
    private float quietSince;    // the last touch, tap or found word
    private float delay;
    private Coroutine showing;
    private RectTransform pulsing;

    private static string Key(Step step) => "tut." + step.ToString().ToLowerInvariant();
    private static bool Done(Step step) => PlayerPrefs.GetInt(Key(step), 0) == 1;

    private static void MarkDone(Step step)
    {
        PlayerPrefs.SetInt(Key(step), 1);
        PlayerPrefs.Save();
    }

    /// <summary>Shows every step again (Reset Progress).</summary>
    public static void Forget()
    {
        foreach (Step step in Enum.GetValues(typeof(Step))) PlayerPrefs.DeleteKey(Key(step));
    }

    private void Awake() => HideAll();

    /// <summary>Starts watching a level played for the first time (not a replay or a daily puzzle).</summary>
    public void Begin(int levelIndex, string firstWord, int pickHintCost)
    {
        running = true;
        pickCost = pickHintCost;
        swipeWord = firstWord;
        quietSince = Time.time;
        if (levelIndex == 0 && !Done(Step.Swipe)) Wait(Step.Swipe, SwipeStartDelay);
        else if (levelIndex >= 1 && !Done(Step.Hint)) Wait(Step.Hint, NudgeDelay);
        else if (levelIndex >= 2 && !Done(Step.Pick)) Wait(Step.Pick, NudgeDelay);
    }

    /// <summary>The player touched the wheel or a button: get out of the way.</summary>
    public void Touched()
    {
        quietSince = Time.time;
        HideAll();
        if (waiting == Step.Swipe) delay = SwipeIdleDelay;
    }

    public void WordFound()
    {
        quietSince = Time.time;
        if (!running || waiting != Step.Swipe) return;
        waiting = null;
        MarkDone(Step.Swipe);
        ShowBubble("tut_rest", null, after: 1.2f, seconds: 2.5f); // once the letters have landed
    }

    public void BonusFound()
    {
        if (!running || Done(Step.Bonus)) return;
        MarkDone(Step.Bonus);
        ShowBubble("tut_bonus", bonusButton, after: WordPill.FlyDuration + 0.2f, seconds: 3f);
    }

    /// <summary>The level is done: nothing more to teach here.</summary>
    public void End()
    {
        running = false;
        waiting = null;
        HideAll();
    }

    private void Wait(Step step, float seconds)
    {
        waiting = step;
        delay = seconds;
    }

    private void Update()
    {
        if (!running || waiting == null || showing != null || Time.time - quietSince < delay) return;
        switch (waiting)
        {
            case Step.Swipe:
                showing = StartCoroutine(SwipeRoutine());
                break;
            case Step.Hint:
                waiting = null;
                MarkDone(Step.Hint); // before giving the hint, so it can't be given twice
                ProgressStore.HintStock++;
                ProgressStore.Save();
                FreeHintGiven?.Invoke();
                ShowBubble("tut_hint", hintButton);
                break;
            case Step.Pick:
                if (ProgressStore.PickStock == 0 && ProgressStore.Coins < pickCost) return;
                waiting = null;
                MarkDone(Step.Pick);
                ShowBubble("tut_pick", pickButton);
                break;
        }
    }

    // ---------- Showing ----------

    private void HideAll()
    {
        if (showing != null) StopCoroutine(showing);
        showing = null;
        if (pulsing != null) pulsing.localScale = Vector3.one;
        pulsing = null;
        bubble.alpha = 0f;
        handGroup.alpha = 0f;
    }

    // seconds = 0: stays until the player touches something.
    private void ShowBubble(string key, RectTransform target, float after = 0f, float seconds = 0f)
    {
        HideAll();
        showing = StartCoroutine(BubbleRoutine(key, target, after, seconds));
    }

    private IEnumerator BubbleRoutine(string key, RectTransform target, float after, float seconds)
    {
        if (after > 0f) yield return new WaitForSeconds(after);
        bubbleText.text = Strings.Get(key);
        pulsing = target;
        float start = Time.time;
        while (seconds <= 0f || Time.time - start < seconds)
        {
            float t = Time.time - start;
            bubble.alpha = Mathf.Clamp01(t / 0.2f);
            if (target != null) target.localScale = Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(t * Mathf.PI)));
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
        pulsing = null;
        yield return Tween.Run(0.25f, p => bubble.alpha = 1f - p);
        showing = null;
    }

    // The hand presses on the word's first letter, slides over the others, lifts and starts again.
    private IEnumerator SwipeRoutine()
    {
        bubbleText.text = Strings.Get("tut_swipe");
        StartCoroutine(Tween.Run(0.2f, p => { if (showing != null) bubble.alpha = p; }));
        while (true)
        {
            // Read each time round, as Shuffle moves the letters.
            List<Vector3> path = wheel.PositionsOf(swipeWord);
            if (path.Count < 2) yield break;
            hand.position = path[0];
            yield return Tween.Run(0.25f, p =>
            {
                handGroup.alpha = p;
                hand.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.95f, p); // presses down
            });
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 from = path[i - 1], to = path[i];
                yield return Tween.Run(SecondsPerLetter, p => hand.position = Vector3.Lerp(from, to, p), Tween.EaseInOut);
            }
            yield return Tween.Run(0.25f, p =>
            {
                handGroup.alpha = 1f - p;
                hand.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.15f, p);
            });
            yield return new WaitForSeconds(0.6f);
        }
    }
}
