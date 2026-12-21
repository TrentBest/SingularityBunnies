using System;
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_API.IntegerBacked;

namespace SingularityBunnies.Core;

/// <summary>Snapshot projection of the rabbit's authoritative integer-backed FSM_API behavior state.</summary>
public enum RabbitBehavior : byte
{
    Wandering = 0,
    Resting = 1
}

/// <summary>Validated, reproducible configuration for one population simulation.</summary>
public sealed class PopulationScenario
{
    private const int MaximumBehaviorProcessGroupCount = 65536;
    public PopulationScenario(
        int capacity,
        ulong seed,
        int reproductionIntervalTicks = 0,
        int maximumAgeTicks = int.MaxValue,
        float initialEnergy = 1f,
        float energyDrainPerTick = 0.0005f,
        float? minimumReproductionEnergy = null,
        double movementDistancePerTick = 0.025,
        float? restThreshold = null,
        float? resumeEnergy = null,
        float restRecoveryPerTick = 0.002f,
        int minimumWanderLegTicks = 72,
        int maximumWanderLegTicks = 180,
        double maximumTurnRadiansPerTick = 0.055,
        int behaviorProcessGroupCount = 1,
        int behaviorProcessRate = -1)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (reproductionIntervalTicks < 0) throw new ArgumentOutOfRangeException(nameof(reproductionIntervalTicks));
        if (maximumAgeTicks <= 0) throw new ArgumentOutOfRangeException(nameof(maximumAgeTicks));
        if (!float.IsFinite(initialEnergy) || initialEnergy <= 0f)
            throw new ArgumentOutOfRangeException(nameof(initialEnergy));
        if (!float.IsFinite(energyDrainPerTick) || energyDrainPerTick < 0f)
            throw new ArgumentOutOfRangeException(nameof(energyDrainPerTick));
        float resolvedMinimumReproductionEnergy = minimumReproductionEnergy ?? (initialEnergy * 0.5f);
        if (!float.IsFinite(resolvedMinimumReproductionEnergy) || resolvedMinimumReproductionEnergy < 0f || resolvedMinimumReproductionEnergy > initialEnergy)
            throw new ArgumentOutOfRangeException(nameof(minimumReproductionEnergy));
        if (!double.IsFinite(movementDistancePerTick) || movementDistancePerTick < 0d)
            throw new ArgumentOutOfRangeException(nameof(movementDistancePerTick));
        float resolvedRestThreshold = restThreshold ?? (initialEnergy * 0.2f);
        float resolvedResumeEnergy = resumeEnergy ?? (initialEnergy * 0.6f);
        if (!float.IsFinite(resolvedRestThreshold) || resolvedRestThreshold < 0f || resolvedRestThreshold >= initialEnergy)
            throw new ArgumentOutOfRangeException(nameof(restThreshold));
        if (!float.IsFinite(resolvedResumeEnergy) || resolvedResumeEnergy <= resolvedRestThreshold || resolvedResumeEnergy > initialEnergy)
            throw new ArgumentOutOfRangeException(nameof(resumeEnergy));
        if (!float.IsFinite(restRecoveryPerTick) || restRecoveryPerTick < 0f)
            throw new ArgumentOutOfRangeException(nameof(restRecoveryPerTick));
        if (minimumWanderLegTicks <= 0) throw new ArgumentOutOfRangeException(nameof(minimumWanderLegTicks));
        if (maximumWanderLegTicks < minimumWanderLegTicks) throw new ArgumentOutOfRangeException(nameof(maximumWanderLegTicks));
        if (!double.IsFinite(maximumTurnRadiansPerTick) || maximumTurnRadiansPerTick <= 0d || maximumTurnRadiansPerTick > Math.PI)
            throw new ArgumentOutOfRangeException(nameof(maximumTurnRadiansPerTick));
        if (behaviorProcessGroupCount <= 0 || behaviorProcessGroupCount > MaximumBehaviorProcessGroupCount)
            throw new ArgumentOutOfRangeException(nameof(behaviorProcessGroupCount));
        if (behaviorProcessRate < -1 || behaviorProcessRate == 0)
            throw new ArgumentOutOfRangeException(nameof(behaviorProcessRate), "Use -1 for every group update or a positive N for every Nth group update.");

