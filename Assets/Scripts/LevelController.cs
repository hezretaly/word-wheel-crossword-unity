using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runs the level chosen in the menu (GameSession.LevelIndex): restores saved progress,
/// checks submitted words (grid words, then bonus words from the dictionary), sells
/// letter hints for coins earned with bonus words, saves after every change, and
/// celebrates when the level is done.
/// </summary>
public class LevelController : MonoBehaviour
{
    private const int MinBonusLength = 3;

    [Header("References")]
    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private TextAsset wordList; // one word per line; bonus words are off without it
    [SerializeField] private LetterWheel wheel;
    [SerializeField] private WordBoard board;
    [SerializeField] private TMP_Text previewText;
    [SerializeField] private TMP_Text levelTitle;
    [SerializeField] private TMP_Text bonusText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private Button pickHintButton;
    [SerializeField] private LevelCompletePanel completePanel;

    [Header("Hints")]
    [SerializeField] private int coinsPerBonusWord = 2; // only on a level's first playthrough
    [SerializeField] private int randomHintCost = 5;
    [SerializeField] private int pickHintCost = 10;
    [SerializeField] private Color pickModeColor = new Color(1f, 0.82f, 0.35f);

    private int levelIndex;
    private CrosswordLayout layout;
    private WordTargets targets;
    private WordDictionary dictionary;
    private LevelProgress progress;
    private bool[] cellShown; // per layout cell: its letter is on the board (found word or hint)
    private bool picking;     // waiting for the player to tap a tile for a pick hint
    private Color pickButtonColor;
    private bool completing;

    private void Start()
    {
        wheel.WordChanged += OnWordChanged;
        wheel.WordSubmitted += OnWordSubmitted;
        board.CellTapped += OnCellTapped;

        levelIndex = Mathf.Clamp(GameSession.LevelIndex, 0, catalog.Count - 1);
        LevelData level = catalog[levelIndex];
        levelTitle.text = $"Level {levelIndex + 1}";

        layout = new CrosswordLayout(level.words);
        targets = new WordTargets(level.words.Select(w => w.word));
        dictionary = new WordDictionary(wordList != null ? wordList.text : null);
        cellShown = new bool[layout.Cells.Count];
        board.Build(layout);
        wheel.SetLetters(level.letters);
        previewText.text = "";
        pickButtonColor = pickHintButton.image.color;

        // Resume: show the words and hint letters already found, without animation.
        progress = ProgressStore.GetOrCreate(level);
        foreach (string found in progress.foundWords)
        {
            if (targets.Submit(found, out int index) != WordTargets.Result.Found) continue;
            board.FillInstant(index);
            foreach (int c in layout.CellsOf(index)) cellShown[c] = true;
        }
        foreach (int cell in progress.revealedCells)
        {
            if (cellShown[cell]) continue;
            cellShown[cell] = true;
            board.ShowLetter(cell, animate: false);
        }
        UpdateBonusText();
        UpdateCoinText();

        // Only possible if the app closed during the celebration.
        if (targets.AllFound) StartCoroutine(CompleteRoutine());
    }

    private void OnDestroy()
    {
        if (wheel != null)
        {
            wheel.WordChanged -= OnWordChanged;
            wheel.WordSubmitted -= OnWordSubmitted;
        }
        if (board != null) board.CellTapped -= OnCellTapped;
    }

    private void OnWordChanged(string word)
    {
        if (picking && word.Length > 0) CancelPick(); // starting a swipe leaves tap mode
        previewText.text = word;
    }

    private void OnWordSubmitted(string word)
    {
        if (word.Length < 2) return; // a tap or single letter isn't an attempt

        switch (targets.Submit(word, out int index))
        {
            case WordTargets.Result.Found:
                previewText.text = "";
                MarkFound(index, wheel.LastWordPositions);
                FindCompletedWords();
                ProgressStore.Save();
                break;
            case WordTargets.Result.AlreadyFound:
                previewText.text = "Already found";
                break;
            case WordTargets.Result.NotATarget:
                OnNonGridWord(word);
                break;
        }
    }

