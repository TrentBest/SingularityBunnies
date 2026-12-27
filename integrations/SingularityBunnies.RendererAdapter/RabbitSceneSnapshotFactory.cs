using System;
using System.Collections.Generic;
using System.Numerics;
using SingularityBunnies.Core;
using TheSingularityWorkshop.Renderer;

namespace SingularityBunnies.RendererAdapter;

/// <summary>
/// Projects one authoritative rabbit population snapshot into Renderer-owned immutable scene contracts.
/// </summary>
/// <remarks>
/// This adapter performs no simulation, camera movement, GPU work, or browser lifecycle management.
/// The caller supplies the exact source revision and observer position; Renderer receives stable rabbit
/// identities, source-owned transforms/resources, and the representation selected for that observer.
/// </remarks>
public sealed class RabbitSceneSnapshotFactory
{
    public const string SourceId = "SingularityBunnies.RabbitPopulation";
    public const string CoordinateFrame = "bunnies-world-xy";
    public const string SpatialUnit = "habitat-units";

    private static readonly RenderResourceId GeometryId = new(1);
    private static readonly RenderResourceId WanderingMaterialId = new(2);
    private static readonly RenderResourceId RestingMaterialId = new(3);

    private readonly RabbitObservationPolicy _observationPolicy;
    private readonly int _rabbitIndexCount;

    /// <summary>Creates a source projection adapter for the supplied shared rabbit geometry.</summary>
    public RabbitSceneSnapshotFactory(RabbitObservationPolicy observationPolicy, int rabbitIndexCount)
    {
        ArgumentNullException.ThrowIfNull(observationPolicy);
        if (rabbitIndexCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(rabbitIndexCount));

        _observationPolicy = observationPolicy;
        _rabbitIndexCount = rabbitIndexCount;
    }

    /// <summary>
    /// Captures a Renderer scene snapshot from one population snapshot and one observer position.
    /// The revision token must identify the exact native population capture supplied by the caller.
    /// </summary>
    public RenderSceneSnapshot Capture(
        RabbitSnapshot[] rabbits,
        long sourceRevision,
        string sourceRevisionId,
        double observerX,
        double observerY)
    {
        ArgumentNullException.ThrowIfNull(rabbits);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRevision);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRevisionId);

        var observations = _observationPolicy.Capture(rabbits, observerX, observerY);
        var entities = new RenderSceneEntity[observations.Length];
        for (var index = 0; index < observations.Length; index++)
        {
            var observation = observations[index];
            var rabbit = observation.Rabbit;
            if (rabbit.Id <= 0)
                throw new ArgumentOutOfRangeException(nameof(rabbits), "Every rabbit must have a stable positive identity.");
            if (!double.IsFinite(rabbit.HeadingRadians) ||
                rabbit.HeadingRadians < 0d ||
                rabbit.HeadingRadians >= Math.PI * 2d)
                throw new ArgumentOutOfRangeException(nameof(rabbits), $"Rabbit {rabbit.Id} has an invalid authoritative heading.");

            var transform =
                Matrix4x4.CreateScale(0.72f) *
                Matrix4x4.CreateRotationZ((float)rabbit.HeadingRadians) *
                Matrix4x4.CreateTranslation((float)rabbit.X, (float)rabbit.Y, 0f);

            entities[index] = new RenderSceneEntity(
                new RenderEntityId((ulong)rabbit.Id),
                rabbit.Behavior == RabbitBehavior.Resting ? "rabbit.resting" : "rabbit.wandering",
                transform,
                GeometryId,
                rabbit.Behavior == RabbitBehavior.Resting ? RestingMaterialId : WanderingMaterialId,
                _rabbitIndexCount,
                firstIndex: 0,
                baseVertex: 0,
                observation.Representation);
        }

        var resources = new[]
        {
            new RenderSceneResource(GeometryId, RenderSceneResourceKind.Geometry, sourceRevision),
            new RenderSceneResource(WanderingMaterialId, RenderSceneResourceKind.Material, sourceRevision),
            new RenderSceneResource(RestingMaterialId, RenderSceneResourceKind.Material, sourceRevision)
        };

        return new RenderSceneSnapshot(
            SourceId,
            sourceRevision,
            CoordinateFrame,
            SpatialUnit,
            entities,
            resources,
            sourceRevisionId);
    }
}
