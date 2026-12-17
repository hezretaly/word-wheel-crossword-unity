using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the level chosen in the menu (GameSession.LevelIndex): restores saved progress,
/// checks submitted words, saves after every find, and celebrates when the level is done.
/// </summary>
public class LevelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private LetterWheel wheel;
    [SerializeField] private WordBoard board;
    [SerializeField] private TMP_Text previewText;
    [SerializeField] private TMP_Text levelTitle;
    [SerializeField] private LevelCompletePanel completePanel;

    private int levelIndex;
    private WordTargets targets;
    private LevelProgress progress;
    private bool completing;

    private void Start()
    {
        wheel.WordChanged += OnWordChanged;
        wheel.WordSubmitted += OnWordSubmitted;

        levelIndex = Mathf.Clamp(GameSession.LevelIndex, 0, catalog.Count - 1);
        LevelData level = catalog[levelIndex];
        levelTitle.text = $"Level {levelIndex + 1}";

        targets = new WordTargets(level.words.Select(w => w.word));
        board.Build(new CrosswordLayout(level.words));
        wheel.SetLetters(level.letters);
        previewText.text = "";

        // Resume: show the words already found, without animation.
        progress = ProgressStore.GetOrCreate(level.name);
        foreach (string found in progress.foundWords)
        {
            if (targets.Submit(found, out int index) == WordTargets.Result.Found)
                board.FillInstant(index);
        }

        // Only possible if the app closed during the celebration.
        if (targets.AllFound) StartCoroutine(CompleteRoutine());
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
                progress.foundWords.Add(targets.Words[index]);
                ProgressStore.Save();
                board.Reveal(index, wheel.LastWordPositions, () =>
                {
                    if (targets.AllFound) StartCoroutine(CompleteRoutine());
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

    private IEnumerator CompleteRoutine()
    {
        if (completing) yield break; // two reveals can finish after the last word is found
        completing = true;
        wheel.enabled = false; // disabled components stop receiving pointer events

        progress.completed = true;
        progress.foundWords.Clear(); // replaying a finished level starts from an empty board
        ProgressStore.Save();

        yield return board.Celebrate();
        completePanel.Show(levelIndex + 1, levelIndex + 1 < catalog.Count);
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnShuffleClicked() => wheel.Shuffle();

    public void OnNextLevelClicked()
    {
        GameSession.LevelIndex = levelIndex + 1;
        SceneManager.LoadScene(GameSession.GameScene);
    }

    public void OnMenuClicked() => SceneManager.LoadScene(GameSession.MenuScene);
}
