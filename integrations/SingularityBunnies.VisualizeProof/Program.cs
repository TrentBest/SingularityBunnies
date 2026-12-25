using System.Numerics;
using System.Text.Json;
using SingularityBunnies.Core;
using SingularityBunnies.RendererAdapter;
using SingularityBunnies.VisualizeProof;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

// This is a CPU/SVG integration proof, not the interactive Pages host.
// The authoritative native population snapshot flows through the actual Workshop
// Renderer policy and Visualize frame adapter into Visualize's own SVG backend.
var outputPath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.GetFullPath("artifacts/bunnies-population.svg");
var outputDirectory = Path.GetDirectoryName(outputPath)
    ?? throw new InvalidOperationException("The output path must have a parent directory.");
Directory.CreateDirectory(outputDirectory);
var manifestPath = Path.ChangeExtension(outputPath, ".json");
var browserSubmissionPath = Path.Combine(outputDirectory, Path.GetFileNameWithoutExtension(outputPath) + ".browser-submission.json");

const int founders = 72;
const int capacity = 128;
const ulong seed = 0xB01B1EUL;
const double habitatRadius = 14d;

var scenario = new PopulationScenario(
    capacity: capacity,
    seed: seed,
    energyDrainPerTick: 0.0001f,
    movementDistancePerTick: 0.05d,
    minimumWanderLegTicks: 36,
    maximumWanderLegTicks: 96);
var population = new RabbitPopulation(scenario);
population.PopulateHabitat(founders, 0d, 0d, habitatRadius);
population.Advance(240);

var statistics = population.CaptureStatistics();
var rabbits = population.CaptureSnapshot();
if (statistics.Count != rabbits.Length || statistics.Tick != population.Tick)
    throw new InvalidOperationException("Population statistics and immutable snapshot disagree.");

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
var observationPolicy = new RabbitObservationPolicy(horizons, representations);
var observations = observationPolicy.Capture(rabbits, observerX: 0d, observerY: 0d);

const ulong geometryIdValue = 1;
const ulong wanderingMaterialIdValue = 2;
const ulong restingMaterialIdValue = 3;
var geometryId = new RenderResourceId(geometryIdValue);
var wanderingMaterialId = new RenderResourceId(wanderingMaterialIdValue);
var restingMaterialId = new RenderResourceId(restingMaterialIdValue);

var catalog = new VisualizerResourceCatalog();
var rabbitGeometry = CreateRabbitSilhouette();
catalog.SetGeometry(new VisualizerResourceId(geometryIdValue), rabbitGeometry);
catalog.SetMaterial(
    new VisualizerResourceId(wanderingMaterialIdValue),
    new VisualizerMaterial(1, new Vector4(0.62f, 0.78f, 0.60f, 1f)));
catalog.SetMaterial(
    new VisualizerResourceId(restingMaterialIdValue),
    new VisualizerMaterial(1, new Vector4(0.76f, 0.66f, 0.49f, 1f)));

var commands = new List<RenderDrawCommand>(observations.Length);
foreach (var observation in observations)
{
    var rabbit = observation.Rabbit;
    if (rabbit.Id <= 0)
        throw new InvalidOperationException("Every rendered rabbit must have a stable positive domain identity.");
    if (!double.IsFinite(rabbit.HeadingRadians) ||
        rabbit.HeadingRadians < 0d ||
        rabbit.HeadingRadians >= Math.PI * 2d)
        throw new InvalidOperationException($"Rabbit {rabbit.Id} has an invalid authoritative heading.");

    var material = rabbit.Behavior == RabbitBehavior.Resting
        ? restingMaterialId
        : wanderingMaterialId;
    var transform =
        Matrix4x4.CreateScale(0.72f) *
        Matrix4x4.CreateRotationZ((float)rabbit.HeadingRadians) *
        Matrix4x4.CreateTranslation((float)rabbit.X, (float)rabbit.Y, 0f);

    commands.Add(new RenderDrawCommand(
        geometryId,
        material,
        transform,
        indexCount: rabbitGeometry.Indices.Count,
        firstIndex: 0,
        baseVertex: 0,
        observation.Representation,
        entity: new RenderEntityId((ulong)rabbit.Id)));
}

