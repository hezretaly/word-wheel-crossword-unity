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
/// Revealed letters fly in from the wheel and each box pops as its letter lands. Single
/// letters can be shown as hints (the box flips), found words can pulse, and tapping a box
/// raises CellTapped.
/// Boxes are sized to fit this rect and centred in it.
/// Colours come from the world's palette (IThemed).
/// Requirements: fxLayer should be a full-screen rect drawn on top of everything else;
/// the box prefab's Image (the tile's border) must be a raycast target for taps to register,
/// with a child Image named "Fill" inset inside it and a TMP text.
/// </summary>
public class WordBoard : MonoBehaviour, IPointerClickHandler, IThemed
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
    [SerializeField] private Color emptyBorderColor = new Color(0.71f, 0.83f, 0.96f);
    [SerializeField] private Color filledColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color filledTextColor = Color.white;
    [SerializeField] private Color hintTextColor = new Color(0.05f, 0.27f, 0.49f); // a hint letter on an empty tile

    [Header("Reveal animation (seconds)")]
    [SerializeField] private float flightDuration = 0.25f;
    [SerializeField] private float letterDelay = 0.05f;
    [SerializeField] private AnimationCurve flightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float flightStartScale = 1f; // relative to the box size
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float popScale = 1.2f;    // a landed box starts this big and settles to 1
    [SerializeField] private float pulseDuration = 0.4f; // "already found": two pulses
    [SerializeField] private float flipDuration = 0.3f;
    [SerializeField] private float celebrateDelay = 0.04f; // between boxes in the level-complete wave

    private class Box
    {
        public RectTransform Rect;
        public Image Border;     // the box itself, a little bigger than Background
        public Image Background;
        public TMP_Text Label;
        public bool Filled; // part of a found word (a hint mustn't repaint it)
    }

    /// <summary>A box was tapped; the argument is its index into the layout's Cells.</summary>
    public event Action<int> CellTapped;

    private CrosswordLayout layout;
    private Box[] boxes = new Box[0];
    private float boxSize;

    // ---------- Public API ----------

    public void ApplyTheme(ThemePalette palette)
    {
        emptyColor = palette.tileEmpty;
        emptyBorderColor = palette.tileEmptyBorder;
        filledColor = palette.tileFilled;
        filledTextColor = palette.tileFilledText;
        hintTextColor = palette.text;
    }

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
                Border = rt.GetComponent<Image>(),
                Background = rt.Find("Fill").GetComponent<Image>(),
                Label = rt.GetComponentInChildren<TMP_Text>()
            };
            boxes[i].Border.color = emptyBorderColor;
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

    /// <summary>Shows one letter as a hint (coloured text on an empty box); animate flips the box over.</summary>
    public void ShowLetter(int cellIndex, bool animate)
    {
        Box box = boxes[cellIndex];
        if (animate)
        {
            StartCoroutine(FlipRoutine(box, cellIndex));
            return;
        }
        box.Label.color = hintTextColor;
        box.Label.text = LetterOf(cellIndex).ToString();
    }

    /// <summary>"Already found": the word's boxes pulse twice.</summary>
    public void Pulse(int wordIndex)
    {
        var wordBoxes = new List<Box>();
        foreach (int c in layout.CellsOf(wordIndex)) wordBoxes.Add(boxes[c]);
        StartCoroutine(Tween.Run(pulseDuration, p =>
        {
            float k = Mathf.Abs(Mathf.Sin(p * Mathf.PI * 2f)); // two bumps
            foreach (Box b in wordBoxes) b.Rect.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, k);
        }, Tween.Linear));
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
            yield return Pop(wordBoxes);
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
                    StartCoroutine(Settle(wordBoxes[index]));
                    arrived++;
                }));
                yield return new WaitForSeconds(letterDelay);
            }
            while (arrived < wordBoxes.Count) yield return null;
            yield return new WaitForSeconds(popDuration); // let the last box settle
        }

        onComplete?.Invoke();
    }

    private IEnumerator FlyLetter(Vector3 from, Box target, char letter, Action onArrived)
    {
        RectTransform flyer = Instantiate(boxPrefab, fxLayer);
        flyer.sizeDelta = new Vector2(boxSize, boxSize);
        foreach (Graphic g in flyer.GetComponentsInChildren<Graphic>())
            g.raycastTarget = false; // must not block swipes on the wheel
        flyer.GetComponent<Image>().color = filledColor;
        flyer.Find("Fill").GetComponent<Image>().color = filledColor;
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

    // A landed box: starts at popScale and eases back to 1.
    private IEnumerator Settle(Box box)
    {
        yield return Tween.Run(popDuration, p => box.Rect.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, p));
    }

    // Hint: the box turns edge-on (scale X to 0), the letter appears, and it turns back.
    private IEnumerator FlipRoutine(Box box, int cellIndex)
    {
        float half = flipDuration / 2f;
        yield return Tween.Run(half, p => box.Rect.localScale = new Vector3(1f - p, 1f, 1f), Tween.Linear);
        if (!box.Filled) // the hint may have completed a word mid-flip
        {
            box.Label.color = hintTextColor;
            box.Label.text = LetterOf(cellIndex).ToString();
        }
        yield return Tween.Run(half, p => box.Rect.localScale = new Vector3(p, 1f, 1f));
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
        box.Filled = true;
        box.Border.color = filledColor;
        box.Background.color = filledColor;
        box.Label.color = filledTextColor;
        box.Label.text = letter.ToString();
    }
}
