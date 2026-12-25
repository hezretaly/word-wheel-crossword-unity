using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One world's banner on the world map: its photo fading into the world's colour, name, a
/// subtitle (its level range, or what unlocks it), and a chip with the levels done (a check
/// once all are) or a lock. WorldMap creates these from a prefab; tapping one opens or closes its path.
/// </summary>
[RequireComponent(typeof(Button))]
public class WorldBanner : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Image photo; // transparent on the left, so the text sits on the background colour
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle;
    [SerializeField] private Image chip;
    [SerializeField] private TMP_Text chipText;
    [SerializeField] private Image checkIcon;
    [SerializeField] private Image lockChip;
    [SerializeField] private Image lockIcon;
    [SerializeField, Range(0f, 1f)] private float lockedPhotoAlpha = 0.65f;

    public Button Button => GetComponent<Button>();

    public void Set(ThemePalette palette, string subtitleText, string progress, bool finished, bool locked)
    {
        background.color = palette.background;
        photo.enabled = palette.banner != null;
        photo.sprite = palette.banner;
        photo.color = WithAlpha(Color.white, locked ? lockedPhotoAlpha : 1f);
        title.text = palette.DisplayName;
        title.color = palette.text;
        subtitle.text = subtitleText;
        subtitle.color = WithAlpha(palette.text, 0.75f);

        chip.gameObject.SetActive(!locked);
        lockChip.gameObject.SetActive(locked);
        lockChip.color = palette.tileEmpty;
        lockIcon.color = palette.text;
        chipText.text = progress;
        chip.color = finished ? palette.tileFilled : palette.tileEmpty;
        chipText.color = finished ? palette.tileFilledText : palette.text;
        chipText.margin = new Vector4(finished ? 50f : 0f, 0f, 0f, 0f); // room for the check
        checkIcon.gameObject.SetActive(finished);
        checkIcon.color = chipText.color;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
