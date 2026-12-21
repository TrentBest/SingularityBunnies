using System;
using System.Collections.Generic;

namespace SingularityBunnies.Core;

/// <summary>Outcome of a host-authorized rabbit-to-collectible command.</summary>
public enum RabbitConversionStatus
{
    Converted,
    Replayed,
    Unauthorized,
    RabbitUnavailable,
    IdempotencyConflict
}

/// <summary>
/// Immutable provenance for one simulated rabbit-foot collectible.
/// This is a game-domain record, not a real-world item or redeemable asset.
/// </summary>
public sealed record RabbitFootCollectible(
    string CollectibleId,
    string WorldId,
    long SourceRabbitId,
    long SourceWorldRevision,
    long SourceSimulationTick,
    string ActivityId,
    string OwnerVisitorId);

/// <summary>Result returned by the Bunnies-owned conversion transition.</summary>
public sealed record RabbitConversionResult(
    RabbitConversionStatus Status,
    RabbitFootCollectible? Collectible,
    long WorldRevision)
{
    public bool Succeeded => Status is RabbitConversionStatus.Converted or RabbitConversionStatus.Replayed;
}

/// <summary>
/// In-process domain coordinator for the simulated rabbit conversion lifecycle.
/// The host must authorize the visitor and serialize competing world mutations.
/// This class provides process-local idempotency only; it is not durable storage,
/// cross-process synchronization, identity, transport, or a market/wallet service.
/// </summary>
public sealed class RabbitConversionService
{
    public const string ReturnVisitActivityId = "return-visit-rabbit-conversion";

    private readonly object _gate = new();
    private readonly RabbitPopulation _population;
    private readonly string _worldId;
    private readonly Dictionary<string, RequestRecord> _requests = new(StringComparer.Ordinal);
    private readonly Dictionary<long, RabbitFootCollectible> _convertedRabbits = new();
    private long _worldRevision;

    public RabbitConversionService(string worldId, RabbitPopulation population, long initialWorldRevision = 0)
    {
        if (string.IsNullOrWhiteSpace(worldId)) throw new ArgumentException("A stable world identity is required.", nameof(worldId));
        if (initialWorldRevision < 0) throw new ArgumentOutOfRangeException(nameof(initialWorldRevision));
        _worldId = worldId;
        _population = population ?? throw new ArgumentNullException(nameof(population));
        _worldRevision = initialWorldRevision;
    }

    public string WorldId => _worldId;

    public long WorldRevision
    {
        get { lock (_gate) return _worldRevision; }
    }

    /// <summary>
    /// Converts one currently active simulated rabbit after the trusted host has authorized
    /// this visitor. Repeating the same request returns the original result; a different
    /// request cannot convert the same rabbit again.
    /// </summary>
    public RabbitConversionResult Convert(
        long rabbitId,
        string visitorId,
        string requestId,
        bool hostAuthorized)
    {
        if (rabbitId <= 0) throw new ArgumentOutOfRangeException(nameof(rabbitId));
        if (string.IsNullOrWhiteSpace(visitorId)) throw new ArgumentException("A visitor session identifier is required.", nameof(visitorId));
        if (string.IsNullOrWhiteSpace(requestId)) throw new ArgumentException("An idempotency request identifier is required.", nameof(requestId));

        if (!hostAuthorized)
            return new RabbitConversionResult(RabbitConversionStatus.Unauthorized, null, WorldRevision);

        lock (_gate)
        {
            if (_requests.TryGetValue(requestId, out RequestRecord? prior))
            {
                if (prior.RabbitId != rabbitId || !StringComparer.Ordinal.Equals(prior.VisitorId, visitorId))
                    return new RabbitConversionResult(RabbitConversionStatus.IdempotencyConflict, null, _worldRevision);

                return new RabbitConversionResult(RabbitConversionStatus.Replayed, prior.Collectible, prior.WorldRevision);
            }

            if (_convertedRabbits.ContainsKey(rabbitId) || !_population.TryRemoveRabbit(rabbitId, out RabbitSnapshot source))
                return new RabbitConversionResult(RabbitConversionStatus.RabbitUnavailable, null, _worldRevision);

            _worldRevision++;
            var collectible = new RabbitFootCollectible(
                CollectibleId: $"rabbit-foot:{_worldId}:{rabbitId}",
                WorldId: _worldId,
                SourceRabbitId: source.Id,
                SourceWorldRevision: _worldRevision,
                SourceSimulationTick: _population.Tick,
                ActivityId: ReturnVisitActivityId,
                OwnerVisitorId: visitorId);
            _convertedRabbits.Add(rabbitId, collectible);
            _requests.Add(requestId, new RequestRecord(rabbitId, visitorId, collectible, _worldRevision));
            return new RabbitConversionResult(RabbitConversionStatus.Converted, collectible, _worldRevision);
        }
    }

    private sealed record RequestRecord(long RabbitId, string VisitorId, RabbitFootCollectible Collectible, long WorldRevision);
}
