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

    private sealed class RabbitBehaviorContext : IStateContext
    {
        public string Name { get; set; } = "rabbit.integration-fixture";
        public bool IsValid { get; set; } = true;
        public bool ShouldRest { get; set; }
        public int WanderingUpdates { get; set; }
        public int RestingUpdates { get; set; }
    }
}
