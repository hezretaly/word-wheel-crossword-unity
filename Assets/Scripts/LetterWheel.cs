using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Circular letter wheel. Place letters on a circle, detect swipes over them,
/// draw the connecting line, and report the word being spelled. Selected letters bounce;
/// Shuffle slides the letters around the circle to their new places.
/// Each letter's touch area reaches hitRadius, but less on its inner side when letters are
/// close (see ZoneDistance), so a swipe between two letters doesn't catch the one between them.
/// Colours come from the world's palette (IThemed).
/// Requirements: this object's pivot must be (0.5, 0.5) and it needs an Image
/// with Raycast Target ON so it receives pointer events.
/// </summary>
public class LetterWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IThemed
{
    [Header("References")]
    [SerializeField] private RectTransform nodePrefab;
    [SerializeField] private UILineGraphic line;

    [Header("Layout (canvas units)")]
    [SerializeField] private float radius = 100f;
    [SerializeField] private float hitRadius = 34f; // the most a letter's touch area reaches

    // A swipe from a letter to the one after next passes inside the letter between them, by
    // radius × (1 − cos(slot angle)): 70 units with 7 letters, 92 with 6. Touch areas reach at
    // most this share of that gap inwards, and this share of the distance to the next letter sideways.
    private const float InwardShare = 0.6f;
    private const float SideShare = 0.45f;
    // Going back onto the previous letter (which undoes the last one) needs the finger this
    // deep in its area, so brushing past it on the way to another letter doesn't.
    private const float BacktrackDepth = 0.5f;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.clear; // unselected letters sit straight on the wheel
    [SerializeField] private Color selectedColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color normalTextColor = new Color(0.15f, 0.15f, 0.2f);
    [SerializeField] private Color selectedTextColor = Color.white;

    [Header("Animation (seconds)")]
    [SerializeField] private float selectPopDuration = 0.1f;
    [SerializeField] private float selectPopScale = 1.15f;
    [SerializeField] private float shuffleDuration = 0.3f;

    /// <summary>Fires whenever the in-progress word changes (empty string when released).</summary>
    public event Action<string> WordChanged;

    /// <summary>Fires once when the finger lifts, with the word that was spelled.</summary>
    public event Action<string> WordSubmitted;

    private class Node
    {
        public RectTransform Rect;
        public Image Background;
        public TMP_Text Label;
        public char Letter;
    }

    private readonly List<Node> nodes = new List<Node>();
    private readonly WordChain chain = new WordChain();
    private readonly List<Vector2> linePoints = new List<Vector2>();
    private readonly List<Vector3> lastWordPositions = new List<Vector3>();

    /// <summary>World positions of the letters in the last submitted word, in spelling order.</summary>
    public IReadOnlyList<Vector3> LastWordPositions => lastWordPositions;

    private RectTransform rectTransform;
    private Vector2 pointerLocal;
    private string letters = "";
    private bool shuffling;
    private float inwardReach, sideReach; // this wheel's touch area, set with the letters

    private void Awake()
    {
        rectTransform = (RectTransform)transform;
        if (line != null) line.raycastTarget = false; // the line must never block input
    }

    // ---------- Public API ----------

    public void ApplyTheme(ThemePalette palette)
    {
        selectedColor = palette.select;
        normalTextColor = palette.letter;
        selectedTextColor = palette.selectText;
        if (nodes.Count > 0) RefreshVisuals();
    }

    public void SetLetters(string newLetters)
    {
        letters = newLetters.ToUpperInvariant();
        chain.Clear();

        inwardReach = sideReach = hitRadius;
        if (letters.Length >= 3)
        {
            float slot = 2f * Mathf.PI / letters.Length;
            inwardReach = Mathf.Min(hitRadius, InwardShare * radius * (1f - Mathf.Cos(slot)));
            sideReach = Mathf.Min(hitRadius, SideShare * 2f * radius * Mathf.Sin(slot / 2f));
        }

        foreach (Node old in nodes) Destroy(old.Rect.gameObject);
        nodes.Clear();

        for (int i = 0; i < letters.Length; i++)
        {
            RectTransform rt = Instantiate(nodePrefab, transform);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            rt.anchoredPosition = PositionAt(SlotAngle(i, letters.Length));

            // Letters must not steal pointer events from the wheel itself.
            foreach (Graphic g in rt.GetComponentsInChildren<Graphic>())
                g.raycastTarget = false;

            Node node = new Node
            {
                Rect = rt,
                Background = rt.GetComponent<Image>(),
                Label = rt.GetComponentInChildren<TMP_Text>(),
                Letter = letters[i]
            };
            node.Label.text = letters[i].ToString();
            nodes.Add(node);
        }

        RefreshVisuals();
        RefreshLine();
    }

