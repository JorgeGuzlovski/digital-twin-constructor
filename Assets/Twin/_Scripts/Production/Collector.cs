using System;
using System.Collections.Generic;
using UnityEngine;

public class Collector : MonoBehaviour, IProductSink
{
    [SerializeField] private string collectorName = "Collector #1";
    [SerializeField] private MonoBehaviour sourceDepot;
    [SerializeField] private ProductState acceptState = ProductState.Finished;
    [SerializeField] private WorkSpace workSpace;

    public int overallCollectedProducts = 0;
    public List<Product> collectedProducts = new List<Product>();
    public event Action<Product> OnProductionCollected;

    private IProductSource source;

    public bool CanAccept => true;

    private void Awake()
    {
        source = sourceDepot as IProductSource;
        if (sourceDepot != null && source == null)
            Debug.LogError($"{gameObject.name}: sourceDepot does not implement IProductSource");
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{collectorName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleSimulationTick;

        if (source == null)
            Debug.LogError($"{collectorName}: source is not assigned or invalid");
        if (workSpace == null)
            Debug.LogError($"{collectorName}: no workspace assigned");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
    }

    public void Accept(Product product)
    {
        if (product == null) return;

        overallCollectedProducts++;
        collectedProducts.Add(product);
        OnProductionCollected?.Invoke(product);
        Debug.Log($"{collectorName}: received product: {product}");

        if (product.visualObject != null)
        {
            Destroy(product.visualObject);
            product.visualObject = null;
            product.visualTransform = null;
        }
    }

    private void HandleSimulationTick(float tick)
    {
        if (source == null || !source.HasProduct) return;

        Product p = source.Peek();
        if (p == null || p.state != acceptState) return;

        if (workSpace != null && !workSpace.CanReach(p))
            return;

        p = source.Take();
        if (p == null) return;
        Accept(p);
    }
}