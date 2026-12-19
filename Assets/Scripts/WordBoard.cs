using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shows the level's words as a crossword grid of letter boxes, empty until revealed.
/// Revealed letters fly in from the wheel, then the word's boxes pop. Single letters can
/// also be shown as hints, and tapping a box raises CellTapped.
/// Boxes are sized to fit this rect and centred in it.
/// Requirements: fxLayer should be a full-screen rect drawn on top of everything else;
/// the box prefab's Image must be a raycast target for taps to register.
/// </summary>
public class WordBoard : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    [SerializeField] private RectTransform boxPrefab;
    [SerializeField] private RectTransform fxLayer;

    [Header("Layout (canvas units)")]
    [SerializeField] private float maxBoxSize = 130f;
    [SerializeField] private float boxSpacing = 8f;
    [SerializeField] private float fontScale = 0.6f; // letter size relative to the box

    [Header("Colors")]
    [SerializeField] private Color emptyColor = Color.white;
    [SerializeField] private Color filledColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color filledTextColor = Color.white;
    [SerializeField] private Color hintTextColor = new Color(0.2f, 0.6f, 1f);

    [Header("Reveal animation (seconds)")]
    [SerializeField] private float flightDuration = 0.35f;
    [SerializeField] private float letterDelay = 0.07f;
    [SerializeField] private AnimationCurve flightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float flightStartScale = 1f; // relative to the box size
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float popScale = 1.15f;
    [SerializeField] private float celebrateDelay = 0.04f; // between boxes in the level-complete wave

    private class Box
    {
        public RectTransform Rect;
        public Image Background;
        public TMP_Text Label;
    }

    /// <summary>A box was tapped; the argument is its index into the layout's Cells.</summary>
    public event Action<int> CellTapped;

    private CrosswordLayout layout;
    private Box[] boxes = new Box[0];
    private float boxSize;

    // ---------- Public API ----------

    public void Build(CrosswordLayout newLayout)
    {
        StopAllCoroutines();
        foreach (Transform child in transform) Destroy(child.gameObject);
        layout = newLayout;
        boxes = new Box[layout.Cells.Count];
        if (boxes.Length == 0) return;

        // Make sure this rect's size is up to date before measuring it.
        Canvas.ForceUpdateCanvases();
        Rect area = ((RectTransform)transform).rect;

        // Distance between box centres: as big as fits both ways, capped at maxBoxSize.
        float step = Mathf.Min(
            maxBoxSize + boxSpacing,
            (area.width + boxSpacing) / layout.Cols,
            (area.height + boxSpacing) / layout.Rows);
        boxSize = step - boxSpacing;

        // Top-left box centre, so the whole grid is centred on this rect.
        Vector2 origin = new Vector2(-(layout.Cols - 1) * step * 0.5f, (layout.Rows - 1) * step * 0.5f);

        for (int i = 0; i < boxes.Length; i++)
        {
            CrosswordLayout.Cell cell = layout.Cells[i];
            RectTransform rt = Instantiate(boxPrefab, transform);
            rt.name = $"Box_{cell.Row}_{cell.Col}";
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(boxSize, boxSize);
            rt.anchoredPosition = origin + new Vector2(cell.Col * step, -cell.Row * step);

            boxes[i] = new Box
            {
                Rect = rt,
                Background = rt.GetComponent<Image>(),
                Label = rt.GetComponentInChildren<TMP_Text>()
            };
            boxes[i].Background.color = emptyColor;
            boxes[i].Label.fontSize = boxSize * fontScale;
            boxes[i].Label.text = "";
        }
    }

    /// <summary>
    /// Fills a word's boxes. With fromPositions (world space, one per letter) each letter
    /// flies in from there first. onComplete runs after the boxes have popped.
    /// </summary>
    public void Reveal(int wordIndex, IReadOnlyList<Vector3> fromPositions = null, Action onComplete = null)
    {
        // Copy: the wheel reuses its list on the next swipe, possibly mid-animation.
        var from = fromPositions != null ? new List<Vector3>(fromPositions) : null;
        StartCoroutine(RevealRoutine(wordIndex, from, onComplete));
    }

    /// <summary>Fills a word's boxes immediately, e.g. when resuming a saved level.</summary>
    public void FillInstant(int wordIndex)
    {
        foreach (int c in layout.CellsOf(wordIndex)) Fill(boxes[c], LetterOf(c));
    }

    /// <summary>Shows one letter as a hint (coloured text on an empty box), with a pop if animate.</summary>
    public void ShowLetter(int cellIndex, bool animate)
    {
        Box box = boxes[cellIndex];
        box.Label.color = hintTextColor;
        box.Label.text = LetterOf(cellIndex).ToString();
        if (animate) StartCoroutine(Pop(new List<Box> { box }));
    }

    // Clicks on a box bubble up to this parent: uGUI sends the event to the nearest
    // object in the hierarchy that handles it.
    public void OnPointerClick(PointerEventData eventData)
    {
        GameObject hit = eventData.pointerPressRaycast.gameObject;
        int index = Array.FindIndex(boxes, b => b.Rect.gameObject == hit);
        if (index >= 0) CellTapped?.Invoke(index);
    }

    /// <summary>Level-complete wave: every box pops in turn, top-left to bottom-right.</summary>
    public IEnumerator Celebrate()
    {
        IEnumerable<int> order = Enumerable.Range(0, boxes.Length)
            .OrderBy(i => layout.Cells[i].Row + layout.Cells[i].Col);

        foreach (int i in order)
        {
            StartCoroutine(Pop(new List<Box> { boxes[i] }));
            yield return new WaitForSeconds(celebrateDelay);
        }
        yield return new WaitForSeconds(popDuration); // let the last pop finish
    }

    // ---------- Animation ----------

    private IEnumerator RevealRoutine(int wordIndex, List<Vector3> from, Action onComplete)
    {
        IReadOnlyList<int> cellIndices = layout.CellsOf(wordIndex);
        var wordBoxes = new List<Box>();
        foreach (int c in cellIndices) wordBoxes.Add(boxes[c]);

        if (from == null || from.Count != wordBoxes.Count || fxLayer == null)
        {
            for (int i = 0; i < wordBoxes.Count; i++) Fill(wordBoxes[i], LetterOf(cellIndices[i]));
        }
        else
        {
            int arrived = 0;
            for (int i = 0; i < wordBoxes.Count; i++)
            {
                int index = i; // the lambda below must capture this letter's index, not the loop variable
                char letter = LetterOf(cellIndices[index]);
                StartCoroutine(FlyLetter(from[index], wordBoxes[index], letter, () =>
                {
                    Fill(wordBoxes[index], letter);
                    AudioManager.Play(Sound.LetterLand);
                    arrived++;
                }));
                yield return new WaitForSeconds(letterDelay);
            }
            while (arrived < wordBoxes.Count) yield return null;
        }

        yield return Pop(wordBoxes);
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
        label.fontSize = boxSize * fontScale;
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

    private IEnumerator Pop(List<Box> targets)
    {
        for (float t = 0f; t < popDuration; t += Time.deltaTime)
        {
            // Half a sine wave: 0 -> 1 -> 0, so the scale goes up and smoothly back.
            float k = Mathf.Sin(t / popDuration * Mathf.PI);
            foreach (Box b in targets) b.Rect.localScale = Vector3.one * Mathf.Lerp(1f, popScale, k);
            yield return null;
        }
        foreach (Box b in targets) b.Rect.localScale = Vector3.one;
    }

    private char LetterOf(int cellIndex) => layout.Cells[cellIndex].Letter;

    private void Fill(Box box, char letter)
    {
        box.Background.color = filledColor;
        box.Label.color = filledTextColor;
        box.Label.text = letter.ToString();
    }
}
