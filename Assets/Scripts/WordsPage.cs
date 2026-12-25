using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The menu's My words page: every word found in the current language, in alphabetical order,
/// with the start of its meaning; tapping one opens the MeaningSheet. The list can reach
/// thousands of words, so only the rows on screen exist: they are moved and refilled as it
/// scrolls. Requirements: content is the ScrollRect's content, anchored to the top.
/// </summary>
public class WordsPage : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform content;
    [SerializeField] private WordRow rowTemplate; // inactive; its height is every row's height
    [SerializeField] private float rowGap = 18f;
    [SerializeField] private float bottomPadding = 80f;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private GameObject emptyText;
    [SerializeField] private MeaningSheet meaningSheet;

    private readonly List<WordRow> rows = new List<WordRow>(); // reused: word i is shown by row i % rows.Count
    private readonly List<int> shown = new List<int>();        // the word index each row shows, or -1
    private List<string> words = new List<string>();
    private Meanings meanings;
    private WordDictionary dictionary;

    private float Step => ((RectTransform)rowTemplate.transform).rect.height + rowGap;

    private void Awake() => scroll.onValueChanged.AddListener(_ => Refresh());

    public void Show(LanguageCatalog.Language language)
    {
        gameObject.SetActive(true);
        dictionary ??= new WordDictionary(language.words != null ? language.words.text : null); // changing language reloads the menu
        meanings ??= new Meanings(language.meanings != null ? language.meanings.text : null, dictionary);
        words = new List<string>(WordCollection.Words(language.code));
        // A word found before an update stopped accepting it stays in the save but isn't listed.
        if (dictionary.Count > 0) words.RemoveAll(word => !dictionary.Contains(word));
        words.Sort(new WordOrder(language.code));
        countText.text = Strings.Get("words_found", words.Count);
        emptyText.SetActive(words.Count == 0);

        Canvas.ForceUpdateCanvases(); // the page may never have been laid out: get real sizes now
        content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(0f, words.Count * Step - rowGap + bottomPadding));
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
        scroll.velocity = Vector2.zero;

        int needed = Mathf.CeilToInt(scroll.viewport.rect.height / Step) + 1;
        while (rows.Count < needed) AddRow();
        for (int i = 0; i < shown.Count; i++) shown[i] = -1;
        Refresh();
    }

    // Button hook: Back.
    public void Hide() => gameObject.SetActive(false);

    private void AddRow()
    {
        WordRow row = Instantiate(rowTemplate, content);
        row.name = $"Row_{rows.Count}";
        row.Button.onClick.AddListener(() => meaningSheet.Show(row.Word, meanings.Find(row.Word)));
        rows.Add(row);
        shown.Add(-1);
    }

    // Puts the words now in view on the rows; a row already showing its word is left alone.
    private void Refresh()
    {
        if (rows.Count == 0) return;
        int first = Mathf.Max(0, Mathf.FloorToInt(content.anchoredPosition.y / Step));
        for (int index = first; index < first + rows.Count; index++)
        {
            int slot = index % rows.Count;
            if (shown[slot] == index) continue;
            shown[slot] = index;
            bool used = index < words.Count;
            rows[slot].gameObject.SetActive(used);
            if (!used) continue;
            rows[slot].Set(words[index], meanings.Find(words[index]));
            var rect = (RectTransform)rows[slot].transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -index * Step);
        }
    }
}
