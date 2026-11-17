using System.Collections.Generic;
using UnityEngine;

public class Conveyor : ProductDepot
{
    public List<LogicalConveyor> logicalConveyors = new List<LogicalConveyor>();
    public string conveyorName = "Conveyor #1";
    public float speed = 1.0f;

    public override bool HasProduct()
    {
        foreach (LogicalConveyor logicalConveyor in logicalConveyors)
        {
            if (logicalConveyor.HasProduct()) { return true; }
        }
        return false;
    }

    public override void RecieveProduct(Product product)
    {
        ProductDepot nextDepot = product.GetNextDepot();

        LogicalConveyor targetLogical = logicalConveyors.Find(lc => lc == nextDepot);

        if (targetLogical != null)
        {
            targetLogical.RecieveProduct(product);
        }
        else
        {
            Debug.LogError($"Conveyor: Next depot {nextDepot} not found in logical conveyors");
        }
    }

    public override Product GiveProduct()
    {
        if (logicalConveyors.Count > 0)
        {
            return logicalConveyors[logicalConveyors.Count - 1].GiveProduct();
        }
        Debug.LogWarning($"{conveyorName}: No logical conveyors");
        return null;
    }
}
