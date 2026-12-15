using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tools > Build Letter Wheel: generates the level UI (canvas, word board, wheel,
/// line, preview text, shuffle button) and wires LevelController. Safe to re-run.
/// </summary>
public static class LetterWheelBuilder
{
    private const string NodePrefabPath = "Assets/UI/LetterNode.prefab";
    private const string BoxPrefabPath = "Assets/UI/LetterBox.prefab";
    private const string CirclePath = "Assets/UI/Circle.png";
    private const string RoundedBoxPath = "Assets/UI/RoundedBox.png";

    [MenuItem("Tools/Build Letter Wheel")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
            AssetDatabase.CreateFolder("Assets", "UI");

        RectTransform nodePrefab = CreateNodePrefab();
        RectTransform boxPrefab = CreateBoxPrefab();

        // Ensure EventSystem exists (auto-picks Unity 6 Input System module)
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            EditorApplication.ExecuteMenuItem("GameObject/UI/Event System");

        // Remove leftovers from the old crossword and from previous runs
        foreach (string old in new[] { "CrosswordCanvas", "WheelCanvas" })
        {
            var existing = GameObject.Find(old);
            if (existing != null) Object.DestroyImmediate(existing);
        }

        // Canvas
        var canvasObj = new GameObject("WheelCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Background
        var bgObj = CreateUIObject("Background", canvasObj.transform);
        StretchFull(bgObj);
        bgObj.AddComponent<Image>().color = new Color(0.95f, 0.96f, 0.97f);

        // Preview text (word being spelled)
        var previewObj = CreateUIObject("Preview", bgObj.transform);
        Place(previewObj, new Vector2(0.5f, 0.62f), new Vector2(900, 140));
        var previewTxt = previewObj.AddComponent<TextMeshProUGUI>();
        previewTxt.text = "";
        previewTxt.fontSize = 96;
        previewTxt.fontStyle = FontStyles.Bold;
        previewTxt.color = new Color(0.12f, 0.12f, 0.15f);
        previewTxt.alignment = TextAlignmentOptions.Center;
        previewTxt.raycastTarget = false;

        // Wheel: a faint disc that receives all pointer events
        var wheelObj = CreateUIObject("Wheel", bgObj.transform);
        Place(wheelObj, new Vector2(0.5f, 0.34f), new Vector2(680, 680));
        var wheelImg = wheelObj.AddComponent<Image>();
        wheelImg.sprite = Circle();
        wheelImg.color = new Color(0.86f, 0.90f, 0.96f);
        wheelImg.raycastTarget = true;

        // Line: first child so it draws behind the letter nodes added at runtime
        var lineObj = CreateUIObject("Line", wheelObj.transform);
        StretchFull(lineObj);
        var line = lineObj.AddComponent<UILineGraphic>();
        line.color = new Color(0.2f, 0.6f, 1f, 0.8f);
        line.raycastTarget = false;

        var wheel = wheelObj.AddComponent<LetterWheel>();
        var so = new SerializedObject(wheel);
        so.FindProperty("nodePrefab").objectReferenceValue = nodePrefab;
        so.FindProperty("line").objectReferenceValue = line;
        so.FindProperty("radius").floatValue = 230f;
        so.FindProperty("hitRadius").floatValue = 70f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Shuffle button
        var btnObj = CreateUIObject("ShuffleButton", bgObj.transform);
        Place(btnObj, new Vector2(0.5f, 0.1f), new Vector2(320, 110));
        var btnImg = btnObj.AddComponent<Image>();
        btnImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        btnImg.type = Image.Type.Sliced;
        var btn = btnObj.AddComponent<Button>();
        var btnTxtObj = CreateUIObject("Text", btnObj.transform);
        StretchFull(btnTxtObj);
        var btnTxt = btnTxtObj.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "Shuffle";
        btnTxt.fontSize = 40;
        btnTxt.fontStyle = FontStyles.Bold;
        btnTxt.color = new Color(0.12f, 0.12f, 0.15f);
        btnTxt.alignment = TextAlignmentOptions.Center;

        // Word board: rows of letter boxes are added at runtime by WordBoard
        var boardObj = CreateUIObject("WordBoard", bgObj.transform);
        var boardRect = boardObj.GetComponent<RectTransform>();
        boardRect.anchorMin = new Vector2(0f, 0.67f);
        boardRect.anchorMax = new Vector2(1f, 0.96f);
        boardRect.offsetMin = Vector2.zero;
        boardRect.offsetMax = Vector2.zero;
        var vlg = boardObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 14;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // FX layer: created last so flying letters draw on top of everything
        var fxObj = CreateUIObject("FxLayer", bgObj.transform);
        StretchFull(fxObj);

        var board = boardObj.AddComponent<WordBoard>();
        var boardSo = new SerializedObject(board);
        boardSo.FindProperty("boxPrefab").objectReferenceValue = boxPrefab;
        boardSo.FindProperty("fxLayer").objectReferenceValue = fxObj.GetComponent<RectTransform>();
        boardSo.ApplyModifiedPropertiesWithoutUndo();

        // Level controller
        var level = canvasObj.AddComponent<LevelController>();
        var levelSo = new SerializedObject(level);
        levelSo.FindProperty("wheel").objectReferenceValue = wheel;
        levelSo.FindProperty("board").objectReferenceValue = board;
        levelSo.FindProperty("previewText").objectReferenceValue = previewTxt;
        levelSo.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(btn.onClick, level.OnShuffleClicked);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasObj;
        Debug.Log("Letter wheel built! Save the scene, then press Play in Simulator mode.");
    }

    private static RectTransform CreateNodePrefab()
    {
        var node = new GameObject("LetterNode", typeof(RectTransform), typeof(Image));
        ((RectTransform)node.transform).sizeDelta = new Vector2(140, 140);
        node.GetComponent<Image>().sprite = Circle();

        var letObj = CreateUIObject("Letter", node.transform);
        StretchFull(letObj);
        var letTxt = letObj.AddComponent<TextMeshProUGUI>();
        letTxt.text = "A";
        letTxt.fontSize = 72;
        letTxt.fontStyle = FontStyles.Bold;
        letTxt.alignment = TextAlignmentOptions.Center;

        var prefab = PrefabUtility.SaveAsPrefabAsset(node, NodePrefabPath);
        Object.DestroyImmediate(node);
        return (RectTransform)prefab.transform;
    }

    private static RectTransform CreateBoxPrefab()
    {
        var box = new GameObject("LetterBox", typeof(RectTransform), typeof(Image));
        ((RectTransform)box.transform).sizeDelta = new Vector2(90, 90);
        var img = box.GetComponent<Image>();
        img.sprite = RoundedBox();
        img.type = Image.Type.Sliced; // corners keep their shape at any box size

        var letObj = CreateUIObject("Letter", box.transform);
        StretchFull(letObj);
        var letTxt = letObj.AddComponent<TextMeshProUGUI>();
        letTxt.text = "A";
        letTxt.fontSize = 56;
        letTxt.fontStyle = FontStyles.Bold;
        letTxt.alignment = TextAlignmentOptions.Center;

        var prefab = PrefabUtility.SaveAsPrefabAsset(box, BoxPrefabPath);
        Object.DestroyImmediate(box);
        return (RectTransform)prefab.transform;
    }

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
