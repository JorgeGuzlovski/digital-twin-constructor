using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LogicalConveyor : MonoBehaviour, IProductSource, IProductSink
{
    [SerializeField] private string logicalConveyorName = "Segment";
    [SerializeField] private int capacity = 10;
    [SerializeField] private List<OperationKind> servedOperations = new List<OperationKind>();
    [SerializeField] private List<ProductKind> acceptedKinds = new List<ProductKind>();
    [SerializeField] private Vector3 startPoint = Vector3.zero;
    [SerializeField] private Vector3 endPoint = Vector3.right * 5f;
    [SerializeField, Min(0f)] private float productSpacing = 0.5f;

    private Conveyor master;
    private readonly Queue<Product> products = new Queue<Product>();
    private readonly Dictionary<Product, float> progress = new Dictionary<Product, float>();

    public string LogicalConveyorName => logicalConveyorName;
    public int Count => products.Count;
    public int Capacity => capacity;
    public bool HasProduct => products.Count > 0;
    public bool CanAccept => capacity <= 0 || products.Count < capacity;
    public Conveyor Master => master;
    public bool BeltStopped => master != null && master.IsBeltStopped;
    public IEnumerable<Product> Contents => products;

    // Привод: управляется мастер-конвейером
    public bool Running { get; set; } = true;

    public float Length => Vector3.Distance(startPoint, endPoint);
    public Vector3 GetEntryPoint() => transform.position + startPoint;
    public Vector3 GetEndPoint() => transform.position + endPoint;
    public void SetConveyor(Conveyor conveyor) => master = conveyor;

    public float GetProgress(Product p) => progress.TryGetValue(p, out float d) ? d : 0f;
    public bool IsAtEnd(Product p) => GetProgress(p) >= Length - 0.001f;
    public bool HeadAtDischarge => Count > 0 && IsAtEnd(Peek());

    public bool ServesOperation(OperationKind op) => op != null && servedOperations.Contains(op);
    public bool AcceptsKind(Product p) => p != null && (acceptedKinds.Count == 0 || acceptedKinds.Contains(p.kind));
    public bool Serves(Product p) => p != null && ServesOperation(p.CurrentOperation) && AcceptsKind(p);

    public Product Peek() => products.Count > 0 ? products.Peek() : null;
    public IReadOnlyList<OperationKind> ServedOperationsPublic => servedOperations;

    public Product Take()
    {
        if (products.Count == 0) return null;
        Product p = products.Dequeue();
        progress.Remove(p);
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

        Product tail = products.Count > 0 ? products.Last() : null;
        products.Enqueue(product);

        // Новый встаёт за хвостом; если хвост уже на ленте — в очередь ПЕРЕД входом (отрицательный прогресс)
        float start = 0f;
        if (tail != null)
            start = Mathf.Min(0f, GetProgress(tail) - productSpacing);

        progress[product] = start;
        Place(product, start);
        Debug.Log($"{logicalConveyorName}: product {product.id} accepted at {start:F2}. In queue: {products.Count}");
    }

    public void MoveProducts(float tick)
    {
        if (!Running) return;
        if (products.Count == 0) return;

        float speed = master != null ? master.Speed : 1f;
        float step = speed * tick;

        // Голова не уезжает дальше конца участка
        float ceiling = Length;

        foreach (Product p in products)
        {
            float current = GetProgress(p);
            float desired = current + step;

            float d = desired <= ceiling ? desired : ceiling;
            if (d < current) d = current;   // назад не откатываем

            progress[p] = d;
            Place(p, d);

            // Следующий не подъедет ближе spacing к этому
            ceiling = d - productSpacing;
        }
    }

    private void Place(Product p, float distance)
    {
        if (p.visualTransform == null) return;
        if (p.visualTransform.parent != null) p.visualTransform.SetParent(null, true);

        distance = Mathf.Clamp(distance, 0f, Length);   // ← ЖЁСТКИЙ потолок, всегда

        Vector3 a = GetEntryPoint();
        Vector3 dir = Length > 0.0001f ? (GetEndPoint() - a).normalized : Vector3.right;
        p.visualTransform.position = a + dir * distance;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = servedOperations.Count > 0 ? Color.cyan : Color.green;
        Gizmos.DrawLine(GetEntryPoint(), GetEndPoint());
        Gizmos.DrawWireSphere(GetEntryPoint(), 0.08f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(GetEndPoint(), Vector3.one * 0.15f); // упор
    }
}