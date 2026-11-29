using System.Collections.Generic;
using UnityEngine;

public class SimulationRunner : MonoBehaviour
{
    [Tooltip("Порядок обхода: снизу вверх по потоку (сток → ... → источник), метрики последними")]
    [SerializeField] private List<MonoBehaviour> tickOrder = new List<MonoBehaviour>();

    private readonly List<ISimTickable> tickables = new List<ISimTickable>();

    private void Awake()
    {
        tickables.Clear();
        for (int i = 0; i < tickOrder.Count; i++)
        {
            MonoBehaviour mb = tickOrder[i];
            if (mb == null)
            {
                Debug.LogError($"Runner: tickOrder[{i}] is null");
                continue;
            }

            ISimTickable t = mb as ISimTickable;
            if (t == null)
            {
                Debug.LogError($"Runner: {mb.name} does not implement ISimTickable");
                continue;
            }
            tickables.Add(t);
        }
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError("Runner: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleTick;

        WiringValidator.Validate();
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleTick;
    }

    private void HandleTick(float dt)
    {
        for (int i = 0; i < tickables.Count; i++)
            tickables[i].SimTick(dt);
    }

    public void AutoFillTickOrder()
    {
        tickOrder.Clear();
        foreach (var c in Object.FindObjectsByType<Collector>(FindObjectsSortMode.None)) tickOrder.Add(c);
        foreach (var c in Object.FindObjectsByType<Conveyor>(FindObjectsSortMode.None)) tickOrder.Add(c);
        foreach (var s in Object.FindObjectsByType<Station>(FindObjectsSortMode.None)) tickOrder.Add(s);
        foreach (var s in Object.FindObjectsByType<ProductSpawner>(FindObjectsSortMode.None)) tickOrder.Add(s);
    }
}