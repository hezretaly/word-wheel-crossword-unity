using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The menu's daily-puzzle card (from the drafts): the date, the streak, this week Monday to
/// Sunday (done days filled with a check, a missed day the streak freeze forgave with a
/// snowflake, today ringed, the rest faint) and the Play button,
/// which shows the countdown to the next puzzle once today's is done, or the level that opens
/// it. MenuController refreshes it; the week's colours come from the world's palette.
/// </summary>
public class DailyCard : MonoBehaviour, IThemed
{
    [SerializeField] private TMP_Text dateText;
    [SerializeField] private GameObject streakChip; // hidden without a streak
    [SerializeField] private TMP_Text streakText;
    [SerializeField] private TMP_Text[] dayLabels;  // 7 each, Monday first
    [SerializeField] private Image[] dayRings;
    [SerializeField] private Image[] dayDiscs;
    [SerializeField] private Image[] dayChecks;
    [SerializeField] private Image[] dayFreezes;
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text playLabel;

    private ThemePalette palette;

    public void ApplyTheme(ThemePalette palette) => this.palette = palette;

    /// <summary>available: the language has a daily pool; started: today's puzzle has found words.</summary>
    public void Refresh(bool available, bool started)
    {
        DateTime today = DateTime.Now;
        dateText.text = DailyPuzzle.FormatDate(today);
        int streak = DailyPuzzle.Streak;
        streakChip.SetActive(streak > 0);
        streakText.text = streak.ToString();

        HashSet<string> frozen = DailyPuzzle.FrozenDays;
        string[] letters = Strings.Get("weekdays_short").Split(',');
        DateTime monday = DailySchedule.WeekStart(today);
        for (int i = 0; i < 7; i++)
        {
            DateTime day = monday.AddDays(i);
            string key = WheelSpin.DayKey(day);
            bool done = DailyPuzzle.IsDone(key);
            bool forgiven = frozen.Contains(key);
            bool isToday = day == today.Date;
            dayLabels[i].text = letters[i];
            dayLabels[i].color = WithAlpha(palette.text, isToday ? 1f : 0.6f);
            dayRings[i].color = isToday && !done ? palette.select : Color.clear;
            dayDiscs[i].color = done ? palette.select
                : forgiven ? palette.tileEmptyBorder
                : isToday ? palette.tileEmpty
                : WithAlpha(palette.tileEmptyBorder, 0.6f);
            dayChecks[i].gameObject.SetActive(done);
            dayChecks[i].color = palette.selectText;
            dayFreezes[i].gameObject.SetActive(forgiven);
            dayFreezes[i].color = palette.select;
        }

        playButton.interactable = available && DailyPuzzle.CanPlayToday;
        if (!DailyPuzzle.Unlocked) playLabel.text = MenuController.UnlockProgress(DailyPuzzle.UnlockLevels);
        else if (!DailyPuzzle.CanPlayToday) playLabel.text = Strings.Get("daily_next", WheelPanel.Countdown(DailyPuzzle.UntilNext));
        else playLabel.text = Strings.Get(started ? "daily_continue" : "daily_play");
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
