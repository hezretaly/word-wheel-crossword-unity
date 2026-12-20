using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gives this object's Image or text a colour role from the world's palette; ThemeApplier
/// sets the colour when the scene starts. alpha fades the colour, e.g. for secondary text.
/// </summary>
[RequireComponent(typeof(Graphic))]
public class ThemeRole : MonoBehaviour
{
    public ThemeColor role;
    [Range(0f, 1f)] public float alpha = 1f;

    public void Apply(ThemePalette palette)
    {
        Color color = palette.Get(role);
        color.a *= alpha;
        GetComponent<Graphic>().color = color;
    }
}

/// <summary>Components that colour things they create at runtime (boxes, letters) from the palette.</summary>
public interface IThemed
{
    void ApplyTheme(ThemePalette palette);
}
