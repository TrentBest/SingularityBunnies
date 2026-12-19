using System;
using System.Linq;
using NUnit.Framework;
using SingularityBunnies.Core;

namespace SingularityBunnies.Core.Tests;

[TestFixture]
public sealed class RabbitPopulationTests
{
    [Test]
    public void HabitatSeedingIsDeterministicAndStaysInsideCircularFootprint()
    {
        var first = new RabbitPopulation(capacity: 500, seed: 0xBABB1E);
        var second = new RabbitPopulation(capacity: 500, seed: 0xBABB1E);

        Assert.That(first.PopulateHabitat(500, 12d, -7d, 25d), Is.EqualTo(500));
        Assert.That(second.PopulateHabitat(500, 12d, -7d, 25d), Is.EqualTo(500));

        var firstSnapshot = first.CaptureSnapshot();
        var secondSnapshot = second.CaptureSnapshot();
        Assert.That(firstSnapshot, Is.EqualTo(secondSnapshot));
        foreach (var rabbit in firstSnapshot)
        {
            double dx = rabbit.X - 12d;
            double dy = rabbit.Y + 7d;
            Assert.That((dx * dx) + (dy * dy), Is.LessThanOrEqualTo((25d * 25d) + 0.000001d));
            Assert.That(double.IsFinite(rabbit.HeadingRadians), Is.True);
            Assert.That(rabbit.HeadingRadians, Is.GreaterThanOrEqualTo(0d));
            Assert.That(rabbit.HeadingRadians, Is.LessThan(Math.PI * 2d));
        }

        for (int i = 0; i < firstSnapshot.Length; i++)
            for (int j = i + 1; j < firstSnapshot.Length; j++)
                Assert.That(firstSnapshot[i].Id, Is.Not.EqualTo(firstSnapshot[j].Id));
    }

