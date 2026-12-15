using System.Collections.Generic;

// Data that must survive scene changes (levels 2-5, menus, etc).
// A static class lives for the whole play session, so it needs no GameObject and no
// DontDestroyOnLoad. Per-scene managers (MoneyManager, InventorySystem, Shop,
// UpgradeManager) read and write it, and keep their own scene-specific UI references.
public static class PlayerData
{
    public const int MeadowScene = 2;         // always unlocked
    public const int TutorialDone = 6;

    public static float Money;
    public static bool MoneyInitialised;      // starting money is applied only once per session

    // tree ID -> how many the player owns
    public static readonly Dictionary<int, int> Inventory = new Dictionary<int, int>();
    public static bool InventoryInitialised;  // starting stock is applied only once per session

    // build-index of every level the player can enter
    public static readonly HashSet<int> UnlockedLevels = new HashSet<int> { MeadowScene };

    // how many times each upgrade has been bought (0 = never)
    public static int EventIntervalLevel;
    public static int IncomeLevel;
    public static int RestLevel;

    // [NEW] 0 = not started, 1..5 = checkpoints inside the Meadow tutorial, 6 = finished or skipped.
    // Ultimate Destruction does NOT reset this.
    public static int TutorialStage;

    public static bool IsLevelUnlocked(int sceneIndex) { return UnlockedLevels.Contains(sceneIndex); }
    public static void UnlockLevel(int sceneIndex) { UnlockedLevels.Add(sceneIndex); }

    // Call from a "New Game" button to wipe progress (starting money/stock are given again,
    // and the tutorial runs again).
    public static void ResetAll()
    {
        Money = 0f;
        MoneyInitialised = false;
        Inventory.Clear();
        InventoryInitialised = false;
        TutorialStage = 0;
        ResetCommon();
    }

    // Ultimate Destruction: wipe everything but do NOT hand out starting money/stock again.
    public static void ResetProgress(float moneyAfterReset)
    {
        Money = moneyAfterReset;
        MoneyInitialised = true;
        Inventory.Clear();
        InventoryInitialised = true;
        ResetCommon();
    }

    private static void ResetCommon()
    {
        UnlockedLevels.Clear();
        UnlockedLevels.Add(MeadowScene);
        EventIntervalLevel = 0;
        IncomeLevel = 0;
        RestLevel = 0;
    }
}