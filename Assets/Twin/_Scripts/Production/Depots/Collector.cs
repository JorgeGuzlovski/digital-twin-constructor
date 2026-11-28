using System;
using System.Collections.Generic;
using UnityEngine;

public class Collector : MonoBehaviour, IProductSink
{
    [SerializeField] private string collectorName = "Collector";
    [SerializeField] private MonoBehaviour sourceDepot;
    [SerializeField] private WorkSpace workSpace;
    [SerializeField] private string requiredTag = "finished";
    [SerializeField] private string forbiddenTag = "";
    [SerializeField] private bool destroyVisual = true;

    public int overallCollectedProducts;
    private readonly List<Product> collected = new List<Product>();

    public event Action<Product> OnProductionCollected;
    public IReadOnlyList<Product> Collected => collected;
    public bool CanAccept => true;

    private IProductSource source;

    private void Awake()
    {
        source = sourceDepot as IProductSource;
        if (sourceDepot != null && source == null)
            Debug.LogError($"{collectorName}: sourceDepot does not implement IProductSource");
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{collectorName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleTick;

        if (source == null) Debug.LogError($"{collectorName}: source is not assigned or invalid");
        if (workSpace == null) Debug.LogWarning($"{collectorName}: no workspace — reachability gate disabled");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleTick;
    }

    public void Accept(Product product)
    {
        if (product == null) return;

        overallCollectedProducts++;
        collected.Add(product);
        OnProductionCollected?.Invoke(product);
        Debug.Log($"{collectorName}: collected {product}");

        if (destroyVisual) ProductVisual.Clear(product);
    }

    private void HandleTick(float tick)
    {
        if (source == null || !source.HasProduct) return;

        Product p = source.Peek();
        if (p == null) return;
        if (!string.IsNullOrEmpty(requiredTag) && !p.HasTag(requiredTag)) return;
        if (!string.IsNullOrEmpty(forbiddenTag) && p.HasTag(forbiddenTag)) return;
        if (workSpace != null && !workSpace.CanReach(p)) return;

        p = source.Take();
        if (p == null) return;
        Accept(p);
    }
}