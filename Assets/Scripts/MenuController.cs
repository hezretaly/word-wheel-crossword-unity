using TMPro;
using UnityEngine;

/// <summary>
/// Home screen. Levels are played in order: the current level is the first one not yet
/// completed. The Start button plays it; the Levels button opens the world map (WorldMap),
/// where finished levels and the current one are playable and later ones are locked. The
/// gear opens the settings page (SettingsPanel), which also switches language, and the
/// wheel button opens the fortune wheel (owed level spins first, else the daily spin). The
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

    [Header("Fortune wheel")]
    [SerializeField] private WheelButton wheelButton;
    [SerializeField] private WheelPanel wheelPanel;

    private SettingsPanel settings;
    private LevelCatalog catalog; // the current language's levels
    private int currentIndex; // first level not yet completed; == catalog.Count when all are done
    private float nextWheelRefresh; // the wheel button's countdown changes once a second

    private void Start()
    {
        catalog = languages.Current.levels;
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
    }

    private void Update()
    {
        if (Time.unscaledTime < nextWheelRefresh) return;
        nextWheelRefresh = Time.unscaledTime + 1f;
        RefreshWheelButton();
    }

    private void RefreshWheelButton()
    {
        int owed = FortuneWheel.OwedSpins;
        if (owed > 0)
            wheelButton.Set(Strings.Get("wheel_ready"), ready: true, locked: false, badgeCount: owed);
        else if (!FortuneWheel.DailyUnlocked)
            wheelButton.Set(Strings.Get("wheel_locked", FortuneWheel.DailyUnlockLevels), ready: false, locked: true, badgeCount: 0);
        else if (FortuneWheel.DailyReady)
            wheelButton.Set(Strings.Get("wheel_free"), ready: true, locked: false, badgeCount: 1);
        else
            wheelButton.Set(WheelPanel.Countdown(FortuneWheel.UntilDaily), ready: false, locked: false, badgeCount: 0);
    }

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
            if (wheelPanel.gameObject.activeSelf) return null;
            if (settingsPanel.activeSelf) return settings.HasDialog ? null : (RectTransform)settingsPanel.transform;
            return levelListPanel.activeSelf ? (RectTransform)levelListPanel.transform : null;
        }
    }

    /// <summary>Closes the topmost thing: the wheel card, a settings dialog, then a page. Nothing on the home screen.</summary>
    public void Back()
    {
        if (wheelPanel.gameObject.activeSelf) wheelPanel.OnDimmerClicked();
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

    public void OnSettingsClicked() => settingsPanel.SetActive(true);

    /// <summary>Owed level spins first; otherwise the daily wheel (which shows its countdown when used up).</summary>
    public void OnWheelClicked() => wheelPanel.Show(FortuneWheel.OwedSpins > 0 ? FortuneWheel.NextOwed : WheelKind.Daily);

    private void Play(int index)
    {
        GameSession.LevelIndex = index;
        SceneFader.Load(GameSession.GameScene);
    }
}
