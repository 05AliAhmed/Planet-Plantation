using System;
using System.Collections;
using TMPro;
using UnityEngine;

public enum UpgradeType { EventInterval, TreeIncome, RestTime, UltimateDestruction }

// Logic for the Upgrades panel. Put this on an object that is ALWAYS active
// (e.g. the UI object), NOT on the upgrade panel itself.
// Upgrade levels are stored in PlayerData, so they carry over between levels.
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [SerializeField] private UpgradeSettingsSO settings;
    [SerializeField] private TMP_Text messageText;      // optional: your MessageDisplayTxt
    [SerializeField] private float messageSeconds = 2f;

    public event Action OnUpgradesChanged;              // buttons refresh themselves on this
    public bool IsBusy { get; private set; }            // true while Ultimate Destruction plays out

    private Coroutine hideRoutine;

    private void Awake()
    {
        Instance = this;
        if (settings == null)
            Debug.LogError("UpgradeManager: assign the Upgrade Settings asset.", this);
    }

    private void Start()
    {
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    // ---------- current values (other scripts read these) ----------

    public float EventInterval { get { return settings.baseEventInterval + settings.eventIntervalStep * PlayerData.EventIntervalLevel; } }
    public float RestTime { get { return settings.baseRestTime + settings.restTimeStep * PlayerData.RestLevel; } }
    public float IncomePercentBonus { get { return settings.incomeStepPercent * PlayerData.IncomeLevel; } }
    // The bonus is always a % of the ORIGINAL income (5% + 5% = 10%, not compounding).
    public float IncomeMultiplier { get { return 1f + IncomePercentBonus / 100f; } }

    // ---------- levels, limits, prices ----------

    public int GetLevel(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.EventInterval: return PlayerData.EventIntervalLevel;
            case UpgradeType.TreeIncome: return PlayerData.IncomeLevel;
            case UpgradeType.RestTime: return PlayerData.RestLevel;
            default: return 0;
        }
    }

    public int MaxLevel(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.EventInterval: return Steps(settings.baseEventInterval, settings.maxEventInterval, settings.eventIntervalStep);
            case UpgradeType.TreeIncome: return Steps(0f, settings.maxIncomePercent, settings.incomeStepPercent);
            case UpgradeType.RestTime: return Steps(settings.baseRestTime, settings.maxRestTime, settings.restTimeStep);
            default: return 1;
        }
    }

    public bool IsMaxed(UpgradeType t)
    {
        return t != UpgradeType.UltimateDestruction && GetLevel(t) >= MaxLevel(t);
    }

    // The price doubles (or grows by priceIncreasePercent) with every purchase of THAT upgrade.
    public int GetPrice(UpgradeType t)
    {
        float basePrice;
        switch (t)
        {
            case UpgradeType.EventInterval: basePrice = settings.eventBasePrice; break;
            case UpgradeType.TreeIncome: basePrice = settings.incomeBasePrice; break;
            case UpgradeType.RestTime: basePrice = settings.restBasePrice; break;
            default: return settings.destructionPrice;
        }
        float factor = 1f + settings.priceIncreasePercent / 100f;
        return Mathf.RoundToInt(basePrice * Mathf.Pow(factor, GetLevel(t)));
    }

    // Text shown on the "current value" label of each upgrade.
    public string GetValueText(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.EventInterval: return FormatTime(EventInterval);
            case UpgradeType.TreeIncome: return "+" + IncomePercentBonus.ToString("0.#") + "%";
            case UpgradeType.RestTime: return FormatTime(RestTime);
            default: return "";
        }
    }

    // 65 -> "1 min 5 secs", 120 -> "2 min", 30 -> "30 secs"
    public static string FormatTime(float seconds)
    {
        int total = Mathf.RoundToInt(seconds);
        int m = total / 60;
        int s = total % 60;
        if (m == 0) return s + " secs";
        if (s == 0) return m + " min";
        return m + " min " + s + " secs";
    }

    private static int Steps(float from, float to, float step)
    {
        if (step <= 0f) return 0;
        return Mathf.Max(0, Mathf.RoundToInt((to - from) / step));
    }

    // ---------- buying ----------

    public bool Buy(UpgradeType t)
    {
        if (IsBusy) return false;

        MoneyManager money = MoneyManager.Instance;
        if (money == null)
        {
            Debug.LogError("UpgradeManager: MoneyManager is missing from this scene.", this);
            return false;
        }

        if (t == UpgradeType.UltimateDestruction)
        {
            if (!money.CanAfford(settings.destructionPrice)) { ShowMessage("Not enough money"); return false; }
            StartCoroutine(DestructionRoutine());
            return true;
        }

        if (IsMaxed(t)) { ShowMessage("Already at the maximum"); return false; }
        int price = GetPrice(t);
        if (price <= 0) { ShowMessage("This upgrade has no price set"); return false; }
        if (!money.SpendMoney(price)) { ShowMessage("Not enough money"); return false; }

        switch (t)
        {
            case UpgradeType.EventInterval: PlayerData.EventIntervalLevel++; break;
            case UpgradeType.TreeIncome: PlayerData.IncomeLevel++; break;
            case UpgradeType.RestTime: PlayerData.RestLevel++; break;
        }

        OnUpgradesChanged?.Invoke();
        SaveSystem.RequestSave();
        ShowMessage("Upgrade bought!");
        return true;
    }

    // Shows the message, waits, then wipes everything.
    private IEnumerator DestructionRoutine()
    {
        IsBusy = true;
        OnUpgradesChanged?.Invoke();        // greys the buttons out while it plays
        ShowMessage(settings.destructionMessage, settings.destructionMessageSeconds);

        yield return new WaitForSecondsRealtime(settings.destructionMessageSeconds);

        if (NatureManager.Instance != null) NatureManager.Instance.DestroyAllTrees();
        PlayerData.ResetProgress(settings.moneyAfterDestruction);
        SaveSystem.ClearAllLevelTrees();
        SaveSystem.RequestSave();

        // refreshes the money text and the shop buttons (adds nothing)
        if (MoneyManager.Instance != null) MoneyManager.Instance.AddMoney(0f, true);

        IsBusy = false;
        OnUpgradesChanged?.Invoke();
    }

    // ---------- feedback ----------

    private void ShowMessage(string text, float seconds = -1f)
    {
        Debug.Log("Upgrades: " + text);
        if (messageText == null) return;

        messageText.text = text;
        messageText.gameObject.SetActive(true);
        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideMessageAfter(seconds > 0f ? seconds : messageSeconds));
    }

    private IEnumerator HideMessageAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        messageText.gameObject.SetActive(false);
    }
}