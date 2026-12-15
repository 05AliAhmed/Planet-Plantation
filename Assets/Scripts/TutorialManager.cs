using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Runs the onboarding tutorial in the Meadow level, and the lighter "replay" walkthrough in any level.
//
// Interactive tutorial (only when "Run Interactive Tutorial" is ticked, i.e. Meadow):
//   Stage 1  highlight TREES -> plant all the starting trees
//   Stage 2  highlight Shop -> buy Bush trees (the shop closes by itself) 
//   Stage 3  "go plant the trees" -> plant them (nature events stay off until then)
//   Stage 4  when you can afford the first upgrade: UPG -> first upgrade -> Close
//   Stage 5  info steps: money box, event timer, final message
// The current stage is saved, so closing the app resumes at the start of that stage.
// Skip ends everything for good. Replay (StartWalkthrough) never changes the saved stage.
public class TutorialManager : MonoBehaviour
{
    [Header("Mode")]
    [Tooltip("Tick this only in the Meadow level. In other levels leave it off: they only offer the replay walkthrough.")]
    [SerializeField] private bool runInteractiveTutorial = true;

    [Header("Highlight targets (UI objects in this scene)")]
    [SerializeField] private RectTransform treesButton;          // bottom TREES button
    [SerializeField] private RectTransform shopButton;           // bottom Shop button
    [SerializeField] private RectTransform bushTreeButton;       // the Bush button inside the shop panel
    [SerializeField] private RectTransform upgradesButton;       // bottom UPG button
    [SerializeField] private RectTransform firstUpgradeBuyButton; // the BUY button of the first upgrade (time between events)
    [SerializeField] private RectTransform upgradesCloseButton;  // Close button of the upgrades panel
    [SerializeField] private RectTransform moneyBox;             // the money display
    [SerializeField] private RectTransform timerText;            // the event timer text

    [Header("Tutorial settings")]
    [SerializeField] private int bushTreeId;                     // Bush's ID in ObjDatabaseSO
    [SerializeField] private int bushTreesToBuy = 15;
    [Tooltip("Optional: the Settings panel, closed when the replay starts.")]
    [SerializeField] private PanelController settingsPanel;

    [Header("Messages")]
    [SerializeField] private string pickTreesMsg = "Pick trees to plant from here";
    [SerializeField] private string goPlantMsg = "Go plant the trees";
    [SerializeField] private string shopMsg = "You can buy trees and unlock new levels here";
    [Tooltip("{0} = bought so far, {1} = how many are needed")]
    [SerializeField] private string buyBushMsg = "Buy Bush trees: {0}/{1}";
    [SerializeField] private string upgradesMsg = "Buy upgrades here";
    [SerializeField] private string firstUpgradeMsg = "";        // empty = highlight only, no bubble
    [SerializeField] private string moneyMsg = "Currency here is in Oxygen O2";
    [SerializeField] private string timerMsg = "Timer before next event";
    [SerializeField] private string finalMsg = "Save the planet, don't let all the trees get destroyed. Enjoy the game!";
    [SerializeField] private string finishLabel = "Let's go";

