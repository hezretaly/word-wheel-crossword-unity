using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows each target word as a row of letter boxes, empty until revealed.
/// Revealed letters fly in from the wheel, then the row pops.
/// Requirements: this object needs a VerticalLayoutGroup to stack the rows, and
/// fxLayer should be a full-screen rect drawn on top of everything else.
/// </summary>
public class WordBoard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform boxPrefab;
    [SerializeField] private RectTransform fxLayer;

    [Header("Layout (canvas units)")]
    [SerializeField] private float boxSize = 90f;
    [SerializeField] private float boxSpacing = 10f;

    [Header("Colors")]
    [SerializeField] private Color emptyColor = Color.white;
    [SerializeField] private Color filledColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color filledTextColor = Color.white;

    [Header("Reveal animation (seconds)")]
    [SerializeField] private float flightDuration = 0.35f;
    [SerializeField] private float letterDelay = 0.07f;
    [SerializeField] private AnimationCurve flightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float flightStartScale = 1.5f; // wheel letters are bigger than boxes
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float popScale = 1.15f;

    private class Box
    {
        public RectTransform Rect;
        public Image Background;
        public TMP_Text Label;
    }

    private readonly List<Box[]> rows = new List<Box[]>();
    private readonly List<RectTransform> rowRects = new List<RectTransform>();

    // ---------- Public API ----------

    public void Build(IReadOnlyList<string> words)
    {
        StopAllCoroutines();
        foreach (Transform child in transform) Destroy(child.gameObject);
        rows.Clear();
        rowRects.Clear();

        foreach (string word in words)
        {
            var rowObj = new GameObject($"Row_{word}", typeof(RectTransform));
            rowObj.transform.SetParent(transform, false);
            rowObj.AddComponent<LayoutElement>().preferredHeight = boxSize;

            var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = boxSpacing;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var boxes = new Box[word.Length];
            for (int i = 0; i < word.Length; i++)
            {
                RectTransform rt = Instantiate(boxPrefab, rowObj.transform);
                var le = rt.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = boxSize;
                le.preferredHeight = boxSize;

                boxes[i] = new Box
                {
                    Rect = rt,
                    Background = rt.GetComponent<Image>(),
                    Label = rt.GetComponentInChildren<TMP_Text>()
                };
                boxes[i].Background.color = emptyColor;
                boxes[i].Label.text = "";
            }
            rows.Add(boxes);
            rowRects.Add((RectTransform)rowObj.transform);
        }
    }

    /// <summary>
    /// Fills a row. With fromPositions (world space, one per letter) each letter flies
    /// in from there first. onComplete runs after the row has popped.
    /// </summary>
    public void Reveal(int rowIndex, string word, IReadOnlyList<Vector3> fromPositions = null, Action onComplete = null)
    {
        // Copy: the wheel reuses its list on the next swipe, possibly mid-animation.
        var from = fromPositions != null ? new List<Vector3>(fromPositions) : null;
        StartCoroutine(RevealRoutine(rowIndex, word, from, onComplete));
    }

    // ---------- Animation ----------

    private IEnumerator RevealRoutine(int rowIndex, string word, List<Vector3> from, Action onComplete)
    {
        Box[] boxes = rows[rowIndex];

        if (from == null || from.Count != boxes.Length || fxLayer == null)
        {
            for (int i = 0; i < boxes.Length; i++) Fill(boxes[i], word[i]);
        }
        else
        {
            int arrived = 0;
            for (int i = 0; i < boxes.Length; i++)
            {
                int index = i; // the lambda below must capture this letter's index, not the loop variable
                StartCoroutine(FlyLetter(from[index], boxes[index], word[index], () =>
                {
                    Fill(boxes[index], word[index]);
                    arrived++;
                }));
                yield return new WaitForSeconds(letterDelay);
            }
            while (arrived < boxes.Length) yield return null;
        }

        yield return Pop(rowRects[rowIndex]);
        onComplete?.Invoke();
    }

    private IEnumerator FlyLetter(Vector3 from, Box target, char letter, Action onArrived)
    {
        RectTransform flyer = Instantiate(boxPrefab, fxLayer);
        flyer.sizeDelta = new Vector2(boxSize, boxSize);
        foreach (Graphic g in flyer.GetComponentsInChildren<Graphic>())
            g.raycastTarget = false; // must not block swipes on the wheel
        flyer.GetComponent<Image>().color = filledColor;
        var label = flyer.GetComponentInChildren<TMP_Text>();
        label.color = filledTextColor;
        label.text = letter.ToString();

        for (float t = 0f; t < flightDuration; t += Time.deltaTime)
        {
            float k = flightCurve.Evaluate(t / flightDuration);
            flyer.position = Vector3.LerpUnclamped(from, target.Rect.position, k);
            flyer.localScale = Vector3.one * Mathf.LerpUnclamped(flightStartScale, 1f, k);
            yield return null; // wait one frame
        }

        Destroy(flyer.gameObject);
        onArrived();
    }

    private IEnumerator Pop(Transform target)
    {
        for (float t = 0f; t < popDuration; t += Time.deltaTime)
        {
            // Half a sine wave: 0 -> 1 -> 0, so the scale goes up and smoothly back.
            float k = Mathf.Sin(t / popDuration * Mathf.PI);
            target.localScale = Vector3.one * Mathf.Lerp(1f, popScale, k);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private void Fill(Box box, char letter)
    {
        box.Background.color = filledColor;
        box.Label.color = filledTextColor;
        box.Label.text = letter.ToString();
    }
}
