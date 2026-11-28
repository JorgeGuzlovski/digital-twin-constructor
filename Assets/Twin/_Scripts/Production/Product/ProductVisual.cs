using UnityEngine;

public static class ProductVisual
{
    public static void Create(Product p, GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (p == null || prefab == null) return;
        Clear(p);
        p.visualObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
        p.visualTransform = p.visualObject.transform;
    }

    public static void Swap(Product p, GameObject prefab)
    {
        if (p == null || prefab == null) return;

        Vector3 pos = Vector3.zero;
        Quaternion rot = Quaternion.identity;
        Transform parent = null;

        if (p.visualTransform != null)
        {
            pos = p.visualTransform.position;
            rot = p.visualTransform.rotation;
            parent = p.visualTransform.parent;
        }

        Clear(p);
        p.visualObject = UnityEngine.Object.Instantiate(prefab, pos, rot, parent);
        p.visualTransform = p.visualObject.transform;
    }

    public static void ApplyStage(Product p, OperationKind completedOperation)
    {
        if (p == null || p.kind == null) return;
        GameObject prefab = p.kind.GetPrefabAfter(completedOperation);
        if (prefab != null) Swap(p, prefab);
    }

    public static void Clear(Product p)
    {
        if (p == null) return;
        if (p.visualObject != null) UnityEngine.Object.Destroy(p.visualObject);
        p.visualObject = null;
        p.visualTransform = null;
    }
}