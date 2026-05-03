#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(FsmBehaviourBase), true)]
[CanEditMultipleObjects]
public class FsmBehaviourEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawUsageStatus(target as FsmBehaviourBase);
        DrawDefaultInspector();
    }

    private void DrawUsageStatus(FsmBehaviourBase behaviour)
    {
        if (behaviour == null)
            return;

        bool isUsed = IsUsedInAnyGraph(behaviour, out string usageDetails);
        string title = isUsed ? "Used In FSM Graph" : "Not Used In FSM Graph";
        MessageType messageType = isUsed ? MessageType.Info : MessageType.Warning;
        EditorGUILayout.HelpBox(title + "\n" + usageDetails, messageType);

        Rect rect = GUILayoutUtility.GetLastRect();
        Rect accentRect = new Rect(rect.x + 6f, rect.y + 6f, 10f, 10f);
        EditorGUI.DrawRect(accentRect, isUsed ? new Color(0.2f, 0.8f, 0.35f) : new Color(0.9f, 0.25f, 0.25f));
    }

    private bool IsUsedInAnyGraph(FsmBehaviourBase behaviour, out string usageDetails)
    {
        usageDetails = "No FSM graph references this component right now.";

        var machines = Object.FindObjectsByType<FsmStateMachine>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < machines.Length; i++)
        {
            var machine = machines[i];
            if (machine == null)
                continue;

            if (behaviour is FsmStateBehaviour stateBehaviour)
            {
                var nodes = machine.Nodes;
                for (int nodeIndex = 0; nodeIndex < nodes.Count; nodeIndex++)
                {
                    var node = nodes[nodeIndex];
                    if (node != null && node.State == stateBehaviour)
                    {
                        usageDetails = $"Machine: {machine.name}\nNode: {node.DisplayName}";
                        return true;
                    }
                }
            }

            if (behaviour is FsmConditionBehaviour conditionBehaviour)
            {
                var transitions = machine.Transitions;
                for (int transitionIndex = 0; transitionIndex < transitions.Count; transitionIndex++)
                {
                    var transition = transitions[transitionIndex];
                    if (transition == null)
                        continue;

                    var conditions = transition.Conditions;
                    for (int conditionIndex = 0; conditionIndex < conditions.Count; conditionIndex++)
                    {
                        var conditionRef = conditions[conditionIndex];
                        if (conditionRef != null && conditionRef.Condition == conditionBehaviour)
                        {
                            string transitionName = string.IsNullOrWhiteSpace(transition.DisplayName)
                                ? "Unnamed Transition"
                                : transition.DisplayName;
                            usageDetails = $"Machine: {machine.name}\nTransition: {transitionName}";
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }
}
#endif
