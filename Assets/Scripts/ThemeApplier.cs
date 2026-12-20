using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dresses a scene in a world's theme: shows its backdrop (cropped to fill the screen) under
/// a dim layer, colours every ThemeRole and tells every IThemed under this object.
/// On the canvas; the scene's controller calls ApplyForLevel first thing in Start.
/// </summary>
public class ThemeApplier : MonoBehaviour
{
    [SerializeField] private ThemeCatalog themes;
    [SerializeField] private Image backdrop;
    [SerializeField] private AspectRatioFitter backdropFit; // Envelope Parent: covers the screen, cropping the overflow
    [SerializeField] private Image dim;

    public ThemeCatalog Themes => themes;
    public ThemePalette Current { get; private set; }

    public ThemePalette ApplyForLevel(int levelIndex)
    {
        Apply(themes.ForLevel(levelIndex));
        return Current;
    }

    public void Apply(ThemePalette palette)
    {
        Current = palette;
        Sprite art = palette.backdrop;
        backdrop.enabled = art != null;
        dim.enabled = art != null && palette.backdropDim > 0f;
        if (art != null)
        {
            backdrop.sprite = art;
            backdropFit.aspectRatio = art.rect.width / art.rect.height;
            dim.color = new Color(0f, 0f, 0f, palette.backdropDim);
        }

        foreach (ThemeRole role in GetComponentsInChildren<ThemeRole>(true)) role.Apply(palette);
        foreach (IThemed themed in GetComponentsInChildren<IThemed>(true)) themed.ApplyTheme(palette);
    }
}
