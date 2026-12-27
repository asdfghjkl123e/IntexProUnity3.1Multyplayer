using System;
using UnityEngine;

/// <summary>
/// Small event-driven economy used by the round shop scaffold.
/// It intentionally lives outside the shop so delivery rewards and future income
/// sources can share the same currency without coupling themselves to the UI.
/// </summary>
public sealed class KitchenEconomyManager : MonoBehaviour
{
    public static KitchenEconomyManager Instance { get; private set; }

    public event EventHandler OnMoneyChanged;

    [SerializeField] private int startingMoney = 300;
    [SerializeField] private int deliveryReward = 100;

    public int Money { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        Money = Mathf.Max(0, startingMoney);
    }

    private void Start()
    {
        if (DeliveryManager.Instance != null)
        {
            DeliveryManager.Instance.OnDeliverySuccess += DeliveryManager_OnDeliverySuccess;
        }

        OnMoneyChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || Money < amount)
        {
            return false;
        }

        Money -= amount;
        OnMoneyChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Money += amount;
        OnMoneyChanged?.Invoke(this, EventArgs.Empty);
    }

    public int GetDeliveryReward()
    {
        return Mathf.Max(0, deliveryReward);
    }

    private void DeliveryManager_OnDeliverySuccess(object sender, EventArgs e)
    {
        AddMoney(deliveryReward);
    }

    private void OnDestroy()
    {
        if (DeliveryManager.Instance != null)
        {
            DeliveryManager.Instance.OnDeliverySuccess -= DeliveryManager_OnDeliverySuccess;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
