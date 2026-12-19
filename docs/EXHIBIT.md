# Living Field Station exhibit

**Status:** A browser-startup regression was identified on `development`: the module referenced the browser scenario, population, counters, selection, speed, and deterministic mixer without declaring or initializing them. The initial HUD update therefore failed before the first rendered frame. Commit `bd3a676` restores an explicit 12-founder exhibit scenario and initializes all runtime state before the HUD/animation loop. This is a source-level correction; it still requires a real browser runtime check. The browser exhibit's module boundary was repaired on `development` in commit `d196a97`: the `angleDelta()` and `step()` functions now remain inside the module that invokes them, and the duplicated post-document HUD/input/animation block was removed. Structural source checks confirm one module entry point, one `step()`, one `stats()`, one `animate()`, and a properly closed HTML document. This is not yet browser-runtime or deployed-Pages verification. The page still imports Three.js externally through jsDelivr rather than using the approved Workshop rendering stack. The browser simulation remains separate from the native .NET core; it does not execute the .NET assembly in WebAssembly. Its current movement logic includes persistent wander legs, a home-range return bias, short-range separation, and boundary steering, but neighbor separation is quadratic and is not a scalable population algorithm. Track end-to-end visitor defects in [issue #2](https://github.com/TrentBest/SingularityBunnies/issues/2). Do not claim the first-person exhibit works until browser execution, controls, and the deployed Pages artifact are verified.

## Visitor experience

- First-person meadow with pointer-lock mouse look, WASD movement, sprint, and interaction.
- A field station census panel and live HUD.
- Individual rabbit inspection showing stable ID, age, energy, and current behavior.
- Procedural rabbit silhouettes, meadow, burrows, trees, field station, and perimeter.
- Simulation speed controls (1x, 4x, 12x) that change fixed simulation ticks per wall-clock second, not the domain rules.

## Exhibit scenario

The exhibit uses 12 founders, capacity 96, seed `0xB01B1E`, reproduction interval 500 age ticks, maximum age 100,000 ticks, initial energy 1, energy drain 0.0005/tick, minimum reproduction energy 0.5, rest threshold 0.2, resume threshold 0.6, and recovery 0.002/tick. The interval is an exhibit-specific configured scenario; the native core's default reproduction interval remains disabled unless configured.

## Simulation contract

The browser loop is a separate JavaScript implementation, not an execution of the native core. Its current tick sequence is: increment the exhibit tick; capture the population present at tick start; remove rabbits already at maximum age; increment each surviving rabbit's age; apply resting recovery or active energy drain; remove active rabbits whose energy reaches zero; update the rest/resume state; move rabbits that began the tick active (including those that cross into resting during that tick); stage eligible interval births; retain survivors; then append newborns after the starting-population pass. Newborns therefore do not age, move, reproduce, or consume energy on their birth tick. A rabbit that began resting and crosses the resume threshold remains stationary for that recovery tick. Newborns begin at the parent's post-movement position.

The browser's deterministic movement mixer is a compact JavaScript implementation and is not bit-identical to .NET's unsigned 64-bit-derived mixer or floating-point trigonometry. The browser also constrains movement to the meadow bounds; the native core currently advances rabbits on an unbounded 2D plane. These differences are deliberate presentation-scenario behavior, not a cross-runtime determinism proof.

## Deliberate boundaries

- The native .NET core remains the authoritative domain implementation.
- The browser exhibit source contains a separate JavaScript state loop; its `step()` implementation is now inside the module, but the browser has not yet been runtime-verified and it does not load or invoke `SingularityBunnies.Core.dll`.
- Habitat food/resource simulation, foraging, predators, genetics/inheritance, persistence, and observer-relative simulation scheduling are not implemented. Short-range personal-space steering exists only in the browser exhibit and currently scans all rabbits per rabbit per tick (quadratic work); it must be replaced by a measured spatial-neighbor strategy before large populations.
- The Renderer adapter still classifies immutable snapshots; it does not reduce simulation cadence.
- StoryBuilder owns narrative composition. This repository owns the simulation rules and the browser exhibit implementation.
- The future upgrade is a separately hosted .NET 10 WebAssembly bridge that invokes the same native core, after it can be built and validated in CI.

## Controls

- Click **Enter the Field** to start.
- WASD / arrows to move; mouse to look; Shift to sprint.
- E to inspect a nearby rabbit or open the field station census.
- Escape releases pointer lock.
- 1x / 4x / 12x changes simulation speed.
## Publication verification

The Pages workflow runs for every push to `development` (and can also be started manually), rather than only when files under `site/**` change. It now also checks that the browser bootstrap declarations and founder initialization are present, and syntax-checks the module with Node before publication. This prevents a successful source update from leaving the published exhibit behind merely because the latest commit changed documentation or workflow configuration. After deployment, the workflow fetches the published page URL and checks for the SingularityBunnies field-station title, the Living Systems intro, and the Enter the Field control. This is a deployed-HTML smoke test: it proves the expected page was served, but it does not execute the JavaScript module, validate WebGL, confirm pointer-lock controls, or prove the simulation is behaving correctly in a real browser. Those remain explicit runtime acceptance checks.


## 2026-12-19 publication-gate correction

The first Pages run after the browser bootstrap repair did not deploy: its validation expected the literal substring `let tick=0`, while the implementation declares `tick` in a grouped state declaration (`let rabbits=[],tick=0,...`). The native/core validation workflow passed, but Pages correctly stopped before artifact upload. The gate now checks declaration/initialization patterns with regular expressions rather than whitespace-sensitive exact substrings, then runs `node --check` on the extracted module. This repairs a false-negative in the deployment gate; it does not establish browser runtime correctness. The next acceptance step is a real headless-browser load that captures module/import errors and confirms the rendered scene is not merely a green canvas. Until that test passes, the exhibit remains runtime-unverified.


## Headless browser acceptance gate

The Pages workflow now installs Playwright/Chromium plus PNG decoding support in the CI runner and runs `tests/browser-smoke.cjs` against a local HTTP server before uploading the Pages artifact. The test records uncaught page errors and console errors, captures the actual WebGL canvas through the browser screenshot path, samples decoded screenshot pixels across the frame to reject a blank/flat canvas, and requires the population HUD and simulation tick to initialize and advance. It deliberately avoids reading the WebGL drawing buffer after presentation, which can be discarded when `preserveDrawingBuffer` is disabled. This is a CI browser-rendering check using software WebGL; it is stronger than module syntax or deployed-HTML checks, but it is not a substitute for checking the experience on the user's actual browser/GPU/device. It does not establish native .NET simulation integration or large-population performance.
