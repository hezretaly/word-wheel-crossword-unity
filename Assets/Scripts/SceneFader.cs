using System.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scene changes with a short fade: SceneFader.Load(GameSession.GameScene). Fades a
/// full-screen cover in, loads the scene, then fades it out again. Creates itself on first
/// use and survives scene loads; taps are blocked while it runs. The cover takes the
/// leaving scene's world background colour, so a dark world doesn't flash light.
/// </summary>
public partial class SceneFader : MonoBehaviour
{
    private const float FadeSeconds = 0.18f;
    private static readonly Color CoverColor = new Color(0.95f, 0.96f, 0.97f); // when a scene has no theme

    [AutoStaticsCleanup] private static SceneFader instance;

    private CanvasGroup group;
    private Image cover;
    private bool busy;

    public static void Load(string scene)
    {
        if (instance == null) instance = Create();
        if (!instance.busy) instance.StartCoroutine(instance.FadeAndLoad(scene));
    }

    private static SceneFader Create()
    {
        var root = new GameObject("SceneFader", typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // above every scene canvas

        var cover = new GameObject("Cover", typeof(RectTransform), typeof(Image));
        cover.transform.SetParent(root.transform, false);
        var rect = (RectTransform)cover.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var fader = root.AddComponent<SceneFader>();
        fader.cover = cover.GetComponent<Image>();
        fader.group = root.GetComponent<CanvasGroup>();
        fader.group.alpha = 0f;
        fader.group.blocksRaycasts = false;
        return fader;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private IEnumerator FadeAndLoad(string scene)
    {
        busy = true;
        group.blocksRaycasts = true; // no taps on a scene that's about to go away
        ThemeApplier theme = FindFirstObjectByType<ThemeApplier>();
        cover.color = theme != null && theme.Current != null ? theme.Current.background : CoverColor;
        yield return Fade(0f, 1f);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return Fade(1f, 0f);
        group.blocksRaycasts = false;
        busy = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeSeconds);
            yield return null;
        }
        group.alpha = to;
    }
}
