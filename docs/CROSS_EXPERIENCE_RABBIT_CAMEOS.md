# Cross-Experience Rabbit Cameos

**Status:** proposed consumer/host contract. This document does not claim a live cross-Experience cameo, a shared visitor profile, or a canonical portable MicroBundle closure.

## The idea

After a visitor has genuinely discovered SingularityBunnies, other Workshop Experiences may occasionally reveal rabbits as part of their own world. The cameo is a living simulation actor, not a static prop, repeated animation, or mandatory mascot.

The first proposed consumer is Singularity Stadium: a small number of rabbits may appear along safe perimeter/stand edges, freeze and listen, then flee from nearby player/ball activity. Soccer players and spectators can remain indifferent. The rabbits are not soccer agents and do not alter the match.

## Authority boundaries

- **SingularityBunnies:** rabbit identity, life/behaviour, population state, attention, selected motion procedure, and any reusable cameo actor capability.
- **StoryBuilder:** authored narrative continuity and the provenance-backed visitor discovery fact. A bare URL load is not proof of a meaningful visit or discovery.
- **Repository / FSM_COS:** the Experience's canonical portable manifest and immutable artifact publication live in the Repository path; FSM_COS resolves the exact portable closure and composes it. The destination manifest declares the optional Bunnies capability/root. Bunnies must not create a second Experience manifest or catalogue.
- **Host (AnyApp/WebApp/MyVR/ServerApp/ConsoleApp as applicable):** manifest resolution, trust, permissions, visitor session, the discovery fact's verified availability, accessibility preferences, lifecycle, and content loading.
- **Destination Experience / Singularity City:** local placement, safe spawn points, coordinate frame, access zones, local scene revision, and whether cameos are enabled.
- **FSM_API:** rabbit behaviour/lifecycle state. Gestures supplies reusable selected movement procedures. Physics owns physical contact, collision, and achieved movement. Renderer/Visualize own representation and manifestation.

The visitor discovery signal should cross the host boundary as an eligibility/provenance assertion, not as a visitor identity or a copy of StoryBuilder history. Bunnies should not collect a global user profile or independently infer which visitor has visited another site.

## Intended lifecycle

1. StoryBuilder/host records an actual discovery event with provenance and the visitor-continuity scope.
2. The destination's published portable Experience manifest opts into the rabbit cameo capability; Repository provides the immutable artifact identity and FSM_COS resolves the exact closure. No opt-in means no cameo.
3. The host validates the discovery fact, destination capability closure, permissions, accessibility settings, and runtime availability.
4. The destination supplies safe, revisioned placement points in an explicit coordinate frame. Bunnies never chooses arbitrary world coordinates or teleports into the pitch.
5. Bunnies creates or resumes a small bounded set of independently identified rabbit actors. Their FSM_API attention/behaviour state and procedure phase remain continuous across visibility/fidelity changes.
6. Local observations may trigger freeze, scan, hide, flee, or cautious return. The match and crowd do not have to react.
7. The host can suppress cameos, request reduced motion, or dispose the optional actors without affecting the destination's primary simulation.

## Appearance character

The appearance policy should support both quiet discoveries and occasional conspicuous moments without synchronized timing:

- **Subtle:** one rabbit briefly visible at the edge of attention, grazing or crossing a quiet area.
- **Noticeable:** a small group independently moving through a safe route.
- **Conspicuous:** a rare but still plausible flight event, with each rabbit making its own decision from its own observations.

The schedule/selection must be deterministic from stable scenario/actor identity and bounded host input, not a global random draw or a shared frame pulse. No teleporting, no lockstep panic, no forced player/crowd reaction, and no resetting a rabbit's current procedure when the observer moves away and returns.

## Important implementation gaps

The current native Bunnies model is a two-dimensional finite-coordinate population with integer-backed FSM_API handles for the existing wandering/resting states. It is not yet a full 3D articulated rabbit simulation with independently running perception, attention, locomotion, and body-part hierarchies. The current native Gestures adapter consumes rabbit listening/hop/dig procedures, but the browser exhibit is not yet driven by that adapter.

Before a live stadium cameo can be claimed, the owners must prove:
- a 3D scene/coordinate-space adapter from destination placement to Bunnies actor state;
- independent FSM_API perception/attention/flight transitions;
- Gestures quadruped rig mapping and per-point motion continuity;
- Physics-backed safe placement, collision, and achieved movement;
- Renderer/Visualize scene submission and observer-fidelity continuity;
- visitor discovery provenance and manifest-declared opt-in through the canonical Experiences/host path.

The exact Bunnies MicroBundle closure is not yet verified in the host-composition audit. Therefore this proposal intentionally does not invent a bundle ID, ExperienceManifest field, StoryBuilder record ID, or cross-repository schema. Define the machine-readable offer only after Experiences and the relevant host confirm the real capability and artifact identities.

## Coordination

- [Bunnies #7 — recurring visitor-discovered cameos](https://github.com/TrentBest/SingularityBunnies/issues/7)
- [Bunnies #3 — observer-reactive rabbit behaviour](https://github.com/TrentBest/SingularityBunnies/issues/3)
- [StoryBuilder #21 — shared visitor journey and continuity](https://github.com/TrentBest/StoryBuilder/issues/21)
- [Singularity City #11 — Singularity Stadium destination](https://github.com/TrentBest/TheSingularityWorkshop.SingularityCity/issues/11)
- [AnyApp #72 — Proven Experiences catalogue and native launch](https://github.com/TrentBest/AnyApp/issues/72)

No new renderer, host runtime, or manifest authority is introduced here.
