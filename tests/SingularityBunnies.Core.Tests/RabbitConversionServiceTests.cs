using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using SingularityBunnies.Core;

namespace SingularityBunnies.Core.Tests;

[TestFixture]
public sealed class RabbitConversionServiceTests
{
    [Test]
    public void ConversionRemovesRabbitAndReturnsStableProvenance()
    {
        var population = new RabbitPopulation(capacity: 4, seed: 42);
        population.AddRabbit(1, 2);
        population.AddRabbit(3, 4);
        var service = new RabbitConversionService("field-station-alpha", population);

        RabbitConversionResult result = service.Convert(1, "visitor-a", "request-1", hostAuthorized: true);

        Assert.That(result.Status, Is.EqualTo(RabbitConversionStatus.Converted));
        Assert.That(result.Collectible, Is.Not.Null);
        Assert.That(result.Collectible!.CollectibleId, Is.EqualTo("rabbit-foot:field-station-alpha:1"));
        Assert.That(result.Collectible.SourceRabbitId, Is.EqualTo(1));
        Assert.That(result.Collectible.SourceWorldRevision, Is.EqualTo(1));
        Assert.That(result.Collectible.SourceSimulationTick, Is.Zero);
        Assert.That(result.Collectible.ActivityId, Is.EqualTo(RabbitConversionService.ReturnVisitActivityId));
        Assert.That(result.Collectible.OwnerVisitorId, Is.EqualTo("visitor-a"));
        Assert.That(population.Count, Is.EqualTo(1));
        Assert.That(population.CaptureSnapshot().Single().Id, Is.EqualTo(2));
        Assert.That(population.CaptureStatistics().BehaviorFsmHandleCount, Is.EqualTo(1));
        Assert.That(service.WorldRevision, Is.EqualTo(1));
    }

    [Test]
    public void SameRequestReplaysOriginalResultWithoutSecondMutation()
    {
        var population = new RabbitPopulation(capacity: 2, seed: 7);
        population.AddRabbit();
        var service = new RabbitConversionService("world", population);

        RabbitConversionResult first = service.Convert(1, "visitor", "same-request", true);
        RabbitConversionResult replay = service.Convert(1, "visitor", "same-request", true);

        Assert.That(first.Status, Is.EqualTo(RabbitConversionStatus.Converted));
        Assert.That(replay.Status, Is.EqualTo(RabbitConversionStatus.Replayed));
        Assert.That(replay.Collectible, Is.EqualTo(first.Collectible));
        Assert.That(replay.WorldRevision, Is.EqualTo(first.WorldRevision));
        Assert.That(population.Count, Is.Zero);
        Assert.That(service.WorldRevision, Is.EqualTo(1));
    }

    [Test]
    public void ReusedRequestIdWithDifferentCommandIsRejected()
    {
        var population = new RabbitPopulation(capacity: 2, seed: 8);
        population.AddRabbit();
        population.AddRabbit();
        var service = new RabbitConversionService("world", population);

        service.Convert(1, "visitor-a", "request", true);
        RabbitConversionResult conflict = service.Convert(2, "visitor-a", "request", true);

        Assert.That(conflict.Status, Is.EqualTo(RabbitConversionStatus.IdempotencyConflict));
        Assert.That(population.Count, Is.EqualTo(1));
        Assert.That(service.WorldRevision, Is.EqualTo(1));
    }

    [Test]
    public void DifferentRequestCannotConvertAnAlreadyConvertedRabbit()
    {
        var population = new RabbitPopulation(capacity: 2, seed: 9);
        population.AddRabbit();
        var service = new RabbitConversionService("world", population);

        RabbitConversionResult first = service.Convert(1, "visitor-a", "request-a", true);
        RabbitConversionResult second = service.Convert(1, "visitor-b", "request-b", true);

        Assert.That(first.Status, Is.EqualTo(RabbitConversionStatus.Converted));
        Assert.That(second.Status, Is.EqualTo(RabbitConversionStatus.RabbitUnavailable));
        Assert.That(population.Count, Is.Zero);
        Assert.That(service.WorldRevision, Is.EqualTo(1));
    }

    [Test]
    public void UnauthorizedAndUnavailableRequestsDoNotMutateWorld()
    {
        var population = new RabbitPopulation(capacity: 2, seed: 10);
        population.AddRabbit();
        var service = new RabbitConversionService("world", population);

        RabbitConversionResult unauthorized = service.Convert(1, "visitor", "unauthorized", false);
        RabbitConversionResult missing = service.Convert(999, "visitor", "missing", true);

        Assert.That(unauthorized.Status, Is.EqualTo(RabbitConversionStatus.Unauthorized));
        Assert.That(missing.Status, Is.EqualTo(RabbitConversionStatus.RabbitUnavailable));
        Assert.That(population.Count, Is.EqualTo(1));
        Assert.That(service.WorldRevision, Is.Zero);
    }

    [Test]
    public void ConcurrentRequestsCanConvertOneRabbitOnlyOnce()
    {
        var population = new RabbitPopulation(capacity: 2, seed: 11);
        population.AddRabbit();
        var service = new RabbitConversionService("world", population);
        var results = new RabbitConversionResult[32];

        Parallel.For(0, results.Length, i =>
        {
            results[i] = service.Convert(1, $"visitor-{i}", $"request-{i}", true);
        });

        Assert.That(results.Count(x => x.Status == RabbitConversionStatus.Converted), Is.EqualTo(1));
        Assert.That(results.Count(x => x.Status == RabbitConversionStatus.RabbitUnavailable), Is.EqualTo(31));
        Assert.That(population.Count, Is.Zero);
        Assert.That(service.WorldRevision, Is.EqualTo(1));
    }

    [Test]
    public void InvalidWorldAndRequestIdentityAreRejected()
    {
        var population = new RabbitPopulation(capacity: 1, seed: 12);
        Assert.Throws<ArgumentException>(() => new RabbitConversionService(" ", population));
        var service = new RabbitConversionService("world", population);
        Assert.Throws<ArgumentException>(() => service.Convert(1, " ", "request", true));
        Assert.Throws<ArgumentException>(() => service.Convert(1, "visitor", " ", true));
        Assert.Throws<ArgumentOutOfRangeException>(() => service.Convert(0, "visitor", "request", true));
    }
}
