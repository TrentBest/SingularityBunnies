# Living Field Station exhibit

**Latest native browser-frame validation (2026-12-20, Bunnies development head a7f0b003):** The native .NET 10 population snapshot → Renderer-selected RenderFrame → Visualize resource catalog is exported as a versioned visualize.browser-submission.v1 envelope. The Pages workflow stages Visualize's own browser decoder, ordered multi-command WebGPU backend, and host into a separate native-visualize proof surface; Playwright loads the generated Bunnies envelope, submits its ordered draws, captures browser canvas pixels, and retains machine-readable evidence. Visualize's decoder accepts all five Renderer representation levels (Interactive, Near, Distant, Aggregate, Semantic). All gates passed: [build-and-test #334](https://github.com/TrentBest/SingularityBunnies/actions/runs/50578069972), [native Renderer → Visualize proof #204](https://github.com/TrentBest/SingularityBunnies/actions/runs/50578070024), and [Pages deployment #242](https://github.com/TrentBest/SingularityBunnies/actions/runs/50578069991), including published host/submission verification. This is an initial browser WebGPU consumer proof, not a migration of the root field station.

**Scope boundary:** the browser proof currently renders the native frame's flat XY rabbit diagnostic silhouettes with a perspective observer and one non-instanced draw per rabbit. Visualize's browser backend already supports indexed instanced draws and revision-cached instance-buffer uploads; the Bunnies producer currently emits one draw command per rabbit with instanceCount=1 to preserve command-level entity identity. The next scaling seam is compatible-command batching with a stable per-instance identity/representation mapping and separate material/fidelity buckets—not adding instancing to the backend. CI uses SwiftShader/software WebGPU and does not establish physical-GPU performance. It does not yet provide articulated 3D rabbits, a multi-layer meadow/warren habitat, live native streaming, FSM_UserIO-driven visitor input, host-owned FPS locomotion/collision, or the final AnyApp/WebApp/MyVR host composition. The public root exhibit still contains its legacy Three.js scene and separate JavaScript simulation; do not claim its removal until the Workshop-native path is integrated and verified.

**Physics lighting integration (2026-12-19):** Bunnies is coordinating the source-backed lighting boundary with [Physics issue #80](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/80) and the fair two-engine comparison in [Bunnies issue #9](https://github.com/TrentBest/SingularityBunnies/issues/9). The intended flow is Physics-owned, provenance-bearing optical/radiative observations → host-owned scene/source placement and observer state → Renderer relevance/detail selection with provenance → Visualize lighting/shadow execution. Physics does not become a renderer; Visualize does not invent physical inputs. Unknown material optical properties remain unknown. Artistic exposure/fill/color controls are separately labelled presentation inputs. The first proposed fixture is one declared source and a small set of surfaces with explicit optical-property facts; visible-light appearance remains distinct from the existing narrow parallel-surface thermal-radiation exchange model. This is a coordination contract, not yet an implemented scene-lighting solver or a claim of physically based rendering.

**Published proof surfaces:** [Native Population Proof](https://trentbest.github.io/SingularityBunnies/native-proof.html), [Visualize WebGPU host](https://trentbest.github.io/SingularityBunnies/native-visualize/visualizer-frame.html), and [generated browser submission](https://trentbest.github.io/SingularityBunnies/native-visualize/submission.json). The WebGPU host requires selecting the downloaded submission JSON before rendering.

**Latest development validation (2026-12-19):** Browser census controls and their Chromium regression are present in development. `build-and-test` run [#268](https://github.com/TrentBest/SingularityBunnies/actions/runs/50548175915) passed the native core, Renderer adapter, Gestures adapter, and benchmark-harness build. The Pages workflow [#176](https://github.com/TrentBest/SingularityBunnies/actions/runs/50548175903) and Visualize proof [#138](https://github.com/TrentBest/SingularityBunnies/actions/runs/50548175967) were cancelled before their gates completed. Therefore the new browser regression has not yet run and no new public Pages deployment is claimed. The latest source also includes the shared host-composition boundary at [HOST_COMPOSITION_BOUNDARY.md](HOST_COMPOSITION_BOUNDARY.md); it maps canonical Experiences ownership and the AnyApp, WebApp, MyVR, ServerApp, and optional ConsoleApp boundaries without adding a Bunnies-owned manifest loader.

**Status (2026-12-19):** The `development` Pages workflow now passes its pre-publication Playwright/Chromium gate and its post-deployment HTTP smoke test on commit `aa3a0e95cf8721eb45772df1d8a8afeb13be0b62` (run [50434907988](https://github.com/TrentBest/SingularityBunnies/actions/runs/50434907988)). The browser gate observed a WebGL canvas, varied pixels from the presented canvas screenshot, no uncaught page/console errors, initialized population HUD, and an advancing simulation tick. The .NET 10 core/Renderer-adapter validation also passed on that commit (run [50434908039](https://github.com/TrentBest/SingularityBunnies/actions/runs/50434908039)). This is meaningful browser-CI evidence, not verification on the user's physical browser/GPU/device and not a scale benchmark.

**SURPS Shop boundary and native observation proof (2026-12-19):** Bunnies `development` commit `8bcba77f73c44309717c1ba5f3790d842654a8d5` passes the full `build-and-test` workflow ([run 50451767552](https://github.com/TrentBest/SingularityBunnies/actions/runs/50451767552)), including the explicit external-destination consent regression, native simulation tests, Renderer adapter tests, and benchmark-harness build. The separate native Bunnies → Renderer → Visualize CPU/SVG proof also passes and uploads its artifacts ([run 50451767591](https://github.com/TrentBest/SingularityBunnies/actions/runs/50451767591)). The Pages workflow for that revision was skipped ([run 50451767582](https://github.com/TrentBest/SingularityBunnies/actions/runs/50451767582)); no public deployment occurred. These results validate the browser-side shop-boundary contract and native observation artifact path, not a shared cross-site runtime or Workshop-native browser renderer.

**Publication gate (2026-12-19):** The Pages workflow is configured to deploy on pushes to `development`; a manual `workflow_dispatch` still requires the boolean `deploy` input to be `true`. The owner has now explicitly requested frequent development-branch Pages updates. The latest exhibit commits (`8b793dd`, `195d013`, `62710b1`, and `c205eb9`) were created through the GitHub contents API, but no corresponding workflow run was returned for the latest commit during this session. Therefore the source is updated, but a new public deployment is **not yet verified**. Do not describe the public URL as updated until a deployment run succeeds and the post-deployment smoke check passes.

**Three.js is benchmark-only:** Three.js may exist only as an isolated comparison implementation used to measure equivalent workloads against Workshop Renderer → Visualize. It is not an approved production renderer, fallback, host dependency, or interoperation layer. The legacy root scene is migration debt; do not expand it. The final field station must use the Workshop stack, with Three.js removed from its production path after parity gates pass. See the benchmark protocol in [Population Scale and Visual Fidelity Strategy](POPULATION_SCALE_AND_VISUAL_FIDELITY.md).

**Important technology boundary:** the current browser exhibit still imports Three.js from jsDelivr and uses a separate JavaScript simulation/input loop. That is a temporary, explicitly unaccepted presentation path—not the production architecture. The user has directed that production use the Workshop's own technology, with no external rendering framework unless genuinely necessary. The intended path is native .NET 10 domain state → Renderer observer/Event Horizon decisions → Visualize image production → Workshop host, with visitor movement/look crossing FSM_UserIO semantic contracts and host-owned camera authority. The current `development` branches provide more usable infrastructure than their `master` branches: Renderer defines observer/representation/`RenderFrame` contracts; Visualize provides `Visualizer`, `IVisualizerBackend`, a deterministic CPU `SvgVisualizerBackend`, a Renderer-to-Visualize frame adapter, resource catalogs, and an optional Vulkan GPU adapter with software-Vulkan offscreen pixel proofs. Visualize's SVG output is an artifact backend, not an interactive 3D browser surface; its Vulkan proof is offscreen and does not establish a browser host. The browser-hosted path is now present as a first Visualize-owned frame-submission/WebGPU consumer (tracked in [Visualize issue #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62)); Bunnies exports and tests a native Renderer-selected frame through that contract. This does not yet constitute the full production habitat or host lifecycle. Preserve the evidence boundary: deterministic SVG artifact, offscreen Vulkan pixels, software-WebGPU browser pixels, physical-GPU performance, and live interactive host presentation are distinct maturity levels.

The browser exhibit's module boundary was repaired in commit `d196a97`; browser bootstrap state was restored in `bd3a676`; the Playwright gate now verifies the running browser scene before publication. The browser simulation remains separate from the native .NET core and does not execute the .NET assembly in WebAssembly. Its movement logic includes persistent wander legs, home-range return, short-range separation, and boundary steering, but neighbor separation is quadratic and only suitable for the small exhibit. Track remaining end-to-end migration work in [issue #2](https://github.com/TrentBest/SingularityBunnies/issues/2).

## Visitor experience

- First-person meadow with pointer-lock mouse look, WASD movement, sprint, and interaction.
- A field station census panel and live HUD, including the configured population ceiling and remaining slots.
- Individual rabbit inspection showing stable ID, age, energy, and current behavior.
- Procedural rabbit silhouettes, meadow, burrows, trees, field station, and perimeter.
- Simulation speed controls (1x, 4x, 12x) that change fixed simulation ticks per wall-clock second, not the domain rules.
- Explicit population stress controls in the census panel: add 100, 500, or 1,000 individually seeded rabbits per action, bounded by the 4,096 configured browser-exhibit ceiling. Each rabbit's initial heading, target, gait phase, and spawn location derive from the scenario seed, tick, and stable ID; visitor-added cohorts do not consume the reproduction RNG stream.

## Rabbit model — current visual slice

The temporary browser exhibit's procedural rabbit now gives each ear an independent pivot. The inner pinna is placed on the forward-facing side of the ear shell (the model's local forward direction is -Z), correcting the prior backward-facing inner surface. The silhouette also has separate forelimb and hindlimb assemblies; the simple exhibit gait moves each pair in coordinated phases, and ears have a small independent idle motion.

**Native Gestures progress (2026-12-19):** Gestures now publishes reusable `rabbit.listen`, five-phase `rabbit.hop`, and alternating forepaw `rabbit.dig` procedures. Its evaluator supports stable per-transform translation-amplitude fingerprints derived from each rabbit's identity seed. Bunnies now has a native .NET 10 consumer adapter pinned to the Gestures source, with deterministic replay, order-independence, and rig-mapping diagnostic tests. The current browser model is still not driven by that adapter; the exhibit's visible gait remains a separate JavaScript implementation until the native browser/host path is connected.

**Evidence boundary:** this is a browser-only geometric and presentation improvement. A separate rabbit-specific Gestures evaluator fixture now exists ([fixture documentation](https://github.com/TrentBest/TheSingularityWorkshop.Gestures/blob/development/docs/RABBIT_ARTICULATED_GESTURE_FIXTURE.md)); however, this browser model is not driven by that fixture and is not yet the native rabbit articulation model, an FSM_API ear/joint hierarchy, a physically solved gait, or an authoritative simulation behavior. Limb pose here remains a lightweight visual cycle; resting posture, weight transfer, foot contact, joint limits, and observer-driven listening/ear tracking remain future work. The native .NET snapshot still exposes locomotion heading and coarse wandering/resting state only.

## Exhibit scenario

The exhibit uses 36 founders, capacity 4,096 (displayed to visitors as 4.1k), seed `0xB01B1E`, reproduction interval 180 age ticks, maximum age `Number.MAX_SAFE_INTEGER` (age-based removal is effectively disabled for the exhibit), initial energy 1, energy drain 0.0005/tick, minimum reproduction energy 0.5, rest threshold 0.2, resume threshold 0.6, and recovery 0.002/tick. The former 100,000-tick lifespan combined with a fixed population ceiling could cause eventual extinction: once capacity filled, births were rejected while age deaths continued. The demonstration ceiling is now 4,096; this is a larger configured budget, not a measured browser rendering target. The exhibit no longer imposes that artificial age cutoff; energy mortality remains active. The interval is an exhibit-specific configured scenario; the native core's default reproduction interval remains disabled unless configured.

## Reproduction readiness telemetry

The field census exposes five live natural-reproduction readiness categories: eligible this tick, below the 50% energy threshold, resting/ineligible, waiting for the next 180-tick age interval, and blocked by the 4,096-resident population cap. The categories explain why a rabbit is not currently ready. Natural reproduction and the paced stress ramp now share the same 4,096-rabbit hard ceiling; the ramp is an alternate way to add a temporary cohort, not a second population budget. They are diagnostic snapshots: multiple rabbits can become eligible together even when fewer population slots remain, so the counters are not a promise that every simultaneous event will be accepted. The Chromium browser smoke test verifies that all counters and the explanatory text are present.

## Population stress controls and eagle restoration

The field station begins with **36 resident rabbits**. Each rabbit's procedural body is scaled to 48% of the previous exhibit size so its silhouette reads as a small animal beside the first-person visitor and occupies less of the meadow. Founder positions are distributed across a wider compact footprint.

The census has one deliberate three-state control:

1. **Run Stress Test** starts a paced population ramp. It adds deterministic cohorts of up to 64 rabbits at a time toward the configured 4,096 ceiling (shown in the UI as **4.1k**), avoiding a single synchronous allocation spike.
2. **Stop Stress Test** halts further cohort insertion while leaving the current population available for observation.
3. **Restore Initial Population** starts the eagle restoration sequence. A bounded flock of 64 reusable eagle actors swoops to excess rabbits in waves, attaches each captured rabbit to its eagle, and carries it out of the meadow. The sequence removes only non-founder rabbits; the original 36 residents remain.

The stress control is a browser-exhibit presentation experiment, not a native-host benchmark or a claim that 4,096 rendered rabbit hierarchies sustain a particular frame rate. Eagle removal is a visual restoration sequence and does not model predator/prey ecology or add eagles to the authoritative native simulation. The browser scene remains a temporary, separate Three.js presentation simulation.

## Simulation contract

The browser loop is a separate JavaScript implementation, not an execution of the native core. Its current tick sequence is: increment the exhibit tick; capture the population present at tick start; remove rabbits already at maximum age; increment each surviving rabbit's age; apply resting recovery or active energy drain; remove active rabbits whose energy reaches zero; update the rest/resume state; move rabbits that began the tick active (including those that cross into resting during that tick); stage eligible interval births; retain survivors; then append newborns after the starting-population pass. Newborns therefore do not age, move, reproduce, or consume energy on their birth tick. A rabbit that began resting and crosses the resume threshold remains stationary for that recovery tick. Newborns begin at the parent's post-movement position.

The browser's deterministic movement mixer is a compact JavaScript implementation and is not bit-identical to .NET's unsigned 64-bit-derived mixer or floating-point trigonometry. The browser also constrains movement to the meadow bounds; the native core currently advances rabbits on an unbounded 2D plane. These differences are deliberate presentation-scenario behavior, not a cross-runtime determinism proof.

## Deliberate boundaries

- The native .NET core remains the authoritative domain implementation.
- The browser exhibit source contains a separate JavaScript state loop; its `step()` implementation is now inside the module, but the browser has not yet been runtime-verified and it does not load or invoke `SingularityBunnies.Core.dll`.
- Habitat food/resource simulation, foraging, predators, genetics/inheritance, persistence, and observer-relative simulation scheduling are not implemented. Short-range personal-space steering exists only in the browser exhibit and now uses a per-tick 2D uniform-grid neighbor lookup (1.5-unit cells, 3×3 neighborhood) rather than scanning the full population for every rabbit. The browser exhibit and natural-reproduction ceiling are both 4,096; this is a configured demonstration ceiling, not a measured throughput or sustainable-ecology claim. Native core population updates still advance every live rabbit each tick.
- The Renderer adapter still classifies immutable snapshots; it does not reduce simulation cadence.
- StoryBuilder owns narrative composition. This repository owns the simulation rules and the browser exhibit implementation.
- A browser host may eventually run the same native .NET 10 core through WebAssembly, but this is not yet an established architecture. Visualize issue #62 owns the source-backed browser-host investigation; do not assume WebAssembly, WebGPU, or WebGL until the supported path is demonstrated.

## Controls

- Click **Enter the Field** to start.
- WASD / arrows to move; mouse to look; Shift to sprint.
- E to inspect a nearby rabbit or open the field station census.
- In the census panel, run the paced stress test, stop the ramp, then restore the original 36-rabbit warren with the eagle-squadron sequence.
- Escape releases pointer lock.
- 1x / 4x / 12x changes simulation speed.
## Publication verification

The Pages workflow runs for every push to `development` (and can also be started manually), rather than only when files under `site/**` change. It now also checks that the browser bootstrap declarations and founder initialization are present, and syntax-checks the module with Node before publication. This prevents a successful source update from leaving the published exhibit behind merely because the latest commit changed documentation or workflow configuration. After deployment, the workflow fetches the published page URL and checks for the SingularityBunnies field-station title, the Living Systems intro, and the Enter the Field control. This is a deployed-HTML smoke test: it proves the expected page was served, but it does not execute the JavaScript module, validate WebGL, confirm pointer-lock controls, or prove the simulation is behaving correctly in a real browser. Those remain explicit runtime acceptance checks.


## 2026-12-19 publication-gate correction

The first Pages run after the browser bootstrap repair did not deploy because the gate expected the whitespace-sensitive literal `let tick=0`, while the source used a grouped declaration. The gate was corrected to inspect declaration/initialization patterns and syntax-check the extracted module. A later Playwright/Chromium run on commit `aa3a0e95` passed: it captured the presented canvas screenshot, found varied pixels, reported no uncaught page/console errors, observed the initialized population HUD, and confirmed the simulation tick advanced. The same run deployed the Pages artifact and passed the post-deploy HTML smoke check. This closes the prior browser-CI startup/render gate for the current Three.js exhibit; it does not verify the user's physical GPU/browser, FSM_UserIO controls, native simulation integration, or Workshop-native browser hosting.


## Headless browser acceptance gate

The Pages workflow now installs Playwright/Chromium plus PNG decoding support in the CI runner and runs `tests/browser-smoke.cjs` against a local HTTP server before uploading the Pages artifact. The test records uncaught page errors and console errors, captures the actual WebGL canvas through the browser screenshot path, samples decoded screenshot pixels across the frame to reject a blank/flat canvas, and requires the population HUD and simulation tick to initialize and advance. It deliberately avoids reading the WebGL drawing buffer after presentation, which can be discarded when `preserveDrawingBuffer` is disabled. This is a CI browser-rendering check using software WebGL; it is stronger than module syntax or deployed-HTML checks, but it is not a substitute for checking the experience on the user's actual browser/GPU/device. It does not establish native .NET simulation integration or large-population performance.


## Workshop-native production migration gate

The successful browser CI run is a temporary exhibit acceptance result only. It must not be used to justify keeping Three.js as a production dependency. Before the Workshop-native replacement is accepted:

1. Consume the real Visualize `development` API and Renderer adapter; first emit a reproducible CPU/SVG habitat artifact from native Bunnies snapshots as a composition/provenance proof.
2. Build the Bunnies host adapter that converts immutable native snapshots into actual Renderer observer-relative representations and `RenderFrame` commands, preserving stable rabbit IDs and source tick/revision.
3. Coordinate with Visualize issue #62 to establish the browser-hosted interactive 3D manifestation path. Do not mislabel the static SVG backend or offscreen Vulkan pixel proof as a browser surface.
4. Route movement, look, cancellation/source loss, and inspection through FSM_UserIO semantic interaction; the host alone applies authorized camera/player transforms.
5. Keep the native .NET population authoritative. The browser must not maintain a second independent rabbit simulation in the production path.
6. Retain a browser/host smoke test that proves rendering, tick advancement, input, and live observation; keep population-scale benchmarks separate from rendered-instance counts.

Until all six gates pass, the existing Three.js-based field station is a verified temporary browser exhibit, not the Workshop-native production experience.

## Native snapshot → Renderer → Visualize CPU/SVG proof

The `visualize-proof` workflow is now an executable cross-repository consumer proof. On commit `745e74caa2dc260895ec427263d880d56319419d`, [Actions run 50436583370](https://github.com/TrentBest/SingularityBunnies/actions/runs/50436583370) passed and uploaded artifact `bunnies-renderer-visualize-proof-50436583370`.

The proof:
- advances the native .NET 10 `RabbitPopulation` and captures immutable snapshots;
- includes stable rabbit IDs, current world-plane positions, behavior, energy, and normalized `HeadingRadians`;
- selects per-rabbit representations with the Bunnies adapter and actual Renderer Event Horizons;
- creates source-provenanced Renderer draw commands with stable rabbit entity identities;
- adapts the actual `RenderFrame` through Visualize's `RendererFrameAdapter`;
- registers shared rabbit geometry and behavior-specific materials in `VisualizerResourceCatalog`;
- emits a deterministic top-down diagnostic field map with Visualize's `SvgVisualizerBackend`, plus a JSON provenance manifest.

**Evidence boundary:** this proves the native simulation → Renderer → Visualize CPU/SVG artifact path. The specimen is intentionally top-down and diagnostic; it is not the immersive 3D habitat, a GPU-backed surface, browser-hosted interactivity, or proof of high-population rendering throughput. SVG output, Vulkan offscreen pixel proof, browser-hosted 3D, and physical-GPU performance remain separate acceptance gates. The browser-hosted 3D gap is coordinated in [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62).

## SURPS Shop destination boundary

The habitat exhibit now contains a distinct SURPS Shop building in addition to the rabbit census station. Visitors approach the building and press **E** to request entry. This opens an explicit destination-boundary dialog:

> SURPS Shop is hosted on the Singularity Universal Roleplaying System's pages. Do you wish to leave this page?

Choosing to stay closes the dialog and leaves the visitor in the bunny habitat. Choosing to enter opens the shop doors and then navigates to the SURPS Pages destination in the same tab. This is an intentional cross-experience handoff: the visitor is told that they are leaving SingularityBunnies before navigation occurs. No silent redirect or automatic cross-site transition is used.

The SURPS destination owns its own exit behavior. Leaving the SURPS Shop leads into its Singularity City exterior; it does not return the visitor to the bunny habitat. The two sites are separate experiences with a deliberately visible boundary, not one continuous browser scene or shared runtime. The bunny building is an invitation/portal presentation only; it does not own SURPS catalogue, shop, campaign, or commerce state.

The current doorway interaction and navigation are browser-side exhibit behavior. They are not a trusted Workshop host session, shared identity, or StoryBuilder-authoritative runtime transition. StoryBuilder remains the narrative coordination owner for the cross-experience visitor journey.

## 2026-12-19 Workshop-native rendering directive

The Three.js browser scene described above is legacy migration debt, not an approved production renderer. The production Pages artifact must not import Three.js from a CDN, contain `THREE.*` calls, or interoperate with an external rendering framework. Do not add Three.js interop as a temporary bridge.

The target is the Workshop-owned path:

`native Bunnies snapshots → Bunnies host adapter → Renderer observer-relative selection / Event Horizon → Visualize WebGPU execution`

Visualize's existing [Starbase 01 WebGPU runner](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/tree/development/samples/Starbase01/WebGpuRunner) is the starting browser manifestation, not a Bunnies-owned renderer to copy. It already demonstrates deterministic 3D geometry, a perspective observer, host-supplied pose/projection/viewport, and bounded camera walkabout. It does not yet consume live Renderer-selected Bunnies frames or implement Physics collision, so those gaps must be closed in the owning repositories.

The native .NET simulation remains authoritative. The browser must not keep a second independent rabbit simulation in the production path. Renderer owns observer-relative representation and work selection; Visualize owns geometry/resource manifestation and GPU execution; the host owns camera/input/lifecycle and Physics integration; FSM_UserIO owns semantic input; StoryBuilder owns visitor narrative.

Migration acceptance is tracked in [Bunnies #8](https://github.com/TrentBest/SingularityBunnies/issues/8), coordinated with [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62), [Visualize #64](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/64), and [Renderer #43](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/43). No SVG or offscreen proof may be described as an interactive browser 3D surface. No GPU or performance parity claim is valid until actual browser output and equivalent workload are verified.


**Physics → Visualize consumer slice (2026-12-20):** The Bunnies Pages workflow now checks out the Physics `development` source, runs Physics' own `GraySurfaceAbsorptionRunRecordGenerator`, and carries the generated JSON into the native Visualize host with the exact checked-out Physics commit. The host displays incident gray irradiance, the condition-qualified absorptance interval, absorbed-power interval, model identity, and source revision. The browser smoke test checks the rendered values and the Pages deployment verifies the JSON is published. This is a real cross-repository Physics-data → Visualize-host integration; it is deliberately an energy/provenance instrument, **not** a GPU light, color mapping, visibility solution, or shadow solver. The fixture's source and material values remain explicitly illustrative. The Physics input still does not supply source direction/geometry, so it cannot yet illuminate the Bunnies scene. See [Physics #80](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/80), [Visualize #4](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/4), and [Bunnies #8](https://github.com/TrentBest/SingularityBunnies/issues/8).
