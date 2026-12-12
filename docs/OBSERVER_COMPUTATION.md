# Observer-relative population computation

**Status:** The Renderer snapshot-classification adapter is implemented on `development`. Observer-relative simulation scheduling, spatial partitioning, coarse peripheral updates, and promotion catch-up are not yet implemented.

## Purpose

SingularityBunnies must remain an authoritative, deterministic population simulation while supporting experiences in which the player receives unusually high detail in the immediate vicinity and progressively cheaper representations farther away.

This is not conventional visual LOD. The intended optimization reduces *computation* for peripheral rabbits while preserving their identity and population-level consequences.

## Ownership and reuse

- **SingularityBunnies** owns rabbit identity, lifecycle, needs, habitat/ecology, authoritative time, deterministic state transitions, and population telemetry.
- **TheSingularityWorkshop.Renderer** owns observer-relative relevance, Event Horizon selection, representation policy, and computational-detail decisions.
- **TheSingularityWorkshop.Visualize** owns image-producing scene manifestation. It must not become an authority for rabbit state, physics, or simulation scheduling.
- **StoryBuilder** owns the visitor journey, setting, lore, and presentation sequence—not the simulation or rendering implementation.
- **FSM_API / FSM_COS** may coordinate shared processing groups and capability composition. Do not create one heavyweight FSM or allocation graph per rabbit.

Reuse the existing Renderer contracts rather than copying their concepts into this repository. The public Renderer surface inspected for this decision includes `EventHorizon`, `ObserverDistance.Select`, `RendererRepresentation`, and the platform-neutral `RenderFrame` / `RenderDrawCommand` boundary. Visualize's `development` branch now provides a reusable `Visualizer` orchestration contract, immutable `VisualizerFrame` / scene snapshots, resource catalog, `IVisualizerBackend`, a deterministic CPU/static-SVG artifact backend, and a Renderer-to-Visualize frame adapter. Its GPU/Vulkan work includes bounded proof artifacts, not a claim of a general production GPU host. The Visualize and Renderer development projects target .NET 10 and their integration is source/workspace-oriented; the Visualize project is not packable. SingularityBunnies and its integration, test, and benchmark projects now target .NET 10, matching the Renderer and Visualize development toolchain. The appropriate future bridge is a separate .NET 10 exhibit/host integration that references the simulation core and consumes Visualize's existing Renderer adapter/backend contracts.

The `integrations/SingularityBunnies.RendererAdapter` project reuses the published Renderer package's Event Horizon selection to classify immutable rabbit snapshots for an observer. It maps all five `RendererRepresentation` values and carries the selected horizon's preferred update frequency as metadata. It does not yet change simulation cadence or emit a `RenderFrame`.

## Computational horizons

A player observer supplies a world-space position and intent. A shared, ordered set of Renderer Event Horizons classifies rabbits by observer distance. Horizon policy can also account for visibility, occlusion, explicit selection, interaction, semantic importance, and available budget when those signals become available.

The intended policy dimensions are independent:

| Horizon intent | Simulation work | Observation / presentation |
| --- | --- | --- |
| Immediate / interactive | Highest justified local fidelity; interactions and local consequences resolved promptly | Full individual state and interactive representation |
| Near | Frequent individual updates and local relationships | Individual visible rabbits |
| Contextual | Reduced cadence; preserve identity and important lifecycle/ecology outcomes | Sampled or simplified individuals / small aggregates |
| Distant | Coarse or event-driven updates; avoid per-frame individual work | Aggregate population and habitat representation |
| Semantic | Preserve existence, counts, and required invariants with minimal detail | Semantic summaries; no individual visual detail required |

These are policy intents, not hard-coded distances or Renderer defaults. The experience supplies horizon thresholds and update cadence. The Renderer selects observer-relative computational representation; the simulation implements the domain-appropriate work policy.

## Correctness contract

