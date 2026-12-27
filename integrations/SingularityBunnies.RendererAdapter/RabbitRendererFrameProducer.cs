using System;
using System.Numerics;
using SingularityBunnies.Core;
using TheSingularityWorkshop.Renderer;

namespace SingularityBunnies.RendererAdapter;

/// <summary>
/// Produces source- and observer-bound Renderer frames while rejecting stale or duplicate revisions.
/// </summary>
/// <remarks>
/// The host owns the camera matrices and observer revision; Bunnies owns the population snapshots;
/// Renderer owns the scene/frame contracts. This adapter composes those authorities without
/// advancing simulation state or manufacturing a new source revision when only the camera moves.
/// </remarks>
public sealed class RabbitRendererFrameProducer
{
    private readonly object _gate = new();
    private readonly RabbitSceneSnapshotFactory _sceneFactory;
    private readonly string _observerId;
    private long _lastSourceRevision = -1;
    private long _lastObserverRevision = -1;
    private string? _lastSourceRevisionId;

    /// <summary>Creates a frame producer bound to one stable host observer identity.</summary>
    public RabbitRendererFrameProducer(RabbitSceneSnapshotFactory sceneFactory, string observerId)
    {
        ArgumentNullException.ThrowIfNull(sceneFactory);
        ArgumentException.ThrowIfNullOrWhiteSpace(observerId);
        _sceneFactory = sceneFactory;
        _observerId = observerId;
    }

    /// <summary>
    /// Captures a Renderer frame for the exact population revision and host-supplied observer view.
    /// Source and observer revisions may advance independently, but neither may move backwards.
    /// </summary>
    public ObserverPresentationFrame Capture(
        RabbitSnapshot[] rabbits,
        long sourceRevision,
        string sourceRevisionId,
        RenderView view,
        long observerRevision)
    {
        ArgumentNullException.ThrowIfNull(rabbits);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRevisionId);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRevision);
        ArgumentOutOfRangeException.ThrowIfNegative(observerRevision);

        lock (_gate)
        {
            if (sourceRevision < _lastSourceRevision)
                throw new InvalidOperationException("A stale rabbit population revision cannot replace a newer Renderer frame.");
            if (observerRevision < _lastObserverRevision)
                throw new InvalidOperationException("A stale host observer revision cannot replace a newer Renderer frame.");
            if (sourceRevision == _lastSourceRevision && observerRevision == _lastObserverRevision)
                throw new InvalidOperationException("A duplicate source/observer revision pair cannot be submitted twice.");
            if (sourceRevision == _lastSourceRevision &&
                !StringComparer.Ordinal.Equals(sourceRevisionId, _lastSourceRevisionId))
                throw new InvalidOperationException("A source revision cannot be reused with a different source revision identity.");

            var snapshot = _sceneFactory.Capture(
                rabbits,
                sourceRevision,
                sourceRevisionId,
                view.ObserverPosition.X,
                view.ObserverPosition.Y);
            var request = new ObserverPresentationRequest(
                _observerId,
                snapshot.SourceId,
                snapshot.SourceRevision,
                snapshot.CoordinateFrame,
                snapshot.SpatialUnit,
                ObserverPresentationMode.NaturalOpaque,
                PerceptionChannel.Visible);
            var frame = new ObserverPresentationFrame(snapshot, view, request, observerRevision);

            // Advance the acceptance watermark only after the complete Renderer frame exists.
            _lastSourceRevision = sourceRevision;
            _lastObserverRevision = observerRevision;
            _lastSourceRevisionId = sourceRevisionId;
            return frame;
        }
    }
}
