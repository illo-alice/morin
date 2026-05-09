using UnityEngine;

public class FsmStateElapsedCondition : FsmConditionBehaviour
{
    [SerializeField, Min(0f)] private float minimumTime = 0.25f;

    public override bool Evaluate()
    {
        return Machine != null && TimeInCurrentState >= minimumTime;
    }
}
