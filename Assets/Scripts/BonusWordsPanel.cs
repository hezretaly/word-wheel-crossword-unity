using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// The bonus-words list opened from the star button: the words found this level and the
/// coins each earned. Only the first few pay, and none on replays; a note says which. Tapping the dimmer or Close hides it.
/// Starts inactive; Show() activates it.
/// </summary>
public class BonusWordsPanel : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text listText;     // inside a scroll view, for long lists
    [SerializeField] private TMP_Text note; // which words pay coins
    [SerializeField] private Color coinColor = new Color(0.72f, 0.46f, 0.09f);

    /// <summary>words in the order found; the first paidCount of them earned coinsEach.</summary>
    public void Show(IReadOnlyList<string> words, int coinsEach, int paidCount, bool replay)
    {
        countText.text = Strings.Get("bonus_found", words.Count);
        note.text = replay ? Strings.Get("bonus_replay") : Strings.Get("bonus_cap", paidCount);

        if (words.Count == 0)
        {
            listText.alignment = TextAlignmentOptions.Top;
            listText.text = Strings.Get("bonus_empty");
        }
        else
        {
            // Newest first; <pos> puts the coins in a column on the right.
            string coins = ColorUtility.ToHtmlStringRGB(coinColor);
            var text = new StringBuilder();
            for (int i = words.Count - 1; i >= 0; i--)
                text.Append(words[i]).Append($"<pos=80%><color=#{coins}>+{(i < paidCount ? coinsEach : 0)}</color>\n");
            listText.alignment = TextAlignmentOptions.TopLeft;
            listText.text = text.ToString().TrimEnd('\n');
        }

        gameObject.SetActive(true);
        StartCoroutine(ShowRoutine());
    }

    // Button hook: the dimmer behind the card and the Close button.
    public void Hide() => gameObject.SetActive(false);

    private IEnumerator ShowRoutine()
    {
        yield return Tween.Run(0.15f, p =>
        {
            group.alpha = p;
            card.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, p);
        });
    }
}
