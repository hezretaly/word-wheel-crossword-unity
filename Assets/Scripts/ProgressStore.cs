using System;
using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[Serializable]
public class LevelProgress
{
    public string levelId;
    public List<string> foundWords = new List<string>();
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

    /// <summary>Progress for a level, or null if it has never been played.</summary>
    public static LevelProgress Find(string levelId)
    {
        Load();
        return data.levels.Find(l => l.levelId == levelId);
    }

    public static LevelProgress GetOrCreate(string levelId)
    {
        LevelProgress progress = Find(levelId);
        if (progress == null)
        {
            progress = new LevelProgress { levelId = levelId };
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
    }
}
