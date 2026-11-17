using UnityEngine;
using SKUnityToolkit.SerializableDictionary;

// Current class handles reciepts
// For all the products
// Matching the product types
public class GlobalRoutesConfig : MonoBehaviour
{
    public SerializableDictionary<ProductType, RouteConfig> GlobalRoutes = 
        new SerializableDictionary<ProductType, RouteConfig>();

    public static GlobalRoutesConfig Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public RouteConfig GetRoute(ProductType type)
    {
        if (GlobalRoutes != null && GlobalRoutes.ContainsKey(type) && GlobalRoutes[type] != null)
            return GlobalRoutes[type];

        Debug.LogError($"GlobalRoutesConfig: route for {type} is not assigned");
        return null;
    }
}
