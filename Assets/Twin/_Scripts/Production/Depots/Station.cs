using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StationOperation
{
    public OperationKind operation;
    [Tooltip("0 или меньше = взять defaultProcessingTime из OperationKind")]
    public float processingTime = 0f;
    [Tooltip("null = взять defaultSequence из OperationKind")]
    public ProcessSequence sequence;
}

public enum StationCondition { Idle, Processing, Ready }

public class Station : MonoBehaviour, IProductSource
{
    [SerializeField] private string stationName = "Station";
    [SerializeField] private WorkSpace workspace;
    [SerializeField] private Transform gripTransform;
    [SerializeField] private List<LogicalConveyor> inputSegments = new List<LogicalConveyor>();
    [SerializeField] private List<StationOperation> operations = new List<StationOperation>();
    [SerializeField] private string completedRouteTag = "finished";

    private readonly Dictionary<OperationKind, StationOperation> map = new Dictionary<OperationKind, StationOperation>();
    private readonly ProcessPlayer player = new ProcessPlayer();

    private float processingTimer;
    private float blockedTimer;
    private float currentDuration = 1f;
    private StationCondition condition = StationCondition.Idle;
    private Product product;
    private OperationKind currentOperation;

    public string StationName => stationName;
    public StationCondition Condition => condition;
    public OperationKind CurrentOperation => currentOperation;
    public float BlockedTime => blockedTimer;
    public bool HasProduct => condition == StationCondition.Ready && product != null;

    private void Awake()
    {
        foreach (StationOperation so in operations)
        {
            if (so == null || so.operation == null)
            {
                Debug.LogError($"{stationName}: null operation entry");
                continue;
            }
            if (!map.ContainsKey(so.operation)) map.Add(so.operation, so);
        }
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{stationName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleTick;

        if (map.Count == 0) Debug.LogError($"{stationName}: no operations configured");
        if (inputSegments.Count == 0) Debug.LogError($"{stationName}: no input segments");
        if (workspace == null) Debug.LogWarning($"{stationName}: no workspace — reachability gate disabled");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleTick;
    }

    public Product Peek() => HasProduct ? product : null;

    public Product Take()
    {
        if (!HasProduct) return null;

        Product p = product;
        product = null;
        currentOperation = null;
        processingTimer = 0f;
        condition = StationCondition.Idle;

        if (p.visualTransform != null) p.visualTransform.SetParent(null, true);
        return p;
    }

    private void HandleTick(float tick)
    {
        switch (condition)
        {
            case StationCondition.Idle:
                TryTake();
                break;

            case StationCondition.Processing:
                processingTimer += tick;
                if (player.IsPlaying) player.Advance(tick / currentDuration);
                if (processingTimer >= currentDuration) CompleteOperation();
                break;

            case StationCondition.Ready:
                blockedTimer += tick;
                break;
        }
    }

    private void TryTake()
    {
        foreach (LogicalConveyor seg in inputSegments)
        {
            if (seg == null || !seg.HasProduct) continue;

            Product p = seg.Peek();
            if (p == null) continue;

            OperationKind op = p.CurrentOperation;
            if (op == null || !map.TryGetValue(op, out StationOperation so)) continue;
            if (workspace != null && !workspace.CanReach(p)) continue;

            p = seg.Take();
            if (p == null) continue;

            product = p;
            currentOperation = op;
            processingTimer = 0f;
            condition = StationCondition.Processing;

            currentDuration = so.processingTime > 0f ? so.processingTime : op.DefaultProcessingTime;
            ProcessSequence seq = so.sequence != null ? so.sequence : op.DefaultSequence;

            if (product.visualTransform != null)
            {
                if (seq != null)
                    player.Begin(seq, product.visualTransform, transform, gripTransform);
                else if (gripTransform != null)
                    product.visualTransform.SetParent(gripTransform, false);
            }

            Debug.Log($"{stationName}: took {product.id} for {op.DisplayName} ({currentDuration:F2}s)");
            return;
        }
    }

    private void CompleteOperation()
    {
        player.Stop();

        OperationKind done = currentOperation;
        product.AdvanceRoute();
        ProductVisual.ApplyStage(product, done);

        if (product.IsRouteComplete)
        {
            product.AddTag(completedRouteTag);
            product.finishedAt = Clock.Instance != null ? Clock.Instance.elapsedTime : 0f;
        }

        condition = StationCondition.Ready;

        string next = product.CurrentOperation != null ? product.CurrentOperation.DisplayName : "Done";
        Debug.Log($"{stationName}: {product.id} done {done.DisplayName} → {next}");
    }
}