using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------- what goes into the save file ----------

[Serializable] public class SaveItem { public int id; public int count; }
[Serializable] public class SaveTree { public int id; public int x; public int z; }   // tree ID + grid cell
[Serializable] public class SaveLevel { public string scene; public List<SaveTree> trees = new List<SaveTree>(); }

[Serializable]
public class SaveData
{
    public int version = 1;
    public float money;
    public List<SaveItem> inventory = new List<SaveItem>();
    public List<int> unlockedLevels = new List<int>();
    public int eventIntervalLevel;
    public int incomeLevel;
    public int restLevel;
    public int tutorialStage;
    public List<SaveLevel> levels = new List<SaveLevel>();
}

// Saves and loads PlayerData plus each level's placed trees as one JSON file on the device.
// Loads automatically before the first scene. Nothing needs to be added to the scene for that.
public static class SaveSystem
{
    public const float AutosaveSeconds = 600f;       // 10 minutes
    private const int CurrentVersion = 1;
    private const float RequestDelay = 1f;           // RequestSave() waits this long so several requests become one write

    // trees of every level, kept in memory so saving one level never wipes the others
    private static readonly Dictionary<string, List<SaveTree>> levelTrees = new Dictionary<string, List<SaveTree>>();
    private static bool saveRequested;
    private static float saveDueTime;

    private static string FilePath { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }
    private static string TempPath { get { return FilePath + ".tmp"; } }
    private static string BackupPath { get { return FilePath + ".bak"; } }

    // ---------- startup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        Load();

        // a hidden object that survives scene changes: autosave timer + save on app pause/quit
        GameObject go = new GameObject("SaveRunner");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<SaveRunner>();
    }

    // ---------- loading ----------

    public static void Load()
    {
        levelTrees.Clear();

        SaveData data = ReadFile(FilePath);
        if (data == null) data = ReadFile(BackupPath);   // main file missing or damaged: try the backup
        if (data == null) return;                        // no save: new game, PlayerData keeps its defaults

        PlayerData.Money = data.money;
        PlayerData.MoneyInitialised = true;              // loaded values count: don't hand out starting money again

        PlayerData.Inventory.Clear();
        foreach (SaveItem item in data.inventory)
            if (item.count > 0) PlayerData.Inventory[item.id] = item.count;
        PlayerData.InventoryInitialised = true;

        PlayerData.UnlockedLevels.Clear();
        PlayerData.UnlockedLevels.Add(PlayerData.MeadowScene);
        foreach (int scene in data.unlockedLevels) PlayerData.UnlockedLevels.Add(scene);

        PlayerData.EventIntervalLevel = data.eventIntervalLevel;
        PlayerData.IncomeLevel = data.incomeLevel;
        PlayerData.RestLevel = data.restLevel;
        PlayerData.TutorialStage = data.tutorialStage;

        foreach (SaveLevel level in data.levels)
            levelTrees[level.scene] = level.trees;

        Debug.Log("SaveSystem: loaded " + FilePath);
    }

    private static SaveData ReadFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            return (data != null && data.version >= 1) ? data : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: couldn't read " + path + " (" + e.Message + ")");
            return null;
        }
    }

    // ---------- saving ----------

    public static void Save()
    {
        saveRequested = false;

        // Nothing has been set up yet (player only sat in a menu): saving now would write
        // zero money and no trees over the real starting values.
        if (!PlayerData.MoneyInitialised || !PlayerData.InventoryInitialised) return;

        try
        {
            string json = JsonUtility.ToJson(Collect(), true);
            WriteSafely(json);
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: save failed: " + e);
        }
    }

    // Asks for a save in about a second. Use after purchases and upgrades.
    public static void RequestSave()
    {
        saveRequested = true;
        saveDueTime = Time.unscaledTime + RequestDelay;
    }

    // Called every frame by SaveRunner.
    public static void Tick()
    {
        if (saveRequested && Time.unscaledTime >= saveDueTime) Save();
    }

    private static SaveData Collect()
    {
        SnapshotCurrentLevel();

        SaveData data = new SaveData();
        data.version = CurrentVersion;
        data.money = PlayerData.Money;

        foreach (KeyValuePair<int, int> kv in PlayerData.Inventory)
            if (kv.Value > 0) data.inventory.Add(new SaveItem { id = kv.Key, count = kv.Value });

        data.unlockedLevels.AddRange(PlayerData.UnlockedLevels);
        data.eventIntervalLevel = PlayerData.EventIntervalLevel;
        data.incomeLevel = PlayerData.IncomeLevel;
        data.restLevel = PlayerData.RestLevel;
        data.tutorialStage = PlayerData.TutorialStage;

        foreach (KeyValuePair<string, List<SaveTree>> kv in levelTrees)
            data.levels.Add(new SaveLevel { scene = kv.Key, trees = kv.Value });

        return data;
    }

    // Writes to a temp file first, keeps the previous save as a backup, then swaps the new one in,
    // so being killed mid-save can't leave you without a good file.
    private static void WriteSafely(string json)
    {
        File.WriteAllText(TempPath, json);
        if (File.Exists(FilePath))
        {
            File.Copy(FilePath, BackupPath, true);
            File.Delete(FilePath);
        }
        File.Move(TempPath, FilePath);
    }

    // ---------- per-level trees ----------

    private static void SnapshotCurrentLevel()
    {
        LevelSaveLoader loader = LevelSaveLoader.Current;
        if (loader == null) return;                     // not in a gameplay level (e.g. a menu)
        levelTrees[SceneManager.GetActiveScene().name] = loader.Snapshot();
    }

    // Trees saved for this level (empty list if none).
    public static List<SaveTree> GetTrees(string sceneName)
    {
        List<SaveTree> list;
        return levelTrees.TryGetValue(sceneName, out list) ? new List<SaveTree>(list) : new List<SaveTree>();
    }

    // Forget every level's trees (Ultimate Destruction).
    public static void ClearAllLevelTrees()
    {
        levelTrees.Clear();
    }

    // ---------- wiping ----------

    private static void DeleteFiles()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
        if (File.Exists(TempPath)) File.Delete(TempPath);
        if (File.Exists(BackupPath)) File.Delete(BackupPath);
    }

    // For a future player-facing "New Game" / "Delete progress" button. Returns to a brand-new game
    // the next time a level loads.
    public static void DeleteSave()
    {
        DeleteFiles();
        levelTrees.Clear();
        PlayerData.ResetAll();
    }

#if UNITY_EDITOR
    // Tools > Save System > ... (use these while NOT in Play mode)
    [UnityEditor.MenuItem("Tools/Save System/Delete Save File")]
    private static void EditorDeleteSave()
    {
        DeleteFiles();
        Debug.Log("SaveSystem: deleted save files in " + Application.persistentDataPath);
    }

    [UnityEditor.MenuItem("Tools/Save System/Show Save Folder")]
    private static void EditorShowFolder()
    {
        UnityEditor.EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
#endif
}