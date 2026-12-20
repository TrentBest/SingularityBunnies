using System;
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_API.IntegerBacked;

namespace SingularityBunnies.GesturesAdapter;

/// <summary>Observer-driven attention state projected from an integer-backed FSM_API handle.</summary>
public enum RabbitAttentionState
{
    Unaware = 0,
    Listening = 1,
    ThreatResponse = 2
}

/// <summary>Independent local response state for one rabbit ear.</summary>
public enum RabbitEarState
{
    Relaxed = 0,
    Orienting = 1,
    Listening = 2,
    Alert = 3,
    Settling = 4
}

/// <summary>
/// Deterministic one-rabbit attention fixture. Perception and the two ear processes
/// are separate FSM_API handles with distinct caller-owned contexts and ordered groups.
/// This is a native behavior proof, not a population-wide scheduler or physical rig.
/// </summary>
public sealed class RabbitAttentionRig
{
    private const int PerceptionFsmId = 0;
    private const int EarFsmIdBase = 1;
    private const int PerceptionGroup = 0;
    private const int ArticulationGroup = 1;
    private const double FacingBoundaryRadians = Math.PI / 2d;

    private readonly FSMRuntime _runtime = new();
    private readonly PerceptionContext _perception;
    private readonly EarContext _leftEar;
    private readonly EarContext _rightEar;
    private readonly FSMHandleInt _perceptionHandle;
    private readonly FSMHandleInt _leftEarHandle;
    private readonly FSMHandleInt _rightEarHandle;

    public RabbitAttentionRig(long rabbitId)
    {
        if (rabbitId <= 0) throw new ArgumentOutOfRangeException(nameof(rabbitId));
        RabbitId = rabbitId;
        _perception = new PerceptionContext(rabbitId);
        _leftEar = new EarContext(rabbitId, "left-ear", true, _perception);
        _rightEar = new EarContext(rabbitId, "right-ear", false, _perception);

        _runtime.Register(new FSMBuilderInt(PerceptionFsmId, processRate: -1, processingGroupID: PerceptionGroup)
            .State((int)RabbitAttentionState.Unaware)
            .State((int)RabbitAttentionState.Listening)
            .State((int)RabbitAttentionState.ThreatResponse)
            .WithInitialState((int)RabbitAttentionState.Unaware)
            .Transition((int)RabbitAttentionState.Unaware, (int)RabbitAttentionState.Listening,
                state => ((PerceptionContext)state).StimulusPresent && ((PerceptionContext)state).Confidence >= 0.25d && !((PerceptionContext)state).Threat)
            .Transition((int)RabbitAttentionState.Unaware, (int)RabbitAttentionState.ThreatResponse,
                state => ((PerceptionContext)state).StimulusPresent && ((PerceptionContext)state).Threat)
            .Transition((int)RabbitAttentionState.Listening, (int)RabbitAttentionState.ThreatResponse,
                state => ((PerceptionContext)state).StimulusPresent && ((PerceptionContext)state).Threat)
            .Transition((int)RabbitAttentionState.Listening, (int)RabbitAttentionState.Unaware,
                state => !((PerceptionContext)state).StimulusPresent)
            .Transition((int)RabbitAttentionState.ThreatResponse, (int)RabbitAttentionState.Listening,
                state => ((PerceptionContext)state).StimulusPresent && !((PerceptionContext)state).Threat && ((PerceptionContext)state).Confidence >= 0.25d)
            .Transition((int)RabbitAttentionState.ThreatResponse, (int)RabbitAttentionState.Unaware,
                state => !((PerceptionContext)state).StimulusPresent)
            .BuildDefinition(), processingGroupID: PerceptionGroup);

        _runtime.Register(CreateEarDefinition(EarFsmIdBase), processingGroupID: ArticulationGroup);
        _runtime.Register(CreateEarDefinition(EarFsmIdBase + 1), processingGroupID: ArticulationGroup);
        _perceptionHandle = _runtime.CreateInstance(PerceptionFsmId, _perception);
        _leftEarHandle = _runtime.CreateInstance(EarFsmIdBase, _leftEar);
        _rightEarHandle = _runtime.CreateInstance(EarFsmIdBase + 1, _rightEar);
    }

    public long RabbitId { get; }

    /// <summary>Sets the observer stimulus for the next deterministic advance.</summary>
    /// <param name="bearingRadians">Bearing relative to the rabbit's forward axis; positive is right.</param>
    public void SetStimulus(bool present, double bearingRadians, double confidence, bool threat = false)
    {
        if (!double.IsFinite(bearingRadians)) throw new ArgumentOutOfRangeException(nameof(bearingRadians));
        if (!double.IsFinite(confidence) || confidence < 0d || confidence > 1d)
            throw new ArgumentOutOfRangeException(nameof(confidence));
        if (threat && !present) throw new ArgumentException("A threat requires a present stimulus.", nameof(threat));
        _perception.StimulusPresent = present;
        _perception.BearingRadians = NormalizeAngle(bearingRadians);
        _perception.Confidence = present ? confidence : 0d;
        _perception.Threat = threat;
    }

