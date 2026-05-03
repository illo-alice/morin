#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class FsmTransitionConditionsWindow : EditorWindow
{
    private FsmStateMachine _machine;
    private FsmTransitionDefinition _transition;
    private Vector2 _scroll;

    public static void Open(FsmStateMachine machine, FsmTransitionDefinition transition)
    {
        if (machine == null || transition == null)
            return;

        var window = GetWindow<FsmTransitionConditionsWindow>("Transition Conditions");
        window._machine = machine;
        window._transition = transition;
        window.minSize = new Vector2(360f, 280f);
        window.Show();
    }

    private void OnGUI()
    {
        if (_machine == null || _transition == null)
        {
            EditorGUILayout.HelpBox("Transition is not available.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Transition", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(GetTransitionTitle(), EditorStyles.wordWrappedLabel);
        EditorGUILayout.Space(8f);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        if (_transition.Conditions.Count == 0)
        {
            EditorGUILayout.HelpBox("No conditions yet. Add one below.", MessageType.Info);
        }

        for (int i = 0; i < _transition.Conditions.Count; i++)
        {
            var conditionRef = _transition.Conditions[i];
            if (conditionRef == null)
            {
                Record("Remove null FSM condition");
                _transition.Conditions.RemoveAt(i);
                i--;
                continue;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Condition " + (i + 1), EditorStyles.boldLabel);

            var nextCondition = (FsmConditionBehaviour)EditorGUILayout.ObjectField("Condition", conditionRef.Condition, typeof(FsmConditionBehaviour), true);
            if (nextCondition != conditionRef.Condition)
            {
                Record("Change FSM transition condition");
                conditionRef.Condition = nextCondition;
            }

            bool nextInvert = EditorGUILayout.Toggle("Invert", conditionRef.Invert);
            if (nextInvert != conditionRef.Invert)
            {
                Record("Invert FSM transition condition");
                conditionRef.Invert = nextInvert;
            }

            EditorGUILayout.Space(4f);
            if (GUILayout.Button("Remove Condition"))
            {
                Record("Remove FSM transition condition");
                _transition.Conditions.RemoveAt(i);
                i--;
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4f);
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(6f);
        if (GUILayout.Button("Add Condition"))
        {
            Record("Add FSM transition condition");
            _transition.Conditions.Add(new FsmConditionReference());
        }
    }

    private string GetTransitionTitle()
    {
        string name = string.IsNullOrWhiteSpace(_transition.DisplayName) ? "Unnamed Transition" : _transition.DisplayName;
        return $"{name} ({GetNodeName(_transition.FromNodeId)} -> {GetNodeName(_transition.ToNodeId)})";
    }

    private string GetNodeName(string nodeId)
    {
        if (_machine != null && _machine.TryGetNodeById(nodeId, out var node) && node != null)
            return node.DisplayName;

        return nodeId;
    }

    private void Record(string actionName)
    {
        Undo.RecordObject(_machine, actionName);
        EditorUtility.SetDirty(_machine);
    }
}
#endif
