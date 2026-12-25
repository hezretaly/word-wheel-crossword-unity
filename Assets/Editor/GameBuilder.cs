using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Tools > Build Game: imports each language's Assets/Data/<code>/levels.json into level assets,
/// applies the app name, icon and orientation, then regenerates the sprites, prefabs, Menu
/// and Game scenes, and the build scene list.
/// Safe to re-run, but hand edits to the level assets and the two scenes are overwritten.
/// </summary>
public static class GameBuilder
{
    // The app's name on the home screen and in the menu title (the same in every language).
    private const string GameName = "Söz Bul";
    // 1024x1024, no transparency (Apple rejects icons with alpha); Unity scales it to each size.
    private const string AppIconPath = "Assets/Images/icon.jpeg";

    // Montserrat (SIL Open Font License, Assets/Fonts/OFL.txt). SemiBold is the normal
    // weight; ExtraBold is registered as its bold, so FontStyles.Bold uses real bold letters.
    private const string FontRegularTtf = "Assets/Fonts/Montserrat-SemiBold.ttf";
    private const string FontBoldTtf = "Assets/Fonts/Montserrat-ExtraBold.ttf";
    private const string FontRegularPath = "Assets/Fonts/Montserrat-SemiBold SDF.asset";
    private const string FontBoldPath = "Assets/Fonts/Montserrat-ExtraBold SDF.asset";
    // Every character the game shows, drawn into the font atlas when the asset is created.
    // The assets are static, so a character missing here won't render: add it and regenerate.
    private const string FontCharacters =
        " !\"#%&'()*+,-./0123456789:;<=>?ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz«»·–—…’“”"
        + "ÄÇŇÖŞÜÝŽäçňöşüýžñ"
        + "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя";

    private const string UiFolder = "Assets/UI";
    private const string LevelsFolder = "Assets/Levels";
    private const string ScenesFolder = "Assets/Scenes";
    private const string LanguagesPath = "Assets/Levels/Languages.asset";
    // One folder per language (levels.json + words.txt), written by Tools/LevelGen/make_levels.py.
    // Listed in menu order; a language without a folder is skipped.
    private const string DataFolder = "Assets/Data";
    [NoAutoStaticsCleanup] // constant tables: nothing to reset between Play sessions
    private static readonly (string code, string name)[] LanguageNames =
    {
        ("en", "English"),
        ("ru", "Русский"),
        ("tk", "Türkmen"),
    };
    private const string NodePrefabPath = "Assets/UI/LetterNode.prefab";
    private const string BoxPrefabPath = "Assets/UI/LetterBox.prefab";
    private const string WorldBannerPrefabPath = "Assets/UI/WorldBanner.prefab";
    private const string MapNodePrefabPath = "Assets/UI/MapNode.prefab";
    private const string CirclePath = "Assets/UI/Circle.png";
    private const string ShuffleIconPath = "Assets/UI/ShuffleIcon.png";
    private const string PillPath = "Assets/UI/Pill.png";
    private const string HandIconPath = "Assets/UI/HandIcon.png";
    private const string BookIconPath = "Assets/UI/BookIcon.png";
    private const string MenuIconPath = "Assets/UI/MenuIcon.png";
    private const string BulbIconPath = "Assets/UI/BulbIcon.png";
    private const string PickIconPath = "Assets/UI/PickIcon.png";
    private const string CoinIconPath = "Assets/UI/CoinIcon.png";
    private const string LockIconPath = "Assets/UI/LockIcon.png";
    private const string CheckIconPath = "Assets/UI/CheckIcon.png";
    private const string BannersFolder = "Assets/UI/Banners"; // a photo strip per world, made from its backdrop
    private const string GearIconPath = "Assets/UI/GearIcon.png";
    private const string StarIconPath = "Assets/UI/StarIcon.png";
    private const string WheelIconPath = "Assets/UI/WheelIcon.png";
    private const string PointerIconPath = "Assets/UI/PointerIcon.png";
    private const string FlameIconPath = "Assets/UI/FlameIcon.png";
    private const string SnowflakeIconPath = "Assets/UI/SnowflakeIcon.png";

    // Fortune wheels (Assets/Research/fortune_wheel_plan.md): slices clockwise from the top,
    // big prizes spread apart. Weights are percentages. Only used when a table asset is first
    // created, so odds tuned in the Inspector survive rebuilds.
    private const string WheelFolder = "Assets/Wheel";
    [NoAutoStaticsCleanup]
    private static readonly (string name, (PrizeKind kind, int amount, float weight)[] slices, (PrizeKind kind, int amount)[] featured)[] DefaultWheels =
    {
        // Average ≈ 66 coins (Hint = 50, Pick = 100); 29% hints. The most common slice is a
        // token 10 coins: a "bad luck" result without a slice that pays nothing.
        ("DailyWheel", new[]
        {
            (PrizeKind.Coins, 10, 30f), (PrizeKind.Coins, 100, 12f), (PrizeKind.Hint, 1, 15f), (PrizeKind.Coins, 250, 3f),
            (PrizeKind.Coins, 50, 24f), (PrizeKind.Pick, 1, 9f), (PrizeKind.Hint, 2, 5f), (PrizeKind.Coins, 500, 2f),
        },
        // The top slice's prize changes each Monday, between prizes worth the same (500).
        new[] { (PrizeKind.Coins, 500), (PrizeKind.Hint, 10), (PrizeKind.Pick, 5) }),
        // Levels 5 and 10 of each world: average ≈ 90; 47% hints.
        ("LevelWheel", new[]
        {
            (PrizeKind.Coins, 50, 28f), (PrizeKind.Pick, 1, 12f), (PrizeKind.Hint, 1, 22f), (PrizeKind.Coins, 150, 7f),
            (PrizeKind.Coins, 100, 16f), (PrizeKind.Pick, 2, 4f), (PrizeKind.Hint, 2, 9f), (PrizeKind.Coins, 400, 2f),
        },
        new[] { (PrizeKind.Coins, 400), (PrizeKind.Hint, 8), (PrizeKind.Pick, 4) }),
        // A world's last level: average ≈ 150; 52% hints.
        ("WorldWheel", new[]
        {
            (PrizeKind.Coins, 100, 25f), (PrizeKind.Pick, 1, 15f), (PrizeKind.Hint, 2, 20f), (PrizeKind.Coins, 300, 5f),
            (PrizeKind.Coins, 150, 15f), (PrizeKind.Pick, 2, 7f), (PrizeKind.Hint, 3, 10f), (PrizeKind.Coins, 750, 3f),
        },
        new[] { (PrizeKind.Coins, 750), (PrizeKind.Hint, 15) }), // no Pick count is worth 750
    };

    // Worlds: one ThemePalette per world (Assets/Themes/<key>.asset) and the catalog listing them.
    // Backdrop art is Assets/Art/Worlds/<key>.png or .jpg; until it exists, the placeholder
    // rendered from the drafts' scenes (Tools/Art/placeholder_backdrops.js) is used.
    private const string ThemesFolder = "Assets/Themes";
    private const string ThemeCatalogPath = "Assets/Themes/Themes.asset";
    private const string WorldArtFolder = "Assets/Art/Worlds";

    // The drafts' palette table, per world in order. Colours in the ThemePalette order:
    // background, text, tileEmpty, tileEmptyBorder, tileFilled, tileFilledText, wheel, wheelBorder,
    // letter, select, selectText, swipeLine, wordPill, wordPillText, coinPill, coinText, button, buttonIcon.
    // Only used when a palette asset is first created, so Inspector tweaks survive rebuilds.
    [NoAutoStaticsCleanup]
    private static readonly (string key, string[] colors)[] DefaultThemes =
    {
        ("garden", new[] { "#E1F5EE", "#085041", "#FFFFFF", "#9FE1CB", "#1D9E75", "#FFFFFF", "#FFFFFF", "#9FE1CB", "#085041", "#1D9E75", "#FFFFFF", "#1D9E75", "#0F6E56", "#FFFFFF", "#FAEEDA", "#633806", "#FFFFFF", "#0F6E56" }),
        ("home", new[] { "#FAECE7", "#712B13", "#FFFFFF", "#F5C4B3", "#FAC775", "#633806", "#F5C4B3", "#F0997B", "#712B13", "#D85A30", "#FFFFFF", "#D85A30", "#FFFFFF", "#712B13", "#FFFFFF", "#633806", "#FFFFFF", "#993C1D" }),
        ("coast", new[] { "#E6F1FB", "#0C447C", "#FFFFFF", "#B5D4F4", "#378ADD", "#FFFFFF", "#FFFFFF", "#B5D4F4", "#0C447C", "#378ADD", "#FFFFFF", "#378ADD", "#185FA5", "#FFFFFF", "#FAEEDA", "#633806", "#FFFFFF", "#185FA5" }),
        ("desert", new[] { "#FAEEDA", "#633806", "#FFFFFF", "#FAC775", "#BA7517", "#FFFFFF", "#FFFFFF", "#FAC775", "#633806", "#BA7517", "#FFFFFF", "#BA7517", "#854F0B", "#FFFFFF", "#FFFFFF", "#633806", "#FFFFFF", "#854F0B" }),
        ("mountain", new[] { "#F1EFE8", "#2C2C2A", "#FFFFFF", "#D3D1C7", "#0F6E56", "#FFFFFF", "#FFFFFF", "#D3D1C7", "#2C2C2A", "#0F6E56", "#FFFFFF", "#0F6E56", "#444441", "#FFFFFF", "#FAEEDA", "#633806", "#FFFFFF", "#444441" }),
        ("city", new[] { "#EEEDFE", "#3C3489", "#FFFFFF", "#CECBF6", "#534AB7", "#FFFFFF", "#FFFFFF", "#CECBF6", "#3C3489", "#534AB7", "#FFFFFF", "#534AB7", "#3C3489", "#FFFFFF", "#FAEEDA", "#633806", "#FFFFFF", "#534AB7" }),
        ("cosmos", new[] { "#26215C", "#EEEDFE", "#3C3489", "#534AB7", "#5DCAA5", "#04342C", "#3C3489", "#534AB7", "#EEEDFE", "#5DCAA5", "#04342C", "#5DCAA5", "#5DCAA5", "#04342C", "#3C3489", "#FAC775", "#3C3489", "#CECBF6" }),
    };

    // The world map's banners, and which part of each backdrop they show: the strip's middle as
    // a share of the picture's height, from the bottom.
    private static readonly Vector2 BannerSize = new Vector2(972, 300);
    [NoAutoStaticsCleanup]
    private static readonly (string key, float height)[] BannerCentres =
    {
        ("garden", 0.52f), ("home", 0.38f), ("coast", 0.30f), ("desert", 0.54f),
        ("mountain", 0.30f), ("city", 0.38f), ("cosmos", 0.66f),
    };

    private const float ScreenPadding = 54f; // the drafts' 12 px margin
    private const float WheelSize = 540f;
    private const float WordRowHeight = 150f; // a word in My words or the bonus list

    // Required by the font, sound and word-list licences (details in Tools/LevelGen/data/SOURCES.md).
    private const string CreditsText =
        "Font: Montserrat (SIL Open Font License)\n"
        + "Sounds: Kenney.nl (CC0)\n"
        + "Photos: Pexels\n"
        + "Cosmos photo: Juan Carlos Muñoz-Mateos/ESO (CC BY 4.0)"; // ESO requires its full credit line
    // The data the level generator built the word lists from (their licences require the credit).
    // Shown behind the Settings row "Where the words come from".
    private const string WordSourcesText =
        "Word frequencies: FrequencyWords by Hermit Dave (CC BY-SA 4.0)\n\n"
        + "Russian word frequencies: Detcorpus (CC0)\n\n"
        + "Turkmen word frequencies: Turkmen Wikipedia (CC BY-SA 4.0)\n\n"
        + "Turkmen dictionary: turkmen-spell-check-dictionary by Nazar Annagurban (Apache 2.0)\n\n"
        + "English meanings: WordNet 3.0, Copyright 2006 by Princeton University. All rights reserved.\n\n"
        + "Russian and Turkmen meanings: Wiktionary contributors (CC BY-SA 4.0), shortened\n\n"
        + "Some Turkmen meanings: enedilim.com, with thanks\n\n"
        + "Russian word forms: OpenCorpora (CC BY-SA 3.0)";
    private const string SoundLibraryPath = "Assets/Audio/SoundLibrary.asset";

    // Default clip(s) and volume per Sound (picked from the Kenney packs by audition).
    // Volumes balance the clips' different loudness: frequent sounds quieter, rewards louder.
    private const string Ui = "Assets/Audio/kenney_interface-sounds/Audio/";
    private const string Impact = "Assets/Audio/kenney_impact-sounds/Audio/";
    private const string Jingles = "Assets/Audio/kenney_music-jingles/Audio/";
    [NoAutoStaticsCleanup]
    private static readonly (Sound sound, float volume, string[] clips)[] DefaultSounds =
    {
        (Sound.Tap, 0.5f, new[] { Ui + "select_002.ogg" }),
        (Sound.LetterSelect, 0.8f, new[] { Ui + "pluck_002.ogg" }),
        (Sound.LetterLand, 0.5f, Takes(Impact + "impactWood_light_00{0}.ogg", 5)),
        (Sound.WordFound, 0.7f, new[] { Ui + "confirmation_001.ogg" }),
        (Sound.AlreadyFound, 0.8f, new[] { Ui + "bong_001.ogg" }),
        (Sound.NotAWord, 0.6f, new[] { Ui + "error_004.ogg" }),
        (Sound.BonusWord, 0.8f, new[] { Ui + "confirmation_002.ogg" }),
        (Sound.Coins, 0.6f, Takes(Impact + "impactMetal_light_00{0}.ogg", 5)),
        (Sound.HintReveal, 0.5f, new[] { Ui + "maximize_009.ogg" }),
        (Sound.PickMode, 0.6f, new[] { Ui + "toggle_001.ogg" }),
        (Sound.NotEnoughCoins, 0.6f, new[] { Ui + "question_004.ogg" }),
        (Sound.Shuffle, 0.6f, new[] { Ui + "minimize_001.ogg" }),
        (Sound.LastWord, 0.7f, new[] { Ui + "confirmation_004.ogg" }),
        (Sound.LevelComplete, 0.9f, new[] { Jingles + "Pizzicato jingles/jingles_PIZZI10.ogg" }),
        (Sound.WorldComplete, 0.9f, new[] { Jingles + "Steel jingles/jingles_STEEL10.ogg" }),
        (Sound.WorldCompleteHit, 0.6f, new[] { Jingles + "Hit jingles/jingles_HIT11.ogg" }),
        (Sound.WheelTick, 0.5f, new[] { Ui + "tick_001.ogg", Ui + "tick_002.ogg" }),
        (Sound.WheelPrize, 0.9f, new[] { Jingles + "Pizzicato jingles/jingles_PIZZI03.ogg" }),
    };

    private static string[] Takes(string pattern, int count)
    {
        var paths = new string[count];
        for (int i = 0; i < count; i++) paths[i] = string.Format(pattern, i);
        return paths;
    }

    // Written to both the hint button labels and LevelController, so they always agree.
    // ×10 the first economy (save version 1), so the fortune wheel's prizes fit.
    private const int RandomHintCost = 50;
    private const int PickHintCost = 100;
    private const int CoinsPerBonusWord = 5;
    private const int PaidBonusWords = 10; // per playthrough, so at most 50 coins: big wheels hold 50-120 bonus words
    private const string RoundedBoxPath = "Assets/UI/RoundedBox.png";

    private static readonly Color BackgroundColor = new Color(0.95f, 0.96f, 0.97f);
    private static readonly Color TextColor = new Color(0.12f, 0.12f, 0.15f);
    private static readonly Color MutedTextColor = new Color(0.40f, 0.43f, 0.49f);
    private static readonly Color AccentColor = new Color(0.2f, 0.6f, 1f);
    private static readonly Color SecondaryButtonColor = new Color(0.86f, 0.90f, 0.96f);
    private static readonly Color StarColor = new Color(0.73f, 0.46f, 0.09f); // the drafts' #BA7517, also for coin amounts
    private static readonly Color BadgeColor = new Color(0.89f, 0.29f, 0.24f);
    private static readonly Color FlameColor = new Color(0.85f, 0.35f, 0.19f); // the drafts' #D85A30

    // Home screen bottom row, under Start: the daily card and, to its right, the wheel tile.
    private const float DailyRowBottom = 50f;
    private const float DailyRowHeight = 470f;
    private const float WheelTileWidth = 230f;
    private const float RowGap = 24f;

    // The shape of levels.json, for JsonUtility.
    [System.Serializable]
    private class LevelFile
    {
        public LevelSeed[] levels;
    }

    [System.Serializable]
    private class LevelSeed
    {
        public string letters;
        public WordPlacement[] words;
    }

