using UnityEngine;

public enum ProductType { Stick, Cone, None }
public enum ProductState { Created, InProcess, Finished, Rejected, None }

[System.Serializable]
public class Product
{
    public int id;
    public ProductType type;
    public ProductState state;
    public float createdAt;
    public GameObject visualObject;
    public Transform visualTransform;

    private readonly RouteConfig routeConfig;
    private int routeStepIndex;

    public int RouteStepIndex => routeStepIndex;

    public Product(int id, ProductType type, float createdAt = 0f, RouteConfig routeConfig = null)
    {
        this.id = id;
        this.type = type;
        this.createdAt = createdAt;
        this.routeConfig = routeConfig;
        state = ProductState.Created;
        routeStepIndex = 0;
    }

    public OperationType CurrentOperation
    {
        get
        {
            if (routeConfig == null || routeConfig.route == null)
                return OperationType.None;
            if (routeStepIndex < 0 || routeStepIndex >= routeConfig.route.Count)
                return OperationType.Done;
            return routeConfig.route[routeStepIndex];
        }
    }

    public bool IsRouteComplete => CurrentOperation == OperationType.Done;

    public void AdvanceRoute()
    {
        if (routeConfig == null) return;
        if (routeStepIndex < routeConfig.route.Count)
            routeStepIndex++;
    }

    public override string ToString() => $"[{id}] {type} | {state} | {CurrentOperation}";
}