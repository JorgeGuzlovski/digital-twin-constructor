using UnityEngine;

public enum StationCondition { Idle, Processing, Ready }

public class Station : MonoBehaviour, IProductSource
{
    [SerializeField] private string stationName = "Station #1";
    [SerializeField] private OperationType operationType = OperationType.None;
    [SerializeField] private float processingTime = 0.9f;
    [SerializeField] private Conveyor inputConveyor;

    private LogicalConveyor inputSegment;
    private float processingTimer;
    private float blockedTimer;
    private StationCondition condition = StationCondition.Idle;
    private Product product;

    public string StationName => stationName;
    public OperationType Operation => operationType;
    public StationCondition Condition => condition;
    public float BlockedTime => blockedTimer;

    public bool HasProduct => condition == StationCondition.Ready && product != null;

    private void Awake()
    {
        if (inputConveyor != null)
            inputSegment = inputConveyor.GetSegmentFor(operationType);
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"Station {stationName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleSimulationTick;

        if (operationType == OperationType.None)
            Debug.LogError($"Station {stationName}: operationType is None");

        if (inputSegment == null)
            Debug.LogError($"Station {stationName}: no segment for {operationType} on {inputConveyor?.ConveyorName}");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
    }

    public Product Peek() => HasProduct ? product : null;

    public Product Take()
    {
        if (!HasProduct) return null;

        Product p = product;
        product = null;
        processingTimer = 0f;
        condition = StationCondition.Idle;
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
                if (processingTimer >= processingTime)
                {
                    product.AdvanceRoute();
                    if (product.IsRouteComplete)
                        product.state = ProductState.Finished;
                    condition = StationCondition.Ready;
                    Debug.Log($"{stationName}: product {product.id} done {operationType} → {product.CurrentOperation}");
                }
                break;

            case StationCondition.Ready:
                blockedTimer += tick;
                break;
        }
    }

    private void TryTakeProduct()
    {
        if (inputSegment == null || !inputSegment.HasProduct) return;

        Product p = inputSegment.Peek();
        if (p == null || p.CurrentOperation != operationType) return;

        p = inputSegment.Take();
        if (p == null) return;

        product = p;
        product.state = ProductState.InProcess;
        processingTimer = 0f;
        condition = StationCondition.Processing;
        Debug.Log($"{stationName}: took product {p.id} for {operationType}");
    }
}