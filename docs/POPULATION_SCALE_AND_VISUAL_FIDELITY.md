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
