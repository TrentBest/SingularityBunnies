# Rabbit Behaviour, Articulation, and Observer Fidelity

> **Status: design contract and implementation sequence.** This document describes the intended rabbit behaviour model and the experiments required to find its performance/fidelity crossover. It does not claim that the behaviour, habitat ecology, player input integration, articulated runtime, or GPU simulation described here is implemented.

## Mission

SingularityBunnies is a living, deterministic population and ecology experiment. Rabbits must behave as individuals in a world that contains resources, while the observer's proximity determines how much behavioural and articulated detail is evaluated and presented.

The proving question is not merely how many rabbit meshes can be drawn. It is how many independently identified animals, resource patches, behavioural decisions, articulated motion channels, and environmental updates can be maintained at a measured cost without losing continuity or deterministic replay.

## Domain ownership

- **SingularityBunnies** owns rabbit identity and lifecycle, needs, behaviour policy, foraging, reproduction, mortality, habitat resource state, deterministic simulation, scenarios, and population telemetry.
- **FSM_UserIO** owns platform-neutral semantic interaction contracts. A browser/desktop/VR host adapter owns actual keyboard, mouse, controller, touch, and device acquisition, mapping those observations into semantic movement/look/interact intent. UserIO capability declarations are not raw input listeners and do not authorize movement.
- **Gestures** owns reusable physical procedures and deterministic reference evaluation. A rabbit rig/host adapter maps gesture transform identities onto a quadruped topology. Gestures does not own rabbit needs, locomotion authority, collision, or rendering.
- **Physics** owns physical outcomes when integrated: contact, collision, forces, constraints, and achieved physical state. Do not substitute a requested gesture pose for physical truth.
- **Renderer** owns observer-relative representation selection and Event Horizon policy.
- **Visualize** owns manifestation/execution of presentation work, including GPU-facing work where supported by its actual contracts.
- **StoryBuilder** owns the exhibit's narrative, world identity, visitor journey, and scene continuity. It does not own the simulation.

The simulation model remains authoritative. A browser exhibit or other presentation is a projection of model state, never a second source of truth.

## Behaviour model: hierarchical semantics executed by FSM_API

The rabbit behaviour is to be implemented as a hierarchy of cooperating FSM_API definitions and live handles, not as one flat enum or a custom replacement state-machine runtime. Each rabbit has independent high-level machines for life, motivation, perception, locomotion, and body coordination. Independently behaving ears, head, spine, limbs, and tail can each receive their own FSM_API handles and part contexts. Shared definitions are reused across the population; each handle is an individual live state machine. The detailed, verified API mapping and topology are specified in [FSM_API Rabbit Hierarchy](FSM_API_RABBIT_HIERARCHY.md).

```text
Rabbit
├── Life
│   ├── Alive
│   ├── Reproducing
│   ├── Recovering
│   └── Dead / Removed
├── Motivation
│   ├── Forage
│   ├── Rest
│   ├── Explore
│   ├── Social
│   └── AttendToStimulus
├── Locomotion
│   ├── Still
│   ├── Hop
│   ├── Bound / Flee
│   └── Turn / Orient
├── Perception / Attention
│   ├── Unaware
│   ├── Listening
│   ├── Investigating
│   └── ThreatResponse
└── Articulation (Gestures procedures mapped to a quadruped rig)
    ├── Body / spine
    ├── Head / neck
    ├── Left ear
    ├── Right ear
    ├── Forelimb pair
    ├── Hindlimb pair
    └── Tail
```

This is not permission to replace FSM_API with compact state IDs and hand-written transition tables. FSM_API is the required state authority for each independently meaningful behavioral process. The data-oriented population core may continue to store compact physical and numeric state where appropriate, but those values must not become a competing state-machine implementation. Reuse FSM_API definitions, give each live machine the correct caller-owned context, and measure the supported API representations, processing cadence, handle/context memory, and observer-driven articulation strategies. The full per-ear/per-joint hierarchy is an explicit experiment: create handles where independent state is justified by distinct inputs, outputs, timing, and behavior, then benchmark rather than assuming.

### Independent body-part behaviour

Ears are not decorative rigid appendages. Each ear has its own state and motion intent, while the head/body context coordinates the pair. Example ear states include relaxed, orienting, listening, alert, asymmetric tracking, and settling. Each ear's transition inputs include stimulus direction/confidence, current posture, and a stable identity-derived variation profile. Ear motion must be temporally coherent; never reroll angles each frame.

