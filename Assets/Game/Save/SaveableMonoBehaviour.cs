using UnityEngine;

public abstract class SaveableMonoBehaviour<TState> : MonoBehaviour, ISaveable
{
    public bool TryCaptureSave(out string json)
    {
        if (!TryCaptureState(out var state))
        {
            json = null;
            return false;
        }

        json = JsonUtility.ToJson(state);
        return true;
    }

    public void RestoreSave(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;

        RestoreState(JsonUtility.FromJson<TState>(json));
    }

    protected abstract bool TryCaptureState(out TState state);
    protected abstract void RestoreState(TState state);
}
