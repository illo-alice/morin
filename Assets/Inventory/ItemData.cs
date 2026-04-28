using System;
using UnityEngine;

[Serializable]
public class ItemData : IItemData
{
    [SerializeField] private int id;
    [SerializeField] private string itemName;
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(1)] private int maxCountInSlot = 1;

    public int Id => id;
    public string Name => itemName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxCountInSlot => Mathf.Max(1, maxCountInSlot);
}

[CreateAssetMenu(fileName = "Item", menuName = "Inventory/Item")]
public class InventoryItemDefinition : ScriptableObject, IItemData
{
    [SerializeField] private int id;
    [SerializeField] private string itemName;
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(1)] private int maxCountInSlot = 1;

    public int Id => id;
    public string Name => itemName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxCountInSlot => Mathf.Max(1, maxCountInSlot);
}

public interface IItemData
{
    int Id { get; }
    string Name { get; }
    string Description { get; }
    Sprite Icon { get; }
    int MaxCountInSlot { get; }

    bool IsStackAble => MaxCountInSlot > 1;
}

public interface IHasItemData
{
    IItemData ItemData { get; }
}
