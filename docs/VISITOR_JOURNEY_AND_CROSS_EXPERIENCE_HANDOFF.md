# Living Field Station → Singularity Games Shop visitor journey

**Status:** cross-repository experience contract and coordination plan. The current Bunnies browser exhibit is still a temporary standalone JavaScript/Three.js page. This document does not claim the shop facade, mobile UserIO bridge, live Hermit session, or Workshop-native 3D renderer is implemented.

## Visitor journey and ownership

The Bunnies experience remains the visitor's current location until they explicitly choose to cross the shop threshold.

1. **Explore the living field station.** SingularityBunnies owns the simulation and authoritative rabbit observations. StoryBuilder owns the opening, field-station narrative, guide, and scene sequencing.
2. **Discover the SURPS Shop building.** Bunnies presents the building's exterior facade as a diegetic landmark. The building is a destination marker and portal threshold, not a second shop implementation.
3. **Approach and inspect the threshold.** The visitor receives a clear, accessible prompt: "Enter the Singularity Games Shop". The prompt identifies the destination and makes the site boundary explicit.
4. **Confirm the departure.** Before navigation, display: "You are leaving the Singularity Bunnies experience and opening the Singularity Universal Roleplaying System (SURPS) Pages experience." Provide **Stay in the Field Station** and **Leave for the SURPS Shop** actions. Do not navigate on proximity alone.
5. **Open the SURPS Pages destination.** The confirmed action opens the canonical SURPS Pages root in the current tab (or a user-initiated new tab if that is the agreed host convention). Do not iframe or scrape the other Pages site, pretend the two pages share one runtime, or imply simulation/session continuity across the boundary.
6. **Welcome the visitor in SURPS.** SURPS and StoryBuilder own the shop arrival and its continuing first-person journey.

Destination: https://trentbest.github.io/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/

The Bunnies building facade may visually match the SURPS shop identity, but its geometry is a Bunnies/Renderer scene projection. The canonical shop interior, books, catalogue, tabletop, and shop interactions remain owned by SURPS. StoryBuilder coordinates continuity and makes the handoff feel intentional.

## Environment scale and reproduction

- Double the Bunnies habitat's **linear width and depth** relative to the current field-station footprint; this yields four times the land area. Apply the same scale consistently to the native bounded habitat and its visitor-facing representation.
- Increase the initial founder count from 12 to 24 and the configured demonstration capacity from 256 to 512.
- Reproduction remains enabled and recurring while domain conditions permit. There is no arbitrary "stop reproducing" switch at 24 or 512: 24 is the initial founder count and 512 is a capacity/benchmark tier, not a permanent ecological ceiling. The scenario must distinguish births attempted, births accepted, and births rejected due to capacity. Population growth remains subject to energy, age, reproduction cadence, mortality, available habitat/resources, and configured runtime limits.
- Keep reproduction deterministic under a fixed seed and scenario. Record births, deaths, population trajectory, density, and resource pressure. Do not promise unbounded growth inside a finite world or imply that capacity rejection is biological infertility.
- The native core currently has no bounded rectangular habitat/resource ecology. Do not claim this scale-up is complete by changing only the browser ground mesh or exhibit constants.

## Mobile and semantic interaction

FSM_UserIO owns the semantic interaction contract; the page/host owns device adapters and authoritative player/camera state.

- Keyboard and mouse remain supported.
- Touch movement maps to the same semantic movement intent as keyboard movement. Use a comfortable on-screen virtual stick or directional pad with dead zone, normalized diagonals, and clear pressed/active feedback.
- Touch look is a separate semantic look channel, normally a right-side drag region. Do not combine look and move into one opaque payload.
- Provide explicit inspect/interact and accessible non-gesture controls. Keep buttons large enough for touch, avoid placing critical controls under browser chrome/notches, and support portrait and landscape layouts.
- Release held movement on touchend, touchcancel, pointercancel, blur, visibility loss, page navigation, and adapter disposal. Never leave a stuck input active.
- The host owns collision, movement, camera state, coordinate frame, units, frame-delta caps, and source authorization. The rabbit simulation receives an explicit observer snapshot from the host.
- The static Pages client must not claim to execute the .NET FSM_UserIO assembly unless a real supported .NET/browser host bridge is built and verified.

