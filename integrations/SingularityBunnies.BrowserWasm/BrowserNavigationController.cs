using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.FSM_UserIO;

namespace SingularityBunnies.BrowserWasm;

/// <summary>
/// Host-authoritative first-person navigation. Browser events are translated into FSM_UserIO
/// semantic interactions before they can change the observer pose.
/// </summary>
internal sealed class BrowserNavigationController
{
    private const string NavigationSchema = "fsm-userio.first-person-navigation.v1";
    private readonly Dictionary<string, (long Lease, SemanticInteraction Interaction)> _keys = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _pointerLeases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _activeSources = new(StringComparer.Ordinal);
    private readonly InteractionCapability _move = new("navigation.move", InteractionMode.Express);
    private readonly InteractionCapability _look = new("navigation.look", InteractionMode.Express);
    private readonly InteractionCapability _speed = new("navigation.speed", InteractionMode.Express);
    private long _nextLease;
    private bool _focused = true;
    private bool _sprinting;
    private float _x;
    private float _y;
    private float _z = 50f;
    private float _yaw;
    private float _pitch;
    private int _observerRevision = 1;

    public bool SetKey(string key, bool pressed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        key = key.Trim().ToLowerInvariant();
        if (key is not ("w" or "a" or "s" or "d" or "q" or "e" or "shift"
            or "arrowup" or "arrowdown" or "arrowleft" or "arrowright"))
            return false;

        if (!pressed)
        {
            if (key == "shift")
            {
                _sprinting = false;
                return true;
            }

            if (_keys.Remove(key, out var active))
                Release("keyboard:" + key, active.Lease);
            return true;
        }

        if (!_focused || _keys.ContainsKey(key))
            return _focused;

        if (key == "shift")
        {
            var interaction = CreateInteraction("workshop." + _speed.Name, "keyboard.key-down", "navigation.sprint", "keyboard",
                new NavigationDelta(0, 0, 0, 0, 0, 1));
            _sprinting = interaction.Intent.Name == "workshop.navigation.speed";
            return true;
        }

        var delta = key switch
        {
            "w" or "arrowup" => new NavigationDelta(1, 0, 0, 0, 0, 0),
            "s" or "arrowdown" => new NavigationDelta(-1, 0, 0, 0, 0, 0),
            "a" or "arrowleft" => new NavigationDelta(0, -1, 0, 0, 0, 0),
            "d" or "arrowright" => new NavigationDelta(0, 1, 0, 0, 0, 0),
            "e" => new NavigationDelta(0, 0, 0, 0, 1, 0),
            "q" => new NavigationDelta(0, 0, 0, 0, -1, 0),
            _ => throw new InvalidOperationException("Unsupported navigation key.")
        };
        var source = "keyboard:" + key;
        var lease = Acquire(source);
        _keys[key] = (lease, CreateInteraction("workshop." + _move.Name, "keyboard.key-down", "move.axis", source, delta));
        return true;
    }

