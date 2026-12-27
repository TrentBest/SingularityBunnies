using System;
using System.Numerics;
using NUnit.Framework;
using SingularityBunnies.Core;
using SingularityBunnies.RendererAdapter;
using TheSingularityWorkshop.Renderer;

namespace SingularityBunnies.RendererAdapter.Tests;

[TestFixture]
public sealed class RabbitRendererFrameProducerTests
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

    private static RenderView View(float x, float y)
    {
        var position = new Vector3(x, y, 50);
        return new RenderView(
            position,
            Matrix4x4.CreateLookAt(position, new Vector3(x, y, 0), Vector3.UnitY),
            Matrix4x4.CreatePerspectiveFieldOfView(0.8f, 16f / 9f, 0.1f, 100f));
    }

    [Test]
    public void AllowsSourceAndObserverRevisionsToAdvanceIndependently()
    {
        var producer = new RabbitRendererFrameProducer(
            new RabbitSceneSnapshotFactory(CreatePolicy(), 36),
            "field-station-player");
        var rabbits = new[] { new RabbitSnapshot(7, 2, 10, 0, 0.8f, RabbitBehavior.Wandering) };

        var first = producer.Capture(rabbits, 10, "tick-10", View(0, 0), observerRevision: 1);
        var cameraOnly = producer.Capture(rabbits, 10, "tick-10", View(8, 0), observerRevision: 2);
        var simulationOnly = producer.Capture(rabbits, 11, "tick-11", View(8, 0), observerRevision: 2);

        Assert.That(first.Frame.SourceRevision, Is.EqualTo(10));
        Assert.That(first.Frame.ObserverRevision, Is.EqualTo(1));
        Assert.That(cameraOnly.Frame.SourceRevision, Is.EqualTo(10));
        Assert.That(cameraOnly.Frame.ObserverRevision, Is.EqualTo(2));
        Assert.That(simulationOnly.Frame.SourceRevision, Is.EqualTo(11));
        Assert.That(simulationOnly.Frame.ObserverRevision, Is.EqualTo(2));
        Assert.That(cameraOnly.Frame.Commands[0].Entity, Is.EqualTo(first.Frame.Commands[0].Entity));
    }

    [Test]
    public void RejectsStaleOrDuplicateRevisionPairsWithoutAdvancingAcceptanceWatermark()
    {
        var producer = new RabbitRendererFrameProducer(
            new RabbitSceneSnapshotFactory(CreatePolicy(), 36),
            "field-station-player");
        var rabbits = new[] { new RabbitSnapshot(9, 2, 1, 0, 0.8f, RabbitBehavior.Wandering) };
        producer.Capture(rabbits, 20, "tick-20", View(0, 0), observerRevision: 4);

        Assert.Throws<InvalidOperationException>(() =>
            producer.Capture(rabbits, 19, "tick-19", View(0, 0), observerRevision: 5));
        Assert.Throws<InvalidOperationException>(() =>
            producer.Capture(rabbits, 20, "tick-20", View(0, 0), observerRevision: 3));
        Assert.Throws<InvalidOperationException>(() =>
            producer.Capture(rabbits, 20, "tick-20", View(0, 0), observerRevision: 4));
        Assert.Throws<InvalidOperationException>(() =>
            producer.Capture(rabbits, 20, "different-token", View(0, 0), observerRevision: 5));

        var accepted = producer.Capture(rabbits, 20, "tick-20", View(0, 0), observerRevision: 5);
        Assert.That(accepted.Frame.ObserverRevision, Is.EqualTo(5));
    }

    [Test]
    public void DoesNotConsumeRevisionsWhenSceneCaptureFails()
    {
        var producer = new RabbitRendererFrameProducer(
            new RabbitSceneSnapshotFactory(CreatePolicy(), 36),
            "field-station-player");
        var invalidRabbits = new[]
        {
            new RabbitSnapshot(0, 2, 1, 0, 0.8f, RabbitBehavior.Wandering)
        };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            producer.Capture(invalidRabbits, 1, "tick-1", View(0, 0), observerRevision: 1));

        var valid = new[] { new RabbitSnapshot(1, 2, 1, 0, 0.8f, RabbitBehavior.Wandering) };
        Assert.That(
            producer.Capture(valid, 1, "tick-1", View(0, 0), observerRevision: 1).Frame.SourceRevision,
            Is.EqualTo(1));
    }
}
