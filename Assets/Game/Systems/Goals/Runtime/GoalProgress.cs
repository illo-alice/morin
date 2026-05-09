using UnityEngine.Events;

public class GoalProgress
{
    private readonly IGoal _goal;
    private readonly decimal _finishedValue;

    private decimal _value;
    private bool _isCompleted;

    public bool IsFinished => _finishedValue <= _value;

    public decimal Value
    {
        get => _value;

        set
        {
            _value = value;

            OnValueChanged.Invoke(_goal);
            
            if (!_isCompleted && _value >= _finishedValue)
            {
                _isCompleted = true;
                OnFinished.Invoke(_goal);
            }
        }
    }

    public decimal FinishedValue => _finishedValue;

    public UnityEvent<IGoal> OnFinished { get; } = new();
    public UnityEvent<IGoal> OnValueChanged { get; } = new();

    public GoalProgress(decimal initialValue, decimal finishedValue, IGoal goal)
    {
        _goal = goal;
        _finishedValue = finishedValue;
        Value = initialValue;
    }
}
