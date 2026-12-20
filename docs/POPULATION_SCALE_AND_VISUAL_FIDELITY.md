# Population Scale and Visual Fidelity Strategy

**Status:** target architecture and measurable delivery contract. This document does not claim the tiers or Hermit runtime integration are implemented.

## First principle: behavior at scale before expensive detail

A population of thousands of individually behaving, spatially distributed low-poly rabbits is a more convincing living world than a few highly detailed rabbits with simplistic behavior. The first success criterion is not fur quality. It is that rabbits choose destinations, forage, rest, attend to stimuli, use shelter, and interact with one another in varied, reproducible ways without collapsing into one corner.

Scale and fidelity are complementary, not competing goals. We need explicit representation budgets and promotion rules so that close inspection can reveal detail without requiring every distant rabbit to carry hero-level geometry and animation.

## Four representation tiers

### 1. Population tier

For every rabbit:
- Stable identity and authoritative simulation state.
- Compact position/orientation, locomotion mode, gait phase, and coarse posture.
- Low-cost silhouette and material variation.
- Deterministic behavior independent of whether the rabbit is currently rendered.
- One caller-owned context and one FSM_API handle per rabbit are now the required behavior baseline. Avoid adding further per-part/per-joint heap objects until the scale benchmark measures the trade-off; preserve the hierarchy through reusable definitions and stable identities.

This tier must support the first large-population milestone. It is not a placeholder that should be discarded; it is the foundation of the ecosystem.

### 2. Near-observer tier

For rabbits within the observer's focus/attention budget:
- Articulated gait and foot-contact timing.
- Head and gaze orientation.
- Independent ear attention and asymmetry.
- Feeding posture, jaw motion, chewing, grooming, and social gestures.
- Better fur/material response and facial silhouette.

### 3. Hero / inspection tier

For selected rabbits, field-guide previews, and close cinematic shots:
- High-detail anatomy, eyes, nose, whiskers, mouth, jaw and paws.
- Fine fur and material response.
- Rich procedural articulation, secondary motion and contact detail.
- Inspection camera and subject-pivot rotation independent of camera orientation.

Hero detail should be a presentation promotion of the same rabbit identity and state, not a second disconnected rabbit simulation.

### 4. Subsurface / environment tier

For the warren and nearby habitat:
- Soil strata, tunnel and chamber geometry, entrances, roots and vegetation.
- Occupancy and actual rabbit positions from the authoritative snapshot.
- X-ray, translucent ground, cutaway and depth-slice representations.
- Thermal-style overlays only where supported by modeled temperature/activity data and clearly labelled assumptions.

## Promotion and demotion invariants

Renderer Event Horizon and Visualize may change representation and detail budgets. They must not change behavioral truth.

Promotion/demotion must preserve:
- FSM_API state and handle identity.
- Current goal, motivation, perception history and social interaction.
- Position, orientation, velocity and route continuity.
- Gait phase, current articulation intent and transition progress.
- Burrow occupancy and relationship to the same stable rabbit ID.

Visibility must not determine whether the rabbit advances. If distant simulation uses lower update cadence, the host must preserve elapsed-time semantics and reconcile state without teleportation, skipped behavioral consequences, or resetting FSMs.

## Scale benchmarks

Use deterministic scenarios and multiple seeds at:
- 100 rabbits: behavior and visual correctness.
- 1,000 rabbits: spatial distribution and update-cost characterization.
- 10,000 rabbits: population behavior and rendering-budget pressure.
- 100,000 rabbits: stress test for data layout, scheduling, visibility and telemetry.

Measure separately:
- Simulation tick p50/p95/p99 and throughput.
- FSM_API handle/context counts, transitions and update cost.
- Allocation and managed memory.
- CPU time for spatial queries/navigation/social-neighbor selection.
- GPU time, draw/instance counts, memory and detail-tier distribution.
- Number of rabbits by behavioral state and representation tier.
- Habitat coverage, nearest-neighbor distribution, forage/shelter utilization and social interaction frequency.

Do not report a scale milestone from a frame-rate screenshot alone. Include machine/runtime configuration, seed, scenario, simulation tick rate, population count, benchmark output and visual evidence.

## Emergent behavior is not choreography

