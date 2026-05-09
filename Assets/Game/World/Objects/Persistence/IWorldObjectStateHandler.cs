public interface IWorldObjectStateHandler
{
    bool TryCaptureState(out string stateJson);
    void ApplyState(string stateJson);
}