    [MenuItem("Tools/Build Game")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(UiFolder);
        EnsureFolder(LevelsFolder);
        EnsureFolder(ScenesFolder);

        ApplyPlayerSettings();
        CreateLevels();
        CreateSoundLibrary();
        CreateFontAssets();
        CreateThemes();
        CreateWheelTables();
        CreateNodePrefab();
        CreateBoxPrefab();
        CreateWorldBannerPrefab();
        CreateMapNodePrefab();

        // Each scene builder loads the assets it needs from disk *after* creating its scene:
        // NewScene unloads assets nothing in the open scene uses, which would turn C# references
        // held from before into dead objects that save as empty fields.
        string gamePath = $"{ScenesFolder}/{GameSession.GameScene}.unity";
        string menuPath = $"{ScenesFolder}/{GameSession.MenuScene}.unity";
        BuildGameScene(gamePath);
        BuildMenuScene(menuPath); // built last, so it's the open scene

        // The first scene in the list is the one a built app starts with.
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menuPath, true),
            new EditorBuildSettingsScene(gamePath, true),
        };

        Debug.Log("Game built! Menu and Game scenes saved. Press Play in Simulator mode.");
    }

    [MenuItem("Tools/Reset Progress")]
    public static void ResetProgress()
    {
        ProgressStore.DeleteAll();
        Debug.Log("Saved progress deleted.");
    }

    private const string TestModeMenu = "Tools/Test Mode (all levels open)";

    // Opens every world and level on the map (see TestMode). The menu item shows a check while on.
    [MenuItem(TestModeMenu)]
    public static void ToggleTestMode()
    {
        TestMode.Enabled = !TestMode.Enabled;
        Debug.Log($"Test mode {(TestMode.Enabled ? "on" : "off")}. Reopen the menu to see the map change.");
    }

    [MenuItem(TestModeMenu, true)]
    private static bool ToggleTestModeValidate()
    {
        Menu.SetChecked(TestModeMenu, TestMode.Enabled);
        return true;
    }

    // For testing hints. Not in Play mode: the running game holds its own copy of the save.
    [MenuItem("Tools/Add 500 Coins")]
    public static void AddCoins()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }
        ProgressStore.Coins += 500;
        ProgressStore.Save();
        Debug.Log($"Coins: {ProgressStore.Coins}");
    }

    // ---------- App settings ----------

    // Project Settings > Player: name, icon, orientation and splash, kept here so a rebuild
    // restores them. (The iOS bundle identifier is set by hand and left alone.)
    private static void ApplyPlayerSettings()
    {
        PlayerSettings.productName = GameName;
        // Leave out Unity code the game never uses, and generate the rest for size: this more than
        // halves the app's code. Not Medium or High: they can also remove methods that are only
        // called by name (BackGesture.OnNativeEdgeSwipe).
        foreach (NamedBuildTarget target in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android })
        {
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
        }
        // Portrait only: the layout is designed for a tall screen.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        // Unity 6 lets every plan skip the "Made with Unity" splash. The background colour
        // is also what iOS fills its launch screen with.
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.backgroundColor = Color.white;

        if (AssetImporter.GetAtPath(AppIconPath) is TextureImporter importer
            && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled))
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed; // icons are resampled per size; keep full quality
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
        if (icon == null)
        {
            Debug.LogWarning($"No app icon at {AppIconPath}.");
            return;
        }
        // The "Default Icon": every platform without its own override (iOS here) uses it.
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        SetLaunchScreen();
    }

    /// <summary>
    /// What iPhones and iPads show while the app starts, full screen: Assets/Images/launch.png and
    /// launch_ipad.png (drawn by Tools/Art/launch_screen.swift). iOS fits the first to the screen's
    /// width and the second to its height, and crops the rest.
    /// </summary>
    private static void SetLaunchScreen()
    {
        Texture2D phone = LaunchImage("Assets/Images/launch.png");
        Texture2D pad = LaunchImage("Assets/Images/launch_ipad.png");
        if (phone == null || pad == null)
        {
            Debug.LogWarning("No launch screen: run Tools/Art/launch_screen.swift.");
            return;
        }
        PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
        PlayerSettings.iOS.SetLaunchScreenImage(phone, iOSLaunchScreenImageType.iPhonePortraitImage);
        // The game is portrait only, but without a landscape image Unity ignores the portrait one
        // too. It is never seen, so a tiny one does: each picture adds its size to the app.
        PlayerSettings.iOS.SetLaunchScreenImage(AssetDatabase.LoadAssetAtPath<Texture2D>(CirclePath), iOSLaunchScreenImageType.iPhoneLandscapeImage);
        PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
        PlayerSettings.iOS.SetLaunchScreenImage(pad, iOSLaunchScreenImageType.iPadImage);
    }

    // Imported at full size and quality: the default 2048 limit would shrink it.
    private static Texture2D LaunchImage(string path)
    {
        if (AssetImporter.GetAtPath(path) is TextureImporter importer
            && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled
                || importer.maxTextureSize != 4096 || importer.npotScale != TextureImporterNPOTScale.None))
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---------- Levels ----------

    /// <summary>
    /// Imports each language's levels.json into Assets/Levels/&lt;code&gt;/&lt;code&gt;-001..N assets
    /// (overwriting them, so edit the JSON or the generator, not the assets) plus a catalog,
    /// and lists the languages in Languages.asset. The asset name is the save id, so the
    /// code prefix keeps each language's progress separate.
    /// </summary>
    private static void CreateLevels()
    {
        DeleteOldLevelAssets();

        var languages = new System.Collections.Generic.List<LanguageCatalog.Language>();
        foreach (var (code, name) in LanguageNames)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{DataFolder}/{code}/levels.json");
            if (json == null) continue;
            var words = AssetDatabase.LoadAssetAtPath<TextAsset>($"{DataFolder}/{code}/words.txt");
            if (words == null)
                Debug.LogWarning($"No {DataFolder}/{code}/words.txt: bonus words are off for {name}.");
            var daily = AssetDatabase.LoadAssetAtPath<TextAsset>($"{DataFolder}/{code}/daily.json");
            if (daily == null)
                Debug.LogWarning($"No {DataFolder}/{code}/daily.json: no daily puzzle for {name}. Run Tools/LevelGen/make_daily.py.");

            var meanings = AssetDatabase.LoadAssetAtPath<TextAsset>($"{DataFolder}/{code}/meanings.txt");
            if (meanings == null)
                Debug.LogWarning($"No {DataFolder}/{code}/meanings.txt: no word meanings for {name}. Run Tools/LevelGen/make_meanings.py.");

            languages.Add(new LanguageCatalog.Language
            {
                code = code,
                displayName = name,
                levels = CreateLanguageLevels(code, JsonUtility.FromJson<LevelFile>(json.text).levels),
                words = words,
                daily = daily,
                meanings = meanings,
            });
        }
        if (languages.Count == 0)
            Debug.LogError($"No {DataFolder}/<code>/levels.json. Run Tools/LevelGen/make_levels.py first.");

        var catalog = AssetDatabase.LoadAssetAtPath<LanguageCatalog>(LanguagesPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<LanguageCatalog>();
            AssetDatabase.CreateAsset(catalog, LanguagesPath);
        }
        catalog.languages = languages.ToArray();
        EditorUtility.SetDirty(catalog); // changed from code: tell Unity the asset needs saving
        AssetDatabase.SaveAssets();
    }

    private static LevelCatalog CreateLanguageLevels(string code, LevelSeed[] seeds)
    {
        string folder = $"{LevelsFolder}/{code}";
        EnsureFolder(folder);

        var levels = new LevelData[seeds.Length];
        for (int i = 0; i < seeds.Length; i++)
        {
            string path = $"{folder}/{code}-{i + 1:000}.asset";
            LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(level, path);
            }
            level.letters = seeds[i].letters;
            level.words = seeds[i].words;
            EditorUtility.SetDirty(level);
            levels[i] = level;
        }

        string catalogPath = $"{folder}/LevelCatalog.asset";
        LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            AssetDatabase.CreateAsset(catalog, catalogPath);
        }
        catalog.levels = levels;
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    // Before languages, levels lived directly in Assets/Levels (Level01, LevelCatalog).
    private static void DeleteOldLevelAssets()
    {
        foreach (string type in new[] { "t:LevelData", "t:LevelCatalog" })
        {
            foreach (string guid in AssetDatabase.FindAssets(type, new[] { LevelsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Substring(0, path.LastIndexOf('/')) == LevelsFolder)
                    AssetDatabase.DeleteAsset(path);
            }
        }
    }

    // ---------- Worlds ----------

    // One palette asset per world (created from DefaultThemes only if missing, so Inspector
    // edits survive) with its backdrop, and the catalog listing them in world order.
    private static void CreateThemes()
    {
        EnsureFolder(ThemesFolder);
        var palettes = new ThemePalette[DefaultThemes.Length];
        for (int i = 0; i < DefaultThemes.Length; i++)
        {
            var (key, hexColors) = DefaultThemes[i];
            string path = $"{ThemesFolder}/{key}.asset";
            var palette = AssetDatabase.LoadAssetAtPath<ThemePalette>(path);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<ThemePalette>();
                palette.key = key;
                palette.SetColors(System.Array.ConvertAll(hexColors, ParseColor));
                if (key == "cosmos") palette.backdropDim = 0f; // already dark
                AssetDatabase.CreateAsset(palette, path);
            }
            palette.backdrop = LoadBackdrop(key);
            palette.banner = BannerPhoto(key, palette.backdrop);
            EditorUtility.SetDirty(palette);
            palettes[i] = palette;
        }

        var catalog = AssetDatabase.LoadAssetAtPath<ThemeCatalog>(ThemeCatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<ThemeCatalog>();
            AssetDatabase.CreateAsset(catalog, ThemeCatalogPath);
        }
        catalog.worlds = palettes;
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    // ---------- Fortune wheel ----------

    // One WheelTable per wheel, from DefaultWheels only if missing (Inspector tweaks survive);
    // an empty featured list is filled too, so tables made before the weekly prize get one.
    private static void CreateWheelTables()
    {
        EnsureFolder(WheelFolder);
        foreach (var (name, slices, featured) in DefaultWheels)
        {
            string path = $"{WheelFolder}/{name}.asset";
            var table = AssetDatabase.LoadAssetAtPath<WheelTable>(path);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<WheelTable>();
                table.slices = System.Array.ConvertAll(slices, s => new WheelSlice { kind = s.kind, amount = s.amount, weight = s.weight });
                AssetDatabase.CreateAsset(table, path);
            }
            if (table.featured == null || table.featured.Length == 0)
            {
                table.featured = System.Array.ConvertAll(featured, f => new WheelSlice { kind = f.kind, amount = f.amount });
                EditorUtility.SetDirty(table);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static Color ParseColor(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    // The world's art if it exists, else its placeholder, imported as a sprite.
    private static Sprite LoadBackdrop(string key)
    {
        string[] candidates =
        {
            $"{WorldArtFolder}/{key}.png", $"{WorldArtFolder}/{key}.jpg", $"{WorldArtFolder}/{key}.jpeg",
            $"{WorldArtFolder}/Placeholders/{key}.jpg",
        };
        foreach (string path in candidates)
        {
            if (!System.IO.File.Exists(path)) continue;
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // 2048 px tall is plenty for a soft, dimmed background and keeps memory down.
            if (importer.textureType != TextureImporterType.Sprite || importer.maxTextureSize != 2048 || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        Debug.LogWarning($"No backdrop for world '{key}' in {WorldArtFolder} — run Tools/Art/placeholder_backdrops.js");
        return null;
    }

    // A strip of the world's backdrop for its banner on the world map: rounded corners like the
    // banner's, and fading out to the left, where the banner's text is. Redone on every build,
    // so new art shows up, but only written when it changed.
    private static Sprite BannerPhoto(string key, Sprite backdrop)
    {
        if (backdrop == null) return null;
        var source = new Texture2D(2, 2);
        source.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(backdrop)));
        int width = source.width;
        int height = Mathf.RoundToInt(width * BannerSize.y / BannerSize.x);
        float centre = System.Array.Find(BannerCentres, c => c.key == key).height;
        int bottom = Mathf.Clamp(Mathf.RoundToInt(source.height * centre - height / 2f), 0, source.height - height);

        Color[] pixels = source.GetPixels(0, bottom, width, height);
        Object.DestroyImmediate(source);
        float radius = 24f * width / BannerSize.x; // RoundedBox's corners
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var toCorner = new Vector2(
                    Mathf.Max(0f, x + 0.5f - (width - radius)),
                    Mathf.Max(0f, Mathf.Abs(y + 0.5f - height / 2f) - (height / 2f - radius)));
                float corner = Mathf.Clamp01(radius - toCorner.magnitude + 0.5f);
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 0.75f, (x + 0.5f) / width));
                pixels[y * width + x].a = corner * fade;
            }
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);

        EnsureFolder(BannersFolder);
        string path = $"{BannersFolder}/{key}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing == null || !System.Linq.Enumerable.SequenceEqual(System.IO.File.ReadAllBytes(path), tex.EncodeToPNG())) return SaveSprite(path, tex, 0);
        Object.DestroyImmediate(tex);
        return existing;
    }

    // ---------- Scenes ----------

    private static void BuildGameScene(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var languages = AssetDatabase.LoadAssetAtPath<LanguageCatalog>(LanguagesPath);
        var nodePrefab = (RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabPath).transform;
        var boxPrefab = (RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(BoxPrefabPath).transform;
        CreateCameraAndEventSystem();
        var (canvasObj, bgObj) = CreateCanvas("GameCanvas");

        // Layout follows the drafts' game screen (their sizes × 4.5): a top bar with ☰, the
        // level pill and the coin pill; the grid; the word pill; then the wheel between a
        // column with the bonus star and Hint, and one with Pick.

        // Top bar
        Button pauseBtn = CreateIconButton("PauseButton", bgObj.transform, MenuIcon(), new Vector2(0f, 0.955f), 126, Color.white, TextColor);
        ((RectTransform)pauseBtn.transform).anchoredPosition = new Vector2(ScreenPadding + 63, 0);
        ThemeButton(pauseBtn, ThemeColor.Button, ThemeColor.ButtonIcon);
        pauseBtn.gameObject.AddComponent<ClickSound>();

        var titleObj = CreateUIObject("LevelPill", bgObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.955f), new Vector2(380, 96));
        AddRole(AddPillImage(titleObj, Color.white).gameObject, ThemeColor.TileEmpty);
        var titleTextObj = CreateUIObject("Text", titleObj.transform);
        StretchFull(titleTextObj);
        TMP_Text levelTitle = AutoSize(AddText(titleTextObj, "Garden · 1", 40, FontStyles.Bold, TextColor));
        AddRole(levelTitle.gameObject, ThemeColor.Text);

        TMP_Text coinText = CreateCoinPill(bgObj.transform);

        // Word board: the crossword grid area; boxes are placed in it at runtime by WordBoard
        var boardObj = CreateUIObject("WordBoard", bgObj.transform);
        var boardRect = boardObj.GetComponent<RectTransform>();
        boardRect.anchorMin = new Vector2(0.04f, 0.5f);
        boardRect.anchorMax = new Vector2(0.96f, 0.9f);
        boardRect.offsetMin = Vector2.zero;
        boardRect.offsetMax = Vector2.zero;

        // Wheel: a disc on a slightly bigger border disc; the wheel receives all pointer events
        var wheelAnchor = new Vector2(0.5f, 0.235f);
        var wheelBorderObj = CreateUIObject("WheelBorder", bgObj.transform);
        Place(wheelBorderObj, wheelAnchor, new Vector2(WheelSize + 10, WheelSize + 10));
        var wheelBorderImg = wheelBorderObj.AddComponent<Image>();
        wheelBorderImg.sprite = Circle();
        wheelBorderImg.raycastTarget = false;
        AddRole(wheelBorderObj, ThemeColor.WheelBorder);

        var wheelObj = CreateUIObject("Wheel", bgObj.transform);
        Place(wheelObj, wheelAnchor, new Vector2(WheelSize, WheelSize));
        var wheelImg = wheelObj.AddComponent<Image>();
        wheelImg.sprite = Circle();
        wheelImg.color = SecondaryButtonColor;
        wheelImg.raycastTarget = true;
        AddRole(wheelObj, ThemeColor.Wheel);

        // Line: first child so it draws behind the letter nodes added at runtime
        var lineObj = CreateUIObject("Line", wheelObj.transform);
        StretchFull(lineObj);
        var line = lineObj.AddComponent<UILineGraphic>();
        line.color = AccentColor;
        line.raycastTarget = false;
        AddRole(lineObj, ThemeColor.SwipeLine);

        var wheel = wheelObj.AddComponent<LetterWheel>();
        var wheelSo = new SerializedObject(wheel);
        wheelSo.FindProperty("nodePrefab").objectReferenceValue = nodePrefab;
        wheelSo.FindProperty("line").objectReferenceValue = line;
        wheelSo.FindProperty("radius").floatValue = WheelSize * 0.34f;
        wheelSo.FindProperty("hitRadius").floatValue = 70f;
        wheelSo.ApplyModifiedPropertiesWithoutUndo();

        // Shuffle in the wheel's centre, where no letter sits: a sibling after the wheel, so
        // a tap there reaches the button (its clear Image still catches taps) rather than the wheel.
        Button shuffleBtn = CreateIconButton("ShuffleButton", bgObj.transform, ShuffleIcon(), wheelAnchor, 150, Color.clear, TextColor);
        AddRole(shuffleBtn.transform.Find("Icon").gameObject, ThemeColor.Letter);

        // Side columns: Hint (bottom left) with the bonus star above it, Pick (bottom right).
        // Each hint button has its cost on a chip below it.
        Button randomHintBtn = CreateHintButton("RandomHintButton", bgObj.transform, BulbIcon(), new Vector2(0.125f, 0.11f), RandomHintCost, out HintButton randomHint);
        Button pickHintBtn = CreateHintButton("PickHintButton", bgObj.transform, PickIcon(), new Vector2(0.875f, 0.11f), PickHintCost, out HintButton pickHint);
        BonusButton bonusButton = CreateBonusButton(bgObj.transform, new Vector2(0.125f, 0.22f), out Button bonusBtn);

        // Word pill: the word being spelled and short messages. After the board and buttons, so
        // it draws over them when it flies to the bonus star. WordPill sizes it to its text.
        var pillObj = CreateUIObject("WordPill", bgObj.transform);
        Place(pillObj, new Vector2(0.5f, 0.46f), new Vector2(200, 100));
        Image pillImg = AddPillImage(pillObj, AccentColor);
        AddRole(pillImg.gameObject, ThemeColor.WordPill);
        pillObj.AddComponent<CanvasGroup>();
        var pillTextObj = CreateUIObject("Text", pillObj.transform);
        StretchFull(pillTextObj);
        TMP_Text pillText = AddText(pillTextObj, "", 64, FontStyles.Bold, Color.white);
        pillText.textWrappingMode = TextWrappingModes.NoWrap; // one line; WordPill shrinks long text
        AddRole(pillTextObj, ThemeColor.WordPillText);
        var pill = pillObj.AddComponent<WordPill>();
        var pillSo = new SerializedObject(pill);
        pillSo.FindProperty("label").objectReferenceValue = pillText;
        pillSo.ApplyModifiedPropertiesWithoutUndo();

        // FX layer: after the board and wheel so flying letters draw on top of them
        var fxObj = CreateUIObject("FxLayer", bgObj.transform);
        StretchFull(fxObj);

        Tutorial tutorial = CreateTutorial(bgObj.transform, wheel, randomHintBtn, pickHintBtn, bonusBtn);

        var board = boardObj.AddComponent<WordBoard>();
        var boardSo = new SerializedObject(board);
        boardSo.FindProperty("boxPrefab").objectReferenceValue = boxPrefab;
        boardSo.FindProperty("fxLayer").objectReferenceValue = fxObj.GetComponent<RectTransform>();
        boardSo.ApplyModifiedPropertiesWithoutUndo();

        // Overlays go in the full-screen background, not the safe area, so their dimmers cover the notch too.
        Transform fullScreen = bgObj.transform.parent;
        BonusWordsPanel bonusPanel = CreateBonusWordsPanel(fullScreen);
        PauseMenu pauseMenu = CreatePauseMenu(fullScreen, out Button pauseMenuBtn);
        LevelCompletePanel completePanel = CreateCompletePanel(fullScreen, out Button nextBtn, out Button panelMenuBtn, out Button spinBtn);
        WheelPanel wheelPanel = CreateWheelPanel(fullScreen); // over the complete card it opens from

        MeaningSheet meaningSheet = CreateMeaningSheet(fullScreen); // over the bonus list it can open from

        // Level controller
        var level = canvasObj.AddComponent<LevelController>();
        canvasObj.AddComponent<BackGesture>(); // edge swipe and Android Back, handled by LevelController
        var levelSo = new SerializedObject(level);
        levelSo.FindProperty("languages").objectReferenceValue = languages;
        levelSo.FindProperty("theme").objectReferenceValue = canvasObj.GetComponent<ThemeApplier>();
        levelSo.FindProperty("pauseMenu").objectReferenceValue = pauseMenu;
        levelSo.FindProperty("bonusButton").objectReferenceValue = bonusButton;
        levelSo.FindProperty("bonusPanel").objectReferenceValue = bonusPanel;
        levelSo.FindProperty("coinText").objectReferenceValue = coinText;
        levelSo.FindProperty("pickHintButton").objectReferenceValue = pickHintBtn;
        levelSo.FindProperty("randomHint").objectReferenceValue = randomHint;
        levelSo.FindProperty("pickHint").objectReferenceValue = pickHint;
        levelSo.FindProperty("wheelPanel").objectReferenceValue = wheelPanel;
        levelSo.FindProperty("meaningSheet").objectReferenceValue = meaningSheet;
        levelSo.FindProperty("tutorial").objectReferenceValue = tutorial;
        levelSo.FindProperty("coinsPerBonusWord").intValue = CoinsPerBonusWord;
        levelSo.FindProperty("paidBonusWords").intValue = PaidBonusWords;
        levelSo.FindProperty("randomHintCost").intValue = RandomHintCost;
        levelSo.FindProperty("pickHintCost").intValue = PickHintCost;
        levelSo.FindProperty("wheel").objectReferenceValue = wheel;
        levelSo.FindProperty("board").objectReferenceValue = board;
        levelSo.FindProperty("pill").objectReferenceValue = pill;
        levelSo.FindProperty("levelTitle").objectReferenceValue = levelTitle;
        levelSo.FindProperty("completePanel").objectReferenceValue = completePanel;
        levelSo.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(pauseBtn.onClick, level.OnPauseClicked);
        UnityEventTools.AddPersistentListener(shuffleBtn.onClick, level.OnShuffleClicked);
        UnityEventTools.AddPersistentListener(bonusBtn.onClick, level.OnBonusClicked);
        UnityEventTools.AddPersistentListener(randomHintBtn.onClick, level.OnRandomHintClicked);
        UnityEventTools.AddPersistentListener(pickHintBtn.onClick, level.OnPickHintClicked);
        UnityEventTools.AddPersistentListener(pauseMenuBtn.onClick, level.OnMenuClicked);
        UnityEventTools.AddPersistentListener(panelMenuBtn.onClick, level.OnMenuClicked);
        UnityEventTools.AddPersistentListener(nextBtn.onClick, level.OnNextLevelClicked);
        UnityEventTools.AddPersistentListener(spinBtn.onClick, level.OnSpinClicked);

        bonusPanel.gameObject.SetActive(false);    // shown by the star button
        pauseMenu.gameObject.SetActive(false);     // shown by ☰
        completePanel.gameObject.SetActive(false); // shown by LevelController when the level is done
        wheelPanel.gameObject.SetActive(false);    // shown by the complete card's Spin button
        meaningSheet.gameObject.SetActive(false);  // shown by tapping a found word
        PreviewFirstTheme(canvasObj);
        EditorSceneManager.SaveScene(scene, path);
    }

    // The first-time tips: a speech bubble where the word pill shows, and a hand that traces a
    // word on the wheel. Both start invisible and never catch touches.
    private static Tutorial CreateTutorial(Transform parent, LetterWheel wheel, Button hintBtn, Button pickBtn, Button bonusBtn)
    {
        var tutorialObj = CreateUIObject("Tutorial", parent);
        StretchFull(tutorialObj);
        var tutorialGroup = tutorialObj.AddComponent<CanvasGroup>();
        tutorialGroup.blocksRaycasts = false;
        tutorialGroup.interactable = false;

        var bubbleObj = CreateUIObject("Bubble", tutorialObj.transform);
        Place(bubbleObj, new Vector2(0.5f, 0.445f), new Vector2(900, 130));
        var bubbleImg = bubbleObj.AddComponent<Image>();
        bubbleImg.sprite = RoundedBox();
        bubbleImg.type = Image.Type.Sliced;
        bubbleImg.raycastTarget = false;
        AddRole(bubbleObj, ThemeColor.WordPill);
        var bubbleGroup = bubbleObj.AddComponent<CanvasGroup>();
        bubbleGroup.alpha = 0f;
        var bubbleTextObj = CreateUIObject("Text", bubbleObj.transform);
        StretchFull(bubbleTextObj);
        TMP_Text bubbleText = AutoSize(AddText(bubbleTextObj, "Swipe across the letters to make a word", 42, FontStyles.Bold, Color.white));
        bubbleText.margin = new Vector4(30, 10, 30, 10);
        AddRole(bubbleTextObj, ThemeColor.WordPillText);

        var handObj = CreateUIObject("Hand", tutorialObj.transform);
        Place(handObj, new Vector2(0.5f, 0.5f), new Vector2(170, 170));
        ((RectTransform)handObj.transform).pivot = HandTip / 256f; // the fingertip sits on the letters
        var handImg = handObj.AddComponent<Image>();
        handImg.sprite = HandIcon();
        handImg.raycastTarget = false;
        AddRole(handObj, ThemeColor.Select);
        var handGroup = handObj.AddComponent<CanvasGroup>();
        handGroup.alpha = 0f;

        var tutorial = tutorialObj.AddComponent<Tutorial>();
        var so = new SerializedObject(tutorial);
        so.FindProperty("wheel").objectReferenceValue = wheel;
        so.FindProperty("hand").objectReferenceValue = handObj.GetComponent<RectTransform>();
        so.FindProperty("handGroup").objectReferenceValue = handGroup;
        so.FindProperty("bubble").objectReferenceValue = bubbleGroup;
        so.FindProperty("bubbleText").objectReferenceValue = bubbleText;
        so.FindProperty("hintButton").objectReferenceValue = hintBtn.transform;
        so.FindProperty("pickButton").objectReferenceValue = pickBtn.transform;
        so.FindProperty("bonusButton").objectReferenceValue = bonusBtn.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        return tutorial;
    }

    // Round icon button with its coin cost on a chip just below it, or a badge counting free
    // hints from the wheel instead (HintButton swaps them).
    private static Button CreateHintButton(string name, Transform parent, Sprite icon, Vector2 anchor, int cost, out HintButton hintButton)
    {
        Button button = CreateIconButton(name, parent, icon, anchor, 162, Color.white, TextColor);
        ThemeButton(button, ThemeColor.Button, ThemeColor.ButtonIcon);

        var chipObj = CreateUIObject("Cost", button.transform);
        Place(chipObj, new Vector2(0.5f, 0f), new Vector2(110, 52));
        ((RectTransform)chipObj.transform).anchoredPosition = new Vector2(0, -38);
        AddRole(AddPillImage(chipObj, Color.white).gameObject, ThemeColor.Button);
        var chipTextObj = CreateUIObject("Text", chipObj.transform);
        StretchFull(chipTextObj);
        AddRole(AddText(chipTextObj, cost.ToString(), 32, FontStyles.Bold, TextColor).gameObject, ThemeColor.ButtonIcon);

        GameObject badge = CreateBadge(button.transform, out TMP_Text badgeText);
        hintButton = button.gameObject.AddComponent<HintButton>();
        var so = new SerializedObject(hintButton);
        so.FindProperty("costChip").objectReferenceValue = chipObj;
        so.FindProperty("badge").objectReferenceValue = badge;
        so.FindProperty("badgeText").objectReferenceValue = badgeText;
        so.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    // A red count badge on a round button's top-right edge.
    private static GameObject CreateBadge(Transform button, out TMP_Text text)
    {
        var badgeObj = CreateUIObject("Badge", button);
        Place(badgeObj, new Vector2(0.88f, 0.88f), new Vector2(58, 58));
        var badgeImg = badgeObj.AddComponent<Image>();
        badgeImg.sprite = Circle();
        badgeImg.color = BadgeColor;
        badgeImg.raycastTarget = false;
        var textObj = CreateUIObject("Count", badgeObj.transform);
        StretchFull(textObj);
        text = AddText(textObj, "0", 30, FontStyles.Bold, Color.white);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return badgeObj;
    }

    // Coin icon and balance in a pill at the top right (same place in the menu and the game).
    private static TMP_Text CreateCoinPill(Transform parent)
    {
        var pillObj = CreateUIObject("CoinPill", parent);
        Place(pillObj, new Vector2(1f, 0.955f), new Vector2(220, 96));
        ((RectTransform)pillObj.transform).anchoredPosition = new Vector2(-ScreenPadding - 110, 0);
        AddRole(AddPillImage(pillObj, Color.white).gameObject, ThemeColor.CoinPill);

        var iconObj = CreateUIObject("Icon", pillObj.transform);
        Place(iconObj, new Vector2(0f, 0.5f), new Vector2(60, 60));
        ((RectTransform)iconObj.transform).anchoredPosition = new Vector2(52, 0);
        var icon = iconObj.AddComponent<Image>();
        icon.sprite = CoinIcon();
        icon.raycastTarget = false;
        AddRole(iconObj, ThemeColor.CoinText);

        var textObj = CreateUIObject("Count", pillObj.transform);
        StretchFull(textObj);
        textObj.GetComponent<RectTransform>().offsetMin = new Vector2(84, 0);
        TMP_Text text = AutoSize(AddText(textObj, "0", 44, FontStyles.Bold, TextColor));
        AddRole(textObj, ThemeColor.CoinText);
        return text;
    }

    // The ☰ sheet: a dimmer (tap to resume) and a sheet that slides up from the bottom.
    private static PauseMenu CreatePauseMenu(Transform parent, out Button menuBtn)
    {
        var panelObj = CreateUIObject("PauseMenu", parent);
        StretchFull(panelObj);
        var group = panelObj.AddComponent<CanvasGroup>();

        var dimObj = CreateUIObject("Dimmer", panelObj.transform);
        StretchFull(dimObj);
        dimObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        var dimBtn = dimObj.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;

        // Anchored to the bottom edge; PauseMenu slides it up from below the screen.
        var sheetObj = CreateUIObject("Sheet", panelObj.transform);
        var sheetRect = sheetObj.GetComponent<RectTransform>();
        sheetRect.anchorMin = new Vector2(0f, 0f);
        sheetRect.anchorMax = new Vector2(1f, 0f);
        sheetRect.pivot = new Vector2(0.5f, 0f);
        sheetRect.sizeDelta = new Vector2(0, 820);
        sheetRect.anchoredPosition = Vector2.zero;
        var sheetImg = sheetObj.AddComponent<Image>();
        sheetImg.sprite = RoundedBox();
        sheetImg.type = Image.Type.Sliced;
        AddRole(sheetObj, ThemeColor.TileEmpty);

        var handleObj = CreateUIObject("Handle", sheetObj.transform);
        Place(handleObj, new Vector2(0.5f, 1f), new Vector2(150, 14));
        ((RectTransform)handleObj.transform).anchoredPosition = new Vector2(0, -36);
        AddPillImage(handleObj, new Color(0.82f, 0.82f, 0.82f));
        AddRole(handleObj, ThemeColor.Text, 0.25f);

        Button resumeBtn = CreateButton("ResumeButton", sheetObj.transform, "Resume", 48,
            new Vector2(0.5f, 0.80f), new Vector2(820, 130), AccentColor, Color.white);
        Localize(resumeBtn, "resume");
        Button soundBtn = CreateButton("SoundRow", sheetObj.transform, "Sound: On", 44,
            new Vector2(0.5f, 0.61f), new Vector2(820, 120), SecondaryButtonColor, TextColor);
        Button vibrationBtn = CreateButton("VibrationRow", sheetObj.transform, "Vibration: On", 44,
            new Vector2(0.5f, 0.44f), new Vector2(820, 120), SecondaryButtonColor, TextColor);
        menuBtn = CreateButton("MainMenuButton", sheetObj.transform, "Main menu", 44,
            new Vector2(0.5f, 0.27f), new Vector2(820, 120), SecondaryButtonColor, TextColor);
        Localize(menuBtn, "main_menu");
        ThemeDialogButtons(resumeBtn, soundBtn, vibrationBtn, menuBtn);

        var pause = panelObj.AddComponent<PauseMenu>();
        var so = new SerializedObject(pause);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("sheet").objectReferenceValue = sheetRect;
        so.FindProperty("soundLabel").objectReferenceValue = soundBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("vibrationLabel").objectReferenceValue = vibrationBtn.GetComponentInChildren<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(dimBtn.onClick, pause.OnResumeClicked);
        UnityEventTools.AddPersistentListener(resumeBtn.onClick, pause.OnResumeClicked);
        UnityEventTools.AddPersistentListener(soundBtn.onClick, pause.OnSoundClicked);
        UnityEventTools.AddPersistentListener(vibrationBtn.onClick, pause.OnVibrationClicked);
        return pause;
    }

    // Round star button with a count badge (top right) and a "+N" label that floats up from it.
    private static BonusButton CreateBonusButton(Transform parent, Vector2 anchor, out Button button)
    {
        button = CreateIconButton("BonusButton", parent, StarIcon(), anchor, 130, Color.white, StarColor);
        AddRole(button.gameObject, ThemeColor.Button); // the star itself stays gold
        button.gameObject.AddComponent<ClickSound>();

        GameObject badgeObj = CreateBadge(button.transform, out TMP_Text badgeText);

        var gainObj = CreateUIObject("Gain", button.transform);
        Place(gainObj, new Vector2(0.5f, 1f), new Vector2(200, 70));
        ((RectTransform)gainObj.transform).anchoredPosition = new Vector2(0, 20);
        TMP_Text gainText = AddText(gainObj, "+2", 48, FontStyles.Bold, StarColor);

        var bonus = button.gameObject.AddComponent<BonusButton>();
        var so = new SerializedObject(bonus);
        so.FindProperty("badge").objectReferenceValue = badgeObj;
        so.FindProperty("badgeText").objectReferenceValue = badgeText;
        so.FindProperty("gainText").objectReferenceValue = gainText;
        so.ApplyModifiedPropertiesWithoutUndo();
        return bonus;
    }

    // The bonus-words list: a dimmer (tap to close) behind a card with a scrolling list.
    private static BonusWordsPanel CreateBonusWordsPanel(Transform parent)
    {
        var panelObj = CreateUIObject("BonusWordsPanel", parent);
        StretchFull(panelObj);
        var group = panelObj.AddComponent<CanvasGroup>();

        // The dimmer is the card's sibling, not its parent, so taps on the card don't bubble up to it.
        var dimObj = CreateUIObject("Dimmer", panelObj.transform);
        StretchFull(dimObj);
        dimObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        var dimBtn = dimObj.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;

        var cardObj = CreateUIObject("Card", panelObj.transform);
        Place(cardObj, new Vector2(0.5f, 0.5f), new Vector2(940, 1400));
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;
        AddRole(cardObj, ThemeColor.TileEmpty);

        var starObj = CreateUIObject("Star", cardObj.transform);
        Place(starObj, new Vector2(0.5f, 0.945f), new Vector2(64, 64));
        ((RectTransform)starObj.transform).anchoredPosition = new Vector2(-290, 0);
        var starImg = starObj.AddComponent<Image>();
        starImg.sprite = StarIcon();
        starImg.color = StarColor;
        starImg.raycastTarget = false;

        var titleObj = CreateUIObject("Title", cardObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.945f), new Vector2(520, 90));
        Localize(AutoSize(AddText(titleObj, "Bonus words", 52, FontStyles.Bold, TextColor)), "bonus_title");
        AddRole(titleObj, ThemeColor.Text);

        var countObj = CreateUIObject("Count", cardObj.transform);
        Place(countObj, new Vector2(0.5f, 0.895f), new Vector2(760, 60));
        TMP_Text countText = AutoSize(AddText(countObj, "Found in this level: 0", 34, FontStyles.Normal, MutedTextColor));
        AddRole(countObj, ThemeColor.Text, 0.7f);

        var emptyObj = CreateUIObject("Empty", cardObj.transform);
        Place(emptyObj, new Vector2(0.5f, 0.52f), new Vector2(740, 200));
        Localize(AutoSize(AddText(emptyObj, "Make other words from these letters to earn coins", 44, FontStyles.Normal, TextColor)), "bonus_empty");
        AddRole(emptyObj, ThemeColor.Text, 0.8f);

        // Scrolling list of rows, stacked by a layout group; the viewport clips.
        var scrollObj = CreateUIObject("Scroll", cardObj.transform);
        var scrollRect = scrollObj.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0f, 0.2f);
        scrollRect.anchorMax = new Vector2(1f, 0.86f);
        scrollRect.offsetMin = new Vector2(40, 0);
        scrollRect.offsetMax = new Vector2(-40, 0);
        var scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        var viewportObj = CreateUIObject("Viewport", scrollObj.transform);
        StretchFull(viewportObj);
        viewportObj.AddComponent<Image>().color = Color.clear; // catches drags that start between rows
        viewportObj.AddComponent<RectMask2D>();
        var contentObj = CreateUIObject("Content", viewportObj.transform);
        SetTopRow(contentObj.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        var layout = contentObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14;
        layout.childControlHeight = layout.childForceExpandHeight = false;
        layout.childControlWidth = layout.childForceExpandWidth = true; // rows as wide as the list
        contentObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewportObj.GetComponent<RectTransform>();
        scroll.content = contentObj.GetComponent<RectTransform>();
        WordRow row = CreateWordRow(contentObj.transform, ThemeColor.Background, coins: true);

        var noteObj = CreateUIObject("Note", cardObj.transform);
        Place(noteObj, new Vector2(0.5f, 0.155f), new Vector2(760, 90));
        TMP_Text note = AutoSize(AddText(noteObj, "Coins for the first 5 bonus words", 32, FontStyles.Normal, MutedTextColor));
        AddRole(noteObj, ThemeColor.Text, 0.7f);

        Button closeBtn = CreateButton("CloseButton", cardObj.transform, "Close", 44,
            new Vector2(0.5f, 0.07f), new Vector2(500, 110), AccentColor, Color.white);
        Localize(closeBtn, "close");
        ThemeDialogButtons(closeBtn);

        var panel = panelObj.AddComponent<BonusWordsPanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("card").objectReferenceValue = cardObj.GetComponent<RectTransform>();
        so.FindProperty("countText").objectReferenceValue = countText;
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.FindProperty("rowTemplate").objectReferenceValue = row;
        so.FindProperty("emptyText").objectReferenceValue = emptyObj;
        so.FindProperty("note").objectReferenceValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(dimBtn.onClick, panel.Hide);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, panel.Hide);
        return panel;
    }

    private static LevelCompletePanel CreateCompletePanel(Transform parent, out Button nextBtn, out Button menuBtn, out Button spinBtn)
    {
        // Full-screen dimmer: last child of the background so it covers everything, and
        // its raycast-target Image blocks input to the game behind it.
        var panelObj = CreateUIObject("LevelCompletePanel", parent);
        StretchFull(panelObj);
        panelObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var group = panelObj.AddComponent<CanvasGroup>();

        var cardObj = CreateUIObject("Card", panelObj.transform);
        Place(cardObj, new Vector2(0.5f, 0.55f), new Vector2(820, 780));
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;
        AddRole(cardObj, ThemeColor.TileEmpty);

        var titleObj = CreateUIObject("Title", cardObj.transform);
        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0.6f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(30, 0);
        titleRect.offsetMax = new Vector2(-30, -30);
        TMP_Text title = AddText(titleObj, "Level 1\ncomplete!", 76, FontStyles.Bold, TextColor);
        AddRole(titleObj, ThemeColor.Text);

        var subtitleObj = CreateUIObject("Subtitle", cardObj.transform);
        Place(subtitleObj, new Vector2(0.5f, 0.555f), new Vector2(740, 70));
        TMP_Text subtitle = AutoSize(AddText(subtitleObj, "New world: Home", 42, FontStyles.Normal, TextColor));
        AddRole(subtitleObj, ThemeColor.Text);

        // Progress toward the next wheel spin: a pip per level, coloured by LevelCompletePanel.
        var pipsObj = CreateUIObject("SpinProgress", cardObj.transform);
        Place(pipsObj, new Vector2(0.5f, 0.48f), new Vector2(400, 40));
        var pips = new Image[FortuneWheel.LevelsPerSpin];
        for (int i = 0; i < pips.Length; i++)
        {
            var pipObj = CreateUIObject($"Pip{i}", pipsObj.transform);
            Place(pipObj, new Vector2(0.5f, 0.5f), new Vector2(34, 34));
            ((RectTransform)pipObj.transform).anchoredPosition = new Vector2((i - (pips.Length - 1) / 2f) * 58f, 0);
            pips[i] = pipObj.AddComponent<Image>();
            pips[i].sprite = Circle();
            pips[i].raycastTarget = false;
        }

        nextBtn = CreateButton("NextButton", cardObj.transform, "Next Level", 48,
            new Vector2(0.5f, 0.33f), new Vector2(500, 130), AccentColor, Color.white);
        menuBtn = CreateButton("MenuButton", cardObj.transform, "Menu", 40,
            new Vector2(0.5f, 0.12f), new Vector2(500, 110), SecondaryButtonColor, TextColor);
        // In Next's place while a wheel spin is owed (LevelCompletePanel swaps them).
        spinBtn = CreateButton("SpinButton", cardObj.transform, "Spin the wheel", 48,
            new Vector2(0.5f, 0.33f), new Vector2(500, 130), AccentColor, Color.white);
        Localize(nextBtn, "next_level");
        Localize(menuBtn, "menu");
        Localize(spinBtn, "wheel_spin_reward");
        ThemeDialogButtons(nextBtn, menuBtn);
        ThemeButton(spinBtn, ThemeColor.Select, ThemeColor.SelectText);
        AutoSize(title);

        // Confetti: after the card so pieces fly in front of it
        var confettiObj = CreateUIObject("Confetti", panelObj.transform);
        StretchFull(confettiObj);
        var confetti = confettiObj.AddComponent<ConfettiBurst>();

        var panel = panelObj.AddComponent<LevelCompletePanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("card").objectReferenceValue = cardObj.GetComponent<RectTransform>();
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = subtitle;
        so.FindProperty("nextButton").objectReferenceValue = nextBtn.gameObject;
        so.FindProperty("spinButton").objectReferenceValue = spinBtn.gameObject;
        so.FindProperty("spinPipsRow").objectReferenceValue = pipsObj;
        SetArray(so.FindProperty("spinPips"), pips);
        so.FindProperty("confetti").objectReferenceValue = confetti;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    private static void BuildMenuScene(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var languages = AssetDatabase.LoadAssetAtPath<LanguageCatalog>(LanguagesPath);
        var bannerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldBannerPrefabPath).GetComponent<WorldBanner>();
        var mapNodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapNodePrefabPath).GetComponent<MapNode>();
        CreateCameraAndEventSystem();
        var (canvasObj, bgObj) = CreateCanvas("MenuCanvas");

        // Home: title, progress, a small Levels button, and the big Start button.
        // The title and progress sit on a soft card so they read on any backdrop.
        var titleCardObj = CreateUIObject("TitleCard", bgObj.transform);
        Place(titleCardObj, new Vector2(0.5f, 0.645f), new Vector2(920, 380));
        var titleCard = titleCardObj.AddComponent<Image>();
        titleCard.sprite = RoundedBox();
        titleCard.type = Image.Type.Sliced;
        titleCard.raycastTarget = false;
        AddRole(titleCardObj, ThemeColor.TileEmpty, 0.85f);

        var titleObj = CreateUIObject("Title", bgObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.68f), new Vector2(1000, 200));
        AddText(titleObj, GameName, 120, FontStyles.Bold, TextColor);
        AddRole(titleObj, ThemeColor.Text);

        var progressObj = CreateUIObject("Progress", bgObj.transform);
        Place(progressObj, new Vector2(0.5f, 0.59f), new Vector2(900, 80));
        TMP_Text progressText = AddText(progressObj, "0 of 10 levels complete", 44, FontStyles.Normal, TextColor);
        AutoSize(progressText);
        AddRole(progressObj, ThemeColor.Text);

        Button levelsBtn = CreateButton("LevelsButton", bgObj.transform, "Levels", 36,
            new Vector2(0.15f, 0.955f), new Vector2(220, 90), SecondaryButtonColor, TextColor);
        Localize(levelsBtn, "levels");
        ThemeButton(levelsBtn, ThemeColor.Button, ThemeColor.ButtonIcon);
        Button settingsBtn = CreateIconButton("SettingsButton", bgObj.transform, GearIcon(),
            new Vector2(0.33f, 0.955f), 90, Color.white, TextColor);
        settingsBtn.gameObject.AddComponent<ClickSound>();
        ThemeButton(settingsBtn, ThemeColor.Button, ThemeColor.ButtonIcon);

        Button wordsBtn = CreateIconButton("WordsButton", bgObj.transform, BookIcon(),
            new Vector2(0.445f, 0.955f), 90, Color.white, TextColor);
        wordsBtn.gameObject.AddComponent<ClickSound>();
        ThemeButton(wordsBtn, ThemeColor.Button, ThemeColor.ButtonIcon);

        TMP_Text coinText = CreateCoinPill(bgObj.transform); // same as in the game

        // Start, with the daily card and the wheel tile in a row under it (sizes in canvas
        // units from the bottom of the safe area, so the row always fits above the home indicator).
        Button startBtn = CreateButton("StartButton", bgObj.transform, "Start Level 1", 64,
            Vector2.zero, Vector2.zero, AccentColor, Color.white);
        ThemeButton(startBtn, ThemeColor.Select, ThemeColor.SelectText);
        float startBottom = DailyRowBottom + DailyRowHeight + 40f;
        SetBottomRow((RectTransform)startBtn.transform, ScreenPadding, ScreenPadding, startBottom, 180f);

        DailyCard dailyCard = CreateDailyCard(bgObj.transform, out Button dailyBtn);
        WheelButton wheelButton = CreateWheelButton(bgObj.transform, out Button wheelBtn);

        // World map: a full-screen page over the home screen, hidden until Levels is tapped
        GameObject listObj = CreatePage("WorldMapPanel", bgObj.transform, out Transform listSafe, themed: false);

        var listTitleObj = CreateUIObject("Title", listSafe);
        Place(listTitleObj, new Vector2(0.5f, 0.955f), new Vector2(500, 100));
        Localize(AddText(listTitleObj, "Worlds", 56, FontStyles.Bold, TextColor), "worlds");

        Button backBtn = CreateButton("BackButton", listSafe, "Back", 36,
            new Vector2(0.13f, 0.955f), new Vector2(200, 90), new Color(0.94f, 0.94f, 0.94f), TextColor);
        Localize(backBtn, "back");

        // Scrolling list of world banners and paths. ScrollRect moves the Content rect inside the
        // Viewport, which clips it (RectMask2D). The viewport's invisible Image catches drags that
        // start between buttons; drags on a button bubble up to the ScrollRect, since buttons only use clicks.
        var scrollObj = CreateUIObject("MapScroll", listSafe);
        var scrollRectTransform = scrollObj.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(0f, 0f);
        scrollRectTransform.anchorMax = new Vector2(1f, 0.9f);
        scrollRectTransform.offsetMin = Vector2.zero;
        scrollRectTransform.offsetMax = Vector2.zero;
        var scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;

        var viewportObj = CreateUIObject("Viewport", scrollObj.transform);
        StretchFull(viewportObj);
        viewportObj.AddComponent<Image>().color = Color.clear;
        viewportObj.AddComponent<RectMask2D>();

        // Content: pinned to the top, full width, stacked by the layout group and as tall as its
        // children (ContentSizeFitter). Banners and paths are added at runtime by WorldMap.
        var contentObj = CreateUIObject("Content", viewportObj.transform);
        var contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        var stack = contentObj.AddComponent<VerticalLayoutGroup>();
        int pad = (int)ScreenPadding;
        stack.padding = new RectOffset(pad, pad, 10, 80);
        stack.spacing = 30;
        stack.childControlWidth = true;
        stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;
        contentObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewportObj.GetComponent<RectTransform>();
        scroll.content = contentRect;

        var map = listObj.AddComponent<WorldMap>();
        var mapSo = new SerializedObject(map);
        mapSo.FindProperty("themes").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ThemeCatalog>(ThemeCatalogPath);
        mapSo.FindProperty("scroll").objectReferenceValue = scroll;
        mapSo.FindProperty("content").objectReferenceValue = contentRect;
        mapSo.FindProperty("bannerPrefab").objectReferenceValue = bannerPrefab;
        mapSo.FindProperty("nodePrefab").objectReferenceValue = mapNodePrefab;
        mapSo.ApplyModifiedPropertiesWithoutUndo();

        var menu = canvasObj.AddComponent<MenuController>();
        canvasObj.AddComponent<BackGesture>(); // edge swipe and Android Back, handled by MenuController
        var so = new SerializedObject(menu);
        so.FindProperty("languages").objectReferenceValue = languages;
        so.FindProperty("theme").objectReferenceValue = canvasObj.GetComponent<ThemeApplier>();
        so.FindProperty("settingsPanel").objectReferenceValue = CreateSettingsPanel(bgObj.transform, languages);
        so.FindProperty("progressText").objectReferenceValue = progressText;
        so.FindProperty("coinText").objectReferenceValue = coinText;
        so.FindProperty("startLabel").objectReferenceValue = startBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("levelListPanel").objectReferenceValue = listObj;
        so.FindProperty("worldMap").objectReferenceValue = map;
        so.FindProperty("wheelButton").objectReferenceValue = wheelButton;
        so.FindProperty("dailyCard").objectReferenceValue = dailyCard;
        WordsPage wordsPage = CreateWordsPage(bgObj.transform, out MeaningSheet meaningSheet);
        so.FindProperty("wordsPage").objectReferenceValue = wordsPage;
        so.FindProperty("meaningSheet").objectReferenceValue = meaningSheet;
        WheelPanel wheelPanel = CreateWheelPanel(bgObj.transform.parent); // full screen, over the pages
        so.FindProperty("wheelPanel").objectReferenceValue = wheelPanel;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(startBtn.onClick, menu.OnStartClicked);
        UnityEventTools.AddPersistentListener(levelsBtn.onClick, menu.OnLevelsClicked);
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, menu.OnSettingsClicked);
        UnityEventTools.AddPersistentListener(wordsBtn.onClick, menu.OnWordsClicked);
        UnityEventTools.AddPersistentListener(backBtn.onClick, menu.OnCloseLevelsClicked);
        UnityEventTools.AddPersistentListener(wheelBtn.onClick, menu.OnWheelClicked);
        UnityEventTools.AddPersistentListener(dailyBtn.onClick, menu.OnDailyClicked);

        wordsPage.gameObject.SetActive(false);
        meaningSheet.gameObject.SetActive(false);
        listObj.SetActive(false); // MenuController fills the map at Start even while hidden
        wheelPanel.gameObject.SetActive(false);
        PreviewFirstTheme(canvasObj);
        EditorSceneManager.SaveScene(scene, path);
    }

    // Stretches a rect across the screen (less the side insets) at a height from the bottom.
    private static void SetBottomRow(RectTransform rect, float left, float right, float bottom, float height)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
    }

    // The daily-puzzle card (from the drafts): title, date, streak chip, this week's seven days
    // and the Play button. DailyCard fills it in.
    private static DailyCard CreateDailyCard(Transform parent, out Button playBtn)
    {
        var cardObj = CreateUIObject("DailyCard", parent);
        SetBottomRow((RectTransform)cardObj.transform, ScreenPadding, ScreenPadding + WheelTileWidth + RowGap, DailyRowBottom, DailyRowHeight);
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;
        cardImg.raycastTarget = false;
        AddRole(cardObj, ThemeColor.TileEmpty, 0.92f);

        var titleObj = CreateUIObject("Title", cardObj.transform);
        SetTopRow((RectTransform)titleObj.transform, 32f, 160f, 24f, 64f);
        TMP_Text title = AutoSize(AddText(titleObj, "Daily puzzle", 40, FontStyles.Bold, TextColor));
        title.alignment = TextAlignmentOptions.Left;
        title.margin = Vector4.zero;
        Localize(title, "daily_title");
        AddRole(titleObj, ThemeColor.Text);

        var dateObj = CreateUIObject("Date", cardObj.transform);
        SetTopRow((RectTransform)dateObj.transform, 32f, 160f, 88f, 48f);
        TMP_Text date = AutoSize(AddText(dateObj, "Sat, Dec 19", 30, FontStyles.Normal, TextColor));
        date.alignment = TextAlignmentOptions.Left;
        date.margin = Vector4.zero;
        AddRole(dateObj, ThemeColor.Text, 0.75f);

        // Streak chip: a flame and the number of days, top right
        var chipObj = CreateUIObject("Streak", cardObj.transform);
        Place(chipObj, new Vector2(1f, 1f), new Vector2(124, 60));
        ((RectTransform)chipObj.transform).anchoredPosition = new Vector2(-24 - 62, -30 - 30);
        AddRole(AddPillImage(chipObj, Color.white).gameObject, ThemeColor.Background);
        var flameObj = CreateUIObject("Flame", chipObj.transform);
        Place(flameObj, new Vector2(0f, 0.5f), new Vector2(40, 40));
        ((RectTransform)flameObj.transform).anchoredPosition = new Vector2(36, 0);
        var flame = flameObj.AddComponent<Image>();
        flame.sprite = FlameIcon();
        flame.color = FlameColor;
        flame.raycastTarget = false;
        var streakObj = CreateUIObject("Count", chipObj.transform);
        StretchFull(streakObj);
        ((RectTransform)streakObj.transform).offsetMin = new Vector2(52, 0);
        TMP_Text streak = AddText(streakObj, "5", 32, FontStyles.Bold, TextColor);
        AddRole(streakObj, ThemeColor.Text);

        // The week, Monday to Sunday: a label over a disc (ring behind it for today, check on top when done)
        var weekObj = CreateUIObject("Week", cardObj.transform);
        SetTopRow((RectTransform)weekObj.transform, 24f, 24f, 150f, 150f);
        var labels = new TMP_Text[7];
        var rings = new Image[7];
        var discs = new Image[7];
        var checks = new Image[7];
        var freezes = new Image[7];
        for (int i = 0; i < 7; i++)
        {
            var dayObj = CreateUIObject($"Day{i}", weekObj.transform);
            var dayRect = (RectTransform)dayObj.transform;
            dayRect.anchorMin = new Vector2(i / 7f, 0f);
            dayRect.anchorMax = new Vector2((i + 1) / 7f, 1f);
            dayRect.offsetMin = dayRect.offsetMax = Vector2.zero;

            var labelObj = CreateUIObject("Label", dayObj.transform);
            Place(labelObj, new Vector2(0.5f, 1f), new Vector2(80, 40));
            ((RectTransform)labelObj.transform).anchoredPosition = new Vector2(0, -20);
            labels[i] = AddText(labelObj, "M", 26, FontStyles.Bold, TextColor);

            rings[i] = AddDayCircle("Ring", dayObj.transform, 76f);
            discs[i] = AddDayCircle("Disc", dayObj.transform, 62f);
            var checkObj = CreateUIObject("Check", discs[i].transform);
            Place(checkObj, new Vector2(0.5f, 0.5f), new Vector2(38, 38));
            checks[i] = checkObj.AddComponent<Image>();
            checks[i].sprite = CheckIcon();
            checks[i].raycastTarget = false;
            var freezeObj = CreateUIObject("Freeze", discs[i].transform); // a missed day the streak freeze forgave
            Place(freezeObj, new Vector2(0.5f, 0.5f), new Vector2(42, 42));
            freezes[i] = freezeObj.AddComponent<Image>();
            freezes[i].sprite = SnowflakeIcon();
            freezes[i].raycastTarget = false;
        }

        playBtn = CreateButton("PlayButton", cardObj.transform, "Play daily", 40, Vector2.zero, Vector2.zero, AccentColor, Color.white);
        SetBottomRow((RectTransform)playBtn.transform, 24f, 24f, 24f, 110f);
        ThemeButton(playBtn, ThemeColor.Select, ThemeColor.SelectText);

        var card = cardObj.AddComponent<DailyCard>();
        var so = new SerializedObject(card);
        so.FindProperty("dateText").objectReferenceValue = date;
        so.FindProperty("streakChip").objectReferenceValue = chipObj;
        so.FindProperty("streakText").objectReferenceValue = streak;
        SetArray(so.FindProperty("dayLabels"), labels);
        SetArray(so.FindProperty("dayRings"), rings);
        SetArray(so.FindProperty("dayDiscs"), discs);
        SetArray(so.FindProperty("dayChecks"), checks);
        SetArray(so.FindProperty("dayFreezes"), freezes);
        so.FindProperty("playButton").objectReferenceValue = playBtn;
        so.FindProperty("playLabel").objectReferenceValue = playBtn.GetComponentInChildren<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return card;
    }

    // A week-strip circle, centred low in its day column.
    private static Image AddDayCircle(string name, Transform day, float size)
    {
        var obj = CreateUIObject(name, day);
        Place(obj, new Vector2(0.5f, 0f), new Vector2(size, size));
        ((RectTransform)obj.transform).anchoredPosition = new Vector2(0, 48);
        var img = obj.AddComponent<Image>();
        img.sprite = Circle();
        img.raycastTarget = false;
        return img;
    }

    // Stretches a rect across its parent (less the side insets) at a distance from the top.
    private static void SetTopRow(RectTransform rect, float left, float right, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // The wheel tile beside the daily card: the wheel icon over a caption (Free spin, the
    // countdown, or the level that opens it), a badge for waiting spins and a lock.
    private static WheelButton CreateWheelButton(Transform parent, out Button button)
    {
        var tileObj = CreateUIObject("WheelTile", parent);
        Place(tileObj, new Vector2(1f, 0f), new Vector2(WheelTileWidth, DailyRowHeight));
        // Centre pivot, so WheelButton's pulse grows from the middle.
        ((RectTransform)tileObj.transform).anchoredPosition = new Vector2(-ScreenPadding - WheelTileWidth / 2f, DailyRowBottom + DailyRowHeight / 2f);
        var tileImg = tileObj.AddComponent<Image>();
        tileImg.sprite = RoundedBox();
        tileImg.type = Image.Type.Sliced;
        AddRole(tileObj, ThemeColor.TileEmpty, 0.92f);
        button = tileObj.AddComponent<Button>();
        tileObj.AddComponent<ClickSound>();

        var iconObj = CreateUIObject("Icon", tileObj.transform);
        Place(iconObj, new Vector2(0.5f, 0.6f), new Vector2(150, 150));
        var icon = iconObj.AddComponent<Image>();
        icon.sprite = WheelIcon();
        icon.raycastTarget = false;
        AddRole(iconObj, ThemeColor.Select);

        GameObject badge = CreateBadge(tileObj.transform, out TMP_Text badgeText);

        var lockObj = CreateUIObject("Lock", tileObj.transform);
        Place(lockObj, new Vector2(0.5f, 0.6f), new Vector2(64, 64));
        ((RectTransform)lockObj.transform).anchoredPosition = new Vector2(55, -55);
        var lockDisc = lockObj.AddComponent<Image>();
        lockDisc.sprite = Circle();
        lockDisc.raycastTarget = false;
        AddRole(lockObj, ThemeColor.Text);
        var lockIconObj = CreateUIObject("LockIcon", lockObj.transform);
        Place(lockIconObj, new Vector2(0.5f, 0.5f), new Vector2(40, 40));
        var lockImg = lockIconObj.AddComponent<Image>();
        lockImg.sprite = LockIcon();
        lockImg.raycastTarget = false;
        AddRole(lockIconObj, ThemeColor.TileEmpty);

        var captionObj = CreateUIObject("Caption", tileObj.transform);
        SetBottomRow((RectTransform)captionObj.transform, 12f, 12f, 24f, 110f);
        TMP_Text caption = AutoSize(AddText(captionObj, "Free spin", 36, FontStyles.Bold, TextColor));
        AddRole(captionObj, ThemeColor.Text);

        var wheelButton = tileObj.AddComponent<WheelButton>();
        var so = new SerializedObject(wheelButton);
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("lockIcon").objectReferenceValue = lockObj;
        so.FindProperty("badge").objectReferenceValue = badge;
        so.FindProperty("badgeText").objectReferenceValue = badgeText;
        so.FindProperty("caption").objectReferenceValue = caption;
        so.ApplyModifiedPropertiesWithoutUndo();
        return wheelButton;
    }

    // The fortune-wheel card (both scenes): a dimmer, then a card with the title, the wheel
    // under a pointer, the prize line, Spin/Collect and an Odds link that opens the odds list.
    // WheelPanel makes the slices at runtime from the table it shows. Starts active; hide it.
    private static WheelPanel CreateWheelPanel(Transform parent)
    {
        var panelObj = CreateUIObject("WheelPanel", parent);
        StretchFull(panelObj);
        var group = panelObj.AddComponent<CanvasGroup>();

        var dimObj = CreateUIObject("Dimmer", panelObj.transform); // the card's sibling, so card taps don't reach it
        StretchFull(dimObj);
        dimObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var dimBtn = dimObj.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;

        var cardObj = CreateUIObject("Card", panelObj.transform);
        Place(cardObj, new Vector2(0.5f, 0.5f), new Vector2(920, 1560));
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;
        AddRole(cardObj, ThemeColor.TileEmpty);

        var titleObj = CreateUIObject("Title", cardObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.945f), new Vector2(820, 90));
        TMP_Text title = AutoSize(AddText(titleObj, "Daily wheel", 56, FontStyles.Bold, TextColor));
        AddRole(titleObj, ThemeColor.Text);

        var subtitleObj = CreateUIObject("Subtitle", cardObj.transform);
        Place(subtitleObj, new Vector2(0.5f, 0.895f), new Vector2(860, 60));
        TMP_Text subtitle = AutoSize(AddText(subtitleObj, "", 34, FontStyles.Normal, TextColor));
        AddRole(subtitleObj, ThemeColor.Text, 0.75f);

        // The wheel: a rim, the turning disc (slices added at runtime), a hub and the pointer on top.
        var wheelAnchor = new Vector2(0.5f, 0.54f);
        var rimObj = CreateUIObject("Rim", cardObj.transform);
        Place(rimObj, wheelAnchor, new Vector2(820, 820));
        var rimImg = rimObj.AddComponent<Image>();
        rimImg.sprite = Circle();
        rimImg.raycastTarget = false;
        AddRole(rimObj, ThemeColor.Select);

        var wheelObj = CreateUIObject("Wheel", cardObj.transform);
        Place(wheelObj, wheelAnchor, new Vector2(780, 780));

        var hubObj = CreateUIObject("Hub", cardObj.transform);
        Place(hubObj, wheelAnchor, new Vector2(150, 150));
        var hubImg = hubObj.AddComponent<Image>();
        hubImg.sprite = Circle();
        hubImg.raycastTarget = false;
        AddRole(hubObj, ThemeColor.Select);
        var hubStarObj = CreateUIObject("Star", hubObj.transform);
        Place(hubStarObj, new Vector2(0.5f, 0.5f), new Vector2(84, 84));
        var hubStar = hubStarObj.AddComponent<Image>();
        hubStar.sprite = StarIcon();
        hubStar.raycastTarget = false;
        AddRole(hubStarObj, ThemeColor.SelectText);

        // Pointer: pivot at its top so it flicks from there; a dark triangle with a light inside.
        var pointerObj = CreateUIObject("Pointer", cardObj.transform);
        Place(pointerObj, wheelAnchor, new Vector2(96, 110));
        var pointerRect = (RectTransform)pointerObj.transform;
        pointerRect.pivot = new Vector2(0.5f, 1f);
        pointerRect.anchoredPosition = new Vector2(0, 450);
        var pointerImg = pointerObj.AddComponent<Image>();
        pointerImg.sprite = PointerIcon();
        pointerImg.raycastTarget = false;
        AddRole(pointerObj, ThemeColor.Text);
        var pointerInnerObj = CreateUIObject("Inner", pointerObj.transform);
        Place(pointerInnerObj, new Vector2(0.5f, 1f), new Vector2(56, 64));
        ((RectTransform)pointerInnerObj.transform).anchoredPosition = new Vector2(0, -40);
        var pointerInner = pointerInnerObj.AddComponent<Image>();
        pointerInner.sprite = PointerIcon();
        pointerInner.raycastTarget = false;
        AddRole(pointerInnerObj, ThemeColor.TileEmpty);

        var resultObj = CreateUIObject("Result", cardObj.transform);
        Place(resultObj, new Vector2(0.5f, 0.235f), new Vector2(860, 90));
        TMP_Text result = AutoSize(AddText(resultObj, "", 56, FontStyles.Bold, TextColor));
        AddRole(resultObj, ThemeColor.Text);

        Button mainBtn = CreateButton("MainButton", cardObj.transform, "Spin", 56,
            new Vector2(0.5f, 0.13f), new Vector2(560, 140), AccentColor, Color.white);
        ThemeDialogButtons(mainBtn);

        Button oddsBtn = CreateButton("OddsButton", cardObj.transform, "Odds", 36,
            new Vector2(0.5f, 0.045f), new Vector2(360, 70), Color.clear, TextColor);
        Localize(oddsBtn, "wheel_odds");
        AddRole(oddsBtn.transform.Find("Text").gameObject, ThemeColor.Text, 0.75f);
        oddsBtn.GetComponentInChildren<TMP_Text>().fontStyle = FontStyles.Underline;

        // The odds list covers the wheel; tapping it closes it again.
        var oddsObj = CreateUIObject("Odds", cardObj.transform);
        Place(oddsObj, wheelAnchor, new Vector2(820, 820));
        var oddsImg = oddsObj.AddComponent<Image>();
        oddsImg.sprite = RoundedBox();
        oddsImg.type = Image.Type.Sliced;
        AddRole(oddsObj, ThemeColor.Background);
        var oddsPanelBtn = oddsObj.AddComponent<Button>();
        oddsPanelBtn.transition = Selectable.Transition.None;
        var oddsTitleObj = CreateUIObject("Title", oddsObj.transform);
        Place(oddsTitleObj, new Vector2(0.5f, 0.9f), new Vector2(700, 80));
        Localize(AutoSize(AddText(oddsTitleObj, "Odds", 48, FontStyles.Bold, TextColor)), "wheel_odds");
        AddRole(oddsTitleObj, ThemeColor.Text);
        var oddsTextObj = CreateUIObject("List", oddsObj.transform);
        var oddsTextRect = (RectTransform)oddsTextObj.transform;
        oddsTextRect.anchorMin = new Vector2(0.1f, 0.06f);
        oddsTextRect.anchorMax = new Vector2(0.9f, 0.8f);
        oddsTextRect.offsetMin = oddsTextRect.offsetMax = Vector2.zero;
        TMP_Text oddsText = AddText(oddsTextObj, "", 40, FontStyles.Normal, TextColor);
        oddsText.alignment = TextAlignmentOptions.TopLeft;
        oddsText.lineSpacing = 24;
        AutoSize(oddsText);
        AddRole(oddsTextObj, ThemeColor.Text);

        // Confetti: after the card so pieces fly in front of it
        var confettiObj = CreateUIObject("Confetti", panelObj.transform);
        StretchFull(confettiObj);
        var confetti = confettiObj.AddComponent<ConfettiBurst>();

        var panel = panelObj.AddComponent<WheelPanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("card").objectReferenceValue = cardObj.transform;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = subtitle;
        so.FindProperty("wheel").objectReferenceValue = wheelObj.transform;
        so.FindProperty("pointer").objectReferenceValue = pointerRect;
        so.FindProperty("resultText").objectReferenceValue = result;
        so.FindProperty("mainButton").objectReferenceValue = mainBtn;
        so.FindProperty("mainLabel").objectReferenceValue = mainBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("oddsButton").objectReferenceValue = oddsBtn.gameObject;
        so.FindProperty("oddsPanel").objectReferenceValue = oddsObj;
        so.FindProperty("oddsText").objectReferenceValue = oddsText;
        so.FindProperty("confetti").objectReferenceValue = confetti;
        so.FindProperty("sliceSprite").objectReferenceValue = Circle();
        so.FindProperty("coinIcon").objectReferenceValue = CoinIcon();
        so.FindProperty("hintIcon").objectReferenceValue = BulbIcon();
        so.FindProperty("pickIcon").objectReferenceValue = PickIcon();
        so.FindProperty("dailyTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WheelTable>($"{WheelFolder}/DailyWheel.asset");
        so.FindProperty("levelTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WheelTable>($"{WheelFolder}/LevelWheel.asset");
        so.FindProperty("worldTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WheelTable>($"{WheelFolder}/WorldWheel.asset");
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(dimBtn.onClick, panel.OnDimmerClicked);
        UnityEventTools.AddPersistentListener(mainBtn.onClick, panel.OnMainClicked);
        UnityEventTools.AddPersistentListener(oddsBtn.onClick, panel.OnOddsClicked);
        UnityEventTools.AddPersistentListener(oddsPanelBtn.onClick, panel.OnOddsClicked);
        return panel;
    }

    /// <summary>
    /// Full-page settings over the home screen (in the safe area), plus its reset
    /// confirmation (in the full-screen background, so the dimmer covers everything).
    /// Starts hidden; returns the page.
    /// </summary>
    private static GameObject CreateSettingsPanel(Transform safeArea, LanguageCatalog languages)
    {
        GameObject pageObj = CreatePage("SettingsPanel", safeArea, out Transform page);

        var titleObj = CreateUIObject("Title", page);
        Place(titleObj, new Vector2(0.5f, 0.955f), new Vector2(560, 100));
        Localize(AutoSize(AddText(titleObj, "Settings", 56, FontStyles.Bold, TextColor)), "settings");
        AddRole(titleObj, ThemeColor.Text);
        Button backBtn = CreateButton("BackButton", page, "Back", 36,
            new Vector2(0.13f, 0.955f), new Vector2(200, 90), SecondaryButtonColor, TextColor);
        Localize(backBtn, "back");
        ThemeButton(backBtn, ThemeColor.Button, ThemeColor.ButtonIcon);

        // Rows: labels with values are set by SettingsPanel; Reset is a fixed label
        Button soundBtn = CreateButton("SoundRow", page, "Sound: On", 44,
            new Vector2(0.5f, 0.80f), new Vector2(820, 130), Color.white, TextColor);
        Button vibrationBtn = CreateButton("VibrationRow", page, "Vibration: On", 44,
            new Vector2(0.5f, 0.71f), new Vector2(820, 130), Color.white, TextColor);
        Button languageBtn = CreateButton("LanguageRow", page, "Language: English", 44,
            new Vector2(0.5f, 0.62f), new Vector2(820, 130), Color.white, TextColor);
        Button sourcesBtn = CreateButton("WordSourcesRow", page, "Where the words come from", 44,
            new Vector2(0.5f, 0.53f), new Vector2(820, 130), Color.white, TextColor);
        Localize(sourcesBtn, "word_sources");
        Button resetBtn = CreateButton("ResetRow", page, "Reset progress", 44,
            new Vector2(0.5f, 0.44f), new Vector2(820, 130), new Color(0.99f, 0.89f, 0.87f), new Color(0.72f, 0.2f, 0.15f));
        Localize(resetBtn, "reset_progress"); // stays red in every world
        foreach (Button row in new[] { soundBtn, vibrationBtn, languageBtn, sourcesBtn })
            ThemeButton(row, ThemeColor.Button, ThemeColor.ButtonIcon);

        var creditsTitleObj = CreateUIObject("CreditsTitle", page);
        Place(creditsTitleObj, new Vector2(0.5f, 0.31f), new Vector2(820, 70));
        Localize(AddText(creditsTitleObj, "Credits", 40, FontStyles.Bold, TextColor), "credits");
        AddRole(creditsTitleObj, ThemeColor.Text);
        var creditsObj = CreateUIObject("Credits", page);
        Place(creditsObj, new Vector2(0.5f, 0.205f), new Vector2(960, 200));
        AutoSize(AddText(creditsObj, CreditsText, 30, FontStyles.Normal, MutedTextColor));
        AddRole(creditsObj, ThemeColor.Text, 0.7f);

        var versionObj = CreateUIObject("Version", page);
        Place(versionObj, new Vector2(0.5f, 0.05f), new Vector2(600, 60));
        TMP_Text versionText = AddText(versionObj, "Version 1.0", 28, FontStyles.Normal, MutedTextColor);
        AutoSize(versionText);
        AddRole(versionObj, ThemeColor.Text, 0.7f);
        // Tapping it TestMode.TapsToToggle times switches test mode (see TestMode); no visual change on tap.
        versionText.raycastTarget = true;
        var versionBtn = versionObj.AddComponent<Button>();
        versionBtn.transition = Selectable.Transition.None;

        // Reset confirmation: full-screen dimmer with a card
        var dialogObj = CreateUIObject("ResetDialog", safeArea.parent);
        StretchFull(dialogObj);
        dialogObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f); // also blocks taps behind it
        var cardObj = CreateUIObject("Card", dialogObj.transform);
        Place(cardObj, new Vector2(0.5f, 0.5f), new Vector2(860, 560));
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;
        AddRole(cardObj, ThemeColor.TileEmpty);
        var questionObj = CreateUIObject("Question", cardObj.transform);
        var questionRect = questionObj.GetComponent<RectTransform>();
        questionRect.anchorMin = new Vector2(0f, 0.52f);
        questionRect.anchorMax = new Vector2(1f, 1f);
        questionRect.offsetMin = new Vector2(40, 0);
        questionRect.offsetMax = new Vector2(-40, -30);
        Localize(AutoSize(AddText(questionObj, "Erase all levels and coins?", 44, FontStyles.Bold, TextColor)), "reset_question");
        AddRole(questionObj, ThemeColor.Text);
        Button eraseBtn = CreateButton("EraseButton", cardObj.transform, "Erase", 44,
            new Vector2(0.5f, 0.36f), new Vector2(560, 120), new Color(0.86f, 0.3f, 0.25f), Color.white);
        Localize(eraseBtn, "reset_confirm");
        Button cancelBtn = CreateButton("CancelButton", cardObj.transform, "Cancel", 40,
            new Vector2(0.5f, 0.14f), new Vector2(560, 100), SecondaryButtonColor, TextColor);
        Localize(cancelBtn, "cancel");
        ThemeButton(cancelBtn, ThemeColor.Background, ThemeColor.Text); // Erase stays red

        GameObject sourcesDialog = CreateWordSourcesDialog(safeArea.parent, out Button sourcesDimBtn, out Button sourcesCloseBtn);

        var settings = pageObj.AddComponent<SettingsPanel>();
        var so = new SerializedObject(settings);
        so.FindProperty("languages").objectReferenceValue = languages;
        so.FindProperty("soundLabel").objectReferenceValue = soundBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("vibrationLabel").objectReferenceValue = vibrationBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("languageLabel").objectReferenceValue = languageBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("versionText").objectReferenceValue = versionText;
        so.FindProperty("confirmDialog").objectReferenceValue = dialogObj;
        so.FindProperty("wordSourcesDialog").objectReferenceValue = sourcesDialog;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(backBtn.onClick, settings.OnCloseClicked);
        UnityEventTools.AddPersistentListener(soundBtn.onClick, settings.OnSoundClicked);
        UnityEventTools.AddPersistentListener(vibrationBtn.onClick, settings.OnVibrationClicked);
        UnityEventTools.AddPersistentListener(languageBtn.onClick, settings.OnLanguageClicked);
        UnityEventTools.AddPersistentListener(versionBtn.onClick, settings.OnVersionClicked);
        UnityEventTools.AddPersistentListener(resetBtn.onClick, settings.OnResetClicked);
        UnityEventTools.AddPersistentListener(eraseBtn.onClick, settings.OnResetConfirmed);
        UnityEventTools.AddPersistentListener(cancelBtn.onClick, settings.OnResetCancelled);
        UnityEventTools.AddPersistentListener(sourcesBtn.onClick, settings.OnWordSourcesClicked);
        UnityEventTools.AddPersistentListener(sourcesDimBtn.onClick, settings.OnWordSourcesClosed);
        UnityEventTools.AddPersistentListener(sourcesCloseBtn.onClick, settings.OnWordSourcesClosed);

        dialogObj.SetActive(false);
        sourcesDialog.SetActive(false);
        pageObj.SetActive(false); // MenuController shows it (Settings button, or after a language change)
        return pageObj;
    }

    // "Where the words come from": a card listing the word-list sources, over a dimmer
    // (tap it or Close to dismiss).
    private static GameObject CreateWordSourcesDialog(Transform parent, out Button dimBtn, out Button closeBtn)
    {
        var dialogObj = CreateUIObject("WordSourcesDialog", parent);
        StretchFull(dialogObj);

        // The dimmer is the card's sibling, not its parent, so taps on the card don't bubble up to it.
        var dimObj = CreateUIObject("Dimmer", dialogObj.transform);
        StretchFull(dimObj);
        dimObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        dimBtn = dimObj.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;

        var cardObj = CreateUIObject("Card", dialogObj.transform);
        Place(cardObj, new Vector2(0.5f, 0.5f), new Vector2(940, 1300));
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;
        AddRole(cardObj, ThemeColor.TileEmpty);

        var titleObj = CreateUIObject("Title", cardObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.9f), new Vector2(800, 110));
        Localize(AutoSize(AddText(titleObj, "Where the words come from", 46, FontStyles.Bold, TextColor)), "word_sources");
        AddRole(titleObj, ThemeColor.Text);

        var bodyObj = CreateUIObject("Sources", cardObj.transform);
        var bodyRect = bodyObj.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0.2f);
        bodyRect.anchorMax = new Vector2(1f, 0.82f);
        bodyRect.offsetMin = new Vector2(50, 0);
        bodyRect.offsetMax = new Vector2(-50, 0);
        AutoSize(AddText(bodyObj, WordSourcesText, 34, FontStyles.Normal, TextColor));
        AddRole(bodyObj, ThemeColor.Text, 0.8f);

        closeBtn = CreateButton("CloseButton", cardObj.transform, "Close", 44,
            new Vector2(0.5f, 0.09f), new Vector2(500, 110), AccentColor, Color.white);
        Localize(closeBtn, "close");
        ThemeDialogButtons(closeBtn);
        return dialogObj;
    }

    // My words: a full-screen page listing every word found, and the meaning sheet over it.
    private static WordsPage CreateWordsPage(Transform menuSafeArea, out MeaningSheet meaningSheet)
    {
        GameObject pageObj = CreatePage("WordsPage", menuSafeArea, out Transform page);

        var titleObj = CreateUIObject("Title", page);
        Place(titleObj, new Vector2(0.5f, 0.955f), new Vector2(560, 100));
        Localize(AutoSize(AddText(titleObj, "My words", 56, FontStyles.Bold, TextColor)), "my_words");
        AddRole(titleObj, ThemeColor.Text);
        Button backBtn = CreateButton("BackButton", page, "Back", 36,
            new Vector2(0.13f, 0.955f), new Vector2(200, 90), SecondaryButtonColor, TextColor);
        Localize(backBtn, "back");
        ThemeButton(backBtn, ThemeColor.Button, ThemeColor.ButtonIcon);

        var countObj = CreateUIObject("Count", page);
        Place(countObj, new Vector2(0.5f, 0.9f), new Vector2(900, 60));
        TMP_Text countText = AutoSize(AddText(countObj, "Words found: 0", 36, FontStyles.Normal, MutedTextColor));
        AddRole(countObj, ThemeColor.Text, 0.8f);

        var emptyObj = CreateUIObject("Empty", page);
        Place(emptyObj, new Vector2(0.5f, 0.55f), new Vector2(800, 200));
        Localize(AutoSize(AddText(emptyObj, "Words you find will be collected here", 44, FontStyles.Normal, MutedTextColor)), "words_empty");
        AddRole(emptyObj, ThemeColor.Text, 0.8f);

        var scrollObj = CreateUIObject("WordScroll", page);
        var scrollRect = scrollObj.GetComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = new Vector2(1f, 0.875f);
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = Vector2.zero;
        var scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        var viewportObj = CreateUIObject("Viewport", scrollObj.transform);
        StretchFull(viewportObj);
        viewportObj.AddComponent<Image>().color = Color.clear; // catches drags that start between rows
        viewportObj.AddComponent<RectMask2D>();
        // WordsPage sets the height and places the rows, so there's no layout group.
        var contentObj = CreateUIObject("Content", viewportObj.transform);
        SetTopRow(contentObj.GetComponent<RectTransform>(), ScreenPadding, ScreenPadding, 0f, 0f);
        scroll.viewport = viewportObj.GetComponent<RectTransform>();
        scroll.content = contentObj.GetComponent<RectTransform>();

        WordRow row = CreateWordRow(contentObj.transform, ThemeColor.TileEmpty, coins: false); // WordsPage copies it

        meaningSheet = CreateMeaningSheet(menuSafeArea.parent);

        var words = pageObj.AddComponent<WordsPage>();
        var so = new SerializedObject(words);
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.FindProperty("content").objectReferenceValue = scroll.content;
        so.FindProperty("rowTemplate").objectReferenceValue = row;
        so.FindProperty("countText").objectReferenceValue = countText;
        so.FindProperty("emptyText").objectReferenceValue = emptyObj;
        so.FindProperty("meaningSheet").objectReferenceValue = meaningSheet;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(backBtn.onClick, words.Hide);
        return words;
    }

    // The row word lists copy: the word above one line of its meaning, and the coins it earned
    // on the right if asked for. Inactive.
    private static WordRow CreateWordRow(Transform parent, ThemeColor background, bool coins)
    {
        Button rowBtn = CreateButton("RowTemplate", parent, "WORD", 44, Vector2.zero, Vector2.zero, Color.white, TextColor);
        SetTopRow((RectTransform)rowBtn.transform, 0f, 0f, 0f, WordRowHeight);
        ThemeButton(rowBtn, background, ThemeColor.Text);
        TMP_Text word = rowBtn.GetComponentInChildren<TMP_Text>();
        SetRowLine(word, 0.5f, 1f, new Vector2(0, -12));
        var meaningObj = CreateUIObject("Meaning", rowBtn.transform);
        TMP_Text meaning = AddText(meaningObj, "", 32, FontStyles.Normal, MutedTextColor);
        SetRowLine(meaning, 0f, 0.5f, new Vector2(12, 0));
        AddRole(meaningObj, ThemeColor.Text, 0.75f);

        var row = rowBtn.gameObject.AddComponent<WordRow>();
        var so = new SerializedObject(row);
        so.FindProperty("wordText").objectReferenceValue = word;
        so.FindProperty("meaningText").objectReferenceValue = meaning;
        so.FindProperty("button").objectReferenceValue = rowBtn;
        if (coins)
        {
            var coinsObj = CreateUIObject("Coins", rowBtn.transform);
            TMP_Text coinsText = AddText(coinsObj, "+5", 44, FontStyles.Bold, StarColor);
            SetRowLine(coinsText, 0f, 1f, Vector2.zero);
            coinsText.alignment = TextAlignmentOptions.Right;
            const float coinsWidth = 120f; // kept clear of the word and its meaning
            word.rectTransform.offsetMax += new Vector2(-coinsWidth, 0f);
            meaning.rectTransform.offsetMax += new Vector2(-coinsWidth, 0f);
            so.FindProperty("coinsText").objectReferenceValue = coinsText;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        rowBtn.gameObject.SetActive(false);
        return row;
    }

    // A left-aligned single line filling part of a row's height; text that doesn't fit ends in "…".
    // yOffsets: extra space below and (negative) above.
    private static void SetRowLine(TMP_Text text, float bottom, float top, Vector2 yOffsets)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, bottom);
        rect.anchorMax = new Vector2(1f, top);
        rect.offsetMin = new Vector2(36, yOffsets.x);
        rect.offsetMax = new Vector2(-36, yOffsets.y);
        text.enableAutoSizing = false;
        text.margin = Vector4.zero; // AutoSize's side margins would indent it
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
    }

    // The word-meaning sheet: a dimmer (tap to close) and a sheet that slides up from the bottom.
    private static MeaningSheet CreateMeaningSheet(Transform parent)
    {
        var panelObj = CreateUIObject("MeaningSheet", parent);
        StretchFull(panelObj);
        var group = panelObj.AddComponent<CanvasGroup>();

        var dimObj = CreateUIObject("Dimmer", panelObj.transform);
        StretchFull(dimObj);
        dimObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        var dimBtn = dimObj.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;

        var sheetObj = CreateUIObject("Sheet", panelObj.transform);
        var sheetRect = sheetObj.GetComponent<RectTransform>();
        SetBottomRow(sheetRect, 0f, 0f, 0f, 700f);
        var sheetImg = sheetObj.AddComponent<Image>();
        sheetImg.sprite = RoundedBox();
        sheetImg.type = Image.Type.Sliced;
        AddRole(sheetObj, ThemeColor.TileEmpty);

        var handleObj = CreateUIObject("Handle", sheetObj.transform);
        Place(handleObj, new Vector2(0.5f, 1f), new Vector2(150, 14));
        ((RectTransform)handleObj.transform).anchoredPosition = new Vector2(0, -36);
        AddPillImage(handleObj, new Color(0.82f, 0.82f, 0.82f));
        AddRole(handleObj, ThemeColor.Text, 0.25f);

        var wordObj = CreateUIObject("Word", sheetObj.transform);
        SetTopRow(wordObj.GetComponent<RectTransform>(), 80f, 80f, 70f, 90f);
        TMP_Text wordText = AutoSize(AddText(wordObj, "STONE", 68, FontStyles.Bold, TextColor));
        AddRole(wordObj, ThemeColor.Text);
        var detailObj = CreateUIObject("Detail", sheetObj.transform);
        SetTopRow(detailObj.GetComponent<RectTransform>(), 80f, 80f, 165f, 50f);
        TMP_Text detailText = AutoSize(AddText(detailObj, "noun", 34, FontStyles.Normal, MutedTextColor));
        AddRole(detailObj, ThemeColor.Text, 0.7f);
        var definitionObj = CreateUIObject("Definition", sheetObj.transform);
        SetTopRow(definitionObj.GetComponent<RectTransform>(), 80f, 80f, 235f, 230f);
        TMP_Text definitionText = AutoSize(AddText(definitionObj, "A small piece of rock", 44, FontStyles.Normal, TextColor));
        AddRole(definitionObj, ThemeColor.Text);

        Button closeBtn = CreateButton("CloseButton", sheetObj.transform, "Close", 44,
            new Vector2(0.5f, 0.21f), new Vector2(820, 120), AccentColor, Color.white);
        Localize(closeBtn, "close");
        ThemeDialogButtons(closeBtn);

        var meaning = panelObj.AddComponent<MeaningSheet>();
        var so = new SerializedObject(meaning);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("sheet").objectReferenceValue = sheetRect;
        so.FindProperty("wordText").objectReferenceValue = wordText;
        so.FindProperty("detailText").objectReferenceValue = detailText;
        so.FindProperty("definitionText").objectReferenceValue = definitionText;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(dimBtn.onClick, meaning.Hide);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, meaning.Hide);
        return meaning;
    }

    // A full-screen page over the menu (opaque, blocking taps to what's behind) in the full-screen
    // background, so it covers the notch area too; its content goes in the returned safe area.
    // themed = false keeps it white, e.g. the world map, where each banner has its own world's colours.
    private static GameObject CreatePage(string name, Transform menuSafeArea, out Transform safeArea, bool themed = true)
    {
        var pageObj = CreateUIObject(name, menuSafeArea.parent);
        StretchFull(pageObj);
        pageObj.AddComponent<Image>().color = themed ? BackgroundColor : Color.white;
        if (themed) AddRole(pageObj, ThemeColor.Background);
        var safeObj = CreateUIObject("SafeArea", pageObj.transform);
        StretchFull(safeObj);
        safeObj.AddComponent<SafeArea>();
        safeArea = safeObj.transform;
        return pageObj;
    }

    private static void CreateCameraAndEventSystem()
    {
        // The AudioListener is the scene's "ears": without one, no sound plays.
        var camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camObj.tag = "MainCamera";
        var cam = camObj.GetComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BackgroundColor;

        // Routes touch and mouse input from the Input System to the UI.
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // Every scene has one, so sound works whichever scene Play starts from; the first
        // one survives scene loads and later copies remove themselves.
        var audio = new GameObject("AudioManager").AddComponent<AudioManager>();
        var so = new SerializedObject(audio);
        so.FindProperty("library").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryPath);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Returns the canvas and the SafeArea rect inside its full-screen background: UI goes in
    // the safe area; things that must cover the whole screen go in its parent.
    private static (GameObject canvas, GameObject background) CreateCanvas(string name)
    {
        var canvasObj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var bgObj = CreateUIObject("Background", canvasObj.transform);
        StretchFull(bgObj);
        bgObj.AddComponent<Image>().color = BackgroundColor;
        AddRole(bgObj, ThemeColor.Background);

        // The world's backdrop, scaled to cover the whole screen (the overflow is cropped),
        // and a black layer over it so the UI stands out. ThemeApplier fills both in.
        var backdropObj = CreateUIObject("Backdrop", bgObj.transform);
        backdropObj.AddComponent<Image>().raycastTarget = false;
        var fit = backdropObj.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1440f / 3120f;
        var dimObj = CreateUIObject("Dim", bgObj.transform);
        StretchFull(dimObj);
        var dim = dimObj.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.15f);
        dim.raycastTarget = false;

        var safeObj = CreateUIObject("SafeArea", bgObj.transform);
        StretchFull(safeObj);
        safeObj.AddComponent<SafeArea>();

        var theme = canvasObj.AddComponent<ThemeApplier>();
        var so = new SerializedObject(theme);
        so.FindProperty("themes").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ThemeCatalog>(ThemeCatalogPath);
        so.FindProperty("backdrop").objectReferenceValue = backdropObj.GetComponent<Image>();
        so.FindProperty("backdropFit").objectReferenceValue = fit;
        so.FindProperty("dim").objectReferenceValue = dim;
        so.ApplyModifiedPropertiesWithoutUndo();
        return (canvasObj, safeObj);
    }

    // ---------- Prefabs ----------

    private static RectTransform CreateNodePrefab()
    {
        var node = new GameObject("LetterNode", typeof(RectTransform), typeof(Image));
        ((RectTransform)node.transform).sizeDelta = new Vector2(140, 140);
        node.GetComponent<Image>().sprite = Circle();

        var letObj = CreateUIObject("Letter", node.transform);
        StretchFull(letObj);
        AddText(letObj, "A", 80, FontStyles.Bold, TextColor);

        var prefab = PrefabUtility.SaveAsPrefabAsset(node, NodePrefabPath);
        Object.DestroyImmediate(node);
        return (RectTransform)prefab.transform;
    }

    private static RectTransform CreateBoxPrefab()
    {
        // The box's own Image is the tile's border (and catches taps); "Fill" sits inset inside it.
        var box = new GameObject("LetterBox", typeof(RectTransform), typeof(Image));
        ((RectTransform)box.transform).sizeDelta = new Vector2(130, 130);
        var img = box.GetComponent<Image>();
        img.sprite = RoundedBox();
        img.type = Image.Type.Sliced; // corners keep their shape at any box size

        var fillObj = CreateUIObject("Fill", box.transform);
        StretchFull(fillObj);
        var fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.offsetMin = new Vector2(4, 4);
        fillRect.offsetMax = new Vector2(-4, -4);
        var fill = fillObj.AddComponent<Image>();
        fill.sprite = RoundedBox();
        fill.type = Image.Type.Sliced;
        fill.raycastTarget = false;

        var letObj = CreateUIObject("Letter", box.transform);
        StretchFull(letObj);
        AddText(letObj, "A", 78, FontStyles.Bold, TextColor); // WordBoard rescales this to fit the actual box size

        var prefab = PrefabUtility.SaveAsPrefabAsset(box, BoxPrefabPath);
        Object.DestroyImmediate(box);
        return (RectTransform)prefab.transform;
    }

    // A world's banner on the map: background, the world's photo, name and subtitle on the
    // left, the progress chip (or a lock) on the right. WorldBanner fills it in per world.
    private static void CreateWorldBannerPrefab()
    {
        var obj = new GameObject("WorldBanner", typeof(RectTransform), typeof(Image), typeof(Button));
        ((RectTransform)obj.transform).sizeDelta = BannerSize;
        var background = obj.GetComponent<Image>();
        background.sprite = RoundedBox();
        background.type = Image.Type.Sliced;
        obj.AddComponent<RectMask2D>(); // clips the photo when the banner is narrower
        obj.AddComponent<LayoutElement>().preferredHeight = BannerSize.y;
        var button = obj.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.disabledColor = Color.white; // locked worlds keep their own colours
        button.colors = colors;
        obj.AddComponent<ClickSound>();

        // Fixed size against the right edge, so it isn't stretched on wider or narrower screens
        // (its left side is transparent).
        var photoObj = CreateUIObject("Photo", obj.transform);
        var photoRect = photoObj.GetComponent<RectTransform>();
        photoRect.anchorMin = photoRect.anchorMax = photoRect.pivot = new Vector2(1f, 0.5f);
        photoRect.sizeDelta = BannerSize;
        var photo = photoObj.AddComponent<Image>();
        photo.raycastTarget = false;

        TMP_Text title = AddBannerText(obj.transform, "Title", new Vector2(0f, 0.5f), new Vector2(0.66f, 1f), 56, FontStyles.Bold);
        title.rectTransform.offsetMax = new Vector2(0, -45);
        TMP_Text subtitle = AddBannerText(obj.transform, "Subtitle", new Vector2(0f, 0f), new Vector2(0.66f, 0.5f), 38, FontStyles.Normal);
        subtitle.rectTransform.offsetMin = new Vector2(50, 45);

        var chipObj = CreateUIObject("Chip", obj.transform);
        Place(chipObj, new Vector2(1f, 0.5f), new Vector2(210, 84));
        ((RectTransform)chipObj.transform).anchoredPosition = new Vector2(-50 - 105, 0);
        Image chip = AddPillImage(chipObj, Color.white);
        var checkObj = CreateUIObject("Check", chipObj.transform);
        Place(checkObj, new Vector2(0f, 0.5f), new Vector2(46, 46));
        ((RectTransform)checkObj.transform).anchoredPosition = new Vector2(46, 0);
        var check = checkObj.AddComponent<Image>();
        check.sprite = CheckIcon();
        check.raycastTarget = false;
        var chipTextObj = CreateUIObject("Text", chipObj.transform);
        StretchFull(chipTextObj);
        TMP_Text chipText = AddText(chipTextObj, "0/15", 38, FontStyles.Bold, TextColor);

        // On a disc, so it stands out from any photo.
        var lockChipObj = CreateUIObject("LockChip", obj.transform);
        Place(lockChipObj, new Vector2(1f, 0.5f), new Vector2(112, 112));
        ((RectTransform)lockChipObj.transform).anchoredPosition = new Vector2(-50 - 56, 0);
        var lockChip = lockChipObj.AddComponent<Image>();
        lockChip.sprite = Circle();
        lockChip.raycastTarget = false;
        var lockObj = CreateUIObject("Lock", lockChipObj.transform);
        Place(lockObj, new Vector2(0.5f, 0.5f), new Vector2(64, 64));
        var lockIcon = lockObj.AddComponent<Image>();
        lockIcon.sprite = LockIcon();
        lockIcon.raycastTarget = false;

        var banner = obj.AddComponent<WorldBanner>();
        var so = new SerializedObject(banner);
        so.FindProperty("background").objectReferenceValue = background;
        so.FindProperty("photo").objectReferenceValue = photo;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = subtitle;
        so.FindProperty("chip").objectReferenceValue = chip;
        so.FindProperty("chipText").objectReferenceValue = chipText;
        so.FindProperty("checkIcon").objectReferenceValue = check;
        so.FindProperty("lockChip").objectReferenceValue = lockChip;
        so.FindProperty("lockIcon").objectReferenceValue = lockIcon;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(obj, WorldBannerPrefabPath);
        Object.DestroyImmediate(obj);
    }

    // Left-aligned banner text filling the given anchor box, inset from the left edge.
    private static TMP_Text AddBannerText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float size, FontStyles style)
    {
        var textObj = CreateUIObject(name, parent);
        var rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(50, 0);
        rect.offsetMax = Vector2.zero;
        TMP_Text text = AutoSize(AddText(textObj, name, size, style, TextColor));
        text.alignment = TextAlignmentOptions.Left;
        return text;
    }

    // A level on the map's path: a ring (current level only) behind a tappable disc, with the
    // level number or a lock. MapNode sets its size and colours.
    private static void CreateMapNodePrefab()
    {
        var obj = new GameObject("MapNode", typeof(RectTransform));
        ((RectTransform)obj.transform).sizeDelta = new Vector2(144, 144);

        var ringObj = CreateUIObject("Ring", obj.transform);
        StretchFull(ringObj);
        var ringRect = ringObj.GetComponent<RectTransform>();
        ringRect.offsetMin = new Vector2(-16, -16);
        ringRect.offsetMax = new Vector2(16, 16);
        var ring = ringObj.AddComponent<Image>();
        ring.sprite = Circle();
        ring.raycastTarget = false;

        var discObj = CreateUIObject("Disc", obj.transform);
        StretchFull(discObj);
        var disc = discObj.AddComponent<Image>();
        disc.sprite = Circle();
        var button = discObj.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.disabledColor = Color.white; // MapNode greys locked levels itself
        button.colors = colors;
        discObj.AddComponent<ClickSound>();

        var numberObj = CreateUIObject("Number", obj.transform);
        StretchFull(numberObj);
        TMP_Text number = AddText(numberObj, "1", 56, FontStyles.Bold, TextColor);

        var lockObj = CreateUIObject("Lock", obj.transform);
        var lockRect = lockObj.GetComponent<RectTransform>();
        lockRect.anchorMin = new Vector2(0.3f, 0.3f);
        lockRect.anchorMax = new Vector2(0.7f, 0.7f);
        lockRect.offsetMin = lockRect.offsetMax = Vector2.zero;
        var lockIcon = lockObj.AddComponent<Image>();
        lockIcon.sprite = LockIcon();
        lockIcon.raycastTarget = false;

        var node = obj.AddComponent<MapNode>();
        var so = new SerializedObject(node);
        so.FindProperty("ring").objectReferenceValue = ring;
        so.FindProperty("disc").objectReferenceValue = disc;
        so.FindProperty("number").objectReferenceValue = number;
        so.FindProperty("lockIcon").objectReferenceValue = lockIcon;
        so.FindProperty("button").objectReferenceValue = button;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(obj, MapNodePrefabPath);
        Object.DestroyImmediate(obj);
    }

    // ---------- Font ----------

    // Creates the Montserrat TMP font assets once; delete them to regenerate.
    private static void CreateFontAssets()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRegularPath);
        if (existing != null)
        {
            if (existing.HasCharacters(FontCharacters)) return;
            // FontCharacters has grown. The assets are static, so make them again; the prefabs and
            // scenes that use them are rebuilt after this.
            AssetDatabase.DeleteAsset(FontRegularPath);
            AssetDatabase.DeleteAsset(FontBoldPath);
        }

        TMP_FontAsset bold = CreateFontAsset(FontBoldTtf, FontBoldPath);
        TMP_FontAsset regular = CreateFontAsset(FontRegularTtf, FontRegularPath);
        if (bold == null || regular == null) return;

        // Weight table slot 7 = weight 700, the one TMP uses for FontStyles.Bold.
        var so = new SerializedObject(regular);
        so.FindProperty("m_FontWeightTable.Array.data[7].regularTypeface").objectReferenceValue = bold;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static TMP_FontAsset CreateFontAsset(string ttfPath, string assetPath)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null)
        {
            Debug.LogWarning($"No font at {ttfPath}; text keeps the default font.");
            return null;
        }

        // SDF: glyphs are stored as distance fields, so text stays sharp at any size.
        // Created dynamic so glyphs can be drawn from the TTF, then frozen as static below.
        var asset = TMP_FontAsset.CreateFontAsset(font, 72, 7, GlyphRenderMode.SDFAA, 2048, 1024,
            AtlasPopulationMode.Dynamic, true);
        asset.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(asset, assetPath);
        // The atlas texture and material are separate objects; store them inside the asset file.
        asset.atlasTextures[0].name = asset.name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);

        if (!asset.TryAddCharacters(FontCharacters, out string missing) && !string.IsNullOrEmpty(missing))
            Debug.LogWarning($"{asset.name} is missing: {missing}");

        // Static: TMP empties dynamic assets when the editor closes (ClearDynamicDataOnBuild),
        // and a dynamic asset would keep changing in git. Every character is drawn now, so
        // freeze it; the TTF then isn't needed in the app either.
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        var so = new SerializedObject(asset);
        so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        foreach (Texture2D atlas in asset.atlasTextures) EditorUtility.SetDirty(atlas);
        return asset;
    }

    // ---------- Sound ----------

    /// <summary>
    /// Creates Assets/Audio/SoundLibrary.asset with DefaultSounds. Entries that already exist
    /// are left alone, so clips and volumes changed in the Inspector survive a rebuild.
    /// </summary>
    private static void CreateSoundLibrary()
    {
        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<SoundLibrary>();
            AssetDatabase.CreateAsset(library, SoundLibraryPath);
        }

        var entries = new System.Collections.Generic.List<SoundLibrary.Entry>(library.entries);
        foreach (var (sound, volume, paths) in DefaultSounds)
        {
            foreach (string path in paths) ConfigureSfxImport(path);
            if (library.Get(sound) != null) continue;

            var clips = new System.Collections.Generic.List<AudioClip>();
            foreach (string path in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) clips.Add(clip);
                else Debug.LogWarning($"Missing sound for {sound}: {path}");
            }
            entries.Add(new SoundLibrary.Entry { sound = sound, volume = volume, clips = clips.ToArray() });
        }
        library.entries = entries.ToArray();
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    // Short effects: mono (the Kenney "stereo" files are two identical channels, so this
    // halves memory for free), decoded once at load so they start instantly, and stored as
    // ADPCM, a light compression that's cheap to decode.
    private static void ConfigureSfxImport(string path)
    {
        if (AssetImporter.GetAtPath(path) is not AudioImporter importer) return;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (importer.forceToMono && settings.loadType == AudioClipLoadType.DecompressOnLoad
            && settings.compressionFormat == AudioCompressionFormat.ADPCM) return;

        importer.forceToMono = true;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.ADPCM;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // ---------- Sprites ----------

    // Unity's built-in Knob sprite is only 16x16 px, so it pixelates when stretched to
    // hundreds of canvas units. Generate a high-res anti-aliased circle once instead.
    private static Sprite Circle() => RoundedSprite(CirclePath, 512, 256, 0);

    // Small texture with rounded corners; the border marks the corners for 9-slicing,
    // so the middle stretches while the corners stay sharp.
    private static Sprite RoundedBox() => RoundedSprite(RoundedBoxPath, 128, 24, 32);

    // Fully rounded ends at any length (pills and chips); 9-sliced like RoundedBox.
    private static Sprite Pill() => RoundedSprite(PillPath, 128, 64, 64);

    private static Sprite RoundedSprite(string path, int size, float cornerRadius, int border)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Signed distance to a rounded rectangle (negative = inside).
                float qx = Mathf.Abs(x + 0.5f - half) - (half - cornerRadius);
                float qy = Mathf.Abs(y + 0.5f - half) - (half - cornerRadius);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                float dist = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - cornerRadius;
                float alpha = Mathf.Clamp01(0.5f - dist); // ~1 px soft edge = anti-aliasing
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return SaveSprite(path, tex, border);
    }

    // A shuffle icon: two strokes that cross, each ending in an arrowhead pointing right.
    // Drawn white so the Image color can tint it. Each pixel's alpha comes from its distance
    // to the nearest line segment, which gives smooth, round-capped strokes.
    private static Sprite ShuffleIcon()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(ShuffleIconPath);
        if (existing != null) return existing;

        const int size = 256;
        const float halfWidth = 11f;
        Vector2[][] segments =
        {
            // Bottom-left to top-right, with its arrowhead
            new[] { new Vector2(36, 72), new Vector2(88, 72) },
            new[] { new Vector2(88, 72), new Vector2(160, 184) },
            new[] { new Vector2(160, 184), new Vector2(214, 184) },
            new[] { new Vector2(214, 184), new Vector2(186, 212) },
            new[] { new Vector2(214, 184), new Vector2(186, 156) },
            // Top-left to bottom-right, with its arrowhead
            new[] { new Vector2(36, 184), new Vector2(88, 184) },
            new[] { new Vector2(88, 184), new Vector2(160, 72) },
            new[] { new Vector2(160, 72), new Vector2(214, 72) },
            new[] { new Vector2(214, 72), new Vector2(186, 100) },
            new[] { new Vector2(214, 72), new Vector2(186, 44) },
        };

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float dist = float.MaxValue;
                foreach (Vector2[] seg in segments)
                    dist = Mathf.Min(dist, DistanceToSegment(p, seg[0], seg[1]));
                float alpha = Mathf.Clamp01(halfWidth + 0.5f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return SaveSprite(ShuffleIconPath, tex, 0);
    }

    // A gear: 8 teeth around a ring with a hole, anti-aliased like the other icons.
    private static Sprite GearIcon()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GearIconPath);
        if (existing != null) return existing;

        const int size = 256;
        const int teeth = 8;
        const float outer = 116f, body = 88f, hole = 40f;
        const float toothHalfAngle = 12f; // degrees
        var center = new Vector2(size / 2f, size / 2f);

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 d = new Vector2(x + 0.5f, y + 0.5f) - center;
                float r = d.magnitude;
                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                float step = 360f / teeth;
                float fromTooth = Mathf.Abs(Mathf.Repeat(angle + step / 2f, step) - step / 2f); // degrees to the nearest tooth centre

                float ring = Mathf.Clamp01(body - r + 0.5f);
                float toothSide = (toothHalfAngle - fromTooth) * Mathf.Deg2Rad * r; // distance to the tooth's side, in pixels
                float tooth = Mathf.Min(Mathf.Clamp01(outer - r + 0.5f), Mathf.Clamp01(toothSide + 0.5f));
                float alpha = Mathf.Max(ring, tooth) * Mathf.Clamp01(r - hole + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return SaveSprite(GearIconPath, tex, 0);
    }

    // Five-pointed star, point up.
    private static Sprite StarIcon()
    {
        const float outer = 120f, inner = 52f;
        var center = new Vector2(128f, 134f); // the points' centre sits a bit high, so nudge it
        var corners = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = (90f + 36f * i) * Mathf.Deg2Rad; // texture y points up
            corners[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? outer : inner);
        }
        return DrawIcon(StarIconPath, p => Polygon(p, corners));
    }

    // Three bars: the ☰ menu button.
    private static Sprite MenuIcon() => DrawIcon(MenuIconPath, p => Mathf.Max(
        Stroke(p, new Vector2(60, 76), new Vector2(196, 76), 13f),
        Stroke(p, new Vector2(60, 128), new Vector2(196, 128), 13f),
        Stroke(p, new Vector2(60, 180), new Vector2(196, 180), 13f)));

    // Pointing hand (tutorial): a raised finger, three folded ones, the palm and a thumb.
    private static readonly Vector2 HandTip = new Vector2(100, 244);
    private static Sprite HandIcon()
    {
        Vector2[] palm = { new Vector2(82, 132), new Vector2(210, 132), new Vector2(204, 40), new Vector2(104, 40) };
        return DrawIcon(HandIconPath, p =>
        {
            float shape = Mathf.Max(Polygon(p, palm), Stroke(p, HandTip + Vector2.down * 18f, new Vector2(100, 110), 18f));
            foreach (float x in new[] { 136f, 166f, 195f }) shape = Mathf.Max(shape, Stroke(p, new Vector2(x, 144), new Vector2(x, 110), 15f));
            shape = Mathf.Max(shape, Stroke(p, new Vector2(52, 118), new Vector2(104, 60), 17f));
            return Mathf.Max(shape, Stroke(p, new Vector2(118, 42), new Vector2(190, 42), 16f));
        });
    }

    // Open book (My words): two slanted pages with a gap at the spine and lines of text.
    private static Sprite BookIcon()
    {
        Vector2[] left = { new Vector2(24, 196), new Vector2(120, 170), new Vector2(120, 44), new Vector2(24, 70) };
        Vector2[] right = { new Vector2(232, 196), new Vector2(136, 170), new Vector2(136, 44), new Vector2(232, 70) };
        return DrawIcon(BookIconPath, p =>
        {
            float lines = 0f;
            foreach (float y in new[] { 146f, 108f })
            {
                lines = Mathf.Max(lines, Stroke(p, new Vector2(48, y + 13), new Vector2(98, y), 7f));
                lines = Mathf.Max(lines, Stroke(p, new Vector2(208, y + 13), new Vector2(158, y), 7f));
            }
            return Mathf.Max(Polygon(p, left), Polygon(p, right)) * (1f - lines);
        });
    }

    // Light bulb (Hint): a round glass, a tapering neck and two base rings.
    private static Sprite BulbIcon()
    {
        Vector2[] neck = { new Vector2(86, 128), new Vector2(170, 128), new Vector2(154, 82), new Vector2(102, 82) };
        return DrawIcon(BulbIconPath, p => Mathf.Max(
            Mathf.Max(Disc(p, new Vector2(128, 156), 70f), Polygon(p, neck)),
            Mathf.Max(Stroke(p, new Vector2(104, 62), new Vector2(152, 62), 11f),
                      Stroke(p, new Vector2(114, 34), new Vector2(142, 34), 11f))));
    }

    // Mouse pointer (Pick: choose a tile).
    private static Sprite PickIcon()
    {
        Vector2[] arrow =
        {
            new Vector2(70, 228), new Vector2(70, 58), new Vector2(110, 98), new Vector2(140, 28),
            new Vector2(160, 38), new Vector2(130, 108), new Vector2(190, 108),
        };
        return DrawIcon(PickIconPath, p => Polygon(p, arrow));
    }

    // Coin: a disc with an engraved ring.
    private static Sprite CoinIcon()
    {
        var c = new Vector2(128, 128);
        return DrawIcon(CoinIconPath, p => Disc(p, c, 116f) * (1f - (Disc(p, c, 94f) - Disc(p, c, 80f))));
    }

    // Padlock: a shackle arc over a body with a keyhole.
    private static Sprite LockIcon()
    {
        var arcCenter = new Vector2(128, 150);
        Vector2[] body = { new Vector2(62, 36), new Vector2(194, 36), new Vector2(194, 150), new Vector2(62, 150) };
        return DrawIcon(LockIconPath, p =>
        {
            float shackle = p.y >= arcCenter.y ? Mathf.Clamp01(15f - Mathf.Abs(Vector2.Distance(p, arcCenter) - 46f) + 0.5f) : 0f;
            float keyhole = Disc(p, new Vector2(128, 100), 15f);
            return Mathf.Max(shackle, Polygon(p, body) * (1f - keyhole));
        });
    }

    private static Sprite CheckIcon() => DrawIcon(CheckIconPath, p => Mathf.Max(
        Stroke(p, new Vector2(56, 132), new Vector2(104, 84), 18f),
        Stroke(p, new Vector2(104, 84), new Vector2(200, 180), 18f)));

    // Fortune wheel: a rim, eight spokes and a hub.
    private static Sprite WheelIcon()
    {
        var c = new Vector2(128, 128);
        return DrawIcon(WheelIconPath, p =>
        {
            float rim = Mathf.Clamp01(13f - Mathf.Abs(Vector2.Distance(p, c) - 100f) + 0.5f);
            float spokes = 0f;
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 4f;
                Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 96f;
                spokes = Mathf.Max(spokes, Stroke(p, c - d, c + d, 7f));
            }
            return Mathf.Max(Mathf.Max(rim, spokes), Disc(p, c, 26f));
        });
    }

    // A flame for the daily streak: a round base under a pointed, slightly leaning tip.
    private static Sprite FlameIcon() => DrawIcon(FlameIconPath, p => Mathf.Max(
        Disc(p, new Vector2(128, 92), 72f),
        Polygon(p, new[]
        {
            new Vector2(58, 100), new Vector2(198, 100), new Vector2(166, 186),
            new Vector2(142, 244), new Vector2(116, 178), new Vector2(84, 166),
        })));

    // A snowflake for a streak-freeze day: six arms, each with a small V near its tip.
    private static Sprite SnowflakeIcon()
    {
        var c = new Vector2(128, 128);
        return DrawIcon(SnowflakeIconPath, p =>
        {
            float cover = 0f;
            for (int arm = 0; arm < 6; arm++)
            {
                float angle = arm * Mathf.PI / 3f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 fork = c + dir * 66f;
                cover = Mathf.Max(cover, Stroke(p, c, c + dir * 106f, 10f));
                foreach (float side in new[] { -1f, 1f })
                {
                    float branch = angle + side * Mathf.PI / 4f;
                    cover = Mathf.Max(cover, Stroke(p, fork, fork + new Vector2(Mathf.Cos(branch), Mathf.Sin(branch)) * 34f, 8f));
                }
            }
            return cover;
        });
    }

    // The wheel's pointer: a triangle pointing down.
    private static Sprite PointerIcon() => DrawIcon(PointerIconPath, p => Polygon(p, new[]
    {
        new Vector2(28, 240), new Vector2(228, 240), new Vector2(128, 16),
    }));

    // Draws a white icon (256 px square by default; y up) from a coverage function: 0 = clear,
    // 1 = solid, in between = an anti-aliased edge. Only if missing; delete the PNG to redraw.
    private static Sprite DrawIcon(string path, System.Func<Vector2, float> coverage, int width = 256, int height = 256)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(coverage(new Vector2(x + 0.5f, y + 0.5f)))));
        return SaveSprite(path, tex, 0);
    }

    // Coverage of a pixel centre p by shapes, softened over one pixel at the edge.
    private static float Disc(Vector2 p, Vector2 center, float radius) =>
        Mathf.Clamp01(radius - Vector2.Distance(p, center) + 0.5f);

    private static float Stroke(Vector2 p, Vector2 a, Vector2 b, float halfWidth) =>
        Mathf.Clamp01(halfWidth - DistanceToSegment(p, a, b) + 0.5f);

    private static float Polygon(Vector2 p, Vector2[] corners)
    {
        // Inside test (even-odd ray crossing) and distance to the outline.
        bool inside = false;
        float edge = float.MaxValue;
        for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
        {
            Vector2 a = corners[i], b = corners[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
            edge = Mathf.Min(edge, DistanceToSegment(p, a, b));
        }
        return Mathf.Clamp01((inside ? edge : -edge) + 0.5f);
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + t * ab);
    }

    // Writes the texture as a PNG and imports it as a smooth, unmipmapped sprite.
    private static Sprite SaveSprite(string path, Texture2D tex, int border)
    {
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- Helpers ----------

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    private static Button CreateButton(string name, Transform parent, string label, float fontSize,
        Vector2 anchor, Vector2 size, Color color, Color textColor)
    {
        var btnObj = CreateUIObject(name, parent);
        Place(btnObj, anchor, size);
        var img = btnObj.AddComponent<Image>();
        img.sprite = RoundedBox();
        img.type = Image.Type.Sliced;
        img.color = color;
        var btn = btnObj.AddComponent<Button>();

        var txtObj = CreateUIObject("Text", btnObj.transform);
        StretchFull(txtObj);
        AutoSize(AddText(txtObj, label, fontSize, FontStyles.Bold, textColor));
        btnObj.AddComponent<ClickSound>();
        return btn;
    }

    // Round button showing an icon instead of a label.
    private static Button CreateIconButton(string name, Transform parent, Sprite icon,
        Vector2 anchor, float size, Color color, Color iconColor)
    {
        var btnObj = CreateUIObject(name, parent);
        Place(btnObj, anchor, new Vector2(size, size));
        var img = btnObj.AddComponent<Image>();
        img.sprite = Circle();
        img.color = color;
        var btn = btnObj.AddComponent<Button>();

        var iconObj = CreateUIObject("Icon", btnObj.transform);
        Place(iconObj, new Vector2(0.5f, 0.5f), new Vector2(size * 0.6f, size * 0.6f));
        var iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = icon;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false; // let taps reach the button
        return btn;
    }

    // Round button with a text label.
    private static Button CreateRoundTextButton(string name, Transform parent, string label,
        Vector2 anchor, float size, Color color, Color textColor)
    {
        var btnObj = CreateUIObject(name, parent);
        Place(btnObj, anchor, new Vector2(size, size));
        var img = btnObj.AddComponent<Image>();
        img.sprite = Circle();
        img.color = color;
        var btn = btnObj.AddComponent<Button>();

        var txtObj = CreateUIObject("Text", btnObj.transform);
        StretchFull(txtObj);
        AutoSize(AddText(txtObj, label, 36, FontStyles.Bold, textColor));
        return btn;
    }

    // Fixed labels get their text from Strings at runtime, in the player's language.
    private static TMP_Text Localize(TMP_Text text, string key, string argument = "")
    {
        var localized = text.gameObject.AddComponent<LocalizedText>();
        var so = new SerializedObject(localized);
        so.FindProperty("key").stringValue = key;
        so.FindProperty("argument").stringValue = argument;
        so.ApplyModifiedPropertiesWithoutUndo();
        return text;
    }

    private static void Localize(Button button, string key, string argument = "") =>
        Localize(button.GetComponentInChildren<TMP_Text>(), key, argument);

    // Shrinks text (down to half size) when it doesn't fit, e.g. longer translations.
    private static TMP_Text AutoSize(TMP_Text text)
    {
        text.enableAutoSizing = true;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = Mathf.Round(text.fontSize * 0.5f);
        text.margin = new Vector4(10, 0, 10, 0);
        return text;
    }

    // Gives an Image or text a colour role from the world's palette (set by ThemeApplier).
    private static ThemeRole AddRole(GameObject obj, ThemeColor role, float alpha = 1f)
    {
        var themeRole = obj.AddComponent<ThemeRole>();
        themeRole.role = role;
        themeRole.alpha = alpha;
        return themeRole;
    }

    // Colours a button's background and its label or icon from the palette.
    private static void ThemeButton(Button button, ThemeColor background, ThemeColor content)
    {
        AddRole(button.gameObject, background);
        Transform label = button.transform.Find("Text");
        if (label == null) label = button.transform.Find("Icon");
        AddRole(label.gameObject, content);
    }

    // Buttons on a themed card or sheet: the first is the main action (the world's accent),
    // the rest are secondary (the world's background colour).
    private static void ThemeDialogButtons(Button primary, params Button[] secondary)
    {
        ThemeButton(primary, ThemeColor.Select, ThemeColor.SelectText);
        foreach (Button button in secondary) ThemeButton(button, ThemeColor.Background, ThemeColor.Text);
    }

    private static Image AddPillImage(GameObject obj, Color color)
    {
        var img = obj.AddComponent<Image>();
        img.sprite = Pill();
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Saved scenes show the first world's colours, so they look right in the editor before Play.
    private static void PreviewFirstTheme(GameObject canvas)
    {
        var themes = AssetDatabase.LoadAssetAtPath<ThemeCatalog>(ThemeCatalogPath);
        canvas.GetComponent<ThemeApplier>().Apply(themes.worlds[0]);
    }

    private static TMP_Text AddText(GameObject obj, string text, float size, FontStyles style, Color color)
    {
        var tmp = obj.AddComponent<TextMeshProUGUI>();
        // Loaded each time: scene creation unloads assets held from before (see Build).
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRegularPath);
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static void StretchFull(GameObject obj)
    {
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Fixed-size rect centred on a normalized anchor point of its parent.
    private static void Place(GameObject obj, Vector2 anchor, Vector2 size)
    {
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }
}
