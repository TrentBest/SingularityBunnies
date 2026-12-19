# Living Warren: Underground Ecology, Social Behavior, and Whole-Rabbit Simulation

**Status:** architecture and research roadmap. This document describes intended domain behavior; it does not claim these systems are implemented.

## Purpose

SingularityBunnies is intended to model a living rabbit ecosystem, not merely animate a crowd of surface agents. The habitat includes surface vegetation, soil and weather, a connected underground warren, social relationships, individual behavior, and internal physiology.

The native .NET 10 simulation remains authoritative. Presentation and observer tools reveal that state; they do not create or modify it.

## Ownership and authority

| Concern | Owner |
|---|---|
| Rabbit identity, biological state, needs, feeding, social behavior, population and deterministic time | SingularityBunnies |
| Behavioral state machines and independently evolving body-part behavior | FSM_API |
| Reusable underground topology, chambers, passages, substrate, provenance and environmental hazards | FSM_Dungeon |
| Reusable quadruped articulation and movement procedures | Gestures |
| Semantic visitor movement/look/interaction boundary | FSM_UserIO |
| Observer-relative representation, Event Horizon and detail/focus policy | Renderer |
| Scene composition, visual resources, subject previews and backend manifestation | Visualize |
| Cinematic, voice, authored scenes, field guide and visitor journey | StoryBuilder |

FSM_Dungeon's own architecture separates underground environment from inhabitant ontology/behavior (SURPS). The Bunnies consumer must respect that boundary: rabbit-specific behavioral authority remains FSM_API within SingularityBunnies; FSM_Dungeon supplies reusable underground world structure and environment. Do not create a project-reference cycle.

## The burrow is a living place

Represent a warren as a connected spatial network, not a list of rooms:
- Surface entrances and concealed exits.
- Sloping tunnel segments, junctions, constrictions, dead ends and connections.
- Chambers with evidenced roles such as nesting, resting, nursery, refuge and junction.
- Soil/substrate composition, compaction, moisture, drainage, depth, water-table relationship and structural stability.
- Excavation, spoil displacement, maintenance, erosion, blockage, flooding, collapse risk and abandonment.
- Stable identities and provenance for every region, passage, chamber and change.

Rabbit-specific behavior can include site assessment, digging, tunnel extension, chamber shaping, route learning, entrance preference, occupancy, access conflict, retreat, nesting and refuge selection. Do not assume every rabbit excavates independently or that all warrens share one ideal geometry.

The environment must constrain the network. Soil and water conditions influence excavation cost, drainage and stability; rainfall changes moisture; vegetation and disturbance influence surface use and refuge decisions.

## Underground rabbit life

Rabbits do not become inert when hidden. Underground behavior may include:
- Navigating known and newly explored routes.
- Listening, sniffing, orienting ears/head, pausing and responding to disturbance.
- Resting, grooming, social contact, nursing and quiet periods.
- Choosing chambers based on temperature/moisture, social access, familiarity, occupancy and risk.
- Moving between surface forage and underground shelter, including group-level alarm/refuge responses.

An observer's distance or visibility must never determine whether a rabbit exists or whether its behavioral state is reset. Event Horizon may change representation and permitted update scheduling only under explicit, correct time semantics.

## X-ray and subsurface observation

The X-ray instrument is an observer-facing visualization of the same authoritative world snapshot:
- Natural opaque-ground view.
- Adjustable ground translucency.
- Sectional cutaway and depth slicing.
- Soil strata, tunnels, chambers, entrances and actual rabbit positions.
- Occupancy, chamber role, moisture, temperature/activity fields and construction provenance where modeled.
- Selection and inspection of a chamber, passage or rabbit.

Thermal-style color is an explanatory overlay derived from modeled data and declared assumptions. It must not imply a real infrared camera or claim body-temperature accuracy where none exists.

Switching observation modes must not pause, reset, accelerate, teleport or otherwise perturb simulation state.

## Social and emergent behavior

Avoid one scripted group animation. Model individual decisions and relationships, then evaluate group-level outcomes.

Candidate individual processes include recognition/familiarity, approach/avoidance, following, grooming, resting proximity, social displacement, alarm response, foot-thumping, refuge seeking, maternal care and juvenile learning.

Play can be decomposed into invitations, approach, chase, evasive leap/binky, role reversal, disengagement, interruption and re-engagement. Each participant should evaluate its own state, motivation, energy, age, familiarity and context. The simulation should allow an interaction to fail, end early, change roles or be interrupted. Do not force synchronized choreography.

Use repeatable scenarios and measurable outcomes: interaction frequency/duration, approach latency, role changes, interruption causes, group cohesion, refuge propagation and variation between individuals. Validate species-specific claims before treating them as natural-history facts.

## Feeding and plant ecology

Plants are resources with their own identity and lifecycle, not decorative props:
- Species and edible-part identity.
- Growth, seasonality, flowering, seed development, dispersal and regrowth.
- Grazing preference, neophobia, approach, sniffing, cropping, chewing, swallowing and satiety.
- Competition, depletion, regeneration and spatially distributed forage.

A dandelion seed head is a collection of seeds with state: wind may disperse them; feeding removes available material. The disappearing seed head and chewing rabbit should be consequences of the same simulation event.

## Whole-animal physiology and digestion

The model should eventually represent enough digestive physiology to make feeding consequential:
1. Intake and food-particle composition.
2. Stomach and small-intestine processing/absorption.
3. Hindgut sorting of coarse indigestible fiber versus finer fermentable material.
4. Caecal microbial fermentation and nutrient production.
5. Water/nutrient absorption and energy accounting.
6. Hard fecal pellet production.
7. Caecotroph production and re-ingestion during appropriate quiet/resting periods.

