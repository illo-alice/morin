using System;

public class ItemState : IItemState
{
    public event Action Changed;

    public CMSContent ItemContent { get; private set; }
    public int Count { get; private set; }

    public void Set(CMSContent itemContent, int count)
    {
        ItemContent = itemContent;
        Count = count;
        Changed?.Invoke();
    }

    public void SetItemContent(CMSContent itemContent)
    {
        ItemContent = itemContent;
        Changed?.Invoke();
    }

    public void SetCount(int count)
    {
        Count = count;
        Changed?.Invoke();
    }

    public void Clear()
    {
        ItemContent = null;
        Count = 0;
        Changed?.Invoke();
    }
}

public interface IItemState
{
    event Action Changed;

    CMSContent ItemContent { get; }
    int Count { get; }

    void Set(CMSContent itemContent, int count);
    void SetItemContent(CMSContent itemContent);
    void SetCount(int count);
    void Clear();
}
