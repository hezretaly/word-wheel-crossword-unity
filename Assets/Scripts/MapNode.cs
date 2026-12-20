using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One level on the world map's path: done (soft world colour), current (bigger, strong
/// colour, with a ring), locked (grey with a lock, not tappable) or, in TestMode, open
/// (not played yet but tappable).
/// </summary>
public class MapNode : MonoBehaviour
{
    public enum State { Done, Current, Locked, Open }

    private static readonly Color LockedColor = new Color(0.94f, 0.94f, 0.94f);   // the drafts' #EFEFEF
    private static readonly Color LockedIconColor = new Color(0.53f, 0.53f, 0.53f); // #878787

    [SerializeField] private Image ring;
    [SerializeField] private Image disc;
    [SerializeField] private TMP_Text number;
    [SerializeField] private Image lockIcon;
    [SerializeField] private Button button;

    public Button Button => button;

    public void Set(int levelNumber, State state, ThemePalette palette, float size)
    {
        ((RectTransform)transform).sizeDelta = new Vector2(size, size);
        number.text = levelNumber.ToString();
        number.fontSize = size * 0.38f;
        number.gameObject.SetActive(state != State.Locked);
        lockIcon.gameObject.SetActive(state == State.Locked);
        ring.gameObject.SetActive(state == State.Current);
        button.interactable = state != State.Locked;

        switch (state)
        {
            case State.Done:
                disc.color = palette.tileEmptyBorder;
                number.color = palette.text;
                break;
            case State.Current:
                disc.color = palette.tileFilled;
                number.color = palette.tileFilledText;
                ring.color = palette.tileEmptyBorder;
                break;
            case State.Open:
                disc.color = palette.tileEmpty;
                number.color = palette.text;
                break;
            default:
                disc.color = LockedColor;
                lockIcon.color = LockedIconColor;
                break;
        }
    }
}
