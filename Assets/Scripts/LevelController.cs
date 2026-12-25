using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runs the level chosen in the menu (GameSession.LevelIndex), or today's daily puzzle
/// (GameSession.DailyDay, see DailyPuzzle), wearing the player's world: restores saved progress,
/// checks submitted words (grid words, then bonus words from the dictionary), sells
/// letter hints for coins earned with bonus words (free hints from the fortune wheel are
/// used first), saves after every change, and celebrates when the level is done; every
/// FortuneWheel.LevelsPerSpin-th level also earns a wheel spin. Every outcome gets animation, sound and haptics
/// (the timings follow the design drafts' feedback table). The scene wears the theme of
/// the level's world. Back (BackGesture) closes the open card or sheet, or else opens the
/// ☰ sheet: never straight out of the level, as an edge swipe can happen by accident.
/// </summary>
public class LevelController : MonoBehaviour, IThemed, IBackHandler
{
    private const int MinBonusLength = 3;

    [Header("References")]
    [SerializeField] private LanguageCatalog languages; // levels and bonus words for the player's language
    [SerializeField] private ThemeApplier theme;
    [SerializeField] private PauseMenu pauseMenu;
    [SerializeField] private LetterWheel wheel;
    [SerializeField] private WordBoard board;
    [SerializeField] private WordPill pill;
    [SerializeField] private TMP_Text levelTitle;
    [SerializeField] private BonusButton bonusButton;
    [SerializeField] private BonusWordsPanel bonusPanel;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private Button pickHintButton;
    [SerializeField] private HintButton randomHint;
    [SerializeField] private HintButton pickHint;
    [SerializeField] private LevelCompletePanel completePanel;
    [SerializeField] private WheelPanel wheelPanel;
    [SerializeField] private MeaningSheet meaningSheet;
    [SerializeField] private Tutorial tutorial;

    [Header("Hints")]
    [SerializeField] private int coinsPerBonusWord = 5;  // only on a level's first playthrough
    [SerializeField] private int paidBonusWords = 10;    // per playthrough; later ones still count, for no coins
    [SerializeField] private int randomHintCost = 50;
    [SerializeField] private int pickHintCost = 100;
    [SerializeField] private Color pickModeColor = new Color(1f, 0.82f, 0.35f);

    private LevelCatalog catalog;
    private int levelIndex;
    private string dailyDay; // the daily puzzle's day, or null for a main level
    private CrosswordLayout layout;
    private WordTargets targets;
    private WordDictionary dictionary;
    private LevelProgress progress;
    private bool[] cellShown; // per layout cell: its letter is on the board (found word or hint)
    private bool picking;     // waiting for the player to tap a tile for a pick hint
    private Color pickButtonColor;
    private bool completing;
    private bool firstCompletion; // not a replay: finishing a world's last level gets the World complete card
    private int lastWordLength; // to tell a new letter from a backtrack on the wheel
    private string languageCode;
    private WordPlacement[] placements;
    private TextAsset meaningsFile;
    private Meanings meanings;
    // Read on first use: most levels are played without it.
    private Meanings LevelMeanings => meanings ??= new Meanings(meaningsFile != null ? meaningsFile.text : null, dictionary);
    private int meaningCell = -1; // the tile last tapped for a meaning, and how often in a row
    private int meaningTurn;
    private int shownCoins;     // what the counter shows while it counts to the real balance
    private Coroutine coinCount;

    private void Start()
    {
        wheel.WordChanged += OnWordChanged;
        wheel.WordSubmitted += OnWordSubmitted;
        board.CellTapped += OnCellTapped;
        wheelPanel.Closed += OnWheelClosed;
        bonusPanel.WordTapped += ShowMeaning;
        tutorial.FreeHintGiven += UpdateHintButtons;

        LanguageCatalog.Language language = languages.Current;
        catalog = language.levels;
        levelIndex = Mathf.Clamp(GameSession.LevelIndex, 0, catalog.Count - 1);
        dailyDay = GameSession.DailyDay;
        LevelData level = dailyDay != null ? DailyPuzzle.Load(language, dailyDay) : catalog[levelIndex];
        if (level == null) // this language has no daily pool
        {
            SceneFader.Load(GameSession.MenuScene);
            return;
        }
        ThemePalette palette = theme.ApplyForLevel(levelIndex); // before anything reads the colours
        levelTitle.text = dailyDay != null ? Strings.Get("daily_title") : $"{palette.DisplayName} · {levelIndex + 1}";

        languageCode = language.code;
        meaningsFile = language.meanings;
        placements = level.words;
        layout = new CrosswordLayout(level.words);
        targets = new WordTargets(level.words.Select(w => w.word));
        // Bonus words are off for a language without a word list.
        dictionary = new WordDictionary(language.words != null ? language.words.text : null);
        cellShown = new bool[layout.Cells.Count];
        board.Build(layout);
        wheel.SetLetters(level.letters);
        pickButtonColor = pickHintButton.image.color;

        // Resume: show the words and hint letters already found, without animation.
        progress = ProgressStore.GetOrCreate(level);
        if (dailyDay != null) ProgressStore.ForgetOtherDailies(level);
        firstCompletion = !progress.completed;
        // Found before an update stopped accepting them.
        if (dictionary.Count > 0) progress.bonusWords.RemoveAll(word => !dictionary.Contains(word));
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
        bonusButton.SetCount(progress.bonusWords.Count);
        UpdateCoinText();
        UpdateHintButtons();

        if (dailyDay == null && firstCompletion && !targets.AllFound)
            tutorial.Begin(levelIndex, Enumerable.Range(0, targets.Words.Count).Where(i => !targets.IsFound(i)).Select(i => targets.Words[i]).First(), pickHintCost);

        // Only possible if the app closed during the celebration.
        if (targets.AllFound) StartCoroutine(CompleteRoutine());
    }

