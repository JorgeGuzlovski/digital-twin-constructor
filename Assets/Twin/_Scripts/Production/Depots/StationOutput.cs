using UnityEngine;

[System.Serializable]
public class StationOutput
{
    public string label;
    public MonoBehaviour target;
    public ProductFilter filter = ProductFilter.Any;

    [Header("Доп. фильтры (null = не проверять)")]
    public ProductKind requiredKind;
    public OperationKind requiredNextOperation;
}