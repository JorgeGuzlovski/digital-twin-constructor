using System.Collections.Generic;
using System;
using UnityEngine;

public class Collector : MonoBehaviour, IProductSink
{
    public string collectorName = "Collector #1";
    public int overallCollectedProducts = 0;
    public List<Product> collectedProducts = new List<Product>();

    public event Action<Product> OnProductionCollected;

    [SerializeField] private MonoBehaviour sourceDepot;
    private IProductSource source;

    [SerializeField] private ProductState acceptState = ProductState.Finished;

    private void Awake()
    {
        source = sourceDepot as IProductSource;
        if (source == null)
        {
            Debug.LogError($"{gameObject.name}: sourceDepot does not implement IProductSource");
        }
    }

    private void Start()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick += HandleSimulationTick;
        }
        else
        {
            Debug.LogError("Collector: Clock.Instance is null");
        }
    }

    // Always ready to collect
    public bool CanAccept => true;

    public void Accept(Product product)
    {
        overallCollectedProducts++;
        collectedProducts.Add(product);
        OnProductionCollected?.Invoke(product);
        Debug.Log($"{collectorName}: received product: {product}");
    }

    private void HandleSimulationTick(float tick)
    {
        if (source == null || !source.HasProduct) return;

        Product p = source.Peek();
        if (p.state != acceptState) return;
        if (p != null && CanAccept)
        {
            p = source.Take();
            Accept(p);
        }
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
        }
    }
}