using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Product
{
    public int id;
    public ProductKind kind;
    public float createdAt;
    public float finishedAt;

    public GameObject visualObject;
    public Transform visualTransform;

    [SerializeField] private int routeStepIndex;

    [Tooltip("События дефектов: копятся, никогда не перезаписываются")]
    public List<string> defectHistory = new List<string>();

    [Tooltip("Вердикт контроля: пусто | pass | fail")]
    public string qcVerdict = "";

    public int RouteStepIndex => routeStepIndex;
    public bool HasDefects => defectHistory.Count > 0;
    public bool HasQcVerdict => !string.IsNullOrEmpty(qcVerdict);
    public bool IsQcPass => qcVerdict == "pass";
    public bool IsQcFail => qcVerdict == "fail";

    public Product(int id, ProductKind kind, float createdAt = 0f)
    {
        this.id = id;
        this.kind = kind;
        this.createdAt = createdAt;
        routeStepIndex = 0;
    }

    public OperationKind CurrentOperation => kind != null ? kind.GetOperation(routeStepIndex) : null;
    public bool IsRouteComplete => kind == null || routeStepIndex >= kind.RouteLength;

    public void AdvanceRoute()
    {
        if (kind == null) return;
        if (routeStepIndex < kind.RouteLength) routeStepIndex++;
    }

    public void AddDefect(string defectName)
    {
        if (!string.IsNullOrEmpty(defectName))
            defectHistory.Add(defectName);
    }

    public void SetQcVerdict(string verdict)
    {
        qcVerdict = verdict ?? "";
    }

    public bool Matches(ProductFilter filter)
    {
        switch (filter)
        {
            case ProductFilter.Any: return true;
            case ProductFilter.QcPass: return IsQcPass;
            case ProductFilter.QcFail: return IsQcFail;
            case ProductFilter.HasDefects: return HasDefects;
            case ProductFilter.NoDefects: return !HasDefects;
            case ProductFilter.RouteComplete: return IsRouteComplete;
            default: return true;
        }
    }

    public override string ToString()
    {
        string k = kind != null ? kind.DisplayName : "null";
        string op = CurrentOperation != null ? CurrentOperation.DisplayName : "Done";
        string def = defectHistory.Count > 0 ? $" | defects: {string.Join(",", defectHistory)}" : "";
        string qc = HasQcVerdict ? $" | qc:{qcVerdict}" : "";
        return $"[{id}] {k} | step {routeStepIndex} | {op}{qc}{def}";
    }
}