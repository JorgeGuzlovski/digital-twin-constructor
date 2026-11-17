using UnityEngine;

/// <summary>
/// Interfaces to simulate
/// all the different types 
/// of depots - sender and reciever
/// </summary>

public interface IProductSource
{
    bool HasProduct { get; }
    Product Peek();
    Product Take();
}

public interface IProductSink
{
    bool CanAccept { get; }
    void Accept(Product product);
}
