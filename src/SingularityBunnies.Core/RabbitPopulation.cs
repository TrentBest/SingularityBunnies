using System;

namespace SingularityBunnies.Core;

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
    private readonly int _reproductionInterval;
    private readonly int _maximumAgeTicks;
    private long _nextId = 1;
    private long _tick;

    public RabbitPopulation(int capacity, ulong seed, int reproductionIntervalTicks = 0, int maximumAgeTicks = 100_000)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (reproductionIntervalTicks < 0) throw new ArgumentOutOfRangeException(nameof(reproductionIntervalTicks));
        if (maximumAgeTicks <= 0) throw new ArgumentOutOfRangeException(nameof(maximumAgeTicks));

        Capacity = capacity;
        Seed = seed;
        _reproductionInterval = reproductionIntervalTicks;
        _maximumAgeTicks = maximumAgeTicks;
        _ids = new long[capacity];
        _ages = new int[capacity];
        _x = new double[capacity];
        _y = new double[capacity];
        _energy = new float[capacity];
        _birthX = new double[capacity];
        _birthY = new double[capacity];
    }

    public int Capacity { get; }
    public ulong Seed { get; }
    public int Count { get; private set; }
    public long Tick => _tick;

    /// <summary>Adds a rabbit at a position. Returns false when the fixed capacity is full.</summary>
    public bool AddRabbit(double x = 0, double y = 0)
    {
        if (Count == Capacity) return false;
        _ids[Count] = _nextId++;
        _ages[Count] = 0;
        _x[Count] = x;
        _y[Count] = y;
        _energy[Count] = 1f;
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

    private void AdvanceOneTick()
    {
        _tick++;
        int startingCount = Count;
        int write = 0;
        int births = 0;

        for (int i = 0; i < startingCount; i++)
        {
            // Check before incrementing so int.MaxValue age limits cannot overflow.
            if (_ages[i] >= _maximumAgeTicks - 1) continue;
            int age = _ages[i] + 1;
            float energy = _energy[i] - 0.0005f;
            if (energy <= 0f) continue;

            uint random = Mix(Seed, _tick, _ids[i]);
            double angle = (random / (double)uint.MaxValue) * (Math.PI * 2.0);
            _x[i] += Math.Cos(angle) * 0.025;
            _y[i] += Math.Sin(angle) * 0.025;

            _ids[write] = _ids[i];
            _ages[write] = age;
            _x[write] = _x[i];
            _y[write] = _y[i];
            _energy[write] = energy;
            write++;

            if (_reproductionInterval > 0 && age % _reproductionInterval == 0 && energy > 0.5f)
            {
                _birthX[births] = _x[i];
                _birthY[births] = _y[i];
                births++;
            }
        }

        Count = write;
        int actualBirths = Math.Min(births, Capacity - Count);
        for (int i = 0; i < actualBirths; i++)
            AddRabbit(_birthX[i], _birthY[i]);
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