    private void OnNonGridWord(string word)
    {
        if (word.Length < MinBonusLength || !dictionary.Contains(word))
        {
            previewText.text = "Not a word";
        }
        else if (progress.bonusWords.Contains(word))
        {
            previewText.text = "Already found";
        }
        else
        {
            progress.bonusWords.Add(word);
            // Replays of a finished level start with no bonus words, so paying again
            // would let a player farm coins on an easy level.
            if (progress.completed)
            {
                previewText.text = "Bonus word!";
            }
            else
            {
                ProgressStore.Coins += coinsPerBonusWord;
                previewText.text = $"Bonus word! +{coinsPerBonusWord}";
                UpdateCoinText();
            }
            ProgressStore.Save();
            UpdateBonusText();
        }
    }

    /// <summary>Records a found word and reveals it; from = wheel letter positions to fly from, or null.</summary>
    private void MarkFound(int index, IReadOnlyList<Vector3> from)
    {
        progress.foundWords.Add(targets.Words[index]);
        foreach (int c in layout.CellsOf(index)) cellShown[c] = true;
        board.Reveal(index, from, () =>
        {
            if (targets.AllFound) StartCoroutine(CompleteRoutine());
        });
    }

    /// <summary>A word whose letters are all on the board (via hints or crossing words) counts as found.</summary>
    private void FindCompletedWords()
    {
        for (int i = 0; i < targets.Words.Count; i++)
        {
            if (targets.IsFound(i) || !layout.CellsOf(i).All(c => cellShown[c])) continue;
            targets.Submit(targets.Words[i], out _);
            MarkFound(i, null);
        }
    }

    // ---------- Hints ----------

    private void RevealCell(int cell, int cost)
    {
        ProgressStore.Coins -= cost;
        cellShown[cell] = true;
        progress.revealedCells.Add(cell);
        board.ShowLetter(cell, animate: true);
        FindCompletedWords();
        ProgressStore.Save();
        UpdateCoinText();
    }

    private bool CanAfford(int cost)
    {
        if (ProgressStore.Coins >= cost) return true;
        previewText.text = $"Need {cost} coins - find bonus words";
        return false;
    }

    private void OnCellTapped(int cell)
    {
        if (!picking) return;
        if (cellShown[cell])
        {
            previewText.text = "Pick an empty tile";
            return;
        }
        CancelPick();
        RevealCell(cell, pickHintCost);
    }

    private void CancelPick()
    {
        picking = false;
        pickHintButton.image.color = pickButtonColor;
        previewText.text = "";
    }

    private void UpdateBonusText() => bonusText.text = $"Bonus words {progress.bonusWords.Count}";

    private void UpdateCoinText() => coinText.text = $"Coins {ProgressStore.Coins}";

    private IEnumerator CompleteRoutine()
    {
        if (completing) yield break; // two reveals can finish after the last word is found
        completing = true;
        if (picking) CancelPick();
        wheel.enabled = false; // disabled components stop receiving pointer events

        progress.completed = true;
        // Replaying a finished level starts from an empty board, with bonus words to find again.
        progress.foundWords.Clear();
        progress.bonusWords.Clear();
        progress.revealedCells.Clear();
        ProgressStore.Save();

        yield return board.Celebrate();
        completePanel.Show(levelIndex + 1, levelIndex + 1 < catalog.Count);
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnShuffleClicked() => wheel.Shuffle();

    /// <summary>Reveals a random hidden letter.</summary>
    public void OnRandomHintClicked()
    {
        if (completing) return;
        if (picking) CancelPick();
        if (!CanAfford(randomHintCost)) return;

        var hidden = Enumerable.Range(0, cellShown.Length).Where(c => !cellShown[c]).ToList();
        if (hidden.Count > 0) RevealCell(hidden[Random.Range(0, hidden.Count)], randomHintCost);
    }

    /// <summary>Enters tap mode: the next tapped empty tile is revealed. Pressing again cancels.</summary>
    public void OnPickHintClicked()
    {
        if (completing) return;
        if (picking)
        {
            CancelPick();
            return;
        }
        if (!CanAfford(pickHintCost)) return;

        picking = true;
        pickHintButton.image.color = pickModeColor;
        previewText.text = "Tap a tile to reveal it";
    }

    public void OnNextLevelClicked()
    {
        GameSession.LevelIndex = levelIndex + 1;
        SceneManager.LoadScene(GameSession.GameScene);
    }

    public void OnMenuClicked() => SceneManager.LoadScene(GameSession.MenuScene);
}