// The CPU reference scene uses the same world-plane coordinates as the simulation.
// It is deliberately a top-down diagnostic composition, not a claim of 3D habitat rendering.
var observerPosition = new Vector3(0f, 0f, 50f);
var viewMatrix = Matrix4x4.CreateLookAt(observerPosition, Vector3.Zero, Vector3.UnitY);
var projection = Matrix4x4.CreatePerspectiveFieldOfView(0.8f, 16f / 9f, 0.1f, 100f);
var view = new RenderView(observerPosition, viewMatrix, projection);
var sourceRevisionId = $"seed-{seed:X}-tick-{statistics.Tick}";
const string observerId = "bunnies-proof-observer";
const long observerRevision = 1;
const string coordinateFrame = "bunnies-world-xy";
const string spatialUnit = "habitat-units";
var rendererFrame = new RenderFrame(
    view,
    commands,
    sourceId: "SingularityBunnies.RabbitPopulation",
    sourceRevision: statistics.Tick,
    imageCompositions: Array.Empty<RenderImageComposition>(),
    observerId: observerId,
    observerRevision: observerRevision,
    coordinateFrame: coordinateFrame,
    spatialUnit: spatialUnit,
    sourceRevisionId: sourceRevisionId);

var adapter = new RendererFrameAdapter();
var rendererVisualizerFrame = adapter.AdaptWithProvenance(rendererFrame);
var instancedBrowserFrame = InstancedRabbitFrame.Create(rendererVisualizerFrame, catalog);
var browserSubmission = VisualizerFrameSubmissionExporter.Export(
    instancedBrowserFrame,
    catalog,
    new VisualizerFrameProvenance(
        rendererVisualizerFrame.SourceId,
        rendererVisualizerFrame.SourceRevision,
        rendererVisualizerFrame.SourceRevisionId,
        rendererVisualizerFrame.ObserverId,
        rendererVisualizerFrame.ObserverRevision,
        rendererVisualizerFrame.CoordinateFrame,
        rendererVisualizerFrame.SpatialUnit));
if (!browserSubmission.Contains("\"observer\":{\"observerId\":\"bunnies-proof-observer\",\"observerRevision\":1}", StringComparison.Ordinal) ||
    !browserSubmission.Contains("\"coordinateFrame\":\"bunnies-world-xy\"", StringComparison.Ordinal) ||
    !browserSubmission.Contains("\"spatialUnit\":\"habitat-units\"", StringComparison.Ordinal))
    throw new InvalidOperationException("The browser envelope must preserve the exact observer and spatial provenance used by Renderer.");
if (!browserSubmission.Contains("\"instanceResourceId\":4", StringComparison.Ordinal) ||
    !browserSubmission.Contains("\"instanceCount\":1", StringComparison.Ordinal) ||
    !browserSubmission.Contains("\"entityId\":", StringComparison.Ordinal))
    throw new InvalidOperationException("The browser envelope must preserve instanced submission and per-rabbit identity.");

using (var browserDocument = JsonDocument.Parse(browserSubmission))
{
    var root = browserDocument.RootElement;
    var instanceResource = root.GetProperty("instances")
        .EnumerateArray()
        .Single(resource => resource.GetProperty("id").GetUInt64() == 4);
    var identityMap = instanceResource.GetProperty("identityMap").EnumerateArray().ToArray();
    var instanceValues = instanceResource.GetProperty("values").EnumerateArray().ToArray();
    var instanceCommands = root.GetProperty("commands")
        .EnumerateArray()
        .Where(command => command.GetProperty("instanceResourceId").GetUInt64() == 4)
        .ToArray();

    if (identityMap.Length != rabbits.Length || instanceValues.Length != rabbits.Length ||
        instanceCommands.Length != rabbits.Length)
        throw new InvalidOperationException("The Bunnies browser submission must carry one identity per authoritative rabbit instance.");

    for (var index = 0; index < rabbits.Length; index++)
    {
        var command = instanceCommands.Single(command =>
            command.GetProperty("instanceCount").GetInt32() == 1 &&
            command.GetProperty("firstInstance").GetInt32() == index);
        var identity = identityMap[index];
        if (identity.GetProperty("entityId").GetRawText() != command.GetProperty("entityId").GetRawText() ||
            identity.GetProperty("partId").GetRawText() != command.GetProperty("partId").GetRawText() ||
            identity.GetProperty("representation").GetString() != command.GetProperty("representation").GetString())
            throw new InvalidOperationException($"Bunny instance {index} lost its authoritative entity/part/representation identity.");
    }
}

await File.WriteAllTextAsync(browserSubmissionPath, browserSubmission);

var backend = new SvgVisualizerBackend(
    svg => File.WriteAllText(outputPath, svg),
    width: 1440,
    height: 1080,
    background: "#18271f");
await using (var visualizer = new Visualizer(backend, catalog))
{
    var result = await visualizer.RenderAsync(rendererFrame, adapter);
    if (result.SubmittedDrawCount != rabbits.Length)
        throw new InvalidOperationException(
            $"Visualize submitted {result.SubmittedDrawCount} rabbit draws for {rabbits.Length} authoritative snapshots.");
}

