using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GoalUI : MonoBehaviour
{
    public TextMeshProUGUI goalText;
    public TextMeshProUGUI barText;
    public Slider bar;
    
    [SerializeField] private Button _routeButton;

    private IGoal _goal;
    private int? _targetStructureId;

    public void Bind(IGoal goal)
    {
        goal.Progress.OnValueChanged.RemoveListener(UpdateGoal);
        
        _goal = goal;
        _targetStructureId = GetTargetStructureId(goal);

        UpdateGoal(goal);
        SetRouteButtonVisible(_targetStructureId.HasValue);

        _routeButton.onClick.RemoveListener(RequestRoute);
        _routeButton.onClick.AddListener(RequestRoute);

        goal.Progress.OnValueChanged.AddListener(UpdateGoal);
    }

    private void OnDestroy()
    {
        if (_goal != null)
            _goal.Progress.OnValueChanged.RemoveListener(UpdateGoal);

        if (_routeButton != null)
            _routeButton.onClick.RemoveListener(RequestRoute);
    }

    private void UpdateGoal(IGoal goal)
    {
        bar.value = goal.Progress.Value;
        goalText.text = goal.DisplayName;
        barText.text = goal.BarText;
    }

    public void SubscribeOnProgress(GoalProgress progress)
    {
        progress.OnValueChanged.AddListener(UpdateGoal);
    }

    private void RequestRoute()
    {
        if (!_targetStructureId.HasValue)
            return;

        MinimapManager.Instance.TrySetRouteTarget(_targetStructureId.Value);
    }

    private void SetRouteButtonVisible(bool visible)
    {
        _routeButton.gameObject.SetActive(visible);
    }

    private static int? GetTargetStructureId(IGoal goal)
    {
        return goal is IGoalStructureTarget target ? target.TargetStructureId : null;
    }
}