    [Header("Look (placeholders, swap later)")]
    [SerializeField] private Sprite mascotSprite;
    [SerializeField] private Sprite bubbleSprite;
    [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.7f;
    [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.2f, 1f);

    private TutorialUI ui;
    private Coroutine routine;
    private bool running;
    private bool walkthrough;
    private bool nextPressed;

    private Button listenButton;
    private UnityAction listenAction;
    private bool targetClicked;

    private bool inventorySubscribed;
    private int bushBought;
    private int lastBushCount;

    private void Start()
    {
        if (!runInteractiveTutorial) return;
        if (PlayerData.TutorialStage >= PlayerData.TutorialDone) return;
        if (PlayerData.TutorialStage == 0) PlayerData.TutorialStage = 1;   // entered Meadow: the level-menu part is done
        BeginRoutine(RunInteractive());
    }

    private void OnDestroy()
    {
        StopListening();
        UnsubscribeInventory();
        GameState.TutorialBlocking = false;
        GameState.TutorialHoldsEvents = false;
    }

    // ---------- public: hook this to the "Replay Tutorial" button in Settings ----------

    public void StartWalkthrough()
    {
        if (running) return;                        // a tutorial is already on screen
        if (settingsPanel != null) settingsPanel.Close();
        walkthrough = true;
        GameState.TutorialHoldsEvents = true;       // no events while you're being shown around
        BeginRoutine(WalkthroughRoutine());
    }

    // ---------- the interactive tutorial ----------

    private IEnumerator RunInteractive()
    {
        yield return null;                          // let the other scripts finish their Start()
        yield return null;

        GameState.TutorialHoldsEvents = PlayerData.TutorialStage <= 3;

        if (PlayerData.TutorialStage <= 1) yield return Stage1();
        if (PlayerData.TutorialStage <= 2) yield return Stage2();
        if (PlayerData.TutorialStage <= 3) yield return Stage3();
        if (PlayerData.TutorialStage <= 4) yield return Stage4();
        if (PlayerData.TutorialStage <= 5) yield return Stage5();

        PlayerData.TutorialStage = PlayerData.TutorialDone;
        SaveSystem.RequestSave();
        EndTutorial();
    }

    // Stage 1: open the tree menu, then plant every tree you start with.
    private IEnumerator Stage1()
    {
        yield return StepPressTarget(treesButton, pickTreesMsg);

        ui.ShowMessageOnly(goPlantMsg);
        yield return new WaitUntil(() => TotalOwnedTrees() == 0);
        ui.HideStep();

        Advance(2);
    }

    // Stage 2: open the shop and buy Bush trees. Then the shop closes by itself.
    private IEnumerator Stage2()
    {
        yield return StepPressTarget(shopButton, shopMsg);

        InventorySystem inventory = InventorySystem.Instance;
        MoneyManager money = MoneyManager.Instance;
        ObjectData bush = inventory != null ? inventory.GetData(bushTreeId) : null;

        if (bush == null || bush.Price <= 0 || money == null || bushTreeButton == null)
        {
            Debug.LogError("TutorialManager: can't run the shop step. Check Bush Tree Id, its Price in the database, and the Bush button reference.", this);
            if (Shop.Instance != null) Shop.Instance.CloseShop();
            Advance(3);
            yield break;
        }

        // make sure the player can always afford what the tutorial asks for
        float needed = bush.Price * bushTreesToBuy;
        if (money.Money < needed) money.AddMoney(needed - money.Money, true);

        // count purchases through the inventory counter (it only goes up when something is bought)
        bushBought = 0;
        lastBushCount = inventory.TotalCount(bushTreeId);
        inventory.OnCountChanged += OnCountChanged;
        inventorySubscribed = true;

        yield return new WaitUntil(() => bushTreeButton.gameObject.activeInHierarchy);
        GameState.TutorialBlocking = true;
        ui.ShowStep(bushTreeButton, string.Format(buyBushMsg, 0, bushTreesToBuy), true, false, false);

        int shown = 0;
        while (bushBought < bushTreesToBuy)
        {
            if (bushBought != shown)
            {
                shown = bushBought;
                ui.SetMessage(string.Format(buyBushMsg, shown, bushTreesToBuy));
            }
            yield return null;
        }

        UnsubscribeInventory();
        ui.HideStep();
        GameState.TutorialBlocking = false;
        if (Shop.Instance != null) Shop.Instance.CloseShop();

        Advance(3);
    }

    // Stage 3: plant what you bought. Events stay off until then.
    private IEnumerator Stage3()
    {
        ui.ShowMessageOnly(goPlantMsg);
        yield return new WaitUntil(() => TotalOwnedTrees() == 0);
        ui.HideStep();

        GameState.TutorialHoldsEvents = false;      // the event countdown can start now
        Advance(4);
    }

    // Stage 4: once you can afford the first upgrade, show where to buy it.
    private IEnumerator Stage4()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        MoneyManager money = MoneyManager.Instance;

        if (upgrades == null || money == null || PlayerData.EventIntervalLevel >= 1)
        {
            Advance(5);                             // nothing to teach (already bought, or no upgrades in this scene)
            yield break;
        }

        yield return new WaitUntil(() => money.Money >= upgrades.GetPrice(UpgradeType.EventInterval) && !GameState.Placing);

        yield return StepPressTarget(upgradesButton, upgradesMsg);

        yield return new WaitUntil(() => firstUpgradeBuyButton != null && firstUpgradeBuyButton.gameObject.activeInHierarchy);
        GameState.TutorialBlocking = true;
        ui.ShowStep(firstUpgradeBuyButton, firstUpgradeMsg, true, false, false);
        yield return new WaitUntil(() => PlayerData.EventIntervalLevel >= 1);
        ui.HideStep();
        GameState.TutorialBlocking = false;

        yield return StepPressTarget(upgradesCloseButton, "");

        Advance(5);
    }

