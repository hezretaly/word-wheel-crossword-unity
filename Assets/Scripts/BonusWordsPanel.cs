using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The bonus-words list opened from the star button: a row per word found this level, newest
/// first, with the start of its meaning and the coins it earned. Only the first few pay, and
/// none on replays; a note says which. Tapping a row raises WordTapped (for the whole meaning);
/// tapping the dimmer or Close hides the list. Starts inactive; Show() activates it.
/// </summary>
public class BonusWordsPanel : MonoBehaviour
{
    /// <summary>A word in the list was tapped.</summary>
    public event Action<string> WordTapped;

    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private WordRow rowTemplate; // inactive; its parent stacks the rows
    [SerializeField] private GameObject emptyText;
    [SerializeField] private TMP_Text note; // which words pay coins

    private readonly List<WordRow> rows = new List<WordRow>(); // reused each time the list opens

    /// <summary>words in the order found; the first paidCount of them earned coinsEach.</summary>
    public void Show(IReadOnlyList<string> words, Meanings meanings, int coinsEach, int paidCount, bool replay)
    {
        countText.text = Strings.Get("bonus_found", words.Count);
        note.text = replay ? Strings.Get("bonus_replay") : Strings.Get("bonus_cap", paidCount);
        if (words.Count > 0) note.text += "\n" + Strings.Get("tap_for_meaning");
        emptyText.SetActive(words.Count == 0);

        gameObject.SetActive(true);
        while (rows.Count < words.Count) AddRow();
        for (int i = 0; i < rows.Count; i++)
        {
            bool used = i < words.Count;
            rows[i].gameObject.SetActive(used);
            if (!used) continue;
            int found = words.Count - 1 - i;
            rows[i].Set(words[found], meanings.Find(words[found]));
            rows[i].SetCoins(found < paidCount ? coinsEach : 0);
        }
        scroll.velocity = Vector2.zero;
        scroll.content.anchoredPosition = Vector2.zero;
        StartCoroutine(ShowRoutine());
    }

    // Button hook: the dimmer behind the card and the Close button.
    public void Hide() => gameObject.SetActive(false);

    private void AddRow()
    {
        WordRow row = Instantiate(rowTemplate, rowTemplate.transform.parent);
        row.name = $"Row_{rows.Count}";
        row.gameObject.SetActive(true); // runs its Awake before it's filled
        row.Button.onClick.AddListener(() => WordTapped?.Invoke(row.Word));
        rows.Add(row);
    }

    private IEnumerator ShowRoutine()
    {
        yield return Tween.Run(0.15f, p =>
        {
            group.alpha = p;
            card.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, p);
        });
    }
}