// Advance the same authoritative population once more. This is a distinct
// immutable source snapshot, not a duplicated envelope with edited metadata.
population.Advance(1);
var nextStatistics = population.CaptureStatistics();
var nextRabbits = population.CaptureSnapshot();
if (nextStatistics.Tick <= statistics.Tick ||
    nextStatistics.Count != nextRabbits.Length ||
    nextStatistics.Tick != population.Tick)
    throw new InvalidOperationException("The successive native population snapshot is not monotonic or internally consistent.");

var nextObservations = observationPolicy.Capture(nextRabbits, observerX: 0d, observerY: 0d);
var nextCommands = new List<RenderDrawCommand>(nextObservations.Length);
foreach (var observation in nextObservations)
{
    var rabbit = observation.Rabbit;
    var material = rabbit.Behavior == RabbitBehavior.Resting
        ? restingMaterialId
        : wanderingMaterialId;
    var transform =
        Matrix4x4.CreateScale(0.72f) *
        Matrix4x4.CreateRotationZ((float)rabbit.HeadingRadians) *
        Matrix4x4.CreateTranslation((float)rabbit.X, (float)rabbit.Y, 0f);
    nextCommands.Add(new RenderDrawCommand(
        geometryId,
        material,
        transform,
        indexCount: rabbitGeometry.Indices.Count,
        firstIndex: 0,
        baseVertex: 0,
        observation.Representation,
        entity: new RenderEntityId((ulong)rabbit.Id)));
}

var nextSourceRevisionId = $"seed-{seed:X}-tick-{nextStatistics.Tick}";
var nextRendererFrame = new RenderFrame(
    view,
    nextCommands,
    sourceId: "SingularityBunnies.RabbitPopulation",
    sourceRevision: nextStatistics.Tick,
    imageCompositions: Array.Empty<RenderImageComposition>(),
    observerId: observerId,
    observerRevision: observerRevision,
    coordinateFrame: coordinateFrame,
    spatialUnit: spatialUnit,
    sourceRevisionId: nextSourceRevisionId);
var nextRendererVisualizerFrame = adapter.AdaptWithProvenance(nextRendererFrame);
var nextInstancedBrowserFrame = InstancedRabbitFrame.Create(nextRendererVisualizerFrame, catalog);
var nextBrowserSubmission = VisualizerFrameSubmissionExporter.Export(
    nextInstancedBrowserFrame,
    catalog,
    new VisualizerFrameProvenance(
        nextRendererVisualizerFrame.SourceId,
        nextRendererVisualizerFrame.SourceRevision,
        nextRendererVisualizerFrame.SourceRevisionId,
        nextRendererVisualizerFrame.ObserverId,
        nextRendererVisualizerFrame.ObserverRevision,
        nextRendererVisualizerFrame.CoordinateFrame,
        nextRendererVisualizerFrame.SpatialUnit));

using (var firstDocument = JsonDocument.Parse(browserSubmission))
using (var nextDocument = JsonDocument.Parse(nextBrowserSubmission))
{
    var firstRoot = firstDocument.RootElement;
    var nextRoot = nextDocument.RootElement;
    if (nextRoot.GetProperty("source").GetProperty("sourceRevision").GetInt64() <=
        firstRoot.GetProperty("source").GetProperty("sourceRevision").GetInt64())
        throw new InvalidOperationException("Successive browser frames must have strictly increasing source revisions.");
    if (nextRoot.GetProperty("source").GetProperty("sourceId").GetString() !=
        firstRoot.GetProperty("source").GetProperty("sourceId").GetString())
        throw new InvalidOperationException("Successive browser frames must retain the same authoritative source identity.");

    var firstMap = firstRoot.GetProperty("instances").EnumerateArray()
        .Single(resource => resource.GetProperty("id").GetUInt64() == 4)
        .GetProperty("identityMap").EnumerateArray().ToArray();
    var nextMap = nextRoot.GetProperty("instances").EnumerateArray()
        .Single(resource => resource.GetProperty("id").GetUInt64() == 4)
        .GetProperty("identityMap").EnumerateArray().ToArray();
    static string IdentityKey(JsonElement identity) =>
        identity.GetProperty("entityId").GetRawText() + "|" +
        identity.GetProperty("partId").GetRawText() + "|" +
        identity.GetProperty("representation").GetString();
    var nextKeys = nextMap.Select(IdentityKey).ToHashSet(StringComparer.Ordinal);
    var stableIdentityCount = firstMap.Count(identity => nextKeys.Contains(IdentityKey(identity)));
    if (stableIdentityCount < founders)
        throw new InvalidOperationException(
            $"Only {stableIdentityCount} of {founders} founder rabbit identities persisted across successive native frames.");
}

var nextBrowserSubmissionPath = Path.Combine(
    outputDirectory,
    Path.GetFileNameWithoutExtension(outputPath) + ".next.browser-submission.json");
await File.WriteAllTextAsync(nextBrowserSubmissionPath, nextBrowserSubmission);

