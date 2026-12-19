using UnityEngine;
using UnityEngine.UI;

/// <summary>Toggles sound effects on and off and shows the matching speaker icon.</summary>
[RequireComponent(typeof(Button))]
public class MuteButton : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Sprite soundOn;
    [SerializeField] private Sprite soundOff;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Toggle);
        Refresh();
    }

    private void Toggle()
    {
        AudioManager.Muted = !AudioManager.Muted;
        Refresh();
        AudioManager.Play(Sound.Tap); // only heard when switching sound back on
    }

    private void Refresh() => icon.sprite = AudioManager.Muted ? soundOff : soundOn;
}
