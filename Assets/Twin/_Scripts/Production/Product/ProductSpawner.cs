using UnityEngine;

public class ProductSpawner : MonoBehaviour, IProductSource
{
    [SerializeField] private string spawnerName = "Spawner";
    [SerializeField] private ProductKind kind;
    [SerializeField] private float spawnInterval = 1.5f;
    [SerializeField] private Transform spawnPoint;

    public int spawnedCount; // отпущено в систему (инкремент в Take)

    private float spawnTimer;
    private int nextProductId = 1;
    private Product pendingProduct;

    public bool HasProduct => pendingProduct != null;

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{spawnerName}: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleTick;

        if (kind == null) Debug.LogError($"{spawnerName}: kind is not assigned");
        else if (!kind.Validate(out string err)) Debug.LogError($"{spawnerName}: {err}");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleTick;
    }

    public Product Peek() => pendingProduct;

    public Product Take()
    {
        if (pendingProduct == null) return null;
        Product p = pendingProduct;
        pendingProduct = null;
        spawnedCount++;
        return p;
    }

    private void HandleTick(float tick)
    {
        if (kind == null) return;
        if (pendingProduct != null) return; // backpressure
        if (spawnInterval <= 0f) return;

        spawnTimer += tick;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            CreatePending();
        }
    }

    private void CreatePending()
    {
        pendingProduct = new Product(nextProductId++, kind, Clock.Instance.elapsedTime);

        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
        Quaternion rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
        ProductVisual.Create(pendingProduct, kind.InitialPrefab, pos, rot);

        Debug.Log($"{spawnerName}: created {pendingProduct}");
    }
}