The same principle applies to joints: distinguish desired procedure, constrained/achieved joint state, and presentation transform. A Gesture sample is a requested procedure, not proof that a joint physically achieved it.

## Rabbit procedure consumption and burrow excavation

The Gestures consumer proof is now source-backed:

- `RabbitGestureCatalog.Listen` supplies a settled-body listening procedure with independent ear transforms.
- `RabbitGestureCatalog.Hop` supplies the rabbit-specific gather → hindlimb launch → flight → forepaw-first contact request → settle sequence.
- `RabbitGestureCatalog.Dig` supplies an alternating forepaw brace/reach/rake/release/reset stroke.
- `SingularityBunnies.GesturesAdapter` accepts a procedure choice from the behaviour authority, evaluates it with the stable `RabbitSnapshot.Id`, and diagnoses missing transform identities for the concrete rig vocabulary.

The identity seed is not a per-frame random input. It supplies a repeatable movement fingerprint per named transform, so two rabbits can perform the same procedure with subtly different translation excursions while replaying consistently regardless of population iteration order. The ranges remain authored and bounded; tune them against the actual model and observer distance rather than assuming arbitrary noise looks natural.

### Digging must produce a warren, not a disappearing mesh

A rabbit enters a Bunnies-owned digging behaviour when its motivation and target permit it. FSM_API owns that state and interruption lifecycle. While digging:

1. The behaviour authority selects and repeats the `rabbit.dig` stroke at an explicit cadence.
2. The consumer adapter maps forepaw, forelimb, shoulder, spine, head, hindpaw, ear, and tail channels onto the actual rabbit asset.
3. The habitat/Physics layer evaluates paw contact and soil interaction, then updates persistent excavation state.
4. A burrow entrance and tunnel volume emerge from accumulated valid excavation, with soil displaced/removed accounted for by the environment model.
5. The rabbit's digging state may pause or end when interrupted, exhausted, blocked, or when the target excavation goal is met. The burrow persists independently of the rabbit's current animation.

The Gesture does not dig a tunnel by itself. It does not move terrain, create a hole, or prove contact. Do not animate the rabbit below the surface as a substitute for excavation. Tunnel geometry, soil displacement, structural stability, navigation through the tunnel, and entry/exit transitions require explicit habitat and Physics contracts.

### Integration maturity

The native adapter and its deterministic tests are a first consumer proof. They are not yet live FSM_API-driven articulation, an asset-specific rig adapter, Physics-backed excavation, or browser exhibit integration. The Pages browser loop remains separate from the native .NET simulation and currently does not consume the native Gestures adapter. Keep this evidence boundary explicit until one authoritative native/browser path is connected.

## Observer-relative behavioural zones

Use Renderer Event Horizon selection as an input to a Bunnies observer policy, not as an excuse to stop the simulation. The policy combines distance, visibility/occlusion where available, stimulus salience, and hysteresis. Exact distances and update rates are scenario parameters to be calibrated, not hard-coded biological claims.

| Zone | Behaviour and presentation | Cost policy |
|---|---|---|
| Immediate / flight | Rabbits detect the player as a threat according to a declared stimulus policy, orient away, then flee with coherent hops/bounds. Nearby individuals remain independently responsive. | Full local behaviour, high-rate locomotion, articulated body/ears, collision-aware movement when Physics is available. |
| Awareness / listening | Rabbit remains still or continues a low-interruption activity; ears perk and rotate toward the player/stimulus, with slight head orientation where warranted. | Attention and ear articulation update; body locomotion remains settled unless another need overrides it. |
| Ambient / autonomous | Rabbits forage, rest, explore, groom, socialize, reproduce, and respond to non-player world events. | Lower-rate or event-driven decisions; preserve authoritative coarse motion and needs. |
| Beyond active observation | Population and ecology continue advancing. Do not teleport rabbits toward a screen edge or force a shared direction. | Aggregate or coarse updates may be used only with a documented state/continuity contract. |

The distance bands must use hysteresis so a rabbit near a boundary does not flicker between states. Promotion/demotion must preserve stable identity, position, velocity/motion phase, attention state, and any active procedure phase. The player's position and forward direction must be expressed in the same declared world coordinate frame as the rabbit observations.

