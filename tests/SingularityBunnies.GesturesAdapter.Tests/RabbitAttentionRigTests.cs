using System;
using NUnit.Framework;
using SingularityBunnies.GesturesAdapter;

namespace SingularityBunnies.GesturesAdapter.Tests;

[TestFixture]
public sealed class RabbitAttentionRigTests
{
    [Test]
    public void ObserverStimulusDrivesPerceptionAndIndependentEarContexts()
    {
        var rig = new RabbitAttentionRig(2892);

        rig.SetStimulus(present: true, bearingRadians: -0.6d, confidence: 0.4d);
        var orienting = rig.Advance();

        Assert.That(orienting.Attention, Is.EqualTo(RabbitAttentionState.Listening));
        Assert.That(orienting.LeftEar, Is.EqualTo(RabbitEarState.Orienting));
        Assert.That(orienting.RightEar, Is.EqualTo(RabbitEarState.Relaxed));

        rig.SetStimulus(present: true, bearingRadians: -0.6d, confidence: 0.9d);
        var listening = rig.Advance();

        Assert.That(listening.LeftEar, Is.EqualTo(RabbitEarState.Listening));
        Assert.That(listening.RightEar, Is.EqualTo(RabbitEarState.Relaxed));
        Assert.That(listening.LeftEarResponseStrength, Is.EqualTo(0.9d));
        Assert.That(listening.RightEarResponseStrength, Is.EqualTo(0d));
    }

    [Test]
    public void ThreatStimulusEscalatesAttentionAndTheTrackingEar()
    {
        var rig = new RabbitAttentionRig(17);
        rig.SetStimulus(true, 0.8d, 0.9d);
        rig.Advance();

        rig.SetStimulus(true, 0.8d, 0.9d, threat: true);
        var response = rig.Advance();

        Assert.That(response.Attention, Is.EqualTo(RabbitAttentionState.ThreatResponse));
        Assert.That(response.RightEar, Is.EqualTo(RabbitEarState.Alert));
        Assert.That(response.LeftEar, Is.EqualTo(RabbitEarState.Relaxed));
        Assert.That(response.RightEarResponseStrength, Is.EqualTo(1d));
    }

    [Test]
    public void IdenticalStimulusSequenceReplaysIdenticalStateAndOutput()
    {
        static RabbitAttentionSnapshot Run()
        {
            var rig = new RabbitAttentionRig(44);
            rig.SetStimulus(true, -0.35d, 0.8d);
            rig.Advance();
            rig.SetStimulus(true, -0.35d, 0.95d);
            return rig.Advance();
        }

        Assert.That(Run(), Is.EqualTo(Run()));
    }

    [Test]
    public void InvalidStimulusInputsAreRejected()
    {
        var rig = new RabbitAttentionRig(5);
        Assert.Throws<ArgumentOutOfRangeException>(() => rig.SetStimulus(true, double.NaN, 0.5d));
        Assert.Throws<ArgumentOutOfRangeException>(() => rig.SetStimulus(true, 0d, 1.1d));
        Assert.Throws<ArgumentException>(() => rig.SetStimulus(false, 0d, 0d, threat: true));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RabbitAttentionRig(0));
    }
}
