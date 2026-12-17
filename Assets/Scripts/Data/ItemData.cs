using UnityEngine;

public enum ItemType
{
    Cabbage,
    RepairMaterial
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "CabbageGame/Item Data")]
public class ItemData : ScriptableObject
{
    [SerializeField] private string id = "item_default";
    [SerializeField] private string itemName = "Предмет";
    [SerializeField] private ItemType itemType = ItemType.Cabbage;
    [SerializeField, Min(1)] private int value = 1;
    [SerializeField, TextArea] private string description = "";

    public string Id => id;
    public string ItemName => itemName;
    public ItemType ItemType => itemType;
    public int Value => value;
    public string Description => description;

    public void Configure(string newId, string newName, ItemType newType, int newValue, string newDescription)
    {
        id = newId;
        itemName = newName;
        itemType = newType;
        value = Mathf.Max(1, newValue);
        description = newDescription ?? string.Empty;
    }
}