using System;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Настройки инвентаря")]
    [SerializeField, Min(1)] private int maxCapacity = 4;

    private int currentItemCount;
    private int cabbageCount;
    private int cabbageValueTotal;
    private int repairCount;
    private int repairValueTotal;

    public int MaxCapacity => maxCapacity;
    public int CurrentItemCount => currentItemCount;
    public int CabbageCount => cabbageCount;
    public int RepairCount => repairCount;
    public bool IsFull => currentItemCount >= maxCapacity;

    public event Action OnInventoryChanged;
    public event Action<string> OnStatusMessage;

    public bool TryAddItem(ItemData item)
    {
        if (item == null)
        {
            Debug.LogWarning("Попытка добавить пустой ItemData в инвентарь.");
            return false;
        }

        if (IsFull)
        {
            NotifyMessage($"Инвентарь полон ({currentItemCount}/{maxCapacity})! Отнесите предметы к тележке.");
            return false;
        }

        currentItemCount++;
        if (item.ItemType == ItemType.Cabbage)
        {
            cabbageCount++;
            cabbageValueTotal += item.Value;
            NotifyMessage($"Подобрано: {item.ItemName} (+{item.Value})");
        }
        else if (item.ItemType == ItemType.RepairMaterial)
        {
            repairCount++;
            repairValueTotal += item.Value;
            NotifyMessage($"Подобрано: {item.ItemName} (ремонт +{item.Value})");
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    public void DeliverAll(out int deliveredCabbage, out int repairAmount)
    {
        deliveredCabbage = cabbageValueTotal;
        repairAmount = repairValueTotal;

        currentItemCount = 0;
        cabbageCount = 0;
        cabbageValueTotal = 0;
        repairCount = 0;
        repairValueTotal = 0;

        OnInventoryChanged?.Invoke();
    }

    public void NotifyMessage(string message)
    {
        if (!string.IsNullOrEmpty(message))
            OnStatusMessage?.Invoke(message);
    }
}