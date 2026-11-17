using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ConveyorInput
{
    public string label;
    public MonoBehaviour source;
}

public class Conveyor : MonoBehaviour
{
    [SerializeField] private string conveyorName = "Conveyor #1";
    [SerializeField] private float speed = 1f;
    [SerializeField] public List<LogicalConveyor> logicalConveyors = new List<LogicalConveyor>();
    [SerializeField] private List<ConveyorInput> inputs = new List<ConveyorInput>();
    [SerializeField] private LogicalConveyor outputSegment;

    private readonly List<IProductSource> resolvedSources = new List<IProductSource>();

    public string ConveyorName => conveyorName;
    public float Speed => speed;
    public IReadOnlyList<LogicalConveyor> Segments => logicalConveyors;

    private void Awake()
    {
        resolvedSources.Clear();
        for (int i = 0; i < inputs.Count; i++)
        {
            IProductSource src = inputs[i].source as IProductSource;
            if (inputs[i].source != null && src == null)
                Debug.LogError($"{conveyorName}: input[{i}] source does not implement IProductSource");
            resolvedSources.Add(src);
        }

        for (int i = 0; i < logicalConveyors.Count; i++)
        {
            if (logicalConveyors[i] == null)
            {
                Debug.LogError($"{conveyorName}: segment[{i}] is null");
                continue;
            }
            if (logicalConveyors[i].FeedsOperation == OperationType.None)
                Debug.LogWarning($"{conveyorName}: segment[{i}] has feedsOperation = None");
        }
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{conveyorName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleSimulationTick;
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
    }

    public LogicalConveyor GetSegmentFor(OperationType operation)
    {
        if (operation == OperationType.None || operation == OperationType.Done)
            return null;

        for (int i = 0; i < logicalConveyors.Count; i++)
            if (logicalConveyors[i] != null && logicalConveyors[i].FeedsOperation == operation)
                return logicalConveyors[i];

        return null;
    }

    private void HandleSimulationTick(float tick)
    {
        for (int i = 0; i < resolvedSources.Count; i++)
        {
            IProductSource src = resolvedSources[i];
            if (src == null || !src.HasProduct) continue;

            Product p = src.Peek();
            if (p == null) continue;

            LogicalConveyor target = p.IsRouteComplete ? outputSegment : GetSegmentFor(p.CurrentOperation);
            if (target == null || !target.CanAccept) continue;

            p = src.Take();
            if (p == null) continue;

            target.Accept(p);
        }
    }
}