        Capacity = capacity;
        Seed = seed;
        ReproductionIntervalTicks = reproductionIntervalTicks;
        MaximumAgeTicks = maximumAgeTicks;
        InitialEnergy = initialEnergy;
        EnergyDrainPerTick = energyDrainPerTick;
        MinimumReproductionEnergy = resolvedMinimumReproductionEnergy;
        MovementDistancePerTick = movementDistancePerTick;
        RestThreshold = resolvedRestThreshold;
        ResumeEnergy = resolvedResumeEnergy;
        RestRecoveryPerTick = restRecoveryPerTick;
        MinimumWanderLegTicks = minimumWanderLegTicks;
        MaximumWanderLegTicks = maximumWanderLegTicks;
        MaximumTurnRadiansPerTick = maximumTurnRadiansPerTick;
        BehaviorProcessGroupCount = behaviorProcessGroupCount;
        BehaviorProcessRate = behaviorProcessRate;
    }

    public int Capacity { get; }
    public ulong Seed { get; }
    public int ReproductionIntervalTicks { get; }
    public int MaximumAgeTicks { get; }
    public float InitialEnergy { get; }
    public float EnergyDrainPerTick { get; }
    public float MinimumReproductionEnergy { get; }
    public double MovementDistancePerTick { get; }
    public float RestThreshold { get; }
    public float ResumeEnergy { get; }
    public float RestRecoveryPerTick { get; }
    public int MinimumWanderLegTicks { get; }
    public int MaximumWanderLegTicks { get; }
    public double MaximumTurnRadiansPerTick { get; }
    /// <summary>Number of stable rabbit cohorts distributed across FSM_API processing groups (1–65,536).</summary>
    public int BehaviorProcessGroupCount { get; }
    /// <summary>FSM_API process rate: -1 for every group update or a positive N for every Nth group update.</summary>
    public int BehaviorProcessRate { get; }
}

/// <summary>Aggregate population telemetry captured at one simulation tick.</summary>
public readonly record struct PopulationStatistics(
    long Tick,
    int Count,
    int Capacity,
    long TotalBirths,
    long BirthsAttempted,
    long BirthsRejectedCapacity,
    long AgeDeaths,
    long EnergyDeaths,
    double MeanAgeTicks,
    double MeanEnergy,
    float MinimumEnergy,
    float MaximumEnergy,
    int RestingCount,
    long TotalWanderingRabbitTicks,
    long TotalRestingRabbitTicks,
    long BehaviorFsmUpdates,
    int BehaviorFsmHandleCount)
{
    public long TotalDeaths => AgeDeaths + EnergyDeaths;
}

/// <summary>A compact, deterministic, fixed-capacity rabbit population simulation.</summary>
/// <remarks>
/// Numeric rabbit measurements remain in fixed-capacity arrays; each live rabbit also owns one
/// caller-owned context and integer-backed FSM_API handle. Observation APIs allocate snapshots
/// outside the simulation update path.
/// </remarks>
public sealed class RabbitPopulation
{
    private readonly long[] _ids;
    private readonly int[] _ages;
    private readonly double[] _x;
    private readonly double[] _y;
    private readonly float[] _energy;
    private readonly RabbitFsmContext[] _behaviorContexts;
    private readonly FSMHandleInt[] _behaviorHandles;
    private readonly FSMRuntime _behaviorRuntime;
    private long _behaviorFsmUpdates;
    private readonly double[] _heading;
    private readonly double[] _targetHeading;
    private readonly int[] _wanderLegRemaining;
    private readonly double[] _birthX;
    private readonly double[] _birthY;
    private long _nextId = 1;
    private long _tick;
    private long _totalBirths;
    private long _birthsAttempted;
    private long _birthsRejectedCapacity;
    private long _ageDeaths;
    private long _energyDeaths;
    private long _totalWanderingRabbitTicks;
    private long _totalRestingRabbitTicks;

