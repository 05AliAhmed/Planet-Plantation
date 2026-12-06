using System;
using System.Collections;
using TMPro;
using UnityEngine;

// The shop's logic. Put this on an object that is ALWAYS active (e.g. the UI object),
// NOT on the shop panel itself, because the panel gets switched off.
// Trees are bought with BuyTree(id), levels with BuyLevel(sceneIndex, price).
public class Shop : MonoBehaviour
{
    public static Shop Instance { get; private set; }

    [SerializeField] private GameObject shopPanel;               // the ShopsPanel object
    [SerializeField] private GameObject[] closeWhenOpening;      // optional, e.g. the tree "Scroll menu"
    [SerializeField] private TMP_Text messageText;               // optional on-screen message
    [SerializeField] private float messageSeconds = 2f;
    [SerializeField] private PlacementSys placementSys;

    public event Action<string> OnMessage;
    public event Action<int> OnLevelUnlocked;                    // scene index that was just bought

    private Coroutine hideRoutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        shopPanel.SetActive(false);
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        GameState.PanelOpen = false;    // don't leave the next level paused
    }

    // ---------- open / close (hook these to the Shop and Close buttons) ----------

    public void OpenShop()
    {
        foreach (GameObject go in closeWhenOpening)
            if (go != null) go.SetActive(false);

        shopPanel.SetActive(true);
        GameState.PanelOpen = true;     // pauses tree events and income while shopping
    }

    public void CloseShop()
    {
        shopPanel.SetActive(false);
        GameState.PanelOpen = false;
        placementSys.StopPlacement();
    }

    // ---------- buying ----------

    // Pays the price from the database, then adds one tree. Nothing changes if it fails.
    public bool BuyTree(int id)
    {
        InventorySystem inventory = InventorySystem.Instance;
        MoneyManager money = MoneyManager.Instance;
        if (inventory == null || money == null)
        {
            Debug.LogError("Shop: InventorySystem or MoneyManager is missing from this scene.", this);
            return false;
        }

        ObjectData data = inventory.GetData(id);
        if (data == null) { Message("Unknown tree (ID " + id + ")"); return false; }
        if (data.Price <= 0) { Message(data.Name + " has no price set"); return false; }
        if (!money.CanAfford(data.Price)) { Message("Not enough money for " + data.Name); return false; }

        if (!money.SpendMoney(data.Price)) return false;

        if (!inventory.AddItem(id))                 // shouldn't happen, but never keep the money
        {
            money.AddMoney(data.Price, true);
            return false;
        }

        Message("Bought " + data.Name);
        SaveSystem.RequestSave();
        return true;
    }

    // Pays the price, then unlocks the level (scene build index). Only once per level.
    public bool BuyLevel(int sceneIndex, int price)
    {
        MoneyManager money = MoneyManager.Instance;
        if (money == null)
        {
            Debug.LogError("Shop: MoneyManager is missing from this scene.", this);
            return false;
        }

        if (PlayerData.IsLevelUnlocked(sceneIndex)) { Message("Already unlocked"); return false; }
        if (price <= 0) { Message("This level has no price set"); return false; }
        if (!money.SpendMoney(price)) { Message("Not enough money"); return false; }

        PlayerData.UnlockLevel(sceneIndex);
        OnLevelUnlocked?.Invoke(sceneIndex);
        SaveSystem.RequestSave();
        Message("Level unlocked!");
        return true;
    }

    // ---------- feedback ----------

    private void Message(string text)
    {
        Debug.Log("Shop: " + text);
        OnMessage?.Invoke(text);

        if (messageText == null) return;
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(messageSeconds);
        messageText.gameObject.SetActive(false);
    }
}