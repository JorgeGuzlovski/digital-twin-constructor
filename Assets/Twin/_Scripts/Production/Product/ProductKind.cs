using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ProductVisualStage
{
    public OperationKind afterOperation;
    public GameObject prefab;
}

[CreateAssetMenu(fileName = "ProductKind", menuName = "Simulator/Product Kind")]
public class ProductKind : ScriptableObject
{
    [SerializeField] private string displayName = "Product";
    [SerializeField] private List<OperationKind> route = new List<OperationKind>();
    [SerializeField] private GameObject initialPrefab;
    [SerializeField] private List<ProductVisualStage> visualStages = new List<ProductVisualStage>();
    [SerializeField] private Color color = Color.white;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public IReadOnlyList<OperationKind> Route => route;
    public GameObject InitialPrefab => initialPrefab;
    public Color Color => color;
    public int RouteLength => route.Count;

    public OperationKind GetOperation(int step)
    {
        if (step < 0 || step >= route.Count) return null;
        return route[step];
    }

    // Последняя подходящая запись выигрывает (важно для повторных операций)
    public GameObject GetPrefabAfter(OperationKind operation)
    {
        if (operation == null) return null;
        for (int i = visualStages.Count - 1; i >= 0; i--)
        {
            ProductVisualStage s = visualStages[i];
            if (s != null && s.afterOperation == operation && s.prefab != null)
                return s.prefab;
        }
        return null;
    }

    public bool Validate(out string error)
    {
        if (route.Count == 0) { error = $"{DisplayName}: route is empty"; return false; }
        for (int i = 0; i < route.Count; i++)
            if (route[i] == null) { error = $"{DisplayName}: route[{i}] is null"; return false; }
        error = null;
        return true;
    }

    public override string ToString() => DisplayName;
}