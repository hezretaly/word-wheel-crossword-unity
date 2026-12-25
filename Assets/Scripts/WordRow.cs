using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A tappable word in a list (the My words page, the bonus words): the word, the start of its
/// meaning below it and, in the bonus list, the coins it earned on the right.
/// </summary>
public class WordRow : MonoBehaviour
{
    [SerializeField] private TMP_Text wordText;
    [SerializeField] private TMP_Text meaningText;
    [SerializeField] private TMP_Text coinsText; // only in the bonus list
    [SerializeField] private Button button;

    private float topInset; // the word line's offset from the row's top edge, set by the builder

    private void Awake() => topInset = wordText.rectTransform.offsetMax.y;

    public Button Button => button;
    public string Word { get; private set; }

    public void Set(string word, Meaning meaning)
    {
        Word = word;
        wordText.text = word;
        meaningText.text = meaning == null ? "" : meaning.Text != "" ? meaning.Text : Strings.Get("meaning_base", meaning.BaseForm);

        // The word fills the row's top half, or all of it when there's no meaning below.
        RectTransform rect = wordText.rectTransform;
        rect.anchorMin = new Vector2(0f, meaning != null ? 0.5f : 0f);
        rect.offsetMax = new Vector2(rect.offsetMax.x, meaning != null ? topInset : 0f);
    }

    public void SetCoins(int coins)
    {
        coinsText.text = $"+{coins}";
        coinsText.alpha = coins > 0 ? 1f : 0.5f;
    }
}
