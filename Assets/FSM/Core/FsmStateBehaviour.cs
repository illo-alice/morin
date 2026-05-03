public abstract class FsmStateBehaviour : FsmBehaviourBase, IFsmState
{
    public string CustomName
    {
        get
        {
            if (Machine != null && Machine.TryGetNodeForState(this, out var node) && node != null)
                return node.DisplayName;

            return GetType().Name;
        }
    }

    public virtual void OnStateEnter()
    {
    }

    public virtual void OnStateTick()
    {
    }

    public virtual void OnStateExit()
    {
    }
}
