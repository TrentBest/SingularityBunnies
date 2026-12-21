# Domain model and implementation map

**Status:** This document describes the implementation at the current `development` head. It is a boundary and acceptance map, not a claim that every planned subsystem exists.

## Domain responsibility

SingularityBunnies is the authority for the simulated rabbit population. It owns rabbit identity, state, behavior, lifecycle, population accounting, scenario inputs, deterministic time advancement, and simulation telemetry.

It does not own:
- observer relevance, representation selection, or render-frame policy (Renderer);
- scene manifestation, visualization backends, or image production (Visualize);
- visitor journey, fictional canon, or exhibit pacing (StoryBuilder);
- application hosting, input, or wall-clock pacing (a separate Workshop host).

The core remains headless and does not depend on Renderer or Visualize. The Renderer adapter is an optional integration project.

## Implemented domain slice

| Concept | Current behavior |
| --- | --- |
| Scenario | Immutable validated configuration: capacity, seed, reproduction interval, maximum age (effectively unbounded by default at `int.MaxValue`), initial energy, energy drain, minimum reproduction energy, movement distance, rest threshold, resume threshold, recovery rate, minimum/maximum wander-leg duration, and maximum turn radians per tick, behavior process-group count (default 1; maximum 65,536), and FSM_API process rate (default -1, every group update). The default minimum reproduction energy is 50% of initial energy; explicitly supplied thresholds are validated against the configured initial energy. |
| Identity | Monotonically increasing positive IDs. Compaction after death does not reuse IDs; newborns receive the next ID. |
| Space | Two-dimensional finite `double` coordinates. `PopulateHabitat` deterministically seeds an area-uniform circular footprint using stable IDs and the scenario seed; it validates capacity and coordinate bounds before adding any rabbits. This is geometric initialization, not habitat suitability or resource modeling. Each rabbit stores a persistent heading, target heading, and remaining wander-leg ticks. `RabbitSnapshot.HeadingRadians` exposes the authoritative current heading in the same world plane so presentation adapters can orient the body along its travel direction; it is not an articulated head/ear/joint pose. Seeded per-ID/per-tick variation selects a new target only when a leg expires; shortest-arc turning is clamped by the configured maximum angular rate. Active rabbits move one configured step along the updated heading. This provides deterministic, continuous wandering, not yet home-range navigation, collision avoidance, or habitat-aware locomotion. Resting rabbits recover in place. |
| Time | Explicit fixed-tick advancement. No wall-clock dependency in the core. |
| Behavior | `Wandering` and `Resting` are authoritative integer-backed FSM_API states; `RabbitSnapshot.Behavior` is a projection of `FSMHandleInt.CurrentStateID`. Energy drain applies to active ticks; resting ticks recover energy. Separate rest/resume thresholds provide hysteresis. Each rabbit is assigned to a stable-ID cohort; the host advances one processing group per simulation tick. `BehaviorProcessRate` controls execution on each group update (`-1` every call, positive N every Nth call). |
| Reproduction | Optional age-interval event during an active wandering tick, subject to minimum energy. Telemetry distinguishes `BirthsAttempted`, accepted `TotalBirths`, and `BirthsRejectedCapacity`; every eligible reproduction event is counted even when the population is full. A newborn starts at the parent's post-movement position with age zero and initial energy. |
| Mortality | Energy death when active-tick drain reaches zero or below; age death when the rabbit has already reached its configured maximum age at the start of a tick. The default maximum is `int.MaxValue`, so ordinary scenarios do not silently age out at 100,000 ticks; finite age limits remain explicit scenario choices. |
| Conversion | A host-authorized Bunnies lifecycle transition removes one active rabbit and emits one stable, provenance-bearing collectible; process-local replay protection is tested, while durable shared authority remains a host responsibility. |
| Observation | Immutable per-rabbit snapshots expose stable ID, age, position, energy, FSM-derived behavior, and the current normalized world-plane locomotion heading. Aggregate statistics include FSM callback/update count and live handle count. |
| Storage | Fixed-capacity parallel arrays hold numeric measurements and transforms. Each live rabbit owns one caller-owned FSM context and one integer-backed `FSMHandleInt`; a small set of equivalent definitions is shared across cohort groups. |