    public void ApplyTheme(ThemePalette palette) => pickModeColor = palette.select;

    private void OnDestroy()
    {
        if (wheel != null)
        {
            wheel.WordChanged -= OnWordChanged;
            wheel.WordSubmitted -= OnWordSubmitted;
        }
        if (board != null) board.CellTapped -= OnCellTapped;
        if (wheelPanel != null) wheelPanel.Closed -= OnWheelClosed;
        if (bonusPanel != null) bonusPanel.WordTapped -= ShowMeaning;
        if (tutorial != null) tutorial.FreeHintGiven -= UpdateHintButtons;
    }

    private void OnWordChanged(string word)
    {
        if (word.Length == 0) // finger lifted: OnWordSubmitted decides what the pill does
        {
            lastWordLength = 0;
            return;
        }
        tutorial.Touched();
        if (picking) CancelPick();     // starting a swipe leaves tap mode
        pill.SetWord(word);

        // Each letter ticks about a semitone higher, so a word sounds like a rising scale;
        // backtracking plays the lower note again.
        if (word.Length != lastWordLength)
        {
            AudioManager.Play(Sound.LetterSelect, Mathf.Pow(1.06f, word.Length - 1));
            Haptics.Light();
        }
        lastWordLength = word.Length;
    }

    private void OnWordSubmitted(string word)
    {
        if (word.Length < 2) // a tap or single letter isn't an attempt
        {
            pill.FadeOut();
            return;
        }

        switch (targets.Submit(word, out int index))
        {
            case WordTargets.Result.Found:
                pill.SetWord(""); // the letters fly from the wheel into the grid instead
                Haptics.Medium();
                MarkFound(index, wheel.LastWordPositions);
                FindCompletedWords();
                ProgressStore.Save();
                break;
            case WordTargets.Result.AlreadyFound:
                board.Pulse(index); // shows where it is
                pill.FadeOut();
                AudioManager.Play(Sound.AlreadyFound);
                Haptics.Light();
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
            pill.Shake();
            AudioManager.Play(Sound.NotAWord);
        }
        else if (progress.bonusWords.Contains(word))
        {
            pill.ShowMessage(Strings.Get("already_found"));
            AudioManager.Play(Sound.AlreadyFound);
            Haptics.Light();
        }
        else
        {
            int coins = BonusCoins;
            progress.bonusWords.Add(word);
            WordCollection.Add(languageCode, word);
            AudioManager.Play(Sound.BonusWord);
            Haptics.Light();
            ProgressStore.Coins += coins;
            ProgressStore.Save();
            pill.FlyTo((RectTransform)bonusButton.transform); // the word goes into the star
            tutorial.BonusFound();
            StartCoroutine(BonusArrives(progress.bonusWords.Count, coins));
        }
    }

    // What the next bonus word pays. Nothing on replays (a finished level starts again with no
    // bonus words, so paying again would let players farm an easy level), and nothing after the
    // first few: big wheels hold 50-120 findable words, which would outpay every other reward.
    private int BonusCoins => progress.completed || progress.bonusWords.Count >= paidBonusWords ? 0 : coinsPerBonusWord;

    private IEnumerator BonusArrives(int count, int coins)
    {
        yield return new WaitForSeconds(WordPill.FlyDuration);
        bonusButton.Receive(count, coins);
        if (coins == 0) yield break;
        AudioManager.Play(Sound.Coins);
        UpdateCoinText(animate: true);
    }