### Important distinction: Event Horizon versus behaviour

Renderer Event Horizon selects what deserves representation and at what fidelity. Bunnies owns whether a rabbit notices a stimulus and what it decides to do. The adapter may use the selected horizon as a cost/fidelity hint, but it must not silently convert a renderer classification into a biological decision. Stimulus perception and attention remain explicit simulation inputs/policy.

## Player navigation and semantic interaction

The first-person host needs stable world-space position and orientation, keyboard/mouse movement/look, and later controller/touch/VR adapters. Movement and look are separate semantic channels; interaction (inspect/follow/offer food, if later added) is a separate intent.

FSM_UserIO's current development contracts carry semantic observations, expressions, intents, correlation context, and payloads. They do not themselves subscribe to keyboard/mouse events, poll a controller, or move a camera. Therefore:
- host adapters acquire physical input;
- adapters map it to semantic observations/expressions;
- the host interprets and validates semantic intent;
- the experience controller applies camera/player movement to the world;
- the simulation receives a versioned observer/stimulus state;
- rabbits react through their own policy.

Test the reported rightward drift separately from navigation: rabbit movement vectors must derive from each rabbit's stable identity, local state, and world/environment inputs, never from collection index, render order, a shared direction, camera-relative right, or a global per-frame random draw. Add a deterministic population test that permutes storage/iteration order and verifies identical per-ID movement outcomes.

## Habitat ecology: food is a living resource

Food must exist as authoritative, spatially distributed habitat resources rather than a decorative texture or infinite pickup. A resource patch has stable identity, bounded capacity, current biomass/availability, growth policy, and consumption accounting. Growth and consumption must conserve the declared resource quantity within the model's rules.

Rabbits forage by selecting reachable/known resource patches using their needs, sensory range, travel cost, and deterministic individual variation. Eating changes both rabbit needs and patch biomass. Growth proceeds over simulation time with explicit environmental inputs; depleted patches recover according to their growth policy. A patch must not grow beyond capacity, go negative, or regenerate merely because it is outside the camera view.

First ecology slice:
1. Define resource patch identity, capacity, biomass, growth rate, units, and time semantics.
2. Define consumption limits and deterministic competition when multiple rabbits forage one patch.
3. Define rabbit hunger/energy response and the foraging decision.
4. Add regrowth and conservation invariants.
5. Add deterministic tests for depletion, recovery, capacity, competition, and replay.
6. Add spatial indexing only when measurements show a need.

## Gesture and articulation integration

The current Gestures base evaluator accepts named local transforms and evaluates keyframes. It does not yet impose a parent/child hierarchy, automatically map a quadruped rig, solve IK, perform dynamics, or evaluate on the GPU. Gestures also has separate research prototypes for stateful planar joint hierarchy and constrained hinges; these are not a production 3D quadruped runtime.

A first executable, rabbit-specific evaluator fixture now exists in Gestures: [Rabbit articulated Gesture fixture](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/blob/development/docs/RABBIT_ARTICULATED_GESTURE_FIXTURE.md), with tests for a settled listening pose with independent ears, a five-phase hindlimb-driven hop, and stable identity-seeded replay. This is evaluator-backed named-transform data only; it is not yet a Bunnies rig adapter, FSM_API-driven native procedure, hierarchy composer, or physical gait. The fixture's transform names remain provisional until validated against the actual rabbit asset.

Use a rabbit as a real non-humanoid consumer to drive the existing Gestures articulated-motion and stateful-hierarchy research. Start with a declared quadruped transform vocabulary and explicit mapping owned by the Bunnies/rig adapter. Candidate procedures include idle breathing/posture, listening ear movement, sniffing, grazing, grooming, hop cycle, landing/recovery, and flee/bound. Keep the initial rig small and validate each procedure independently. Do not freeze a general-purpose rig schema solely to satisfy this one demo.

A tiered approach should preserve a common action/event phase:
- distant: coarse root trajectory and small number of pose parameters;
- ambient: body/head/limb procedural pose;
- listening: add independently evaluated ears and head orientation;
- immediate: full near-field articulated procedure and optional Physics handoff.

All tiers must represent the same underlying rabbit and procedure. Promotion cannot restart a hop, teleport the rabbit, or reset its ear response.

