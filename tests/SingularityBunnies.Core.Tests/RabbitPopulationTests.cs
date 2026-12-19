using System;
using NUnit.Framework;
using SingularityBunnies.Core;

namespace SingularityBunnies.Core.Tests;

[TestFixture]
public sealed class RabbitPopulationTests
{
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

        Assert.That(first.CaptureSnapshot(), Is.EqualTo(second.CaptureSnapshot()));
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
    public void WanderLegMaintainsMomentumAndTurnsWithinConfiguredLimit()
    {
        const double step = 0.5d;
        const double maximumTurn = 0.04d;
        var scenario = new PopulationScenario(
            capacity: 1,
            seed: 0xB00B1EUL,
            energyDrainPerTick: 0f,
            movementDistancePerTick: step,
            minimumWanderLegTicks: 100,
            maximumWanderLegTicks: 100,
            maximumTurnRadiansPerTick: maximumTurn);
        var population = new RabbitPopulation(scenario);
        Assert.That(population.AddRabbit(0, 0), Is.True);

        var previous = population.CaptureSnapshot()[0];
        double previousHeading = double.NaN;
        for (int tick = 0; tick < 30; tick++)
        {
            population.Advance();
            var current = population.CaptureSnapshot()[0];
            double dx = current.X - previous.X;
            double dy = current.Y - previous.Y;
            Assert.That(Math.Sqrt(dx * dx + dy * dy), Is.EqualTo(step).Within(1e-9));
            double heading = Math.Atan2(dy, dx);
            if (!double.IsNaN(previousHeading))
            {
                double delta = Math.Abs((heading - previousHeading + Math.PI) % (Math.PI * 2d) - Math.PI);
                Assert.That(delta, Is.LessThanOrEqualTo(maximumTurn + 1e-9));
            }
            previousHeading = heading;
            previous = current;
        }
    }

    [Test]
    public void PersistentWanderTrajectoryIsReproducibleAcrossInstances()
    {
        var scenario = new PopulationScenario(
            capacity: 8,
            seed: 0xC0FFEEUL,
            energyDrainPerTick: 0f,
            minimumWanderLegTicks: 12,
            maximumWanderLegTicks: 30);
        var first = new RabbitPopulation(scenario);
        var second = new RabbitPopulation(scenario);
        for (int i = 0; i < 8; i++)
        {
            first.AddRabbit(i * 2d, -i);
            second.AddRabbit(i * 2d, -i);
        }

        first.Advance(600);
        second.Advance(600);

        Assert.That(first.CaptureSnapshot(), Is.EqualTo(second.CaptureSnapshot()));
    }

    [Test]
    public void ScenarioRejectsInvalidWanderConfiguration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, minimumWanderLegTicks: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, minimumWanderLegTicks: 10, maximumWanderLegTicks: 9));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, maximumTurnRadiansPerTick: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PopulationScenario(1, 1, maximumTurnRadiansPerTick: Math.PI + 0.1d));
    }

}
