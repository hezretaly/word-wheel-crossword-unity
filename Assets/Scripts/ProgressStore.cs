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
    public bool completed;
}

[Serializable]
public class ProgressData
{
    public List<LevelProgress> levels = new List<LevelProgress>();
}

/// <summary>
/// Saves per-level progress as JSON in Application.persistentDataPath, the folder that
/// survives app updates on iOS and Android. Loaded on first use and cached in memory.
/// </summary>
public static partial class ProgressStore
{
    // Reset on every Play (domain reload is disabled), so the file is re-read.
    [AutoStaticsCleanup] private static ProgressData data;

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
        data ??= new ProgressData();

        // Saves from older versions lack newer fields; make sure lists are never null.
        foreach (LevelProgress level in data.levels)
        {
            level.foundWords ??= new List<string>();
            level.bonusWords ??= new List<string>();
        }
    }
}
