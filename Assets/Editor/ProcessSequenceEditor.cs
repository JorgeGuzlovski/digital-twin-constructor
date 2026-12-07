#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ProcessSequence))]
public class ProcessSequenceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ProcessSequence seq = (ProcessSequence)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"Steps: {seq.Steps.Count}", $"Total weight: {seq.TotalWeight:F2}");

        if (GUILayout.Button("Validate"))
        {
            if (seq.Validate(out string err))
                Debug.Log($"{seq.name}: valid");
            else
                Debug.LogError(err);
        }
    }
}
#endif