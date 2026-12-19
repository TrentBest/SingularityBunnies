using System;
using System.Linq;
using NUnit.Framework;
using SingularityBunnies.Core;
using SingularityBunnies.GesturesAdapter;
using TheSingularityWorkshop.Gestures;

namespace SingularityBunnies.GesturesAdapter.Tests;

[TestFixture]
public sealed class RabbitGestureAdapterTests
{
    private static readonly GestureExperienceProfile Profile =
        new(.02d, .08d, .002f, .02f, .04f, .14f);

    [Test]
    public void SameRabbitAndProcedureReplayTheSamePose()
    {
        var rabbit = new RabbitSnapshot(42, 12, 1d, 2d, .8f, RabbitBehavior.Wandering);
        var first = RabbitGestureAdapter.Evaluate(rabbit, RabbitGestureKind.Hop, .43d, 1d, Profile);
        var replay = RabbitGestureAdapter.Evaluate(rabbit, RabbitGestureKind.Hop, .43d, 1d, Profile);

        Assert.That(replay.NormalizedProgress, Is.EqualTo(first.NormalizedProgress));
        Assert.That(replay.RootOffset, Is.EqualTo(first.RootOffset));
        Assert.That(replay.LocalTransforms, Is.EqualTo(first.LocalTransforms));
    }

    [Test]
    public void DifferentRabbitIdsProduceDifferentStableMotionFingerprints()
    {
        var firstRabbit = new RabbitSnapshot(41, 12, 1d, 2d, .8f, RabbitBehavior.Wandering);
        var secondRabbit = new RabbitSnapshot(42, 12, 1d, 2d, .8f, RabbitBehavior.Wandering);

        var first = RabbitGestureAdapter.Evaluate(firstRabbit, RabbitGestureKind.Hop, .43d, 1d, Profile);
        var second = RabbitGestureAdapter.Evaluate(secondRabbit, RabbitGestureKind.Hop, .43d, 1d, Profile);

        Assert.That(first.LocalTransforms["hindlimb_left"].Position,
            Is.Not.EqualTo(second.LocalTransforms["hindlimb_left"].Position));
    }

    [Test]
    public void PopulationIterationOrderDoesNotChangePerRabbitPose()
    {
        var rabbits = new[]
        {
            new RabbitSnapshot(11, 4, 0d, 0d, .9f, RabbitBehavior.Wandering),
            new RabbitSnapshot(22, 8, 1d, 1d, .8f, RabbitBehavior.Wandering),
            new RabbitSnapshot(33, 9, 2d, 2d, .7f, RabbitBehavior.Wandering)
        };
        var forward = rabbits.ToDictionary(rabbit => rabbit.Id,
            rabbit => RabbitGestureAdapter.Evaluate(rabbit, RabbitGestureKind.Dig, .31d, .8d, Profile));
        var reverse = rabbits.Reverse().ToDictionary(rabbit => rabbit.Id,
            rabbit => RabbitGestureAdapter.Evaluate(rabbit, RabbitGestureKind.Dig, .31d, .8d, Profile));

        foreach (var rabbit in rabbits)
            Assert.That(reverse[rabbit.Id].LocalTransforms, Is.EqualTo(forward[rabbit.Id].LocalTransforms));
    }

    [Test]
    public void RigDiagnosticsAreCompleteAndOrdinallySorted()
    {
        var missing = RabbitGestureAdapter.FindMissingRigTransforms(
            RabbitGestureKind.Dig,
            new[] { "root", "pelvis", "head" });

        Assert.That(missing, Is.EqualTo(missing.OrderBy(name => name, StringComparer.Ordinal)));
        Assert.That(missing, Does.Contain("forepaw_left"));
        Assert.That(missing, Does.Contain("forepaw_right"));
        Assert.That(missing, Does.Contain("hindpaw_left"));
    }

    [Test]
    public void CompleteDeclaredTransformSetHasNoMissingMappings()
    {
        var definition = RabbitGestureAdapter.Resolve(RabbitGestureKind.Hop);
        var available = definition.Keyframes.SelectMany(frame => frame.LocalTransforms.Keys).Distinct();

        Assert.That(RabbitGestureAdapter.FindMissingRigTransforms(RabbitGestureKind.Hop, available), Is.Empty);
    }

    [Test]
    public void InvalidIdentityAndProcedureAreRejected()
    {
        var invalidRabbit = new RabbitSnapshot(0, 0, 0d, 0d, 1f, RabbitBehavior.Wandering);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RabbitGestureAdapter.Evaluate(invalidRabbit, RabbitGestureKind.Listen, 0d, 1d, Profile));
        Assert.Throws<ArgumentOutOfRangeException>(() => RabbitGestureAdapter.Resolve((RabbitGestureKind)99));
    }
}
