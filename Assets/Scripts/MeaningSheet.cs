using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The word-meaning sheet: slides up from the bottom with the word, its part of speech and its
/// definition. Opened from the My words page, a found word in the grid and the bonus list.
/// Tapping the dimmer or Close hides it. Starts inactive; Show() activates it.
/// </summary>
public class MeaningSheet : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform sheet; // anchored to the bottom edge
    [SerializeField] private TMP_Text wordText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private TMP_Text definitionText;

    /// <summary>meaning may be null: the sheet then says there's none yet.</summary>
    public void Show(string word, Meaning meaning)
    {
        wordText.text = word;
        detailText.text = meaning != null ? Detail(meaning) : "";
        definitionText.text = !string.IsNullOrEmpty(meaning?.Text) ? meaning.Text : Strings.Get("no_meaning");

        gameObject.SetActive(true);
        float height = sheet.rect.height;
        StartCoroutine(Tween.Run(0.25f, p =>
        {
            group.alpha = p;
            sheet.anchoredPosition = new Vector2(0f, Mathf.Lerp(-height, 0f, p));
        }));
    }

    // "noun · form of cat"
    private static string Detail(Meaning meaning)
    {
        var parts = new List<string>();
        if (meaning.PartOfSpeech != "") parts.Add(Strings.Get("pos_" + meaning.PartOfSpeech));
        if (meaning.BaseForm != "") parts.Add(Strings.Get("meaning_base", meaning.BaseForm));
        return string.Join(" · ", parts);
    }

    // Button hook: the dimmer behind the sheet and the Close button.
    public void Hide() => gameObject.SetActive(false);
}