    /// <summary>Mixes the letters into new places; they slide around the circle to get there.</summary>
    public void Shuffle()
    {
        if (!chain.IsEmpty || shuffling || nodes.Count < 2) return; // not mid-swipe or mid-shuffle

        // order[newSlot] = old slot of the node that moves there (Fisher-Yates shuffle).
        int n = nodes.Count;
        int[] order = new int[n];
        for (int i = 0; i < n; i++) order[i] = i;
        for (int i = n - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        var oldNodes = new List<Node>(nodes);
        var fromAngles = new float[n];
        var sb = new StringBuilder();
        for (int slot = 0; slot < n; slot++)
        {
            nodes[slot] = oldNodes[order[slot]];
            fromAngles[slot] = SlotAngle(order[slot], n);
            sb.Append(nodes[slot].Letter);
        }
        letters = sb.ToString();
        StartCoroutine(SlideRoutine(fromAngles));
    }

    /// <summary>World positions of the letters that spell word, in order (empty if the wheel can't spell it).</summary>
    public List<Vector3> PositionsOf(string word)
    {
        var positions = new List<Vector3>();
        var used = new HashSet<Node>();
        foreach (char letter in word)
        {
            Node node = nodes.Find(n => n.Letter == letter && !used.Contains(n));
            if (node == null) return new List<Vector3>();
            used.Add(node);
            positions.Add(node.Rect.position);
        }
        return positions;
    }

    // ---------- Pointer events (work for mouse and touch) ----------

    public void OnPointerDown(PointerEventData eventData)
    {
        chain.Clear();
        HandlePointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        HandlePointer(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (chain.IsEmpty) return;

        string word = BuildWord();
        lastWordPositions.Clear();
        foreach (int i in chain.Indices) lastWordPositions.Add(nodes[i].Rect.position);
        chain.Clear();
        RefreshVisuals();
        RefreshLine();

        WordChanged?.Invoke("");
        WordSubmitted?.Invoke(word);
    }

    // ---------- Internals ----------

    private void HandlePointer(PointerEventData eventData)
    {
        // Screen position -> position inside the wheel's rect (relative to its pivot).
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, eventData.position, eventData.pressEventCamera, out pointerLocal);

        int hit = FindNodeAt(pointerLocal);
        if (chain.IsPrevious(hit) && ZoneDistance(nodes[hit].Rect.anchoredPosition, pointerLocal) > BacktrackDepth)
            hit = -1; // only grazing the previous letter: keep the word as it is
        WordChain.Change change = chain.Hover(hit);

        if (change != WordChain.Change.None)
        {
            RefreshVisuals();
            if (change == WordChain.Change.Added) StartCoroutine(PopNode(nodes[hit].Rect));
            WordChanged?.Invoke(BuildWord());
        }

        RefreshLine(); // every move, because the last segment follows the finger
    }

    // The letter whose touch area the point is deepest in, or -1.
    private int FindNodeAt(Vector2 local)
    {
        float best = 1f;
        int bestIndex = -1;
        for (int i = 0; i < nodes.Count; i++)
        {
            float d = ZoneDistance(nodes[i].Rect.anchoredPosition, local);
            if (d <= best)
            {
                best = d;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    /// <summary>
    /// How deep a point is in a letter's touch area: 0 at the letter's centre, 1 at the edge.
    /// The area is an oval: inwardReach towards the wheel's centre, hitRadius outwards and
    /// sideReach along the circle towards the neighbours.
    /// </summary>
    private float ZoneDistance(Vector2 letter, Vector2 point)
    {
        Vector2 outward = letter.normalized;
        Vector2 side = new Vector2(-outward.y, outward.x);
        Vector2 offset = point - letter;
        float along = Vector2.Dot(offset, outward);
        along /= along < 0f ? inwardReach : hitRadius;
        float across = Vector2.Dot(offset, side) / sideReach;
        return Mathf.Sqrt(along * along + across * across);
    }

    // Start at the top and go clockwise.
    private static float SlotAngle(int slot, int count) => 2f * Mathf.PI * slot / count;

    private Vector2 PositionAt(float angle) => new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;

    private IEnumerator PopNode(RectTransform node)
    {
        // Half a sine wave: 1 -> selectPopScale -> 1.
        yield return Tween.Run(selectPopDuration,
            p => node.localScale = Vector3.one * Mathf.Lerp(1f, selectPopScale, Mathf.Sin(p * Mathf.PI)),
            Tween.Linear);
    }

    private IEnumerator SlideRoutine(float[] fromAngles)
    {
        shuffling = true;
        int n = nodes.Count;
        var toAngles = new float[n];
        for (int slot = 0; slot < n; slot++)
        {
            // Go the short way round: the difference wrapped into -pi..pi.
            float delta = Mathf.DeltaAngle(fromAngles[slot] * Mathf.Rad2Deg, SlotAngle(slot, n) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            toAngles[slot] = fromAngles[slot] + delta;
        }
        yield return Tween.Run(shuffleDuration, p =>
        {
            for (int slot = 0; slot < n; slot++)
                nodes[slot].Rect.anchoredPosition = PositionAt(Mathf.Lerp(fromAngles[slot], toAngles[slot], p));
        }, Tween.EaseInOut);
        shuffling = false;
    }

    private string BuildWord()
    {
        StringBuilder sb = new StringBuilder();
        foreach (int i in chain.Indices) sb.Append(nodes[i].Letter);
        return sb.ToString();
    }

    private void RefreshVisuals()
    {
        bool[] selected = new bool[nodes.Count];
        foreach (int i in chain.Indices) selected[i] = true;

        for (int i = 0; i < nodes.Count; i++)
        {
            nodes[i].Background.color = selected[i] ? selectedColor : normalColor;
            nodes[i].Label.color = selected[i] ? selectedTextColor : normalTextColor;
        }
    }

    private void RefreshLine()
    {
        linePoints.Clear();
        foreach (int i in chain.Indices) linePoints.Add(nodes[i].Rect.anchoredPosition);
        if (!chain.IsEmpty) linePoints.Add(pointerLocal);

        if (line != null) line.SetPoints(linePoints);
    }
}