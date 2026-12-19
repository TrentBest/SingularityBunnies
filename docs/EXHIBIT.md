# Living Field Station exhibit

**Status:** Browser exhibit source exists on `development`, but its current static Pages startup/interaction path is not verified. The page does contain an import map for the bare `three` specifier, resolving it from jsDelivr; the remaining architectural issue is that this is still an external Three.js renderer rather than the approved Workshop rendering stack. More immediately, `site/index.html` closes its module and HTML document before the appended `angleDelta()` and `step()` definitions and a second copy of the HUD/input/animation code. The active module calls `step()`, but that definition is outside module scope, so the browser simulation cannot run as intended. This is tracked in [issue #2](https://github.com/TrentBest/SingularityBunnies/issues/2). Do not claim the first-person exhibit works until the module is reconstructed without duplicate declarations, browser-tested, and verified from the deployed Pages artifact. The JavaScript simulation remains separate from the native .NET core and does not execute the .NET assembly in WebAssembly.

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
- The browser exhibit source contains a separate JavaScript state loop; the current module boundary prevents its appended `step()` implementation from executing, and it does not load or invoke `SingularityBunnies.Core.dll`.
- Habitat food/resource simulation, foraging, social behavior, predators, genetics/inheritance, persistence, and observer-relative simulation scheduling are not implemented.
- The Renderer adapter still classifies immutable snapshots; it does not reduce simulation cadence.
- StoryBuilder owns narrative composition. This repository owns the simulation rules and the browser exhibit implementation.
- The future upgrade is a separately hosted .NET 10 WebAssembly bridge that invokes the same native core, after it can be built and validated in CI.

## Controls

- Click **Enter the Field** to start.
- WASD / arrows to move; mouse to look; Shift to sprint.
- E to inspect a nearby rabbit or open the field station census.
- Escape releases pointer lock.
- 1x / 4x / 12x changes simulation speed.
