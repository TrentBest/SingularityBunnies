using System;

namespace SingularityBunnies.Core;

/// <summary>Validated, reproducible configuration for one population simulation.</summary>
public sealed class PopulationScenario
{
    public PopulationScenario(
        int capacity,
        ulong seed,
        int reproductionIntervalTicks = 0,
        int maximumAgeTicks = 100_000,
        float initialEnergy = 1f,
        float energyDrainPerTick = 0.0005f,
        float minimumReproductionEnergy = 0.5f,
        double movementDistancePerTick = 0.025)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (reproductionIntervalTicks < 0) throw new ArgumentOutOfRangeException(nameof(reproductionIntervalTicks));
        if (maximumAgeTicks <= 0) throw new ArgumentOutOfRangeException(nameof(maximumAgeTicks));
        if (!float.IsFinite(initialEnergy) || initialEnergy <= 0f)
            throw new ArgumentOutOfRangeException(nameof(initialEnergy));
        if (!float.IsFinite(energyDrainPerTick) || energyDrainPerTick < 0f)
            throw new ArgumentOutOfRangeException(nameof(energyDrainPerTick));
        if (!float.IsFinite(minimumReproductionEnergy) || minimumReproductionEnergy < 0f || minimumReproductionEnergy > initialEnergy)
            throw new ArgumentOutOfRangeException(nameof(minimumReproductionEnergy));
        if (!double.IsFinite(movementDistancePerTick) || movementDistancePerTick < 0d)
            throw new ArgumentOutOfRangeException(nameof(movementDistancePerTick));

        Capacity = capacity;
        Seed = seed;
        ReproductionIntervalTicks = reproductionIntervalTicks;
        MaximumAgeTicks = maximumAgeTicks;
        InitialEnergy = initialEnergy;
        EnergyDrainPerTick = energyDrainPerTick;
        MinimumReproductionEnergy = minimumReproductionEnergy;
        MovementDistancePerTick = movementDistancePerTick;
    }

    public int Capacity { get; }
    public ulong Seed { get; }
    public int ReproductionIntervalTicks { get; }
    public int MaximumAgeTicks { get; }
    public float InitialEnergy { get; }
    public float EnergyDrainPerTick { get; }
    public float MinimumReproductionEnergy { get; }
    public double MovementDistancePerTick { get; }
}

/// <summary>Aggregate population telemetry captured at one simulation tick.</summary>
public readonly record struct PopulationStatistics(
    long Tick,
    int Count,
    int Capacity,
    long TotalBirths,
    long AgeDeaths,
    long EnergyDeaths,
    double MeanAgeTicks,
    double MeanEnergy,
    float MinimumEnergy,
    float MaximumEnergy)
{
    public long TotalDeaths => AgeDeaths + EnergyDeaths;
}

/// <summary>A compact, deterministic, fixed-capacity rabbit population simulation.</summary>
/// <remarks>
/// The hot path stores rabbit state in parallel arrays and performs no per-rabbit object allocation.
/// Observation APIs intentionally allocate snapshots outside the simulation update path.
/// </remarks>
public sealed class RabbitPopulation
{
    private readonly long[] _ids;
    private readonly int[] _ages;
    private readonly double[] _x;
    private readonly double[] _y;
    private readonly float[] _energy;
    private readonly double[] _birthX;
    private readonly double[] _birthY;
    private long _nextId = 1;
    private long _tick;
    private long _totalBirths;
    private long _ageDeaths;
    private long _energyDeaths;

    public RabbitPopulation(int capacity, ulong seed, int reproductionIntervalTicks = 0, int maximumAgeTicks = 100_000)
        : this(new PopulationScenario(capacity, seed, reproductionIntervalTicks, maximumAgeTicks))
    {
    }

    public RabbitPopulation(PopulationScenario scenario)
    {
        Scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
        _ids = new long[scenario.Capacity];
        _ages = new int[scenario.Capacity];
        _x = new double[scenario.Capacity];
        _y = new double[scenario.Capacity];
        _energy = new float[scenario.Capacity];
        _birthX = new double[scenario.Capacity];
        _birthY = new double[scenario.Capacity];
    }

    public PopulationScenario Scenario { get; }
    public int Capacity => Scenario.Capacity;
    public ulong Seed => Scenario.Seed;
    public int Count { get; private set; }
    public long Tick => _tick;

