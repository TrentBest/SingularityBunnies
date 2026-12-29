using System.Numerics;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using SingularityBunnies.Core;
using SingularityBunnies.RendererAdapter;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

namespace SingularityBunnies.BrowserWasm;

/// <summary>
/// Browser-callable owner of the authoritative .NET population → Renderer → Visualize frame path.
/// JavaScript owns scheduling and WebGPU delivery; this class never simulates rabbits in JavaScript.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class RabbitBrowserExports
{
    private static RabbitPopulation? _population;
    private static RabbitRendererFrameProducer? _frameProducer;
    private static RabbitSceneSnapshotFactory? _sceneFactory;
    private static VisualizerResourceCatalog? _catalog;
    private static RendererFrameAdapter? _visualizeAdapter;
    private static long _captureCount;

    [JSExport]
    public static string Initialize(int capacity, int founders, long seed, double habitatRadius)
    {
        if (capacity <= 0 || founders <= 0 || founders > capacity)
            throw new ArgumentOutOfRangeException(nameof(founders), "Founders must be positive and not exceed population capacity.");
        if (!double.IsFinite(habitatRadius) || habitatRadius <= 0d)
            throw new ArgumentOutOfRangeException(nameof(habitatRadius));

        var scenario = new PopulationScenario(
            capacity: capacity,
            seed: unchecked((ulong)seed),
            energyDrainPerTick: 0.0001f,
            movementDistancePerTick: 0.05d,
            minimumWanderLegTicks: 36,
            maximumWanderLegTicks: 96);
        var population = new RabbitPopulation(scenario);
        population.PopulateHabitat(founders, 0d, 0d, habitatRadius);

        var horizons = new[]
        {
            new EventHorizon("Interactive", 3d, 60d),
            new EventHorizon("Near", 8d, 30d),
            new EventHorizon("Distant", 16d, 10d),
            new EventHorizon("Aggregate", 24d, 2d),
            new EventHorizon("Semantic", 1_000_000d, 0.25d)
        };
        var representations = new[]
        {
            RendererRepresentation.Interactive,
            RendererRepresentation.Near,
            RendererRepresentation.Distant,
            RendererRepresentation.Aggregate,
            RendererRepresentation.Semantic
        };
        var geometry = CreateRabbitSilhouette();
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(1), geometry);
        catalog.SetMaterial(
            new VisualizerResourceId(2),
            new VisualizerMaterial(1, new Vector4(0.62f, 0.78f, 0.60f, 1f)));
        catalog.SetMaterial(
            new VisualizerResourceId(3),
            new VisualizerMaterial(1, new Vector4(0.76f, 0.66f, 0.49f, 1f)));

        _population = population;
        _sceneFactory = new RabbitSceneSnapshotFactory(
            new RabbitObservationPolicy(horizons, representations),
            geometry.Indices.Count);
        _frameProducer = new RabbitRendererFrameProducer(_sceneFactory, "bunnies-live-browser-observer");
        _catalog = catalog;
        _visualizeAdapter = new RendererFrameAdapter();
        _captureCount = 0;

        return $$"""{"status":"ready","sourceId":"SingularityBunnies.RabbitPopulation","founders":{{founders}},"capacity":{{capacity}},"seed":{{seed}}}""";
    }

    [JSExport]
    public static string CaptureNextFrame(
        int ticks,
        float observerX,
        float observerY,
        float observerZ,
        float targetX,
        float targetY,
        float targetZ,
        long observerRevision)
    {
        var population = _population ?? throw new InvalidOperationException("Initialize the browser population before capturing frames.");
        var producer = _frameProducer ?? throw new InvalidOperationException("The Renderer frame producer is not initialized.");
        var catalog = _catalog ?? throw new InvalidOperationException("The Visualize resource catalog is not initialized.");
        var adapter = _visualizeAdapter ?? throw new InvalidOperationException("The Visualize adapter is not initialized.");
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        ArgumentOutOfRangeException.ThrowIfNegative(observerRevision);

        population.Advance(ticks);
        var statistics = population.CaptureStatistics();
        var rabbits = population.CaptureSnapshot();
        var observerPosition = new Vector3(observerX, observerY, observerZ);
        var target = new Vector3(targetX, targetY, targetZ);
        var viewMatrix = Matrix4x4.CreateLookAt(observerPosition, target, Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(0.8f, 16f / 9f, 0.1f, 1000f);
        var view = new RenderView(observerPosition, viewMatrix, projection);
        var sourceRevisionId = $"seed-{population.Seed:X}-tick-{statistics.Tick}";
        var rendererFrame = producer.Capture(
            rabbits,
            statistics.Tick,
            sourceRevisionId,
            view,
            observerRevision).Frame;
        var visualizerFrame = adapter.AdaptWithProvenance(rendererFrame);
        var instancedFrame = InstancedRabbitFrame.Create(visualizerFrame, catalog);
        var provenance = new VisualizerFrameProvenance(
            visualizerFrame.SourceId,
            visualizerFrame.SourceRevision,
            visualizerFrame.SourceRevisionId,
            visualizerFrame.ObserverId,
            visualizerFrame.ObserverRevision,
            visualizerFrame.CoordinateFrame,
            visualizerFrame.SpatialUnit);
        var submission = VisualizerFrameSubmissionExporter.Export(instancedFrame, catalog, provenance);
        _captureCount++;

        return submission;
    }

    private static VisualizerGeometry CreateRabbitSilhouette()
    {
        var vertices = new List<VisualizerVertex>();
        var indices = new List<uint>();
        AddEllipse(vertices, indices, -0.04f, 0f, 0.25f, 0.15f, 12);
        AddEllipse(vertices, indices, 0.20f, 0.035f, 0.13f, 0.12f, 10);
        AddEllipse(vertices, indices, -0.30f, 0.025f, 0.065f, 0.065f, 8);
        AddTriangle(vertices, indices, new Vector2(0.13f, 0.12f), new Vector2(0.10f, 0.38f), new Vector2(0.20f, 0.34f));
        AddTriangle(vertices, indices, new Vector2(0.22f, 0.13f), new Vector2(0.29f, 0.34f), new Vector2(0.37f, 0.30f));
        return new VisualizerGeometry(1, vertices, indices);
    }

    private static void AddEllipse(
        List<VisualizerVertex> vertices,
        List<uint> indices,
        float centerX,
        float centerY,
        float radiusX,
        float radiusY,
        int segments)
    {
        var centerIndex = (uint)vertices.Count;
        AddVertex(vertices, new Vector2(centerX, centerY));
        var firstRingIndex = (uint)vertices.Count;
        for (var segment = 0; segment < segments; segment++)
        {
            var angle = segment * (MathF.PI * 2f / segments);
            AddVertex(vertices, new Vector2(
                centerX + MathF.Cos(angle) * radiusX,
                centerY + MathF.Sin(angle) * radiusY));
        }
        for (var segment = 0; segment < segments; segment++)
        {
            indices.Add(centerIndex);
            indices.Add(firstRingIndex + (uint)segment);
            indices.Add(firstRingIndex + (uint)((segment + 1) % segments));
        }
    }

    private static void AddTriangle(
        List<VisualizerVertex> vertices,
        List<uint> indices,
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        var first = (uint)vertices.Count;
        AddVertex(vertices, a);
        AddVertex(vertices, b);
        AddVertex(vertices, c);
        indices.Add(first);
        indices.Add(first + 1);
        indices.Add(first + 2);
    }

    private static void AddVertex(List<VisualizerVertex> vertices, Vector2 position) =>
        vertices.Add(new VisualizerVertex(position: new Vector3(position, 0f), normal: Vector3.UnitZ, uv: Vector2.Zero, color: Vector4.One));
}

internal static class Program
{
    private static void Main() { }
}
