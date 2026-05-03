using UnityEngine;

public class FsmHearingHasRecentSoundCondition : FsmConditionBehaviour
{
    [SerializeField] private FsmHearingSensor sensor;
    [SerializeField, Min(0f)] private float maxAge = 1.5f;

    public override bool Evaluate()
    {
        var hearingSensor = sensor != null ? sensor : GetMachineComponentInChildren<FsmHearingSensor>();
        return hearingSensor != null && hearingSensor.HasRecentSound(maxAge);
    }
}
