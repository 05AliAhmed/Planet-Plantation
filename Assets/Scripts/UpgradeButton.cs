using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on each upgrade's BUY button (the object with the Button component).
// Pick which upgrade it is in the Inspector. It wires its own click.
[RequireComponent(typeof(Button))]
public class UpgradeButton : MonoBehaviour
{
    [SerializeField] private UpgradeType type;
    [SerializeField] private TMP_Text currentValueText;   // e.g. "Current: 1 min 5 secs"
    [SerializeField] private string valuePrefix = "Current: ";
    [SerializeField] private TMP_Text priceText;          // optional: "$ 500", or "MAX" when finished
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
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.OnUpgradesChanged += Refresh;
        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
        subscribed = true;
        Refresh();
    }

    private void OnEnable()
    {
        if (subscribed) Refresh();      // panel was reopened: show current numbers
    }

    private void OnDestroy()
    {
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.OnUpgradesChanged -= Refresh;
        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
    }

    private void OnClick()
    {
        if (UpgradeManager.Instance == null)
        {
            Debug.LogError("UpgradeButton: there is no UpgradeManager in this scene.", this);
            return;
        }
        UpgradeManager.Instance.Buy(type);
    }

    private void HandleMoneyChanged(float money) { Refresh(); }

    private void Refresh()
    {
        UpgradeManager um = UpgradeManager.Instance;
        if (um == null) return;

        if (currentValueText != null) currentValueText.text = valuePrefix + um.GetValueText(type);

        bool maxed = um.IsMaxed(type);
        if (priceText != null) priceText.text = maxed ? "MAX" : "$ " + um.GetPrice(type);

        MoneyManager money = MoneyManager.Instance;
        bool canAfford = !greyOutWhenUnaffordable || (money != null && money.CanAfford(um.GetPrice(type)));
        button.interactable = !maxed && !um.IsBusy && canAfford;
    }
}