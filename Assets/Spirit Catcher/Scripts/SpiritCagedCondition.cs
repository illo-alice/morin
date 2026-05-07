public class SpiritCagedCondition : FsmConditionBehaviour
{
    private SpiritNpc _spirit;

    protected override void OnMachineAssigned(FsmStateMachine machine)
    {
        _spirit = machine != null ? machine.GetComponent<SpiritNpc>() : GetComponent<SpiritNpc>();
    }

    public override bool Evaluate()
    {
        if (_spirit == null)
            _spirit = GetMachineComponent<SpiritNpc>();

        return _spirit != null && _spirit.IsCaged;
    }
}
