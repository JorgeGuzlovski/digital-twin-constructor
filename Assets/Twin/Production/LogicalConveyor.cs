using System.Collections.Generic;
using UnityEngine;

public class LogicalConveyor : MonoBehaviour, IProductSource, IProductSink
{
    [SerializeField] private string logicalConveyorName = "LogicalConveyor #1";
    [SerializeField] private int capacity = 10;

    private readonly Queue<Product> products = new Queue<Product>();

    public string LogicalConveyorName => logicalConveyorName;
    public int Count => products.Count;
    public int Capacity => capacity;

    public bool HasProduct => products.Count > 0;
    public bool CanAccept => capacity <= 0 || products.Count < capacity;

    [SerializeField] private OperationType feedsOperation = OperationType.None;
    public OperationType FeedsOperation => feedsOperation;

    public Product Peek()
    {
        return products.Count > 0 ? products.Peek() : null;
    }

    public Product Take()
    {
        if (products.Count == 0)
            return null;

        Product p = products.Dequeue();
        Debug.Log($"{logicalConveyorName}: product {p.id} taken. In queue: {products.Count}");
        return p;
    }

    public void Accept(Product product)
    {
        if (product == null)
            return;

        if (!CanAccept)
        {
            Debug.LogWarning($"{logicalConveyorName}: overflow, product {product.id} not accepted");
            return;
        }

        products.Enqueue(product);
        Debug.Log($"{logicalConveyorName}: product {product.id} accepted. In queue: {products.Count}");
    }
}