using UnityEngine;

/// <summary>The colour roles a themed UI element can take (one field each in ThemePalette).</summary>
public enum ThemeColor
{
    Background, Text, TileEmpty, TileEmptyBorder, TileFilled, TileFilledText, Wheel, WheelBorder,
    Letter, Select, SelectText, SwipeLine, WordPill, WordPillText, CoinPill, CoinText, Button, ButtonIcon
}

/// <summary>
/// One world's look: its backdrop image and the colour of every UI role (the design drafts'
/// palette table). The builder creates one per world in Assets/Themes/ with the drafts'
/// colours and keeps Inspector edits; it always points the backdrop at the world's art.
/// </summary>
[CreateAssetMenu(fileName = "Theme", menuName = "Word Wheel/Theme Palette")]
public class ThemePalette : ScriptableObject
{
    public string key; // "garden": the world's art file name and its Strings key ("world_garden")

    [Header("Backdrop")]
    public Sprite backdrop;
    [Range(0f, 1f)] public float backdropDim = 0.15f; // black layer over the backdrop, so the UI stands out

    public Sprite banner; // a strip of the backdrop for the world map, made by the builder: clear on the left

    [Header("Colours")]
    public Color background;
    public Color text;
    public Color tileEmpty;
    public Color tileEmptyBorder;
    public Color tileFilled;
    public Color tileFilledText;
    public Color wheel;
    public Color wheelBorder;
    public Color letter;
    public Color select;
    public Color selectText;
    public Color swipeLine;
    public Color wordPill;
    public Color wordPillText;
    public Color coinPill;
    public Color coinText;
    public Color button;
    public Color buttonIcon;

    /// <summary>The world's name in the player's language.</summary>
    public string DisplayName => Strings.Get("world_" + key);

    public Color Get(ThemeColor role) => role switch
    {
        ThemeColor.Background => background,
        ThemeColor.Text => text,
        ThemeColor.TileEmpty => tileEmpty,
        ThemeColor.TileEmptyBorder => tileEmptyBorder,
        ThemeColor.TileFilled => tileFilled,
        ThemeColor.TileFilledText => tileFilledText,
        ThemeColor.Wheel => wheel,
        ThemeColor.WheelBorder => wheelBorder,
        ThemeColor.Letter => letter,
        ThemeColor.Select => select,
        ThemeColor.SelectText => selectText,
        ThemeColor.SwipeLine => swipeLine,
        ThemeColor.WordPill => wordPill,
        ThemeColor.WordPillText => wordPillText,
        ThemeColor.CoinPill => coinPill,
        ThemeColor.CoinText => coinText,
        ThemeColor.Button => button,
        _ => buttonIcon,
    };

    /// <summary>Sets every colour from the drafts' order: background, text, ... buttonIcon.</summary>
    public void SetColors(Color[] colors)
    {
        background = colors[0]; text = colors[1]; tileEmpty = colors[2]; tileEmptyBorder = colors[3];
        tileFilled = colors[4]; tileFilledText = colors[5]; wheel = colors[6]; wheelBorder = colors[7];
        letter = colors[8]; select = colors[9]; selectText = colors[10]; swipeLine = colors[11];
        wordPill = colors[12]; wordPillText = colors[13]; coinPill = colors[14]; coinText = colors[15];
        button = colors[16]; buttonIcon = colors[17];
    }
}
