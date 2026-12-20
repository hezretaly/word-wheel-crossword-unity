using TMPro;
using UnityEngine;

/// <summary>
/// The game's ☰ sheet: slides up from the bottom with Resume, Sound, Vibration and Main menu.
/// Tapping the dimmer also resumes. Starts inactive; Show() activates it.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform sheet; // anchored to the bottom edge
    [SerializeField] private TMP_Text soundLabel;
    [SerializeField] private TMP_Text vibrationLabel;

    public void Show()
    {
        Refresh();
        gameObject.SetActive(true);
        float height = sheet.rect.height;
        StartCoroutine(Tween.Run(0.2f, p =>
        {
            group.alpha = p;
            sheet.anchoredPosition = new Vector2(0f, Mathf.Lerp(-height, 0f, p));
        }));
    }

    private void Refresh()
    {
        soundLabel.text = $"{Strings.Get("sound")}: {Strings.Get(AudioManager.Muted ? "off" : "on")}";
        vibrationLabel.text = $"{Strings.Get("vibration")}: {Strings.Get(Haptics.Enabled ? "on" : "off")}";
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnResumeClicked() => gameObject.SetActive(false);

    public void OnSoundClicked()
    {
        AudioManager.Muted = !AudioManager.Muted;
        Refresh();
    }

    public void OnVibrationClicked()
    {
        Haptics.Enabled = !Haptics.Enabled;
        Refresh();
        Haptics.Medium(); // felt only when switching it on
    }
}
