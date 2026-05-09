#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public class FsmGraphWindow : EditorWindow
{
    private const float ToolbarHeight = 26f;
    private const float CanvasSize = 5000f;
    private const float SplitterWidth = 5f;
    private const float MinInspectorWidth = 260f;
    private const float MinZoom = 0.45f;
    private const float MaxZoom = 1.8f;
    private const float MinCanvasWidth = 140f;
    private const float ResizeHandleThickness = 8f;
    private const float MinNodeWidth = 140f;
    private const float MinNodeHeight = 56f;
    private static readonly Color DefaultStartNodeColor = new Color(0.28f, 0.78f, 0.42f, 0.95f);
    private static readonly Color DefaultRegularNodeColor = new Color(0.26f, 0.26f, 0.3f, 0.95f);
    private static readonly Color DefaultSelectedNodeColor = new Color(0.95f, 0.72f, 0.18f, 0.95f);

    private FsmStateMachine _machine;
    private Vector2 _canvasScroll;
    private Vector2 _inspectorScroll;
    private float _inspectorWidth = 360f;
    private float _zoom = 1f;
    private Color _startNodeColor;
    private Color _regularNodeColor;
    private Color _selectedNodeColor;
    private string _selectedNodeId;
    private string _selectedEdgeKey;
    private string _draggingNodeId;
    private string _resizingNodeId;
    private string _renamingNodeId;
    private string _renameBuffer;
    private Vector2 _dragOffset;
    private Vector2 _resizeStartMouseGraph;
    private Vector2 _resizeStartPosition;
    private Vector2 _resizeStartSize;
    private ResizeEdge _activeResizeEdge;
    private string _pendingTransitionFromNodeId;
    private bool _isResizingInspector;
    private bool _isPanningCanvas;
    private Vector2 _panStartMouse;
    private Vector2 _panStartScroll;

    private sealed class EdgeGroup
    {
        public string Key;
        public string NodeAId;
        public string NodeBId;
        public readonly List<FsmTransitionDefinition> ForwardTransitions = new List<FsmTransitionDefinition>();
        public readonly List<FsmTransitionDefinition> BackwardTransitions = new List<FsmTransitionDefinition>();

        public bool IsBidirectional => ForwardTransitions.Count > 0 && BackwardTransitions.Count > 0;
        public bool HasAnyTransitions => ForwardTransitions.Count > 0 || BackwardTransitions.Count > 0;
    }

    private readonly Dictionary<string, float> _lastNodeClickTimeById = new Dictionary<string, float>();

    private enum ResizeEdge
    {
        None,
        Left,
        Right,
        Bottom
    }

    [MenuItem("Tools/FSM/Graph")]
    private static void Open()
    {
        GetWindow<FsmGraphWindow>("FSM Graph");
    }

    private void OnEnable()
    {
        LoadEditorColors();
        Selection.selectionChanged += OnSelectionChanged;
        TryAssignFromSelection();
    }

    private void OnDisable()
    {
        Selection.selectionChanged -= OnSelectionChanged;
    }

    private void OnSelectionChanged()
    {
        if (_machine == null)
            TryAssignFromSelection();

        Repaint();
    }

    private void OnGUI()
    {
        DrawToolbar();

        if (_machine == null)
        {
            EditorGUILayout.HelpBox("Select an object with FsmStateMachine or assign it in the toolbar.", MessageType.Info);
            return;
        }

        _machine.EnsureSerializedData();

        Rect bodyRect = new Rect(0f, ToolbarHeight, position.width, position.height - ToolbarHeight);
        _inspectorWidth = Mathf.Clamp(_inspectorWidth, MinInspectorWidth, Mathf.Max(MinInspectorWidth, bodyRect.width - MinCanvasWidth));
        Rect canvasRect = new Rect(bodyRect.x, bodyRect.y, bodyRect.width - _inspectorWidth - SplitterWidth, bodyRect.height);
        Rect splitterRect = new Rect(canvasRect.xMax, bodyRect.y, SplitterWidth, bodyRect.height);
        Rect inspectorRect = new Rect(splitterRect.xMax, bodyRect.y, _inspectorWidth, bodyRect.height);

        DrawCanvas(canvasRect);
        DrawSplitter(splitterRect);
        DrawInspector(inspectorRect);
    }

    private void DrawToolbar()
    {
        Rect toolbarRect = new Rect(0f, 0f, position.width, ToolbarHeight);
        GUILayout.BeginArea(toolbarRect, EditorStyles.toolbar);
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("FSM", EditorStyles.toolbarButton, GUILayout.Width(60f)))
        {
            ClearSelection();
            GUI.FocusControl(null);
        }

        var nextMachine = (FsmStateMachine)EditorGUILayout.ObjectField(_machine, typeof(FsmStateMachine), true, GUILayout.Width(320f));
        if (nextMachine != _machine)
        {
            _machine = nextMachine;
            ClearSelection();
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    private void DrawCanvas(Rect canvasRect)
    {
        GUI.Box(canvasRect, GUIContent.none);
        HandleCanvasNavigation(canvasRect);

        Rect viewRect = new Rect(0f, 0f, CanvasSize * _zoom, CanvasSize * _zoom);
        _canvasScroll = GUI.BeginScrollView(canvasRect, _canvasScroll, viewRect);

        DrawGrid(viewRect, 32f * _zoom, new Color(1f, 1f, 1f, 0.035f));
        DrawGrid(viewRect, 128f * _zoom, new Color(1f, 1f, 1f, 0.08f));

        HandleCanvasDragAndDrop(viewRect);
        DrawTransitions();
        DrawPendingTransitionPreview();
        DrawNodes();
        HandleCanvasContextClick();

        GUI.EndScrollView();
    }

    private void DrawInspector(Rect inspectorRect)
    {
        GUILayout.BeginArea(inspectorRect, EditorStyles.helpBox);
        _inspectorScroll = EditorGUILayout.BeginScrollView(_inspectorScroll);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("FSM", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("UI Settings", GUILayout.Width(92f)))
            FsmGraphAppearanceWindow.Open(this);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.ObjectField("Machine", _machine, typeof(FsmStateMachine), true);

        EditorGUILayout.Space(8f);

        if (!string.IsNullOrWhiteSpace(_selectedEdgeKey) && TryGetSelectedEdgeGroup(out var edgeGroup))
        {
            DrawEdgeInspector(edgeGroup);
        }
        else if (!string.IsNullOrWhiteSpace(_selectedNodeId) && TryGetSelectedNode(out var node))
        {
            DrawNodeInspector(node);
        }
        else
        {
            DrawMachineInspector();
        }

        EditorGUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawMachineInspector()
    {
        EditorGUILayout.HelpBox("Select a node or transition in the graph to edit it.", MessageType.Info);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Available States", EditorStyles.boldLabel);

        var states = _machine.GetComponentsInChildren<FsmStateBehaviour>(true);
        for (int i = 0; i < states.Length; i++)
        {
            var state = states[i];
            bool isAdded = _machine.TryGetNodeForState(state, out var existingNode);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(GetStateListLabel(state, existingNode));

            if (isAdded)
            {
                GUI.enabled = false;
                GUILayout.Button("Added", GUILayout.Width(60f));
                GUI.enabled = true;
            }
            else if (GUILayout.Button("Add", GUILayout.Width(60f)))
            {
                RecordMachine("Add FSM state node");
                var node = _machine.EnsureNodeForState(state, new Vector2(180f + i * 24f, 180f + i * 24f));
                _selectedNodeId = node.Id;
                _selectedEdgeKey = null;
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Available Conditions", EditorStyles.boldLabel);

        var conditions = _machine.GetComponentsInChildren<FsmConditionBehaviour>(true);
        for (int i = 0; i < conditions.Length; i++)
        {
            EditorGUILayout.ObjectField(conditions[i], typeof(FsmConditionBehaviour), true);
        }
    }

    private void DrawNodeInspector(FsmStateNode node)
    {
        EditorGUILayout.LabelField("State Node", EditorStyles.boldLabel);

        var nextState = (FsmStateBehaviour)EditorGUILayout.ObjectField("State", node.State, typeof(FsmStateBehaviour), true);
        if (nextState != node.State)
        {
            RecordMachine("Change FSM state node");
            node.State = nextState;
        }

        var nextPosition = EditorGUILayout.Vector2Field("Position", node.Position);
        if (nextPosition != node.Position)
        {
            RecordMachine("Move FSM state node");
            node.Position = nextPosition;
        }

        var nextSize = EditorGUILayout.Vector2Field("Size", node.Size);
        nextSize.x = Mathf.Max(MinNodeWidth, nextSize.x);
        nextSize.y = Mathf.Max(MinNodeHeight, nextSize.y);
        if (nextSize != node.Size)
        {
            RecordMachine("Resize FSM node");
            node.Size = nextSize;
        }

        bool isStart = _machine.IsStartNode(node.Id);
        bool nextIsStart = EditorGUILayout.Toggle("Start State", isStart);
        if (nextIsStart != isStart && nextIsStart)
        {
            RecordMachine("Set FSM start node");
            _machine.SetStartNode(node.Id);
        }

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Connected Edges", EditorStyles.boldLabel);

        var edgeGroups = BuildEdgeGroups();
        for (int i = 0; i < edgeGroups.Count; i++)
        {
            var edgeGroup = edgeGroups[i];
            if (edgeGroup.NodeAId != node.Id && edgeGroup.NodeBId != node.Id)
                continue;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(GetEdgeLabel(edgeGroup));
            if (GUILayout.Button("Select", GUILayout.Width(60f)))
            {
                _selectedEdgeKey = edgeGroup.Key;
                _selectedNodeId = null;
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(8f);

        if (GUILayout.Button("Create Transition"))
        {
            _pendingTransitionFromNodeId = node.Id;
            _selectedEdgeKey = null;
        }

        if (GUILayout.Button("Delete Node"))
        {
            RecordMachine("Delete FSM state node");
            _machine.RemoveNode(node.Id);
            ClearSelection();
        }
    }

    private void DrawEdgeInspector(EdgeGroup edgeGroup)
    {
        EditorGUILayout.LabelField("Edge", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Between", GetNodeName(edgeGroup.NodeAId) + " <-> " + GetNodeName(edgeGroup.NodeBId));
        EditorGUILayout.LabelField("Mode", edgeGroup.IsBidirectional ? "Bidirectional" : "Single Direction");

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Transitions", EditorStyles.boldLabel);

        DrawTransitionList(edgeGroup, edgeGroup.ForwardTransitions, edgeGroup.NodeAId, edgeGroup.NodeBId);
        DrawTransitionList(edgeGroup, edgeGroup.BackwardTransitions, edgeGroup.NodeBId, edgeGroup.NodeAId);

        EditorGUILayout.Space(8f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add " + GetNodeName(edgeGroup.NodeAId) + " -> " + GetNodeName(edgeGroup.NodeBId)))
        {
            RecordMachine("Add FSM transition");
            _machine.CreateTransition(edgeGroup.NodeAId, edgeGroup.NodeBId);
        }
        if (GUILayout.Button("Add " + GetNodeName(edgeGroup.NodeBId) + " -> " + GetNodeName(edgeGroup.NodeAId)))
        {
            RecordMachine("Add FSM transition");
            _machine.CreateTransition(edgeGroup.NodeBId, edgeGroup.NodeAId);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawTransitionList(EdgeGroup edgeGroup, List<FsmTransitionDefinition> transitions, string fromNodeId, string toNodeId)
    {
        if (transitions.Count == 0)
            return;

        string transitionIdToDelete = null;

        EditorGUILayout.Space(8f);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(GetNodeName(fromNodeId) + " -> " + GetNodeName(toNodeId), EditorStyles.boldLabel);
        EditorGUILayout.Space(4f);

        for (int transitionIndex = 0; transitionIndex < transitions.Count; transitionIndex++)
        {
            var transition = transitions[transitionIndex];
            if (transition == null)
                continue;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Transition " + (transitionIndex + 1), EditorStyles.boldLabel);
            EditorGUILayout.Space(3f);

            bool nextEnabled = EditorGUILayout.Toggle("Enabled", transition.IsEnabled);
            if (nextEnabled != transition.IsEnabled)
            {
                RecordMachine("Toggle FSM transition");
                transition.IsEnabled = nextEnabled;
            }

            string nextDisplayName = EditorGUILayout.TextField("Name", transition.DisplayName ?? string.Empty);
            if (nextDisplayName != (transition.DisplayName ?? string.Empty))
            {
                RecordMachine("Rename FSM transition");
                transition.DisplayName = nextDisplayName;
            }

            Color nextColor = EditorGUILayout.ColorField("Line Color", transition.LineColor);
            if (nextColor != transition.LineColor)
            {
                RecordMachine("Change FSM transition color");
                transition.LineColor = nextColor;
            }

            int validConditionCount = GetValidConditionCount(transition);
            string conditionSummary = validConditionCount == 1 ? "1 condition" : validConditionCount + " conditions";
            if (validConditionCount == 0)
                conditionSummary = "No conditions";

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(conditionSummary, EditorStyles.miniBoldLabel);
            if (GUILayout.Button("Edit Conditions", GUILayout.Width(120f)))
            {
                FsmTransitionConditionsWindow.Open(_machine, transition);
            }
            EditorGUILayout.EndHorizontal();

            if (validConditionCount == 0)
            {
                EditorGUILayout.HelpBox("A transition without conditions will always fire first.", MessageType.Warning);
            }

            if (GUILayout.Button("Delete Transition"))
            {
                transitionIdToDelete = transition.Id;
            }

            if (GUILayout.Button("Change Direction"))
            {
                RecordMachine("Change FSM transition direction");
                string oldFrom = transition.FromNodeId;
                transition.FromNodeId = transition.ToNodeId;
                transition.ToNodeId = oldFrom;
                _selectedEdgeKey = GetUnorderedPairKey(
                    string.CompareOrdinal(transition.FromNodeId, transition.ToNodeId) <= 0 ? transition.FromNodeId : transition.ToNodeId,
                    string.CompareOrdinal(transition.FromNodeId, transition.ToNodeId) <= 0 ? transition.ToNodeId : transition.FromNodeId);
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndVertical();

            if (transitionIdToDelete != null)
                break;
        }

        EditorGUILayout.EndVertical();

        if (transitionIdToDelete != null)
        {
            RecordMachine("Delete FSM transition");
            _machine.RemoveTransition(transitionIdToDelete);
            _selectedEdgeKey = edgeGroup.Key;
            GUIUtility.ExitGUI();
        }
    }

    private void DrawNodes()
    {
        var currentEvent = Event.current;
        var nodes = _machine.Nodes;

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == null)
                continue;

            Rect rect = GetNodeRect(node);
            DrawNodeBox(node, rect);
            HandleNodeInput(node, rect, currentEvent);
        }
    }

    private void DrawNodeBox(FsmStateNode node, Rect rect)
    {
        bool isSelected = node.Id == _selectedNodeId;
        if (isSelected)
            DrawSelectedNodeGlow(rect);

        Color previousColor = GUI.color;
        GUI.color = GetNodeColor(node);
        GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
        GUI.color = previousColor;

        Rect headerRect = new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, 20f);
        if (_renamingNodeId == node.Id)
        {
            GUI.SetNextControlName("RenameNodeField");
            string nextName = EditorGUI.TextField(headerRect, _renameBuffer ?? node.DisplayName);
            if (nextName != _renameBuffer)
                _renameBuffer = nextName;

            HandleRenameInput(node);
        }
        else
        {
            EditorGUI.LabelField(headerRect, node.DisplayName, EditorStyles.boldLabel);
        }

        if (_machine.IsStartNode(node.Id))
        {
            Rect startRect = new Rect(rect.x + rect.width - 46f, rect.y + 8f, 38f, 16f);
            GUI.Label(startRect, "START", EditorStyles.miniBoldLabel);
        }

        DrawNodeResizeHandles(rect);
    }

    private void DrawSelectedNodeGlow(Rect rect)
    {
        Color previousColor = GUI.color;

        Color outerColor = _selectedNodeColor;
        outerColor.a = 0.12f;
        GUI.color = outerColor;
        GUI.Box(new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f), GUIContent.none, EditorStyles.helpBox);

        Color innerColor = _selectedNodeColor;
        innerColor.a = 0.22f;
        GUI.color = innerColor;
        GUI.Box(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), GUIContent.none, EditorStyles.helpBox);

        GUI.color = previousColor;
    }

    private void HandleNodeInput(FsmStateNode node, Rect rect, Event currentEvent)
    {
        Vector2 graphMousePosition = CanvasToGraph(currentEvent.mousePosition);
        Rect graphRect = GetNodeGraphRect(node);
        ResizeEdge resizeEdge = GetResizeEdge(graphRect, graphMousePosition);

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && resizeEdge != ResizeEdge.None)
        {
            _selectedNodeId = node.Id;
            _selectedEdgeKey = null;
            _resizingNodeId = node.Id;
            _activeResizeEdge = resizeEdge;
            _resizeStartMouseGraph = graphMousePosition;
            _resizeStartPosition = node.Position;
            _resizeStartSize = node.Size;
            currentEvent.Use();
            return;
        }

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && graphRect.Contains(graphMousePosition))
        {
            bool isDoubleClick = false;
            if (_lastNodeClickTimeById.TryGetValue(node.Id, out var lastClickTime))
            {
                isDoubleClick = EditorApplication.timeSinceStartup - lastClickTime <= 0.3d;
            }
            _lastNodeClickTimeById[node.Id] = (float)EditorApplication.timeSinceStartup;

            if (!string.IsNullOrWhiteSpace(_pendingTransitionFromNodeId) && _pendingTransitionFromNodeId != node.Id)
            {
                RecordMachine("Create FSM transition");
                var transition = _machine.CreateTransition(_pendingTransitionFromNodeId, node.Id);
                _selectedEdgeKey = GetUnorderedPairKey(
                    string.CompareOrdinal(transition.FromNodeId, transition.ToNodeId) <= 0 ? transition.FromNodeId : transition.ToNodeId,
                    string.CompareOrdinal(transition.FromNodeId, transition.ToNodeId) <= 0 ? transition.ToNodeId : transition.FromNodeId);
                _selectedNodeId = null;
                _pendingTransitionFromNodeId = null;
                currentEvent.Use();
                return;
            }

            if (isDoubleClick)
            {
                BeginRenameNode(node);
                currentEvent.Use();
                return;
            }

            _selectedNodeId = node.Id;
            _selectedEdgeKey = null;
            _draggingNodeId = node.Id;
            _dragOffset = graphMousePosition - node.Position;
            currentEvent.Use();
            Repaint();
            return;
        }

        if (currentEvent.type == EventType.MouseDrag && currentEvent.button == 0 && _draggingNodeId == node.Id)
        {
            RecordMachine("Move FSM node");
            node.Position = graphMousePosition - _dragOffset;
            currentEvent.Use();
            Repaint();
            return;
        }

        if (currentEvent.type == EventType.MouseDrag && currentEvent.button == 0 && _resizingNodeId == node.Id)
        {
            RecordMachine("Resize FSM node");
            Vector2 delta = graphMousePosition - _resizeStartMouseGraph;
            Vector2 newPosition = _resizeStartPosition;
            Vector2 newSize = _resizeStartSize;

            switch (_activeResizeEdge)
            {
                case ResizeEdge.Left:
                {
                    float desiredWidth = _resizeStartSize.x - delta.x;
                    desiredWidth = Mathf.Max(MinNodeWidth, desiredWidth);
                    float consumedDelta = _resizeStartSize.x - desiredWidth;
                    newPosition.x = _resizeStartPosition.x + consumedDelta;
                    newSize.x = desiredWidth;
                    break;
                }
                case ResizeEdge.Right:
                    newSize.x = Mathf.Max(MinNodeWidth, _resizeStartSize.x + delta.x);
                    break;
                case ResizeEdge.Bottom:
                    newSize.y = Mathf.Max(MinNodeHeight, _resizeStartSize.y + delta.y);
                    break;
            }

            node.Position = newPosition;
            node.Size = newSize;
            currentEvent.Use();
            Repaint();
            return;
        }

        if (currentEvent.type == EventType.MouseUp && currentEvent.button == 0 && _draggingNodeId == node.Id)
        {
            _draggingNodeId = null;
            currentEvent.Use();
            return;
        }

        if (currentEvent.type == EventType.MouseUp && currentEvent.button == 0 && _resizingNodeId == node.Id)
        {
            _resizingNodeId = null;
            _activeResizeEdge = ResizeEdge.None;
            currentEvent.Use();
            return;
        }

        if (currentEvent.type == EventType.ContextClick && graphRect.Contains(graphMousePosition))
        {
            ShowNodeContextMenu(node);
            currentEvent.Use();
        }
    }

    private void DrawTransitions()
    {
        Event currentEvent = Event.current;
        var edgeGroups = BuildEdgeGroups();

        Handles.BeginGUI();

        for (int i = 0; i < edgeGroups.Count; i++)
        {
            var edgeGroup = edgeGroups[i];
            if (edgeGroup == null || !edgeGroup.HasAnyTransitions)
                continue;

            if (!_machine.TryGetNodeById(edgeGroup.NodeAId, out var nodeA) ||
                !_machine.TryGetNodeById(edgeGroup.NodeBId, out var nodeB))
            {
                continue;
            }

            Rect rectA = GetNodeRect(nodeA);
            Rect rectB = GetNodeRect(nodeB);

            GetEdgeCurve(
                edgeGroup,
                rectA,
                rectB,
                out Vector3 start,
                out Vector3 end,
                out Vector3 startTangent,
                out Vector3 endTangent,
                out Vector2 labelPosition,
                out Color startColor,
                out Color endColor);

            bool isSelected = edgeGroup.Key == _selectedEdgeKey;
            float thickness = isSelected ? 4f : 2.5f;

            DrawGradientBezier(start, end, startTangent, endTangent, startColor, endColor, thickness);

            if (edgeGroup.IsBidirectional)
            {
                DrawArrowHead(start, startTangent, startColor);
                DrawArrowHead(end, endTangent, endColor);
            }
            else
            {
                DrawArrowHead(end, endTangent, endColor);
            }

            Rect labelRect = new Rect(labelPosition.x - 60f, labelPosition.y - 10f, 120f, 20f);
            GUI.Label(labelRect, GetEdgeSummary(edgeGroup), EditorStyles.centeredGreyMiniLabel);

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0)
            {
                float distance = HandleUtility.DistancePointBezier(currentEvent.mousePosition, start, end, startTangent, endTangent);
                if (distance <= 10f)
                {
                    _selectedEdgeKey = edgeGroup.Key;
                    _selectedNodeId = null;
                    currentEvent.Use();
                    Repaint();
                    break;
                }
            }
        }

        Handles.EndGUI();
    }

    private void DrawPendingTransitionPreview()
    {
        if (string.IsNullOrWhiteSpace(_pendingTransitionFromNodeId))
            return;

        if (!_machine.TryGetNodeById(_pendingTransitionFromNodeId, out var fromNode))
            return;

        Rect fromRect = GetNodeRect(fromNode);
        Vector3 start = new Vector3(fromRect.xMax, fromRect.center.y, 0f);
        Vector3 end = GraphToCanvas(CanvasToGraph(Event.current.mousePosition));
        Vector3 startTangent = start + Vector3.right * 70f;
        Vector3 endTangent = end + Vector3.left * 70f;

        Handles.BeginGUI();
        Handles.DrawBezier(
            start,
            end,
            startTangent,
            endTangent,
            new Color(0.2f, 1f, 0.7f, 0.85f),
            null,
            3f);
        DrawArrowHead(end, endTangent, new Color(0.2f, 1f, 0.7f, 0.85f));
        Handles.EndGUI();

        if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseDrag)
            Repaint();
    }

    private void DrawGrid(Rect viewRect, float spacing, Color color)
    {
        Handles.BeginGUI();
        Handles.color = color;

        for (float x = 0; x < viewRect.width; x += spacing)
        {
            Handles.DrawLine(new Vector3(x, 0f), new Vector3(x, viewRect.height));
        }

        for (float y = 0; y < viewRect.height; y += spacing)
        {
            Handles.DrawLine(new Vector3(0f, y), new Vector3(viewRect.width, y));
        }

        Handles.color = Color.white;
        Handles.EndGUI();
    }

    private void HandleCanvasContextClick()
    {
        Event currentEvent = Event.current;
        if (currentEvent.type != EventType.ContextClick)
            return;

        if (string.IsNullOrWhiteSpace(_pendingTransitionFromNodeId))
            return;

        GenericMenu menu = new GenericMenu();
        menu.AddItem(new GUIContent("Cancel Transition"), false, () =>
        {
            _pendingTransitionFromNodeId = null;
        });
        menu.ShowAsContext();
        currentEvent.Use();
    }

    private void HandleCanvasDragAndDrop(Rect viewRect)
    {
        Event currentEvent = Event.current;
        if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform)
            return;

        if (!viewRect.Contains(currentEvent.mousePosition))
            return;

        bool hasValidState = false;
        for (int i = 0; i < DragAndDrop.objectReferences.Length; i++)
        {
            if (DragAndDrop.objectReferences[i] is FsmStateBehaviour)
            {
                hasValidState = true;
                break;
            }
        }

        if (!hasValidState)
            return;

        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

        if (currentEvent.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            RecordMachine("Add FSM states from drag");

            Vector2 basePosition = CanvasToGraph(currentEvent.mousePosition);
            int addedCount = 0;

            for (int i = 0; i < DragAndDrop.objectReferences.Length; i++)
            {
                var state = DragAndDrop.objectReferences[i] as FsmStateBehaviour;
                if (state == null)
                    continue;

                Vector2 nodePosition = basePosition + new Vector2(addedCount * 28f, addedCount * 20f);
                var node = _machine.EnsureNodeForState(state, nodePosition);
                _selectedNodeId = node.Id;
                _selectedEdgeKey = null;
                addedCount++;
            }
        }

        currentEvent.Use();
    }

    private void ShowNodeContextMenu(FsmStateNode node)
    {
        GenericMenu menu = new GenericMenu();

        menu.AddItem(new GUIContent("Set As Start"), _machine.IsStartNode(node.Id), () =>
        {
            RecordMachine("Set FSM start node");
            _machine.SetStartNode(node.Id);
        });

        menu.AddItem(new GUIContent("Rename"), false, () =>
        {
            BeginRenameNode(node);
        });

        menu.AddItem(new GUIContent("Open Component Inspector"), false, () =>
        {
            FocusStateInInspector(node);
        });

        menu.AddItem(new GUIContent("Create Transition"), false, () =>
        {
            _pendingTransitionFromNodeId = node.Id;
            _selectedEdgeKey = null;
        });

        menu.AddItem(new GUIContent("Delete"), false, () =>
        {
            RecordMachine("Delete FSM node");
            _machine.RemoveNode(node.Id);
            ClearSelection();
        });

        menu.ShowAsContext();
    }

    private void DrawSplitter(Rect splitterRect)
    {
        EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeHorizontal);
        EditorGUI.DrawRect(splitterRect, new Color(1f, 1f, 1f, 0.08f));

        Event currentEvent = Event.current;
        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && splitterRect.Contains(currentEvent.mousePosition))
        {
            _isResizingInspector = true;
            currentEvent.Use();
        }

        if (_isResizingInspector && currentEvent.type == EventType.MouseDrag)
        {
            float rightWidth = position.width - currentEvent.mousePosition.x;
            _inspectorWidth = Mathf.Clamp(rightWidth, MinInspectorWidth, Mathf.Max(MinInspectorWidth, position.width - MinCanvasWidth));
            currentEvent.Use();
            Repaint();
        }

        if (_isResizingInspector && (currentEvent.type == EventType.MouseUp || currentEvent.rawType == EventType.MouseUp))
        {
            _isResizingInspector = false;
            currentEvent.Use();
        }
    }

    private void HandleCanvasNavigation(Rect canvasRect)
    {
        Event currentEvent = Event.current;

        if (currentEvent.control && currentEvent.type == EventType.ScrollWheel && canvasRect.Contains(currentEvent.mousePosition))
        {
            float previousZoom = _zoom;
            float zoomDelta = -currentEvent.delta.y * 0.05f;
            _zoom = Mathf.Clamp(_zoom + zoomDelta, MinZoom, MaxZoom);

            if (!Mathf.Approximately(previousZoom, _zoom))
            {
                Vector2 canvasLocalMouse = currentEvent.mousePosition - canvasRect.position;
                Vector2 graphMouseBeforeZoom = (_canvasScroll + canvasLocalMouse) / previousZoom;
                _canvasScroll = graphMouseBeforeZoom * _zoom - canvasLocalMouse;
                Repaint();
            }

            currentEvent.Use();
            return;
        }

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 2 && canvasRect.Contains(currentEvent.mousePosition))
        {
            _isPanningCanvas = true;
            _panStartMouse = currentEvent.mousePosition;
            _panStartScroll = _canvasScroll;
            currentEvent.Use();
        }

        if (_isPanningCanvas && currentEvent.type == EventType.MouseDrag && currentEvent.button == 2)
        {
            Vector2 delta = currentEvent.mousePosition - _panStartMouse;
            _canvasScroll = _panStartScroll - delta;
            currentEvent.Use();
            Repaint();
        }

        if (_isPanningCanvas && (currentEvent.type == EventType.MouseUp || currentEvent.rawType == EventType.MouseUp))
        {
            _isPanningCanvas = false;
            currentEvent.Use();
        }
    }

    private List<EdgeGroup> BuildEdgeGroups()
    {
        var groupsByKey = new Dictionary<string, EdgeGroup>();
        var transitions = _machine.Transitions;

        for (int i = 0; i < transitions.Count; i++)
        {
            var transition = transitions[i];
            if (transition == null)
                continue;

            string nodeAId = transition.FromNodeId;
            string nodeBId = transition.ToNodeId;
            if (string.CompareOrdinal(nodeAId, nodeBId) > 0)
            {
                var temp = nodeAId;
                nodeAId = nodeBId;
                nodeBId = temp;
            }

            string key = GetUnorderedPairKey(nodeAId, nodeBId);
            if (!groupsByKey.TryGetValue(key, out var edgeGroup))
            {
                edgeGroup = new EdgeGroup
                {
                    Key = key,
                    NodeAId = nodeAId,
                    NodeBId = nodeBId
                };
                groupsByKey.Add(key, edgeGroup);
            }

            if (transition.FromNodeId == edgeGroup.NodeAId && transition.ToNodeId == edgeGroup.NodeBId)
                edgeGroup.ForwardTransitions.Add(transition);
            else
                edgeGroup.BackwardTransitions.Add(transition);
        }

        return new List<EdgeGroup>(groupsByKey.Values);
    }

    private void GetEdgeCurve(
        EdgeGroup edgeGroup,
        Rect rectA,
        Rect rectB,
        out Vector3 start,
        out Vector3 end,
        out Vector3 startTangent,
        out Vector3 endTangent,
        out Vector2 labelPosition,
        out Color startColor,
        out Color endColor)
    {
        bool drawForward = edgeGroup.ForwardTransitions.Count > 0 || edgeGroup.IsBidirectional;
        Rect fromRect = drawForward ? rectA : rectB;
        Rect toRect = drawForward ? rectB : rectA;

        Vector2 fromCenter = fromRect.center;
        Vector2 toCenter = toRect.center;
        Vector2 delta = toCenter - fromCenter;

        bool horizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
        float reverseBend = 0f;

        if (horizontal)
        {
            if (delta.x >= 0f)
            {
                start = new Vector3(fromRect.xMax, fromRect.center.y, 0f);
                end = new Vector3(toRect.xMin, toRect.center.y, 0f);
            }
            else
            {
                start = new Vector3(fromRect.xMin, fromRect.center.y, 0f);
                end = new Vector3(toRect.xMax, toRect.center.y, 0f);
            }
        }
        else
        {
            if (delta.y >= 0f)
            {
                start = new Vector3(fromRect.center.x, fromRect.yMax, 0f);
                end = new Vector3(toRect.center.x, toRect.yMin, 0f);
            }
            else
            {
                start = new Vector3(fromRect.center.x, fromRect.yMin, 0f);
                end = new Vector3(toRect.center.x, toRect.yMax, 0f);
            }
        }

        float tangentLength = Mathf.Clamp(Vector2.Distance(start, end) * 0.35f, 60f * _zoom, 170f * _zoom);
        Vector2 tangentDir = horizontal
            ? (delta.x >= 0f ? Vector2.right : Vector2.left)
            : (delta.y >= 0f ? Vector2.up : Vector2.down);
        Vector2 perpendicular = horizontal ? Vector2.up : Vector2.right;
        Vector2 arcOffset = perpendicular * reverseBend;

        startTangent = start + (Vector3)(tangentDir * tangentLength) + (Vector3)arcOffset;
        endTangent = end - (Vector3)(tangentDir * tangentLength) + (Vector3)arcOffset;
        labelPosition = EvaluateCubicBezier(start, startTangent, endTangent, end, 0.5f);
        GetEdgeColors(edgeGroup, out startColor, out endColor);
    }

    private Vector2 EvaluateCubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float oneMinusT = 1f - t;
        return oneMinusT * oneMinusT * oneMinusT * p0 +
               3f * oneMinusT * oneMinusT * t * p1 +
               3f * oneMinusT * t * t * p2 +
               t * t * t * p3;
    }

    private void DrawArrowHead(Vector3 end, Vector3 endTangent, Color color)
    {
        Vector2 direction = ((Vector2)end - (Vector2)endTangent).normalized;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        const float length = 12f;
        const float width = 5f;

        Vector3 backPoint = end - (Vector3)(direction * length);
        Vector3 left = backPoint + (Vector3)(perpendicular * width);
        Vector3 right = backPoint - (Vector3)(perpendicular * width);

        Handles.color = color;
        Handles.DrawAAConvexPolygon(end, left, right);
        Handles.color = Color.white;
    }

    private void DrawGradientBezier(
        Vector3 start,
        Vector3 end,
        Vector3 startTangent,
        Vector3 endTangent,
        Color startColor,
        Color endColor,
        float thickness)
    {
        const int segmentCount = 24;
        Vector3 previousPoint = start;

        for (int i = 1; i <= segmentCount; i++)
        {
            float t = i / (float)segmentCount;
            Vector3 nextPoint = EvaluateCubicBezier(start, startTangent, endTangent, end, t);
            Color segmentColor = Color.Lerp(startColor, endColor, t);
            Handles.color = segmentColor;
            Handles.DrawAAPolyLine(thickness, previousPoint, nextPoint);
            previousPoint = nextPoint;
        }

        Handles.color = Color.white;
    }

    private void GetEdgeColors(EdgeGroup edgeGroup, out Color startColor, out Color endColor)
    {
        var enabledForward = FilterEnabledTransitions(edgeGroup.ForwardTransitions);
        var enabledBackward = FilterEnabledTransitions(edgeGroup.BackwardTransitions);

        if (edgeGroup.IsBidirectional)
        {
            startColor = AverageTransitionColor(enabledForward.Count > 0 ? enabledForward : edgeGroup.ForwardTransitions);
            endColor = AverageTransitionColor(enabledBackward.Count > 0 ? enabledBackward : edgeGroup.BackwardTransitions);
            return;
        }

        if (edgeGroup.ForwardTransitions.Count > 0)
        {
            var source = enabledForward.Count > 0 ? enabledForward : edgeGroup.ForwardTransitions;
            GetTransitionListGradient(source, out startColor, out endColor);
            return;
        }

        var fallback = enabledBackward.Count > 0 ? enabledBackward : edgeGroup.BackwardTransitions;
        GetTransitionListGradient(fallback, out startColor, out endColor);
    }

    private void GetTransitionListGradient(List<FsmTransitionDefinition> transitions, out Color startColor, out Color endColor)
    {
        if (transitions == null || transitions.Count == 0)
        {
            startColor = Color.white;
            endColor = Color.white;
            return;
        }

        startColor = transitions[0].LineColor;
        endColor = transitions[transitions.Count - 1].LineColor;
    }

    private Color AverageTransitionColor(List<FsmTransitionDefinition> transitions)
    {
        if (transitions == null || transitions.Count == 0)
            return Color.white;

        Color sum = Color.black;
        for (int i = 0; i < transitions.Count; i++)
            sum += transitions[i].LineColor;

        return sum / transitions.Count;
    }

    private string GetEdgeSummary(EdgeGroup edgeGroup)
    {
        if (edgeGroup.IsBidirectional)
            return edgeGroup.ForwardTransitions.Count + " / " + edgeGroup.BackwardTransitions.Count;

        int count = edgeGroup.ForwardTransitions.Count > 0
            ? edgeGroup.ForwardTransitions.Count
            : edgeGroup.BackwardTransitions.Count;

        return count == 1 ? "1 transition" : count + " transitions";
    }

    private List<FsmTransitionDefinition> FilterEnabledTransitions(List<FsmTransitionDefinition> transitions)
    {
        var result = new List<FsmTransitionDefinition>();

        if (transitions == null)
            return result;

        for (int i = 0; i < transitions.Count; i++)
        {
            var transition = transitions[i];
            if (transition != null && transition.IsEnabled)
                result.Add(transition);
        }

        return result;
    }

    private string GetEdgeLabel(EdgeGroup edgeGroup)
    {
        return GetNodeName(edgeGroup.NodeAId) + " <-> " + GetNodeName(edgeGroup.NodeBId);
    }

    private void BeginRenameNode(FsmStateNode node)
    {
        if (node == null)
            return;

        _selectedNodeId = node.Id;
        _selectedEdgeKey = null;
        _renamingNodeId = node.Id;
        _renameBuffer = node.DisplayName;
        EditorGUI.FocusTextInControl("RenameNodeField");
        Repaint();
    }

    private void HandleRenameInput(FsmStateNode node)
    {
        EditorGUI.FocusTextInControl("RenameNodeField");
        Event currentEvent = Event.current;

        if (currentEvent.type == EventType.KeyDown && currentEvent.keyCode == KeyCode.Return)
        {
            CommitRenameNode(node);
            currentEvent.Use();
        }
        else if (currentEvent.type == EventType.KeyDown && currentEvent.keyCode == KeyCode.KeypadEnter)
        {
            CommitRenameNode(node);
            currentEvent.Use();
        }
        else if (currentEvent.type == EventType.KeyDown && currentEvent.keyCode == KeyCode.Escape)
        {
            CancelRenameNode();
            currentEvent.Use();
        }
        else if (currentEvent.type == EventType.MouseDown)
        {
            CommitRenameNode(node);
        }
    }

    private void CommitRenameNode(FsmStateNode node)
    {
        if (node == null)
        {
            CancelRenameNode();
            return;
        }

        string normalizedName = string.IsNullOrWhiteSpace(_renameBuffer) ? string.Empty : _renameBuffer.Trim();
        if (normalizedName != node.CustomName)
        {
            RecordMachine("Rename FSM node");
            node.CustomName = normalizedName;
        }

        _renamingNodeId = null;
        _renameBuffer = null;
        Repaint();
    }

    private void CancelRenameNode()
    {
        _renamingNodeId = null;
        _renameBuffer = null;
        Repaint();
    }

    private void FocusStateInInspector(FsmStateNode node)
    {
        if (node == null || node.State == null)
            return;

        Selection.activeGameObject = node.State.gameObject;
        InternalEditorUtility.SetIsInspectorExpanded(node.State, true);
        EditorGUIUtility.PingObject(node.State);
        ActiveEditorTracker.sharedTracker.ForceRebuild();
        EditorUtility.OpenPropertyEditor(node.State);
    }

    private int GetValidConditionCount(FsmTransitionDefinition transition)
    {
        if (transition == null || transition.Conditions == null)
            return 0;

        int count = 0;
        for (int i = 0; i < transition.Conditions.Count; i++)
        {
            var conditionRef = transition.Conditions[i];
            if (conditionRef != null && conditionRef.Condition != null)
                count++;
        }

        return count;
    }

    private string GetUnorderedPairKey(string nodeAId, string nodeBId)
    {
        return nodeAId + "<->" + nodeBId;
    }

    private Rect GetNodeRect(FsmStateNode node)
    {
        Vector2 canvasPosition = GraphToCanvas(node.Position);
        Vector2 size = node.Size;
        return new Rect(canvasPosition.x, canvasPosition.y, size.x * _zoom, size.y * _zoom);
    }

    private Rect GetNodeGraphRect(FsmStateNode node)
    {
        return new Rect(node.Position.x, node.Position.y, node.Size.x, node.Size.y);
    }

    private Color GetNodeColor(FsmStateNode node)
    {
        if (Application.isPlaying && _machine.CurrentState == node.State)
            return new Color(0.25f, 0.55f, 1f, 0.95f);

        if (node.Id == _selectedNodeId)
            return _selectedNodeColor;

        if (_machine.IsStartNode(node.Id))
            return _startNodeColor;

        return _regularNodeColor;
    }

    internal Color StartNodeColor
    {
        get => _startNodeColor;
        set
        {
            _startNodeColor = value;
            SaveEditorColors();
            Repaint();
        }
    }

    internal Color RegularNodeColor
    {
        get => _regularNodeColor;
        set
        {
            _regularNodeColor = value;
            SaveEditorColors();
            Repaint();
        }
    }

    internal Color SelectedNodeColor
    {
        get => _selectedNodeColor;
        set
        {
            _selectedNodeColor = value;
            SaveEditorColors();
            Repaint();
        }
    }

    internal void ResetEditorColors()
    {
        _startNodeColor = DefaultStartNodeColor;
        _regularNodeColor = DefaultRegularNodeColor;
        _selectedNodeColor = DefaultSelectedNodeColor;
        SaveEditorColors();
        Repaint();
    }

    private void LoadEditorColors()
    {
        _startNodeColor = FsmGraphAppearanceSettings.GetColor("startNodeColor", DefaultStartNodeColor);
        _regularNodeColor = FsmGraphAppearanceSettings.GetColor("regularNodeColor", DefaultRegularNodeColor);
        _selectedNodeColor = FsmGraphAppearanceSettings.GetColor("selectedNodeColor", DefaultSelectedNodeColor);
    }

    private void SaveEditorColors()
    {
        FsmGraphAppearanceSettings.SetColor("startNodeColor", _startNodeColor);
        FsmGraphAppearanceSettings.SetColor("regularNodeColor", _regularNodeColor);
        FsmGraphAppearanceSettings.SetColor("selectedNodeColor", _selectedNodeColor);
    }

    private string GetTransitionLabel(FsmTransitionDefinition transition)
    {
        return $"{GetNodeName(transition.FromNodeId)} -> {GetNodeName(transition.ToNodeId)}";
    }

    private string GetNodeName(string nodeId)
    {
        return _machine.TryGetNodeById(nodeId, out var node) ? node.DisplayName : "(Missing Node)";
    }

    private bool TryGetSelectedNode(out FsmStateNode node)
    {
        return _machine.TryGetNodeById(_selectedNodeId, out node);
    }

    private bool TryGetSelectedEdgeGroup(out EdgeGroup edgeGroup)
    {
        var edgeGroups = BuildEdgeGroups();
        for (int i = 0; i < edgeGroups.Count; i++)
        {
            var candidate = edgeGroups[i];
            if (candidate != null && candidate.Key == _selectedEdgeKey)
            {
                edgeGroup = candidate;
                return true;
            }
        }

        edgeGroup = null;
        return false;
    }

    private void ClearSelection()
    {
        _selectedNodeId = null;
        _selectedEdgeKey = null;
        _pendingTransitionFromNodeId = null;
        _draggingNodeId = null;
    }

    private void RecordMachine(string actionName)
    {
        if (_machine == null)
            return;

        Undo.RecordObject(_machine, actionName);
        EditorUtility.SetDirty(_machine);
        _machine.EnsureSerializedData();
    }

    private void TryAssignFromSelection(bool force = false)
    {
        FsmStateMachine nextMachine = null;

        if (Selection.activeGameObject != null)
        {
            Selection.activeGameObject.TryGetComponent(out nextMachine);
        }
        else if (Selection.activeObject is FsmStateMachine selectedMachine)
        {
            nextMachine = selectedMachine;
        }

        if (force || _machine == null)
        {
            _machine = nextMachine;
            if (force)
                ClearSelection();
        }
    }

    private string GetStateListLabel(FsmStateBehaviour state, FsmStateNode existingNode)
    {
        if (state == null)
            return "(Missing State)";

        string goName = state.gameObject.name;
        string typeName = ObjectNames.NicifyVariableName(state.GetType().Name);

        if (existingNode != null && !string.IsNullOrWhiteSpace(existingNode.CustomName))
            return goName + " (" + existingNode.CustomName + ")";

        return goName + " (" + typeName + ")";
    }

    private Vector2 CanvasToGraph(Vector2 canvasPosition)
    {
        return canvasPosition / _zoom;
    }

    private Vector2 GraphToCanvas(Vector2 graphPosition)
    {
        return graphPosition * _zoom;
    }

    private ResizeEdge GetResizeEdge(Rect graphRect, Vector2 graphMousePosition)
    {
        float threshold = ResizeHandleThickness / _zoom;

        Rect leftRect = new Rect(graphRect.xMin, graphRect.yMin + threshold, threshold, graphRect.height - threshold * 2f);
        if (leftRect.Contains(graphMousePosition))
            return ResizeEdge.Left;

        Rect rightRect = new Rect(graphRect.xMax - threshold, graphRect.yMin + threshold, threshold, graphRect.height - threshold * 2f);
        if (rightRect.Contains(graphMousePosition))
            return ResizeEdge.Right;

        Rect bottomRect = new Rect(graphRect.xMin + threshold, graphRect.yMax - threshold, graphRect.width - threshold * 2f, threshold);
        if (bottomRect.Contains(graphMousePosition))
            return ResizeEdge.Bottom;

        return ResizeEdge.None;
    }

    private void DrawNodeResizeHandles(Rect rect)
    {
        Rect leftRect = new Rect(rect.x, rect.y + 10f, ResizeHandleThickness, rect.height - 20f);
        Rect rightRect = new Rect(rect.xMax - ResizeHandleThickness, rect.y + 10f, ResizeHandleThickness, rect.height - 20f);
        Rect bottomRect = new Rect(rect.x + 10f, rect.yMax - ResizeHandleThickness, rect.width - 20f, ResizeHandleThickness);

        EditorGUIUtility.AddCursorRect(leftRect, MouseCursor.ResizeHorizontal);
        EditorGUIUtility.AddCursorRect(rightRect, MouseCursor.ResizeHorizontal);
        EditorGUIUtility.AddCursorRect(bottomRect, MouseCursor.ResizeVertical);
    }

    private Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float oneMinusT = 1f - t;
        return oneMinusT * oneMinusT * oneMinusT * p0 +
               3f * oneMinusT * oneMinusT * t * p1 +
               3f * oneMinusT * t * t * p2 +
               t * t * t * p3;
    }
}
#endif