    /// <summary>Records a found word and reveals it; from = wheel letter positions to fly from, or null.</summary>
    private void MarkFound(int index, IReadOnlyList<Vector3> from)
    {
        progress.foundWords.Add(targets.Words[index]);
        WordCollection.Add(languageCode, targets.Words[index]);
        foreach (int c in layout.CellsOf(index)) cellShown[c] = true;
        tutorial.WordFound();
        AudioManager.Play(Sound.WordFound);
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

    private void RevealCell(int cell, bool pick)
    {
        Pay(pick);
        cellShown[cell] = true;
        progress.revealedCells.Add(cell);
        board.ShowLetter(cell, animate: true);
        AudioManager.Play(Sound.HintReveal);
        Haptics.Medium();
        FindCompletedWords();
        ProgressStore.Save();
        UpdateCoinText(animate: true);
        UpdateHintButtons();
    }

    // Free hints from the wheel are used before coins.
    private bool CanUse(bool pick)
    {
        int cost = pick ? pickHintCost : randomHintCost;
        if ((pick ? ProgressStore.PickStock : ProgressStore.HintStock) > 0 || ProgressStore.Coins >= cost) return true;
        pill.ShowMessage(Strings.Get("need_coins", cost));
        AudioManager.Play(Sound.NotEnoughCoins);
        return false;
    }

    private void Pay(bool pick)
    {
        if (pick && ProgressStore.PickStock > 0) ProgressStore.PickStock--;
        else if (!pick && ProgressStore.HintStock > 0) ProgressStore.HintStock--;
        else ProgressStore.Coins -= pick ? pickHintCost : randomHintCost;
    }

    private void UpdateHintButtons()
    {
        randomHint.SetStock(ProgressStore.HintStock);
        pickHint.SetStock(ProgressStore.PickStock);
    }

    private void OnCellTapped(int cell)
    {
        if (!picking)
        {
            ShowMeaningAt(cell);
            return;
        }
        if (cellShown[cell])
        {
            pill.ShowMessage(Strings.Get("pick_empty"));
            AudioManager.Play(Sound.AlreadyFound);
            return;
        }
        CancelPick();
        RevealCell(cell, pick: true);
    }

    // ---------- Meanings ----------

    // Tapping a found word shows its meaning. Where two found words cross, the first tap shows
    // the across word and tapping the same tile again the down one.
    private void ShowMeaningAt(int cell)
    {
        if (completing) return;
        List<int> words = Enumerable.Range(0, targets.Words.Count)
            .Where(i => targets.IsFound(i) && layout.CellsOf(i).Contains(cell))
            .OrderBy(i => placements[i].across ? 0 : 1).ToList();
        if (words.Count == 0) return;
        meaningTurn = cell == meaningCell ? meaningTurn + 1 : 0;
        meaningCell = cell;
        int word = words[meaningTurn % words.Count];
        board.Pulse(word);
        ShowMeaning(targets.Words[word]);
    }

    private void ShowMeaning(string word)
    {
        tutorial.Touched();
        AudioManager.Play(Sound.Tap);
        meaningSheet.Show(word, LevelMeanings.Find(word));
    }

    private void CancelPick()
    {
        picking = false;
        pickHintButton.image.color = pickButtonColor;
        pill.SetWord("");
    }

    /// <summary>Shows the coin balance; animate counts to it over 0.5 s (after delay).</summary>
    private void UpdateCoinText(bool animate = false, float delay = 0f)
    {
        if (coinCount != null) StopCoroutine(coinCount);
        if (!animate)
        {
            shownCoins = ProgressStore.Coins;
            coinText.text = shownCoins.ToString();
            return;
        }
        coinCount = StartCoroutine(CountCoins(ProgressStore.Coins, delay));
    }

    private IEnumerator CountCoins(int target, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        int from = shownCoins;
        yield return Tween.Run(0.5f, p =>
        {
            shownCoins = Mathf.RoundToInt(Mathf.Lerp(from, target, p));
            coinText.text = shownCoins.ToString();
        });
    }

    private IEnumerator CompleteRoutine()
    {
        if (completing) yield break; // two reveals can finish after the last word is found
        completing = true;
        tutorial.End();
        if (picking) CancelPick();
        wheel.enabled = false; // disabled components stop receiving pointer events

        bool hasNext = levelIndex + 1 < catalog.Count;
        bool worldEnd = !hasNext || ThemeCatalog.WorldOf(levelIndex + 1) != ThemeCatalog.WorldOf(levelIndex);
        // A wheel spin every few levels, on the first completion only (like bonus coins), saved
        // together with the completion so it can't be lost or earned twice.
        // A wheel spin every few levels: on a first completion, and once per level number in any
        // language. Saved together with the completion, so it can't be lost or earned twice.
        int spinProgress = 0; // the complete card's pips: progress toward a spin still to earn
        if (dailyDay == null && firstCompletion)
        {
            int done = FortuneWheel.SpinProgress(levelIndex);
            if (FortuneWheel.SpinStillToEarn(levelIndex + FortuneWheel.LevelsPerSpin - done))
            {
                spinProgress = done;
                if (FortuneWheel.IsSpinLevel(levelIndex)) FortuneWheel.EarnSpin(worldEnd);
            }
        }
        int dailyCoins = dailyDay != null ? DailyPuzzle.Complete(dailyDay) : 0;

        progress.completed = true;
        // Replaying a finished level starts from an empty board, with bonus words to find again.
        progress.foundWords.Clear();
        progress.bonusWords.Clear();
        progress.revealedCells.Clear();
        ProgressStore.Save();

        yield return new WaitForSeconds(0.6f); // a beat to see the finished grid
        AudioManager.Play(Sound.LastWord);
        Haptics.Heavy();
        yield return board.Celebrate();

        if (dailyDay != null)
        {
            AudioManager.Play(Sound.LevelComplete);
            completePanel.ShowDaily(dailyCoins, DailyPuzzle.Streak, DailyPuzzle.BestStreak);
            if (dailyCoins > 0) UpdateCoinText(animate: true, delay: 0.5f);
            yield break;
        }

        bool spin = FortuneWheel.OwedSpins > 0; // this level's spin, or one left from before
        if (firstCompletion && worldEnd)
        {
            // Two jingles layered: a bright steel-drum tune over a punchy hit.
            AudioManager.Play(Sound.WorldComplete);
            AudioManager.Play(Sound.WorldCompleteHit);
            completePanel.ShowWorldComplete(theme.Themes.ForLevel(levelIndex), hasNext ? theme.Themes.ForLevel(levelIndex + 1) : null, spin);
        }
        else
        {
            AudioManager.Play(Sound.LevelComplete);
            completePanel.Show(levelIndex + 1, hasNext, spin, spinProgress);
        }
    }

    // ---------- Back ----------

    public RectTransform BackPage => null; // the game has no sliding pages

    public void Back()
    {
        if (wheelPanel.gameObject.activeSelf) wheelPanel.OnDimmerClicked();
        else if (meaningSheet.gameObject.activeSelf) meaningSheet.Hide();
        else if (bonusPanel.gameObject.activeSelf) bonusPanel.Hide();
        else if (pauseMenu.gameObject.activeSelf) pauseMenu.OnResumeClicked();
        else if (completing) return; // the complete card's buttons decide where to go
        else if (picking) CancelPick();
        else OnPauseClicked();
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnPauseClicked()
    {
        if (picking) CancelPick();
        pauseMenu.Show();
    }

    /// <summary>Opens the list of bonus words found in this level.</summary>
    public void OnBonusClicked()
    {
        tutorial.Touched();
        if (picking) CancelPick();
        bonusPanel.Show(progress.bonusWords, LevelMeanings, progress.completed ? 0 : coinsPerBonusWord, paidBonusWords, progress.completed);
    }

    public void OnShuffleClicked()
    {
        tutorial.Touched();
        wheel.Shuffle();
        AudioManager.Play(Sound.Shuffle);
        Haptics.Light();
    }

    /// <summary>Reveals a random hidden letter.</summary>
    public void OnRandomHintClicked()
    {
        if (completing) return;
        tutorial.Touched();
        if (picking) CancelPick();
        if (!CanUse(pick: false)) return;

        var hidden = Enumerable.Range(0, cellShown.Length).Where(c => !cellShown[c]).ToList();
        if (hidden.Count > 0) RevealCell(hidden[Random.Range(0, hidden.Count)], pick: false);
    }

    /// <summary>Enters tap mode: the next tapped empty tile is revealed. Pressing again cancels.</summary>
    public void OnPickHintClicked()
    {
        if (completing) return;
        tutorial.Touched();
        if (picking)
        {
            CancelPick();
            AudioManager.Play(Sound.PickMode, 0.8f); // the "on" blip, lower
            return;
        }
        if (!CanUse(pick: true)) return;

        picking = true;
        pickHintButton.image.color = pickModeColor;
        pill.SetWord(Strings.Get("pick_prompt")); // stays up until a tile is picked or Pick is cancelled
        AudioManager.Play(Sound.PickMode);
    }

    /// <summary>The complete card's Spin button: the next owed wheel spin.</summary>
    public void OnSpinClicked() => wheelPanel.Show(FortuneWheel.NextOwed);

    private void OnWheelClosed()
    {
        UpdateCoinText(animate: true);
        UpdateHintButtons();
        if (FortuneWheel.OwedSpins == 0) completePanel.SpinsDone();
    }

    public void OnNextLevelClicked()
    {
        GameSession.LevelIndex = levelIndex + 1;
        SceneFader.Load(GameSession.GameScene);
    }

    public void OnMenuClicked() => SceneFader.Load(GameSession.MenuScene);
}