## GPU and scale strategy

GPU is a target for measured parallel work, not a slogan or a reason to abandon a CPU correctness reference.

Candidate workload split:
- **CPU authoritative reference first:** stable IDs, deterministic decisions, resource accounting, lifecycle, and benchmarkable behaviour.
- **GPU-friendly data layout:** packed structure-of-arrays buffers, stable index/ID mapping, explicit versioned inputs/outputs, minimal per-agent branching where practical.
- **GPU candidate work:** bulk transform/pose evaluation, vegetation visual growth, instance generation, culling/indirect drawing, and later selected compute kernels whose semantics can be compared against the CPU reference.
- **CPU remains authority for:** host input interpretation, scenario policy, deterministic replay orchestration, and any domain decisions not yet proven equivalent in a GPU path.

A GPU path must state whether it is presentation-only, approximate simulation, or authoritative simulation. Do not conflate a high draw count with a high simulation count. Measure both.

## Benchmark ladder and evidence

Use repeatable seeded workloads at 100, 1k, 10k, 100k, and larger only where practical. Record:
- rabbits alive and active by behaviour/fidelity tier;
- food patch count, biomass, growth, and consumption;
- behaviour transitions and joint/pose evaluations per second;
- simulation step latency distribution and simulated-time throughput;
- allocations, memory footprint, CPU time, GPU time, transfer/synchronization cost, and frame-time distribution;
- correctness/determinism checks and per-ID replay parity;
- machine, OS, runtime, driver, GPU, build/commit, seed, scenario, and benchmark version.

Benchmark simulation, gesture evaluation, resource ecology, GPU presentation, and rendering independently before reporting combined end-to-end performance. Establish the CPU reference first. Report the measured crossover where richer articulation or GPU execution becomes cheaper, not an assumed threshold.

## Required regression and acceptance tests

1. Same seed, scenario, and ordered inputs produce identical authoritative state.
2. Permuting rabbit storage/iteration order does not change per-ID outcomes.
3. No rabbit drifts in a shared direction solely due to collection or camera orientation.
4. No rabbit crosses the habitat boundary or disappears because its presentation moves offscreen.
5. Threat response is directionally correct, independently varied, and has a bounded response policy.
6. Awareness produces a still body with coherent, stimulus-directed ear motion.
7. Ambient rabbits continue autonomous needs/foraging when the player is elsewhere.
8. Promotion/demotion across observer zones preserves identity, motion phase, and state continuity.
9. Food biomass remains within [0, capacity], and growth/consumption accounting is conserved.
10. Gestures requests and achieved/physical state are represented separately.
11. GPU outputs are compared against CPU reference cases within declared tolerances before any equivalence or speed claim.
12. Population benchmarks distinguish simulated agents from rendered instances and record complete machine/runtime context.

## Implementation sequence

1. Fix and test the rightward/offscreen movement defect and establish player navigation with the existing host input boundary.
2. Verify the Bunnies → Renderer observer adapter against current Event Horizon contracts; keep classification separate from behaviour.
3. Specify and implement resource patch conservation, growth, consumption, and deterministic foraging.
4. Implement the hierarchical rabbit behavior model through FSM_API. Benchmark its supported runtime representations, processing groups, context/handle lifecycle, and data layout; do not compare it against or substitute a competing FSM engine.
5. Integrate a small quadruped Gesture fixture, starting with body/head/ears, and use the rabbit as a real Gestures consumer.
6. Add fidelity promotion/demotion and continuity tests.
7. Establish CPU population/ecology/gesture baselines, then introduce measured GPU workloads.
8. Reconcile README, domain model, observer computation, exhibit documentation, tests, and StoryBuilder narrative with verified implementation only.

## Non-goals and guardrails

- No Unity, Three.js, or alternate rendering framework is introduced as the authoritative Workshop runtime.
- No claim that the current JavaScript Pages port executes the native .NET core or has deterministic parity with it.
- No claim of a general hierarchical 3D FSM, full quadruped IK, GPU simulation, or 100k+ performance until implemented and measured.
- No per-rabbit/per-joint heap object graph is assumed to scale; the hierarchy is preserved semantically while execution representation is measured.
- No edits to `master`, branch deletion, NuGet publication, or manual Pages deployment are authorized by this work.
