using System;
using System.Collections.Generic;
using UnityEngine;

public class Collector : MonoBehaviour, IProductSink, ISimTickable
{
    [SerializeField] private string collectorName = "Collector";
    [SerializeField] private MonoBehaviour sourceDepot;
    [SerializeField] private WorkSpace workSpace;
    [SerializeField] private string requiredTag = "finished";
    [SerializeField] private string forbiddenTag = "";
    [SerializeField] private bool destroyVisual = true;
    [SerializeField] private float stuckWarnAfter = 3f;
    private float stuckTimer;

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

        if (source == null) Debug.LogError($"{collectorName}: source is not assigned or invalid");
        if (workSpace == null) Debug.LogWarning($"{collectorName}: no workspace — reachability gate disabled");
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

    public void SimTick(float tick)
    {
        if (source == null || !source.HasProduct) { stuckTimer = 0f; return; }

        Product p = source.Peek();
        if (p == null) { stuckTimer = 0f; return; }

        bool tagOk = string.IsNullOrEmpty(requiredTag) || p.HasTag(requiredTag);
        bool forbiddenOk = string.IsNullOrEmpty(forbiddenTag) || !p.HasTag(forbiddenTag);
        bool reachOk = workSpace == null || workSpace.CanReach(p);

        if (!tagOk || !forbiddenOk || !reachOk)
        {
            stuckTimer += tick;
            if (stuckTimer >= stuckWarnAfter)
            {
                stuckTimer = 0f;
                Debug.LogWarning($"{collectorName} waiting on #{p.id}: tagOk={tagOk}, forbiddenOk={forbiddenOk}, reachable={reachOk}, pos={(p.visualTransform != null ? p.visualTransform.position.ToString("F2") : "no visual")}");
            }
            return;
        }

        stuckTimer = 0f;
        p = source.Take();
        if (p == null) return;
        Accept(p);
    }
}