    // Stage 5: explain the money box and the event timer, then the final message.
    private IEnumerator Stage5()
    {
        yield return StepInfo(moneyBox, moneyMsg);
        yield return StepInfo(timerText, timerMsg);
        yield return StepInfo(null, finalMsg, finishLabel);
    }

    // ---------- the replay walkthrough (no actions required) ----------

    private IEnumerator WalkthroughRoutine()
    {
        yield return StepInfo(treesButton, pickTreesMsg);
        yield return StepInfo(shopButton, shopMsg);
        yield return StepInfo(upgradesButton, upgradesMsg);
        yield return StepInfo(moneyBox, moneyMsg);
        yield return StepInfo(timerText, timerMsg);
        yield return StepInfo(null, finalMsg, finishLabel);
        EndTutorial();
    }

    // ---------- step helpers ----------

    // Highlight an element and wait until the player presses it (the press still does its normal job).
    private IEnumerator StepPressTarget(RectTransform target, string message)
    {
        if (target == null)
        {
            Debug.LogError("TutorialManager: a highlight target isn't assigned, so this step was skipped.", this);
            yield break;
        }
        yield return new WaitUntil(() => target.gameObject.activeInHierarchy);

        Button button = target.GetComponent<Button>();
        if (button == null)
        {
            yield return StepInfo(target, message);     // nothing to press: continue with Next instead
            yield break;
        }

        targetClicked = false;
        listenButton = button;
        listenAction = () => targetClicked = true;
        button.onClick.AddListener(listenAction);

        GameState.TutorialBlocking = true;
        ui.ShowStep(target, message, true, false, false);
        yield return new WaitUntil(() => targetClicked);

        StopListening();
        ui.HideStep();
        GameState.TutorialBlocking = false;
    }

    // Highlight an element (or nothing) with a message, and wait for the Next button.
    private IEnumerator StepInfo(RectTransform target, string message, string nextLabel = null)
    {
        if (target != null) yield return new WaitUntil(() => target.gameObject.activeInHierarchy);

        GameState.TutorialBlocking = true;
        nextPressed = false;
        ui.ShowStep(target, message, true, true, true, nextLabel);
        yield return new WaitUntil(() => nextPressed);
        ui.HideStep();
        GameState.TutorialBlocking = false;
    }

    private static int TotalOwnedTrees()
    {
        int total = 0;
        foreach (int count in PlayerData.Inventory.Values) total += count;
        return total;
    }

    private void OnCountChanged(int id, int newCount)
    {
        if (id != bushTreeId) return;
        if (newCount > lastBushCount) bushBought += newCount - lastBushCount;   // went up = bought
        lastBushCount = newCount;                                               // went down = planted
    }

    private void Advance(int stage)
    {
        PlayerData.TutorialStage = stage;
        SaveSystem.RequestSave();
    }

    // ---------- starting and stopping ----------

    private void BeginRoutine(IEnumerator r)
    {
        running = true;
        EnsureUI();
        routine = StartCoroutine(r);
    }

    private void EnsureUI()
    {
        if (ui != null) return;
        ui = new GameObject("TutorialUI").AddComponent<TutorialUI>();
        ui.Init(mascotSprite, bubbleSprite, dimAlpha, glowColor);
        ui.NextClicked += OnNext;
        ui.SkipClicked += OnSkip;
    }

    private void OnNext()
    {
        nextPressed = true;
    }

    private void OnSkip()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;

        if (!walkthrough)                           // skipping the real tutorial ends it for good
        {
            PlayerData.TutorialStage = PlayerData.TutorialDone;
            SaveSystem.RequestSave();
        }
        EndTutorial();
    }

    private void EndTutorial()
    {
        StopListening();
        UnsubscribeInventory();
        routine = null;
        running = false;
        walkthrough = false;
        GameState.TutorialBlocking = false;
        GameState.TutorialHoldsEvents = false;
        if (ui != null)
        {
            Destroy(ui.gameObject);
            ui = null;
        }
    }

    private void StopListening()
    {
        if (listenButton != null && listenAction != null) listenButton.onClick.RemoveListener(listenAction);
        listenButton = null;
        listenAction = null;
    }

    private void UnsubscribeInventory()
    {
        if (inventorySubscribed && InventorySystem.Instance != null)
            InventorySystem.Instance.OnCountChanged -= OnCountChanged;
        inventorySubscribed = false;
    }
}