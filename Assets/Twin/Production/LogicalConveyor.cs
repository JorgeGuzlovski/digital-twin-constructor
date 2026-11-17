using UnityEngine;
using System.Collections.Generic;

public class LogicalConveyor : ProductDepot
{
    public string logicalConveyorName = "LogicalConveyor #1";
    public Queue<Station> stationsConnected = new Queue<Station>();
    public Queue<Product> productsLayed = new Queue<Product>();
    private Product lastDequeuedProduct;

    public override bool HasProduct()
    {
        return productsLayed.Count > 0;
    }

    public override void RecieveProduct(Product product)
    {
        productsLayed.Enqueue(product);

        Debug.Log($"{logicalConveyorName}: Product {product.id} received and added to the queue. Total products in queue: {productsLayed.Count}");
    }

    public override Product GiveProduct()
    {
        if (productsLayed.Count != 0)
        {
            lastDequeuedProduct = productsLayed.Dequeue();
            Debug.Log($"{logicalConveyorName}: Product {lastDequeuedProduct.id} given from the queue. Total products in queue: {productsLayed.Count}");
            return lastDequeuedProduct;
        }
        else
        {
            Debug.LogWarning("Conveyor: No products to give");
            return null;
        }
    }
}
