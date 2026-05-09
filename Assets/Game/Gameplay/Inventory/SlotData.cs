using System;

public class SlotData
{
    public SlotData()
    {
        State = new ItemState();
    }

    public IItemState State { get; }
    public bool IsSelected { get; private set; }
    public bool IsEmpty => State.ItemContent == null || State.Count <= 0;

    public bool CanStackWith(CMSContent itemContent)
    {
        if (IsEmpty || itemContent == null || !State.ItemContent.TryGet<IItemData>(out var currentItemData))
            return false;

        return State.ItemContent.Id == itemContent.Id && currentItemData.IsStackAble;
    }

    public bool TryAddItem(CMSContent itemContent, out int remainingCount, int addCount = 1)
    {
        remainingCount = addCount;

        if (itemContent == null || !itemContent.TryGet<IItemData>(out var itemData) || addCount <= 0)
            return false;

        if (IsEmpty)
        {
            var placed = Math.Min(addCount, itemData.MaxCountInSlot);
            State.Set(itemContent, placed);
            remainingCount = addCount - placed;
            return true;
        }

        if (!CanStackWith(itemContent))
            return false;

        var freeSpace = itemData.MaxCountInSlot - State.Count;

        if (freeSpace <= 0)
            return false;

        var added = Math.Min(addCount, freeSpace);
        State.SetCount(State.Count + added);
        remainingCount = addCount - added;
        return true;
    }

    public bool TryRemove(int removeCount, out int actuallyRemoved)
    {
        actuallyRemoved = 0;

        if (IsEmpty || removeCount <= 0)
            return false;

        actuallyRemoved = Math.Min(removeCount, State.Count);
        var newCount = State.Count - actuallyRemoved;

        if (newCount <= 0)
            State.Clear();
        else
            State.SetCount(newCount);

        return actuallyRemoved > 0;
    }

    public bool TryTransferTo(SlotData target, int count, out int transferredCount)
    {
        transferredCount = 0;

        if (target == null || target == this || IsEmpty || count <= 0)
            return false;

        var requested = Math.Min(count, State.Count);
        var sourceItemContent = State.ItemContent;

        if (!target.TryAddItem(sourceItemContent, out var remainingCount, requested))
            return false;

        transferredCount = requested - remainingCount;

        if (transferredCount <= 0)
            return false;

        TryRemove(transferredCount, out _);
        return true;
    }

    public void SwapWith(SlotData other)
    {
        if (other == null || other == this)
            return;

        var myData = State.ItemContent;
        var myCount = State.Count;
        var otherData = other.State.ItemContent;
        var otherCount = other.State.Count;

        if (otherData == null || otherCount <= 0)
            State.Clear();
        else
            State.Set(otherData, otherCount);

        if (myData == null || myCount <= 0)
            other.State.Clear();
        else
            other.State.Set(myData, myCount);
    }

    public void Select()
    {
        IsSelected = true;
    }

    public void Deselect()
    {
        IsSelected = false;
    }
}
