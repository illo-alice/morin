public interface IFsmState
{
    void OnStateEnter();
    void OnStateTick();
    void OnStateExit();
}

public interface IFsmCondition
{
    bool Evaluate();
}
