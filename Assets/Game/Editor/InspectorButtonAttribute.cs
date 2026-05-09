using System;
using UnityEngine;

[AttributeUsage(AttributeTargets.Method, Inherited = true)]
public sealed class InspectorButtonAttribute : PropertyAttribute
{
    public string Label { get; }

    public InspectorButtonAttribute(string label = null)
    {
        Label = label;
    }
}