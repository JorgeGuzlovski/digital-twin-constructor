using UnityEngine;

public class SphereWorkspace : WorkSpace
{
    [SerializeField] private float radius = 2f;

    public override bool CanReach(Vector3 point) =>
        Vector3.Distance(transform.position, point) <= radius;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}