    [Test]
    public void HabitatSeedingRejectsInvalidOrOverCapacityRequestsWithoutPartialPopulation()
    {
        var population = new RabbitPopulation(capacity: 2, seed: 9);
        Assert.Throws<ArgumentOutOfRangeException>(() => population.PopulateHabitat(-1, 0, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => population.PopulateHabitat(1, double.NaN, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => population.PopulateHabitat(1, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => population.PopulateHabitat(3, 0, 0, 1));
        Assert.That(population.Count, Is.Zero);
    }

    [Test]
    public void CapacityIsEnforced()
    {
        var population = new RabbitPopulation(2, 42);
        Assert.That(population.AddRabbit(), Is.True);
        Assert.That(population.AddRabbit(1, 1), Is.True);
        Assert.That(population.AddRabbit(), Is.False);
        Assert.That(population.Count, Is.EqualTo(2));
    }

    [Test]
    public void SameSeedAndInputsProduceSameState()
    {
        var scenario = new PopulationScenario(
            capacity: 100,
            seed: 1234,
            energyDrainPerTick: 0.01f,
            restThreshold: 0.5f,
            resumeEnergy: 0.75f,
            restRecoveryPerTick: 0.025f);
        var first = new RabbitPopulation(scenario);
        var second = new RabbitPopulation(scenario);
        for (int i = 0; i < 20; i++) { first.AddRabbit(i, -i); second.AddRabbit(i, -i); }

        first.Advance(250);
        second.Advance(250);

        var firstSnapshot = first.CaptureSnapshot();
        var secondSnapshot = second.CaptureSnapshot();
        Assert.That(firstSnapshot, Is.EqualTo(secondSnapshot));
        foreach (var rabbit in firstSnapshot)
        {
            Assert.That(double.IsFinite(rabbit.HeadingRadians), Is.True);
            Assert.That(rabbit.HeadingRadians, Is.GreaterThanOrEqualTo(0d));
            Assert.That(rabbit.HeadingRadians, Is.LessThan(Math.PI * 2d));
        }
        Assert.That(first.CaptureStatistics(), Is.EqualTo(second.CaptureStatistics()));
        Assert.That(first.Tick, Is.EqualTo(250));
    }

    [Test]
    public void ReproductionIncreasesPopulationWithinCapacity()
    {
        var population = new RabbitPopulation(20, 7, reproductionIntervalTicks: 2);
        population.AddRabbit();
        population.Advance(4);
        Assert.That(population.Count, Is.GreaterThan(1));
        Assert.That(population.Count, Is.LessThanOrEqualTo(20));
        Assert.That(population.CaptureStatistics().TotalBirths, Is.EqualTo(population.Count - 1));
    }

    [Test]
    public void BirthAccountingSeparatesAttemptsAcceptedAndCapacityRejections()
    {
        var scenario = new PopulationScenario(
            capacity: 3,
            seed: 31,
            reproductionIntervalTicks: 1,
            energyDrainPerTick: 0f,
            minimumReproductionEnergy: 0f);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance(2);

        var statistics = population.CaptureStatistics();
        Assert.That(population.Count, Is.EqualTo(3));
        Assert.That(statistics.BirthsAttempted, Is.EqualTo(3));
        Assert.That(statistics.TotalBirths, Is.EqualTo(2));
        Assert.That(statistics.BirthsRejectedCapacity, Is.EqualTo(1));
        Assert.That(statistics.BirthsAttempted,
            Is.EqualTo(statistics.TotalBirths + statistics.BirthsRejectedCapacity));
    }

    [Test]
    public void BirthAttemptsAreCountedWhenCapacityIsAlreadyFull()
    {
        var scenario = new PopulationScenario(
            capacity: 1,
            seed: 32,
            reproductionIntervalTicks: 1,
            energyDrainPerTick: 0f,
            minimumReproductionEnergy: 0f);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance(4);

        var statistics = population.CaptureStatistics();
        Assert.That(statistics.BirthsAttempted, Is.EqualTo(4));
        Assert.That(statistics.TotalBirths, Is.Zero);
        Assert.That(statistics.BirthsRejectedCapacity, Is.EqualTo(4));
        Assert.That(population.Count, Is.EqualTo(1));
    }

    [Test]
    public void NewbornStartsAtItsParentsPosition()
    {
        var population = new RabbitPopulation(2, 7, reproductionIntervalTicks: 2);
        population.AddRabbit(5, 7);

        population.Advance(2);

        var snapshot = population.CaptureSnapshot();
        Assert.That(snapshot, Has.Length.EqualTo(2));
        Assert.That(snapshot[1].X, Is.EqualTo(snapshot[0].X));
        Assert.That(snapshot[1].Y, Is.EqualTo(snapshot[0].Y));
        Assert.That(snapshot[1].AgeTicks, Is.Zero);
    }

    [Test]
    public void StatisticsAccountForEnergyDeaths()
    {
        var scenario = new PopulationScenario(capacity: 4, seed: 11, energyDrainPerTick: 1f);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();
        population.Advance();

        var statistics = population.CaptureStatistics();
        Assert.That(statistics.Count, Is.Zero);
        Assert.That(statistics.EnergyDeaths, Is.EqualTo(1));
        Assert.That(statistics.TotalDeaths, Is.EqualTo(1));
        Assert.That(statistics.BehaviorFsmHandleCount, Is.Zero);
        Assert.That(statistics.Tick, Is.EqualTo(1));
    }

    [Test]
    public void StatisticsReportPopulationAggregates()
    {
        var scenario = new PopulationScenario(capacity: 4, seed: 12, energyDrainPerTick: 0f);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit(0, 0);
        population.AddRabbit(1, 1);
        population.Advance(2);

        var statistics = population.CaptureStatistics();
        Assert.That(statistics.Count, Is.EqualTo(2));
        Assert.That(statistics.Capacity, Is.EqualTo(4));
        Assert.That(statistics.MeanAgeTicks, Is.EqualTo(2d));
        Assert.That(statistics.MeanEnergy, Is.EqualTo(1d));
        Assert.That(statistics.MinimumEnergy, Is.EqualTo(1f));
        Assert.That(statistics.MaximumEnergy, Is.EqualTo(1f));
    }

    [Test]
    public void ScenarioRejectsInvalidParameters()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, energyDrainPerTick: -1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, movementDistancePerTick: double.NaN));
    }

