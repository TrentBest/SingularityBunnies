# Integer-Backed FSM_API Integration Contract

**Status:** integer source dependency and API integration smoke test are implemented and CI-verified. The full native rabbit behavior migration is not complete; this document distinguishes the verified dependency/API proof from the remaining behavioral migration.

## Decision

The **integer-backed FSM_API runtime is the primary behavioral runtime** for SingularityBunnies. The string-backed runtime is not the production fallback. It may be measured as a comparison only when useful.

Do not author a Bunnies-local state machine, scheduler, transition table, enum-driven behavioral engine, or shadow runtime. Domain arrays may continue to store numeric measurements, positions, energy, stable identities, and observation data; they must not become a second source of behavioral state.

## Exact source authority

The inspected FSM_API development revision is:

- Repository: [TrentBest/FSM_API](https://github.com/TrentBest/FSM_API)
- Branch: `development`
- Revision inspected: [`b9ba716eeace39b1f6ebcfa5e29b0c605536d418`](https://github.com/TrentBest/FSM_API/commit/b9ba716eeace39b1f6ebcfa5e29b0c605536d418)
- Integer implementation: `FSM_API/IntegerBacked/`
- Integer regression suite: `Tests/IntegerBacked/`

The currently published NuGet 1.0.13 package is not the integer-backed 2.0 development API. Bunnies now consumes the actual source through the `dependencies/FSM_API` Git submodule, pinned to the inspected commit, and references `FSM_API/FSM_API.csproj` from the native core project. CI initializes the submodule and builds the real net10.0 FSM_API assembly. Do not replace this with a PackageReference to 1.0.13 or publish/change FSM_API's version as part of this consumer work.

## Current verified integration checkpoint

- Git submodule: `dependencies/FSM_API`, pinned to `b9ba716eeace39b1f6ebcfa5e29b0c605536d418`.
- Native core project: references `../../dependencies/FSM_API/FSM_API/FSM_API.csproj`.
- Integration proof: `tests/SingularityBunnies.Core.Tests/IntegerFsmApiIntegrationTests.cs` creates an isolated `FSMRuntime`, builds an integer definition with `FSMBuilderInt`, creates an `FSMHandleInt`, and verifies the API's own state/update/transition behavior.
- Scheduling proof: an isolated integration fixture assigns eight contexts to four distinct integer FSM definitions / processing groups, updates one group per host frame, and verifies each cohort receives one update every four frames. A separate fixture verifies positive `processRate: 3` cadence. The live-population integration is described separately below.
- Live population integration: `RabbitPopulation` now registers reusable integer-backed Wandering/Resting definitions per configured cohort, creates one `FSMHandleInt` and caller-owned context per live rabbit, derives snapshot behavior from `CurrentStateID`, and advances one processing group per simulation tick. The live-population tests verify stable-ID cohort transitions and handle cleanup.
- CI evidence: [build-and-test #50465944528](https://github.com/TrentBest/SingularityBunnies/actions/runs/50465944528) passed 30 core tests, 7 Renderer adapter tests, 6 Gestures adapter tests, and the benchmark-harness build. The logs show the pinned FSM_API submodule being checked out and the real `FSM_API.dll` being built.
- Workshop composition evidence: [visualize-proof #50450914771](https://github.com/TrentBest/SingularityBunnies/actions/runs/50450914771) passed with the pinned submodule initialized.

**Current boundary:** Wandering/Resting is now driven by one live integer-backed FSM_API handle per rabbit, and `RabbitSnapshot.Behavior` is derived from `FSMHandleInt.CurrentStateID`; the old `_resting` shadow-state array has been removed. Age, energy, position, and other numeric measurements remain in compact arrays. The next hierarchy slices are separate motivation/needs, perception/attention, social response, locomotion coordination, body coordination, and independently behaving ears/head/spine/limbs. Do not reintroduce a Bunnies-local FSM or duplicate state authority.

## Verified integer API

The source exposes:

- `TheSingularityWorkshop.FSM_API.IntegerBacked.FSMBuilderInt` for integer FSM/state/process-group identities.
- `TheSingularityWorkshop.FSM_API.IntegerBacked.FSM` for integer-backed definitions.
- `TheSingularityWorkshop.FSM_API.IntegerBacked.FSMRuntime` for isolated runtime ownership and updates.
- `TheSingularityWorkshop.FSM_API.IntegerBacked.FSMHandleInt` for live integer-backed handles.
- `TheSingularityWorkshop.FSM_API.IntegerBacked.FsmApi` as the integer API facade.

A Bunnies-owned `FSMRuntime` instance is preferred for each independently owned simulation instance/test fixture. This avoids accidental cross-population coupling through the facade's process-wide static `FsmApi.Runtime`, while still using FSM_API's actual runtime implementation. Definitions are reusable; live handles and their contexts belong to individual rabbits/parts.

Canonical construction/execution shape:

```csharp
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_API.IntegerBacked;

var runtime = new FSMRuntime();

var definition = new FSMBuilderInt(
        fsmID: 1,
        processRate: -1,
        processingGroupID: 1)
    .State(0, onUpdate: context => { /* domain callback */ })
    .State(1, onUpdate: context => { /* domain callback */ })
    .WithInitialState(0)
    .Transition(0, 1, context => /* domain guard */ false)
    .BuildDefinition();

runtime.Register(definition, processingGroupID: 1);
FSMHandleInt handle = runtime.CreateInstance(1, callerOwnedContext);
runtime.Update(1);
```

`BuildDefinition()` returns a definition; it does not register it. Registration and instance creation are explicit runtime operations.

Every caller-owned context implements the real `IStateContext` contract, including `Name` and `IsValid`. `IsValid == false` suspends computation for every handle sharing that context; it does not destroy or unregister those handles. Per-part contexts must be distinct when ear/joint eligibility or identity differs.

The authoritative current state is `FSMHandleInt.CurrentStateID`. FSM IDs, state IDs, and processing-group IDs remain integers end-to-end. Do not convert them to names and back in the update path.

## Integer identity ceiling is not population capacity

The inspected integer FSM implementation documents direct array-indexed FSM/state IDs from 0 through `FSM.MaximumSupportedArrayIndex` (1,048,575), inclusive. This is the supported **definition/state ID index range**, not a promise that one million rabbit handles or contexts are affordable. The runtime still maintains live handles and bookkeeping collections.

The benchmark must measure actual live handles and contexts, not infer capacity from the ID ceiling. The opt-in benchmark harness now exercises live `RabbitPopulation` FSM_API handles at 100, 1k, 10k, and 100k rabbits: four processing groups are serviced one group per host frame, with `processRate` -1 and 4 compared. The output records live handles, FSM callbacks, callbacks per frame, frame throughput, elapsed time, allocations, and working set. The current `FSMRuntime.Update(groupId)` implementation snapshots the registered handle list and scans it while selecting matching FSM definitions, so fewer callbacks do not necessarily mean proportionally less CPU or allocation cost. The benchmark intentionally measures that real runtime behavior rather than assuming group updates are constant-time. Record at least:

- rabbit count and independently modeled processes per rabbit;
- registered definitions, live `FSMHandleInt` handles, and context count;
- transitions and callbacks per simulation tick;
- processing-group update cost and per-group cadence;
- p50/p95/p99 tick latency, throughput, allocations, managed memory, and GC activity;
- deterministic output and lifecycle correctness at every population tier.

## Scheduling and lifecycle constraints

FSM_API's process-rate semantics are host-update-call based:

- `-1`: process on every update of that processing group;
- `0`: manual/event-driven; skipped by automatic group updates;
- positive `N`: process on every Nth update call for that group.

The host owns the simulation clock and calls `FSMRuntime.Update(groupId)` at explicit deterministic phase boundaries. Positive rates do not create wall-clock timers. Use separate integer processing groups for decision, perception, locomotion, and articulation only when the phase order and cadence are explicit and tested.

The integer runtime supports FIFO deferred structural mutations during callbacks. Definition replacement is destructive to existing handles; it is not a state migration. Integer `MoveInstance` is a definition-cohort transfer requiring an explicit state mapping; it is not per-handle scheduling. Do not assume string/integer feature parity: the 2.0 public contract documents current gaps, particularly in mutation and diagnostic surfaces. Bunnies must stay within verified integer API capabilities.

## Rabbit topology

Reuse a small, explicit set of integer-backed definitions across the population. Create independent live handles and caller-owned contexts for independently evolving processes, beginning with:

1. life/development;
2. motivation/needs;
3. perception/attention/threat;
4. locomotion/procedure selection;
5. body coordination;
6. left and right ear response;
7. head orientation;
8. spine and limb phases where independent behavior is justified.

Do not allocate a handle merely because a mesh part exists. Each process must have a meaningful state vocabulary, inputs, outputs, lifecycle, and deterministic tests. Do not collapse genuinely independent parts into a shared indistinguishable context.

The current compact `RabbitPopulation` arrays remain the storage for numeric measurements and bulk transform data; the handwritten `RabbitBehavior`/resting decision path has been replaced by live FSM_API state. Further migration should add independent FSM_API processes for motivation, perception, social response, locomotion coordination, and body parts, while preserving the current live handle as the authoritative Wandering/Resting process.

## Scale and environment expansion

The current temporary browser exhibit declares 12 founders and a 256-rabbit capacity. The native core accepts a caller-supplied capacity and does not yet own explicit bounded habitat dimensions. The browser exhibit also runs a duplicate JavaScript simulation and a temporary Three.js renderer; it is not the production architecture and must not be expanded as a substitute for native simulation or Workshop Renderer/Visualize integration.

The requested next population target is 24 founders and a 512-rabbit capacity. The environment expansion must be implemented in the authoritative native habitat model and then carried into the Workshop-native presentation. Do not treat enlarging a ground mesh alone as a habitat model: boundaries, navigable area, food distribution, refuge locations, density, and spatial-query correctness must scale coherently.

## Biological evidence and modeling direction

Implement evidence-backed behavior as independently testable domain rules, with source notes and confidence/abstraction labels:

- **Locomotion:** rabbit locomotion is hindlimb-dominant; hindlimbs extend synchronously, forelimbs use an alternating rhythm, and the flexible spine contributes active extension/flexion. Avoid a generic dog-like diagonal trot as the canonical rabbit bound.
- **Vigilance and alarm:** grazing is interrupted by head-up scanning; threat response includes freezing/flight and hind-foot thumping that can propagate alarm to nearby rabbits.
- **Sensory behavior:** model independent ear orientation, head/gaze, vibrissal/tactile exploration, and olfactory investigation as distinct inputs/outputs rather than cosmetic animation.
- **Social behavior:** model approach/avoidance, recognition/familiarity, grooming, displacement, following, play, role changes, and disengagement as individual decisions, not synchronized choreography.
- **Communication:** chin marking, scent/latrine placement, and context-dependent territorial signals should be represented as persistent environmental/social information only when their causal rules are implemented.
- **Feeding and physiology:** foraging, cropping, chewing, hindgut fermentation, caecotrophy, hydration, and energy balance should be modeled at explicit abstraction levels; do not imply clinical/veterinary validation.

Research starting points:
- [Lagomorpha as a Model Morphological System](https://www.frontiersin.org/journals/ecology-and-evolution/articles/10.3389/fevo.2021.636402/full) — locomotor morphology and active spinal contribution.
- [A loss-of-function mutation in RORB disrupts saltatorial locomotion in rabbits](https://journals.plos.org/plosgenetics/article?id=10.1371/journal.pgen.1009429) — synchronous hindlimb and alternating forelimb pattern.
- [NC3Rs Laboratory Rabbit Ethogram](https://nc3rs.org.uk/sites/default/files/2022-01/Laboratory%20rabbit%20ethogram.pdf) — observable locomotor, social, and play behaviors.
- [Rabbit Basic Science](https://pmc.ncbi.nlm.nih.gov/articles/PMC7158370/) — physiology, behavior, social structure, and digestion.
- [The Social Nature of European Rabbits](https://pmc.ncbi.nlm.nih.gov/articles/PMC5113872/) — social group structure and interaction.
- [Importance of latrine communication in European rabbits](https://pmc.ncbi.nlm.nih.gov/articles/PMC4908761/) — spatially distributed scent/latrine communication.

These are research inputs, not permission to hardcode every reported pattern as universal. Record species, population, study conditions, evidence strength, and deliberate simplifications for each implemented rule.

## Acceptance gates

1. [Complete] Bunnies references the pinned FSM_API source and CI builds/tests against it; the integer API smoke test passes.
2. [Next] A single rabbit runs multiple real `FSMHandleInt` handles with distinct contexts; remove the legacy array-driven behavior authority.
3. A two-rabbit deterministic test proves independently evolving ear/perception/locomotion states and stable identities.
4. Current-state snapshots are projections of FSM_API handles, not a second state authority.
5. Population benchmarks report real handle/context counts and compare identical seeded logical workloads.
6. 24-founder/512-capacity target and enlarged bounded habitat pass deterministic spatial coverage, boundary, density, and resource-distribution tests.
7. The production exhibit consumes native Bunnies snapshots through Renderer and Visualize; it does not run a duplicate browser simulation or use a third-party renderer.
8. Documentation clearly distinguishes implemented behavior, evidence-backed rules, hypotheses, and future work.

No Pages deployment, NuGet publication, master change, branch deletion, or FSM_API release is implied by this contract.
