using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Home screen. Levels are played in order: the current level is the first one not yet
/// completed. The Start button plays it; the Levels button opens a list where finished
/// levels and the current one are playable and later ones are locked.
/// Requirements: levelGrid needs a GridLayoutGroup and should be a ScrollRect's content; the level button prefab needs child
/// texts named "Number" and "Status".
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("Home")]
    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private TMP_Text startLabel;

    [Header("Level list")]
    [SerializeField] private GameObject levelListPanel;
    [SerializeField] private RectTransform levelGrid;
    [SerializeField] private Button levelButtonPrefab;

    [Header("Colors")]
    [SerializeField] private Color currentColor = Color.white;
    [SerializeField] private Color inProgressColor = new Color(0.82f, 0.91f, 1f);
    [SerializeField] private Color completedColor = new Color(0.62f, 0.87f, 0.66f);
    [SerializeField] private Color lockedColor = new Color(0.80f, 0.81f, 0.84f);

    private int currentIndex; // first level not yet completed; == catalog.Count when all are done

    private void Start()
    {
        currentIndex = catalog.Count;
        int completedCount = 0;
        for (int i = 0; i < catalog.Count; i++)
        {
            bool done = ProgressStore.Find(catalog[i])?.completed ?? false;
            if (done) completedCount++;
            else if (currentIndex == catalog.Count) currentIndex = i;
        }

        progressText.text = $"{completedCount} of {catalog.Count} levels complete";
        coinText.text = $"Coins {ProgressStore.Coins}";
        if (currentIndex == catalog.Count)
            startLabel.text = "All levels done!";
        else
        {
            bool started = ProgressStore.Find(catalog[currentIndex])?.foundWords.Count > 0;
            startLabel.text = $"{(started ? "Continue" : "Start")} Level {currentIndex + 1}";
        }

        BuildLevelList();
        levelListPanel.SetActive(false);
    }

    private void BuildLevelList()
    {
        for (int i = 0; i < catalog.Count; i++)
        {
            LevelData level = catalog[i];
            LevelProgress progress = ProgressStore.Find(level);
            int found = progress?.foundWords.Count ?? 0;

            Button button = Instantiate(levelButtonPrefab, levelGrid);
            button.name = $"Level_{i + 1}";
            button.transform.Find("Number").GetComponent<TMP_Text>().text = (i + 1).ToString();
            var status = button.transform.Find("Status").GetComponent<TMP_Text>();
            var background = button.GetComponent<Image>();

            if (i > currentIndex)
            {
                status.text = "Locked";
                background.color = lockedColor;
                button.interactable = false;
                continue;
            }

            if (progress != null && progress.completed)
            {
                status.text = "Done";
                background.color = completedColor;
            }
            else if (found > 0)
            {
                status.text = $"{found}/{level.words.Length}";
                background.color = inProgressColor;
            }
            else
            {
                status.text = "Play";
                background.color = currentColor;
            }

            int index = i; // the lambda must capture this level's index, not the loop variable
            button.onClick.AddListener(() => Play(index));
        }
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
        ScrollToCurrent();
    }

    public void OnCloseLevelsClicked() => levelListPanel.SetActive(false);

    /// <summary>Scrolls the list so the current level's row is in view.</summary>
    private void ScrollToCurrent()
    {
        var scroll = levelGrid.GetComponentInParent<ScrollRect>();
        if (scroll == null) return;

        // Layout groups only resize at the end of the frame; run them now so the
        // content has its real height before we set the position.
        Canvas.ForceUpdateCanvases();

        int columns = levelGrid.GetComponent<GridLayoutGroup>().constraintCount;
        int rows = (catalog.Count + columns - 1) / columns;
        int row = Mathf.Min(currentIndex, catalog.Count - 1) / columns;
        // 1 = top of the list, 0 = bottom.
        scroll.verticalNormalizedPosition = rows > 1 ? 1f - (float)row / (rows - 1) : 1f;
    }

    private void Play(int index)
    {
        GameSession.LevelIndex = index;
        SceneManager.LoadScene(GameSession.GameScene);
    }
}
