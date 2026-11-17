using NUnit.Framework;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public enum ProductType
{
    Stick,
    Cone,
    None
}

public enum ProductState
{
    Created,
    InProcess,
    Finished,
    Rejected,
    None
}

[System.Serializable]
public class Product
{
    public int id;
    public ProductType type;
    public ProductState state;
    public float createdAt;
    private List<ProductDepot> depotHistory = new List<ProductDepot>();

    public List<ProductDepot> route = new List<ProductDepot>();
    private int currentRouteStep = 0;
    private GameObject productObject;

    private ProductDepot nextDepot;
    private ProductDepot lastDepot;
    private Conveyor nextConveyor;
    private Conveyor lastConveyor;
    private Station nextStation;
    private Station lastStation;
    private int nextLogicalConveyorIndex = 0;

    public Product(int id, ProductType type, float createdAt = 0f)
    {
        this.id = id;
        this.type = type;
        this.createdAt = createdAt;
        state = ProductState.Created;
    }

    public ProductDepot GetCurrentDepot()
    {
        if (currentRouteStep >= 0 && currentRouteStep < route.Count)
            return route[currentRouteStep];
        return null;
    }

    public ProductDepot GetNextDepot()
    {
        int nextStep = currentRouteStep + 1;
        if (nextStep >= 0 && nextStep < route.Count)
            return route[nextStep];
        return null;
    }

    public void AdvanceRoute()
    {
        currentRouteStep++;
    }

    public void SetRoute(List<ProductDepot> newRoute)
    {
        route = newRoute;
        currentRouteStep = 0;
    }

    public List<ProductDepot> GetDepotHystory() => depotHistory;
    public ProductDepot GetLastDepot() => lastDepot;
    public Conveyor GetLastConveyor() => lastConveyor;
    public Station GetLastStation() => lastStation;
    public Conveyor GetNextConveyor() => nextConveyor;
    public int GetNextLogicalConveyorIndex() => nextLogicalConveyorIndex;
    public void SetNextLogicalConveyorIndex(int index) => nextLogicalConveyorIndex = index;
    public Station GetNextStation() => nextStation;
    public ProductDepot SetLastDepot(ProductDepot depot) => lastDepot = depot;
    public Conveyor SetLastConveyor(Conveyor conveyor) => lastConveyor = conveyor;
    public Station SetLastStation(Station station) => lastStation = station;
    public ProductDepot SetNextDepot(ProductDepot depot) => nextDepot = depot;
    public Conveyor SetNextConveyor(Conveyor conveyor) => nextConveyor = conveyor;
    public Station SetNextStation(Station station) => nextStation = station;
    public GameObject GetProductObject() => productObject;

    public override string ToString() => $"[{id}] {type} | {state}";

}
