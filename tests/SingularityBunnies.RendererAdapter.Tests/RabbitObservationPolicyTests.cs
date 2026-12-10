using System;
using NUnit.Framework;
using SingularityBunnies.Core;
using SingularityBunnies.RendererAdapter;
using TheSingularityWorkshop.Renderer;

namespace SingularityBunnies.RendererAdapter.Tests;

[TestFixture]
public sealed class RabbitObservationPolicyTests
{
    private static RabbitObservationPolicy CreatePolicy() =>
        new(
            new[]
            {
                new EventHorizon("Immediate", 5, 60),
                new EventHorizon("Near", 25, 15),
                new EventHorizon("Context", 100, 2),
                new EventHorizon("Distant", 500, 0.25),
                new EventHorizon("Semantic", 2_000, 0.05)
            },
            new[]
            {
                RendererRepresentation.Interactive,
                RendererRepresentation.Near,
                RendererRepresentation.Distant,
                RendererRepresentation.Aggregate,
                RendererRepresentation.Semantic
            });

    [Test]
    public void SelectsRepresentationByUsingRendererEventHorizons()
    {
        var policy = CreatePolicy();
        var rabbit = new RabbitSnapshot(42, 8, 3, 4, 0.8f, RabbitBehavior.Wandering);

        RabbitObservation observation = policy.Observe(rabbit, 0, 0);

        Assert.That(observation.Distance, Is.EqualTo(5d));
        Assert.That(observation.Horizon.Name, Is.EqualTo("Immediate"));
        Assert.That(observation.Representation, Is.EqualTo(RendererRepresentation.Interactive));
        Assert.That(observation.PreferredUpdatesPerSecond, Is.EqualTo(60d));
        Assert.That(observation.Rabbit, Is.EqualTo(rabbit));
    }

    [Test]
    public void MovingObserverPromotesAndDemotesTheSameRabbitWithoutChangingSimulationState()
    {
        var policy = CreatePolicy();
        var rabbit = new RabbitSnapshot(7, 12, 300, 0, 0.6f, RabbitBehavior.Resting);

        RabbitObservation distant = policy.Observe(rabbit, 0, 0);
        RabbitObservation near = policy.Observe(rabbit, 278, 0);

        Assert.That(distant.Representation, Is.EqualTo(RendererRepresentation.Aggregate));
        Assert.That(distant.PreferredUpdatesPerSecond, Is.EqualTo(0.25d));
        Assert.That(near.Representation, Is.EqualTo(RendererRepresentation.Near));
        Assert.That(near.Rabbit.Id, Is.EqualTo(distant.Rabbit.Id));
        Assert.That(near.Rabbit, Is.EqualTo(distant.Rabbit));
    }

    [Test]
    public void CaptureReturnsOneObservationPerSnapshot()
    {
        var policy = CreatePolicy();
        var rabbits = new[]
        {
            new RabbitSnapshot(1, 1, 1, 1, 1f, RabbitBehavior.Wandering),
            new RabbitSnapshot(2, 2, 20, 0, 0.5f, RabbitBehavior.Resting),
            new RabbitSnapshot(4, 4, 50, 0, 0.7f, RabbitBehavior.Wandering)
        };

        RabbitObservation[] observations = policy.Capture(rabbits, 0, 0);

        Assert.That(observations, Has.Length.EqualTo(3));
        Assert.That(observations[0].Representation, Is.EqualTo(RendererRepresentation.Interactive));
        Assert.That(observations[1].Representation, Is.EqualTo(RendererRepresentation.Near));
        Assert.That(observations[2].Representation, Is.EqualTo(RendererRepresentation.Distant));

        var farRabbit = new RabbitSnapshot(3, 3, 900, 0, 0.4f, RabbitBehavior.Resting);
        Assert.That(policy.Observe(farRabbit, 0, 0).Representation, Is.EqualTo(RendererRepresentation.Semantic));
    }

    [Test]
    public void RejectsUnorderedHorizons()
    {
        Assert.Throws<ArgumentException>(() => new RabbitObservationPolicy(
            new[] { new EventHorizon("Far", 100, 1), new EventHorizon("Near", 10, 60) },
            new[] { RendererRepresentation.Semantic, RendererRepresentation.Interactive }));
    }

    [Test]
    public void RejectsTheSameHorizonInstanceBeingMappedTwice()
    {
        var horizon = new EventHorizon("Near", 10, 60);
        Assert.Throws<ArgumentException>(() => new RabbitObservationPolicy(
            new[] { horizon, horizon },
            new[] { RendererRepresentation.Near, RendererRepresentation.Distant }));
    }

    [Test]
    public void RejectsNonFiniteRabbitCoordinates()
    {
        var rabbit = new RabbitSnapshot(9, 0, double.NaN, 0, 1f, RabbitBehavior.Wandering);
        Assert.Throws<ArgumentOutOfRangeException>(() => CreatePolicy().Observe(rabbit, 0, 0));
    }

    [Test]
    public void RejectsMismatchedHorizonAndRepresentationCounts()
    {
        Assert.Throws<ArgumentException>(() => new RabbitObservationPolicy(
            new[] { new EventHorizon("Near", 10, 60) },
            Array.Empty<RendererRepresentation>()));
    }
}
