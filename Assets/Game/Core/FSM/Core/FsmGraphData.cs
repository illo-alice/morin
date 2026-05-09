using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FsmStateNode
{
    public static readonly Vector2 DefaultSize = new Vector2(180f, 72f);

    [SerializeField] private string id;
    [SerializeField] private FsmStateBehaviour state;
    [SerializeField] private string customName;
    [SerializeField] private Vector2 position = new(120f, 120f);
    [SerializeField] private Vector2 size = default;

    public string Id
    {
        get => id;
        set => id = value;
    }

    public FsmStateBehaviour State
    {
        get => state;
        set => state = value;
    }

    public string CustomName
    {
        get => customName;
        set => customName = value;
    }

    public Vector2 Position
    {
        get => position;
        set => position = value;
    }

    public Vector2 Size
    {
        get => size == default ? DefaultSize : size;
        set => size = value;
    }

    public string DisplayName => !string.IsNullOrWhiteSpace(customName)
        ? customName
        : state != null ? state.GetType().Name : "(Missing State)";
}

[Serializable]
public class FsmConditionReference
{
    [SerializeField] private FsmConditionBehaviour condition;
    [SerializeField] private bool invert;

    public FsmConditionBehaviour Condition
    {
        get => condition;
        set => condition = value;
    }

    public bool Invert
    {
        get => invert;
        set => invert = value;
    }

    public bool IsMet()
    {
        if (condition == null)
            return false;

        bool result = condition.Evaluate();
        return invert ? !result : result;
    }
}

[Serializable]
public class FsmTransitionDefinition
{
    [SerializeField] private string id;
    [SerializeField] private string fromNodeId;
    [SerializeField] private string toNodeId;
    [SerializeField] private string displayName;
    [SerializeField] private bool isEnabled = true;
    [SerializeField] private Color lineColor = Color.white;
    [SerializeField] private List<FsmConditionReference> conditions = new();

    public string Id
    {
        get => id;
        set => id = value;
    }

    public string FromNodeId
    {
        get => fromNodeId;
        set => fromNodeId = value;
    }

    public string ToNodeId
    {
        get => toNodeId;
        set => toNodeId = value;
    }

    public string DisplayName
    {
        get => displayName;
        set => displayName = value;
    }

    public bool IsEnabled
    {
        get => isEnabled;
        set => isEnabled = value;
    }

    public Color LineColor
    {
        get => lineColor;
        set => lineColor = value;
    }

    public List<FsmConditionReference> Conditions => conditions;

    public bool AreConditionsMet()
    {
        if (!isEnabled)
            return false;

        if (conditions == null || conditions.Count == 0)
            return true;

        for (int i = 0; i < conditions.Count; i++)
        {
            var entry = conditions[i];
            if (entry == null || !entry.IsMet())
                return false;
        }

        return true;
    }
}
