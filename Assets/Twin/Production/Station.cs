using UnityEngine;

public enum StationCondition
{
    Idle,
    TakingFromConveyor,
    Processing,
    GivingToConveyor,
    None
}

public class Station : ProductDepot
{
    public string stationName = "Station #1";
    public float processingTime = 0.9f;
    private float processingTimer = 0f;

    private StationCondition currentCondition = StationCondition.Idle;

    public SphereCollider workSpace;

    private Product product;

    [Header("Visual, API, Physics")]
    public Conveyor conveyorToTakeFrom;
    public Conveyor conveyorToGiveTo;

    [Header("Logic")]
    public LogicalConveyor logicalConveyorToTakeFrom;
    public LogicalConveyor logicalConveyorToGiveTo;

    private void Start()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick += HandleSimulationTick;
            currentCondition = StationCondition.Idle;
            depotName = stationName;
        }
        else
        {
            Debug.LogError("Station: Clock.Instance is null");
        }
    }

    public override bool HasProduct()
    {
        return product != null;
    }

    private void HandleSimulationTick(float tick)
    {
        switch (currentCondition)
        {
            case StationCondition.Idle:
                if (logicalConveyorToTakeFrom != null && logicalConveyorToTakeFrom.productsLayed.Count > 0)
                {
                    currentCondition = StationCondition.TakingFromConveyor;
                }
                break;

            case StationCondition.TakingFromConveyor:
                product = logicalConveyorToTakeFrom.GiveProduct();
                if (product != null)
                {
                    product.SetLastDepot(logicalConveyorToTakeFrom);
                    product.SetLastStation(this);
                    product.SetNextDepot(logicalConveyorToGiveTo);
                    processingTimer = 0f;
                    currentCondition = StationCondition.Processing;
                    Debug.Log($"Station {stationName} took product {product.id} from {logicalConveyorToTakeFrom.logicalConveyorName}");
                }
                else
                {
                    currentCondition = StationCondition.Idle;
                }
                break;

            case StationCondition.Processing:
                processingTimer += tick;
                if (processingTimer >= processingTime)
                {
                    currentCondition = StationCondition.GivingToConveyor;
                }
                break;

            case StationCondition.GivingToConveyor:
                if (logicalConveyorToGiveTo != null && product != null)
                {
                    logicalConveyorToGiveTo.RecieveProduct(product);
                    Debug.Log($"Station {stationName} gave product {product.id} to {logicalConveyorToGiveTo.logicalConveyorName}");
                    product = null;
                }
                currentCondition = StationCondition.Idle;
                break;
        }
    }

    public override void RecieveProduct(Product product)
    {
        this.product = product;
        if (this.product != null)
        {
            this.product.SetLastDepot(this);
            this.product.SetLastStation(this);
        }
    }

    public override Product GiveProduct()
    {
        Product p = product;
        product = null;
        currentCondition = StationCondition.Idle;
        return p;
    }
}