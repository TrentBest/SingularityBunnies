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
        var first = new RabbitPopulation(100, 1234);
        var second = new RabbitPopulation(100, 1234);
        for (int i = 0; i < 20; i++) { first.AddRabbit(i, -i); second.AddRabbit(i, -i); }

        first.Advance(250);
        second.Advance(250);

        Assert.That(first.CaptureSnapshot(), Is.EqualTo(second.CaptureSnapshot()));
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
    public void MaximumAgeRemovesRabbits()
    {
        var population = new RabbitPopulation(10, 9, maximumAgeTicks: 3);
        population.AddRabbit();
        population.Advance(3);
        Assert.That(population.Count, Is.Zero);
    }

    [Test]
    public void NegativeAdvanceIsRejected()
    {
        var population = new RabbitPopulation(1, 1);
        Assert.Throws<System.ArgumentOutOfRangeException>(() => population.Advance(-1));
    }
}
