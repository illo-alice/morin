using UnityEngine;

public class FsmVisionHasTargetCondition : FsmConditionBehaviour
{
    [SerializeField] private FsmVisionSensor sensor;
    [SerializeField] private bool requireRecentSight = true;
    [SerializeField, Min(0f)] private float recentSightWindow = 1f;

    public override bool Evaluate()
    {
        var visionSensor = sensor != null ? sensor : GetMachineComponentInChildren<FsmVisionSensor>();
        if (visionSensor == null)
            return false;

        if (!requireRecentSight)
            return visionSensor.HasVisibleTarget;

        return visionSensor.HasVisibleTarget || visionSensor.HasRecentSight(recentSightWindow);
    }
}
