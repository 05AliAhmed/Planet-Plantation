using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on each level button in the shop (the object that has the Button component).
// The level's price is set here, on the button. It wires its own click.
[RequireComponent(typeof(Button))]
public class ShopLevelButton : MonoBehaviour
{
    [SerializeField] private int sceneIndex = 3;                  // build index of the level (3 Urban, 4 Jungle, 5 Stone Age)
    [SerializeField] private int price = 500;
    [SerializeField] private TMP_Text priceText;                  // optional: shows "$ price", or the owned label once bought
    [SerializeField] private string ownedLabel = "Owned";
    [SerializeField] private bool greyOutWhenUnaffordable = true;

    private Button button;
    private bool subscribed;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void Start()
    {
        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
        if (Shop.Instance != null) Shop.Instance.OnLevelUnlocked += HandleLevelUnlocked;
        subscribed = true;
        Refresh();
    }

    private void OnEnable()
    {
        if (subscribed) Refresh();
    }

    private void OnDestroy()
    {
        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
        if (Shop.Instance != null) Shop.Instance.OnLevelUnlocked -= HandleLevelUnlocked;
    }

    private void OnClick()
    {
        if (Shop.Instance == null)
        {
            Debug.LogError("ShopLevelButton: there is no Shop in this scene.", this);
            return;
        }
        Shop.Instance.BuyLevel(sceneIndex, price);
    }

    private void HandleMoneyChanged(float money) { Refresh(); }
    private void HandleLevelUnlocked(int unlockedScene) { Refresh(); }

    private void Refresh()
    {
        bool unlocked = PlayerData.IsLevelUnlocked(sceneIndex);
        if (priceText != null) priceText.text = unlocked ? ownedLabel : "$ " + price;

        MoneyManager money = MoneyManager.Instance;
        bool canAfford = !greyOutWhenUnaffordable || (money != null && money.CanAfford(price));
        button.interactable = !unlocked && canAfford;
    }
}