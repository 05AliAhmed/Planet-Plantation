using UnityEngine;

// Create via: Assets > Create > Game > Upgrade Settings
// All upgrade numbers live here, so every level uses the same values and you can
// rebalance without touching code. Assign this asset on each level's UpgradeManager.
[CreateAssetMenu(menuName = "Game/Upgrade Settings", fileName = "UpgradeSettings")]
public class UpgradeSettingsSO : ScriptableObject
{
    [Header("1. Time between nature events (seconds)")]
    public float baseEventInterval = 60f;      // value before any upgrade
    public float eventIntervalStep = 5f;       // each buy adds this many seconds
    public float maxEventInterval = 120f;      // can't go above this
    public int eventBasePrice = 500;           // price of the first buy

    [Header("2. Tree income (percent of the ORIGINAL income)")]
    public float incomeStepPercent = 5f;       // each buy adds this % of the original
    public float maxIncomePercent = 50f;       // total bonus cap
    public int incomeBasePrice = 500;

    [Header("3. People rest time (seconds)")]
    public float baseRestTime = 60f;
    public float restTimeStep = 5f;
    public float maxRestTime = 120f;
    public int restBasePrice = 500;

    [Header("Price growth")]
    [Tooltip("100 = the price doubles after every purchase of that upgrade")]
    public float priceIncreasePercent = 100f;

    [Header("4. Ultimate Destruction")]
    public int destructionPrice = 1000000;
    [Tooltip("Money the player is left with after the reset. 0 means no way to earn money again unless you give a bit.")]
    public float moneyAfterDestruction = 0f;
    public string destructionMessage = "What have you done, You Monster !!";
    public float destructionMessageSeconds = 3f;
}