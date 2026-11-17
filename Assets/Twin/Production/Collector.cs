using System.Collections.Generic;
using System;
using UnityEngine;

public class Collector : ProductDepot
{
    public ProductDepot depotToTakeFrom;
    public float overallCollectedProducts = 0;
    public string collectorName = "Collector #1";
    public List<Product> collectedProducts = new List<Product>();

    public event Action<Product> OnProductionCollected;

    private void Start()
    {
        depotName = collectorName;

        Clock.Instance.OnSimulationTick += HandleSimulationTick;
    }

    public override bool HasProduct()
    {
        return collectedProducts.Count > 0;
    }

    private void HandleSimulationTick(float tick)
    {
        if (depotToTakeFrom != null && depotToTakeFrom.HasProduct())
        {
            Product p = depotToTakeFrom.GiveProduct();
            if (p != null)
            {
                RecieveProduct(p);
            }
        }
    }

    private Product _lastCollectedProduct = null;

    public override void RecieveProduct(Product product)
    {
        overallCollectedProducts++;
        _lastCollectedProduct = product;
        collectedProducts.Add(product);
        _lastCollectedProduct.SetLastDepot(this);
        OnProductionCollected?.Invoke(product);
        Debug.Log($"{collectorName}: recieved product: {product}");
        DespawnProduct(_lastCollectedProduct);
    }

    private void DespawnProduct(Product product)
    {
        if (product.GetProductObject() != null) 
            Destroy(product.GetProductObject());
    }

    public override Product GiveProduct() {  return null; }
}