var nextBackend = new SvgVisualizerBackend(
    _ => { },
    width: 1440,
    height: 1080,
    background: "#18271f");
await using (var nextVisualizer = new Visualizer(nextBackend, catalog))
{
    var nextResult = await nextVisualizer.RenderAsync(nextRendererFrame, adapter);
    if (nextResult.SubmittedDrawCount != nextRabbits.Length)
        throw new InvalidOperationException(
            $"Visualize submitted {nextResult.SubmittedDrawCount} draws for {nextRabbits.Length} successive native snapshots.");
}

var horizonCounts = observations
    .GroupBy(observation => observation.Representation.ToString())
    .OrderBy(group => group.Key, StringComparer.Ordinal)
    .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
var manifest = new
{
    schema = "singularity-bunnies.visualize-proof.v1",
    source = new
    {
        domain = "SingularityBunnies.Core.RabbitPopulation",
        seed = $"0x{seed:X}",
        tick = statistics.Tick,
        sourceRevisionId,
        population = statistics.Count,
        capacity = statistics.Capacity,
        births = statistics.TotalBirths,
        deaths = statistics.TotalDeaths
    },
    observer = new
    {
        position = new[] { 0f, 0f, 0f },
        coordinateFrame = "Bunnies world plane XY; +X/+Y movement; heading radians counter-clockwise from +X",
        horizonCounts
    },
    renderer = new
    {
        frameType = nameof(RenderFrame),
        commandCount = rendererFrame.Commands.Count,
        sourceId = rendererVisualizerFrame.SourceId,
        sourceRevision = rendererVisualizerFrame.SourceRevision,
        sourceRevisionId = rendererVisualizerFrame.SourceRevisionId,
        observerId = rendererVisualizerFrame.ObserverId,
        observerRevision = rendererVisualizerFrame.ObserverRevision,
        coordinateFrame = rendererVisualizerFrame.CoordinateFrame,
        spatialUnit = rendererVisualizerFrame.SpatialUnit,
        entityIds = rendererFrame.Commands.Select(command => command.Entity.Value).ToArray()
    },
    visualize = new
    {
        backend = nameof(SvgVisualizerBackend),
        output = Path.GetFileName(outputPath),
        outputKind = "deterministic CPU/SVG artifact; not an interactive 3D host or GPU proof"
    }
};
await File.WriteAllTextAsync(
    manifestPath,
    JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));

Console.WriteLine($"BUNNIES_NATIVE_SNAPSHOT_COUNT={rabbits.Length}");
Console.WriteLine($"RENDERER_FRAME_COMMAND_COUNT={rendererFrame.Commands.Count}");
Console.WriteLine($"VISUALIZE_BACKEND={nameof(SvgVisualizerBackend)}");
Console.WriteLine($"VISUALIZE_SVG={outputPath}");
Console.WriteLine($"VISUALIZE_MANIFEST={manifestPath}");
Console.WriteLine($"VISUALIZE_BROWSER_SUBMISSION={browserSubmissionPath}");
Console.WriteLine($"VISUALIZE_NEXT_BROWSER_SUBMISSION={nextBrowserSubmissionPath}");
Console.WriteLine($"NEXT_NATIVE_SOURCE_REVISION={nextStatistics.Tick}");
Console.WriteLine("SUCCESSIVE_NATIVE_SNAPSHOT_TO_RENDERER_TO_VISUALIZE=PASS");
Console.WriteLine("NATIVE_SNAPSHOT_TO_RENDERER_TO_VISUALIZE=PASS");

static VisualizerGeometry CreateRabbitSilhouette()
{
    var vertices = new List<VisualizerVertex>();
    var indices = new List<uint>();

    AddEllipse(vertices, indices, centerX: -0.04f, centerY: 0f, radiusX: 0.25f, radiusY: 0.15f, segments: 12);
    AddEllipse(vertices, indices, centerX: 0.20f, centerY: 0.035f, radiusX: 0.13f, radiusY: 0.12f, segments: 10);
    AddEllipse(vertices, indices, centerX: -0.30f, centerY: 0.025f, radiusX: 0.065f, radiusY: 0.065f, segments: 8);

    AddTriangle(vertices, indices, new Vector2(0.13f, 0.12f), new Vector2(0.10f, 0.38f), new Vector2(0.20f, 0.34f));
    AddTriangle(vertices, indices, new Vector2(0.22f, 0.13f), new Vector2(0.29f, 0.34f), new Vector2(0.37f, 0.30f));

    return new VisualizerGeometry(1, vertices, indices);
}

static void AddEllipse(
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

static void AddTriangle(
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

static void AddVertex(List<VisualizerVertex> vertices, Vector2 position)
{
    vertices.Add(new VisualizerVertex(
        new Vector3(position, 0f),
        Vector3.UnitZ,
        Vector2.Zero,
        Vector4.One));
}