| Conversion | A host-authorized, Bunnies-owned lifecycle transition removes one active simulated rabbit and emits one stable rabbit-foot collectible record. The collectible preserves world ID, source rabbit ID, source world revision, source simulation tick, activity ID, and visitor custody owner. Request replay is idempotent within the process; a different request cannot convert the same rabbit again. This in-process service is not durable persistence, cross-process concurrency, identity, transport, or Economy settlement. |

### Rabbit conversion vertical slice

`RabbitConversionService` is the first executable domain seam for the optional return-visit activity:

- The trusted host supplies the authorization decision and a visitor-session identifier; browser passport data is not accepted as authority.
- The Bunnies population removes the source rabbit from its active set and unregisters its FSM_API handle in the same domain operation. Array compaction preserves the surviving rabbits' stable IDs, state, and handle contexts.
- The collectible ID is deterministic for the world and source rabbit (`rabbit-foot:{worldId}:{rabbitId}`). Provenance records the post-transition world revision and source simulation tick.
- The same request ID and same visitor/rabbit tuple returns the original collectible as a replay. Reusing a request ID for a different command is rejected. A different request targeting an already converted or absent rabbit cannot mint another collectible.
- A process-local lock serializes commands through one service instance. A real multi-host world still requires ServerApp's durable authority, revision/CAS semantics, and synchronization; this class must not be mistaken for that service.
- Economy owns custody transfer, stock, fictional pricing, ledger settlement, and receipts. This Bunnies service does not create currency, offer an item for sale, or expose a redeemable asset.

The NUnit proof covers population removal and FSM handle accounting, stable provenance, replay, request-key conflict, unauthorized/missing rabbit, and 32 concurrent attempts against one source rabbit. The first successful conversion is the only mutation.

### Tick semantics

For each fixed tick, the core:
1. advances the authoritative tick counter;
2. processes only the rabbits present at the start of that tick;
3. removes rabbits already at maximum age;
4. applies either active energy drain or resting recovery;
5. removes an active rabbit if energy reaches zero or below;
6. services one FSM_API processing group, allowing due wandering handles to update their heading decision; then moves rabbits that began the tick in `Wandering` (including one that transitions to `Resting` during that tick);
7. updates every survivor's age and energy each tick; the FSM_API handle owns the behavior state and changes it only when its processing group and process rate make it due; activity counters remain per-tick;
8. records eligible births, then appends newborns after the existing population pass.

Newborns therefore do not age, move, reproduce, or consume energy on their birth tick. A rabbit that began a tick resting and crosses the resume threshold remains stationary for that recovery tick; it becomes eligible for active behavior on its next tick.

Activity counters count surviving rabbit-ticks that complete the corresponding behavior update. A rabbit removed for age before its update, or removed by energy death during the active update, does not contribute a completed activity tick.

### FSM_API cohort scheduling

`PopulationScenario.BehaviorProcessGroupCount` configures G stable cohorts (1–65,536). Each rabbit is assigned by stable identity (`RabbitId % G`), so compaction does not reshuffle membership. The host advances one group per simulation tick in round-robin order; `BehaviorProcessRate = -1` executes on every group update, while a positive N executes on every Nth update call for that group. The effective per-rabbit cadence is therefore G ticks at rate -1, or G × N ticks at positive rate N.

`RabbitPopulation.Advance()` continues numeric age/energy/mortality accounting and locomotion every tick. The Wandering/Resting FSM callback and its behavior decision execute only when the rabbit's cohort is serviced. Its `FSMHandleInt` remains registered and retains its current state between service calls. A delayed rest/resume transition is an intentional consequence of a lower decision cadence; scenarios must choose energy thresholds/drain rates that remain viable at their configured cadence. The scenario accepts -1 or positive process rates; manual/event-driven rate 0 is not exposed through this population host yet.
## Gestures consumer integration proof

