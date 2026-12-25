using TMPro;
using UnityEngine;

/// <summary>
/// Home screen. Levels are played in order: the current level is the first one not yet
/// completed. The Start button plays it; the Levels button opens the world map (WorldMap),
/// where finished levels and the current one are playable and later ones are locked. The
/// gear opens the settings page (SettingsPanel), which also switches language, and the
/// daily card under Start plays today's puzzle (DailyPuzzle), and the wheel tile beside it
/// opens the fortune wheel (owed level spins first, else the daily spin). The book opens
/// every word found so far with its meaning (WordsPage). The
/// menu wears the theme of the current level's world. Back (BackGesture) closes the open
/// card or page, sliding pages away with the finger.
/// </summary>
public class MenuController : MonoBehaviour, IBackHandler
{
    [Header("Home")]
    [SerializeField] private LanguageCatalog languages;
    [SerializeField] private ThemeApplier theme;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private TMP_Text startLabel;

    [Header("World map")]
    [SerializeField] private GameObject levelListPanel;
    [SerializeField] private WorldMap worldMap;

    [Header("Daily")]
    [SerializeField] private DailyCard dailyCard;

    [Header("Fortune wheel")]
    [SerializeField] private WheelButton wheelButton;
    [SerializeField] private WheelPanel wheelPanel;

    [Header("My words")]
    [SerializeField] private WordsPage wordsPage;
    [SerializeField] private MeaningSheet meaningSheet;

    private SettingsPanel settings;
    private LevelCatalog catalog; // the current language's levels
    private int currentIndex; // first level not yet completed; == catalog.Count when all are done
    private float nextRefresh;     // the daily and wheel countdowns change once a second
    private bool dailyAvailable;   // this language has a daily pool
    private bool dailyStarted;     // today's puzzle has found words

    private void Start()
    {
        catalog = languages.Current.levels;
        WordCollection.CollectEarlierWords(languages);
        settings = settingsPanel.GetComponent<SettingsPanel>();
        settingsPanel.SetActive(SettingsPanel.ReopenAfterReload()); // back where the player was after a language change

        currentIndex = catalog.Count;
        int completedCount = 0;
        for (int i = 0; i < catalog.Count; i++)
        {
            bool done = ProgressStore.Find(catalog[i])?.completed ?? false;
            if (done) completedCount++;
            else if (currentIndex == catalog.Count) currentIndex = i;
        }

        theme.ApplyForLevel(Mathf.Min(currentIndex, catalog.Count - 1));
        progressText.text = Strings.Get("progress", completedCount, catalog.Count);
        coinText.text = ProgressStore.Coins.ToString();
        if (currentIndex == catalog.Count)
            startLabel.text = Strings.Get("all_done");
        else
        {
            bool started = ProgressStore.Find(catalog[currentIndex])?.foundWords.Count > 0;
            startLabel.text = Strings.Get(started ? "continue" : "start", currentIndex + 1);
        }

        worldMap.Build(catalog, currentIndex, Play);
        levelListPanel.SetActive(false);
        wheelPanel.Closed += OnWheelClosed;

        LanguageCatalog.Language language = languages.Current;
        dailyAvailable = DailyPuzzle.Available(language);
        if (dailyAvailable)
        {
            LevelData today = DailyPuzzle.Load(language, DailyPuzzle.TodayKey);
            dailyStarted = ProgressStore.Find(today)?.foundWords.Count > 0;
            Destroy(today); // made at runtime, so nothing else frees it
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 1f;
        RefreshWheelButton();
        dailyCard.Refresh(dailyAvailable, dailyStarted);
    }

    private void RefreshWheelButton()
    {
        int owed = FortuneWheel.OwedSpins;
        if (owed > 0)
            wheelButton.Set(Strings.Get("wheel_ready"), ready: true, locked: false, badgeCount: owed);
        else if (!FortuneWheel.DailyUnlocked)
            wheelButton.Set(UnlockProgress(FortuneWheel.DailyUnlockLevels), ready: false, locked: true, badgeCount: 0);
        else if (FortuneWheel.DailyReady)
            wheelButton.Set(Strings.Get("wheel_free"), ready: true, locked: false, badgeCount: 1);
        else
            wheelButton.Set(WheelPanel.Countdown(FortuneWheel.UntilDaily), ready: false, locked: false, badgeCount: 0);
    }

    /// <summary>Levels done toward an unlock, e.g. "Levels 3/5": progress, not just the goal.</summary>
    public static string UnlockProgress(int needed) =>
        Strings.Get("unlock_progress", Mathf.Min(ProgressStore.CompletedCount, needed), needed);

    private void OnWheelClosed()
    {
        coinText.text = ProgressStore.Coins.ToString();
        RefreshWheelButton();
    }

    // ---------- Back ----------

    public RectTransform BackPage
    {
        get
        {
            if (wheelPanel.gameObject.activeSelf || meaningSheet.gameObject.activeSelf) return null;
            if (wordsPage.gameObject.activeSelf) return (RectTransform)wordsPage.transform;
            if (settingsPanel.activeSelf) return settings.HasDialog ? null : (RectTransform)settingsPanel.transform;
            return levelListPanel.activeSelf ? (RectTransform)levelListPanel.transform : null;
        }
    }

    /// <summary>Closes the topmost thing: the wheel card, a word's meaning, a settings dialog, then a page. Nothing on the home screen.</summary>
    public void Back()
    {
        if (wheelPanel.gameObject.activeSelf) wheelPanel.OnDimmerClicked();
        else if (meaningSheet.gameObject.activeSelf) meaningSheet.Hide();
        else if (wordsPage.gameObject.activeSelf) wordsPage.Hide();
        else if (settingsPanel.activeSelf)
        {
            if (!settings.CloseDialog()) settingsPanel.SetActive(false);
        }
        else if (levelListPanel.activeSelf) OnCloseLevelsClicked();
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnStartClicked()
    {
        // With every level done, Start opens the list so a level can be replayed.
        if (currentIndex < catalog.Count) Play(currentIndex);
        else OnLevelsClicked();
    }

    public void OnLevelsClicked()
    {
        levelListPanel.SetActive(true);
        worldMap.ScrollToCurrent();
    }

    public void OnCloseLevelsClicked() => levelListPanel.SetActive(false);

    public void OnWordsClicked() => wordsPage.Show(languages.Current);

    public void OnSettingsClicked() => settingsPanel.SetActive(true);

    /// <summary>Today's daily puzzle, in the theme of the player's current world.</summary>
    public void OnDailyClicked()
    {
        if (!DailyPuzzle.CanPlayToday) return;
        GameSession.DailyDay = DailyPuzzle.TodayKey;
        GameSession.LevelIndex = Mathf.Min(currentIndex, catalog.Count - 1);
        SceneFader.Load(GameSession.GameScene);
    }

    /// <summary>Owed level spins first; otherwise the daily wheel (which shows its countdown when used up).</summary>
    public void OnWheelClicked() => wheelPanel.Show(FortuneWheel.OwedSpins > 0 ? FortuneWheel.NextOwed : WheelKind.Daily);

    private void Play(int index)
    {
        GameSession.LevelIndex = index;
        GameSession.DailyDay = null;
        SceneFader.Load(GameSession.GameScene);
    }
}