    [Test]
    public void AddRabbitRejectsNonFiniteCoordinates()
    {
        var population = new RabbitPopulation(1, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => population.AddRabbit(double.NaN, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => population.AddRabbit(0, double.PositiveInfinity));
    }

    [Test]
    public void MaximumAgeRemovesRabbits()
    {
        var population = new RabbitPopulation(10, 9, maximumAgeTicks: 3);
        population.AddRabbit();
        population.Advance(3);
        Assert.That(population.Count, Is.EqualTo(1));
        Assert.That(population.CaptureSnapshot()[0].AgeTicks, Is.EqualTo(3));

        population.Advance();
        Assert.That(population.Count, Is.Zero);
        Assert.That(population.CaptureStatistics().AgeDeaths, Is.EqualTo(1));
    }

    [Test]
    public void DefaultLifespanDoesNotRemoveRabbitsAtOneHundredThousandTicks()
    {
        var population = new RabbitPopulation(capacity: 1, seed: 0xB01B1E);
        population.AddRabbit();

        population.Advance(100_001);

        Assert.That(population.Count, Is.EqualTo(1));
        Assert.That(population.CaptureSnapshot()[0].AgeTicks, Is.EqualTo(100_001));
        Assert.That(population.CaptureStatistics().AgeDeaths, Is.Zero);
        Assert.That(population.Scenario.MaximumAgeTicks, Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void LowEnergyRabbitsRestRecoverAndResumeWandering()
    {
        var scenario = new PopulationScenario(
            capacity: 2,
            seed: 21,
            energyDrainPerTick: 0.5f,
            restThreshold: 0.5f,
            resumeEnergy: 0.75f,
            restRecoveryPerTick: 0.25f,
            movementDistancePerTick: 1d);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance();

        var resting = population.CaptureSnapshot()[0];
        Assert.That(resting.Behavior, Is.EqualTo(RabbitBehavior.Resting));
        Assert.That(resting.Energy, Is.EqualTo(0.5f));
        Assert.That(population.CaptureStatistics().RestingCount, Is.EqualTo(1));
        Assert.That(population.CaptureStatistics().TotalWanderingRabbitTicks, Is.EqualTo(1));

        population.Advance();

        var recovered = population.CaptureSnapshot()[0];
        Assert.That(recovered.Behavior, Is.EqualTo(RabbitBehavior.Wandering));
        Assert.That(recovered.Energy, Is.EqualTo(0.75f));
        Assert.That(population.CaptureStatistics().RestingCount, Is.Zero);
        Assert.That(population.CaptureStatistics().TotalRestingRabbitTicks, Is.EqualTo(1));
    }

    [Test]
    public void RecoveryTickDoesNotPerformWanderingOnlyReproduction()
    {
        var scenario = new PopulationScenario(
            capacity: 4,
            seed: 23,
            reproductionIntervalTicks: 2,
            energyDrainPerTick: 0.5f,
            restThreshold: 0.5f,
            resumeEnergy: 0.75f,
            restRecoveryPerTick: 0.25f);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance(2);

        var snapshot = population.CaptureSnapshot();
        Assert.That(snapshot, Has.Length.EqualTo(1));
        Assert.That(snapshot[0].AgeTicks, Is.EqualTo(2));
        Assert.That(snapshot[0].Behavior, Is.EqualTo(RabbitBehavior.Wandering));
        Assert.That(population.CaptureStatistics().TotalBirths, Is.Zero);
    }

    [Test]
    public void DefaultRestingThresholdsScaleWithInitialEnergy()
    {
        var scenario = new PopulationScenario(capacity: 1, seed: 22, initialEnergy: 0.1f);

        Assert.That(scenario.RestThreshold, Is.EqualTo(0.02f).Within(0.000001f));
        Assert.That(scenario.ResumeEnergy, Is.EqualTo(0.06f).Within(0.000001f));
        Assert.That(scenario.MinimumReproductionEnergy, Is.EqualTo(0.05f).Within(0.000001f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(capacity: 1, seed: 22, initialEnergy: 0.1f, minimumReproductionEnergy: 0.5f));
    }

    [Test]
    public void ScenarioRejectsInvalidRestingThresholds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, restThreshold: 1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, restThreshold: 0.5f, resumeEnergy: 0.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, restRecoveryPerTick: -0.1f));
    }

    [Test]
    public void NegativeAdvanceIsRejected()
    {
        var population = new RabbitPopulation(1, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => population.Advance(-1));
    }

    [Test]
    public void RabbitIdsRemainMonotonicAndAreNotReusedAfterDeaths()
    {
        var scenario = new PopulationScenario(capacity: 2, seed: 13, energyDrainPerTick: 1f);
        var population = new RabbitPopulation(scenario);
        Assert.That(population.AddRabbit(), Is.True);
        Assert.That(population.CaptureSnapshot()[0].Id, Is.EqualTo(1));

        population.Advance();
        Assert.That(population.Count, Is.Zero);

        Assert.That(population.AddRabbit(), Is.True);
        Assert.That(population.CaptureSnapshot()[0].Id, Is.EqualTo(2));
    }

    [Test]
    public void NewbornIdsIncreaseMonotonicallyAcrossTicks()
    {
        var scenario = new PopulationScenario(
            capacity: 8,
            seed: 14,
            reproductionIntervalTicks: 1,
            energyDrainPerTick: 0f,
            minimumReproductionEnergy: 0f);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance(2);

        var snapshot = population.CaptureSnapshot();
        Assert.That(snapshot, Has.Length.EqualTo(4));
        Assert.That(snapshot[0].Id, Is.EqualTo(1));
        Assert.That(snapshot[1].Id, Is.EqualTo(2));
        Assert.That(snapshot[2].Id, Is.EqualTo(3));
        Assert.That(snapshot[3].Id, Is.EqualTo(4));
    }

    [Test]
    public void WanderingTurnsContinuouslyWithinConfiguredAngularRate()
    {
        const double maximumTurn = 0.02d;
        var scenario = new PopulationScenario(
            capacity: 1,
            seed: 0xB01B1E,
            energyDrainPerTick: 0f,
            movementDistancePerTick: 1d,
            minimumWanderLegTicks: 1_000,
            maximumWanderLegTicks: 1_000,
            maximumTurnRadiansPerTick: maximumTurn);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance();
        var first = population.CaptureSnapshot()[0];
        population.Advance();
        var second = population.CaptureSnapshot()[0];

        double firstHeading = Math.Atan2(first.Y, first.X);
        double secondHeading = Math.Atan2(second.Y - first.Y, second.X - first.X);
        double turn = Math.Atan2(Math.Sin(secondHeading - firstHeading), Math.Cos(secondHeading - firstHeading));

        Assert.That(Math.Abs(turn), Is.LessThanOrEqualTo(maximumTurn + 0.000001d));
        Assert.That(Math.Sqrt(second.X * second.X + second.Y * second.Y), Is.GreaterThan(1d));
    }

    [Test]
    public void WanderLegPhasesAreDeterministicButIndependentlySeededPerRabbit()
    {
        var scenario = new PopulationScenario(
            capacity: 128,
            seed: 0xB01B1E,
            energyDrainPerTick: 0f,
            minimumWanderLegTicks: 24,
            maximumWanderLegTicks: 240);
        var first = new RabbitPopulation(scenario);
        var replay = new RabbitPopulation(scenario);
        first.PopulateHabitat(128, 0d, 0d, 10d);
        replay.PopulateHabitat(128, 0d, 0d, 10d);

        var firstSnapshot = first.CaptureSnapshot();
        var replaySnapshot = replay.CaptureSnapshot();

        Assert.That(firstSnapshot, Is.EqualTo(replaySnapshot));
        Assert.That(firstSnapshot, Has.Length.EqualTo(128));
        Assert.That(firstSnapshot.Select(rabbit => rabbit.WanderLegTicksRemaining).Distinct().Count(),
            Is.GreaterThan(16),
            "Stable rabbit identities should not share one synchronized wander-leg phase.");
        Assert.That(firstSnapshot.All(rabbit => rabbit.WanderLegTicksRemaining >= 24 &&
                                                rabbit.WanderLegTicksRemaining <= 240), Is.True);
    }

    [Test]
    public void LiveRabbitFsmHandlesAreStaggeredAcrossStableProcessingGroups()
    {
        var scenario = new PopulationScenario(
            capacity: 4,
            seed: 0xBABB1E,
            energyDrainPerTick: 0.1f,
            restThreshold: 0.8f,
            resumeEnergy: 0.95f,
            behaviorProcessGroupCount: 4);
        var population = new RabbitPopulation(scenario);
        for (int i = 0; i < 4; i++)
            population.AddRabbit(i, 0d);

        population.Advance();

        var firstFrame = population.CaptureStatistics();
        Assert.That(firstFrame.BehaviorFsmUpdates, Is.EqualTo(1));
        Assert.That(firstFrame.BehaviorFsmHandleCount, Is.EqualTo(4));
        Assert.That(population.CaptureSnapshot().All(rabbit => rabbit.Behavior == RabbitBehavior.Wandering), Is.True);

        population.Advance();

        var secondFrame = population.CaptureSnapshot();
        Assert.That(secondFrame.Single(rabbit => rabbit.Id == 2).Behavior, Is.EqualTo(RabbitBehavior.Resting));
        Assert.That(secondFrame.Single(rabbit => rabbit.Id == 1).Behavior, Is.EqualTo(RabbitBehavior.Wandering));
        Assert.That(population.CaptureStatistics().BehaviorFsmUpdates, Is.EqualTo(2));

        population.Advance(3);

        var fifthFrame = population.CaptureSnapshot();
        Assert.That(fifthFrame.All(rabbit => rabbit.Behavior == RabbitBehavior.Resting), Is.True,
            "Each stable-ID cohort should receive its transition when its processing group is serviced.");
        Assert.That(population.CaptureStatistics().BehaviorFsmUpdates, Is.EqualTo(5));
        Assert.That(population.CaptureStatistics().BehaviorFsmHandleCount, Is.EqualTo(population.Count));
    }

    [Test]
    public void LiveRabbitFsmProcessRateDefersTransitionsUntilTheConfiguredGroupUpdate()
    {
        var scenario = new PopulationScenario(
            capacity: 1,
            seed: 0xBABB1E,
            energyDrainPerTick: 0.1f,
            restThreshold: 0.8f,
            resumeEnergy: 0.95f,
            behaviorProcessRate: 3);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();

        population.Advance(2);

        Assert.That(population.CaptureSnapshot()[0].Behavior, Is.EqualTo(RabbitBehavior.Wandering));
        Assert.That(population.CaptureStatistics().BehaviorFsmUpdates, Is.Zero);

        population.Advance();

        Assert.That(population.CaptureSnapshot()[0].Behavior, Is.EqualTo(RabbitBehavior.Resting));
        Assert.That(population.CaptureStatistics().BehaviorFsmUpdates, Is.EqualTo(1));
        Assert.That(population.CaptureStatistics().BehaviorFsmHandleCount, Is.EqualTo(1));
    }

    [Test]
    public void LiveRabbitFsmCohortMembershipSurvivesPopulationCompaction()
    {
        var scenario = new PopulationScenario(
            capacity: 2,
            seed: 0xBABB1E,
            maximumAgeTicks: 5,
            energyDrainPerTick: 0f,
            movementDistancePerTick: 0d,
            behaviorProcessGroupCount: 4);
        var population = new RabbitPopulation(scenario);
        population.AddRabbit();
        population.Advance();
        population.AddRabbit(10d, 0d);

        population.Advance(4);
        Assert.That(population.CaptureSnapshot().Select(rabbit => rabbit.Id), Is.EqualTo(new long[] { 1, 2 }));

        population.Advance();

        var snapshot = population.CaptureSnapshot();
        Assert.That(snapshot, Has.Length.EqualTo(1));
        Assert.That(snapshot[0].Id, Is.EqualTo(2));
        Assert.That(snapshot[0].AgeTicks, Is.EqualTo(5));
        Assert.That(population.CaptureStatistics().BehaviorFsmUpdates, Is.EqualTo(4));
        Assert.That(population.CaptureStatistics().BehaviorFsmHandleCount, Is.EqualTo(1));
    }

    [Test]
    public void ScenarioRejectsInvalidWanderParameters()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, minimumWanderLegTicks: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, minimumWanderLegTicks: 20, maximumWanderLegTicks: 19));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, maximumTurnRadiansPerTick: 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, maximumTurnRadiansPerTick: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, behaviorProcessGroupCount: 0));
        Assert.DoesNotThrow(() => new PopulationScenario(1, 1, behaviorProcessGroupCount: 65_536));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, behaviorProcessGroupCount: 65_537));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, behaviorProcessRate: 0));
    }


}
