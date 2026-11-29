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
        var fed = new HashSet<Conveyor>();
        foreach (Station st in stations)
        {
            IReadOnlyList<StationOutput> d = st.Dispatch;

            if (d.Count == 0)
            {
                Debug.LogError($"Wiring: station '{st.StationName}' has empty dispatch — products will deadlock in Ready");
                continue;
            }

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
                    Debug.LogError($"Wiring: station '{st.StationName}' dispatch[{i}] '{o.label}' target is neither Conveyor nor IProductSink");

                if (o.filter == ProductFilter.Any && i != d.Count - 1)
                    Debug.LogError($"Wiring: station '{st.StationName}' dispatch[{i}] filter = Any is not last — все записи после него мертвы");
                bool catchAll = o.filter == ProductFilter.Any
                                    && o.requiredKind == null
                                    && o.requiredNextOperation == null;

                if (catchAll && i != d.Count - 1)
                    Debug.LogError($"Wiring: station '{st.StationName}' dispatch[{i}] — безусловный Any стоит не последним");
            }

            StationOutput last = d[d.Count - 1];
            bool lastIsCatchAll = last != null && last.filter == ProductFilter.Any
                                  && last.requiredKind == null && last.requiredNextOperation == null;
            if (!lastIsCatchAll)
                Debug.LogError($"Wiring: station '{st.StationName}' dispatch must end with unconditional Any");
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
    }
}