using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// The menu's settings page: sound and vibration on/off, language, where the words come from,
/// reset progress (behind a confirmation) and the font and sound credits. Settings live in PlayerPrefs; Reset Progress only deletes the save file.
/// Changing language reloads the menu, which reopens this page (see ReopenAfterReload).
/// </summary>
public partial class SettingsPanel : MonoBehaviour
{
    [SerializeField] private LanguageCatalog languages;
    [SerializeField] private TMP_Text soundLabel;
    [SerializeField] private TMP_Text vibrationLabel;
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private TMP_Text versionText;
    [SerializeField] private GameObject confirmDialog;
    [SerializeField] private GameObject wordSourcesDialog;

    // Set before the menu reloads for a language change, so the new menu opens this page again.
    [AutoStaticsCleanup] private static bool reopen;

    /// <summary>True once after a language change; the menu then shows this page at start.</summary>
    public static bool ReopenAfterReload()
    {
        bool value = reopen;
        reopen = false;
        return value;
    }

    private int versionTaps; // toward TestMode.TapsToToggle

    private void OnEnable()
    {
        versionTaps = 0;
        confirmDialog.SetActive(false);
        wordSourcesDialog.SetActive(false);
        Refresh();
    }

    private void Refresh()
    {
        soundLabel.text = $"{Strings.Get("sound")}: {Strings.Get(AudioManager.Muted ? "off" : "on")}";
        vibrationLabel.text = $"{Strings.Get("vibration")}: {Strings.Get(Haptics.Enabled ? "on" : "off")}";
        languageLabel.text = $"{Strings.Get("language")}: {languages.Current.displayName}";
        versionText.text = Strings.Get("version", Application.version);
        if (TestMode.Enabled) versionText.text += $" · {Strings.Get("test_mode")}";
    }

    public bool HasDialog => confirmDialog.activeSelf || wordSourcesDialog.activeSelf;

    /// <summary>Closes the reset or word-sources dialog; false if neither was open.</summary>
    public bool CloseDialog()
    {
        if (!HasDialog) return false;
        confirmDialog.SetActive(false);
        wordSourcesDialog.SetActive(false);
        return true;
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnCloseClicked() => gameObject.SetActive(false);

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

    /// <summary>Switches to the next language; the menu reloads to show its levels and text.</summary>
    public void OnLanguageClicked()
    {
        GameLanguage.Code = languages.Next().code;
        reopen = true;
        SceneFader.Load(GameSession.MenuScene);
    }

    /// <summary>Tapping the version line enough times switches TestMode; the menu reloads so the map rebuilds.</summary>
    public void OnVersionClicked()
    {
        if (!TestMode.Available || ++versionTaps < TestMode.TapsToToggle) return;
        TestMode.Enabled = !TestMode.Enabled;
        Haptics.Medium();
        reopen = true;
        SceneFader.Load(GameSession.MenuScene);
    }

    public void OnWordSourcesClicked() => wordSourcesDialog.SetActive(true);

    public void OnWordSourcesClosed() => wordSourcesDialog.SetActive(false);

    public void OnResetClicked() => confirmDialog.SetActive(true);

    public void OnResetCancelled() => confirmDialog.SetActive(false);

    public void OnResetConfirmed()
    {
        ProgressStore.DeleteAll(); // levels and coins; language and sound settings stay
        Tutorial.Forget();         // a fresh start shows the tips again
        SceneFader.Load(GameSession.MenuScene);
    }
}
