using System;

public class SlotData
{
    public SlotData()
    {
        State = new ItemState();
    }

    public IItemState State { get; }
    public bool IsSelected { get; private set; }
    public bool IsEmpty => State.ItemData == null || State.Count <= 0;

    public bool CanStackWith(IItemData itemData)
    {
        if (IsEmpty || itemData == null)
            return false;

        return State.ItemData.Id == itemData.Id && State.ItemData.IsStackAble;
    }

    public bool TryAddItem(IItemData itemData, out int remainingCount, int addCount = 1)
    {
        remainingCount = addCount;

        if (itemData == null || addCount <= 0)
            return false;

        if (IsEmpty)
        {
            var placed = Math.Min(addCount, itemData.MaxCountInSlot);
            State.Set(itemData, placed);
            remainingCount = addCount - placed;
            return true;
        }

        if (!CanStackWith(itemData))
            return false;

        var freeSpace = State.ItemData.MaxCountInSlot - State.Count;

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
        var sourceItemData = State.ItemData;

        if (!target.TryAddItem(sourceItemData, out var remainingCount, requested))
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

        var myData = State.ItemData;
        var myCount = State.Count;
        var otherData = other.State.ItemData;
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
