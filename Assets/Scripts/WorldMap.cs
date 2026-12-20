using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The world map (the menu's Levels page): a banner per world, each in its own colours.
/// Finished worlds show as banners (tap to open their path and replay a level), the current
/// world is open with its levels on a zig-zag path, and later worlds are locked.
/// Requirements: content is the ScrollRect's content, with a VerticalLayoutGroup and a
/// ContentSizeFitter, so opening a path makes the list longer.
/// </summary>
public class WorldMap : MonoBehaviour
{
    // Path layout, from the drafts (× 4.5): nodes zig-zag {-1, 0, 1, 0} × 225 across, 162 apart.
    private static readonly float[] ZigZag = { -1f, 0f, 1f, 0f };
    private const float ZigZagWidth = 225f;
    private const float Step = 162f;
    private const float PathPadding = 110f;  // above the first node and below the last
    private const float NodeSize = 144f;
    private const float CurrentNodeSize = 198f;

    [SerializeField] private ThemeCatalog themes;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform content;
    [SerializeField] private WorldBanner bannerPrefab;
    [SerializeField] private MapNode nodePrefab;

    private RectTransform currentNode; // scrolled into view when the map opens

    /// <summary>Fills the map; play is called with a level index when a node is tapped.</summary>
    public void Build(LevelCatalog catalog, int currentIndex, Action<int> play)
    {
        foreach (Transform child in content) Destroy(child.gameObject);
        currentNode = null;

        int perWorld = ThemeCatalog.LevelsPerWorld;
        int worldCount = (catalog.Count + perWorld - 1) / perWorld;
        // With every level done there's no current level: the last world is open.
        int currentWorld = ThemeCatalog.WorldOf(Mathf.Min(currentIndex, catalog.Count - 1));

        for (int world = 0; world < worldCount; world++)
        {
            int first = world * perWorld;
            int last = Mathf.Min(first + perWorld, catalog.Count) - 1;
            ThemePalette palette = themes.ForLevel(first);

            var done = new bool[last - first + 1];
            int doneCount = 0;
            for (int i = first; i <= last; i++)
            {
                done[i - first] = ProgressStore.Find(catalog[i])?.completed ?? false;
                if (done[i - first]) doneCount++;
            }
            bool locked = world > currentWorld && !TestMode.Enabled;

            WorldBanner banner = Instantiate(bannerPrefab, content);
            banner.name = $"World_{palette.key}";
            string subtitle = locked
                ? Strings.Get("world_locked", themes.ForLevel(first - perWorld).DisplayName)
                : Strings.Get("world_levels", first + 1, last + 1);
            banner.Set(palette, subtitle, $"{doneCount}/{done.Length}", doneCount == done.Length, locked);
            if (locked)
            {
                banner.Button.interactable = false;
                continue;
            }

            GameObject path = BuildPath(palette, first, done, currentIndex, play);
            path.SetActive(world == currentWorld);
            banner.Button.onClick.AddListener(() => path.SetActive(!path.activeSelf));
        }
    }

    /// <summary>Scrolls so the current level's node is in the middle (call once the page is visible).</summary>
    public void ScrollToCurrent()
    {
        // Layout groups only resize at the end of the frame; run them now so positions are real.
        Canvas.ForceUpdateCanvases();
        if (currentNode == null) return;

        float viewport = scroll.viewport.rect.height;
        float nodeY = -content.InverseTransformPoint(currentNode.position).y; // distance below the content's top
        float maxScroll = Mathf.Max(0f, content.rect.height - viewport);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(nodeY - viewport / 2f, 0f, maxScroll));
    }

    private GameObject BuildPath(ThemePalette palette, int first, bool[] done, int currentIndex, Action<int> play)
    {
        var pathObj = new GameObject("Path", typeof(RectTransform));
        var pathRect = (RectTransform)pathObj.transform;
        pathRect.SetParent(content, false);
        pathObj.AddComponent<LayoutElement>().preferredHeight = PathPadding * 2f + Step * (done.Length - 1);

        // The line joining the nodes; first so it draws behind them. It fills the path (the
        // scroll mask hides graphics whose rect is out of view, so the rect must span the line)
        // and its pivot is the path's top centre, the same origin as the nodes' positions.
        var lineObj = new GameObject("Line", typeof(RectTransform));
        var lineRect = (RectTransform)lineObj.transform;
        lineRect.SetParent(pathRect, false);
        lineRect.anchorMin = Vector2.zero;
        lineRect.anchorMax = Vector2.one;
        lineRect.pivot = new Vector2(0.5f, 1f);
        lineRect.offsetMin = lineRect.offsetMax = Vector2.zero;
        var line = lineObj.AddComponent<UILineGraphic>();
        line.raycastTarget = false;
        line.color = palette.tileEmptyBorder;
        line.Thickness = 14f;

        var points = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i < done.Length; i++)
        {
            int levelIndex = first + i;
            var position = new Vector2(ZigZag[i % ZigZag.Length] * ZigZagWidth, -(PathPadding + Step * i));
            points.Add(position);

            MapNode.State state = done[i] ? MapNode.State.Done
                : levelIndex == currentIndex ? MapNode.State.Current
                : TestMode.Enabled ? MapNode.State.Open
                : MapNode.State.Locked;
            MapNode node = Instantiate(nodePrefab, pathRect);
            node.name = $"Level_{levelIndex + 1}";
            var nodeRect = (RectTransform)node.transform;
            nodeRect.anchorMin = nodeRect.anchorMax = new Vector2(0.5f, 1f);
            nodeRect.anchoredPosition = position;
            node.Set(levelIndex + 1, state, palette, state == MapNode.State.Current ? CurrentNodeSize : NodeSize);
            node.Button.onClick.AddListener(() => play(levelIndex));
            if (state == MapNode.State.Current) currentNode = nodeRect;
        }
        line.SetPoints(points);
        return pathObj;
    }
}