    private const int BehaviorFsmIdBase = 0;
    private const int WanderingStateId = 0;
    private const int RestingStateId = 1;

    public RabbitPopulation(int capacity, ulong seed, int reproductionIntervalTicks = 0, int maximumAgeTicks = int.MaxValue)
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
        _behaviorContexts = new RabbitFsmContext[scenario.Capacity];
        _behaviorHandles = new FSMHandleInt[scenario.Capacity];
        _behaviorRuntime = new FSMRuntime();
        RegisterBehaviorDefinitions();
        _heading = new double[scenario.Capacity];
        _targetHeading = new double[scenario.Capacity];
        _wanderLegRemaining = new int[scenario.Capacity];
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
        long id = _nextId++;
        uint random = Mix(Seed, 0, id);
        double heading = random / ((double)uint.MaxValue + 1d) * (Math.PI * 2d);
        _ids[Count] = id;
        _ages[Count] = 0;
        _x[Count] = x;
        _y[Count] = y;
        _energy[Count] = Scenario.InitialEnergy;
        var context = new RabbitFsmContext(this, id, Count);
        _behaviorContexts[Count] = context;
        _behaviorHandles[Count] = _behaviorRuntime.CreateInstance(BehaviorFsmIdBase + (int)(id % Scenario.BehaviorProcessGroupCount), context);
        _heading[Count] = heading;
        _targetHeading[Count] = NormalizeAngle(heading + SignedUnit(Mix(Seed, -1, id)) * (Math.PI * 0.75d));
        _wanderLegRemaining[Count] = LegDuration(Mix(Seed, -2, id));
        Count++;
        return true;
    }

    /// <summary>
    /// Seeds a reproducible, area-uniform population inside a circular habitat footprint.
    /// This is geometric initialization only; it does not model habitat suitability or resources.
    /// </summary>
    /// <returns>The number of rabbits added.</returns>
    public int PopulateHabitat(int count, double centerX, double centerY, double radius)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if (!double.IsFinite(centerX)) throw new ArgumentOutOfRangeException(nameof(centerX));
        if (!double.IsFinite(centerY)) throw new ArgumentOutOfRangeException(nameof(centerY));
        if (!double.IsFinite(radius) || radius <= 0d) throw new ArgumentOutOfRangeException(nameof(radius));
        if (!double.IsFinite(centerX - radius) || !double.IsFinite(centerX + radius) ||
            !double.IsFinite(centerY - radius) || !double.IsFinite(centerY + radius))
            throw new ArgumentOutOfRangeException(nameof(radius), "The habitat footprint must remain within finite coordinates.");
        if (count > Capacity - Count)
            throw new ArgumentOutOfRangeException(nameof(count), "The requested initial population exceeds remaining capacity.");

        for (int i = 0; i < count; i++)
        {
            long id = _nextId;
            double radialUnit = Mix(Seed, -3, id) / (double)uint.MaxValue;
            double angularUnit = Mix(Seed, -4, id) / (double)uint.MaxValue;
            double distance = radius * Math.Sqrt(radialUnit);
            double angle = angularUnit * (Math.PI * 2d);
            double x = centerX + (Math.Cos(angle) * distance);
            double y = centerY + (Math.Sin(angle) * distance);
            if (!double.IsFinite(x) || !double.IsFinite(y))
                throw new ArgumentOutOfRangeException(nameof(radius), "The habitat footprint produces non-finite coordinates.");
            AddRabbit(x, y);
        }

        return count;
    }

    /// <summary>Removes one live rabbit by stable identity and returns its final observation.</summary>
    /// <remarks>This is a domain lifecycle operation. The caller owns authorization, persistence, and shared-world concurrency.</remarks>
    public bool TryRemoveRabbit(long rabbitId, out RabbitSnapshot removed)
    {
        if (rabbitId <= 0) throw new ArgumentOutOfRangeException(nameof(rabbitId));
        for (int i = 0; i < Count; i++)
        {
            if (_ids[i] != rabbitId) continue;

            removed = new RabbitSnapshot(_ids[i], _ages[i], _x[i], _y[i], _energy[i], GetBehavior(i))
            {
                HeadingRadians = _heading[i],
                WanderLegTicksRemaining = _wanderLegRemaining[i]
            };

            _behaviorRuntime.RemoveInstance(_behaviorHandles[i]);
            int last = Count - 1;
            if (i != last)
            {
                _ids[i] = _ids[last];
                _ages[i] = _ages[last];
                _x[i] = _x[last];
                _y[i] = _y[last];
                _energy[i] = _energy[last];
                _heading[i] = _heading[last];
                _targetHeading[i] = _targetHeading[last];
                _wanderLegRemaining[i] = _wanderLegRemaining[last];
                _behaviorContexts[i] = _behaviorContexts[last];
                _behaviorHandles[i] = _behaviorHandles[last];
                _behaviorContexts[i].Slot = i;
            }

            _behaviorContexts[last] = null!;
            _behaviorHandles[last] = null!;
            Count--;
            return true;
        }

        removed = default;
        return false;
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
            snapshot[i] = new RabbitSnapshot(_ids[i], _ages[i], _x[i], _y[i], _energy[i], GetBehavior(i))
            {
                HeadingRadians = _heading[i],
                WanderLegTicksRemaining = _wanderLegRemaining[i]
            };
        return snapshot;
    }

    /// <summary>Computes aggregate telemetry without allocating a per-rabbit object graph.</summary>
    public PopulationStatistics CaptureStatistics()
    {
        if (Count == 0)
            return new PopulationStatistics(_tick, 0, Capacity, _totalBirths, _birthsAttempted, _birthsRejectedCapacity, _ageDeaths, _energyDeaths, 0d, 0d, 0f, 0f, 0, _totalWanderingRabbitTicks, _totalRestingRabbitTicks, _behaviorFsmUpdates, CountBehaviorHandles());

        long totalAge = 0;
        double totalEnergy = 0d;
        float minimumEnergy = float.MaxValue;
        float maximumEnergy = float.MinValue;
        int restingCount = 0;
        for (int i = 0; i < Count; i++)
        {
            totalAge += _ages[i];
            totalEnergy += _energy[i];
            minimumEnergy = Math.Min(minimumEnergy, _energy[i]);
            maximumEnergy = Math.Max(maximumEnergy, _energy[i]);
            if (_behaviorHandles[i].CurrentStateID == RestingStateId) restingCount++;
        }

        return new PopulationStatistics(
            _tick, Count, Capacity, _totalBirths, _birthsAttempted, _birthsRejectedCapacity, _ageDeaths, _energyDeaths,
            totalAge / (double)Count, totalEnergy / Count, minimumEnergy, maximumEnergy, restingCount,
            _totalWanderingRabbitTicks, _totalRestingRabbitTicks, _behaviorFsmUpdates, CountBehaviorHandles());
    }

    private void AdvanceOneTick()
    {
        _tick++;
        int startingCount = Count;
        int write = 0;
        int births = 0;

        for (int i = 0; i < startingCount; i++)
        {
            if (_ages[i] >= Scenario.MaximumAgeTicks)
            {
                _ageDeaths++;
                _behaviorRuntime.RemoveInstance(_behaviorHandles[i]);
                continue;
            }

            int age = _ages[i] + 1;
            float energy = _energy[i];
            FSMHandleInt handle = _behaviorHandles[i];
            RabbitFsmContext context = _behaviorContexts[i];
            bool wasResting = handle.CurrentStateID == RestingStateId;

            if (wasResting)
            {
                energy = Math.Min(Scenario.InitialEnergy, energy + Scenario.RestRecoveryPerTick);
                context.ShouldRest = false;
                context.ShouldResume = energy >= Scenario.ResumeEnergy;
            }
            else
            {
                energy -= Scenario.EnergyDrainPerTick;
                context.ShouldRest = energy <= Scenario.RestThreshold;
                context.ShouldResume = false;
                if (energy <= 0f)
                {
                    _energyDeaths++;
                    _behaviorRuntime.RemoveInstance(handle);
                    continue;
                }
            }

            _ids[write] = _ids[i];
            _ages[write] = age;
            _x[write] = _x[i];
            _y[write] = _y[i];
            _energy[write] = energy;
            _heading[write] = _heading[i];
            _targetHeading[write] = _targetHeading[i];
            _wanderLegRemaining[write] = _wanderLegRemaining[i];
            _behaviorContexts[write] = context;
            _behaviorHandles[write] = handle;
            context.Slot = write;
            context.WasRestingThisTick = wasResting;
            write++;
        }

        for (int i = write; i < startingCount; i++)
        {
            _behaviorContexts[i] = null!;
            _behaviorHandles[i] = null!;
        }

        Count = write;

        // The host advances one FSM_API processing group per simulation tick.
        // Stable IDs pin handles to cohorts; the FSM_API runtime owns cadence and state.
        int processingGroup = (int)(_tick % Scenario.BehaviorProcessGroupCount);
        _behaviorRuntime.Update(processingGroup);

        for (int i = 0; i < Count; i++)
        {
            RabbitFsmContext context = _behaviorContexts[i];
            bool restingAfterFsmUpdate = _behaviorHandles[i].CurrentStateID == RestingStateId;

            if (context.WasRestingThisTick)
            {
                _totalRestingRabbitTicks++;
            }
            else
            {
                // FSM_API updates the wander decision only when this rabbit's cohort is serviced.
                // Locomotion continues every tick along the most recently selected heading.
                _x[i] += Math.Cos(_heading[i]) * Scenario.MovementDistancePerTick;
                _y[i] += Math.Sin(_heading[i]) * Scenario.MovementDistancePerTick;
                _totalWanderingRabbitTicks++;
            }

            // Do not reproduce once the energy threshold requests rest, even if this
            // rabbit's FSM cohort has not yet reached its next scheduled update.
            if (!context.WasRestingThisTick && !restingAfterFsmUpdate && !context.ShouldRest &&
                Scenario.ReproductionIntervalTicks > 0 &&
                _ages[i] % Scenario.ReproductionIntervalTicks == 0 &&
                _energy[i] >= Scenario.MinimumReproductionEnergy)
            {
                _birthX[births] = _x[i];
                _birthY[births] = _y[i];
                births++;
            }
        }

        _birthsAttempted += births;
        int actualBirths = Math.Min(births, Capacity - Count);
        _birthsRejectedCapacity += births - actualBirths;
        for (int i = 0; i < actualBirths; i++)
        {
            AddRabbit(_birthX[i], _birthY[i]);
            _totalBirths++;
        }
    }

    private void RegisterBehaviorDefinitions()
    {
        for (int group = 0; group < Scenario.BehaviorProcessGroupCount; group++)
        {
            int fsmId = BehaviorFsmIdBase + group;
            var definition = new FSMBuilderInt(
                    fsmID: fsmId,
                    processRate: Scenario.BehaviorProcessRate,
                    processingGroupID: group)
                .State(WanderingStateId, onUpdate: state =>
                {
                    RabbitFsmContext context = (RabbitFsmContext)state;
                    context.Population._behaviorFsmUpdates++;
                    context.Population.AdvanceWander(context.Slot);
                })
                .State(RestingStateId, onUpdate: state =>
                    ((RabbitFsmContext)state).Population._behaviorFsmUpdates++)
                .WithInitialState(WanderingStateId)
                .Transition(WanderingStateId, RestingStateId, state => ((RabbitFsmContext)state).ShouldRest)
                .Transition(RestingStateId, WanderingStateId, state => ((RabbitFsmContext)state).ShouldResume)
                .BuildDefinition();

            _behaviorRuntime.Register(definition, processingGroupID: group);
        }
    }

    private RabbitBehavior GetBehavior(int index) =>
        _behaviorHandles[index].CurrentStateID == RestingStateId
            ? RabbitBehavior.Resting
            : RabbitBehavior.Wandering;

    private int CountBehaviorHandles()
    {
        int count = 0;
        for (int group = 0; group < Scenario.BehaviorProcessGroupCount; group++)
            count += _behaviorRuntime.GetHandleCount(group);
        return count;
    }

    private sealed class RabbitFsmContext : IStateContext
    {
        public RabbitFsmContext(RabbitPopulation population, long rabbitId, int slot)
        {
            Population = population;
            RabbitId = rabbitId;
            Slot = slot;
            Name = $"rabbit-{rabbitId}";
        }

        public RabbitPopulation Population { get; }
        public long RabbitId { get; }
        public int Slot { get; set; }
        public bool ShouldRest { get; set; }
        public bool ShouldResume { get; set; }
        public bool WasRestingThisTick { get; set; }
        public string Name { get; set; }
        public bool IsValid { get; set; } = true;
    }

    private void AdvanceWander(int index)
    {
        int remaining = _wanderLegRemaining[index] - 1;
        if (remaining <= 0)
        {
            long id = _ids[index];
            uint random = Mix(Seed, _tick, id);
            _targetHeading[index] = NormalizeAngle(_heading[index] + SignedUnit(random) * (Math.PI * 0.9d));
            _wanderLegRemaining[index] = LegDuration(Mix(Seed, _tick + 1, id));
        }
        else _wanderLegRemaining[index] = remaining;

        double delta = ShortestAngleDelta(_heading[index], _targetHeading[index]);
        double turn = Math.Clamp(delta, -Scenario.MaximumTurnRadiansPerTick, Scenario.MaximumTurnRadiansPerTick);
        _heading[index] = NormalizeAngle(_heading[index] + turn);
    }

    private int LegDuration(uint random)
    {
        int range = Scenario.MaximumWanderLegTicks - Scenario.MinimumWanderLegTicks + 1;
        return Scenario.MinimumWanderLegTicks + (int)(random % (uint)range);
    }

    private static double SignedUnit(uint value) => (value / (double)uint.MaxValue * 2d) - 1d;

    private static double NormalizeAngle(double angle)
    {
        double full = Math.PI * 2d;
        angle %= full;
        return angle < 0d ? angle + full : angle;
    }

    private static double ShortestAngleDelta(double from, double to)
    {
        double delta = (to - from + Math.PI) % (Math.PI * 2d);
        if (delta < 0d) delta += Math.PI * 2d;
        return delta - Math.PI;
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
public readonly record struct RabbitSnapshot(long Id, int AgeTicks, double X, double Y, float Energy, RabbitBehavior Behavior)
{
    /// <summary>Gets the rabbit's current world-plane heading in radians, normalized to [0, 2π).</summary>
    /// <remarks>This is authoritative locomotion orientation, not an articulated head/ear/joint pose.</remarks>
    public double HeadingRadians { get; init; }

    /// <summary>Remaining ticks in this rabbit's independently seeded wander leg.</summary>
    /// <remarks>This is diagnostic phase data, not a behaviour-state authority.</remarks>
    public int WanderLegTicksRemaining { get; init; }
}
