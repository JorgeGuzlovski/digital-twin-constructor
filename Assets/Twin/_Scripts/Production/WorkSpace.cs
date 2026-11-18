using UnityEngine;

public abstract class WorkSpace : MonoBehaviour
{
    public abstract bool CanReach(Vector3 point);

    public bool CanReach(Product product)
    {
        if (product == null || product.visualTransform == null)
            return true;
        return CanReach(product.visualTransform.position);
    }
}