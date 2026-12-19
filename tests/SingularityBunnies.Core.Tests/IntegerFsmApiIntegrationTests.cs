using System.Linq;
using NUnit.Framework;
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_API.IntegerBacked;

namespace SingularityBunnies.Core.Tests;

[TestFixture]
public sealed class IntegerFsmApiIntegrationTests
{
    [Test]
    public void IntegerBackedRuntimeOwnsRabbitBehaviorStateAndTransitions()
    {
        var runtime = new FSMRuntime();
        var context = new RabbitBehaviorContext();

        var definition = new FSMBuilderInt(
                fsmID: 71,
                processRate: -1,
                processingGroupID: 9)
            .State(0, onUpdate: state => ((RabbitBehaviorContext)state).WanderingUpdates++)
            .State(1, onUpdate: state => ((RabbitBehaviorContext)state).RestingUpdates++)
            .WithInitialState(0)
            .Transition(0, 1, state => ((RabbitBehaviorContext)state).ShouldRest)
            .Transition(1, 0, state => !((RabbitBehaviorContext)state).ShouldRest)
            .BuildDefinition();

        runtime.Register(definition, processingGroupID: 9);
        FSMHandleInt handle = runtime.CreateInstance(71, context);

        runtime.Update(9);

        Assert.That(handle.CurrentStateID, Is.EqualTo(0));
        Assert.That(context.WanderingUpdates, Is.EqualTo(1));
        Assert.That(context.RestingUpdates, Is.Zero);

        context.ShouldRest = true;
        runtime.Update(9);

        Assert.That(handle.CurrentStateID, Is.EqualTo(1));
        Assert.That(context.WanderingUpdates, Is.EqualTo(2));

        context.ShouldRest = false;
        runtime.Update(9);

        Assert.That(handle.CurrentStateID, Is.EqualTo(0));
        Assert.That(context.RestingUpdates, Is.EqualTo(1));
    }

    [Test]
    public void IntegerRuntimeStaggersRabbitCohortsAcrossProcessingGroups()
    {
        const int groupCount = 4;
        const int rabbitCount = 8;
        var runtime = new FSMRuntime();
        var contexts = new RabbitScheduleContext[rabbitCount];

        for (int group = 0; group < groupCount; group++)
        {
            int fsmId = 80 + group;
            var definition = new FSMBuilderInt(
                    fsmID: fsmId,
                    processRate: -1,
                    processingGroupID: group)
                .State(0, onUpdate: state => ((RabbitScheduleContext)state).Updates++)
                .WithInitialState(0)
                .BuildDefinition();

            runtime.Register(definition, processingGroupID: group);
        }

        for (int i = 0; i < rabbitCount; i++)
        {
            int group = (i + 1) % groupCount;
            contexts[i] = new RabbitScheduleContext();
            runtime.CreateInstance(80 + group, contexts[i]);
        }

        // One processing group is advanced per host frame. Each cohort therefore
        // receives one FSM_API update every four frames, without a Bunnies scheduler.
        for (int frame = 0; frame < groupCount; frame++)
            runtime.Update(frame);

        Assert.That(contexts.Count(context => context.Updates == 1), Is.EqualTo(rabbitCount));
        Assert.That(contexts.All(context => context.Updates <= 1), Is.True);

        for (int frame = 0; frame < groupCount; frame++)
            runtime.Update(frame);

        Assert.That(contexts.All(context => context.Updates == 2), Is.True);
    }

    [Test]
    public void IntegerRuntimeProcessRateControlsCallsWithinAProcessingGroup()
    {
        var runtime = new FSMRuntime();
        var context = new RabbitScheduleContext();
        var definition = new FSMBuilderInt(fsmID: 90, processRate: 3, processingGroupID: 12)
            .State(0, onUpdate: state => ((RabbitScheduleContext)state).Updates++)
            .WithInitialState(0)
            .BuildDefinition();

        runtime.Register(definition, processingGroupID: 12);
        runtime.CreateInstance(90, context);

        runtime.Update(12);
        runtime.Update(12);
        Assert.That(context.Updates, Is.Zero);

        runtime.Update(12);
        Assert.That(context.Updates, Is.EqualTo(1));

        runtime.Update(12);
        runtime.Update(12);
        Assert.That(context.Updates, Is.EqualTo(1));

        runtime.Update(12);
        Assert.That(context.Updates, Is.EqualTo(2));
    }

    private sealed class RabbitScheduleContext : IStateContext
    {
        public string Name { get; set; } = "rabbit.schedule-fixture";
        public bool IsValid { get; set; } = true;
        public int Updates { get; set; }
    }

    private sealed class RabbitBehaviorContext : IStateContext
    {
        public string Name { get; set; } = "rabbit.integration-fixture";
        public bool IsValid { get; set; } = true;
        public bool ShouldRest { get; set; }
        public int WanderingUpdates { get; set; }
        public int RestingUpdates { get; set; }
    }
}
