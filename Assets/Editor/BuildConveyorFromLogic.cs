using UnityEditor;
using UnityEngine;

public class BuildConveyorFromLogic : Editor
{
    [MenuItem("Tools/Собрать конвейеры")]
    public static void CollectFromMenu()
    {
        Conveyor conveyor = Selection.activeGameObject?.GetComponent<Conveyor>();
        if (conveyor != null)
        {
            conveyor.logicalConveyors.Clear();

            // Ищем все LogicalConveyor среди дочерних объектов
            LogicalConveyor[] children = conveyor.GetComponentsInChildren<LogicalConveyor>();

            foreach (var lc in children)
            {
                conveyor.logicalConveyors.Add(lc);
            }

            EditorUtility.SetDirty(conveyor);  // помечаем объект как изменённый
            Debug.Log($"Собрано {children.Length} логических конвейеров");
        }
    }
}