The optional `integrations/SingularityBunnies.GesturesAdapter` project references the pinned Gestures development source through `dependencies/Gestures`. It resolves an explicit caller-selected `RabbitGestureKind` to the reusable `RabbitGestureCatalog` procedure, derives bounded variation from the stable `RabbitSnapshot.Id`, evaluates a deterministic reference pose, and reports missing transform identities against a supplied rig vocabulary. Adapter tests cover replay, different per-rabbit fingerprints, population iteration-order independence, and mapping diagnostics.

This is not yet a live FSM_API-driven articulation hierarchy, a concrete asset/rig mapping, a browser/Pages integration, or a Physics-backed digging system. The native population now registers one integer-backed FSM_API behavior handle per live rabbit. `Wandering`/`Resting` state is read from `FSMHandleInt.CurrentStateID`; each handle belongs to a stable-ID cohort, and the host advances one FSM_API processing group per tick using the scenario's configured process rate. Age, energy, position, and other numeric measurements remain in compact arrays and caller-owned context. The integer-backed integration tests additionally verify runtime registration, transitions, four-group cohort distribution, and positive process-rate cadence. The Gestures adapter remains an explicit caller-selected procedure evaluator: it does not select behavior, own state transitions, or advance rabbit state machines. A repeated dig procedure is only a motion request. Tunnel geometry and soil displacement require persistent habitat state and Physics integration. The browser exhibit remains a separate JavaScript simulation and does not yet consume this native adapter.

### Native attention and independent-ear FSM_API fixture

The optional Gestures adapter now contains `RabbitAttentionRig`, a deliberately bounded one-rabbit proof:

- A perception/attention FSM_API handle owns `Unaware`, `Listening`, and `ThreatResponse` state.
- Left and right ear FSM_API handles use separate caller-owned contexts and a separate processing group, advanced after perception so both consume the current attention/stimulus inputs deterministically.
- Observer stimulus inputs include presence, normalized bearing, confidence, and an explicit threat flag. Positive bearing is right; a stimulus on one side drives the corresponding ear without forcing the opposite ear to mirror it.
- Tests cover asymmetric ear response, threat escalation, invalid inputs, and identical-sequence replay.

This fixture is not yet attached to every live `RabbitPopulation` handle, does not provide a concrete model rig, and does not claim physically achieved ear motion. It establishes the first multi-handle FSM_API behavior seam for the next population integration step. Gestures remains the procedure evaluator; the fixture's FSM_API handles own attention and ear state selection.

## Current invariants and determinism boundary

- Population count never exceeds configured capacity.
- Stable IDs are not reused after death or compaction.
- A snapshot reports the current authoritative state; presentation does not mutate it.
- `BirthsAttempted` counts every eligible reproduction event; `TotalBirths` counts newborns actually admitted; `BirthsRejectedCapacity` counts attempts rejected only because no capacity remained. Therefore attempted = accepted + capacity-rejected for this current single rejection cause.
- Age and energy deaths are tracked separately; total deaths is their sum.
- Identical seed, scenario, initial additions, and tick sequence are covered for repeatability on the same runtime/platform.
- Cross-platform bit-identical floating-point movement is not claimed.
- Numeric lifecycle and locomotion continue every fixed tick; FSM behavior decisions are staggered by stable-ID processing group and the configured FSM_API process rate. The FSM_API runtime currently snapshots and scans its registered handle list during a group update, so callback reduction does not imply proportional scan-cost reduction.

## Not implemented yet

These are explicit domain gaps, not hidden features:

- habitat state and resources (for example, food and water);
- needs beyond the current energy/rest cycle;
- foraging, resource competition, and resource regeneration;
- sex, pairing, gestation, litter, and inheritance rules;
- social relationships, group behavior, and territory;
- predators, disease, injury, and other ecology interactions;
- spatial indexing and region-level queries;
- additional independent FSM_API processes beyond the current Wandering/Resting behavior handle (motivation, perception, social response, body coordination, ears, head, spine, and limbs); 
- observer-relative simulation cadence, coarse peripheral advancement, and deterministic promotion catch-up;
- persistence, save/restore, and scenario serialization;
- Bunnies-to-Renderer `RenderFrame` production and a separate .NET 10 host that composes Renderer with Visualize.

