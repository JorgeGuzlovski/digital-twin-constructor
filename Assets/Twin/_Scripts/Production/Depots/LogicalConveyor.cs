using System.Collections.Generic;
using UnityEngine;

public class LogicalConveyor : MonoBehaviour, IProductSource, IProductSink
{
    [SerializeField] private string logicalConveyorName = "Segment";
    [SerializeField] private int capacity = 10;
    [SerializeField] private List<OperationKind> servedOperations = new List<OperationKind>();
    [SerializeField] private List<ProductKind> acceptedKinds = new List<ProductKind>(); // пусто = любые
    [SerializeField] private Vector3 startPoint = Vector3.zero;
    [SerializeField] private Vector3 endPoint = Vector3.right * 5f;

    private Conveyor master;
    private readonly Queue<Product> products = new Queue<Product>();

    public string LogicalConveyorName => logicalConveyorName;
    public int Count => products.Count;
    public int Capacity => capacity;
    public bool HasProduct => products.Count > 0;
    public bool CanAccept => capacity <= 0 || products.Count < capacity;
    public IEnumerable<Product> Contents => products;

    public Vector3 GetEntryPoint() => transform.position + startPoint;
    public void SetConveyor(Conveyor conveyor) => master = conveyor;

    public bool ServesOperation(OperationKind op) => op != null && servedOperations.Contains(op);
    public bool AcceptsKind(Product p) => p != null && (acceptedKinds.Count == 0 || acceptedKinds.Contains(p.kind));
    public bool Serves(Product p) => p != null && ServesOperation(p.CurrentOperation) && AcceptsKind(p);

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
        {
            product.visualTransform.SetParent(null, true);
            product.visualTransform.position = GetEntryPoint();
        }

        Debug.Log($"{logicalConveyorName}: product {product.id} accepted. In queue: {products.Count}");
    }

    public void MoveProducts(float tick)
    {
        if (products.Count == 0) return;
        float speed = master != null ? master.Speed : 1f;
        Vector3 dir = (endPoint - startPoint).normalized;
        foreach (Product p in products)
            if (p.visualTransform != null)
                p.visualTransform.position += dir * speed * tick;
    }

    private void OnDrawGizmos()
    {
        Vector3 a = transform.position + startPoint;
        Vector3 b = transform.position + endPoint;
        Gizmos.color = servedOperations.Count > 0 ? Color.cyan : Color.green;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(a, 0.08f);
        Gizmos.DrawWireSphere(b, 0.08f);
    }
}