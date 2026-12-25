using System;
using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[Serializable]
public class LevelProgress
{
    public string levelId;
    public string signature; // LevelData.Signature when this progress was made
    public List<string> foundWords = new List<string>();
    public List<string> bonusWords = new List<string>();
    public List<int> revealedCells = new List<int>(); // letters shown by hints, as layout cell indices
    public bool completed;
}

[Serializable]
public class WheelState
{
    public int owedLevelSpins;    // earned on levels 5, 10 (first completion), not spun yet
    public int owedWorldSpins;    // earned on a world's last level, not spun yet
    public string lastDailySpin = ""; // local day of the last daily spin, WheelSpin.DayKey
    public bool welcomeSpun;      // the first spin ever is the labelled welcome prize
}

[Serializable]
public class DailyState
{
    public List<string> doneDays = new List<string>(); // WheelSpin.DayKey of each day the daily puzzle was done
    public int bestStreak;
}

[Serializable]
public class LanguageWords
{
    public string code;
    public List<string> words = new List<string>(); // upper case, in the order found
}

[Serializable]
public class ProgressData
{
    public const int StartingCoins = 100;
    // 1: coins ×10 (Hint 5 → 50), so the fortune wheel's prizes fit. Older saves are converted on load.
    public const int CurrentVersion = 1;

    // JsonUtility runs these initializers before reading the file, so a field missing from an
    // older save keeps its initial value: version 0, and existing saves keep their coin balance.
    public int version;
    public int coins = StartingCoins; // a brand-new save starts with enough for a couple of hints
    public int hintStock;             // free Hint and Pick uses won on the fortune wheel
    public int pickStock;
    public WheelState wheel = new WheelState();
    public DailyState daily = new DailyState();
    public List<LevelProgress> levels = new List<LevelProgress>();
    public List<LanguageWords> collection = new List<LanguageWords>(); // every word ever found (WordCollection)
    public bool earlierWordsCollected; // words from before the collection existed were added
}

/// <summary>
/// Saves per-level progress and the coin balance as JSON in Application.persistentDataPath, the folder that
/// survives app updates on iOS and Android. Loaded on first use and cached in memory.
/// </summary>
public static partial class ProgressStore
{
    // Reset on every Play (domain reload is disabled), so the file is re-read.
    [AutoStaticsCleanup] private static ProgressData data;

    /// <summary>Coins for buying hints; shared by all levels. Call Save after changing it.</summary>
    public static int Coins
    {
        get { Load(); return data.coins; }
        set { Load(); data.coins = value; }
    }

    /// <summary>Free hints won on the wheel, used before coins. Call Save after changing them.</summary>
    public static int HintStock
    {
        get { Load(); return data.hintStock; }
        set { Load(); data.hintStock = value; }
    }

    public static int PickStock
    {
        get { Load(); return data.pickStock; }
        set { Load(); data.pickStock = value; }
    }

    /// <summary>Fortune-wheel spins owed and the daily spin's day (see FortuneWheel). Call Save after changing it.</summary>
    public static WheelState Wheel
    {
        get { Load(); return data.wheel; }
    }

    /// <summary>Daily puzzles done and the best streak (see DailyPuzzle). Call Save after changing it.</summary>
    public static DailyState Daily
    {
        get { Load(); return data.daily; }
    }

    /// <summary>The words found in a language, for WordCollection. Call Save after changing it.</summary>
    public static List<string> WordsOf(string languageCode)
    {
        Load();
        LanguageWords entry = data.collection.Find(c => c.code == languageCode);
        if (entry == null) data.collection.Add(entry = new LanguageWords { code = languageCode });
        return entry.words;
    }

    public static bool EarlierWordsCollected
    {
        get { Load(); return data.earlierWordsCollected; }
        set { Load(); data.earlierWordsCollected = value; }
    }

    /// <summary>Levels completed in any language (daily puzzles don't count).</summary>
    public static int CompletedCount
    {
        get { Load(); return data.levels.FindAll(l => l.completed && !l.levelId.StartsWith(DailyPuzzle.IdPrefix)).Count; }
    }

    /// <summary>True if level number N (from 1) is completed in any language (level ids end in "-NNN").</summary>
    public static bool CompletedInAnyLanguage(int levelNumber)
    {
        Load();
        string suffix = $"-{levelNumber:000}";
        return data.levels.Exists(l => l.completed && l.levelId.EndsWith(suffix) && !l.levelId.StartsWith(DailyPuzzle.IdPrefix));
    }

    /// <summary>Drops the progress of every daily puzzle but this one, so old days don't pile up.</summary>
    public static void ForgetOtherDailies(LevelData keep)
    {
        Load();
        data.levels.RemoveAll(l => l.levelId.StartsWith(DailyPuzzle.IdPrefix) && l.levelId != keep.name);
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, "progress.json");

    /// <summary>
    /// Progress for a level, or null if it has never been played. Progress saved for a
    /// different version of the level (its words were changed) counts as never played.
    /// </summary>
    public static LevelProgress Find(LevelData level)
    {
        Load();
        LevelProgress progress = data.levels.Find(l => l.levelId == level.name);
        return progress != null && progress.signature == level.Signature ? progress : null;
    }

    public static LevelProgress GetOrCreate(LevelData level)
    {
        LevelProgress progress = Find(level);
        if (progress == null)
        {
            data.levels.RemoveAll(l => l.levelId == level.name); // drop stale progress
            progress = new LevelProgress { levelId = level.name, signature = level.Signature };
            data.levels.Add(progress);
        }
        return progress;
    }

    public static void Save()
    {
        if (data == null) return;
        File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
    }

    public static void DeleteAll()
    {
        data = null;
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    private static void Load()
    {
        if (data != null) return;
        try
        {
            if (File.Exists(FilePath))
                data = JsonUtility.FromJson<ProgressData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Couldn't read saved progress, starting fresh: {e.Message}");
        }
        data ??= new ProgressData { version = ProgressData.CurrentVersion };

        // Saves from older versions: convert, and make sure newer fields are never null.
        if (data.version < 1) data.coins *= 10; // the ×10 economy
        data.version = ProgressData.CurrentVersion;
        data.wheel ??= new WheelState();
        data.wheel.lastDailySpin ??= "";
        data.daily ??= new DailyState();
        data.daily.doneDays ??= new List<string>();
        data.collection ??= new List<LanguageWords>();
        foreach (LanguageWords entry in data.collection) entry.words ??= new List<string>();
        foreach (LevelProgress level in data.levels)
        {
            level.foundWords ??= new List<string>();
            level.bonusWords ??= new List<string>();
            level.revealedCells ??= new List<int>();
        }
    }
}
