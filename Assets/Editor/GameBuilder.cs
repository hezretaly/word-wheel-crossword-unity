using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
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
    private const string LevelButtonPrefabPath = "Assets/UI/LevelButton.prefab";
    private const string CirclePath = "Assets/UI/Circle.png";
    private const string ShuffleIconPath = "Assets/UI/ShuffleIcon.png";
    private const string SoundOnIconPath = "Assets/UI/SoundOnIcon.png";
    private const string SoundOffIconPath = "Assets/UI/SoundOffIcon.png";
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
    };

    private static string[] Takes(string pattern, int count)
    {
        var paths = new string[count];
        for (int i = 0; i < count; i++) paths[i] = string.Format(pattern, i);
        return paths;
    }

    // Written to both the hint button labels and LevelController, so they always agree.
    private const int RandomHintCost = 5;
    private const int PickHintCost = 10;
    private const string RoundedBoxPath = "Assets/UI/RoundedBox.png";

    private static readonly Color BackgroundColor = new Color(0.95f, 0.96f, 0.97f);
    private static readonly Color TextColor = new Color(0.12f, 0.12f, 0.15f);
    private static readonly Color AccentColor = new Color(0.2f, 0.6f, 1f);
    private static readonly Color SecondaryButtonColor = new Color(0.86f, 0.90f, 0.96f);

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
        CreateNodePrefab();
        CreateBoxPrefab();
        CreateLevelButtonPrefab();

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

    // For testing hints. Not in Play mode: the running game holds its own copy of the save.
    [MenuItem("Tools/Add 50 Coins")]
    public static void AddCoins()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }
        ProgressStore.Coins += 50;
        ProgressStore.Save();
        Debug.Log($"Coins: {ProgressStore.Coins}");
    }

    // ---------- App settings ----------

    // Project Settings > Player: name, icon and orientation, kept here so a rebuild
    // restores them. (The iOS bundle identifier is set by hand and left alone.)
    private static void ApplyPlayerSettings()
    {
        PlayerSettings.productName = GameName;
        // Portrait only: the layout is designed for a tall screen.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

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

            languages.Add(new LanguageCatalog.Language
            {
                code = code,
                displayName = name,
                levels = CreateLanguageLevels(code, JsonUtility.FromJson<LevelFile>(json.text).levels),
                words = words,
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

    // ---------- Scenes ----------

    private static void BuildGameScene(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var languages = AssetDatabase.LoadAssetAtPath<LanguageCatalog>(LanguagesPath);
        var nodePrefab = (RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabPath).transform;
        var boxPrefab = (RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(BoxPrefabPath).transform;
        CreateCameraAndEventSystem();
        var (canvasObj, bgObj) = CreateCanvas("GameCanvas");

        // Top bar
        Button topMenuBtn = CreateButton("MenuButton", bgObj.transform, "Menu", 36,
            new Vector2(0.13f, 0.955f), new Vector2(200, 90), SecondaryButtonColor, TextColor);
        Localize(topMenuBtn, "menu");
        CreateMuteButton(bgObj.transform, new Vector2(0.29f, 0.955f));

        var titleObj = CreateUIObject("LevelTitle", bgObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.955f), new Vector2(500, 100));
        TMP_Text levelTitle = AddText(titleObj, "Level 1", 52, FontStyles.Bold, TextColor);

        var coinObj = CreateUIObject("CoinCount", bgObj.transform);
        Place(coinObj, new Vector2(0.86f, 0.955f), new Vector2(240, 90));
        TMP_Text coinText = AddText(coinObj, "Coins 0", 36, FontStyles.Bold, AccentColor);

        var bonusObj = CreateUIObject("BonusCount", bgObj.transform);
        Place(bonusObj, new Vector2(0.5f, 0.922f), new Vector2(500, 50));
        TMP_Text bonusText = AddText(bonusObj, "Bonus words 0", 28, FontStyles.Normal, TextColor);
        AutoSize(coinText);

        // Preview text (word being spelled, or feedback)
        var previewObj = CreateUIObject("Preview", bgObj.transform);
        Place(previewObj, new Vector2(0.5f, 0.47f), new Vector2(900, 120));
        TMP_Text previewTxt = AddText(previewObj, "", 80, FontStyles.Bold, TextColor);
        AutoSize(previewTxt); // feedback sentences are longer in Russian and Turkmen

        // Wheel: a faint disc that receives all pointer events
        var wheelObj = CreateUIObject("Wheel", bgObj.transform);
        Place(wheelObj, new Vector2(0.5f, 0.27f), new Vector2(540, 540));
        var wheelImg = wheelObj.AddComponent<Image>();
        wheelImg.sprite = Circle();
        wheelImg.color = SecondaryButtonColor;
        wheelImg.raycastTarget = true;

        // Line: first child so it draws behind the letter nodes added at runtime
        var lineObj = CreateUIObject("Line", wheelObj.transform);
        StretchFull(lineObj);
        var line = lineObj.AddComponent<UILineGraphic>();
        line.color = new Color(0.2f, 0.6f, 1f, 0.8f);
        line.raycastTarget = false;

        var wheel = wheelObj.AddComponent<LetterWheel>();
        var wheelSo = new SerializedObject(wheel);
        wheelSo.FindProperty("nodePrefab").objectReferenceValue = nodePrefab;
        wheelSo.FindProperty("line").objectReferenceValue = line;
        wheelSo.FindProperty("radius").floatValue = 185f;
        wheelSo.FindProperty("hitRadius").floatValue = 65f;
        wheelSo.ApplyModifiedPropertiesWithoutUndo();

        Button shuffleBtn = CreateIconButton("ShuffleButton", bgObj.transform, ShuffleIcon(),
            new Vector2(0.5f, 0.07f), 150, Color.white, TextColor);

        // Hint buttons either side of shuffle; the cost is part of the label
        Button randomHintBtn = CreateRoundTextButton("RandomHintButton", bgObj.transform,
            $"Hint\n<size=60%>{RandomHintCost} coins</size>", new Vector2(0.2f, 0.07f), 150, Color.white, TextColor);
        Button pickHintBtn = CreateRoundTextButton("PickHintButton", bgObj.transform,
            $"Pick\n<size=60%>{PickHintCost} coins</size>", new Vector2(0.8f, 0.07f), 150, Color.white, TextColor);
        Localize(randomHintBtn, "hint", RandomHintCost.ToString());
        Localize(pickHintBtn, "pick", PickHintCost.ToString());

        // Word board: the crossword grid area; boxes are placed in it at runtime by WordBoard
        var boardObj = CreateUIObject("WordBoard", bgObj.transform);
        var boardRect = boardObj.GetComponent<RectTransform>();
        boardRect.anchorMin = new Vector2(0.04f, 0.52f);
        boardRect.anchorMax = new Vector2(0.96f, 0.91f);
        boardRect.offsetMin = Vector2.zero;
        boardRect.offsetMax = Vector2.zero;

        // FX layer: after the board and wheel so flying letters draw on top of them
        var fxObj = CreateUIObject("FxLayer", bgObj.transform);
        StretchFull(fxObj);

        var board = boardObj.AddComponent<WordBoard>();
        var boardSo = new SerializedObject(board);
        boardSo.FindProperty("boxPrefab").objectReferenceValue = boxPrefab;
        boardSo.FindProperty("fxLayer").objectReferenceValue = fxObj.GetComponent<RectTransform>();
        boardSo.ApplyModifiedPropertiesWithoutUndo();

        LevelCompletePanel completePanel = CreateCompletePanel(bgObj.transform, out Button nextBtn, out Button panelMenuBtn);

        // Level controller
        var level = canvasObj.AddComponent<LevelController>();
        var levelSo = new SerializedObject(level);
        levelSo.FindProperty("languages").objectReferenceValue = languages;
        levelSo.FindProperty("bonusText").objectReferenceValue = bonusText;
        levelSo.FindProperty("coinText").objectReferenceValue = coinText;
        levelSo.FindProperty("pickHintButton").objectReferenceValue = pickHintBtn;
        levelSo.FindProperty("randomHintCost").intValue = RandomHintCost;
        levelSo.FindProperty("pickHintCost").intValue = PickHintCost;
        levelSo.FindProperty("wheel").objectReferenceValue = wheel;
        levelSo.FindProperty("board").objectReferenceValue = board;
        levelSo.FindProperty("previewText").objectReferenceValue = previewTxt;
        levelSo.FindProperty("levelTitle").objectReferenceValue = levelTitle;
        levelSo.FindProperty("completePanel").objectReferenceValue = completePanel;
        levelSo.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(shuffleBtn.onClick, level.OnShuffleClicked);
        UnityEventTools.AddPersistentListener(randomHintBtn.onClick, level.OnRandomHintClicked);
        UnityEventTools.AddPersistentListener(pickHintBtn.onClick, level.OnPickHintClicked);
        UnityEventTools.AddPersistentListener(topMenuBtn.onClick, level.OnMenuClicked);
        UnityEventTools.AddPersistentListener(panelMenuBtn.onClick, level.OnMenuClicked);
        UnityEventTools.AddPersistentListener(nextBtn.onClick, level.OnNextLevelClicked);

        completePanel.gameObject.SetActive(false); // shown by LevelController when the level is done
        EditorSceneManager.SaveScene(scene, path);
    }

    private static LevelCompletePanel CreateCompletePanel(Transform parent, out Button nextBtn, out Button menuBtn)
    {
        // Full-screen dimmer: last child of the background so it covers everything, and
        // its raycast-target Image blocks input to the game behind it.
        var panelObj = CreateUIObject("LevelCompletePanel", parent);
        StretchFull(panelObj);
        panelObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var group = panelObj.AddComponent<CanvasGroup>();

        var cardObj = CreateUIObject("Card", panelObj.transform);
        Place(cardObj, new Vector2(0.5f, 0.55f), new Vector2(820, 680));
        var cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = RoundedBox();
        cardImg.type = Image.Type.Sliced;

        var titleObj = CreateUIObject("Title", cardObj.transform);
        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0.5f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(30, 0);
        titleRect.offsetMax = new Vector2(-30, -30);
        TMP_Text title = AddText(titleObj, "Level 1\ncomplete!", 76, FontStyles.Bold, TextColor);

        nextBtn = CreateButton("NextButton", cardObj.transform, "Next Level", 48,
            new Vector2(0.5f, 0.36f), new Vector2(500, 130), AccentColor, Color.white);
        menuBtn = CreateButton("MenuButton", cardObj.transform, "Menu", 40,
            new Vector2(0.5f, 0.13f), new Vector2(500, 110), SecondaryButtonColor, TextColor);
        Localize(nextBtn, "next_level");
        Localize(menuBtn, "menu");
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
        so.FindProperty("nextButton").objectReferenceValue = nextBtn.gameObject;
        so.FindProperty("confetti").objectReferenceValue = confetti;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    private static void BuildMenuScene(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var languages = AssetDatabase.LoadAssetAtPath<LanguageCatalog>(LanguagesPath);
        var levelButtonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelButtonPrefabPath).GetComponent<Button>();
        CreateCameraAndEventSystem();
        var (canvasObj, bgObj) = CreateCanvas("MenuCanvas");

        // Home: title, progress, a small Levels button, and the big Start button
        var titleObj = CreateUIObject("Title", bgObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.68f), new Vector2(1000, 200));
        AddText(titleObj, GameName, 120, FontStyles.Bold, TextColor);

        var progressObj = CreateUIObject("Progress", bgObj.transform);
        Place(progressObj, new Vector2(0.5f, 0.59f), new Vector2(900, 80));
        TMP_Text progressText = AddText(progressObj, "0 of 10 levels complete", 44, FontStyles.Normal, TextColor);
        AutoSize(progressText);

        // Shows the current language; tapping it switches to the next one
        Button languageBtn = CreateButton("LanguageButton", bgObj.transform, "English", 40,
            new Vector2(0.5f, 0.51f), new Vector2(380, 100), SecondaryButtonColor, TextColor);

        Button levelsBtn = CreateButton("LevelsButton", bgObj.transform, "Levels", 36,
            new Vector2(0.15f, 0.955f), new Vector2(220, 90), SecondaryButtonColor, TextColor);
        Localize(levelsBtn, "levels");
        CreateMuteButton(bgObj.transform, new Vector2(0.33f, 0.955f));

        // Same spot and style as the coin count in the game scene
        var coinObj = CreateUIObject("CoinCount", bgObj.transform);
        Place(coinObj, new Vector2(0.86f, 0.955f), new Vector2(240, 90));
        TMP_Text coinText = AddText(coinObj, "Coins 0", 36, FontStyles.Bold, AccentColor);
        AutoSize(coinText);

        Button startBtn = CreateButton("StartButton", bgObj.transform, "Start Level 1", 64,
            new Vector2(0.5f, 0.12f), new Vector2(820, 180), AccentColor, Color.white);

        // Level list: a full-screen page over the home screen, hidden until Levels is tapped
        var listObj = CreateUIObject("LevelListPanel", bgObj.transform);
        StretchFull(listObj);
        listObj.AddComponent<Image>().color = BackgroundColor; // opaque, and blocks taps to the home screen

        var listTitleObj = CreateUIObject("Title", listObj.transform);
        Place(listTitleObj, new Vector2(0.5f, 0.955f), new Vector2(500, 100));
        Localize(AddText(listTitleObj, "Levels", 56, FontStyles.Bold, TextColor), "levels");

        Button backBtn = CreateButton("BackButton", listObj.transform, "Back", 36,
            new Vector2(0.13f, 0.955f), new Vector2(200, 90), SecondaryButtonColor, TextColor);
        Localize(backBtn, "back");

        // Scrolling level grid. ScrollRect moves the Content rect inside the Viewport, which
        // clips it (RectMask2D). The viewport's invisible Image catches drags that start between
        // buttons; drags on a button bubble up to the ScrollRect, since buttons only use clicks.
        var scrollObj = CreateUIObject("LevelScroll", listObj.transform);
        var scrollRectTransform = scrollObj.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(0.04f, 0.03f);
        scrollRectTransform.anchorMax = new Vector2(0.96f, 0.89f);
        scrollRectTransform.offsetMin = Vector2.zero;
        scrollRectTransform.offsetMax = Vector2.zero;
        var scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;

        var viewportObj = CreateUIObject("Viewport", scrollObj.transform);
        StretchFull(viewportObj);
        viewportObj.AddComponent<Image>().color = Color.clear;
        viewportObj.AddComponent<RectMask2D>();

        // Content: pinned to the top, full width, height set by ContentSizeFitter from the grid.
        // Buttons are added at runtime by MenuController.
        var gridObj = CreateUIObject("LevelGrid", viewportObj.transform);
        var gridRect = gridObj.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0f, 1f);
        gridRect.anchorMax = new Vector2(1f, 1f);
        gridRect.pivot = new Vector2(0.5f, 1f);
        gridRect.offsetMin = Vector2.zero;
        gridRect.offsetMax = Vector2.zero;
        gridObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewportObj.GetComponent<RectTransform>();
        scroll.content = gridRect;

        var grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(0, 0, 20, 40);
        grid.cellSize = new Vector2(260, 260);
        grid.spacing = new Vector2(40, 40);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;

        var menu = canvasObj.AddComponent<MenuController>();
        var so = new SerializedObject(menu);
        so.FindProperty("languages").objectReferenceValue = languages;
        so.FindProperty("languageLabel").objectReferenceValue = languageBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("progressText").objectReferenceValue = progressText;
        so.FindProperty("coinText").objectReferenceValue = coinText;
        so.FindProperty("startLabel").objectReferenceValue = startBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("levelListPanel").objectReferenceValue = listObj;
        so.FindProperty("levelGrid").objectReferenceValue = gridRect;
        so.FindProperty("levelButtonPrefab").objectReferenceValue = levelButtonPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(startBtn.onClick, menu.OnStartClicked);
        UnityEventTools.AddPersistentListener(levelsBtn.onClick, menu.OnLevelsClicked);
        UnityEventTools.AddPersistentListener(languageBtn.onClick, menu.OnLanguageClicked);
        UnityEventTools.AddPersistentListener(backBtn.onClick, menu.OnCloseLevelsClicked);

        listObj.SetActive(false); // MenuController fills it at Start even while hidden
        EditorSceneManager.SaveScene(scene, path);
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
        return (canvasObj, bgObj);
    }

    // ---------- Prefabs ----------

    private static RectTransform CreateNodePrefab()
    {
        var node = new GameObject("LetterNode", typeof(RectTransform), typeof(Image));
        ((RectTransform)node.transform).sizeDelta = new Vector2(130, 130);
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
        var box = new GameObject("LetterBox", typeof(RectTransform), typeof(Image));
        ((RectTransform)box.transform).sizeDelta = new Vector2(130, 130);
        var img = box.GetComponent<Image>();
        img.sprite = RoundedBox();
        img.type = Image.Type.Sliced; // corners keep their shape at any box size

        var letObj = CreateUIObject("Letter", box.transform);
        StretchFull(letObj);
        AddText(letObj, "A", 78, FontStyles.Bold, TextColor); // WordBoard rescales this to fit the actual box size

        var prefab = PrefabUtility.SaveAsPrefabAsset(box, BoxPrefabPath);
        Object.DestroyImmediate(box);
        return (RectTransform)prefab.transform;
    }

    private static Button CreateLevelButtonPrefab()
    {
        var btnObj = new GameObject("LevelButton", typeof(RectTransform), typeof(Image), typeof(Button));
        ((RectTransform)btnObj.transform).sizeDelta = new Vector2(260, 260);
        var img = btnObj.GetComponent<Image>();
        img.sprite = RoundedBox();
        img.type = Image.Type.Sliced;

        var numObj = CreateUIObject("Number", btnObj.transform);
        var numRect = numObj.GetComponent<RectTransform>();
        numRect.anchorMin = new Vector2(0f, 0.32f);
        numRect.anchorMax = new Vector2(1f, 1f);
        numRect.offsetMin = Vector2.zero;
        numRect.offsetMax = Vector2.zero;
        AddText(numObj, "1", 110, FontStyles.Bold, TextColor);

        var statusObj = CreateUIObject("Status", btnObj.transform);
        var statusRect = statusObj.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0f, 0.06f);
        statusRect.anchorMax = new Vector2(1f, 0.36f);
        statusRect.offsetMin = Vector2.zero;
        statusRect.offsetMax = Vector2.zero;
        AddText(statusObj, "New", 38, FontStyles.Normal, TextColor);
        btnObj.AddComponent<ClickSound>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(btnObj, LevelButtonPrefabPath);
        Object.DestroyImmediate(btnObj);
        return prefab.GetComponent<Button>();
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

    // A speaker with sound waves (on) or a cross (off), drawn like ShuffleIcon.
    private static Sprite SpeakerIcon(bool on)
    {
        string path = on ? SoundOnIconPath : SoundOffIconPath;
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        const int size = 256;
        const float halfWidth = 11f;
        Vector2[] speaker =
        {
            new Vector2(36, 100), new Vector2(84, 100), new Vector2(140, 52),
            new Vector2(140, 204), new Vector2(84, 156), new Vector2(36, 156),
        };
        var center = new Vector2(140, 128);
        float[] waveRadii = { 44, 80 };
        const float waveAngle = 45f; // degrees either side of straight right
        Vector2[][] cross =
        {
            new[] { new Vector2(172, 100), new Vector2(228, 156) },
            new[] { new Vector2(172, 156), new Vector2(228, 100) },
        };

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);

                // Filled speaker: distance to its outline, positive inside.
                float edge = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = speaker.Length - 1; i < speaker.Length; j = i++)
                {
                    edge = Mathf.Min(edge, DistanceToSegment(p, speaker[j], speaker[i]));
                    if ((speaker[i].y > p.y) != (speaker[j].y > p.y) &&
                        p.x < (speaker[j].x - speaker[i].x) * (p.y - speaker[i].y) / (speaker[j].y - speaker[i].y) + speaker[i].x)
                        inside = !inside; // ray crossing test
                }
                float alpha = Mathf.Clamp01(0.5f + (inside ? edge : -edge));

                // Strokes: arcs or a cross.
                float stroke = float.MaxValue;
                if (on)
                {
                    Vector2 d = p - center;
                    float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    foreach (float r in waveRadii)
                    {
                        if (Mathf.Abs(angle) <= waveAngle) stroke = Mathf.Min(stroke, Mathf.Abs(d.magnitude - r));
                        foreach (float end in new[] { -waveAngle, waveAngle }) // rounded ends
                        {
                            float rad = end * Mathf.Deg2Rad;
                            stroke = Mathf.Min(stroke, Vector2.Distance(p, center + r * new Vector2(Mathf.Cos(rad), Mathf.Sin(rad))));
                        }
                    }
                }
                else
                {
                    foreach (Vector2[] seg in cross) stroke = Mathf.Min(stroke, DistanceToSegment(p, seg[0], seg[1]));
                }
                alpha = Mathf.Max(alpha, Mathf.Clamp01(halfWidth + 0.5f - stroke));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return SaveSprite(path, tex, 0);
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

    private static void CreateMuteButton(Transform parent, Vector2 anchor)
    {
        Button button = CreateIconButton("MuteButton", parent, SpeakerIcon(true), anchor, 90, Color.white, TextColor);
        var mute = button.gameObject.AddComponent<MuteButton>();
        var so = new SerializedObject(mute);
        so.FindProperty("icon").objectReferenceValue = button.transform.Find("Icon").GetComponent<Image>();
        so.FindProperty("soundOn").objectReferenceValue = SpeakerIcon(true);
        so.FindProperty("soundOff").objectReferenceValue = SpeakerIcon(false);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TMP_Text AddText(GameObject obj, string text, float size, FontStyles style, Color color)
    {
        var tmp = obj.AddComponent<TextMeshProUGUI>();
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
