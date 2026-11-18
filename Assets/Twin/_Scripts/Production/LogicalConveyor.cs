using System.Collections.Generic;
using UnityEngine;

public class LogicalConveyor : MonoBehaviour, IProductSource, IProductSink
{
    [SerializeField] private string logicalConveyorName = "LogicalConveyor #1";
    [SerializeField] private int capacity = 10;
    [SerializeField] private List<OperationType> servedOperations = new List<OperationType>();
    [SerializeField] private List<ProductType> acceptedTypes = new List<ProductType>(); // empty = any
    [SerializeField] private Vector3 startPoint = Vector3.zero;
    [SerializeField] private Vector3 endPoint = Vector3.right * 5f;

    private Conveyor masterConveyor;
    private readonly Queue<Product> products = new Queue<Product>();

    public string LogicalConveyorName => logicalConveyorName;
    public int Count => products.Count;
    public int Capacity => capacity;

    public bool HasProduct => products.Count > 0;
    public bool CanAccept => capacity <= 0 || products.Count < capacity;

    public Vector3 GetEntryPoint() => transform.position + startPoint;

    public bool ServesOperation(OperationType op) => servedOperations.Contains(op);
    public bool AcceptsProduct(Product p) => acceptedTypes.Count == 0 || acceptedTypes.Contains(p.type);
    public bool Serves(Product p) => ServesOperation(p.CurrentOperation) && AcceptsProduct(p);

    public void SetConveyor(Conveyor conveyor) => masterConveyor = conveyor;

    public Product Peek() => products.Count > 0 ? products.Peek() : null;

    public Product Take()
    {
        if (products.Count == 0) return null;
        Product p = products.Dequeue();
        Debug.Log($"{logicalConveyorName}: product {p.id} taken. In queue: {products.Count}");
        return p;
    }

    public void Accept(Product product)
    {
        if (product == null) return;
        if (!CanAccept)
        {
            Debug.LogWarning($"{logicalConveyorName}: overflow, product {product.id} not accepted");
            return;
        }

        products.Enqueue(product);

        if (product.visualTransform != null)
            product.visualTransform.position = GetEntryPoint();

        Debug.Log($"{logicalConveyorName}: product {product.id} accepted. In queue: {products.Count}");
    }

    public void MoveProducts(float tick)
    {
        if (products.Count == 0) return;

        float speed = masterConveyor != null ? masterConveyor.Speed : 1f;
        Vector3 dir = (endPoint - startPoint).normalized;

        foreach (var p in products)
            if (p.visualTransform != null)
                p.visualTransform.position += dir * speed * tick;
    }
}