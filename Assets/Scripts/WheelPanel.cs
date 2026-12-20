using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The fortune-wheel card, for the daily, level or world wheel (FortuneWheel has the rules).
/// The slices are equal in size, so an Odds link lists each prize's real chance. Spin picks
/// and saves the prize first, then the wheel speeds up, slows down and stops on it, ticking
/// as each slice edge passes the pointer. The main button then collects and closes.
/// Starts inactive; Show() activates it. The dimmer closes it, except mid-spin.
/// </summary>
public class WheelPanel : MonoBehaviour, IThemed
{
    // Speeds up for RampTime, then slows to a stop over SlowTime: the slow-down's suspense
    // is what makes a spin exciting (see the plan).
    private const float RampTime = 0.6f;
    private const float SlowTime = 3.6f;
    private const int Turns = 5;
    private const float MaxStopOffset = 0.42f; // stops anywhere in its slice except right at an edge
    private const float MinTickGap = 0.04f;    // at top speed edges pass faster than ticks can sound
    private const float MinHapticGap = 0.12f;  // taps only once edges pass slowly enough to feel each one

    [Header("References")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text subtitle;  // the welcome label, or the daily countdown
    [SerializeField] private RectTransform wheel; // turns; the slices and their labels are made inside it
    [SerializeField] private RectTransform pointer; // pivot at its top, so it flicks from there
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button mainButton;  // Spin, then Collect
    [SerializeField] private TMP_Text mainLabel;
    [SerializeField] private GameObject oddsButton;
    [SerializeField] private GameObject oddsPanel;
    [SerializeField] private TMP_Text oddsText;
    [SerializeField] private ConfettiBurst confetti;

    [Header("Art")]
    [SerializeField] private Sprite sliceSprite; // a circle; Image's radial fill cuts one slice from it
    [SerializeField] private Sprite coinIcon;
    [SerializeField] private Sprite hintIcon;
    [SerializeField] private Sprite pickIcon;

    [Header("Tables")]
    [SerializeField] private WheelTable dailyTable;
    [SerializeField] private WheelTable levelTable;
    [SerializeField] private WheelTable worldTable;

    /// <summary>Raised when the card closes, so the scene can update coins and buttons.</summary>
    public event Action Closed;

    private ThemePalette palette;
    private WheelKind kind;
    private WheelTable table;
    private WheelSlice[] slices; // as shown, with this week's top prize; the spin pays from the same
    private readonly List<RectTransform> labels = new List<RectTransform>();
    private bool spinning;
    private bool spun; // the prize is showing; the main button now closes

    public void ApplyTheme(ThemePalette palette) => this.palette = palette;

    public void Show(WheelKind kind)
    {
        this.kind = kind;
        table = kind switch
        {
            WheelKind.Daily => dailyTable,
            WheelKind.Level => levelTable,
            _ => worldTable,
        };
        title.text = Strings.Get(kind switch
        {
            WheelKind.Daily => "wheel_daily",
            WheelKind.Level => "wheel_level",
            _ => "wheel_world",
        });

        slices = table.SlicesFor(DateTime.Now);
        BuildSlices();
        FillOdds();
        wheel.localEulerAngles = Vector3.zero;
        pointer.localEulerAngles = Vector3.zero;
        spun = false;
        resultText.text = "";
        oddsPanel.SetActive(false);
        oddsButton.SetActive(true);
        mainLabel.text = Strings.Get("wheel_spin");
        Refresh();

        gameObject.SetActive(true);
        StartCoroutine(Tween.Run(0.2f, p =>
        {
            group.alpha = p;
            card.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, p);
        }));
    }

