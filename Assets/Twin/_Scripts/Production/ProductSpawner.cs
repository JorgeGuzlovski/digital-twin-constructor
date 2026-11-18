using UnityEngine;

public class ProductSpawner : MonoBehaviour, IProductSource
{
    public ProductType productType = ProductType.Stick;
    public string spawnerName = "Spawner";
    public GameObject stickPrefab;
    public GameObject conePrefab;
    public Transform spawnPoint;

    [Tooltip("Spawn interval in simulation time seconds")]
    public float spawnInterval = 1.0f;

    public int spawnedCount = 0;

    private float spawnTimer = 0f;
    private int nextProductId = 1;
    private Product pendingProduct;

    private RouteConfig routeConfig;

    private void Start()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick += HandleSimulationTick;
        }
        else
        {
            Debug.LogError("ProductSpawner: Clock.Instance is null");
        }

        routeConfig = GlobalRoutesConfig.Instance != null
        ? GlobalRoutesConfig.Instance.GetRoute(productType)
        : null;

        if (routeConfig == null)
            Debug.LogError($"{spawnerName}: no route for {productType}");
    }

    public bool HasProduct => pendingProduct != null;

    public Product Peek() => pendingProduct;

    public Product Take()
    {
        if (pendingProduct == null) return null;

        Product p = pendingProduct;
        pendingProduct = null;
        spawnedCount++;
        return p;
    }

    private void HandleSimulationTick(float tick)
    {
        // If not taken - no need to proceed producing
        if (pendingProduct != null) return;

        spawnTimer += tick;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnProduct();
        }
    }

    private void SpawnProduct()
    {
        pendingProduct = new Product(
            id: nextProductId++,
            type: productType,
            createdAt: Clock.Instance.elapsedTime,
            routeConfig: routeConfig
        );
        GameObject prefab = pendingProduct.type == ProductType.Stick ? stickPrefab : conePrefab;
        if (prefab != null)
        {
            pendingProduct.visualObject = Instantiate(prefab);
            pendingProduct.visualTransform = pendingProduct.visualObject.transform;
            if (spawnPoint != null)
                pendingProduct.visualTransform.position = spawnPoint.position;
        }
        Debug.Log($"Spawned: {pendingProduct}");
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
        }
    }
}