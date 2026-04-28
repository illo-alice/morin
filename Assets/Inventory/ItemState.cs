using System;

public class ItemState : IItemState
{
    public event Action Changed;

    public IItemData ItemData { get; private set; }
    public int Count { get; private set; }

    public void Set(IItemData itemData, int count)
    {
        ItemData = itemData;
        Count = count;
        Changed?.Invoke();
    }

    public void SetItemData(IItemData itemData)
    {
        ItemData = itemData;
        Changed?.Invoke();
    }

    public void SetCount(int count)
    {
        Count = count;
        Changed?.Invoke();
    }

    public void Clear()
    {
        ItemData = null;
        Count = 0;
        Changed?.Invoke();
    }
}

public interface IItemState
{
    event Action Changed;

    IItemData ItemData { get; }
    int Count { get; }

    void Set(IItemData itemData, int count);
    void SetItemData(IItemData itemData);
    void SetCount(int count);
    void Clear();
}
