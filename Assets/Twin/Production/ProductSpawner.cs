using UnityEngine;

public class ProductSpawner : MonoBehaviour
{
    public ProductType productType = ProductType.Stick;

    [Tooltip("Spawn interval in simulation time seconds")]
    public float spawnInterval = 1.0f;

    public LogicalConveyor connectedConveyor;

    public int spawnedCount = 0;

    private float spawnTimer = 0f;
    private int nextProductId = 1;

    private Product productToSpawn;
    private float EPS = 0.00001f;


    private void Start()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick += HandleSimulationTick;

            productToSpawn = new Product(
                id: nextProductId,
                type: productType
            );
        }
        else
        {
            Debug.LogError("ProductSpawner: Clock.Instance is null");
        }
    }

    private void HandleSimulationTick(float tick)
    {
        if (spawnInterval < EPS) { return; }
        spawnTimer += tick;

        while (spawnTimer >= spawnInterval)
        {
            spawnTimer -= spawnInterval;
            SpawnProduct();
        }
    }

    private void SpawnProduct()
    {
        nextProductId++;
        spawnedCount++;
        productToSpawn.createdAt = Clock.Instance.elapsedTime;
        Debug.Log($"Spawned: {productToSpawn}");
        GiveToConveyor();
        productToSpawn = new Product(
                id: nextProductId,
                type: productType
            );
    }

    private void GiveToConveyor()
    {
        if (connectedConveyor != null)
        {
            connectedConveyor.RecieveProduct(productToSpawn);
        }
        else
        {
            Debug.LogWarning("No connected conveyor to give the product to.");
        }
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
        {
            Clock.Instance.OnSimulationTick -= HandleSimulationTick;
        }
    }
}
