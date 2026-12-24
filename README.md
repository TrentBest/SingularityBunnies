# SingularityBunnies

A native, measurable rabbit-population simulation for the Singularity Workshop.

## Purpose

SingularityBunnies explores how a living population can be represented, advanced, observed, and scaled—from a handful of animals to stress-test populations—without making the cost of each simulated rabbit unnecessarily expensive.

This repository owns simulation behavior. It does not own the rendering engine, desktop host, or visitor narrative. All projects in this repository target .NET 10.

**Domain map:** [Domain model and implementation map](docs/DOMAIN_MODEL.md) describes the exact current tick semantics, implemented invariants, explicit domain gaps, integration ownership, and acceptance gates. It is the source for distinguishing shipped simulation behavior from the ecology and observer-computation roadmap. [Workshop host composition boundary](docs/HOST_COMPOSITION_BOUNDARY.md) maps the canonical Experience manifest, portable MicroBundle → FSM_COS → FSM_Execution path, and the distinct AnyApp, WebApp, MyVR, ServerApp, and optional ConsoleApp responsibilities.

**Workshop visitor passport:** [Local visitor memory and structural drift](docs/WORKSHOP_VISITOR_PASSPORT.md) explains how Bunnies records a visitor's prior Experience locally and how destinations may use that signal without treating it as identity or authorization.