    public bool BeginPointer(string pointerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pointerId);
        if (!_focused || _pointerLeases.ContainsKey(pointerId))
            return false;
        _pointerLeases[pointerId] = Acquire("pointer:" + pointerId);
        return true;
    }

    public bool ApplyPointerDelta(string pointerId, double deltaX, double deltaY)
    {
        if (!_pointerLeases.TryGetValue(pointerId, out var lease)
            || !IsActive("pointer:" + pointerId, lease))
            return false;
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY)
            || Math.Abs(deltaX) > 10000d || Math.Abs(deltaY) > 10000d)
            throw new ArgumentOutOfRangeException(nameof(deltaX), "Pointer deltas must be finite and bounded.");

        var interaction = CreateInteraction("workshop." + _look.Name, "pointer.relative-motion", "look.delta",
            "pointer:" + pointerId, new NavigationDelta(0, 0, deltaX, deltaY, 0, 0));
        var delta = Read(interaction);
        _yaw -= (float)delta.YawDegrees * 0.004f;
        _pitch = Math.Clamp(_pitch - (float)delta.PitchDegrees * 0.004f, -1.15f, 1.15f);
        _observerRevision++;
        return true;
    }

    public void EndPointer(string pointerId)
    {
        if (_pointerLeases.Remove(pointerId, out var lease))
            Release("pointer:" + pointerId, lease);
    }

    public void ClearInputSources()
    {
        _focused = false;
        _keys.Clear();
        _pointerLeases.Clear();
        _activeSources.Clear();
        _sprinting = false;
    }

    public void RestoreInputFocus() => _focused = true;

    public string CaptureObserver()
    {
        var forward = new Vector3(MathF.Sin(_yaw) * MathF.Cos(_pitch), MathF.Sin(_pitch),
            -MathF.Cos(_yaw) * MathF.Cos(_pitch));
        var speed = _sprinting ? 0.55f : 0.22f;
        var forwardAxis = 0f;
        var strafeAxis = 0f;
        var verticalAxis = 0f;
        foreach (var active in _keys.Values)
        {
            if (!IsActive(active.Interaction.Observation?.Source ?? string.Empty, active.Lease))
                continue;
            var delta = Read(active.Interaction);
            forwardAxis += (float)delta.Forward;
            strafeAxis += (float)delta.Strafe;
            verticalAxis += (float)delta.Vertical;
        }

        var right = new Vector3(MathF.Cos(_yaw), 0f, MathF.Sin(_yaw));
        var movement = forward * forwardAxis + right * strafeAxis + Vector3.UnitY * verticalAxis;
        if (movement.LengthSquared() > 1f)
            movement = Vector3.Normalize(movement);
        if (movement.LengthSquared() > 0f)
        {
            var next = new Vector3(_x, _y, _z) + movement * speed;
            _x = Math.Clamp(next.X, -60f, 60f);
            _y = Math.Clamp(next.Y, -24f, 24f);
            _z = Math.Clamp(next.Z, -60f, 80f);
            _observerRevision++;
        }

        var target = new Vector3(_x, _y, _z) + forward * 50f;
        return JsonSerializer.Serialize(
            new NavigationObserver(_x, _y, _z, target.X, target.Y, target.Z, _observerRevision),
            NavigationJsonContext.Default.NavigationObserver);
    }

    private SemanticInteraction CreateInteraction(
        string intent,
        string observation,
        string expression,
        string source,
        NavigationDelta delta)
    {
        var timestamp = DateTimeOffset.UtcNow;
        return new SemanticInteraction(
            new SemanticIntent(intent),
            new InteractionContext(Guid.NewGuid(), ParticipantId: "bunnies-field-visitor"),
            new SemanticObservation(observation, timestamp, source, Confidence: 1d),
            new SemanticExpression(expression, timestamp, source),
            new SemanticPayload("application/json", NavigationSchema, JsonSerializer.SerializeToUtf8Bytes(delta, NavigationJsonContext.Default.NavigationDelta)));
    }

    private static NavigationDelta Read(SemanticInteraction interaction)
    {
        if (interaction.Payload is null
            || interaction.Payload.MediaType != "application/json"
            || interaction.Payload.Schema != NavigationSchema)
            throw new InvalidOperationException("The host rejected an unknown FSM_UserIO navigation payload.");
        var delta = JsonSerializer.Deserialize(interaction.Payload.Data.Span, NavigationJsonContext.Default.NavigationDelta)
            ?? throw new InvalidOperationException("The navigation payload was empty.");
        if (!double.IsFinite(delta.Forward) || !double.IsFinite(delta.Strafe)
            || !double.IsFinite(delta.YawDegrees) || !double.IsFinite(delta.PitchDegrees)
            || !double.IsFinite(delta.Vertical))
            throw new ArgumentOutOfRangeException(nameof(interaction), "Navigation values must be finite.");
        return delta;
    }

    private long Acquire(string source)
    {
        if (!_focused)
            throw new InvalidOperationException("Input cannot be acquired while the browser host is unfocused.");
        var lease = checked(++_nextLease);
        _activeSources[source] = lease;
        return lease;
    }

    private bool IsActive(string source, long lease) =>
        _focused && _activeSources.TryGetValue(source, out var current) && current == lease;

    private void Release(string source, long lease)
    {
        if (IsActive(source, lease))
            _activeSources.Remove(source);
    }

    internal sealed record NavigationObserver(float X, float Y, float Z, float TargetX, float TargetY, float TargetZ, int ObserverRevision);

    internal sealed record NavigationDelta(
        double Forward, double Strafe, double YawDegrees, double PitchDegrees, double Vertical, double Sprint);
}

[System.Text.Json.Serialization.JsonSerializable(typeof(BrowserNavigationController.NavigationDelta))]
[System.Text.Json.Serialization.JsonSerializable(typeof(BrowserNavigationController.NavigationObserver))]
internal partial class NavigationJsonContext : System.Text.Json.Serialization.JsonSerializerContext
{
}
