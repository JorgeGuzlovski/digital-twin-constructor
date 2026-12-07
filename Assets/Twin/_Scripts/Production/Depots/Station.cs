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

public class Station : MonoBehaviour, ISimTickable
{
    public enum StationRole { Production, Inspection }

    [SerializeField] private string stationName = "Station";
    [SerializeField] private WorkSpace workspace;
    [SerializeField] private ManipulatorKinematics kinematics;
    [SerializeField] private List<LogicalConveyor> inputSegments = new List<LogicalConveyor>();
    [SerializeField] private List<StationOperation> operations = new List<StationOperation>();
    [SerializeField] private Product product;
    [SerializeField] private float stuckWarnAfter = 3f;

    [Header("Quality")]
    [SerializeField] private StationRole role = StationRole.Production;
    [SerializeField, Range(0f, 1f)] private float defectChance = 0f;
    [SerializeField] private string defectName = "smudge";

    [Header("Routing")]
    [SerializeField] private List<StationOutput> dispatch = new List<StationOutput>();

    [Header("Простые анимируемые части")]
    [SerializeField] private List<StationPart> parts = new List<StationPart>();

    private readonly Dictionary<OperationKind, StationOperation> map = new Dictionary<OperationKind, StationOperation>();
    private readonly Dictionary<string, Transform> partMap = new Dictionary<string, Transform>();
    private readonly ProcessPlayer player = new ProcessPlayer();

    private float processingTimer;
    private float blockedTimer;
    private float currentDuration = 1f;
    private float stuckTimer;
    private StationCondition condition = StationCondition.Idle;
    private OperationKind currentOperation;
    private bool dispatchWarned;

    public string StationName => stationName;
    public StationCondition Condition => condition;
    public OperationKind CurrentOperation => currentOperation;
    public float BlockedTime => blockedTimer;
    public bool HoldsProduct => IsReal(product);
    public IReadOnlyList<StationOutput> Dispatch => dispatch;

    private static bool IsReal(Product p) => p != null && p.kind != null && p.id > 0;
    private bool phaseAdvanced;

    // Вызывается из последовательности (шаг AdvancePhase)
    private void AdvancePhaseFromSequence()
    {
        if (!IsReal(product) || phaseAdvanced) return;

        OperationKind done = currentOperation;
        product.AdvanceRoute();
        ProductVisual.ApplyStage(product, done);

        // КРИТИЧНО: префаб подменился, старый трансформ уничтожен
        player.RebindProduct(product.visualTransform);

        if (product.IsRouteComplete)
            product.finishedAt = Clock.Instance != null ? Clock.Instance.elapsedTime : 0f;

        phaseAdvanced = true;
    }

    // Куда продукт поедет дальше — для шага MoveGripToNextEntry
    private Vector3? ResolvePlacePoint()
    {
        if (!IsReal(product)) return null;

        foreach (StationOutput o in dispatch)
        {
            if (o == null || o.target == null) continue;
            if (!product.Matches(o.filter)) continue;
            if (o.requiredKind != null && product.kind != o.requiredKind) continue;
            if (o.requiredNextOperation != null && product.CurrentOperation != o.requiredNextOperation) continue;

            if (o.target is Conveyor cv)
            {
                LogicalConveyor seg = cv.ResolveTarget(product);
                return seg != null ? seg.GetEntryPoint() : (Vector3?)null;
            }

            if (o.target is LogicalConveyor direct) return direct.GetEntryPoint();

            return o.target.transform.position;   // коллектор и прочее
        }
        return null;
    }

    private void Awake()
    {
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

        partMap.Clear();
        foreach (StationPart sp in parts)
        {
            if (sp == null || sp.part == null || string.IsNullOrEmpty(sp.partName)) continue;
            string key = sp.partName.Trim();
            if (!partMap.ContainsKey(key)) partMap.Add(key, sp.part);
            else Debug.LogWarning($"{stationName}: дубликат имени части '{key}' — оставлена первая");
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
        if (kinematics == null) Debug.LogWarning($"{stationName}: no Kinematics — движения манипулятора не будет");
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
            phaseAdvanced = false;

            if (product.visualTransform != null && seq != null)
                player.Begin(seq, product.visualTransform, transform, kinematics, partMap,
                             AdvancePhaseFromSequence, ResolvePlacePoint);

            Debug.Log($"{stationName}: took {product.id} for {op.DisplayName} ({currentDuration:F2}s)");
            return true;
        }
        return false;
    }

    private void CompleteOperation()
    {
        player.Stop();

        OperationKind done = currentOperation;

        if (!phaseAdvanced) AdvancePhaseFromSequence();

        if (role == StationRole.Production)
        {
            if (defectChance > 0f && SimulationRandom.Value < defectChance)
                product.AddDefect(defectName);
        }
        else
        {
            bool missed = defectChance > 0f && SimulationRandom.Value < defectChance;
            product.SetQcVerdict(product.HasDefects && !missed ? "fail" : "pass");
        }

        condition = StationCondition.Ready;

        string next = product.CurrentOperation != null ? product.CurrentOperation.DisplayName : "Done";
        Debug.Log($"{stationName}: #{product.id} done {done.DisplayName} → {next} | {product}");
    }

    private void TryDispatch()
    {
        if (!IsReal(product)) return;

        foreach (StationOutput o in dispatch)
        {
            if (o == null || o.target == null) continue;
            if (!product.Matches(o.filter)) continue;
            if (o.requiredKind != null && product.kind != o.requiredKind) continue;
            if (o.requiredNextOperation != null && product.CurrentOperation != o.requiredNextOperation) continue;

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
        phaseAdvanced = false;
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

        if (!anyArrived) { stuckTimer = 0f; return; }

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