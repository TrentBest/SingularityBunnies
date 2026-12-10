using System;
using System.Collections.Generic;
using TheSingularityWorkshop.Renderer;
using SingularityBunnies.Core;

namespace SingularityBunnies.RendererAdapter;

/// <summary>
/// Combines authoritative rabbit observations with the Workshop Renderer’s observer-relative representation policy.
/// </summary>
/// <remarks>
/// This adapter is intentionally outside the headless simulation core. It reuses Renderer Event Horizon selection
/// and does not create per-rabbit FSM instances. Selection is an observation/presentation decision; it does not
/// silently change authoritative simulation cadence or state.
/// </remarks>
public sealed class RabbitObservationPolicy
{
    private readonly EventHorizon[] _horizons;
    private readonly Dictionary<EventHorizon, RendererRepresentation> _representations;

    /// <summary>
    /// Creates a policy from horizons ordered nearest-to-farthest and one Renderer representation per horizon.
    /// </summary>
    public RabbitObservationPolicy(
        IReadOnlyList<EventHorizon> horizons,
        IReadOnlyList<RendererRepresentation> representations)
    {
        ArgumentNullException.ThrowIfNull(horizons);
        ArgumentNullException.ThrowIfNull(representations);
        if (horizons.Count == 0)
            throw new ArgumentException("At least one Event Horizon is required.", nameof(horizons));
        if (horizons.Count != representations.Count)
            throw new ArgumentException("Each Event Horizon must have exactly one representation.", nameof(representations));

        _horizons = new EventHorizon[horizons.Count];
        _representations = new Dictionary<EventHorizon, RendererRepresentation>(horizons.Count);
        double previousDistance = -1d;

        for (int i = 0; i < horizons.Count; i++)
        {
            EventHorizon horizon = horizons[i] ?? throw new ArgumentException("Horizons cannot contain null.", nameof(horizons));
            if (horizon.MaximumDistance < previousDistance)
                throw new ArgumentException("Event Horizons must be ordered from nearest to farthest.", nameof(horizons));
            if (!Enum.IsDefined(representations[i]))
                throw new ArgumentOutOfRangeException(nameof(representations), "Every representation must be a defined RendererRepresentation.");

            if (_representations.ContainsKey(horizon))
                throw new ArgumentException("An Event Horizon instance can only appear once in a policy.", nameof(horizons));

            previousDistance = horizon.MaximumDistance;
            _horizons[i] = horizon;
            _representations.Add(horizon, representations[i]);
        }
    }

    /// <summary>Selects the Renderer representation for one authoritative rabbit snapshot.</summary>
    public RabbitObservation Observe(in RabbitSnapshot rabbit, double observerX, double observerY)
    {
        if (!double.IsFinite(observerX))
            throw new ArgumentOutOfRangeException(nameof(observerX));
        if (!double.IsFinite(observerY))
            throw new ArgumentOutOfRangeException(nameof(observerY));
        return Select(rabbit, observerX, observerY);
    }

    /// <summary>Creates an observation batch from a simulation snapshot; allocation occurs outside the simulation hot path.</summary>
    public RabbitObservation[] Capture(RabbitSnapshot[] rabbits, double observerX, double observerY)
    {
        ArgumentNullException.ThrowIfNull(rabbits);
        if (!double.IsFinite(observerX))
            throw new ArgumentOutOfRangeException(nameof(observerX));
        if (!double.IsFinite(observerY))
            throw new ArgumentOutOfRangeException(nameof(observerY));

        var observations = new RabbitObservation[rabbits.Length];
        for (int i = 0; i < rabbits.Length; i++)
            observations[i] = Select(rabbits[i], observerX, observerY);
        return observations;
    }

    private RabbitObservation Select(in RabbitSnapshot rabbit, double observerX, double observerY)
    {
        if (!double.IsFinite(rabbit.X))
            throw new ArgumentOutOfRangeException(nameof(rabbit), "Rabbit X must be finite.");
        if (!double.IsFinite(rabbit.Y))
            throw new ArgumentOutOfRangeException(nameof(rabbit), "Rabbit Y must be finite.");

        double dx = rabbit.X - observerX;
        double dy = rabbit.Y - observerY;
        double distance = Math.Sqrt((dx * dx) + (dy * dy));
        if (!double.IsFinite(distance))
            throw new ArgumentOutOfRangeException(nameof(rabbit), "Rabbit-observer distance must be finite.");

        EventHorizon horizon = ObserverDistance.Select(distance, _horizons);
        return new RabbitObservation(rabbit, distance, horizon, _representations[horizon]);
    }
}

/// <summary>One rabbit's authoritative snapshot plus its observer-relative Renderer selection.</summary>
public readonly record struct RabbitObservation(
    RabbitSnapshot Rabbit,
    double Distance,
    EventHorizon Horizon,
    RendererRepresentation Representation)
{
    /// <summary>Gets the Renderer policy's preferred evaluation frequency for this horizon.</summary>
    public double PreferredUpdatesPerSecond => Horizon.UpdatesPerSecond;
}