Caecotrophy is a normal rabbit nutrient-recycling behavior, not generic waste consumption. Keep the physiological model distinct from rendered anatomy: hidden internal state can be detailed without drawing organs in every rabbit.

Document the level of abstraction, assumptions, sources and validation gaps. This is an ecological simulation, not a validated veterinary diagnostic or clinical physiology model. Avoid disease and mortality mechanics beyond established population rules until their scientific and ethical scope is explicitly defined.

## FSM_API hierarchy

FSM_API is the state authority for rabbit behavior. Use cooperating definitions and independently owned handles/contexts where independent state is justified. Candidate behavioral domains include:

**Implemented baseline on `development`:** each live rabbit now owns one integer-backed FSM_API handle for the Wandering/Resting behavior process. Stable rabbit IDs assign handles to reusable processing-group definitions; the host advances one group per tick, with configurable process rate. This removes the former array-backed resting-state authority. The complete hierarchy below remains roadmap work; do not present motivation, perception, social, burrow, or body-part FSMs as shipped.
- life-stage and development;
- motivation and needs;
- perception, attention and threat response;
- feeding and food handling;
- social relationships and play;
- locomotion, posture and refuge;
- burrow exploration, occupancy and digging;
- rest, grooming, nursing and parental care;
- physiology-linked behavioral responses.

Body-part state may include independent left/right ear behavior, head orientation, jaw/mouth chewing, spine, limbs/paws and tail. Do not create a handle merely because a mesh part exists: define the independent state, inputs, outputs, and reason it must evolve separately. Share rabbit-level context without collapsing the identity of each independently behaving part.

Benchmark handle/context cost and transition/update behavior against actual FSM_API versions and APIs. Do not silently replace FSM_API with compact enum state tables. GPU acceleration is a separate downstream concern; FSM_API state remains authoritative.

## Rendering and exhibit

The opening should explain why this field station exists before asking the visitor to enter:
- A cinematic meadow reveal and a rabbit feeding.
- A dandelion seed head visibly depleted by feeding, followed by natural chewing and alert behavior.
- A camera move revealing the ground and the warren below.
- Clear choices: **Enter the Habitat** or **Explore the Field Guide**.

The field guide should include inspectable rabbit, plant, warren, anatomy, physiology and behavior cards. A live subject preview rotates the subject around its own declared pivot independently of the camera. Cards must distinguish implemented facts from roadmap concepts.

Renderer's Event Horizon/focus policy should reserve detail for the observer's attention: fur, whiskers, eyes, ears, mouth, paws, plant structures, soil and tunnel materials. Visualize should compose progressively richer detail while retaining a deterministic CPU reference and measured GPU parity. SVG, diagrams and screenshots are excellent evidence and explanatory assets, but they are not substitutes for a functioning interactive 3D experience.

Production rendering must use Workshop technology, not a new Three.js/Unity shortcut.

## Research notes

The initial research set supports these modeling directions:
- European rabbit activity, social groups/hierarchies, freezing/sneaking/sprinting, foot-thump alarms and shared warrens: Agriculture Victoria's [European rabbit profile](https://agriculture.vic.gov.au/biosecurity/pest-animals/established-pest-animal-species/european-rabbit).
- Warren tunnels/dens/bolt holes, soil and water-table influence, forage and social structure: the [Mammal Society European rabbit profile](https://mammal.org.uk/british-mammals/european-rabbit/).
- Soil composition affects tunnel dimensions; field measurements identified distinct tunnel types: [Burrow types of the European wild rabbit in southwestern Spain](https://www.tandfonline.com/doi/abs/10.1080/03949370.2010.534318).
- Rabbits exhibit social contact, grooming, chase/play, jumping and twisting; social interactions can include both affiliative and agonistic behavior: [Rabbit Behavior overview](https://www.sciencedirect.com/topics/veterinary-science-and-veterinary-medicine/rabbit-behavior) and [social housing behavior survey](https://pmc.ncbi.nlm.nih.gov/articles/PMC4307134/).
- Hindgut fermentation, caecal microbial fermentation, particle sorting and caecotrophy: [Rabbit Basic Science (NCBI/PMC)](https://pmc.ncbi.nlm.nih.gov/articles/PMC7158370/) and the [Merck Veterinary Manual rabbit nutrition reference](https://www.merckvetmanual.com/exotic-and-laboratory-animals/rabbits/nutrition-of-rabbits).

These references are starting points, not a complete species monograph. Add source notes and evidence levels to individual biological rules as they are implemented.

## Delivery sequence

1. Establish the FSM_Dungeon adapter: one warren, tunnel, chamber and rabbit enter/exit path; produce a stable snapshot.
2. Demonstrate X-ray/cutaway from the same snapshot without mutating simulation.
3. Expand the live Wandering/Resting FSM_API baseline into one rabbit composition with independent motivation, ears, locomotion, perception and burrow use.
4. Add a plant growth/feeding lifecycle with real depletion and regrowth.
5. Add two-rabbit social interaction and measurable play/alarm/avoidance scenarios.
6. Add small-group warren occupancy and environmental coupling.
7. Add digestive/caecotrophy physiology with explicit assumptions.
8. Scale the population and visual detail with deterministic tests, CPU reference output and measured GPU evidence.

Every milestone must have tests, docs aligned to actual behavior, and reproducible evidence. The roadmap is intentionally expansive; the implementation status must remain honest.
