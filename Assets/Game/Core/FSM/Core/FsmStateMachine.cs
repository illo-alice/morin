using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class FsmStateMachine : MonoBehaviour
{
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool evaluateTransitionsBeforeTick = true;
    [SerializeField] private bool evaluateTransitionsAfterTick;
    [SerializeField] private List<FsmStateNode> nodes = new();
    [SerializeField] private List<FsmTransitionDefinition> transitions = new();
    [SerializeField] private string startNodeId;

    private readonly Dictionary<string, FsmStateNode> _nodesById = new();
    private readonly Dictionary<FsmStateBehaviour, FsmStateNode> _nodesByState = new();
    private readonly Dictionary<string, List<FsmTransitionDefinition>> _transitionsByFromNodeId = new();

    private bool _initialized;
    private bool _runtimeCacheDirty = true;
    private bool _isRunning;
    private FsmStateNode _currentNode;

    public IReadOnlyList<FsmStateNode> Nodes => nodes;
    public IReadOnlyList<FsmTransitionDefinition> Transitions => transitions;
    public FsmStateBehaviour CurrentState { get; private set; }
    public FsmStateBehaviour PreviousState { get; private set; }
    public float TimeInState { get; private set; }
    public string StartNodeId => startNodeId;
    public bool IsRunning => _isRunning;

    public event Action<FsmStateBehaviour, FsmStateBehaviour> StateChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnEnable()
    {
        if (Application.isPlaying && playOnEnable)
            Play();
    }

    private void OnDisable()
    {
        if (Application.isPlaying)
            Stop();
    }

    private void Update()
    {
        if (!_isRunning)
            return;

        TimeInState += Time.deltaTime;

        if (evaluateTransitionsBeforeTick)
            TryProcessTransitions();

        CurrentState?.OnStateTick();

        if (evaluateTransitionsAfterTick)
            TryProcessTransitions();
    }

    private void OnValidate()
    {
        EnsureSerializedData();
        _runtimeCacheDirty = true;
    }

    public void EnsureSerializedData()
    {
        nodes ??= new List<FsmStateNode>();
        transitions ??= new List<FsmTransitionDefinition>();

        var usedNodeIds = new HashSet<string>();
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == null)
                continue;

            if (string.IsNullOrWhiteSpace(node.Id) || !usedNodeIds.Add(node.Id))
            {
                node.Id = Guid.NewGuid().ToString("N");
                usedNodeIds.Add(node.Id);
            }
        }

        var usedTransitionIds = new HashSet<string>();
        for (int i = 0; i < transitions.Count; i++)
        {
            var transition = transitions[i];
            if (transition == null)
                continue;

            if (string.IsNullOrWhiteSpace(transition.Id) || !usedTransitionIds.Add(transition.Id))
            {
                transition.Id = Guid.NewGuid().ToString("N");
                usedTransitionIds.Add(transition.Id);
            }
        }
    }

    public void EnsureInitialized()
    {
        EnsureSerializedData();

        if (_initialized && !_runtimeCacheDirty)
            return;

        BuildRuntimeCache();
        _initialized = true;
        _runtimeCacheDirty = false;
    }

    public void Play()
    {
        EnsureInitialized();

        if (_isRunning)
            return;

        var startNode = ResolveStartNode();
        if (startNode == null || startNode.State == null)
            return;

        _isRunning = true;
        ChangeState(startNode);
    }

    public void Stop()
    {
        if (!_isRunning)
            return;

        _isRunning = false;

        if (CurrentState != null)
        {
            CurrentState.OnStateExit();
            PreviousState = CurrentState;
        }

        CurrentState = null;
        _currentNode = null;
        TimeInState = 0f;
    }

    public bool TrySetState(FsmStateBehaviour nextState)
    {
        EnsureInitialized();

        if (nextState == null || !_nodesByState.TryGetValue(nextState, out var node))
            return false;

        ChangeState(node);
        return true;
    }

    public bool TrySetState(string nodeId)
    {
        EnsureInitialized();

        if (!_nodesById.TryGetValue(nodeId, out var node))
            return false;

        ChangeState(node);
        return true;
    }

    public bool TryGetNodeById(string nodeId, out FsmStateNode node)
    {
        EnsureInitialized();
        return _nodesById.TryGetValue(nodeId, out node);
    }

    public bool TryGetNodeForState(FsmStateBehaviour state, out FsmStateNode node)
    {
        EnsureInitialized();
        if (state == null)
        {
            node = null;
            return false;
        }

        return _nodesByState.TryGetValue(state, out node);
    }

    public bool IsStartNode(string nodeId)
    {
        return !string.IsNullOrWhiteSpace(nodeId) && nodeId == startNodeId;
    }

    public void SetStartNode(string nodeId)
    {
        startNodeId = nodeId;
        _runtimeCacheDirty = true;
    }

    public FsmStateNode EnsureNodeForState(FsmStateBehaviour state, Vector2? positionOverride = null)
    {
        if (state == null)
            return null;

        EnsureSerializedData();

        for (int i = 0; i < nodes.Count; i++)
        {
            var existingNode = nodes[i];
            if (existingNode != null && existingNode.State == state)
            {
                if (positionOverride.HasValue)
                    existingNode.Position = positionOverride.Value;

                _runtimeCacheDirty = true;
                return existingNode;
            }
        }

        var node = new FsmStateNode
        {
            Id = Guid.NewGuid().ToString("N"),
            State = state,
            Position = positionOverride ?? new Vector2(120f + nodes.Count * 220f, 160f)
        };

        nodes.Add(node);

        if (string.IsNullOrWhiteSpace(startNodeId))
            startNodeId = node.Id;

        _runtimeCacheDirty = true;
        return node;
    }

    public FsmTransitionDefinition CreateTransition(string fromNodeId, string toNodeId)
    {
        EnsureSerializedData();

        var transition = new FsmTransitionDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            FromNodeId = fromNodeId,
            ToNodeId = toNodeId
        };

        transitions.Add(transition);
        _runtimeCacheDirty = true;
        return transition;
    }

    public bool RemoveNode(string nodeId)
    {
        bool removed = false;

        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            var node = nodes[i];
            if (node != null && node.Id == nodeId)
            {
                nodes.RemoveAt(i);
                removed = true;
            }
        }

        if (!removed)
            return false;

        for (int i = transitions.Count - 1; i >= 0; i--)
        {
            var transition = transitions[i];
            if (transition == null)
                continue;

            if (transition.FromNodeId == nodeId || transition.ToNodeId == nodeId)
                transitions.RemoveAt(i);
        }

        if (startNodeId == nodeId)
            startNodeId = nodes.Count > 0 ? nodes[0]?.Id : string.Empty;

        _runtimeCacheDirty = true;
        return true;
    }

    public bool RemoveTransition(string transitionId)
    {
        for (int i = transitions.Count - 1; i >= 0; i--)
        {
            var transition = transitions[i];
            if (transition != null && transition.Id == transitionId)
            {
                transitions.RemoveAt(i);
                _runtimeCacheDirty = true;
                return true;
            }
        }

        return false;
    }

    public void SyncStatesFromHierarchy()
    {
        EnsureSerializedData();

        var states = GetComponentsInChildren<FsmStateBehaviour>(true);
        var validStates = new HashSet<FsmStateBehaviour>(states);

        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            var node = nodes[i];
            if (node == null || node.State == null || !validStates.Contains(node.State))
            {
                var nodeId = node != null ? node.Id : string.Empty;
                nodes.RemoveAt(i);

                if (!string.IsNullOrWhiteSpace(nodeId))
                {
                    for (int j = transitions.Count - 1; j >= 0; j--)
                    {
                        var transition = transitions[j];
                        if (transition == null)
                            continue;

                        if (transition.FromNodeId == nodeId || transition.ToNodeId == nodeId)
                            transitions.RemoveAt(j);
                    }
                }
            }
        }

        for (int i = 0; i < states.Length; i++)
            EnsureNodeForState(states[i]);

        if (!string.IsNullOrWhiteSpace(startNodeId) && !ContainsNode(startNodeId))
            startNodeId = nodes.Count > 0 ? nodes[0]?.Id : string.Empty;

        _runtimeCacheDirty = true;
    }

    public void CleanupMissingReferences()
    {
        EnsureSerializedData();

        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            var node = nodes[i];
            if (node == null || node.State == null)
                nodes.RemoveAt(i);
        }

        for (int i = transitions.Count - 1; i >= 0; i--)
        {
            var transition = transitions[i];
            if (transition == null || !ContainsNode(transition.FromNodeId) || !ContainsNode(transition.ToNodeId))
            {
                transitions.RemoveAt(i);
                continue;
            }

            for (int j = transition.Conditions.Count - 1; j >= 0; j--)
            {
                var condition = transition.Conditions[j];
                if (condition == null || condition.Condition == null)
                    transition.Conditions.RemoveAt(j);
            }
        }

        if (!string.IsNullOrWhiteSpace(startNodeId) && !ContainsNode(startNodeId))
            startNodeId = nodes.Count > 0 ? nodes[0]?.Id : string.Empty;

        _runtimeCacheDirty = true;
    }

    public void AutoLayout()
    {
        const float startX = 120f;
        const float startY = 140f;
        const float spacingX = 240f;
        const float spacingY = 140f;
        const int columnCount = 4;

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == null)
                continue;

            int x = i % columnCount;
            int y = i / columnCount;
            node.Position = new Vector2(startX + x * spacingX, startY + y * spacingY);
        }
    }

    private void BuildRuntimeCache()
    {
        _nodesById.Clear();
        _nodesByState.Clear();
        _transitionsByFromNodeId.Clear();

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == null || node.State == null || string.IsNullOrWhiteSpace(node.Id))
                continue;

            _nodesById[node.Id] = node;
            _nodesByState[node.State] = node;
            node.State.SetMachine(this);
        }

        for (int i = 0; i < transitions.Count; i++)
        {
            var transition = transitions[i];
            if (transition == null)
                continue;

            if (!_nodesById.ContainsKey(transition.FromNodeId) || !_nodesById.ContainsKey(transition.ToNodeId))
                continue;

            if (!_transitionsByFromNodeId.TryGetValue(transition.FromNodeId, out var list))
            {
                list = new List<FsmTransitionDefinition>();
                _transitionsByFromNodeId.Add(transition.FromNodeId, list);
            }

            list.Add(transition);

            for (int j = 0; j < transition.Conditions.Count; j++)
            {
                var conditionRef = transition.Conditions[j];
                if (conditionRef?.Condition != null)
                    conditionRef.Condition.SetMachine(this);
            }
        }
    }

    private FsmStateNode ResolveStartNode()
    {
        EnsureInitialized();

        if (!string.IsNullOrWhiteSpace(startNodeId) && _nodesById.TryGetValue(startNodeId, out var explicitStart))
            return explicitStart;

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node != null && node.State != null)
                return node;
        }

        return null;
    }

    private bool TryProcessTransitions()
    {
        if (_currentNode == null || !_transitionsByFromNodeId.TryGetValue(_currentNode.Id, out var outgoing))
            return false;

        for (int i = 0; i < outgoing.Count; i++)
        {
            var transition = outgoing[i];
            if (transition == null || !transition.AreConditionsMet())
                continue;

            if (_nodesById.TryGetValue(transition.ToNodeId, out var nextNode))
            {
                ChangeState(nextNode);
                return true;
            }
        }

        return false;
    }

    private void ChangeState(FsmStateNode nextNode)
    {
        if (nextNode == null || nextNode.State == null)
            return;

        if (_currentNode != null && _currentNode.Id == nextNode.Id)
            return;

        var oldState = CurrentState;
        oldState?.OnStateExit();

        PreviousState = oldState;
        _currentNode = nextNode;
        CurrentState = nextNode.State;
        TimeInState = 0f;

        CurrentState.SetMachine(this);
        CurrentState.OnStateEnter();
        StateChanged?.Invoke(oldState, CurrentState);
    }

    private bool ContainsNode(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
            return false;

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node != null && node.Id == nodeId)
                return true;
        }

        return false;
    }
}
