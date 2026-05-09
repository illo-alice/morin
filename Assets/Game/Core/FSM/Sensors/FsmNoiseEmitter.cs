using System;
using UnityEngine;

public readonly struct FsmNoiseStimulus
{
    public FsmNoiseStimulus(Vector3 position, float radius, GameObject source)
    {
        Position = position;
        Radius = radius;
        Source = source;
    }

    public Vector3 Position { get; }
    public float Radius { get; }
    public GameObject Source { get; }
}

public class FsmNoiseEmitter : MonoBehaviour
{
    public static event Action<FsmNoiseStimulus> NoiseEmitted;

    [SerializeField] private Transform origin;
    [SerializeField, Min(0.1f)] private float defaultRadius = 10f;
    [SerializeField] private GameObject sourceOverride;

    public void EmitDefaultNoise()
    {
        EmitNoise(defaultRadius);
    }

    public void EmitNoise(float radius)
    {
        var source = sourceOverride != null ? sourceOverride : gameObject;
        EmitNoise(GetOriginPosition(), radius, source);
    }

    public static void EmitNoise(Vector3 position, float radius, GameObject source = null)
    {
        NoiseEmitted?.Invoke(new FsmNoiseStimulus(position, radius, source));
    }

    private Vector3 GetOriginPosition()
    {
        return origin != null ? origin.position : transform.position;
    }
}
