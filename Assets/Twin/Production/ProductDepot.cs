using UnityEngine;

public abstract class ProductDepot : MonoBehaviour
{
    protected string depotName = "Product Depot";

    public abstract bool HasProduct();
    public abstract void RecieveProduct(Product product);
    public abstract Product GiveProduct();
}