    /// <summary>Advances perception first, then independent left/right ear FSMs.</summary>
    public RabbitAttentionSnapshot Advance()
    {
        _runtime.Update(PerceptionGroup);
        _runtime.Update(ArticulationGroup);
        return Capture();
    }

    public RabbitAttentionSnapshot Capture() => new(
        RabbitId,
        (RabbitAttentionState)_perceptionHandle.CurrentStateID,
        (RabbitEarState)_leftEarHandle.CurrentStateID,
        (RabbitEarState)_rightEarHandle.CurrentStateID,
        _leftEar.DesiredBearingRadians,
        _rightEar.DesiredBearingRadians,
        _leftEar.ResponseStrength,
        _rightEar.ResponseStrength);

    private static TheSingularityWorkshop.FSM_API.IntegerBacked.FSM CreateEarDefinition(int fsmId) =>
        new FSMBuilderInt(fsmId, processRate: -1, processingGroupID: ArticulationGroup)
            .State((int)RabbitEarState.Relaxed, onUpdate: UpdateEar)
            .State((int)RabbitEarState.Orienting, onUpdate: UpdateEar)
            .State((int)RabbitEarState.Listening, onUpdate: UpdateEar)
            .State((int)RabbitEarState.Alert, onUpdate: UpdateEar)
            .State((int)RabbitEarState.Settling, onUpdate: UpdateEar)
            .WithInitialState((int)RabbitEarState.Relaxed)
            .Transition((int)RabbitEarState.Relaxed, (int)RabbitEarState.Orienting, state => ShouldOrient((EarContext)state))
            .Transition((int)RabbitEarState.Orienting, (int)RabbitEarState.Alert, state => ((EarContext)state).Parent.Threat && ShouldOrient((EarContext)state))
            .Transition((int)RabbitEarState.Orienting, (int)RabbitEarState.Listening, state => ShouldListen((EarContext)state))
            .Transition((int)RabbitEarState.Orienting, (int)RabbitEarState.Settling, state => !((EarContext)state).Parent.StimulusPresent)
            .Transition((int)RabbitEarState.Listening, (int)RabbitEarState.Alert, state => ((EarContext)state).Parent.Threat)
            .Transition((int)RabbitEarState.Listening, (int)RabbitEarState.Settling, state => !((EarContext)state).Parent.StimulusPresent)
            .Transition((int)RabbitEarState.Alert, (int)RabbitEarState.Settling, state => !((EarContext)state).Parent.Threat)
            .Transition((int)RabbitEarState.Settling, (int)RabbitEarState.Orienting, state => ShouldOrient((EarContext)state))
            .Transition((int)RabbitEarState.Settling, (int)RabbitEarState.Relaxed, state => !((EarContext)state).Parent.StimulusPresent)
            .BuildDefinition();

    private static bool ShouldOrient(EarContext ear) =>
        ear.Parent.StimulusPresent && ear.Parent.Confidence >= 0.25d &&
        (ear.IsLeft ? ear.Parent.BearingRadians <= 0d : ear.Parent.BearingRadians >= 0d);

    private static bool ShouldListen(EarContext ear) =>
        ShouldOrient(ear) && ear.Parent.Confidence >= 0.65d && !ear.Parent.Threat;

    private static void UpdateEar(IStateContext state)
    {
        var ear = (EarContext)state;
        ear.DesiredBearingRadians = ear.Parent.StimulusPresent
            ? ear.Parent.BearingRadians
            : 0d;
        ear.ResponseStrength = ShouldOrient(ear)
            ? (ear.Parent.Threat ? 1d : ear.Parent.Confidence)
            : 0d;
    }

    private static double NormalizeAngle(double value)
    {
        double full = Math.PI * 2d;
        value %= full;
        if (value > Math.PI) value -= full;
        if (value < -Math.PI) value += full;
        return value;
    }

    private sealed class PerceptionContext : IStateContext
    {
        public PerceptionContext(long rabbitId) => Name = $"rabbit-{rabbitId}-perception";
        public bool StimulusPresent { get; set; }
        public double BearingRadians { get; set; }
        public double Confidence { get; set; }
        public bool Threat { get; set; }
        public string Name { get; set; }
        public bool IsValid { get; set; } = true;
    }

    private sealed class EarContext : IStateContext
    {
        public EarContext(long rabbitId, string partId, bool isLeft, PerceptionContext parent)
        {
            Name = $"rabbit-{rabbitId}-{partId}";
            IsLeft = isLeft;
            Parent = parent;
        }
        public bool IsLeft { get; }
        public PerceptionContext Parent { get; }
        public double DesiredBearingRadians { get; set; }
        public double ResponseStrength { get; set; }
        public string Name { get; set; }
        public bool IsValid { get; set; } = true;
    }
}

/// <summary>Immutable deterministic projection of perception and independent ear FSM state.</summary>
public readonly record struct RabbitAttentionSnapshot(
    long RabbitId,
    RabbitAttentionState Attention,
    RabbitEarState LeftEar,
    RabbitEarState RightEar,
    double LeftEarBearingRadians,
    double RightEarBearingRadians,
    double LeftEarResponseStrength,
    double RightEarResponseStrength);
