using UnityEngine;

public static class SimulationRandom
{
    private static System.Random rng = new System.Random(12345);

    public static int Seed { get; private set; } = 12345;

    public static void SetSeed(int seed)
    {
        Seed = seed;
        rng = new System.Random(seed);
    }

    public static float Value => (float)rng.NextDouble();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        SetSeed(12345);
    }
}