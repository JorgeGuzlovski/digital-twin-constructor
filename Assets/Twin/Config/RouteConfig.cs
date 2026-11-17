using UnityEngine;
using System.Collections.Generic;

// The class for single production route
[CreateAssetMenu(fileName = "Production route", menuName = "ScriptableObjects/Routes")]
public class RouteConfig : ScriptableObject
{
    public List<OperationType> route = new List<OperationType>();
}
