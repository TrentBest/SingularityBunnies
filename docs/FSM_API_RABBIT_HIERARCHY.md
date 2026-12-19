# Rabbit Hierarchy Built on FSM_API

> Normative architecture direction: rabbit behaviour state machines are defined and executed through The Singularity Workshop's FSM_API. This is not a proposal to replace FSM_API with handwritten enums, custom transition tables, or a parallel state-machine engine.

## The design commitment

"An FSM for everything" means the domain is expressed as cooperating FSM_API definitions and live FSM_API handles:

- A rabbit has separate FSMs for life/lifecycle, motivation, perception/attention, locomotion, social response, and body-level coordination.
- Each independently behaving ear has its own FSM_API instance.
- Each independently behaving joint or joint group can have its own FSM_API instance where the experiment demonstrates useful independent state.
- Higher-level rabbit behaviour coordinates lower-level body-part machines through explicit shared domain context and typed intent/state data.
- Reusable FSM definitions serve many live rabbit instances. A definition is not a rabbit; a handle is a live stateful instance.

The rabbit is a stress test of FSM_API composition, processing groups, process rates, instance counts, context sharing, and lifecycle management. **The integer-backed FSM_API runtime is the production target**, not a later optional experiment. Measure the real cost rather than avoiding the requested architecture in advance. The source-verified integration contract is [Integer-Backed FSM_API Integration](INTEGER_FSM_API_INTEGRATION.md).

## Verified FSM_API contracts

The inspected FSM_API `development` source establishes the integer-backed production path:

1. `TheSingularityWorkshop.FSM_API.IntegerBacked.FSMBuilderInt` builds definitions using integer FSM IDs, state IDs, and processing-group IDs.
2. `BuildDefinition()` returns an integer-backed `FSM`; registration is explicit through `FSMRuntime.Register(definition, processingGroupID)`.
3. `FSMRuntime.CreateInstance(fsmID, context)` creates a live `FSMHandleInt` bound to a caller-owned `IStateContext`.
4. `FSMHandleInt.CurrentStateID` is the authoritative current-state identity; integer IDs remain integers through execution.
5. `FSMRuntime.Update(processingGroupID)` advances definitions in that group. Process rate -1 means every group update, 0 means manual/event-driven, and positive N means every Nth group update. These are host-update-call semantics, not wall-clock timers.
6. `IStateContext` inherits `IContext`, so every context supplies `Name` and `IsValid`. Invalidity suspends every handle sharing that context; it does not unregister or destroy handles.
7. `FSMRuntime` can be instantiated per population/test fixture. Prefer this over the integer facade's process-wide static runtime when simulation isolation is required.
8. Integer FSM/state IDs are direct array indexes, bounded by `FSM.MaximumSupportedArrayIndex` (1,048,575). This is not a live-handle or rabbit-count guarantee; measure actual runtime cost.

The currently published NuGet 1.0.13 package is not the integer-backed 2.0 development API. Bunnies must consume the actual FSM_API source at a pinned development revision until an explicitly authorized package release makes the integer API available.

