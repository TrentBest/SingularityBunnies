# Workshop host and Experience composition boundary

**Status: 2026-12-19 — integration contract and coordination map, not a claim that every host path is implemented.**

SingularityBunnies is one domain inside a Workshop made of independently owned repositories. It must not become a second application runtime, manifest authority, repository resolver, renderer, or narrative engine. The goal is one authored Experience that can be loaded by the appropriate Workshop host without cloning the rabbit simulation or rewriting its behavior for each device.

## Bunnies owns

The native .NET 10 domain owns:

- Stable rabbit identity and lifecycle.
- Behavior and needs, reproduction, mortality, and population accounting.
- Habitat/ecology state as those systems are implemented.
- Deterministic scenario configuration and time advancement.
- Immutable snapshots, statistics, and reproducible benchmark workloads.
- Bunnies-owned MicroBundle definitions and the explicit domain dependencies they require.

The browser Pages scene is currently a preview adapter with a separate JavaScript simulation. It is not the native core, and its configured 4,096-rabbit ceiling is not a measured capacity claim. The native snapshot → Renderer → Visualize CPU/SVG proof is a separate, verified artifact path; it does not yet provide an interactive browser 3D host.

## Shared composition path

The target is one composition/execution model, not five host-specific copies:

1. **Experiences** authors the canonical, revisioned Experience identity and its portable ExperienceManifest. Bunnies does not invent a parallel manifest or catalogue.
2. The Experience manifest identifies exact domain-owned portable roots and declares semantic capability requirements/preferences. It does not contain executable code, host secrets, arbitrary paths, or implicit permissions.
3. **MicroBundleRepository / Repository** owns immutable artifact publication, retrieval, and integrity verification. Exact ontology, version, and digest identities are portable; local slot IDs are not.
4. **FSM_COS** resolves the complete dependency closure, validates host/domain bindings, materializes, and composes the requested roots into a RuntimeAssembly.
5. **FSM_Execution** owns the execution lifecycle, scheduling, cancellation, outcomes, and cleanup after the typed RuntimeAssembly handoff. The current FSM_COS → FSM_Execution handoff is still an explicit integration gap tracked in FSM_Execution #23; do not claim it is complete.
6. A selected host owns its device/process lifecycle and presentation adapter. It consumes the composed Experience; it does not rebuild the MicroBundle graph or create a second simulation authority.
7. **Renderer → Visualize** owns observer-relative representation and scene/image manifestation. **FSM_UserIO** owns semantic visitor interaction. StoryBuilder owns authored narrative and visitor journey.

## Host responsibilities and existing coordination

| Host / domain | Owns | Existing coordination |
| --- | --- | --- |
| AnyApp | Native discovery, trust/evidence presentation, selection, local permissions, launch lifecycle, and the native player-facing host. | [AnyApp #65](https://github.com/TrentBest/AnyApp/issues/65) resolves portable identities into Experience composition; [AnyApp #72](https://github.com/TrentBest/AnyApp/issues/72) builds the Proven Experiences catalogue and native launch selection. |
| WebApp / WebPage | Browser startup, browser input, route/presentation lifecycle, and the active WebApp host path. It consumes composed output rather than becoming another resolver. | [WebPage #127](https://github.com/TrentBest/WebPage/issues/127) migrates the active host path to file-backed configuration → canonical source → FSM_COS → RuntimeAssembly → visible browser Experience. |
| MyVR | VR device integration, spatial input, presentation, and host lifecycle for the same composed Experience. | [MyVR #27](https://github.com/TrentBest/TheSingularityWorkshop.MyVR/issues/27) targets manifest → FSM_COS → FSM_Execution → MyVR presentation. |
| ServerApp | Server-side process/service hosting, authenticated APIs, and server runtime boundaries. Static GitHub Pages is not a running ServerApp process. | [ServerApp #29](https://github.com/TrentBest/TheSingularityWorkshop.ServerApp/issues/29) distinguishes the versioned Pages experience manifest/build artifact from any future live ServerApp runtime manifest. |
| ConsoleApp | Terminal-native operator host today; a possible optional local operations companion if an Experience declares a supported capability requirement. | [ConsoleApp #3](https://github.com/TrentBest/FSM_API.ConsoleApp/issues/3) explores an optional local operations host. It must not become a mandatory bootstrap or second Experience runtime. |
| StoryBuilder | Narrative canon, authored scenes, cinematics, and cross-repository visitor journey. | [StoryBuilder #58](https://github.com/TrentBest/StoryBuilder/issues/58) owns the Bunnies cinematic/field-guide journey; [StoryBuilder #62](https://github.com/TrentBest/StoryBuilder/issues/62) coordinates Pages readiness. |

## Optional cross-Experience content

Optional content such as the proposed [cross-Experience rabbit cameo](CROSS_EXPERIENCE_RABBIT_CAMEOS.md) is a domain capability/portable root declared in the destination's published Experience manifest. Repository owns the immutable artifact/publication pointer and FSM_COS resolves the exact portable closure. It is not a Bunnies-owned Experience manifest, host manifest, or parallel content loader. StoryBuilder/host provide a provenance-backed visitor discovery fact; the destination opts in and supplies safe local placement; Bunnies supplies the rabbit actor/behaviour capability. This remains a proposal until the exact portable Bunnies MicroBundle closure and 3D/FSM_API/Physics/Renderer consumer path are verified.

## Do not conflate these manifests

- **Experience manifest:** what the Experience is, its exact portable domain roots, configuration snapshots, semantic capability requirements, and intended manifestations. Canonical authoring belongs to Experiences.
- **Host manifest/configuration:** what a particular host can provide, its policies, supported runtime/connection mode, and local deployment settings. It is not the Experience catalogue.
- **Pages experience manifest:** a static build-time description of the Pages destination, navigation, evidence, and whether the site is static or connected to a live service. It does not launch a ServerApp process.
- **Execution context:** bounded runtime inputs supplied to the composed assembly. It is not a substitute for any of the above manifests.

A host must fail closed when a required capability, exact artifact, digest, dependency, or binding is unavailable. An unavailable host must not silently downgrade to a different manifest version, a numeric compatibility identity, or a browser-only simulation while claiming native execution.

## Bunnies integration readiness

Verified:
- Native .NET 10 simulation core with deterministic advancement and stable rabbit IDs.
- One integer-backed FSM_API behavior handle per live rabbit, assigned to stable processing cohorts.
- Native Renderer observation adapter and a CPU/SVG Visualize artifact proof from native snapshots.
- Separate browser exhibit with an interactive census and configured 4,096 preview ceiling.

Not yet verified:
- Canonical Bunnies Experience definition and exact immutable portable MicroBundle closure.
- End-to-end portable Experience manifest loading in AnyApp or WebApp.
- Typed FSM_COS RuntimeAssembly → FSM_Execution execution path.
- MyVR presentation of the Bunnies RuntimeAssembly.
- ServerApp-hosted live Bunnies service/API.
- ConsoleApp companion capability required by Bunnies.
- Workshop-native interactive browser 3D scene driven by native Bunnies snapshots and FSM_UserIO.
- Native population-scale benchmark results at 100 / 1,000 / 10,000 / 100,000.

The next Bunnies-side work is to finish domain-owned MicroBundles and evidence, then bind the authored Experience through the canonical Experiences/Repository/FSM_COS path. The same immutable Experience should be selectable by AnyApp, WebApp, and MyVR; ServerApp and ConsoleApp participate only when their declared host/service capabilities are actually required. No NuGet publication is part of this integration.
