using System;
using System.Linq;
using NUnit.Framework;
using SingularityBunnies.Core;
using SingularityBunnies.RendererAdapter;
using TheSingularityWorkshop.Renderer;

namespace SingularityBunnies.RendererAdapter.Tests;

[TestFixture]
public sealed class RabbitSceneSnapshotFactoryTests
{
    private static RabbitObservationPolicy CreatePolicy() =>
        new(
            new[]
            {
                new EventHorizon("Interactive", 3, 60),
                new EventHorizon("Near", 8, 30),
                new EventHorizon("Distant", 16, 10),
                new EventHorizon("Aggregate", 24, 2),
                new EventHorizon("Semantic", 1_000_000, 0.25)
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
    public void CapturesStableRabbitEntitiesAndSourceOwnedResourcesAtExactRevision()
    {
        var rabbits = new[]
        {
            new RabbitSnapshot(17, 12, 1, 2, 0.8f, RabbitBehavior.Wandering)
            {
                HeadingRadians = Math.PI / 2
            },
            new RabbitSnapshot(29, 20, 10, 0, 0.3f, RabbitBehavior.Resting)
            {
                HeadingRadians = 0
            }
        };
        var factory = new RabbitSceneSnapshotFactory(CreatePolicy(), rabbitIndexCount: 36);

        RenderSceneSnapshot snapshot = factory.Capture(
            rabbits, sourceRevision: 240, sourceRevisionId: "seed-B01B1E-tick-240",
            observerX: 0, observerY: 0);

        Assert.That(snapshot.SourceId, Is.EqualTo(RabbitSceneSnapshotFactory.SourceId));
        Assert.That(snapshot.SourceRevision, Is.EqualTo(240));
        Assert.That(snapshot.SourceRevisionId, Is.EqualTo("seed-B01B1E-tick-240"));
        Assert.That(snapshot.CoordinateFrame, Is.EqualTo(RabbitSceneSnapshotFactory.CoordinateFrame));
        Assert.That(snapshot.SpatialUnit, Is.EqualTo(RabbitSceneSnapshotFactory.SpatialUnit));
        Assert.That(snapshot.Entities.Select(entity => entity.Entity.Value), Is.EqualTo(new ulong[] { 17, 29 }));
        Assert.That(snapshot.Entities[0].SemanticRole, Is.EqualTo("rabbit.wandering"));
        Assert.That(snapshot.Entities[1].SemanticRole, Is.EqualTo("rabbit.resting"));
        Assert.That(snapshot.Entities[0].Representation, Is.EqualTo(RendererRepresentation.Interactive));
        Assert.That(snapshot.Entities[1].Representation, Is.EqualTo(RendererRepresentation.Aggregate));
        Assert.That(snapshot.Resources, Has.Count.EqualTo(3));
        Assert.That(snapshot.Resources.All(resource => resource.SourceRevision == 240), Is.True);
        Assert.That(snapshot.Entities[0].IndexCount, Is.EqualTo(36));
    }

    [Test]
    public void ObserverMovementChangesRepresentationWithoutChangingRabbitIdentityOrSourceRevision()
    {
        var rabbits = new[]
        {
            new RabbitSnapshot(41, 4, 20, 0, 0.7f, RabbitBehavior.Wandering)
        };
        var factory = new RabbitSceneSnapshotFactory(CreatePolicy(), rabbitIndexCount: 36);

        var distant = factory.Capture(rabbits, 12, "tick-12", 0, 0);
        var near = factory.Capture(rabbits, 12, "tick-12", 15, 0);

        Assert.That(distant.Entities[0].Representation, Is.EqualTo(RendererRepresentation.Aggregate));
        Assert.That(near.Entities[0].Representation, Is.EqualTo(RendererRepresentation.Near));
        Assert.That(near.Entities[0].Entity, Is.EqualTo(distant.Entities[0].Entity));
        Assert.That(near.SourceRevision, Is.EqualTo(distant.SourceRevision));
    }

    [Test]
    public void RejectsInvalidGeometryRangeAndSourceRevisionIdentity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RabbitSceneSnapshotFactory(CreatePolicy(), 0));
        var factory = new RabbitSceneSnapshotFactory(CreatePolicy(), 36);
        var rabbits = Array.Empty<RabbitSnapshot>();

        Assert.Throws<ArgumentException>(() => factory.Capture(rabbits, 1, " ", 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => factory.Capture(rabbits, -1, "tick", 0, 0));
    }
}
