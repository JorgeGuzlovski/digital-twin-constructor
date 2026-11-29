using System.Collections.Generic;
using UnityEngine;

public class SimulationMetrics : MonoBehaviour
{
    [Header("Источники данных (кнопка Auto-fill в инспекторе)")]
    [SerializeField] private List<ProductSpawner> spawners = new List<ProductSpawner>();
    [SerializeField] private List<Conveyor> conveyors = new List<Conveyor>();
    [SerializeField] private List<Station> stations = new List<Station>();
    [SerializeField] private List<Collector> collectors = new List<Collector>();
    [SerializeField] private float sampleInterval = 0.5f;
    [SerializeField] private float throughputWindow = 5f;

    private struct SamplePoint { public float t; public int count; }
    private readonly Queue<SamplePoint> throughputSamples = new Queue<SamplePoint>();
    public bool Sampled { get; private set; }
    public int Released { get; private set; }
    public int GoodCount { get; private set; }
    public int RejectCount { get; private set; }
    public int Collected => GoodCount + RejectCount;
    public int InSegments { get; private set; }
    public int InStations { get; private set; }
    public int Pending { get; private set; }

    public int Wip => InSegments + InStations;
    public int BalanceDelta => Released - (GoodCount + RejectCount + Wip);
    public bool BalanceOk => BalanceDelta == 0;

    public float ThroughputPerMinute { get; private set; }
    public float AvgCycleTime { get; private set; }
    public float LastCycleTime { get; private set; }

    private readonly Dictionary<Station, float> idleTime = new Dictionary<Station, float>();
    private readonly Dictionary<Station, float> workTime = new Dictionary<Station, float>();
    private readonly Dictionary<Station, float> blockTime = new Dictionary<Station, float>();

    public IReadOnlyDictionary<Station, float> IdleTime => idleTime;
    public IReadOnlyDictionary<Station, float> WorkTime => workTime;
    public IReadOnlyDictionary<Station, float> BlockTime => blockTime;

    private float sampleTimer;
    private double cycleSum;
    private int cycleCount;
    private bool balanceWarned;

    private void Start()
    {
        EnsureStationEntries();

        foreach (Collector c in collectors)
            if (c != null) c.OnProductionCollected += HandleCollected;

        if (Clock.Instance == null)
        {
            Debug.LogError("SimulationMetrics: Clock.Instance is null");
            return;
        }
        Clock.Instance.OnSimulationTick += HandleTick;

        if (spawners.Count == 0 && conveyors.Count == 0 && stations.Count == 0 && collectors.Count == 0)
            Debug.LogError("SimulationMetrics: все списки пусты — нажми Auto-fill в инспекторе");
    }

    private void OnDestroy()
    {
        foreach (Collector c in collectors)
            if (c != null) c.OnProductionCollected -= HandleCollected;

        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleTick;
    }

    private void EnsureStationEntries()
    {
        foreach (Station s in stations)
        {
            if (s == null) continue;
            if (!idleTime.ContainsKey(s)) idleTime[s] = 0f;
            if (!workTime.ContainsKey(s)) workTime[s] = 0f;
            if (!blockTime.ContainsKey(s)) blockTime[s] = 0f;
        }
    }

    private void HandleCollected(Product p)
    {
        if (p == null) return;
        float ct = p.finishedAt - p.createdAt;
        if (ct < 0f) return;

        LastCycleTime = ct;
        cycleSum += ct;
        cycleCount++;
        AvgCycleTime = (float)(cycleSum / cycleCount);
    }

    private void HandleTick(float dt)
    {
        foreach (Station s in stations)
        {
            if (s == null) continue;
            EnsureStationEntries();
            switch (s.Condition)
            {
                case StationCondition.Idle: idleTime[s] += dt; break;
                case StationCondition.Processing: workTime[s] += dt; break;
                case StationCondition.Ready: blockTime[s] += dt; break;
            }
        }

        sampleTimer += dt;
        if (sampleTimer < sampleInterval) return;
        sampleTimer = 0f;
        Sample();
    }

    private void Sample()
    {
        Released = 0;
        foreach (ProductSpawner s in spawners) if (s != null) Released += s.spawnedCount;

        GoodCount = 0;
        RejectCount = 0;
        foreach (Collector c in collectors)
        {
            if (c == null) continue;
            GoodCount += c.passedCount;
            RejectCount += c.failedCount;
        }

        InSegments = 0;
        foreach (Conveyor cv in conveyors)
        {
            if (cv == null) continue;
            foreach (LogicalConveyor seg in cv.Segments)
                if (seg != null) InSegments += seg.Count;
        }

        InStations = 0;
        foreach (Station s in stations) if (s != null && s.HoldsProduct) InStations++;

        Pending = 0;
        foreach (ProductSpawner s in spawners) if (s != null && s.HasProduct) Pending++;

        float now = Clock.Instance != null ? Clock.Instance.elapsedTime : 0f;
        throughputSamples.Enqueue(new SamplePoint { t = now, count = Collected });
        while (throughputSamples.Count > 1 && now - throughputSamples.Peek().t > throughputWindow)
            throughputSamples.Dequeue();

        SamplePoint first = throughputSamples.Peek();
        float span = now - first.t;
        ThroughputPerMinute = span > 0.0001f ? (Collected - first.count) / span * 60f : 0f;
        Sampled = true;

        if (!BalanceOk && !balanceWarned)
        {
            balanceWarned = true;
            Debug.LogError($"Balance broken: released={Released}, collected={Collected}, WIP={Wip}, delta={BalanceDelta}");
        }
        else if (BalanceOk) balanceWarned = false;
    }

    public float Utilization(Station s)
    {
        if (s == null) return 0f;
        float total = idleTime[s] + workTime[s] + blockTime[s];
        return total > 0f ? workTime[s] / total : 0f;
    }

    public void AutoFillFromScene()
    {
        spawners = new List<ProductSpawner>(Object.FindObjectsByType<ProductSpawner>(FindObjectsSortMode.None));
        conveyors = new List<Conveyor>(Object.FindObjectsByType<Conveyor>(FindObjectsSortMode.None));
        stations = new List<Station>(Object.FindObjectsByType<Station>(FindObjectsSortMode.None));
        collectors = new List<Collector>(Object.FindObjectsByType<Collector>(FindObjectsSortMode.None));
    }

    public void ClearRefs()
    {
        spawners.Clear();
        conveyors.Clear();
        stations.Clear();
        collectors.Clear();
    }
}