    /// <summary>Adds a rabbit at a position. Returns false when the fixed capacity is full.</summary>
    public bool AddRabbit(double x = 0, double y = 0)
    {
        if (!double.IsFinite(x)) throw new ArgumentOutOfRangeException(nameof(x));
        if (!double.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(y));
        if (Count == Capacity) return false;
        _ids[Count] = _nextId++;
        _ages[Count] = 0;
        _x[Count] = x;
        _y[Count] = y;
        _energy[Count] = Scenario.InitialEnergy;
        Count++;
        return true;
    }

    /// <summary>Advances the simulation by a non-negative number of fixed ticks.</summary>
    public void Advance(int ticks = 1)
    {
        if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));
        for (int i = 0; i < ticks; i++) AdvanceOneTick();
    }

    /// <summary>Copies the current population into an observation snapshot.</summary>
    public RabbitSnapshot[] CaptureSnapshot()
    {
        var snapshot = new RabbitSnapshot[Count];
        for (int i = 0; i < Count; i++)
            snapshot[i] = new RabbitSnapshot(_ids[i], _ages[i], _x[i], _y[i], _energy[i]);
        return snapshot;
    }

    /// <summary>Computes aggregate telemetry without allocating a per-rabbit object graph.</summary>
    public PopulationStatistics CaptureStatistics()
    {
        if (Count == 0)
            return new PopulationStatistics(_tick, 0, Capacity, _totalBirths, _ageDeaths, _energyDeaths, 0d, 0d, 0f, 0f);

        long totalAge = 0;
        double totalEnergy = 0d;
        float minimumEnergy = float.MaxValue;
        float maximumEnergy = float.MinValue;
        for (int i = 0; i < Count; i++)
        {
            totalAge += _ages[i];
            totalEnergy += _energy[i];
            minimumEnergy = Math.Min(minimumEnergy, _energy[i]);
            maximumEnergy = Math.Max(maximumEnergy, _energy[i]);
        }

        return new PopulationStatistics(
            _tick, Count, Capacity, _totalBirths, _ageDeaths, _energyDeaths,
            totalAge / (double)Count, totalEnergy / Count, minimumEnergy, maximumEnergy);
    }

    private void AdvanceOneTick()
    {
        _tick++;
        int startingCount = Count;
        int write = 0;
        int births = 0;

        for (int i = 0; i < startingCount; i++)
        {
            if (_ages[i] >= Scenario.MaximumAgeTicks - 1)
            {
                _ageDeaths++;
                continue;
            }

            int age = _ages[i] + 1;
            float energy = _energy[i] - Scenario.EnergyDrainPerTick;
            if (energy <= 0f)
            {
                _energyDeaths++;
                continue;
            }

            uint random = Mix(Seed, _tick, _ids[i]);
            double angle = (random / (double)uint.MaxValue) * (Math.PI * 2.0);
            _x[i] += Math.Cos(angle) * Scenario.MovementDistancePerTick;
            _y[i] += Math.Sin(angle) * Scenario.MovementDistancePerTick;

            _ids[write] = _ids[i];
            _ages[write] = age;
            _x[write] = _x[i];
            _y[write] = _y[i];
            _energy[write] = energy;
            write++;

            if (Scenario.ReproductionIntervalTicks > 0 &&
                age % Scenario.ReproductionIntervalTicks == 0 &&
                energy >= Scenario.MinimumReproductionEnergy)
            {
                _birthX[births] = _x[i];
                _birthY[births] = _y[i];
                births++;
            }
        }

        Count = write;
        int actualBirths = Math.Min(births, Capacity - Count);
        for (int i = 0; i < actualBirths; i++)
        {
            AddRabbit(_birthX[i], _birthY[i]);
            _totalBirths++;
        }
    }

    private static uint Mix(ulong seed, long tick, long id)
    {
        unchecked
        {
            ulong value = seed ^ ((ulong)tick * 0x9E3779B97F4A7C15UL) ^ ((ulong)id * 0xBF58476D1CE4E5B9UL);
            value ^= value >> 30;
            value *= 0xBF58476D1CE4E5B9UL;
            value ^= value >> 27;
            value *= 0x94D049BB133111EBUL;
            value ^= value >> 31;
            return (uint)(value ^ (value >> 32));
        }
    }
}

/// <summary>Immutable observation of one rabbit at a particular simulation tick.</summary>
public readonly record struct RabbitSnapshot(long Id, int AgeTicks, double X, double Y, float Energy);
