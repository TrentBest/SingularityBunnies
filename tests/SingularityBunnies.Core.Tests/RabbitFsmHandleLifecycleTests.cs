using System.Linq;
using NUnit.Framework;
using SingularityBunnies.Core;

namespace SingularityBunnies.Core.Tests;

[TestFixture]
public sealed class RabbitFsmHandleLifecycleTests
{
    [Test]
    public void LiveHandleCountTracksBirthsAndAgeDeathsAcrossSlotCompaction()
    {
        var scenario = new PopulationScenario(
            capacity: 12,
            seed: 0xBABB1E,
            reproductionIntervalTicks: 1,
            maximumAgeTicks: 3,
            energyDrainPerTick: 0f,
            minimumReproductionEnergy: 0f,
            behaviorProcessGroupCount: 4);
        var population = new RabbitPopulation(scenario);
        Assert.That(population.AddRabbit(), Is.True);

        for (int tick = 0; tick < 12; tick++)
        {
            population.Advance();
            var statistics = population.CaptureStatistics();
            var snapshot = population.CaptureSnapshot();

            Assert.That(statistics.BehaviorFsmHandleCount, Is.EqualTo(population.Count),
                $"Every live rabbit must own exactly one FSM_API handle after tick {tick + 1}.");
            Assert.That(snapshot.Select(rabbit => rabbit.Id).Distinct().Count(), Is.EqualTo(population.Count),
                "Slot compaction must not duplicate rabbit identities.");
            Assert.That(snapshot.All(rabbit => rabbit.Id > 0), Is.True);
            Assert.That(statistics.TotalBirths + 1 - statistics.AgeDeaths, Is.EqualTo(population.Count),
                "The founder plus accepted births, less age deaths, must equal the live population when energy deaths are disabled.");
        }

        Assert.That(population.CaptureStatistics().AgeDeaths, Is.GreaterThan(0));
        Assert.That(population.CaptureStatistics().BehaviorFsmHandleCount, Is.EqualTo(population.Count));
    }
}
