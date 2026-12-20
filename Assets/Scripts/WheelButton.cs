using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The menu's fortune-wheel button. It pulses with a badge while a spin is waiting, shows the
/// countdown to the next daily spin, or a lock and the levels done toward opening it.
/// MenuController decides what it shows; tapping it opens the WheelPanel.
/// </summary>
public class WheelButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private GameObject badge;
    [SerializeField] private TMP_Text badgeText;
    [SerializeField] private TMP_Text caption;

    private bool ready;

    /// <summary>badgeCount: spins waiting (0 hides the badge).</summary>
    public void Set(string captionText, bool ready, bool locked, int badgeCount)
    {
        this.ready = ready;
        caption.text = captionText;
        button.interactable = !locked;
        lockIcon.SetActive(locked);
        badge.SetActive(badgeCount > 0);
        badgeText.text = badgeCount.ToString();
        if (!ready) transform.localScale = Vector3.one;
    }

    private void Update()
    {
        // A gentle pulse, about once a second, says "tap me".
        if (ready) transform.localScale = Vector3.one * (1f + 0.06f * (0.5f + 0.5f * Mathf.Sin(Time.time * 6f)));
    }
}
