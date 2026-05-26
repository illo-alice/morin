using System;
using UnityEngine;

public class GoalSaveAdapter : MonoBehaviour, ISaveable, ISaveKeyProvider, IVoidBootable
{
    public bool TryCaptureSave(out string json)
    {
        json = null;
        
        if (!G.TryGet<GoalManager>(out var goalManager))
            return false;
        
        var goalSave = new GoalsSave
        {
            progressValues = new int[goalManager.Goals.Count]
        };

        for (var i = 0; i < goalManager.Goals.Count; i++)
        {
            var goal = goalManager.Goals[i];

            goalSave.progressValues[i] = (int)(goal.Progress.Value * 100);
        }

        json = JsonUtility.ToJson(goalSave);
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return;
        
        if (!G.TryGet<GoalManager>(out var goalManager))
            return;
        
        var goalSave = JsonUtility.FromJson<GoalsSave>(json);

        for (var i = 0; i < goalSave.progressValues.Length; i++)
        {
            var progress = goalSave.progressValues[i];
            goalManager.SetGoalProgress(i, (decimal)progress / 100);
        }
    }

    public string SaveKey => "player.goals";

    [Serializable]
    public class GoalsSave
    {
        public int[] progressValues;
    }

    [SerializeField] private int _sequenceNumber;
    
    public int BootSequenceNumber => _sequenceNumber;
    public void Boot()
    {
        SaveManager.EnsureInstance().TryRestore(this);
    }
}
