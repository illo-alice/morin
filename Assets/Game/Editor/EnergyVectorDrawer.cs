using System.Globalization;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(EnergyVector))]
public class EnergyVectorDrawer : PropertyDrawer
{
    private const float Gap = 4f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight * 2f + EditorGUIUtility.standardVerticalSpacing;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        var labelRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.LabelField(labelRect, label);

        var fieldY = labelRect.yMax + EditorGUIUtility.standardVerticalSpacing;
        var fieldWidth = (position.width - Gap * 2f) / 3f;
        var vibeRect = new Rect(position.x, fieldY, fieldWidth, EditorGUIUtility.singleLineHeight);
        var electricRect = new Rect(vibeRect.xMax + Gap, fieldY, fieldWidth, EditorGUIUtility.singleLineHeight);
        var smileRect = new Rect(electricRect.xMax + Gap, fieldY, fieldWidth, EditorGUIUtility.singleLineHeight);

        DrawCentsField(vibeRect, property.FindPropertyRelative("_vibeCents"), "Vibe");
        DrawCentsField(electricRect, property.FindPropertyRelative("_electricCents"), "Electric");
        DrawCentsField(smileRect, property.FindPropertyRelative("_smileCents"), "Smile");

        EditorGUI.EndProperty();
    }

    private static void DrawCentsField(Rect rect, SerializedProperty centsProperty, string label)
    {
        if (centsProperty == null)
            return;

        var previousMixed = EditorGUI.showMixedValue;
        EditorGUI.showMixedValue = centsProperty.hasMultipleDifferentValues;

        var value = FormatCents(centsProperty.intValue);
        var nextValue = EditorGUI.DelayedTextField(rect, label, value);

        EditorGUI.showMixedValue = previousMixed;

        if (nextValue == value)
            return;

        if (TryParseCents(nextValue, out var cents))
            centsProperty.intValue = cents;
    }

    private static string FormatCents(int cents)
    {
        return (Mathf.Max(0, cents) / 100m).ToString("0.00", CultureInfo.InvariantCulture);
    }

    private static bool TryParseCents(string text, out int cents)
    {
        cents = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value))
        {
            var normalized = text.Replace(',', '.');

            if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                return false;
        }

        if (value <= 0m)
            return true;

        cents = (int)decimal.Truncate(value * 100m);
        return true;
    }
}
