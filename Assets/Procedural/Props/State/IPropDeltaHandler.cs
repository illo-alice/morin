public interface IPropDeltaHandler
{
    void SetId(PropDeltaKey id) {}
    bool TryCaptureDelta(out string deltaJson);
    void ApplyDelta(string deltaJson);
}
