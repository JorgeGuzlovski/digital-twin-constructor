using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ConveyorInput
{
    public string label;
    public MonoBehaviour source;
}

public class Conveyor : MonoBehaviour, ISimTickable
{
    [SerializeField] private string conveyorName = "Conveyor";
    [SerializeField] private float speed = 1f;
    [SerializeField] public List<LogicalConveyor> logicalConveyors = new List<LogicalConveyor>();
    [SerializeField] private List<ConveyorInput> inputs = new List<ConveyorInput>();
    [SerializeField] private LogicalConveyor outputSegment;
    [SerializeField] private BeltMode beltMode = BeltMode.SingleDrive;
    [SerializeField] private float overloadWarnAfter = 3f;
    [SerializeField] private bool useOutputAsFallback = false;

    private readonly List<IProductSource> resolved = new List<IProductSource>();
    private bool warnedNoOutput;

    private float lastTick;
    private float blockedTime;
    private bool overloadWarned;


    public enum BeltMode { SingleDrive, Accumulating }
    public string ConveyorName => conveyorName;
    public float Speed => speed;
    public IReadOnlyList<LogicalConveyor> Segments => logicalConveyors;
    public IReadOnlyList<ConveyorInput> Inputs => inputs;
    public LogicalConveyor OutputSegment => outputSegment;
    public bool IsBeltStopped { get; private set; }
    public float BlockedTime => blockedTime;

    private void Awake()
    {
        resolved.Clear();
        for (int i = 0; i < inputs.Count; i++)
        {
            IProductSource src = inputs[i].source as IProductSource;
            if (inputs[i].source != null && src == null)
                Debug.LogError($"{conveyorName}: input[{i}] source does not implement IProductSource");
            resolved.Add(src);
        }

        for (int i = 0; i < logicalConveyors.Count; i++)
        {
            if (logicalConveyors[i] == null)
            {
                Debug.LogError($"{conveyorName}: segment[{i}] is null");
                continue;
            }
            logicalConveyors[i].SetConveyor(this);
        }

        ValidateRouting();
    }

    private void Start()
    {
        if (Clock.Instance == null)
        {
            Debug.LogError($"{conveyorName}: Clock.Instance is null");
            return;
        }

        if (outputSegment != null && !logicalConveyors.Contains(outputSegment))
            Debug.LogWarning($"{conveyorName}: outputSegment is not in logicalConveyors list");
    }

    private void ValidateRouting()
    {
        var seen = new Dictionary<OperationKind, LogicalConveyor>();

        foreach (LogicalConveyor seg in logicalConveyors)
        {
            if (seg == null) continue;

            foreach (OperationKind op in seg.ServedOperationsPublic)
            {
                if (op == null) continue;

                if (seen.ContainsKey(op))
                {
                    Debug.LogError(
                        $"{conveyorName}: operation '{op.DisplayName}' is served by BOTH " +
                        $"'{seen[op].LogicalConveyorName}' and '{seg.LogicalConveyorName}'. " +
                        $"Routing is ambiguous — products will silently misroute when one segment fills up.");
                }
                else
                {
                    seen[op] = seg;
                }
            }
        }
    }

    public void SimTick(float tick)
    {
        lastTick = tick;

        for (int i = 0; i < resolved.Count; i++)
        {
            IProductSource src = resolved[i];
            if (src == null || !src.HasProduct) continue;

            Product p = src.Peek();
            if (p == null) continue;

            LogicalConveyor target = null;

            if (p.IsRouteComplete)
            {
                target = outputSegment;
                if (target == null && !warnedNoOutput)
                {
                    warnedNoOutput = true;
                    Debug.LogWarning($"{conveyorName}: product {p.id} is route-complete but outputSegment is not set");
                }
            }
            else
            {
                foreach (LogicalConveyor seg in logicalConveyors)
                {
                    if (seg != null && seg.Serves(p) && seg.CanAccept)
                    {
                        target = seg;
                        break;
                    }
                }
            }

            if (target == null || !target.CanAccept) continue;

            p = src.Take();
            if (p == null) continue;
            target.Accept(p);
        }

        UpdateBeltDrive();
        for (int i = logicalConveyors.Count - 1; i >= 0; i--)
        {
            LogicalConveyor seg = logicalConveyors[i];
            if (seg != null) seg.TryCascade();
        }
        foreach (LogicalConveyor seg in logicalConveyors)
            if (seg != null) seg.MoveProducts(tick);
    }

    private void UpdateBeltDrive()
    {
        bool anyBlocked = false;

        foreach (LogicalConveyor seg in logicalConveyors)
        {
            if (seg == null) continue;
            bool blocked = seg.HeadAtDischarge;
            if (blocked) anyBlocked = true;

            // Accumulating: каждая зона со своей муфтой
            if (beltMode == BeltMode.Accumulating)
                seg.Running = !blocked;
        }

        // SingleDrive: один мотор на весь ремень
        if (beltMode == BeltMode.SingleDrive)
        {
            IsBeltStopped = anyBlocked;
            foreach (LogicalConveyor seg in logicalConveyors)
                if (seg != null) seg.Running = !anyBlocked;
        }
        else
        {
            IsBeltStopped = false;
        }

        if (anyBlocked)
        {
            blockedTime += lastTick;
            if (blockedTime >= overloadWarnAfter && !overloadWarned)
            {
                overloadWarned = true;
                Debug.LogWarning(
                    $"{conveyorName}: belt blocked for {blockedTime:F1}s — downstream cannot keep up with inflow. " +
                    $"Queue: {TotalQueued()}. Check station processing time vs spawn interval.");
            }
        }
        else
        {
            blockedTime = 0f;
            overloadWarned = false;
        }
    }

    public LogicalConveyor ResolveTarget(Product p)
    {
        if (p == null) return null;

        if (p.IsRouteComplete) return outputSegment;

        foreach (LogicalConveyor seg in logicalConveyors)
            if (seg != null && seg.Serves(p) && seg.CanAccept) return seg;

        return useOutputAsFallback ? outputSegment : null;
    }

    public bool Intake(Product p)
    {
        LogicalConveyor target = ResolveTarget(p);
        if (target == null || !target.CanAccept) return false;
        target.Accept(p);
        return true;
    }

    private int TotalQueued()
    {
        int n = 0;
        foreach (LogicalConveyor seg in logicalConveyors)
            if (seg != null) n += seg.Count;
        return n;
    }
}