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
        Console.WriteLine("Population,ElapsedMs,TicksPerSecond,FinalCount");

        foreach (int size in sizes)
        {
            var population = new RabbitPopulation(size, 0xBADD1EUL);
            for (int i = 0; i < size; i++) population.AddRabbit(i * 0.01, 0);

            population.Advance(warmupTicks);
            var timer = Stopwatch.StartNew();
            population.Advance(measuredTicks);
            timer.Stop();

            double ticksPerSecond = measuredTicks / timer.Elapsed.TotalSeconds;
            Console.WriteLine($"{size},{timer.Elapsed.TotalMilliseconds:F3},{ticksPerSecond:F1},{population.Count}");
        }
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