1. The authoritative population is never replaced by rendered proxies.
2. Stable rabbit identity and aggregate population accounting survive promotion and demotion between horizons.
3. The same seed, scenario, observer trajectory, and horizon policy must reproduce the same result within the documented runtime/platform determinism boundary.
4. A rabbit promoted to a higher-detail horizon must be brought current to the authoritative simulation tick before interaction. Deferred work cannot leave an interactive rabbit stale.
5. Coarse horizons may use explicitly documented approximation for movement and presentation, but may not silently lose births, deaths, energy, age, or other authoritative domain consequences.
6. Global events and interactions that can affect distant rabbits must either invalidate/reconcile affected regions or be processed through a deterministic aggregate rule.
7. Tests must compare invariants and bounded state differences between full-fidelity and horizon policies; benchmarks must report both cost and quality/error measures.
8. Horizon selection and spatial queries must not allocate one object, FSM, or scheduler per rabbit.

## Intended implementation sequence

1. **Spatial foundation:** add a deterministic, bounded spatial partition for rabbit positions and a query for the observer's immediate/near field. Keep stable IDs and compact storage; measure index maintenance against a full scan before selecting the index as the default.
2. **Renderer adapter — implemented:** a separate integration layer consumes immutable simulation observations and calls the existing Renderer Event Horizon selection API. Renderer dependencies remain out of the headless domain core. The adapter maps all five Renderer representations and preserves the authoritative snapshot through observer-driven promotion/demotion. It currently classifies observations only; it does not throttle simulation work.
3. **Promotion / demotion:** track horizon membership and next-due simulation work in compact arrays or region-level schedules. Reconcile a promoted rabbit to the current simulation tick before exposing it for interaction.
4. **Coarse population work:** introduce explicit coarse-step rules for distant rabbits and/or spatial cohorts. Define how age, energy/rest cycles, reproduction, mortality, and movement are advanced over elapsed ticks. Preserve stable identity and exact aggregate counts; document any approximated spatial path.
5. **Local hyper-detail:** prioritize the player’s immediate vicinity for high-frequency behavior, spatial interactions, and presentation data. Local work should be bounded by the near-field query rather than a scan of the entire population.
6. **Evidence:** add deterministic transition tests, observer-movement tests, promotion catch-up tests, aggregate conservation tests, and benchmarks that compare full-fidelity work with observer-relative work at increasing population sizes.
7. **Experience integration:** add a separate .NET 10 host/workspace bridge that turns authoritative rabbit snapshots and Renderer-selected representations into a Renderer `RenderFrame`, then use Visualize's existing `RendererFrameAdapter` and `SvgVisualizerBackend` for a deterministic CPU-side exhibit artifact. Keep the simulation core independent. Only describe a GPU or live presentation path when the chosen Visualize backend actually reports and demonstrates it. StoryBuilder composes the field-station narrative and visitor flow around those real capabilities.

## What is deliberately not being done

- No Unity, GameObjects, or alternate simulation runtime.
- No duplicate Event Horizon or representation-selection framework in SingularityBunnies.
- No per-rabbit FSM instances.
- No claim that distant rabbits can simply stop existing or stop aging.
- No dependency on Visualize for headless simulation.
- No direct project reference from the simulation core to Visualize's non-packable source project.
- No invented GPU, volumetric, or browser-rendering capability.
- No performance claim before repeatable benchmarks execute successfully.

## Current verified baseline

The current core stores rabbits in fixed-capacity parallel arrays and advances every live rabbit on each fixed tick. It exposes stable IDs, position, age, energy, Wandering/Resting behavior, immutable snapshots, and aggregate lifecycle/work counters. The current benchmark targets 100, 1,000, 10,000, and 100,000 rabbits. Observer-relative simulation scheduling, food/habitat ecology, and spatial indexing remain future implementation work. The separate Renderer adapter classifies snapshots through the existing Event Horizon API, but it does not yet schedule or reduce authoritative simulation work, and it does not yet produce a Renderer frame. Visualize's reusable runtime and CPU/static-SVG backend are available on its `development` branch but are not yet connected to this repository.
