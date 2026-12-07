using System.Collections.Generic;
using UnityEngine;

public static class WiringValidator
{
    public static void Validate()
    {
        Station[] stations = Object.FindObjectsByType<Station>(FindObjectsSortMode.None);
        Conveyor[] conveyors = Object.FindObjectsByType<Conveyor>(FindObjectsSortMode.None);
        Collector[] collectors = Object.FindObjectsByType<Collector>(FindObjectsSortMode.None);

        // 1. Конвейеры не тянут станции: станции пушат сами
        foreach (Conveyor cv in conveyors)
            foreach (ConveyorInput inp in cv.Inputs)
                if (inp != null && inp.source is Station st)
                    Debug.LogError(
                        $"Wiring: '{cv.ConveyorName}' pulls station '{st.StationName}' via inputs. " +
                        $"Stations push via dispatch — remove this input.");

        // 2. Dispatch: валидные цели и исчерпываемость
        var sceneKinds = new HashSet<ProductKind>();
        foreach (ProductSpawner sp in Object.FindObjectsByType<ProductSpawner>(FindObjectsSortMode.None))
            if (sp != null && sp.Kind != null) sceneKinds.Add(sp.Kind);

        var fed = new HashSet<Conveyor>();

        foreach (Station st in stations)
        {
            IReadOnlyList<StationOutput> d = st.Dispatch;

            if (d.Count == 0)
            {
                Debug.LogError($"Wiring: station '{st.StationName}' has empty dispatch");
                continue;
            }

            var signatures = new HashSet<string>();
            var coveredKinds = new HashSet<ProductKind>();
            bool hasUnconditional = false;

            for (int i = 0; i < d.Count; i++)
            {
                StationOutput o = d[i];
                if (o == null || o.target == null)
                {
                    Debug.LogError($"Wiring: station '{st.StationName}' dispatch[{i}] is empty");
                    continue;
                }

                if (o.target is Conveyor cv2) fed.Add(cv2);
                else if (!(o.target is IProductSink))
                    Debug.LogError($"Wiring: station '{st.StationName}' dispatch[{i}] target is neither Conveyor nor IProductSink");

                if (o.requiredKind != null) coveredKinds.Add(o.requiredKind);

                // Catch-all = запись БЕЗ каких-либо уточнений. Только она глотает всё.
                bool unconditional = o.filter == ProductFilter.Any
                                     && o.requiredKind == null
                                     && o.requiredNextOperation == null;

                if (unconditional)
                {
                    hasUnconditional = true;
                    if (i != d.Count - 1)
                        Debug.LogError($"Wiring: station '{st.StationName}' dispatch[{i}] — безусловный Any глотает всё, записи после него мертвы");
                }

                string sig = $"{o.filter}|{(o.requiredKind != null ? o.requiredKind.name : "-")}|{(o.requiredNextOperation != null ? o.requiredNextOperation.name : "-")}";
                if (!signatures.Add(sig))
                    Debug.LogWarning($"Wiring: station '{st.StationName}' dispatch[{i}] дублирует условие ранней записи — никогда не сработает");
            }

            // Полнота: либо безусловный Any, либо покрыты все виды сцены
            bool kindExhaustive = sceneKinds.Count > 0 && sceneKinds.IsSubsetOf(coveredKinds);

            if (!hasUnconditional && !kindExhaustive)
                Debug.LogWarning($"Wiring: station '{st.StationName}' dispatch не покрывает все виды и не имеет безусловного Any — " +
                                 $"непокрытый продукт зависнет в Ready (рантайм сообщит)");
        }

        // 3. Сироты: конвейер, в который никто не пушит и из которого никто не тянет
        var drained = new HashSet<Conveyor>();
        foreach (Collector c in collectors)
        {
            LogicalConveyor seg = c.Source as LogicalConveyor;
            if (seg != null && seg.Master != null) drained.Add(seg.Master);
        }

        foreach (Conveyor cv in conveyors)
            if (cv.Inputs.Count == 0 && !fed.Contains(cv) && !drained.Contains(cv))
                Debug.LogWarning($"Wiring: '{cv.ConveyorName}' is orphaned: no inputs, no station dispatch into it, no collector draining it");
        // 4. Конвейеры не должны обслуживать одну и ту же операцию на разных сегментах
        foreach (Conveyor cv in conveyors)
        {
            var seen = new Dictionary<OperationKind, LogicalConveyor>();
            foreach (LogicalConveyor seg in cv.Segments)
            {
                if (seg == null) continue;
                foreach (OperationKind op in seg.ServedOperations)
                {
                    if (op == null) continue;
                    if (seen.TryGetValue(op, out LogicalConveyor prev))
                        Debug.LogError($"Wiring: '{cv.ConveyorName}' operation '{op.DisplayName}' served by BOTH " +
                                       $"'{prev.LogicalConveyorName}' and '{seg.LogicalConveyorName}' — ambiguous routing");
                    else seen[op] = seg;
                }
            }
        }
        var allSegments = new List<LogicalConveyor>();
        foreach (Conveyor cv in conveyors)
            foreach (LogicalConveyor seg in cv.Segments)
                if (seg != null) allSegments.Add(seg);

        foreach (Conveyor cv in conveyors)
        {
            var inList = new HashSet<LogicalConveyor>(cv.Segments);
            foreach (LogicalConveyor seg in cv.Segments)
            {
                if (seg == null || seg.NextSegment == null) continue;

                if (!inList.Contains(seg.NextSegment))
                    Debug.LogError($"Wiring: '{cv.ConveyorName}': segment '{seg.LogicalConveyorName}' nextSegment is not in the same conveyor");

                if ((seg.GetEndPoint() - seg.NextSegment.GetEntryPoint()).sqrMagnitude > 0.01f)
                    Debug.LogWarning($"Wiring: '{seg.LogicalConveyorName}' → '{seg.NextSegment.LogicalConveyorName}' not contiguous (gap between end and next start)");
            }
        }

        // Циклы в каскаде
        foreach (LogicalConveyor seg in allSegments)
        {
            var seen = new HashSet<LogicalConveyor>();
            LogicalConveyor cur = seg;
            while (cur != null && seen.Add(cur)) cur = cur.NextSegment;
            if (cur != null)
                Debug.LogError($"Wiring: cascade cycle detected at '{cur.LogicalConveyorName}'");
        }
    }
}