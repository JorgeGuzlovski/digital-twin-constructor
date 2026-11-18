using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class StationOperation
{
    public OperationType operation;
    public float processingTime = 1f;
}

public enum StationCondition { Idle, Processing, Ready }

public class Station : MonoBehaviour, IProductSource
{
    [SerializeField] private string stationName = "Station #1";
    [SerializeField] private WorkSpace workspace;
    [SerializeField] private Transform gripTransform; // опционально: схват робота
    [SerializeField] private List<LogicalConveyor> inputSegments = new List<LogicalConveyor>();
    [SerializeField] private List<StationOperation> operations = new List<StationOperation>();

    private readonly Dictionary<OperationType, float> processingTimes = new Dictionary<OperationType, float>();

    private float processingTimer;
    private float blockedTimer;
    private StationCondition condition = StationCondition.Idle;
    private Product product;
    private OperationType currentOperation = OperationType.None;

    public string StationName => stationName;
    public StationCondition Condition => condition;
    public OperationType CurrentOperation => currentOperation;
    public float BlockedTime => blockedTimer;

    private void Awake()
    {
        foreach (var op in operations)
            if (!processingTimes.ContainsKey(op.operation))
                processingTimes.Add(op.operation, op.processingTime);
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{stationName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleSimulationTick;

        if (operations.Count == 0)
            Debug.LogError($"{stationName}: no operations configured");
        if (inputSegments.Count == 0)
            Debug.LogError($"{stationName}: no input segments");
        if (workspace == null)
            Debug.LogWarning($"{stationName}: no workspace — reachability gate disabled");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
    }

    public bool HasProduct => condition == StationCondition.Ready && product != null;

    public Product Peek() => HasProduct ? product : null;

    public Product Take()
    {
        if (!HasProduct) return null;

        Product p = product;
        product = null;
        processingTimer = 0f;
        condition = StationCondition.Idle;

        // Отпускаем из схвата; дальше позицией владеет приёмник
        if (p.visualTransform != null)
            p.visualTransform.SetParent(null, true);

        return p;
    }

    private void HandleSimulationTick(float tick)
    {
        switch (condition)
        {
            case StationCondition.Idle:
                TryTakeProduct();
                break;

            case StationCondition.Processing:
                processingTimer += tick;
                if (processingTimes.TryGetValue(currentOperation, out float need) && processingTimer >= need)
                {
                    product.AdvanceRoute();
                    if (product.IsRouteComplete)
                        product.state = ProductState.Finished;

                    condition = StationCondition.Ready;
                    Debug.Log($"{stationName}: product {product.id} done {currentOperation} → {product.CurrentOperation}");
                }
                break;

            case StationCondition.Ready:
                blockedTimer += tick;
                break;
        }
    }

    private void TryTakeProduct()
    {
        foreach (var seg in inputSegments)
        {
            if (seg == null || !seg.HasProduct) continue;

            Product p = seg.Peek();
            if (p == null) continue;

            OperationType op = p.CurrentOperation;
            if (!processingTimes.ContainsKey(op)) continue;

            if (workspace != null && !workspace.CanReach(p))
                continue;

            p = seg.Take();
            if (p == null) continue;

            product = p;
            currentOperation = op;
            product.state = ProductState.InProcess;
            processingTimer = 0f;
            condition = StationCondition.Processing;

            if (gripTransform != null && product.visualTransform != null)
                product.visualTransform.SetParent(gripTransform, false);

            Debug.Log($"{stationName}: took product {p.id} for {op}");
            return;
        }
    }
}