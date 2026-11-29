using System;
using System.Collections.Generic;
using UnityEngine;

public class Collector : MonoBehaviour, IProductSink, ISimTickable
{
    [SerializeField] private string collectorName = "Collector";
    [SerializeField] private MonoBehaviour sourceDepot;
    [SerializeField] private WorkSpace workSpace;
    [SerializeField] private ProductFilter filter = ProductFilter.QcPass;
    [SerializeField] private bool destroyVisual = true;
    [SerializeField] private float stuckWarnAfter = 3f;
    [SerializeField] private int keepForInspection = 30;

    public int overallCollectedProducts;
    public int passedCount;
    public int failedCount;
    public int unjudgedCount;

    [SerializeField] private List<Product> recent = new List<Product>();
    public event Action<Product> OnProductionCollected;

    private IProductSource source;
    public IProductSource Source => source;
    private float stuckTimer;

    public bool CanAccept => true;
    public IReadOnlyList<Product> Recent => recent;

    private void Awake()
    {
        source = sourceDepot as IProductSource;
        if (sourceDepot != null && source == null)
            Debug.LogError($"{collectorName}: sourceDepot does not implement IProductSource");
    }

    private void Start()
    {
        if (source == null) Debug.LogError($"{collectorName}: source is not assigned or invalid");
        if (workSpace == null) Debug.LogWarning($"{collectorName}: no workspace — reachability gate disabled");
    }

    public void Accept(Product product)
    {
        if (product == null) return;

        overallCollectedProducts++;
        if (product.IsQcFail) failedCount++;
        else
        {
            passedCount++;
            if (!product.IsQcPass)
            {
                unjudgedCount++;
                Debug.LogWarning($"{collectorName}: #{product.id} принят без вердикта QC — учтён как годный");
            }
        }

        recent.Add(product);
        while (recent.Count > keepForInspection) recent.RemoveAt(0);

        OnProductionCollected?.Invoke(product);
        Debug.Log($"{collectorName}: collected {product}");

        if (destroyVisual) ProductVisual.Clear(product);
    }

    public void SimTick(float tick)
    {
        if (source == null || !source.HasProduct) { stuckTimer = 0f; return; }

        Product p = source.Peek();
        if (p == null) { stuckTimer = 0f; return; }

        bool filterOk = p.Matches(filter);
        bool reachOk = workSpace == null || workSpace.CanReach(p);

        if (filterOk && reachOk)
        {
            stuckTimer = 0f;
            p = source.Take();
            if (p != null) Accept(p);
            return;
        }

        // Ещё в пути — не затор
        LogicalConveyor seg = source as LogicalConveyor;
        if (seg != null && !seg.IsAtEnd(p)) { stuckTimer = 0f; return; }

        stuckTimer += tick;
        if (stuckTimer >= stuckWarnAfter)
        {
            stuckTimer = 0f;
            string headPos = p.visualTransform != null ? p.visualTransform.position.ToString("F2") : "no visual";
            string endPos = seg != null ? seg.GetEndPoint().ToString("F2") : "?";
            string zone = workSpace != null ? workSpace.transform.position.ToString("F2") : "none";
            Debug.LogWarning($"{collectorName} STUCK on #{p.id}: filter({filter})={filterOk}, reachable={reachOk}, " +
                             $"headPos={headPos}, beltEnd={endPos}, zoneCenter={zone}");
        }
    }
}