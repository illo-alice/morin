using UnityEngine;

public interface IItemData : ICMSFeature
{
    int MaxCountInSlot { get; }

    bool IsStackAble => MaxCountInSlot > 1;
}

public interface IInventoryIconFeature : ICMSFeature
{
    Sprite InventoryIcon { get; }
}

public interface IHasItemContent
{
    CMSContent ItemContent { get; }
}