Use the existing FSM_UserIO development consumer sample and issue #15 as the semantic contract reference. Do not add browser polling, camera control, or device-specific dependencies to FSM_UserIO's platform-neutral core.

## Hermit summon control

The visitor-facing control should be labelled **Summon Hermit** and should be available from the field-station HUD and accessible interaction surface.

Clicking it is an explicit visitor request to open a Hermit companion session. It is not a simulation command and must not directly mutate rabbits.

The eventual host flow is:

1. The host establishes a bounded visitor session and obtains a current, revisioned Bunnies observation.
2. The host invokes the registered Hermit capability through the approved host integration.
3. Hermit appears as an embodied companion only when its presence is grounded in the same host world frame and an actual host result.
4. Hermit receives only bounded, audience-safe observations and narrates observed facts separately from interpretation.
5. Visitor dialogue and goals are typed, rate-limited, cancellable, and isolated per session.
6. Any consequential action remains a proposal until the host authorizes a Bunnies-owned capability; outcomes are reported only after a newer authoritative observation verifies them.

No model API key, connector credential, private host endpoint, or privileged capability may ship in the Pages JavaScript. If no live Hermit host is available, the control must honestly report "Hermit is not connected in this experience yet" rather than fabricate a conversation or animate an unconnected proxy.

Hermit owns task interpretation, bounded planning, dialogue, and observation interpretation. Bunnies owns rabbit truth. StoryBuilder owns canonical narrative. The host owns session identity, authorization, budgets, execution, cancellation, and evidence. Renderer/Visualize own presentation.

## Workshop-native presentation

The final path remains:

`Bunnies domain snapshots → Renderer observer/representation decisions → Visualize scene/output manifestation → Workshop host`

The current Three.js import in `site/index.html` is temporary and unaccepted. Do not deepen it, extend it as the production environment, or introduce another external renderer. The SURPS shop's current WebGPU preview is also an experimental destination, not proof that Bunnies can share its renderer or runtime. Cross-repository Pages navigation is a destination handoff, not runtime composition.

## Coordination and acceptance

- **Bunnies #2/#3:** native bounded habitat, population/reproduction, visitor navigation, and browser-host migration.
- **Bunnies #4 / Hermit #15:** live Hermit participant, observation and host-authorized session.
- **FSM_UserIO #15:** keyboard/mouse/touch semantic movement/look consumer proof.
- **SURPS #18:** canonical shop destination and arrival experience.
- **StoryBuilder #58:** field-station opening, facade discovery, explicit departure beat, and SURPS arrival continuity.

Acceptance requires:
- Native and exhibit habitat dimensions documented and tested at exactly 2× width and 2× depth.
- Initial 24 founders and 512 configured capacity; recurring reproduction remains enabled and deterministic, with capacity rejection measured rather than silently suppressing births.
- Mobile touch movement/look, cancellation, accessibility controls, and desktop parity tested.
- The shop threshold gives an explicit leave/continue confirmation and opens the canonical SURPS Pages root only after confirmation.
- A real Hermit host session is invoked only by the button and is bounded, isolated, cancellable, and grounded in a revisioned native Bunnies observation; until that exists, the unavailable state is honest.
- Workshop-native Renderer/Visualize presentation is demonstrated independently of browser prototype or static screenshots.
- README, exhibit, domain, and cross-repository contracts distinguish implemented, tested, planned, and unavailable behavior.

All implementation stays on `development`. Preserve exactly `development` and `master`; do not deploy Pages, publish packages, promote master, or create feature branches without explicit authorization.
