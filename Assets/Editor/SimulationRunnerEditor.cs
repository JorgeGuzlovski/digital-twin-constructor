#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SimulationRunner))]
public class SimulationRunnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SimulationRunner r = (SimulationRunner)target;
        EditorGUILayout.Space();

        if (GUILayout.Button("Auto-fill tick order (downstream → upstream)", GUILayout.Height(28)))
        {
            Undo.RecordObject(r, "Auto-fill tick order");
            r.AutoFillTickOrder();
            EditorUtility.SetDirty(r);
        }

        EditorGUILayout.HelpBox(
            "Порядок: Collector → Conveyor → Station → Spawner.\n" +
            "SimulationMetrics сюда НЕ добавлять (подписан на Clock сам).\n" +
            "У депо должна быть убрана самоподписка на Clock, иначе двойной тик.",
            MessageType.Info);
    }
}
#endif