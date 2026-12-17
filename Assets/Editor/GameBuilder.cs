using System.Linq;
using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Tools > Build Game: creates the level assets (only the ones that don't exist yet),
/// then regenerates the sprites, prefabs, Menu and Game scenes, and the build scene list.
/// Safe to re-run: level assets you've edited are never overwritten, but hand edits to
/// the two scenes are.
/// </summary>
public static class GameBuilder
{
    private const string UiFolder = "Assets/UI";
    private const string LevelsFolder = "Assets/Levels";
    private const string ScenesFolder = "Assets/Scenes";
    private const string CatalogPath = "Assets/Levels/LevelCatalog.asset";
    private const string NodePrefabPath = "Assets/UI/LetterNode.prefab";
    private const string BoxPrefabPath = "Assets/UI/LetterBox.prefab";
    private const string LevelButtonPrefabPath = "Assets/UI/LevelButton.prefab";
    private const string CirclePath = "Assets/UI/Circle.png";
    private const string RoundedBoxPath = "Assets/UI/RoundedBox.png";

    private static readonly Color BackgroundColor = new Color(0.95f, 0.96f, 0.97f);
    private static readonly Color TextColor = new Color(0.12f, 0.12f, 0.15f);
    private static readonly Color AccentColor = new Color(0.2f, 0.6f, 1f);
    private static readonly Color SecondaryButtonColor = new Color(0.86f, 0.90f, 0.96f);

    // Seed data for the first build only — after that, edit the level assets in Assets/Levels.
    // Never modified, so there's nothing to reset between Play sessions.
    [NoAutoStaticsCleanup]
    private static readonly (string letters, WordPlacement[] words)[] SeedLevels =
    {
        ("CAT", new[] { W("CAT", 0, 0, true), W("ACT", 0, 1, false) }),
        ("EAR", new[] { W("EAR", 0, 0, true), W("ARE", 0, 1, false), W("ERA", 2, 1, true) }),
        ("STAR", new[] { W("STAR", 0, 0, true), W("SAT", 0, 0, false), W("RAT", 0, 3, false), W("ART", 1, 3, true) }),
        ("LIVE", new[] { W("LIVE", 0, 0, true), W("EVIL", 0, 3, false), W("VILE", 1, 3, true), W("LIE", 1, 5, false) }),
        ("STONE", new[] { W("STONE", 0, 1, true), W("TONE", 0, 2, false), W("NOTE", 0, 4, false), W("NET", 2, 2, true), W("ONE", 3, 0, true) }),
        ("HEART", new[] { W("EARTH", 0, 0, true), W("HEART", 0, 4, false), W("EAT", 0, 0, false), W("HEAT", 2, 2, true), W("HAT", 2, 2, false) }),
        ("PLANET", new[] { W("PLANET", 0, 0, true), W("LEAN", 0, 1, false), W("NET", 0, 3, false), W("TAN", 0, 5, false), W("ANT", 2, 1, true) }),
        ("GARDEN", new[] { W("GARDEN", 0, 0, true), W("GRAND", 0, 0, false), W("DEAR", 0, 3, false), W("NEAR", 0, 5, false), W("DEN", 4, 0, true) }),
        ("WINTER", new[] { W("WINTER", 0, 0, true), W("WIRE", 0, 0, false), W("NEW", 0, 2, false), W("RENT", 0, 5, false), W("TEN", 3, 5, true) }),
        ("MASTER", new[] { W("STREAM", 0, 0, true), W("SMART", 0, 0, false), W("RAT", 0, 2, false), W("ARM", 0, 4, false), W("TEAMS", 4, 0, true) }),
    };

    private static WordPlacement W(string word, int row, int col, bool across) =>
        new WordPlacement { word = word, row = row, col = col, across = across };

    [MenuItem("Tools/Build Game")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(UiFolder);
        EnsureFolder(LevelsFolder);
        EnsureFolder(ScenesFolder);

        CreateLevels();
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

    // ---------- Levels ----------

    private static LevelCatalog CreateLevels()
    {
        var levels = new LevelData[SeedLevels.Length];
        for (int i = 0; i < SeedLevels.Length; i++)
        {
            string path = $"{LevelsFolder}/Level{i + 1:00}.asset";
            LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                level.letters = SeedLevels[i].letters;
                level.words = SeedLevels[i].words
                    .Select(w => W(w.word, w.row, w.col, w.across)) // copies, so assets don't share the seed objects
                    .ToArray();
                AssetDatabase.CreateAsset(level, path);
            }
            levels[i] = level;
        }

        LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.levels = levels;
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        AssetDatabase.SaveAssets();
        return catalog;
    }

    // ---------- Scenes ----------

    private static void BuildGameScene(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        var nodePrefab = (RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabPath).transform;
        var boxPrefab = (RectTransform)AssetDatabase.LoadAssetAtPath<GameObject>(BoxPrefabPath).transform;
        CreateCameraAndEventSystem();
        var (canvasObj, bgObj) = CreateCanvas("GameCanvas");

        // Top bar
        Button topMenuBtn = CreateButton("MenuButton", bgObj.transform, "Menu", 36,
            new Vector2(0.13f, 0.955f), new Vector2(200, 90), SecondaryButtonColor, TextColor);

        var titleObj = CreateUIObject("LevelTitle", bgObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.955f), new Vector2(500, 100));
        TMP_Text levelTitle = AddText(titleObj, "Level 1", 52, FontStyles.Bold, TextColor);

        // Preview text (word being spelled, or feedback)
        var previewObj = CreateUIObject("Preview", bgObj.transform);
        Place(previewObj, new Vector2(0.5f, 0.47f), new Vector2(900, 120));
        TMP_Text previewTxt = AddText(previewObj, "", 80, FontStyles.Bold, TextColor);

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

        Button shuffleBtn = CreateButton("ShuffleButton", bgObj.transform, "Shuffle", 40,
            new Vector2(0.5f, 0.07f), new Vector2(320, 110), Color.white, TextColor);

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
        levelSo.FindProperty("catalog").objectReferenceValue = catalog;
        levelSo.FindProperty("wheel").objectReferenceValue = wheel;
        levelSo.FindProperty("board").objectReferenceValue = board;
        levelSo.FindProperty("previewText").objectReferenceValue = previewTxt;
        levelSo.FindProperty("levelTitle").objectReferenceValue = levelTitle;
        levelSo.FindProperty("completePanel").objectReferenceValue = completePanel;
        levelSo.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(shuffleBtn.onClick, level.OnShuffleClicked);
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
        var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        var levelButtonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelButtonPrefabPath).GetComponent<Button>();
        CreateCameraAndEventSystem();
        var (canvasObj, bgObj) = CreateCanvas("MenuCanvas");

        var titleObj = CreateUIObject("Title", bgObj.transform);
        Place(titleObj, new Vector2(0.5f, 0.9f), new Vector2(1000, 180));
        AddText(titleObj, "Word Wheel", 110, FontStyles.Bold, TextColor);

        // Level grid: buttons are added at runtime by MenuController
        var gridObj = CreateUIObject("LevelGrid", bgObj.transform);
        var gridRect = gridObj.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.08f, 0.08f);
        gridRect.anchorMax = new Vector2(0.92f, 0.8f);
        gridRect.offsetMin = Vector2.zero;
        gridRect.offsetMax = Vector2.zero;
        var grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(260, 260);
        grid.spacing = new Vector2(40, 40);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;

        var menu = canvasObj.AddComponent<MenuController>();
        var so = new SerializedObject(menu);
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.FindProperty("levelGrid").objectReferenceValue = gridRect;
        so.FindProperty("levelButtonPrefab").objectReferenceValue = levelButtonPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, path);
    }

    private static void CreateCameraAndEventSystem()
    {
        var camObj = new GameObject("Main Camera", typeof(Camera));
        camObj.tag = "MainCamera";
        var cam = camObj.GetComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BackgroundColor;

        // Routes touch and mouse input from the Input System to the UI.
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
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

        var prefab = PrefabUtility.SaveAsPrefabAsset(btnObj, LevelButtonPrefabPath);
        Object.DestroyImmediate(btnObj);
        return prefab.GetComponent<Button>();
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
        AddText(txtObj, label, fontSize, FontStyles.Bold, textColor);
        return btn;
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
