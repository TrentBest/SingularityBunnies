using System.Numerics;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;

namespace SingularityBunnies.VisualizeProof;

/// <summary>
/// Converts a Renderer-selected rabbit frame into an instanced Visualizer submission while
/// retaining one draw-command identity per rabbit. The shared instance stream stores each
/// authoritative transform; firstInstance selects the corresponding record.
/// </summary>
internal static class InstancedRabbitFrame
{
    private static readonly VisualizerResourceId InstanceResourceId = new(4);

    public static VisualizerFrame Create(RendererVisualizerFrame source, VisualizerResourceCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(catalog);

        var sourceCommands = source.Frame.Commands;
        var instances = new VisualizerInstance[sourceCommands.Count];
        var commands = new VisualizerDrawCommand[sourceCommands.Count];

        for (var index = 0; index < sourceCommands.Count; index++)
        {
            var command = sourceCommands[index];
            instances[index] = new VisualizerInstance(command.WorldTransform, Vector4.One);
            commands[index] = new VisualizerDrawCommand(
                command.Geometry,
                command.Material,
                Matrix4x4.Identity,
                command.IndexCount,
                command.FirstIndex,
                command.BaseVertex,
                command.Representation,
                InstanceResourceId,
                instanceCount: 1,
                firstInstance: index,
                entity: command.Entity,
                partId: command.PartId,
                semanticRole: command.SemanticRole);
        }

        if (instances.Length > 0)
            catalog.SetInstances(InstanceResourceId, new VisualizerInstanceBuffer((ulong)source.SourceRevision, instances));

        return new VisualizerFrame(source.Frame.View, commands);
    }
}