**Living warren roadmap:** [Living Warren: Underground Ecology, Social Behavior, and Whole-Rabbit Simulation](docs/LIVING_WARREN_ROADMAP.md) defines the planned FSM_Dungeon burrow integration, X-ray observation, emergent social play, plant/food ecology, digestive physiology, FSM_API hierarchy, and cinematic/field-guide direction. This is a roadmap, not a claim that these systems are implemented. The cross-repository work is tracked in [Bunnies issue #5](https://github.com/TrentBest/SingularityBunnies/issues/5), with coordinated issues in [FSM_Dungeon #13](https://github.com/TrentBest/FSM_Dungeon/issues/13), [Renderer #43](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/43), [Visualize #64](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/64), and [StoryBuilder #58](https://github.com/TrentBest/StoryBuilder/issues/58).

**X-ray warren and emergent behaviour:** [X-ray Warren and Emergent Quadruped Behaviour](docs/XRAY_WARREN_AND_EMERGENT_BEHAVIOUR.md) defines the underground FSM_Dungeon consumer seam, surface-rabbit skeletal X-ray overlay, read-only cutaway/heatmap layers, Gestures-driven quadruped procedure direction, anti-synchronization telemetry, and staged scale experiments beyond 100,000 rabbits. It is an implementation contract, not a claim that those capabilities are already shipped. Visualize has been asked to make the skeleton overlay part of the visitor-facing X-ray signature. [FSM_Dungeon Consumer Integration](docs/FSM_DUNGEON_CONSUMER_INTEGRATION.md) maps the verified development-branch spatial primitives to a Bunnies-owned adapter, records what the current provider API does and does not model, and defines the first deterministic consumer proof.

**Population scale and visual fidelity:** [Population Scale and Visual Fidelity Strategy](docs/POPULATION_SCALE_AND_VISUAL_FIDELITY.md) makes scale-first explicit: many individually behaving low-poly rabbits first, then near-observer and hero detail through Renderer/Visualize without changing FSM_API state or simulation continuity. It also defines benchmark tiers from 100 to 100,000 rabbits and Hermit's embodied companion boundary ([Hermit #15](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/issues/15)).

**Browser input lifecycle:** [Browser First-Person Input Lifecycle](docs/BROWSER_INPUT_LIFECYCLE.md) records browser-host keyboard, mouse, and touch ownership; pointer-lock/focus/visibility/cancellation teardown; and headless Chromium acceptance. The standalone JavaScript host maps movement and look into validated FSM_UserIO-shaped semantic interactions, but does not instantiate the .NET `SemanticInteraction` record or call a .NET/WASM runtime. Gamepad/XR adapters and physical browser/VR acceptance remain open.

**Rabbit behaviour architecture:** [Rabbit Behaviour, Articulation, and Observer Fidelity](docs/RABBIT_BEHAVIOUR_AND_OBSERVER_FIDELITY.md) defines player-awareness bands, food ecology, FSM_UserIO, Gestures quadruped integration, GPU candidates, and fidelity/scale experiments. [FSM_API Rabbit Hierarchy](docs/FSM_API_RABBIT_HIERARCHY.md) defines the cooperating rabbit/part handle topology. The new [Gestures consumer adapter](integrations/SingularityBunnies.GesturesAdapter/RabbitGestureAdapter.cs) consumes the reusable `rabbit.listen`, `rabbit.hop`, and `rabbit.dig` procedures using stable rabbit IDs for deterministic per-transform variation, and reports missing rig mappings. This is a native reference-evaluation integration proof; the browser exhibit is not yet driven by it. The [Integer-Backed FSM_API Integration Contract](docs/INTEGER_FSM_API_INTEGRATION.md) pins the actual integer API source, its verified runtime contract, identity limits, and benchmark requirements. The .NET core project includes the pinned integer-backed FSM_API source as a compile-time dependency, and a separate integration smoke test verifies integer-backed runtime registration and transitions. The native population now creates one integer-backed FSM_API behavior handle per live rabbit. Stable rabbit IDs assign handles to reusable cohort definitions; the host advances one processing group per tick, and `BehaviorProcessRate` controls how often each cohort executes. `RabbitSnapshot.Behavior` is projected from `FSMHandleInt.CurrentStateID`; age, energy, and position remain compact numeric data. Tests cover live cohort staggering plus FSM_API process-rate semantics. The broader hierarchy—motivation, perception, social response, and independently behaving body parts—remains future work.

**FSM_API scale experiment:** The opt-in [population benchmark](benchmarks/SingularityBunnies.Benchmarks/Program.cs) measures live integer-backed FSM_API rabbit handles alongside the native population ladder. It compares four staggered processing groups with process rates -1 and 4 at 100, 1,000, 10,000, and 100,000 rabbits, reporting FSM callbacks, frame throughput, allocations, memory, and live handle counts. Results must be collected from the manual `build-and-test` workflow before making a capacity claim.

**Cross-Experience rabbit cameos:** [Rabbit cameos across Workshop Experiences](docs/CROSS_EXPERIENCE_RABBIT_CAMEOS.md) defines the proposed visitor-discovered cameo capability, manifest/host ownership, stadium example, and the 3D/FSM_API/Physics integration gaps.\n\n**Visitor journey and cross-experience handoff:** [Living Field Station → Singularity Games Shop](docs/VISITOR_JOURNEY_AND_CROSS_EXPERIENCE_HANDOFF.md) defines the doubled habitat footprint, recurring reproduction, the explicit departure warning and SURPS Pages destination, mobile semantic navigation through FSM_UserIO, and the bounded **Summon Hermit** request. These are integration contracts and acceptance gates, not claims that the shop portal, mobile host adapter, or live Hermit session is already connected.

**Enter the exhibit:** [The Living Field Station](https://trentbest.github.io/SingularityBunnies/) is the public Pages destination. The deployment also exposes the generated [native .NET population → Renderer → Visualize CPU/SVG proof](https://trentbest.github.io/SingularityBunnies/native-proof.html), with its machine-readable [proof manifest](https://trentbest.github.io/SingularityBunnies/native-proof.json). The latest verified published revision passed the Chromium browser gate and Pages deployment, including the separate native Visualize WebGPU one-frame render proof and published-route verification. The browser-hosted one-frame proof is real GPU presentation, but it is not yet the continuously refreshed native Bunnies habitat; the production exhibit remains on its explicitly temporary legacy Three.js path until the live Renderer-selected frame producer and host integration are complete. **Rendering policy:** Three.js is not an approved production dependency and must not be introduced or retained as the Workshop rendering solution. The current Pages exhibit still contains a legacy Three.js browser scene and a separate JavaScript simulation; that is a known migration defect, not an endorsed baseline. The target is the Workshop-owned path: authoritative Bunnies snapshots → Renderer observer-relative representation → Visualize browser WebGPU manifestation, with host-owned camera/input/lifecycle and FSM_UserIO semantic input. Do not add Three.js interoperation or another external rendering framework. Keep the legacy exhibit clearly labelled until the native path reaches the agreed acceptance gate; then remove the Three.js import and implementation entirely. The field station now opens with 36 smaller resident rabbits; one deliberate Run Stress Test control ramps toward the 4.1k browser ceiling, Stop halts the ramp, and Restore Initial Population triggers an eagle-squadron capture sequence that carries excess rabbits out of the meadow. The production migration is Workshop-native: Bunnies snapshots → Renderer → Visualize, with FSM_UserIO semantic visitor input and a canonical Experience definition owned by the Experiences repository. The distinction and acceptance gates are documented in [docs/EXHIBIT.md](docs/EXHIBIT.md) and tracked by [issue #2](https://github.com/TrentBest/SingularityBunnies/issues/2), coordinated with [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62), [StoryBuilder #58](https://github.com/TrentBest/StoryBuilder/issues/58), and [Experiences #82](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/82).

## Current implementation

The current headless vertical slice provides:

- A fixed-capacity, data-oriented population core using parallel arrays for numeric measurements, plus one caller-owned context and integer-backed FSM_API handle per live rabbit.
- A validated, immutable `PopulationScenario` that makes capacity, seed, reproduction cadence, maximum age, initial energy, energy drain, minimum reproduction energy, movement distance, rest threshold, resume threshold, recovery rate, wander-leg duration bounds, and maximum turn rate, FSM process-group count, and FSM process rate explicit inputs.
- Stable monotonically assigned rabbit IDs and finite-coordinate validation.
- Deterministic circular-footprint population seeding through `PopulateHabitat`: area-uniform radial placement, seeded by stable rabbit ID, with all-or-nothing capacity and coordinate validation. This is an initial geometric distribution, not habitat suitability, resource selection, or navigation.
- Fixed-tick advancement with persistent per-rabbit heading, seeded wander-leg targets, and shortest-arc turns bounded by a configurable angular rate. Wander-leg state survives compaction and is initialized deterministically for founders and newborns. Habitat-aware navigation and social collision avoidance are not yet in the native core.
- FSM_API-driven self-behavior: each rabbit's live integer-backed handle owns its `Wandering`/`Resting` state. Energy thresholds drive FSM transitions, resting rabbits recover in place, and separate rest/resume thresholds provide hysteresis. Stable IDs assign handles to processing cohorts; the host advances one group per tick while locomotion continues along the last selected heading.
- Basic lifecycle rules: configurable energy drain, maximum age, optional interval-based reproduction during active wandering ticks (not while resting or on the recovery transition tick), and capacity limits.
- Parent-relative newborn positioning, age-zero newborns, and explicit reproduction telemetry: attempted births, accepted births, and attempts rejected because the fixed population capacity was full.
- Immutable per-rabbit snapshots including FSM-derived behavior (`Wandering` or `Resting`), normalized `HeadingRadians`, and `WanderLegTicksRemaining`, plus aggregate telemetry for population lifecycle, FSM callback/update count, and live FSM handle count.
- Host-authorized rabbit-to-collectible conversion with stable provenance, active-population removal, per-process idempotency, and concurrency tests. This is a domain transition only; durable multi-host authority and Economy settlement are not implemented by this service.
- NUnit tests for capacity, deterministic replay, reproduction, parent-relative birth placement, live FSM_API transitions and staggered cohorts, process-rate cadence, age/energy mortality, stable non-reused monotonic IDs, scenario validation, and telemetry.
- A console benchmark with 100, 1,000, 10,000, and 100,000 rabbit checkpoints. It reports native population throughput and per-tick p50/p95/p99 latency, plus live FSM_API cohort throughput at four processing groups and process rates -1/4, callback counts, allocations, working set, and live handle counts.

This is still an initial ecology model, not a complete ecosystem. Habitat resources, food availability, needs beyond energy, richer behavior, spatial interactions, predator/prey relationships, inheritance, persistence, and visual presentation remain future work.

## Design boundaries

- **Simulation owns:** rabbit identity and state, population lifecycle, behavior rules, habitat interactions, deterministic time advancement, simulation telemetry, and scenario semantics.
- **Renderer / Visualize own:** observer-relative representation policy, presentation frames, visualization tooling, and their respective GPU boundaries. The optional `integrations/SingularityBunnies.RendererAdapter` project reuses Renderer Event Horizon selection to classify immutable rabbit snapshots for an observer; it does not change simulation cadence or add per-rabbit FSMs. Visualize's `development` source provides a reusable `Visualizer` contract and deterministic CPU/static-SVG backend, plus a Renderer-to-Visualize frame adapter. That source currently targets .NET 10 and is not packable; it must remain a separate host/workspace integration rather than a dependency of the simulation core, which now also targets .NET 10.
- **StoryBuilder owns:** experience composition, visitor journey, world lore, and narrative framing. It must distinguish implemented simulation facts from proposed or fictional exhibit elements.
- **Workshop host owns:** application hosting and integration. The simulation core remains independently testable and headless.

## Engineering principles

1. Prefer compact, data-oriented representations when they improve measured population throughput or memory use.
2. Keep deterministic simulation rules separable from wall-clock pacing and presentation.
3. Make all behavior-affecting scenario inputs explicit and reproducible. The current determinism tests establish repeatability for identical inputs on the same runtime/platform; cross-platform bit-identical floating-point movement is not claimed.
4. Measure before introducing spatial indexes, complex behavior graphs, or per-agent infrastructure.
5. Keep the simulation core free of rendering and host dependencies while consuming FSM_API as its required state authority. The current Wandering/Resting process uses one live handle per rabbit; the richer rabbit domain adds independent FSM_API processes and body-part handles where distinct inputs, outputs, timing, and behavior justify them. Reuse definitions, provide correct per-entity/per-part contexts, and benchmark actual handle/context costs rather than presuming either that every possible handle is affordable or that the hierarchy should be flattened.
6. Keep documentation honest: planned capabilities are not described as implemented capabilities.

## Workshop-native CPU composition proof

The [visualize-proof workflow](.github/workflows/visualize-proof.yml) composes the current native .NET 10 population with the Workshop's `development` sources. It captures rabbit snapshots (including stable IDs and normalized headings), applies the Bunnies observer policy backed by Renderer Event Horizons, adapts a source-provenanced `RenderFrame` through Visualize's `RendererFrameAdapter`, and emits a deterministic field-map SVG plus a JSON provenance manifest through `SvgVisualizerBackend`.

The proof passed on commit `745e74caa2dc260895ec427263d880d56319419d` in [Actions run 50436583370](https://github.com/TrentBest/SingularityBunnies/actions/runs/50436583370). Its artifact is `bunnies-renderer-visualize-proof-50436583370`. This verifies the native snapshot → Renderer → Visualize CPU/SVG handoff. It is not an interactive 3D browser surface, GPU presentation, or a benchmark. The current temporary browser demonstration ceiling is 4,096 rabbits; this is a configured cap, not a benchmark-backed performance claim. The native FSM_API processing-group limit is 65,536 stable cohorts. The browser-hosted production path remains tracked in [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62) and Bunnies [issue #2](https://github.com/TrentBest/SingularityBunnies/issues/2).

## Build, test, and benchmark

Requires the .NET 10 SDK.

```bash
dotnet test tests/SingularityBunnies.Core.Tests/SingularityBunnies.Core.Tests.csproj --configuration Release
dotnet test tests/SingularityBunnies.RendererAdapter.Tests/SingularityBunnies.RendererAdapter.Tests.csproj --configuration Release
dotnet run -c Release --project benchmarks/SingularityBunnies.Benchmarks/SingularityBunnies.Benchmarks.csproj
```

Pass explicit population sizes to the benchmark to run a custom set:

```bash
dotnet run -c Release --project benchmarks/SingularityBunnies.Benchmarks/SingularityBunnies.Benchmarks.csproj -- 1000 5000 25000
```

The benchmark performs warmup ticks, then records one sample per measured tick using a repeatable workload that exercises wandering, resting, and recovery. The `build-and-test` GitHub Actions workflow also has an opt-in manual scale run: open Actions → `build-and-test` → Run workflow on `development`. That run executes all four default checkpoints (100 through 100,000 rabbits) and uploads the console output as a 90-day `population-benchmark-<run-id>` artifact. Ordinary pushes build the harness but do not run the expensive 100,000-rabbit workload. Its CSV output includes final resting population, cumulative wandering/resting rabbit-ticks, births, and deaths alongside timing and memory telemetry. Percentiles include timer and loop overhead and should be interpreted comparatively, not as isolated kernel instruction timings. Managed allocation delta covers the measured update loop; process working set is whole-process memory, not a per-rabbit measurement. Record the machine, runtime, build configuration, and workload alongside any published result. No measured performance claim is made until a run is captured and reviewed.

## Observer-relative computation

The optional `SingularityBunnies.RendererAdapter` integration consumes immutable rabbit snapshots and reuses the existing Renderer `EventHorizon` / `ObserverDistance.Select` contracts to choose all five Renderer representations—`Interactive`, `Near`, `Distant`, `Aggregate`, and `Semantic`—for an observer. It preserves rabbit identity and does not mutate simulation state. It is deliberately separate from the headless core and does not create one FSM per rabbit.

This is the first integration seam, not the complete optimization: observer-relative simulation cadence, spatial indexing, coarse peripheral updates, promotion catch-up, and local high-fidelity simulation are not yet implemented. A Visualize bridge is also not yet implemented in this repository; the next exhibit integration should consume Visualize's existing .NET 10 source contract from a separate host/workspace layer, not recreate its backend here. The simulation core and all repository projects target .NET 10. See [Observer-relative population computation](docs/OBSERVER_COMPUTATION.md) for the correctness contract and sequence.

## Scale is a test target, not a claim

The initial benchmark ladder is 100, 1,000, 10,000, and 100,000 rabbits. These are targets to validate with repeatable scenarios and recorded hardware/runtime context—not performance promises.

## Roadmap

1. Define habitat-resource ownership, bounded capacity, conservation, and regeneration rules before adding consumption.
2. Implement food availability, foraging, and explicit needs beyond the current energy/rest cycle with deterministic transition tests.
3. Add biologically meaningful reproduction and inheritance rules while preserving stable identity, capacity, and reproducibility.
4. Validate benchmark methodology and record repeatable baseline results before choosing spatial partitioning or more elaborate agent structures.
5. Upgrade the exhibit to consume the authoritative native simulation through a separate .NET 10 WebAssembly/host bridge, with parity tests before retiring the JavaScript port.

See [the implementation and scale issue](https://github.com/TrentBest/SingularityBunnies/issues/1) for the work plan and [rabbit behaviour issue #3](https://github.com/TrentBest/SingularityBunnies/issues/3) for the next observer-reactive ecology/articulation vertical slice.

## Pages exhibit: SURPS Shop threshold

The development Pages exhibit at `site/index.html` includes a separate SURPS Shop building in the rabbit habitat. Approaching the building and pressing E opens an explicit external-destination confirmation naming the Singularity Universal Roleplaying System Pages. Cancel keeps the visitor in the habitat; confirmation releases pointer lock, opens the shop doors, and navigates to the SURPS Pages destination. The SURPS Shop then owns its own exit journey into Singularity City and does not route the visitor back to this exhibit. See [EXHIBIT.md](docs/EXHIBIT.md) for the interaction and authority boundary.

This is a browser-side visitor handoff prototype. It does not create shared identity, a shared host session, or a cross-site runtime. StoryBuilder remains the owner of canonical visitor narrative and cross-experience continuity.
