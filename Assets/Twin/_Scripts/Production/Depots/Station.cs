using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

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

public class Station : MonoBehaviour, ISimTickable
{
    [SerializeField] private string stationName = "Station";
    [SerializeField] private WorkSpace workspace;
    [SerializeField] private Transform gripTransform;
    [SerializeField] private List<LogicalConveyor> inputSegments = new List<LogicalConveyor>();
    [SerializeField] private List<StationOperation> operations = new List<StationOperation>();
    [SerializeField] private Product product;
    [SerializeField] private float stuckWarnAfter = 3f;
    [SerializeField, Range(0f, 1f)] private float defectChance = 0f;
    [SerializeField, FormerlySerializedAs("directOutputs")]
    private List<StationOutput> dispatch = new List<StationOutput>();

    public IReadOnlyList<StationOutput> Dispatch => dispatch;

    public enum StationRole { Production, Inspection }
    [SerializeField] private StationRole role = StationRole.Production;
    [SerializeField] private string defectName = "smudge";

    private readonly Dictionary<OperationKind, StationOperation> map = new Dictionary<OperationKind, StationOperation>();
    private readonly ProcessPlayer player = new ProcessPlayer();

    private float processingTimer;
    private float blockedTimer;
    private float currentDuration = 1f;
    private float stuckTimer;
    private StationCondition condition = StationCondition.Idle;
    private OperationKind currentOperation;
    private float slowestOperationTime;

    public string StationName => stationName;
    public StationCondition Condition => condition;
    public OperationKind CurrentOperation => currentOperation;
    public float BlockedTime => blockedTimer;
    private static bool IsReal(Product p) => p != null && p.kind != null && p.id > 0;
    private bool IsClaimedByDirectOutput(Product p)
    {
        if (p == null) return false;
        foreach (StationOutput o in dispatch)
        {
            if (o == null || o.target == null) continue;
            if (p.Matches(o.filter)) return true;
        }
        return false;
    }
    
    // Для метрик WIP продукт всё ещё в системе, независимо от резерва
    public bool HoldsProduct => IsReal(product);
    public float SlowestOperationTime => slowestOperationTime;

    public IReadOnlyList<StationOutput> DirectOutputs => dispatch;

    public bool CoversAllOutcomes
    {
        get
        {
            bool pass = false, fail = false;
            foreach (StationOutput o in dispatch)
            {
                if (o == null) continue;
                if (o.filter == ProductFilter.QcPass) pass = true;
                if (o.filter == ProductFilter.QcFail) fail = true;
            }
            return pass && fail;
        }
    }

    private void Awake()
    {
        // Unity автосоздаёт экземпляр сериализуемого plain-класса — это фантом, не продукт
        product = null;
        currentOperation = null;
        condition = StationCondition.Idle;
        processingTimer = 0f;
        blockedTimer = 0f;
        stuckTimer = 0f;

        map.Clear();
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
            if (so == null || so.operation == null) continue;
            float t = so.processingTime > 0f ? so.processingTime : so.operation.DefaultProcessingTime;
            slowest = Mathf.Max(slowest, t);
        }
        slowestOperationTime = slowest;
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
                TryDispatch();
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

        if (role == StationRole.Production)
        {
            // Событие дефекта: копится в историю
            if (defectChance > 0f && SimulationRandom.Value < defectChance)
                product.AddDefect(defectName);
        }
        else // Inspection
        {
            // defectChance = вероятность ПРОПУСТИТЬ существующий дефект
            bool missed = defectChance > 0f && SimulationRandom.Value < defectChance;
            product.SetQcVerdict(product.HasDefects && !missed ? "fail" : "pass");
        }

        if (product.IsRouteComplete)
            product.finishedAt = Clock.Instance != null ? Clock.Instance.elapsedTime : 0f;

        condition = StationCondition.Ready;

        string next = product.CurrentOperation != null ? product.CurrentOperation.DisplayName : "Done";
        Debug.Log($"{stationName}: #{product.id} done {done.DisplayName} → {next} | {product}");
    }

    private bool dispatchWarned;

    private void TryDispatch()
    {
        if (!IsReal(product)) return;

        foreach (StationOutput o in dispatch)
        {
            if (o == null || o.target == null) continue;
            if (!product.Matches(o.filter)) continue;
            if (o.requiredKind != null && product.kind != o.requiredKind) continue;
            if (o.requiredNextOperation != null && product.CurrentOperation != o.requiredNextOperation) continue;

            // Запись подошла. Если места нет — ЖДЁМ, на следующие записи не падаем.
            if (o.target is Conveyor cv)
            {
                if (!cv.Intake(product)) return;
                FinishDispatch(o);
                return;
            }

            if (o.target is IProductSink sink)
            {
                if (!sink.CanAccept) return;
                sink.Accept(product);
                FinishDispatch(o);
                return;
            }

            Debug.LogError($"{stationName}: dispatch '{o.label}' target is neither Conveyor nor IProductSink");
            return;
        }

        if (!dispatchWarned)
        {
            dispatchWarned = true;
            Debug.LogError($"{stationName}: no dispatch entry matched {product} — product will deadlock in Ready");
        }
    }

    private void FinishDispatch(StationOutput o)
    {
        if (product != null && product.visualTransform != null)
            product.visualTransform.SetParent(null, true);

        Debug.Log($"{stationName}: #{product.id} → {o.target.name} [{o.filter}]");

        product = null;
        currentOperation = null;
        processingTimer = 0f;
        dispatchWarned = false;
        condition = StationCondition.Idle;
    }

    private void DiagnoseStuck(float dt)
    {
        bool anyArrived = false;
        foreach (LogicalConveyor seg in inputSegments)
        {
            if (seg == null || !seg.HasProduct) continue;
            Product head = seg.Peek();
            if (head != null && seg.IsAtEnd(head)) { anyArrived = true; break; }
        }

        if (!anyArrived) { stuckTimer = 0f; return; }   // всё в пути — норма

        stuckTimer += dt;
        if (stuckTimer < stuckWarnAfter) return;
        stuckTimer = 0f;

        foreach (LogicalConveyor seg in inputSegments)
        {
            if (seg == null || !seg.HasProduct) continue;
            Product p = seg.Peek();
            if (p == null || !seg.IsAtEnd(p)) continue;

            OperationKind op = p.CurrentOperation;
            bool opOk = op != null && map.ContainsKey(op);
            bool reachOk = workspace == null || workspace.CanReach(p);

            Debug.LogWarning(
                $"{stationName} IDLE, but '{seg.LogicalConveyorName}' holds {seg.Count}. " +
                $"Head #{p.id} ARRIVED: op={(op != null ? op.DisplayName : "null")}, opMatch={opOk}, " +
                $"reachable={reachOk}, headPos={(p.visualTransform != null ? p.visualTransform.position.ToString("F2") : "no visual")}, " +
                $"beltEnd={seg.GetEndPoint():F2}");
        }
    }
}