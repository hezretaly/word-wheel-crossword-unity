using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level select: one button per level in the catalog, showing its saved state.
/// Tapping a level stores its index in GameSession and loads the Game scene.
/// Requirements: levelGrid needs a GridLayoutGroup; the button prefab needs child
/// texts named "Number" and "Status".
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private RectTransform levelGrid;
    [SerializeField] private Button levelButtonPrefab;

    [Header("Colors")]
    [SerializeField] private Color newColor = Color.white;
    [SerializeField] private Color inProgressColor = new Color(0.82f, 0.91f, 1f);
    [SerializeField] private Color completedColor = new Color(0.62f, 0.87f, 0.66f);

    private void Start()
    {
        for (int i = 0; i < catalog.Count; i++)
        {
            LevelData level = catalog[i];
            LevelProgress progress = ProgressStore.Find(level.name);
            int found = progress?.foundWords.Count ?? 0;

            Button button = Instantiate(levelButtonPrefab, levelGrid);
            button.name = $"Level_{i + 1}";
            button.transform.Find("Number").GetComponent<TMP_Text>().text = (i + 1).ToString();
            var status = button.transform.Find("Status").GetComponent<TMP_Text>();
            var background = button.GetComponent<Image>();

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
                status.text = "New";
                background.color = newColor;
            }

            int index = i; // the lambda must capture this level's index, not the loop variable
            button.onClick.AddListener(() => Play(index));
        }
    }

    private void Play(int index)
    {
        GameSession.LevelIndex = index;
        SceneManager.LoadScene(GameSession.GameScene);
    }
}
