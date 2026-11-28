#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SimulationMetrics))]
public class SimulationMetricsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SimulationMetrics m = (SimulationMetrics)target;
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Auto-fill from scene", GUILayout.Height(28)))
        {
            Undo.RecordObject(m, "Auto-fill metrics refs");
            m.AutoFillFromScene();
            EditorUtility.SetDirty(m);
        }
        if (GUILayout.Button("Clear", GUILayout.Height(28), GUILayout.Width(70)))
        {
            Undo.RecordObject(m, "Clear metrics refs");
            m.ClearRefs();
            EditorUtility.SetDirty(m);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox(
            "Метрики подписаны на Clock сами. В SimulationRunner их добавлять НЕ нужно.",
            MessageType.Info);

        if (Application.isPlaying)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Live", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Released / Collected", $"{m.Released} / {m.Collected}");
            EditorGUILayout.LabelField($"WIP (belt / station)", $"{m.Wip} ({m.InSegments} / {m.InStations})");
            EditorGUILayout.LabelField($"Throughput", $"{m.ThroughputPerMinute:F1} /min");
            EditorGUILayout.LabelField($"Cycle avg / last", $"{m.AvgCycleTime:F2}s / {m.LastCycleTime:F2}s");

            MessageType type = !m.Sampled ? MessageType.Warning : (m.BalanceOk ? MessageType.Info : MessageType.Error);
            EditorGUILayout.HelpBox(
                !m.Sampled ? "Нет ни одного сэмпла — метрики не тикают." :
                (m.BalanceOk ? "Balance OK" : $"Balance BROKEN, delta {m.BalanceDelta}"), type);

            Repaint();
        }
    }
}
#endif