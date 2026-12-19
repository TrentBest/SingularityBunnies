using System;
using System.Diagnostics;
using SingularityBunnies.Core;

internal static class Program
{
    private static void Main(string[] args)
    {
        int[] sizes = args.Length == 0 ? new[] { 100, 1_000, 10_000, 100_000 } : ParseSizes(args);
        const int warmupTicks = 100;
        const int measuredTicks = 1_000;

        Console.WriteLine("SingularityBunnies population benchmark");
        Console.WriteLine($"Runtime: {Environment.Version}; OS: {Environment.OSVersion}; Processor count: {Environment.ProcessorCount}");
        Console.WriteLine("Population,ElapsedMs,TicksPerSecond,TickP50Us,TickP95Us,TickP99Us,AllocatedBytes,WorkingSetBytes,FinalCount,RestingCount,WanderingRabbitTicks,RestingRabbitTicks,TotalBirths,TotalDeaths,BehaviorFsmUpdates,BehaviorFsmHandleCount");

        foreach (int size in sizes)
        {
            var scenario = new PopulationScenario(
                capacity: size,
                seed: 0xBADD1EUL,
                energyDrainPerTick: 0.001f,
                restThreshold: 0.5f,
                resumeEnergy: 0.75f,
                restRecoveryPerTick: 0.0025f);
            var population = new RabbitPopulation(scenario);
            for (int i = 0; i < size; i++) population.AddRabbit(i * 0.01, 0);

            population.Advance(warmupTicks);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var samplesMicroseconds = new double[measuredTicks];
            long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
            long elapsedStart = Stopwatch.GetTimestamp();

            for (int tick = 0; tick < measuredTicks; tick++)
            {
                long tickStart = Stopwatch.GetTimestamp();
                population.Advance();
                long tickEnd = Stopwatch.GetTimestamp();
                samplesMicroseconds[tick] = (tickEnd - tickStart) * 1_000_000d / Stopwatch.Frequency;
            }

            long elapsedEnd = Stopwatch.GetTimestamp();
            long allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
            double elapsedSeconds = (elapsedEnd - elapsedStart) / (double)Stopwatch.Frequency;
            double ticksPerSecond = measuredTicks / elapsedSeconds;
            Array.Sort(samplesMicroseconds);
            long workingSetBytes = Process.GetCurrentProcess().WorkingSet64;
            PopulationStatistics statistics = population.CaptureStatistics();

            Console.WriteLine(
                $"{size},{elapsedSeconds * 1_000:F3},{ticksPerSecond:F1}," +
                $"{Percentile(samplesMicroseconds, 0.50):F3}," +
                $"{Percentile(samplesMicroseconds, 0.95):F3}," +
                $"{Percentile(samplesMicroseconds, 0.99):F3}," +
                $"{allocatedAfter - allocatedBefore},{workingSetBytes},{population.Count},{statistics.RestingCount},{statistics.TotalWanderingRabbitTicks},{statistics.TotalRestingRabbitTicks},{statistics.TotalBirths},{statistics.TotalDeaths},{statistics.BehaviorFsmUpdates},{statistics.BehaviorFsmHandleCount}");
        }

        RunFsmGroupBenchmark(sizes);
    }

    private static void RunFsmGroupBenchmark(int[] sizes)
    {
        const int groupCount = 4;
        const int warmupFrames = 100;
        const int measuredFrames = 250;
        int[] processRates = { -1, 4 };

        Console.WriteLine();
        Console.WriteLine("Live rabbit FSM_API processing-group benchmark");
        Console.WriteLine("Population,Groups,ProcessRate,MeasuredFrames,ElapsedMs,FramesPerSecond,FsmUpdates,FsmUpdatesPerFrame,AllocatedBytes,WorkingSetBytes,LiveHandles");

        foreach (int size in sizes)
        {
            foreach (int processRate in processRates)
            {
                var scenario = new PopulationScenario(
                    capacity: size,
                    seed: 0xBADD1EUL,
                    energyDrainPerTick: 0f,
                    movementDistancePerTick: 0d,
                    behaviorProcessGroupCount: groupCount,
                    behaviorProcessRate: processRate);
                var population = new RabbitPopulation(scenario);
                for (int i = 0; i < size; i++)
                    population.AddRabbit(i * 0.01, 0d);

                population.Advance(warmupFrames);
                long updatesBefore = population.CaptureStatistics().BehaviorFsmUpdates;

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
                long elapsedStart = Stopwatch.GetTimestamp();
                population.Advance(measuredFrames);
                long elapsedEnd = Stopwatch.GetTimestamp();
                long allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);

                PopulationStatistics statistics = population.CaptureStatistics();
                double elapsedSeconds = (elapsedEnd - elapsedStart) / (double)Stopwatch.Frequency;
                long updates = statistics.BehaviorFsmUpdates - updatesBefore;
                long workingSetBytes = Process.GetCurrentProcess().WorkingSet64;

                Console.WriteLine(
                    $"{size},{groupCount},{processRate},{measuredFrames},{elapsedSeconds * 1_000:F3}," +
                    $"{measuredFrames / elapsedSeconds:F1},{updates},{updates / (double)measuredFrames:F2}," +
                    $"{allocatedAfter - allocatedBefore},{workingSetBytes},{statistics.BehaviorFsmHandleCount}");
            }
        }
    }

    private static double Percentile(double[] sortedSamples, double percentile)
    {
        int index = (int)Math.Ceiling(percentile * sortedSamples.Length) - 1;
        index = Math.Clamp(index, 0, sortedSamples.Length - 1);
        return sortedSamples[index];
    }

    private static int[] ParseSizes(string[] args)
    {
        var sizes = new int[args.Length];
        for (int i = 0; i < args.Length; i++)
        {
            if (!int.TryParse(args[i], out sizes[i]) || sizes[i] <= 0)
                throw new ArgumentException($"Invalid population size: {args[i]}");
        }
        return sizes;
    }
}
