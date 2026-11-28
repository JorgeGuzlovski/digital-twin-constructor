using System.Collections.Generic;
using UnityEngine;

public class Product
{
    public int id;
    public ProductKind kind;
    public float createdAt;
    public float finishedAt;

    public GameObject visualObject;
    public Transform visualTransform;

    private int routeStepIndex;
    private readonly HashSet<string> tags = new HashSet<string>();

    public int RouteStepIndex => routeStepIndex;
    public IEnumerable<string> Tags => tags;

    public Product(int id, ProductKind kind, float createdAt)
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

    public void AddTag(string tag)
    {
        if (!string.IsNullOrEmpty(tag)) tags.Add(tag);
    }

    public bool HasTag(string tag) => !string.IsNullOrEmpty(tag) && tags.Contains(tag);

    public override string ToString()
    {
        string k = kind != null ? kind.DisplayName : "null";
        string op = CurrentOperation != null ? CurrentOperation.DisplayName : "Done";
        return $"[{id}] {k} | step {routeStepIndex} | {op}";
    }
}