using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows each target word as a row of letter boxes, empty until revealed.
/// Requirements: this object needs a VerticalLayoutGroup to stack the rows.
/// </summary>
public class WordBoard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform boxPrefab;

    [Header("Layout (canvas units)")]
    [SerializeField] private float boxSize = 90f;
    [SerializeField] private float boxSpacing = 10f;

    [Header("Colors")]
    [SerializeField] private Color emptyColor = Color.white;
    [SerializeField] private Color filledColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color filledTextColor = Color.white;

    private class Box
    {
        public Image Background;
        public TMP_Text Label;
    }

    private readonly List<Box[]> rows = new List<Box[]>();

    // ---------- Public API ----------

    public void Build(IReadOnlyList<string> words)
    {
        foreach (Transform child in transform) Destroy(child.gameObject);
        rows.Clear();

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
                    Background = rt.GetComponent<Image>(),
                    Label = rt.GetComponentInChildren<TMP_Text>()
                };
                boxes[i].Background.color = emptyColor;
                boxes[i].Label.text = "";
            }
            rows.Add(boxes);
        }
    }

    public void Reveal(int rowIndex, string word)
    {
        Box[] boxes = rows[rowIndex];
        for (int i = 0; i < boxes.Length; i++)
        {
            boxes[i].Background.color = filledColor;
            boxes[i].Label.color = filledTextColor;
            boxes[i].Label.text = word[i].ToString();
        }
    }
}
