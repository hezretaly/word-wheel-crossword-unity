using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Circular letter wheel. Place letters on a circle, detect swipes over them,
/// draw the connecting line, and report the word being spelled.
/// Requirements: this object's pivot must be (0.5, 0.5) and it needs an Image
/// with Raycast Target ON so it receives pointer events.
/// </summary>
public class LetterWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("References")]
    [SerializeField] private RectTransform nodePrefab;
    [SerializeField] private UILineGraphic line;

    [Header("Layout (canvas units)")]
    [SerializeField] private float radius = 100f;
    [SerializeField] private float hitRadius = 34f;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color normalTextColor = new Color(0.15f, 0.15f, 0.2f);
    [SerializeField] private Color selectedTextColor = Color.white;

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

    private void Awake()
    {
        rectTransform = (RectTransform)transform;
        if (line != null) line.raycastTarget = false; // the line must never block input
    }

    // ---------- Public API ----------

    public void SetLetters(string newLetters)
    {
        letters = newLetters.ToUpperInvariant();
        chain.Clear();

        foreach (Node old in nodes) Destroy(old.Rect.gameObject);
        nodes.Clear();

        for (int i = 0; i < letters.Length; i++)
        {
            RectTransform rt = Instantiate(nodePrefab, transform);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            // Start at the top and go clockwise.
            float angle = 2f * Mathf.PI * i / letters.Length;
            rt.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;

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

    public void Shuffle()
    {
        if (!chain.IsEmpty) return; // don't shuffle mid-swipe

        char[] arr = letters.ToCharArray();
        for (int i = arr.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        SetLetters(new string(arr));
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
        WordChain.Change change = chain.Hover(hit);

        if (change != WordChain.Change.None)
        {
            RefreshVisuals();
            WordChanged?.Invoke(BuildWord());
        }

        RefreshLine(); // every move, because the last segment follows the finger
    }

    private int FindNodeAt(Vector2 local)
    {
        float best = hitRadius * hitRadius;
        int bestIndex = -1;
        for (int i = 0; i < nodes.Count; i++)
        {
            float d = (nodes[i].Rect.anchoredPosition - local).sqrMagnitude;
            if (d <= best)
            {
                best = d;
                bestIndex = i;
            }
        }
        return bestIndex;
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