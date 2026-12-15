using TMPro;
using UnityEngine;

/// <summary>
/// Runs one level: feeds letters to the wheel, checks submitted words against
/// the targets, and reveals found words on the board.
/// </summary>
public class LevelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LetterWheel wheel;
    [SerializeField] private WordBoard board;
    [SerializeField] private TMP_Text previewText;

    [Header("Level")]
    [SerializeField] private string letters = "STONE";
    [SerializeField] private string[] words = { "ONE", "TEN", "NOTE", "TONE", "STONE" };

    private WordTargets targets;

    private void Start()
    {
        wheel.WordChanged += OnWordChanged;
        wheel.WordSubmitted += OnWordSubmitted;

        targets = new WordTargets(words);
        board.Build(targets.Words);
        wheel.SetLetters(letters);
        previewText.text = "";
    }

    private void OnDestroy()
    {
        if (wheel == null) return;
        wheel.WordChanged -= OnWordChanged;
        wheel.WordSubmitted -= OnWordSubmitted;
    }

    private void OnWordChanged(string word) => previewText.text = word;

    private void OnWordSubmitted(string word)
    {
        if (word.Length < 2) return; // a tap or single letter isn't an attempt

        switch (targets.Submit(word, out int index))
        {
            case WordTargets.Result.Found:
                previewText.text = "";
                board.Reveal(index, targets.Words[index], wheel.LastWordPositions, () =>
                {
                    if (targets.AllFound) previewText.text = "Level complete!";
                });
                break;
            case WordTargets.Result.AlreadyFound:
                previewText.text = "Already found";
                break;
            case WordTargets.Result.NotATarget:
                previewText.text = "Not in this level";
                break;
        }
    }

    // Hook this to the Shuffle button's OnClick.
    public void OnShuffleClicked() => wheel.Shuffle();
}
