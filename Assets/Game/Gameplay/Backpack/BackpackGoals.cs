using UnityEngine;

public class BackpackGoals : MonoBehaviour
{
    [SerializeField] private GoalUI _goalUIPrefab;
    [SerializeField] private Transform _goalsUIRoot;
    
    public void Awake()
    {
        foreach (var goal in GoalManager.Instance.Goals)
        {
            var goalUI = Instantiate(_goalUIPrefab, _goalsUIRoot);
            goalUI.Bind(goal);
        }
    }
}
