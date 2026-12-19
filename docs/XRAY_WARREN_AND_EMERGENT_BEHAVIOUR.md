# X-ray Warren and Emergent Quadruped Behaviour

**Status:** owner-directed implementation contract. This document records the next implementation target; it does not claim the described underground ecology, articulated FSM hierarchy, X-ray renderer, or expanded scale has shipped.

## Experience promise

The visitor can stand in the meadow, toggle **Warren X-ray**, and see two things at once:

1. The actual underground world: entrances, connected tunnels, chambers, depth/strata, occupancy, and rabbits moving through it.
2. The same surface rabbits rendered with a playful skeletal overlay, so their articulated bodies are visible through their fur.

This should feel like a magical field-station instrument, not a second population or a decorative heatmap. The skeleton belongs to the same stable rabbit identity and current pose. The view is read-only: toggling X-ray, cutaway, skeleton, or heatmap layers never changes simulation time, behavior, position, reproduction, or FSM state.

## Authority and composition

- **SingularityBunnies:** rabbit identity, needs, decisions, reproduction, social behavior, burrow intent, and authoritative population snapshots.
- **FSM_API:** authoritative live behavioral state for each independently meaningful rabbit/body-part process. The legacy array-driven wander/rest path must be migrated, not cosmetically decorated.
- **FSM_Dungeon:** reusable warren topology, tunnel/chamber identity, substrate/environment, excavation provenance, occupancy and underground spatial facts. No rabbit-specific behavior and no dependency back on Bunnies.
- **Gestures:** reusable quadruped procedures and deterministic articulated motion requests. Bunnies chooses the procedure through its behavior authority. Gesture output is not proof of physical success.
- **Physics:** contact, collision, soil interaction, constraints, and achieved physical state where integrated.
- **Renderer:** observer-relative representation/detail selection and identity continuity.
- **Visualize:** layer composition, skeletal/heatmap/cutaway manifestation, and backend execution.
- **StoryBuilder:** field-station framing, visitor instructions, cinematic reveal, and field-guide continuity.
- **Host:** input/device mapping, clock, camera/player, capability invocation, and lifecycle.

No provider should copy another provider's implementation or create a reference cycle.

## Warren domain slice

The first real consumer path should support:
- Stable warren, entrance, tunnel, junction, chamber, and occupancy identities.
- A rabbit's current underground location separately from its remembered/known routes.
- Digging intent and Gesture procedure → validated excavation/contact → persistent Dungeon topology update.
- Enter, traverse, emerge, retreat, rest, and choose a chamber.
- A stable snapshot that can be consumed by Renderer/Visualize without exposing hidden state beyond the observer contract.
- Environmental conditions and excavation provenance from Dungeon; rabbit motivations and decisions remain in Bunnies.

A digging animation alone is not a burrow. Tunnel geometry must persist as domain state, and soil displacement/structural outcomes must be accounted for by the appropriate environment/Physics authority.

## X-ray layers

The visitor-facing control should expose independently switchable layers:

- **Natural ground:** ordinary surface presentation.
- **Translucent ground:** surface terrain fades while retaining recognizable terrain cues.
- **Cutaway / depth slice:** section through soil and warren at a selectable depth.
- **Skeletons:** articulated skeletal silhouettes for surface and underground rabbits, registered to stable rabbit/part identities and the same pose timeline.
- **Warren structure:** tunnels, chambers, entrances, and occupancy.
- **Data heatmap:** only modeled fields such as occupancy, activity, moisture, or temperature when actually represented. Label units and assumptions. Do not imply measured infrared/body temperature without modeled evidence.

Surface rabbit skeletons should be visible when X-ray is enabled even if the visitor is not looking underground. The effect is a signature feature, not an optional hidden debug mode. Keep bones readable but avoid presenting the overlay as anatomically validated where the rig is illustrative. Distinguish Gesture-requested pose from Physics-achieved pose.

## Eliminate synchronized population behavior

The current native core has a shared-looking energy/rest cadence. A visually convincing population must not make large batches pause and resume together.

Required direction:
- Give each rabbit independent FSM_API state/context and deterministic identity-derived phase/decision variation.
- Use per-rabbit needs, thresholds, energy, age, social context, local stimuli, and resource opportunities; avoid one global timer or shared group transition.
- Use Gestures for procedure phases and transitions: settle, sniff, listen, graze/chew, groom, hop/land, play/binky, flee, dig, enter/exit.
- Keep left/right ears independently responsive; add richer articulation only where separate state and inputs justify it.
- Allow behavior to interrupt, fail, settle early, or transition naturally. Never add per-frame random jitter as a substitute for decisions.
- Preserve deterministic replay for the same seed, scenario, observations, and tick sequence.

Measure the result. Add telemetry/tests for inter-rabbit phase correlation, simultaneous pause/resume burst sizes, activity-state distributions, transition rates, and deterministic replay. A lower correlation is not automatically better if it breaks plausible social behavior; validate both independent and genuinely coordinated responses.

## Scale and habitat experiments

The existing 100,000-rabbit benchmark is a checkpoint, not a ceiling. Increase population and habitat dimensions independently, in controlled runs:
- Sweep population counts beyond 100,000 when memory and runtime permit.
- Sweep habitat width/depth and area separately from population.
- Keep recurring reproduction enabled in population-growth scenarios.
- Record births attempted, admitted, and rejected, plus deaths and resource/habitat constraints. Do not silently disable reproduction or report a fixed-capacity ceiling as biological equilibrium.
- Measure throughput, p50/p95/p99 tick latency, allocations, working set, GC, active FSM_API handles/contexts, transitions, and observer-tier fidelity.
- Report the exact hardware, runtime, scenario, tick count, and observation settings. Do not claim a maximum until a run has reached a documented resource or correctness boundary.

Do not jump directly to an enormous unbounded run. Use a staged ladder with a safety stop based on memory, latency, and correctness, then expand the next run from observed headroom.

## Acceptance gates

1. **FSM_Dungeon seam:** one real warren topology, stable identities, occupancy and route snapshot; deterministic tests.
2. **FSM_API + Gestures:** one rabbit with live behavior handles and independent ears, plus at least listen/hop/dig procedures; deterministic replay and rig mapping tests.
3. **Population variation:** remove shared pause/resume cadence; demonstrate measured phase diversity and preserve deterministic social coordination.
4. **X-ray composition:** surface skeletons + underground occupants + tunnels from the same authoritative snapshot; layer toggles are read-only.
5. **Scale report:** expanded population/habitat sweep with recurring reproduction, resource/memory/latency evidence, and honest limiting factors.
6. **Exhibit:** StoryBuilder-authored field-station reveal and clear control legend; no production Three.js path or duplicate browser simulation.
7. **Documentation:** update README/domain map and each provider handoff from actual implementation and test evidence.

## Coordination

- Bunnies #5: consumer integration and emergent population behavior.
- FSM_Dungeon #13: reusable warren topology and environmental snapshot.
- Gestures #45: quadruped procedures, articulation, variation and continuity.
- Visualize #64: skeleton overlay, underground cutaway, and data-layer composition.
- StoryBuilder #58: cinematic reveal and visitor journey.

The visitor should be able to say: "I can see the rabbits living above and below the ground—and I can tell that each one is doing its own thing."