    /// <summary>Hours, minutes and seconds, e.g. "5:07:09" (the same in every language).</summary>
    public static string Countdown(TimeSpan time) => $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}";

    private void Update()
    {
        // While a used-up daily wheel is open, its countdown runs and Spin wakes at midnight.
        if (!spinning && !spun && kind == WheelKind.Daily) Refresh();
    }

    private void Refresh()
    {
        bool canSpin = FortuneWheel.CanSpin(kind);
        mainButton.interactable = canSpin;
        if (canSpin)
        {
            // The rotating top prize, named so its change each week is noticed.
            if (FortuneWheel.IsWelcome) subtitle.text = Strings.Get("wheel_welcome");
            else if (table.featured.Length > 0) subtitle.text = Strings.Get("wheel_featured", FortuneWheel.PrizeText(slices[WheelSpin.Rarest(slices)]));
            else subtitle.text = "";
        }
        else subtitle.text = kind == WheelKind.Daily ? Strings.Get("wheel_next", Countdown(FortuneWheel.UntilDaily)) : "";
    }

    // ---------- Button hooks (wired by the builder) ----------

    public void OnMainClicked()
    {
        if (spinning) return;
        if (spun) Hide();
        else if (FortuneWheel.CanSpin(kind)) StartCoroutine(SpinRoutine());
    }

    public void OnDimmerClicked()
    {
        if (!spinning) Hide(); // an unspun spin stays owed; a won prize is already paid
    }

    public void OnOddsClicked()
    {
        if (!spinning) oddsPanel.SetActive(!oddsPanel.activeSelf);
    }

    private void Hide()
    {
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    // ---------- Spin ----------

    private IEnumerator SpinRoutine()
    {
        spinning = true;
        mainButton.interactable = false;
        oddsPanel.SetActive(false);
        oddsButton.SetActive(false);
        int index = FortuneWheel.Spin(kind, slices); // decided and saved before the wheel moves

        int count = slices.Length;
        float start = Mathf.Repeat(wheel.localEulerAngles.z, 360f);
        float stop = WheelSpin.StopRotation(index, count, start, Turns, UnityEngine.Random.Range(-MaxStopOffset, MaxStopOffset));
        float distance = start - stop;
        // Speed rises in a straight line over RampTime, then falls as (1 - t)³ over SlowTime.
        // The distance covered under that curve is maxSpeed × (RampTime/2 + SlowTime/4).
        float maxSpeed = distance / (RampTime / 2f + SlowTime / 4f);

        int edges = WheelSpin.EdgeCount(start, count);
        float lastTick = -1f;
        float kick = 0f; // the pointer's flick, 1 when an edge passes, easing back to 0
        for (float t = 0f; t < RampTime + SlowTime; t += Time.deltaTime)
        {
            float travelled = t < RampTime
                ? maxSpeed * t * t / (2f * RampTime)
                : maxSpeed * (RampTime / 2f + SlowTime / 4f * (1f - Mathf.Pow(1f - (t - RampTime) / SlowTime, 4f)));
            float rotation = start - travelled;
            wheel.localEulerAngles = new Vector3(0f, 0f, rotation);

            int nowEdges = WheelSpin.EdgeCount(rotation, count);
            if (nowEdges != edges)
            {
                edges = nowEdges;
                if (t - lastTick >= MinTickGap)
                {
                    if (t - lastTick >= MinHapticGap) Haptics.Light();
                    AudioManager.Play(Sound.WheelTick, UnityEngine.Random.Range(0.95f, 1.05f));
                    lastTick = t;
                    kick = 1f;
                }
            }
            // The slices move right under the pointer, so an edge pushes its tip right (counter-clockwise).
            kick = Mathf.Max(0f, kick - Time.deltaTime * 8f);
            pointer.localEulerAngles = new Vector3(0f, 0f, 18f * kick);
            yield return null;
        }
        wheel.localEulerAngles = new Vector3(0f, 0f, stop);
        pointer.localEulerAngles = Vector3.zero;

        spinning = false;
        spun = true;
        subtitle.text = "";
        resultText.text = FortuneWheel.PrizeText(slices[index]);
        mainLabel.text = Strings.Get("wheel_collect");
        mainButton.interactable = true;
        AudioManager.Play(Sound.WheelPrize);
        Haptics.Heavy();
        confetti.Burst();

        RectTransform label = labels[index];
        yield return Tween.Run(0.35f, p =>
        {
            label.localScale = Vector3.one * Mathf.Lerp(1f, 1.2f, p);
            resultText.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, p);
        });
    }

    // ---------- Building the wheel ----------

    private void BuildSlices()
    {
        foreach (Transform child in wheel) Destroy(child.gameObject);
        labels.Clear();

        int count = slices.Length;
        float sliceAngle = 360f / count;
        float radius = wheel.rect.width / 2f;
        int rarest = WheelSpin.Rarest(slices);

        for (int i = 0; i < count; i++)
        {
            WheelSlice slice = slices[i];
            // Slices alternate the world's two soft colours; the top prize gets its strong one.
            bool top = i == rarest;
            Color fill = top ? palette.tileFilled : i % 2 == 0 ? palette.tileEmpty : palette.tileEmptyBorder;
            Color ink = top ? palette.tileFilledText : palette.text;

            // A whole circle filled clockwise from the top for one slice's angle, then turned into place.
            Image sliceImage = NewChild<Image>($"Slice{i}", wheel, Vector2.zero);
            RectTransform sliceRect = sliceImage.rectTransform;
            sliceRect.anchorMin = Vector2.zero;
            sliceRect.anchorMax = Vector2.one;
            sliceRect.sizeDelta = Vector2.zero;
            sliceRect.localEulerAngles = new Vector3(0f, 0f, -i * sliceAngle);
            sliceImage.sprite = sliceSprite;
            sliceImage.type = Image.Type.Filled;
            sliceImage.fillMethod = Image.FillMethod.Radial360;
            sliceImage.fillOrigin = (int)Image.Origin360.Top;
            sliceImage.fillClockwise = true;
            sliceImage.fillAmount = 1f / count;
            sliceImage.color = fill;
            sliceImage.raycastTarget = false;

            // The prize on the slice's middle line, reading outwards: the icon, then the amount.
            RectTransform label = NewChild<RectTransform>($"Label{i}", wheel, Vector2.zero);
            label.localEulerAngles = new Vector3(0f, 0f, -(i + 0.5f) * sliceAngle);

            Image icon = NewChild<Image>("Icon", label, new Vector2(84f, 84f));
            icon.rectTransform.anchoredPosition = new Vector2(0f, radius * 0.4f);
            icon.sprite = slice.kind switch
            {
                PrizeKind.Coins => coinIcon,
                PrizeKind.Hint => hintIcon,
                _ => pickIcon,
            };
            icon.color = ink;
            icon.raycastTarget = false;

            TextMeshProUGUI amount = NewChild<TextMeshProUGUI>("Amount", label, new Vector2(200f, 80f));
            amount.rectTransform.anchoredPosition = new Vector2(0f, radius * 0.68f);
            amount.font = resultText.font;
            amount.fontSize = 58f;
            amount.fontStyle = FontStyles.Bold;
            amount.alignment = TextAlignmentOptions.Center;
            amount.color = ink;
            amount.raycastTarget = false;
            amount.text = slice.amount.ToString();

            labels.Add(label);
        }
    }

    // Each prize and its chance, likeliest first.
    private void FillOdds()
    {
        var text = new StringBuilder();
        foreach (int i in Enumerable.Range(0, slices.Length).OrderByDescending(i => slices[i].weight))
        {
            float percent = WheelSpin.Chance(slices, i) * 100f;
            text.Append(FortuneWheel.PrizeText(slices[i]))
                .Append("<pos=78%>").Append(percent.ToString("0.#", CultureInfo.InvariantCulture)).Append("%\n");
        }
        oddsText.text = text.ToString().TrimEnd('\n');
    }

    private static T NewChild<T>(string name, Transform parent, Vector2 size) where T : Component
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        return typeof(T) == typeof(RectTransform) ? (T)(Component)rect : obj.AddComponent<T>();
    }
}
