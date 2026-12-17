using System;
using UnityEngine;

public class MerchantCart : MonoBehaviour, IInteractable
{
    [Header("Характеристики тележки")]
    [SerializeField, Min(1f)] private float maxDurability = 100f;
    [SerializeField, Min(0.1f)] private float decayAmount = 3.5f;
    [SerializeField, Min(0.1f)] private float decayInterval = 1.5f;
    [SerializeField, Min(1)] private int targetCabbage = 5;

    [Header("Визуал доставленной капусты")]
    [SerializeField] private GameObject[] deliveredCabbageVisuals;

    private float currentDurability;
    private int deliveredCabbage;
    private float decayTimer;
    private bool isGameActive;

    public float MaxDurability => maxDurability;
    public float CurrentDurability => currentDurability;
    public int DeliveredCabbage => deliveredCabbage;
    public int TargetCabbage => targetCabbage;

    public event Action OnCartChanged;
    public event Action OnVictory;
    public event Action OnDefeat;

    private void Awake()
    {
        currentDurability = maxDurability;
        deliveredCabbage = 0;
        UpdateCabbageVisuals();
    }

    public void SetGameActive(bool active)
    {
        isGameActive = active;
        if (active)
            decayTimer = 0f;
    }

    private void Update()
    {
        if (!isGameActive) return;

        decayTimer += Time.deltaTime;
        if (decayTimer >= decayInterval)
        {
            decayTimer -= decayInterval;
            ApplyDamage(decayAmount);
        }
    }

    private void ApplyDamage(float amount)
    {
        currentDurability = Mathf.Max(0f, currentDurability - amount);
        OnCartChanged?.Invoke();

        if (currentDurability <= 0f)
        {
            isGameActive = false;
            OnDefeat?.Invoke();
        }
    }

    public bool CanInteract() => isGameActive;

    public string GetInteractionPrompt() => "[E] Передать собранные предметы в тележку";

    public void Interact(PlayerInventory inventory)
    {
        if (!isGameActive || inventory == null) return;

        if (inventory.CurrentItemCount <= 0)
        {
            inventory.NotifyMessage("У вас нет предметов! Найдите сундуки на поляне.");
            return;
        }

        inventory.DeliverAll(out int cabbage, out int repair);

        if (repair > 0)
        {
            currentDurability = Mathf.Min(maxDurability, currentDurability + repair);
        }

        if (cabbage > 0)
        {
            deliveredCabbage += cabbage;
            UpdateCabbageVisuals();
        }

        inventory.NotifyMessage($"Доставлено: капуста +{cabbage}, ремонт +{repair} прочности!");
        OnCartChanged?.Invoke();

        if (deliveredCabbage >= targetCabbage)
        {
            isGameActive = false;
            OnVictory?.Invoke();
        }
    }

    private void UpdateCabbageVisuals()
    {
        if (deliveredCabbageVisuals == null) return;

        for (int i = 0; i < deliveredCabbageVisuals.Length; i++)
        {
            if (deliveredCabbageVisuals[i] != null)
            {
                deliveredCabbageVisuals[i].SetActive(i < deliveredCabbage);
            }
        }
    }
}