Canonical source: [FSM_API development](https://github.com/TrentBest/FSM_API/tree/development), inspected at [b9ba716](https://github.com/TrentBest/FSM_API/commit/b9ba716eeace39b1f6ebcfa5e29b0c605536d418), especially `FSM_API/IntegerBacked/FSMBuilderInt.cs`, `FSM_API/IntegerBacked/FSMRuntime.cs`, `FSM_API/IntegerBacked/FSMHandleInt.cs`, `FSM_API/IStateContext.cs`, and `FSM_API/IContext.cs`.

## Rabbit context topology

Use caller-owned context objects. Every context passed to FSM_API implements IStateContext. Contexts contain domain data and links; FSM_API owns transition/handle lifecycle, not rabbit data.

~~~text
RabbitDomainContext : IStateContext
├── RabbitLife FSMHandle
├── RabbitMotivation FSMHandle
├── RabbitPerception FSMHandle
├── RabbitLocomotion FSMHandle
├── RabbitSocial FSMHandle
├── RabbitBodyCoordinator FSMHandle
├── LeftEarContext : IStateContext ── LeftEar FSMHandle
├── RightEarContext : IStateContext ─ RightEar FSMHandle
├── HeadContext : IStateContext ───── Head FSMHandle
├── SpineContext : IStateContext ──── Spine FSMHandle
├── TailContext : IStateContext ───── Tail FSMHandle
├── ForelimbLeftContext ───────────── ForelimbLeft FSMHandle
├── ForelimbRightContext ──────────── ForelimbRight FSMHandle
├── HindlimbLeftContext ───────────── HindlimbLeft FSMHandle
└── HindlimbRightContext ──────────── HindlimbRight FSMHandle
~~~

A per-part context carries stable rabbit ID, stable part ID, a parent RabbitDomainContext reference, local intent/measurement values, and validity. Two ear handles must not share an indistinguishable context if their callbacks need to know which ear they control. Top-level FSM handles may share the root context; each physical part gets a small part context with a link to the root.

This is a starting topology, not a mandate to allocate exactly this list for every fidelity tier. Add/remove body-part handles according to measured detail tiers while preserving logical rabbit and stable part identities.

## State ownership and coordination

- Parent FSMs own high-level decisions: life, motivation, attention, locomotion mode, and whether a procedure is active.
- Part FSMs own local behavioural phase: left/right ear listening and settling, head orientation, individual limb phases, spine response, and tail balance.
- Parent context publishes explicit intent and constraints; part contexts read those values and publish local desired motion.
- A child machine must not silently rewrite the parent's motivation or lifecycle state.
- State transitions must be deterministic for identical seeded inputs and context state.
- Avoid callback side effects that depend on handle iteration order. Where simultaneous transitions matter, use an explicit phase/barrier: gather stimuli, update coordinator FSMs, update part FSMs, then resolve/commit motion intent.
- FSM state expresses desired procedure/behaviour. Physics owns achieved physical state when connected; Renderer/Visualize consume presentation data.

## Example behaviour composition

A rabbit hears the player at awareness range:

1. Perception FSM transitions from Unaware to Listening.
2. Motivation FSM chooses AttendToStimulus or suspends forage interruption according to scenario policy.
3. Locomotion FSM remains in Still; attention does not automatically cause movement.
4. Body coordinator publishes a listening posture intent.
5. Left-ear and right-ear FSMs independently transition toward Orienting/Listening using stimulus bearing and their own part context.
6. Head FSM can orient after the ears begin tracking; it need not mirror ear motion.
7. If the player crosses the flight threshold, perception publishes a threat; locomotion transitions to Flee, and body/limb FSMs enter a coordinated bound procedure.
8. When the stimulus recedes, each machine settles through its own transition path. No fidelity-tier switch resets the active phase.

## Scheduling strategy

Use FSM_API processing groups to separate semantic cadence, for example:

- Bunnies.Decision: motivation, social decisions, and lower-frequency life decisions.
- Bunnies.Attention: perception and listening response.
- Bunnies.Locomotion: root movement and gait phase.
- Bunnies.Articulation: ears, head, spine, tail, and limb procedures.
- Bunnies.Observed: elevated near-field detail, if API scheduling and measured cost support a distinct group.

The host owns the simulation clock and calls the owned FSMRuntime.Update(integerGroupID) at declared deterministic boundaries. Positive process rates reduce evaluation frequency but do not create independent clocks. Event-driven (0) machines advance only through explicit, ordered events/manual update paths. Group IDs and FSM/state IDs remain integer values end-to-end.

### Staggering a large cohort across host frames

For one logical behavior class that must be spread across frames, register a small fixed set of equivalent FSM_API definitions with distinct integer FSM IDs, assigning each definition to its own integer processing group. Reuse each cohort definition across many rabbit handles; do not create one definition per rabbit. Assign each rabbit's handle to a cohort using its stable rabbit ID, so compaction cannot reshuffle membership. The host advances one cohort group per frame in deterministic round-robin order. The handle remains registered between calls, preserving its authoritative FSM state while that cohort is not selected.

With `G` cohort groups and `processRate = -1`, each rabbit's cohort is serviced once every `G` host frames. A positive process rate `N` means every Nth update call for that group, so the effective cadence is `G × N` host frames when the host calls one group per frame. `processRate = 0` remains manual/event-driven. This is an FSM_API processing-group policy, not a Bunnies-local scheduler or a second clock. The native `RabbitPopulation` now creates one live `FSMHandleInt` per rabbit for the Wandering/Resting behavior process. Stable rabbit IDs select one of a small set of equivalent cohort definitions; the host advances one group per simulation tick. The integration fixtures and live population tests verify four-group staggering and positive process-rate cadence, and the benchmark measures the real handles at scale. The wider hierarchy—motivation, perception, social response, body coordination, ears, head, spine, and limbs—remains to be implemented as independent FSM_API processes.

Do not use IStateContext.IsValid to pause one part when the same context is shared by other handles; it suspends all handles sharing that object. Per-part contexts permit per-part eligibility, but invalidity retains registered handles. Explicit handle removal/recreation is a separate lifecycle operation and must be tested for continuity and allocation cost.

## Fidelity tiers without abandoning FSM_API

Fidelity tiers change which machines are actively evaluated and how detailed their output is; they do not replace the rabbit's FSM_API domain model.

- Ambient: life, motivation, foraging, and coarse locomotion remain active. Articulation machines may run at lower cadence or use reduced part sets.
- Listening: attention, head, and both ear FSMs receive elevated evaluation; locomotion remains still unless another valid motivation overrides it.
- Flight/immediate: locomotion, body coordinator, gait, and required limb FSMs receive high-rate evaluation; ears/head retain their own states.
- Distant aggregate: simulation preserves authoritative needs, identity, and coarse motion. It may defer presentation and selected low-value body-part evaluation, but must document how FSM state and elapsed time remain coherent when promoted.

Promotion/demotion must not create a new rabbit, reset a state machine to its initial state, restart a hop, or lose the ear's current listening direction. If a handle is temporarily removed for a measured reason, retain enough authoritative state to recreate it with an explicit state restoration contract; test that path against keeping the handle registered at a slower process rate.

## Scale experiment: compare FSM_API modes, not FSM_API against a substitute

Benchmark at 100, 1k, 10k, and 100k rabbits (and larger only when practical), using identical seeded scenarios and identical logical machine topology.

Compare:
1. FSM_API string-backed definitions and handles.
2. FSM_API integer-backed definitions and FSMHandleInt/runtime.
3. Multiple processing groups and process-rate schedules.
4. Full articulation versus progressively reduced part sets at observer tiers.
5. Keep-registered/slow-cadence versus explicit handle removal/recreation for distant parts.

Record actual definitions, handles per rabbit, live handles total, context count, transitions per second, group update cost, p50/p95/p99 tick latency, allocations, managed memory, CPU time, and GC activity. Separately record rendering and GPU costs. The integer-backed runtime has its own runtime/handle implementation and collection management; do not assume it is allocation-free or GPU-executed. Measure it.

The CPU/FSM_API implementation remains the behavioural correctness reference. GPU work may accelerate independent downstream workloads—bulk pose transforms, vegetation growth, instance generation, culling, or other proven parallel kernels—but must not silently bypass FSM_API's authoritative behavioural transitions. A GPU behavioural backend is a separate parity experiment, not a presumed replacement.

## First implementation slice

1. [Complete] Consume the pinned FSM_API development source through the `dependencies/FSM_API` submodule and native-core project reference. The integer runtime smoke test is in CI. Do not claim NuGet 1.0.13 provides the integer runtime, and do not publish or change FSM_API's version as part of this consumer task.
2. [Complete] Replace the legacy wandering/resting state path with one live integer-backed FSM_API handle per rabbit, assigned to a stable-ID cohort. [Next] Add reusable independent blueprints for life, motivation, perception, locomotion, and body coordination.
3. Instantiate those definitions for one rabbit, with independent left-ear and right-ear contexts/handles.
4. Demonstrate awareness: unaware → listening; still body; independently orienting ears; stimulus recedes → settle.
5. Demonstrate threat escalation: listening → threat → flee, with locomotion and limb FSMs coordinating one hop/bound procedure.
6. Add deterministic transition-order, per-ID replay, handle lifecycle, and promotion/demotion tests.
7. Make the integer-backed API the first and authoritative implementation. Benchmark real handles/contexts and actual workloads; use string-backed measurements only as an optional comparison.
8. Scale through the benchmark ladder and publish measured results only after repeatable runs.

## Guardrails

- FSM_API is the required state-machine abstraction for this domain experiment.
- Do not replace it with custom enums/transition tables as the production state-machine implementation.
- Data-oriented arrays remain appropriate for physical measurements, transforms, stable IDs, resource quantities, and GPU buffers; those arrays are not a substitute FSM runtime.
- Do not assume a heavyweight per-joint topology is too expensive before measuring it.
- Do not assume it is cheap before measuring it.
- Do not change FSM_API package version, publish a NuGet package, edit master, delete branches, or manually deploy Pages without appropriate explicit authorization.
