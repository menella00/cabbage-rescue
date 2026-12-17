using UnityEngine;

public class ChestInteractable : MonoBehaviour, IInteractable
{
    [Header("Ссылки")]
    [SerializeField] private Animator animator;
    [SerializeField] private string openBoolParam = "IsOpen";
    [SerializeField] private GameObject cabbageVisual;
    [SerializeField] private GameObject repairVisual;

    [Header("Содержимое (задаётся спавнером)")]
    [SerializeField] private ItemData containedItem;

    // Изменяемое состояние конкретного сундука (отдельно от ScriptableObject)
    private bool isOpen;
    private bool isLooted;

    public void Initialize(ItemData item)
    {
        containedItem = item;
        isLooted = false;
        isOpen = false;
        RefreshItemVisual();
    }

    public bool CanInteract() => true;

    public string GetInteractionPrompt()
    {
        if (!isOpen)
            return isLooted ? "[E] Открыть пустой сундук" : "[E] Открыть сундук";

        return !isLooted ? "[E] Закрыть / Забрать предмет" : "[E] Закрыть сундук";
    }

    public void Interact(PlayerInventory inventory)
    {
        if (inventory == null) return;

        isOpen = !isOpen;
        if (animator != null)
        {
            animator.SetBool(openBoolParam, isOpen);
        }

        if (!isLooted && containedItem != null)
        {
            if (inventory.TryAddItem(containedItem))
            {
                isLooted = true;
                RefreshItemVisual();
            }
        }
        else if (isOpen && isLooted)
        {
            inventory.NotifyMessage("Сундук уже пуст.");
        }
    }

    private void RefreshItemVisual()
    {
        bool showCabbage = !isLooted && containedItem != null && containedItem.ItemType == ItemType.Cabbage;
        bool showRepair = !isLooted && containedItem != null && containedItem.ItemType == ItemType.RepairMaterial;

        if (cabbageVisual != null) cabbageVisual.SetActive(showCabbage);
        if (repairVisual != null) repairVisual.SetActive(showRepair);
    }
}