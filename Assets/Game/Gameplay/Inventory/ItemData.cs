using UnityEngine;

public interface IItemStackFeature : ICMSFeature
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
