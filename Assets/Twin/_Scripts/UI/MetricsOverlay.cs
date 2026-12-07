using UnityEngine;

public class MetricsOverlay : MonoBehaviour
{
    [SerializeField] private SimulationMetrics metrics;
    [SerializeField] private bool visible = true;
    [SerializeField] private int fontSize = 13;

    private void OnGUI()
    {
        if (metrics == null) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = fontSize;
        style.normal.textColor = Color.white;

        GUILayout.BeginArea(new Rect(10, 10, 340, 420), GUI.skin.box);
        visible = GUILayout.Toggle(visible, "Simulation metrics");

        if (visible)
        {
            float t = Clock.Instance != null ? Clock.Instance.elapsedTime : 0f;
            GUILayout.Label($"Sim time: {t:F1}s   scale: {(Clock.Instance != null ? Clock.Instance.timeScale : 0f):F1}x", style);
            float yield = metrics.Collected > 0 ? (float)metrics.GoodCount / metrics.Collected * 100f : 0f;
            GUILayout.Label($"Released: {metrics.Released} | Good: <color=green>{metrics.GoodCount}</color> | Reject: <color=red>{metrics.RejectCount}</color> ({yield:F1}%)", style);
            GUILayout.Label($"WIP: {metrics.Wip}  (belt {metrics.InSegments} / station {metrics.InStations})   pending {metrics.Pending}", style);
            GUILayout.Label($"Throughput: {metrics.ThroughputPerMinute:F1} /min", style);
            GUILayout.Label($"Cycle: avg {metrics.AvgCycleTime:F2}s   last {metrics.LastCycleTime:F2}s", style);

            GUI.color = !metrics.Sampled ? Color.gray : (metrics.BalanceOk ? Color.green : Color.red);
            GUILayout.Label(!metrics.Sampled ? "Balance: no data" :
                (metrics.BalanceOk ? "Balance: OK" : $"Balance: BROKEN  delta {metrics.BalanceDelta}"), style);
            GUI.color = Color.white;

            GUILayout.Space(6);
            foreach (var kv in metrics.WorkTime)
            {
                Station s = kv.Key;
                if (s == null) continue;
                GUILayout.Label($"{s.StationName}  util {metrics.Utilization(s) * 100f:F0}%   blocked {metrics.BlockTime[s]:F1}s   {s.Condition}", style);
            }
        }

        GUILayout.EndArea();
    }
}