Social interaction should arise from independent rabbit state and local context. A play encounter can include invitation, approach, chase, leap, evasion, role reversal, disengagement and re-engagement, but no sequence is mandatory. Energy, age, familiarity, temperament, attention, available space and disturbance can alter the outcome.

At scale, record event summaries and selected identity-linked traces rather than broadcasting every rabbit's full state to every observer.

## Hermit as a habitat companion

Hermit is a separate embodied participant, not a rabbit and not the simulation authority.

- The trusted host places Hermit's presence in the shared world coordinate frame.
- Hermit's attention and perception are based on host-provided observations.
- Hermit consumes bounded, revisioned Bunnies observations and can explain actual rabbit events.
- Visitors may influence Hermit's goals through typed, bounded requests.
- Any action affecting the simulation requires an explicit Bunnies capability and host authorization.
- Hermit cannot directly mutate rabbit state, fabricate perception, or claim an action succeeded without a newer authoritative observation.

Cross-repository contract: [Hermit #15](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/issues/15) and [Hermit's Bunnies integration document](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/docs/SINGULARITY_BUNNIES_INTEGRATION.md). StoryBuilder owns the visitor narrative and canonical scene beats; see [StoryBuilder #58](https://github.com/TrentBest/StoryBuilder/issues/58).

## Delivery order

1. Fix spatial distribution and persistent movement goals in the native simulation.
2. Establish one authoritative simulation/Pages bridge; eliminate untracked browser/native divergence.
3. Add low-cost locomotion and behavior diversity at population tier.
4. Prove two-rabbit and small-group social behavior with deterministic scenarios.
5. Integrate FSM_API and Gestures for meaningful behavior and articulation.
6. Add Renderer/Visualize representation promotion with continuity invariants.
7. Add Hermit's read-only embodied presence and evidence-linked narration.
8. Add hero-level anatomy and field-guide subject previews.
9. Scale through 100k and beyond with benchmark evidence.

No NuGet publication, master promotion, branch deletion, or manual Pages deployment is implied by this roadmap.

## Three.js restriction and benchmark-only use

Three.js is permitted **only as a temporary comparison implementation inside a controlled benchmark fixture**. It is not an approved production renderer, host dependency, fallback path, or content-interoperation layer. The Workshop-owned Renderer → Visualize stack is the sole target for the shipped field station and future AnyApp/WebApp/MyVR manifestations.

The existing root Pages scene still contains legacy Three.js code while migration is incomplete. Treat that as technical debt to replace—not as a second supported production renderer. Do not expand its feature set or add new Three.js dependencies. Keep the benchmark comparator isolated from the production entry point and make its purpose explicit in its route, build target, and evidence.

A valid comparison must feed both implementations the same immutable, deterministic workload and compare equivalent visual obligations on the same browser/device, viewport, resolution, scene, population, camera path, lighting/shadow settings, and run duration. Record warm-up and repeated samples, frame-time distributions (including p50/p95/p99), CPU submission/update cost, GPU time where available, draw/instance counts, memory, dropped frames, and fidelity/feature differences. Label browser/driver/device/runtime details and retain raw machine-readable results. Never present a benchmark result from unlike workloads as a renderer win.

The benchmark is an instrument, not a product direction: once the Workshop path reaches the agreed parity and acceptance gates, remove the legacy Three.js production scene. Do not ship Three.js in the final Pages field station merely to keep a fallback available.

## Browser renderer baseline (verified 2026-12-19)

The current visitor-facing `site/index.html` imports Three.js **0.160.0** from jsDelivr and uses `THREE.WebGLRenderer` for the browser scene. The scene uses Three.js objects/materials/geometries, shadow maps, and an `InstancedMesh` for the grass field. The native .NET 10/FSM simulation and Bunnies-owned Renderer observation adapter are separate; their existence does not mean the browser exhibit is currently rendered by the Workshop Renderer/Visualize stack.

The Workshop-owned browser candidate is not yet a parity replacement. Visualize has an Array-First WebGPU runner with indexed instancing and measured browser-side frame/submit intervals, and a separate Visualize frame-envelope WebGPU backend. The latter currently rejects instanced commands; the Array-First runner uses a simplified XY mapping rather than the current exhibit's full 3D camera, lighting, materials, shadows, articulated rabbit meshes, and animation. These are useful foundations, not an apples-to-apples win.

The comparison is tracked in [Bunnies #8](https://github.com/TrentBest/SingularityBunnies/issues/8), coordinated with [Visualize #64](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/64) and [Renderer #43](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/43). Until equivalent workloads and visual features are measured repeatedly on the same browser/device, no performance winner is claimed and the current Three.js baseline remains in place. Three.js content interoperation is explicitly deferred; first establish and measure the standalone Workshop-owned path.

## Visitor exhibit population controls (verified 2026-12-20)

The browser field station currently starts with **36** compact rabbits (model root scale 0.48). Natural reproduction is enabled by default and is independent of the stress-test ramp:

- Eligible active rabbits can reproduce every 180 simulation ticks when their energy reserve is at least 0.5.
- Natural growth is capped at 144 residents. The field station exposes an explicit reproduction ON/OFF control.
- The separate stress test adds cohorts toward the 4,096-rabbit presentation ceiling; it is not required for natural births.
- A global PAUSE/RESUME control freezes simulation ticks, rabbit presentation time, and eagle restoration together. The visitor can still move the camera while paused.
- Per-tick movement distance is 0.012 in the browser scenario (previously 0.025). The current hop/bob is intentionally restrained and remains a temporary presentation approximation, not the Gestures locomotion implementation.

The reusable quadruped hop/gait contract is being developed in [Gestures #51](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/issues/51); Bunnies integration follow-through is tracked in [Bunnies #10](https://github.com/TrentBest/SingularityBunnies/issues/10). Browser smoke coverage verifies natural births without stress mode, pause/resume tick stability, and restoration to the original 36 residents.

## Benchmark scope distinction

The existing .NET 10 Bunnies benchmark harness measures native population update and FSM_API processing-group costs, including tick percentiles, throughput, allocation, working set, behavior update counts, and handle counts. It does **not** measure browser rendering or establish a Three.js-versus-Workshop renderer winner. The native Bunnies → Renderer → Visualize proof workflow validates the Workshop pipeline on its own contracts; the visitor-facing browser exhibit still uses Three.js 0.160.0 as an explicitly isolated external baseline. A reusable cross-renderer benchmark harness is tracked in [Visualize #66](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/66), with the apples-to-apples Bunnies comparison in [Bunnies #8](https://github.com/TrentBest/SingularityBunnies/issues/8). No performance victory is claimed until both paths execute equivalent workloads at comparable visual fidelity.

## Browser simulation observation boundary (development)

The browser exhibit now exposes a read-only, versioned observation API at `window.BunniesSimulation`:

- `schemaVersion` identifies the snapshot contract (currently 1).
- `getWorkloadDescriptor()` returns the deterministic scenario seed, initial population, capacity, reproduction cadence/limit, movement step, tick rate, and selected simulation speed.
- `getSnapshot()` returns copied scalar rabbit observations (stable ID, position, heading, age, energy, resting state, activity phase, movement scale, and gesture phase) plus tick/population/birth/pause state.

The snapshot deliberately contains no `THREE.Object3D`, mesh, material, renderer, or mutable simulation references. This is the first explicit seam for renderer adapters and an external benchmark harness to consume the same authoritative browser state.

**Important limitation:** the browser simulation update still resides in the same module as the Three.js scene and still writes presentation transforms during simulation updates. This is an observation boundary, not yet a fully extracted engine-neutral simulation package, and it does not yet make the Workshop renderer a browser route. The next extraction should move population state/update into a standalone module and leave both renderers as consumers of immutable snapshots.

Founder rabbits now receive deterministic, individually staggered age/energy phases and movement multipliers. This avoids the whole founder cohort reaching reproduction and low-energy/rest transitions on one shared clock. It is seeded variation, not emergent personality or a claim of biologically calibrated ecology. Browser smoke tests verify that the initial 36 have diverse age/energy phases and that snapshots do not leak renderer objects.

The current procedural bob is still a temporary presentation approximation. The reusable quadruped gesture implementation belongs to [Gestures #51](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/issues/51), and the cross-renderer workload/measurement system belongs to [Visualize #66](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/66). The original external-baseline comparison remains tracked in [Bunnies #8](https://github.com/TrentBest/SingularityBunnies/issues/8).