The current reproduction rule is a deliberately simple interval-based population mechanic. It is not a biological reproduction model. The native core's two-dimensional movement uses deterministic persistent wander legs and bounded shortest-arc turns. Rabbit snapshots expose each individual's remaining wander-leg ticks so tests and observers can inspect phase diversity without inferring it from rendered motion. A regression test verifies replay determinism while requiring a broad spread of independently seeded phases across a 128-rabbit cohort. This is an anti-synchronization diagnostic, not a complete behavioural-diversity metric and not a substitute for the planned FSM_API migration. The core does not yet provide home-range navigation, collision avoidance, or habitat-aware locomotion. The Pages exhibit has a separate browser-only behavior layer: seeded persistent wander legs, per-rabbit home-range anchors, gentle return steering, local separation, and boundary steering. These implementations are not yet unified by an authoritative simulation bridge; the browser separation pass is quadratic and only appropriate for the current small exhibit population. Neither implementation yet models forage patches, burrow choice, terrain costs, or social-group goals.

## Observer and presentation boundary

`SingularityBunnies.RendererAdapter` maps immutable rabbit observations to the five existing Renderer representations using Renderer Event Horizon selection. This changes the selected representation metadata only; it does not throttle or skip authoritative simulation work.

The intended future host pipeline is:

1. Capture authoritative Bunnies snapshots and statistics.
2. Apply Renderer observer/horizon policy through the separate adapter.
3. Construct a Renderer `RenderFrame` in the host integration.
4. Pass that frame through Visualize's existing Renderer-frame adapter and selected backend.

Do not move rabbit state into Renderer or Visualize. Do not make a rendered proxy authoritative. Do not add a Renderer or Visualize dependency to the core.

## Acceptance gates for the next domain slices

Each new subsystem should arrive with code, deterministic tests, documentation, and an explicit statement of what remains absent.

1. **Ecology inputs:** define habitat/resource state and ownership; specify conservation and regeneration rules before implementing foraging.
2. **Needs and behavior:** make need state explicit in scenario/configuration and snapshots; test transition boundaries and lifecycle effects.
3. **Reproduction and inheritance:** define the domain model before adding attributes; preserve deterministic parent selection, stable IDs, capacity, and birth accounting.
4. **Spatial foundation:** choose a bounded spatial structure from measured workloads; prove queries do not simply hide a full-population scan.
5. **Observer scheduling:** define coarse-step semantics for age, energy, mortality, reproduction, and movement; promotion must reconcile to the authoritative tick before interaction.
6. **Evidence:** compare observer-relative results with full-fidelity reference scenarios for invariant conservation and bounded state error; report machine/runtime/configuration with performance results.
7. **Exhibit bridge:** implement a separate .NET 10 host and generate a real Renderer frame from real snapshots before StoryBuilder's planned exhibit scenes are presented as interactive capability.

## Validation status

The push/PR validation workflow runs the .NET 10 core tests, Renderer adapter tests, Gestures adapter tests, and benchmark-harness build. A manually dispatched `build-and-test` workflow executes the 100, 1,000, 10,000, and 100,000 population ladder, then a separate live-rabbit integer FSM_API cohort benchmark at each size. The FSM_API benchmark creates a native `RabbitPopulation` with four processing groups, assigns one quarter of live rabbit handles to each group, services one group per host frame, and compares `processRate` -1 with `processRate` 4 after warmup. It records FSM callback counts, callbacks per frame, elapsed time, frame throughput, allocations, working set, and live handles. The current FSM_API runtime snapshots and scans its registered handle list during a group update, so fewer callbacks do not automatically imply proportionally lower CPU or allocation cost; the benchmark measures that implementation detail too. The combined console output is retained as a 90-day Actions artifact. To collect scale evidence, open Actions → `build-and-test` → Run workflow on `development`; inspect the `population-benchmark` job and download its `population-benchmark-<run-id>` artifact. The benchmark is intentionally opt-in so the 100,000-rabbit and 100,000-handle workloads do not run on every ordinary push. Until that manual run completes and its results are reviewed, no measured throughput or population-capacity claim is made. The Pages workflow is separate; a successful deploy job proves artifact publication, not browser-runtime behavior or visitor-control verification.
