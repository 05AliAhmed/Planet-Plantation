//using TMPro;
//using UnityEngine;
//using UnityEngine.UI;

//// Put this on each tree button in the shop (the object that has the Button component).
//// It wires its own click, so you don't need to set OnClick in the Inspector.
//// Shows the owned count (bottom-right number) and, optionally, the price from the database.
//[RequireComponent(typeof(Button))]
//public class ShopTreeButton : MonoBehaviour
//{
//    [SerializeField] private int treeId;                          // tree ID from ObjDatabaseSO
//    [SerializeField] private TMP_Text ownedText;                  // bottom-right number
//    [SerializeField] private TMP_Text priceText;                  // optional: filled with "$ price" from the database
//    [SerializeField] private bool greyOutWhenUnaffordable = true;

//    private Button button;
//    private bool subscribed;

//    private void Awake()
//    {
//        button = GetComponent<Button>();
//        button.onClick.AddListener(OnClick);
//    }

//    private void Start()
//    {
//        if (InventorySystem.Instance != null) InventorySystem.Instance.OnCountChanged += HandleCountChanged;
//        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
//        subscribed = true;
//        Refresh();
//    }

//    private void OnEnable()
//    {
//        if (subscribed) Refresh();      // shop was reopened: show current numbers
//    }

//    private void OnDestroy()
//    {
//        if (InventorySystem.Instance != null) InventorySystem.Instance.OnCountChanged -= HandleCountChanged;
//        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
//    }

//    private void OnClick()
//    {
//        if (Shop.Instance == null)
//        {
//            Debug.LogError("ShopTreeButton: there is no Shop in this scene.", this);
//            return;
//        }
//        Shop.Instance.BuyTree(treeId);
//    }

//    private void HandleCountChanged(int id, int newCount)
//    {
//        if (id == treeId) Refresh();
//    }

//    private void HandleMoneyChanged(float money)
//    {
//        Refresh();
//    }

//    private void Refresh()
//    {
//        InventorySystem inventory = InventorySystem.Instance;
//        if (inventory == null) return;

//        if (ownedText != null) ownedText.text = inventory.TotalCount(treeId).ToString();

//        ObjectData data = inventory.GetData(treeId);
//        if (data == null) return;

//        if (priceText != null) priceText.text = "$ " + data.Price;

//        MoneyManager money = MoneyManager.Instance;
//        if (greyOutWhenUnaffordable && money != null)
//            button.interactable = data.Price > 0 && money.CanAfford(data.Price);
//    }
//}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on a tree button (the object that has the Button component).
// Two ways to use it:
//   Buys Tree ON  (default): a SHOP button. Tapping it buys one tree. Greys out when you can't afford it.
//   Buys Tree OFF          : a TREE MENU button. It only shows the owned count and leaves the
//                            button's own OnClick (e.g. PlacementSys.StartPlacement) alone.
// Either way it shows the owned count in "Owned Text" and keeps it up to date.
[RequireComponent(typeof(Button))]
public class ShopTreeButton : MonoBehaviour
{
    [SerializeField] private int treeId;                          // tree ID from ObjDatabaseSO
    [SerializeField] private TMP_Text ownedText;                  // the owned-count number
    [SerializeField] private TMP_Text priceText;                  // optional: filled with "$ price" from the database
    [SerializeField] private TMP_Text incomeText;

    [Header("Shop button (Buys Tree ON)")]
    [SerializeField] private bool buysTree = true;                // [NEW] OFF = display-only
    [SerializeField] private bool greyOutWhenUnaffordable = true;

    [Header("Tree menu button (Buys Tree OFF)")]
    [SerializeField] private bool greyOutWhenEmpty = true;        // [NEW] can't place a tree you don't own

    private Button button;
    private bool subscribed;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (buysTree) button.onClick.AddListener(OnClick);        // [CHANGED] only a shop button buys
    }

    private void Start()
    {
        if (InventorySystem.Instance != null) InventorySystem.Instance.OnCountChanged += HandleCountChanged;
        if (buysTree && MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
        subscribed = true;
        Refresh();
    }

    private void OnEnable()
    {
        if (subscribed) Refresh();      // menu/shop was reopened: show current numbers
    }

    private void OnDestroy()
    {
        if (InventorySystem.Instance != null) InventorySystem.Instance.OnCountChanged -= HandleCountChanged;
        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
    }

    private void OnClick()
    {
        if (Shop.Instance == null)
        {
            Debug.LogError("ShopTreeButton: there is no Shop in this scene.", this);
            return;
        }
        Shop.Instance.BuyTree(treeId);
    }

    private void HandleCountChanged(int id, int newCount)
    {
        if (id == treeId) Refresh();
    }

    private void HandleMoneyChanged(float money)
    {
        Refresh();
    }

    private void Refresh()
    {
        InventorySystem inventory = InventorySystem.Instance;
        if (inventory == null) return;

        if (ownedText != null) ownedText.text = inventory.TotalCount(treeId).ToString();

        ObjectData data = inventory.GetData(treeId);
        if (data != null && priceText != null && incomeText != null)
        {
            priceText.text = "$ " + data.Price;
            incomeText.text = "$" + data.Income + "/ø";
        }
        if (buysTree)
        {
            MoneyManager money = MoneyManager.Instance;
            if (data != null && greyOutWhenUnaffordable && money != null)
                button.interactable = data.Price > 0 && money.CanAfford(data.Price);
        }
        else if (greyOutWhenEmpty)
        {
            button.interactable = inventory.HasItem(treeId);
        }
    }
}