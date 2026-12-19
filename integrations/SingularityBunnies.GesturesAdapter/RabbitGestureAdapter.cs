using System;
using System.Collections.Generic;
using System.Linq;
using SingularityBunnies.Core;
using TheSingularityWorkshop.Gestures;

namespace SingularityBunnies.GesturesAdapter;

/// <summary>Explicit procedure intent supplied by the Bunnies behaviour authority.</summary>
public enum RabbitGestureKind
{
    /// <summary>Quiet attention with independent ear response.</summary>
    Listen,
    /// <summary>Rabbit-specific hindlimb-driven bound.</summary>
    Hop,
    /// <summary>Alternating forepaw excavation stroke.</summary>
    Dig
}

/// <summary>
/// Maps a stable rabbit identity and an already-selected behaviour procedure to a
/// deterministic Gestures reference pose. This adapter does not select behaviour,
/// advance FSM_API, move the rabbit in world space, or claim physical outcomes.
/// </summary>
public static class RabbitGestureAdapter
{
    /// <summary>Resolves one reusable procedure from the Gestures rabbit catalog.</summary>
    public static GestureDefinition Resolve(RabbitGestureKind kind) => kind switch
    {
        RabbitGestureKind.Listen => RabbitGestureCatalog.Listen,
        RabbitGestureKind.Hop => RabbitGestureCatalog.Hop,
        RabbitGestureKind.Dig => RabbitGestureCatalog.Dig,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>
    /// Evaluates the caller-selected procedure using the rabbit's stable ID as its
    /// identity seed. The same rabbit/procedure/time/profile replay the same pose.
    /// </summary>
    public static EvaluatedPose Evaluate(
        RabbitSnapshot rabbit,
        RabbitGestureKind kind,
        double elapsedSeconds,
        double durationSeconds,
        GestureExperienceProfile experienceProfile)
    {
        ArgumentNullException.ThrowIfNull(experienceProfile);
        if (rabbit.Id <= 0)
            throw new ArgumentOutOfRangeException(nameof(rabbit), "Rabbit identity must be positive.");

        ulong identitySeed = unchecked((ulong)rabbit.Id);
        var variation = experienceProfile.Sample(identitySeed);
        return GestureEvaluator.Evaluate(
            Resolve(kind),
            elapsedSeconds,
            durationSeconds,
            variation,
            identitySeed);
    }

    /// <summary>
    /// Returns required transform identities absent from a concrete consumer rig,
    /// sorted ordinally for deterministic diagnostics.
    /// </summary>
    public static IReadOnlyList<string> FindMissingRigTransforms(
        RabbitGestureKind kind,
        IEnumerable<string> availableTransformIds)
    {
        ArgumentNullException.ThrowIfNull(availableTransformIds);
        var available = new HashSet<string>(availableTransformIds, StringComparer.Ordinal);
        return Resolve(kind).Keyframes
            .SelectMany(frame => frame.LocalTransforms.Keys)
            .Distinct(StringComparer.Ordinal)
            .Where(name => !available.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }
}
