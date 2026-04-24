public interface IPropDeltaHandler
{
    bool TryCaptureDelta(out string deltaJson);
    void ApplyDelta(string deltaJson);
}
