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

public class Station : MonoBehaviour, IProductSource, ISimTickable
{
    [SerializeField] private string stationName = "Station";
    [SerializeField] private WorkSpace workspace;
    [SerializeField] private Transform gripTransform;
    [SerializeField] private List<LogicalConveyor> inputSegments = new List<LogicalConveyor>();
    [SerializeField] private List<StationOperation> operations = new List<StationOperation>();
    [SerializeField] private string completedRouteTag = "finished";
    [SerializeField] private float stuckWarnAfter = 3f;

    private readonly Dictionary<OperationKind, StationOperation> map = new Dictionary<OperationKind, StationOperation>();
    private readonly ProcessPlayer player = new ProcessPlayer();

    private float processingTimer;
    private float blockedTimer;
    private float currentDuration = 1f;
    private float stuckTimer;
    private StationCondition condition = StationCondition.Idle;
    private Product product;
    private OperationKind currentOperation;
    private float slowestOperationTime;

    public string StationName => stationName;
    public StationCondition Condition => condition;
    public OperationKind CurrentOperation => currentOperation;
    public float BlockedTime => blockedTimer;
    public bool HasProduct => condition == StationCondition.Ready && product != null;
    public bool HoldsProduct => product != null;
    public float SlowestOperationTime => slowestOperationTime;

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

        if (map.Count == 0) Debug.LogError($"{stationName}: no operations configured");
        if (inputSegments.Count == 0) Debug.LogError($"{stationName}: no input segments");
        if (workspace == null) Debug.LogWarning($"{stationName}: no workspace — reachability gate disabled");

        float slowest = 0f;
        foreach (StationOperation so in operations)
        {
            float t = so.processingTime > 0f ? so.processingTime : so.operation.DefaultProcessingTime;
            slowest = Mathf.Max(slowest, t);
        }
        slowestOperationTime = slowest;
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

    public void SimTick(float tick)
    {
        switch (condition)
        {
            case StationCondition.Idle:
                if (TryTakeProduct()) stuckTimer = 0f;
                else DiagnoseStuck(tick);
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

    private bool TryTakeProduct()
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
            return true;
        }
        return false;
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
    private void DiagnoseStuck(float dt)
    {
        bool any = false;
        foreach (LogicalConveyor seg in inputSegments)
            if (seg != null && seg.HasProduct) { any = true; break; }

        if (!any) { stuckTimer = 0f; return; }

        stuckTimer += dt;
        if (stuckTimer < stuckWarnAfter) return;
        stuckTimer = 0f;

        foreach (LogicalConveyor seg in inputSegments)
        {
            if (seg == null || !seg.HasProduct) continue;
            Product p = seg.Peek();
            if (p == null) continue;

            OperationKind op = p.CurrentOperation;
            bool opOk = op != null && map.ContainsKey(op);
            bool reachOk = workspace == null || workspace.CanReach(p);
            string pos = p.visualTransform != null ? p.visualTransform.position.ToString("F2") : "no visual";

            Debug.LogWarning(
                $"{stationName} IDLE, but '{seg.LogicalConveyorName}' holds {seg.Count}. " +
                $"Head #{p.id}: op={(op != null ? op.DisplayName : "null")}, opMatch={opOk}, " +
                $"reachable={reachOk}, atEnd={seg.IsAtEnd(p)}, pos={pos}");
        }
    }
}