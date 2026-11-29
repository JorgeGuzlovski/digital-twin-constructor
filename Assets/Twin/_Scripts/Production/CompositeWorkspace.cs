using System.Collections.Generic;
using UnityEngine;

public class CompositeWorkSpace : WorkSpace
{
    [SerializeField] private List<WorkSpace> zones = new List<WorkSpace>();

    public override bool CanReach(Vector3 point)
    {
        foreach (WorkSpace z in zones)
            if (z != null && z.CanReach(point)) return true;
        return false;
    }
}