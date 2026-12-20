using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One world's banner on the world map, in that world's colours: name, a subtitle (its
/// level range, or what unlocks it), and a chip with the levels done (a check once all are)
/// or a lock. WorldMap creates these from a prefab; tapping one opens or closes its path.
/// </summary>
[RequireComponent(typeof(Button))]
public class WorldBanner : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Image hill;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle;
    [SerializeField] private Image chip;
    [SerializeField] private TMP_Text chipText;
    [SerializeField] private Image checkIcon;
    [SerializeField] private Image lockIcon;

    public Button Button => GetComponent<Button>();

    public void Set(ThemePalette palette, string subtitleText, string progress, bool finished, bool locked)
    {
        background.color = palette.background;
        hill.color = palette.tileEmptyBorder;
        title.text = palette.DisplayName;
        title.color = palette.text;
        subtitle.text = subtitleText;
        subtitle.color = WithAlpha(palette.text, 0.75f);

        chip.gameObject.SetActive(!locked);
        lockIcon.gameObject.SetActive(locked);
        lockIcon.color = palette.text;
        chipText.text = progress;
        chip.color = finished ? palette.tileFilled : palette.tileEmpty;
        chipText.color = finished ? palette.tileFilledText : palette.text;
        checkIcon.gameObject.SetActive(finished);
        checkIcon.color = chipText.color;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
